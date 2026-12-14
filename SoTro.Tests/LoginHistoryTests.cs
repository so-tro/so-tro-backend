using System.Net;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Options;
using SoTro.Application.DTOs.Auth;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Options;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;
using SoTro.Infrastructure.Services;

namespace SoTro.Tests;

/// <summary>Đăng nhập thành công hay bị từ chối đều để lại lịch sử. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class LoginHistoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _owner = Guid.NewGuid();
    private readonly IdentityPasswordHasher _hasher = new();
    private readonly FakeGoogle _google = new();

    private const string Password = "Matkhau123";
    private static readonly IPAddress Ip = IPAddress.Parse("10.0.0.1");

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    private sealed record FakeClient(string? UserAgent) : IClientInfo;

    private sealed class FakeGoogle : IGoogleTokenVerifier
    {
        public Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken ct) =>
            Task.FromResult<GoogleIdentity?>(new GoogleIdentity("sub-1", "a@example.com", true, "An"));
    }

    private sealed class NoEmail : IEmailSender
    {
        public Task SendAsync(string to, string subject, string html, CancellationToken ct) => Task.CompletedTask;
    }

    // SQLite không sắp xếp được DateTimeOffset nên trong test lưu dạng số.
    private sealed class TestDb(DbContextOptions<AppDbContext> options, ICurrentUser user) : AppDbContext(options, user)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
            builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    public LoginHistoryTests()
    {
        _connection.Open();
        using var db = Db();
        db.Database.EnsureCreated();
        db.Users.Add(new User
        {
            Id = _owner, Email = "a@example.com", FullName = "An", Role = UserRole.Owner, Status = UserStatus.Active,
            PasswordHash = _hasher.Hash(Password), SecurityStamp = "s", EmailConfirmedAt = DateTimeOffset.UtcNow,
        });
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task Successful_login_records_ip_and_device()
    {
        using (var db = Db()) await Auth(db, new string('x', 400)).LoginAsync(Request(Password), Ip, default);

        var item = Assert.Single(Events());
        Assert.Equal((_owner, LoginResult.Success, LoginMethod.Password, Ip), (item.UserId, item.Result, item.Method, item.Ip));
        Assert.Equal(300, item.UserAgent!.Length);
    }

    [Fact]
    public async Task Wrong_passwords_are_recorded_and_so_is_the_temporary_lock()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var db = Db();
            await Assert.ThrowsAsync<AppException>(() => Auth(db).LoginAsync(Request("sai-mat-khau-1"), Ip, default));
        }
        using (var db = Db())
            await Assert.ThrowsAsync<AppException>(() => Auth(db).LoginAsync(Request(Password), Ip, default));

        var results = Events().Select(item => item.Result).ToList();
        Assert.Equal(5, results.Count(result => result == LoginResult.WrongPassword));
        Assert.Equal(1, results.Count(result => result == LoginResult.TemporarilyLocked));
        Assert.Equal(6, results.Count);
    }

    [Theory]
    [InlineData(UserStatus.Locked, LoginResult.AccountLocked, "account_locked")]
    [InlineData(UserStatus.PendingVerification, LoginResult.EmailNotVerified, "email_not_verified")]
    public async Task Blocked_accounts_leave_a_record(UserStatus status, LoginResult expected, string code)
    {
        SetStatus(status);

        using (var db = Db())
        {
            var error = await Assert.ThrowsAsync<AppException>(() => Auth(db).LoginAsync(Request(Password), Ip, default));
            Assert.Equal(code, error.Code);
        }

        Assert.Equal(expected, Assert.Single(Events()).Result);
    }

    [Fact]
    public async Task Locked_account_is_not_linked_to_google()
    {
        SetStatus(UserStatus.Locked);

        using (var db = Db())
            await Assert.ThrowsAsync<AppException>(
                () => Auth(db).GoogleLoginAsync(new GoogleLoginRequest { IdToken = "t" }, Ip, default));

        var item = Assert.Single(Events());
        Assert.Equal((LoginResult.AccountLocked, LoginMethod.Google), (item.Result, item.Method));
        using var check = Db();
        Assert.Null(check.Users.Single().GoogleSubject);
    }

    [Fact]
    public async Task Unknown_accounts_are_not_recorded()
    {
        using (var db = Db())
            await Assert.ThrowsAsync<AppException>(() =>
                Auth(db).LoginAsync(new LoginRequest { Login = "la@example.com", Password = Password }, Ip, default));

        Assert.Empty(Events());
    }

    // ---- Dựng dữ liệu ----

    private static LoginRequest Request(string password) => new() { Login = "a@example.com", Password = password };

    private void SetStatus(UserStatus status)
    {
        using var db = Db();
        db.Users.Single().Status = status;
        db.SaveChanges();
    }

    private List<LoginEvent> Events()
    {
        using var db = Db();
        return db.LoginEvents.ToList();
    }

    private AppDbContext Db() => new TestDb(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(null));

    private AuthService Auth(AppDbContext db, string? agent = "Test")
    {
        var jwt = Options.Create(new JwtOptions { Secret = new string('k', 40) });
        return new AuthService(
            new UserRepository(db), new RefreshTokenRepository(db), new UserTokenRepository(db),
            new LoginEventRepository(db), new FakeClient(agent), db, _hasher, new TokenService(jwt),
            new NoEmail(), _google, Options.Create(new AuthOptions()), jwt, TimeProvider.System);
    }
}
