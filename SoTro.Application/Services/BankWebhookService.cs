using System.Security.Cryptography;
using System.Text;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Nhận giao dịch từ webhook, ghi lại và đối soát ngay trong request.</summary>
public class BankWebhookService(
    IEnumerable<IBankFeedProvider> providers,
    IBankFeedRepository feed,
    BankReconciler reconciler,
    IOwnerScope scope,
    ITokenService tokens,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IBankWebhookService
{
    private const int MaxContentLength = 500;
    private const int MaxRawLength = 4000;

    // ---- Nhận giao dịch ----

    // Thiếu hoặc sai khóa, kết nối không tồn tại đều trả cùng một lỗi để không lộ kết nối nào có thật.
    public async Task ReceiveAsync(
        string provider, Guid integrationId, string? authorizationHeader, string body, CancellationToken ct)
    {
        var adapter = providers.FirstOrDefault(item => string.Equals(
                item.Provider.ToString(), provider, StringComparison.OrdinalIgnoreCase))
            ?? throw new AppException(ErrorKind.NotFound, "provider_not_found", "Không hỗ trợ nhà cung cấp này.");

        var integration = await Authenticate(adapter, integrationId, authorizationHeader, ct);
        scope.ActAs(integration.OwnerId);

        var parsed = adapter.Parse(body);

        // SePay gửi lại khi chưa nhận được phản hồi nên cùng một giao dịch có thể đến nhiều lần.
        if (await feed.TransactionExistsAsync(integration.Id, parsed.ExternalId, ct)) return;

        var now = clock.GetUtcNow();
        var content = parsed.Content.Trim();
        var transaction = new BankTransaction
        {
            Id = Guid.NewGuid(),
            OwnerId = integration.OwnerId,
            IntegrationId = integration.Id,
            ExternalId = parsed.ExternalId,
            AccountNumber = parsed.AccountNumber,
            Amount = parsed.Amount,
            Content = content.Length > MaxContentLength ? content[..MaxContentLength] : content,
            // PostgreSQL chỉ nhận thời điểm theo UTC, trong khi ngân hàng báo giờ Việt Nam.
            TransferredAt = (parsed.TransferredAt ?? now).ToUniversalTime(),
            RawPayload = body.Length > MaxRawLength ? body[..MaxRawLength] : body,
        };

        if (!parsed.IsIncoming || parsed.Amount <= 0)
        {
            transaction.Status = BankTransactionStatus.Ignored;
            transaction.Reason = BankTransactionReason.Outgoing;
        }
        else
        {
            await reconciler.MatchAsync(transaction, ct);
        }

        feed.AddTransaction(transaction);
        integration.LastReceivedAt = now;
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---- Xác thực ----

    // So sánh bản băm theo thời gian không đổi để không đoán được khóa qua độ trễ.
    private async Task<BankFeedIntegration> Authenticate(
        IBankFeedProvider adapter, Guid integrationId, string? header, CancellationToken ct)
    {
        var integration = await feed.FindIntegrationAsync(integrationId, ct);
        var secret = adapter.ExtractSecret(header);
        var expected = integration?.SecretHash ?? "";
        var actual = secret is null ? "" : tokens.Hash(secret);

        var valid = integration is not null
            && integration.Provider == adapter.Provider
            && expected.Length > 0
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actual), Encoding.UTF8.GetBytes(expected));
        if (!valid)
            throw new AppException(ErrorKind.Unauthorized, "invalid_webhook_key", "Khóa kết nối không đúng.");
        return integration!;
    }
}
