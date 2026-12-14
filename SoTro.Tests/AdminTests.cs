using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SoTro.Application.DTOs.Auth;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;
using SoTro.Infrastructure.Services;

namespace SoTro.Tests;

/// <summary>Quản trị: xem xuyên chủ trọ, khóa mở, nhật ký và tạo tài khoản admin. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class AdminTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _admin = Guid.NewGuid();
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly FakeAuth _auth = new();

    private static readonly DateTimeOffset Now = new(2026, 12, 14, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly December = new(2026, 12, 1);

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    // SQLite không sắp xếp được DateTimeOffset nên trong test lưu dạng số.
    private sealed class TestDb(DbContextOptions<AppDbContext> options, ICurrentUser user) : AppDbContext(options, user)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
            builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    // Chỉ ghi lại email được yêu cầu đặt lại mật khẩu.
    private sealed class FakeAuth : IAuthService
    {
        public List<string> Forgot { get; } = [];

        public Task ForgotPasswordAsync(string email, CancellationToken ct)
        {
            Forgot.Add(email);
            return Task.CompletedTask;
        }

        public Task RegisterAsync(RegisterRequest request, CancellationToken ct) => throw new NotSupportedException();
        public Task<AuthSession> LoginAsync(LoginRequest request, System.Net.IPAddress? ip, CancellationToken ct) => throw new NotSupportedException();
        public Task<AuthSession> GoogleLoginAsync(GoogleLoginRequest request, System.Net.IPAddress? ip, CancellationToken ct) => throw new NotSupportedException();
        public Task<AuthSession> RefreshAsync(string? refreshToken, System.Net.IPAddress? ip, CancellationToken ct) => throw new NotSupportedException();
        public Task LogoutAsync(string? refreshToken, CancellationToken ct) => throw new NotSupportedException();
        public Task VerifyEmailAsync(string token, CancellationToken ct) => throw new NotSupportedException();
        public Task ResendVerificationAsync(string email, CancellationToken ct) => throw new NotSupportedException();
        public Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct) => throw new NotSupportedException();
        public Task<AuthSession> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, System.Net.IPAddress? ip, CancellationToken ct) => throw new NotSupportedException();
        public Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
    }

    public AdminTests()
    {
        _connection.Open();
        using var db = Db();
        db.Database.EnsureCreated();
        db.Users.AddRange(
            Account(_admin, "admin@example.com", "Admin", UserRole.Admin),
            Account(_alice, "alice@example.com", "Alice Nguyen"),
            Account(_bob, "bob@example.com", "Bob Tran"));
        db.Properties.Add(new Property
        {
            Id = _house, OwnerId = _alice, Name = "Hoa Sen", Province = "Hà Nội", Ward = "x", AddressLine = "12",
        });
        var room = new Room { Id = Guid.NewGuid(), OwnerId = _alice, PropertyId = _house, Code = "101", Floor = 1 };
        db.Rooms.AddRange(room, new Room { Id = Guid.NewGuid(), OwnerId = _alice, PropertyId = _house, Code = "102", Floor = 1 });
        var tenant = new Tenant { Id = Guid.NewGuid(), OwnerId = _alice, FullName = "Anh Tuấn" };
        db.Leases.Add(new Lease
        {
            Id = Guid.NewGuid(), OwnerId = _alice, RoomId = room.Id, TenantId = tenant.Id, Tenant = tenant,
            StartDate = December, Occupants = 1, RentAmount = 3_000_000,
        });
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(), OwnerId = _alice, PropertyId = _house, RoomId = room.Id, Period = December,
            Status = InvoiceStatus.Issued, RoomCode = "101", TenantName = "Anh Tuấn", Total = 3_000_000,
        };
        invoice.Payments.Add(Pay(3_000_000, PaymentMethod.Cash));
        invoice.Payments.Add(Pay(500_000, PaymentMethod.Deposit));
        db.Invoices.Add(invoice);
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    // ---- Xem số liệu ----

    [Fact]
    public async Task Overview_counts_every_owner_and_leaves_out_admins_and_deposits()
    {
        using var db = Db();
        var overview = await Service(db).GetOverviewAsync(default);

        Assert.Equal((2, 2, 0, 0), (overview.Owners.Total, overview.Owners.Active, overview.Owners.Pending, overview.Owners.Locked));
        Assert.Equal((1, 2), (overview.Properties, overview.Rooms));
        Assert.Equal((1, 1, 3_000_000L),
            (overview.Billing.Invoices, overview.Billing.PaidInvoices, overview.Billing.Collected));
        Assert.Equal(6, overview.NewOwners.Count);
        Assert.Equal(December, overview.Period);
    }

    [Theory]
    [InlineData("ALICE", "alice@example.com")]
    [InlineData("bob@", "bob@example.com")]
    public async Task Owners_can_be_searched_by_name_or_email(string term, string expected)
    {
        using var db = Db();
        var page = await Service(db).ListOwnersAsync(term, null, 1, default);

        Assert.Equal(expected, Assert.Single(page.Items).Email);
    }

    [Fact]
    public async Task Owner_detail_shows_properties_and_occupancy()
    {
        using var db = Db();
        var detail = await Service(db).GetOwnerAsync(_alice, default);

        var property = Assert.Single(detail.Properties);
        Assert.Equal((2, 1), (property.Rooms, property.OccupiedRooms));
        Assert.Equal((1, 2), (detail.Owner.Properties, detail.Owner.Rooms));
    }

    [Fact]
    public async Task Admin_accounts_are_not_reachable_as_owners()
    {
        using var db = Db();
        var error = await Assert.ThrowsAsync<AppException>(() => Service(db).LockAsync(_admin, "x", null, default));

        Assert.Equal("owner_not_found", error.Code);
    }

    // ---- Khóa, mở khóa ----

    [Fact]
    public async Task Locking_revokes_sessions_and_is_logged_with_the_reason()
    {
        using (var db = Db())
        {
            db.RefreshTokens.Add(new RefreshToken { Id = Guid.NewGuid(), UserId = _alice, TokenHash = "h", ExpiresAt = Now.AddDays(1) });
            db.SaveChanges();
        }

        using (var db = Db()) await Service(db).LockAsync(_alice, "  vi phạm điều khoản ", null, default);

        using var check = Db();
        Assert.Equal(UserStatus.Locked, check.Users.Single(user => user.Id == _alice).Status);
        Assert.NotNull(check.RefreshTokens.Single().RevokedAt);
        var log = Assert.Single((await Service(check).ListLogsAsync(1, default)).Items);
        Assert.Equal((AuditAction.LockOwner, "vi phạm điều khoản", "Admin", "Alice Nguyen"),
            (log.Action, log.Detail, log.AdminName, log.TargetName));
    }

    [Theory]
    [InlineData("   ", "reason_required")]
    [InlineData("lần hai", "already_locked")]
    public async Task Lock_is_rejected_without_a_reason_or_when_already_locked(string reason, string code)
    {
        if (code == "already_locked")
        {
            using var first = Db();
            await Service(first).LockAsync(_alice, "lần một", null, default);
        }

        using var db = Db();
        var error = await Assert.ThrowsAsync<AppException>(() => Service(db).LockAsync(_alice, reason, null, default));

        Assert.Equal(code, error.Code);
    }

    [Fact]
    public async Task Unlocking_returns_an_unverified_owner_to_pending()
    {
        using (var db = Db())
        {
            db.Users.Single(user => user.Id == _bob).EmailConfirmedAt = null;
            db.SaveChanges();
        }
        using (var db = Db()) await Service(db).LockAsync(_bob, "x", null, default);
        using (var db = Db()) await Service(db).UnlockAsync(_bob, null, default);

        using var check = Db();
        Assert.Equal(UserStatus.PendingVerification, check.Users.Single(user => user.Id == _bob).Status);
    }

    [Fact]
    public async Task Unlocking_an_active_owner_is_rejected()
    {
        using var db = Db();
        var error = await Assert.ThrowsAsync<AppException>(() => Service(db).UnlockAsync(_alice, null, default));

        Assert.Equal("not_locked", error.Code);
    }

    // ---- Đặt lại mật khẩu ----

    [Fact]
    public async Task Reset_password_sends_the_email_and_is_logged()
    {
        using var db = Db();
        await Service(db).ResetPasswordAsync(_alice, null, default);

        Assert.Equal("alice@example.com", Assert.Single(_auth.Forgot));
        Assert.Equal(AuditAction.ResetPassword, db.AuditLogs.Single().Action);
    }

    [Fact]
    public async Task Reset_password_is_rejected_for_a_locked_owner()
    {
        using (var db = Db()) await Service(db).LockAsync(_alice, "x", null, default);

        using var check = Db();
        var error = await Assert.ThrowsAsync<AppException>(() => Service(check).ResetPasswordAsync(_alice, null, default));

        Assert.Equal("owner_locked", error.Code);
        Assert.Empty(_auth.Forgot);
    }

    // ---- Tạo tài khoản admin ----

    [Fact]
    public async Task Seeder_creates_an_admin_once_and_never_promotes_an_existing_account()
    {
        using var db = Db();
        var seeder = Seeder(db);

        Assert.True(await seeder.EnsureAsync(" Boss@Example.com ", "mat-khau-rat-dai-1", default));
        Assert.False(await seeder.EnsureAsync("boss@example.com", "mat-khau-khac-2", default));
        Assert.False(await seeder.EnsureAsync("alice@example.com", "mat-khau-rat-dai-1", default));

        Assert.Equal(UserRole.Admin, db.Users.Single(user => user.Email == "boss@example.com").Role);
        Assert.Equal(UserRole.Owner, db.Users.Single(user => user.Id == _alice).Role);
    }

    [Fact]
    public async Task Seeder_rejects_a_short_password()
    {
        using var db = Db();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Seeder(db).EnsureAsync("boss@example.com", "ngan123", default));
    }

    // ---- Dựng dữ liệu ----

    private AppDbContext Db() => new TestDb(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options, new FakeUser(_admin));

    private AdminService Service(AppDbContext db) => new(
        new AdminRepository(db), new RefreshTokenRepository(db), db, _auth, new FakeUser(_admin), new Clock());

    private static AdminSeeder Seeder(AppDbContext db) =>
        new(new UserRepository(db), db, new IdentityPasswordHasher(), new Clock());

    private Payment Pay(long amount, PaymentMethod method) => new()
    {
        Id = Guid.NewGuid(), OwnerId = _alice, Amount = amount, Method = method, PaidOn = December,
    };

    private static User Account(Guid id, string email, string name, UserRole role = UserRole.Owner) => new()
    {
        Id = id, Email = email, FullName = name, Role = role, Status = UserStatus.Active,
        PasswordHash = "x", SecurityStamp = "s", EmailConfirmedAt = Now,
    };
}
