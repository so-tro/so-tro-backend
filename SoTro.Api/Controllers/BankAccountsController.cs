using Microsoft.AspNetCore.Mvc;
using SoTro.Api.Controllers.Base;
using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Tài khoản nhận tiền.</summary>
[Route("api/v1/bank-accounts")]
public class BankAccountsController(IBankAccountService accounts)
    : CrudController<IBankAccountService, BankAccountRequest, BankAccountDto>(accounts)
{
    // Màn hình chỉ cần danh sách.
    [NonAction]
    public override Task<ActionResult<BankAccountDto>> Get(Guid id, CancellationToken ct) =>
        Task.FromResult<ActionResult<BankAccountDto>>(NotFound());
}
