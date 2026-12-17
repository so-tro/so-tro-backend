using System.Globalization;
using System.Text.Json;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Infrastructure.Services;

/// <summary>
/// Đọc webhook của SePay (https://docs.sepay.vn/tich-hop-webhooks.html). Xác thực bằng header
/// <c>Authorization: Apikey &lt;khóa&gt;</c>. Viết theo tài liệu công khai, chưa thử với giao dịch thật.
/// </summary>
public class SePayFeedProvider : IBankFeedProvider
{
    private const string Scheme = "Apikey ";

    // SePay không nêu múi giờ của transactionDate; giả định là giờ Việt Nam (UTC+7).
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public BankFeedProvider Provider => BankFeedProvider.SePay;

    public string? ExtractSecret(string? authorizationHeader)
    {
        if (authorizationHeader is null || !authorizationHeader.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
            return null;
        var secret = authorizationHeader[Scheme.Length..].Trim();
        return secret.Length == 0 ? null : secret;
    }

    // Tiền vào là transferType "in"; mọi giá trị khác coi là không phải tiền vào để không ghi thu nhầm.
    public ParsedBankTransaction Parse(string body)
    {
        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(body);
            root = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw Invalid();
        }
        if (root.ValueKind != JsonValueKind.Object) throw Invalid();

        var id = Text(root, "id");
        if (string.IsNullOrWhiteSpace(id)) throw Invalid();
        var amount = Amount(root);

        // "code" là mã SePay tự nhận ra trong nội dung; gộp vào để đối soát có thêm một nguồn.
        var content = string.Join(' ', new[] { Text(root, "content"), Text(root, "code") }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        return new ParsedBankTransaction(
            id.Trim(), Text(root, "accountNumber"), amount, content, Date(root),
            string.Equals(Text(root, "transferType"), "in", StringComparison.OrdinalIgnoreCase));
    }

    // ---- Đọc từng trường ----

    private static AppException Invalid() =>
        new(ErrorKind.Validation, "invalid_webhook_body", "Nội dung webhook không hợp lệ.");

    // Trường có thể là chuỗi hoặc số.
    private static string? Text(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
    }

    // Số tiền là số nguyên đồng; có phần lẻ thì làm tròn.
    private static long Amount(JsonElement root)
    {
        var raw = Text(root, "transferAmount");
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)) throw Invalid();
        return (long)Math.Round(amount, MidpointRounding.AwayFromZero);
    }

    private static DateTimeOffset? Date(JsonElement root) =>
        DateTime.TryParseExact(Text(root, "transactionDate"), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)
            ? new DateTimeOffset(date, VietnamOffset)
            : null;
}
