using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Quản lý tài khoản nhận tiền.</summary>
public class BankAccountService(
    IBankAccountRepository accounts,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser)
    : CrudService<BankAccount, BankAccountRequest, BankAccountDto>(accounts, unitOfWork), IBankAccountService
{
    // ---- Tạo mới ----

    // Chủ sở hữu lấy từ phiên đăng nhập.
    public Task<BankAccountDto> CreateAsync(BankAccountRequest request, CancellationToken ct)
    {
        var ownerId = currentUser.UserId
            ?? throw new AppException(ErrorKind.Unauthorized, "unauthorized", "Phiên đăng nhập không hợp lệ.");

        return CreateAsync(new BankAccount { Id = Guid.NewGuid(), OwnerId = ownerId }, request, ct);
    }

    // ---- Phần riêng của CRUD ----

    protected override AppException NotFound() =>
        new(ErrorKind.NotFound, "bank_account_not_found", "Không tìm thấy tài khoản ngân hàng.");

    // Tên chủ tài khoản viết hoa như trên thẻ.
    protected override async Task ApplyAsync(BankAccount account, BankAccountRequest request, CancellationToken ct)
    {
        var number = request.AccountNumber.Trim();
        if (await accounts.ExistsAsync(request.BankBin, number, account.Id, ct))
            throw new AppException(ErrorKind.Conflict, "bank_account_exists", "Bạn đã thêm tài khoản này.");

        account.BankBin = request.BankBin;
        account.BankName = request.BankName.Trim();
        account.AccountNumber = number;
        account.AccountName = request.AccountName.Trim().ToUpperInvariant();
    }

    protected override Task<IReadOnlyList<BankAccountDto>> ToDtosAsync(
        IReadOnlyList<BankAccount> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<BankAccountDto>>(entities.Select(account => new BankAccountDto(
            account.Id, account.BankBin, account.BankName, account.AccountNumber, account.AccountName)).ToList());

    // Không xóa tài khoản đang nhận tiền của một nhà.
    protected override async Task EnsureCanDeleteAsync(BankAccount account, CancellationToken ct)
    {
        if (await accounts.IsInUseAsync(account.Id, ct))
            throw new AppException(ErrorKind.Conflict, "bank_account_in_use",
                "Tài khoản đang được dùng cho một nhà trọ. Đổi tài khoản của nhà đó trước.");
    }
}
