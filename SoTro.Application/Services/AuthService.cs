using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SoTro.Application.DTOs.Auth;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Options;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Xử lý đăng ký, đăng nhập, phiên và mật khẩu. Mỗi lần đăng nhập vào tài khoản có thật đều được ghi lại.</summary>
public partial class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUserTokenRepository userTokens,
    ILoginEventRepository loginEvents,
    IClientInfo client,
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    ITokenService tokens,
    IEmailSender email,
    IGoogleTokenVerifier google,
    IOptions<AuthOptions> authOptions,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider clock) : IAuthService
{
    private readonly AuthOptions _auth = authOptions.Value;
    private readonly JwtOptions _jwt = jwtOptions.Value;

    [GeneratedRegex(@"^(\+84|0)\d{9,10}$")]
    private static partial Regex PhoneRegex();

    // Tạo tài khoản ở trạng thái chờ xác thực rồi gửi email.
    public async Task RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var emailAddress = NormalizeEmail(request.Email);
        var phone = NormalizePhone(request.Phone);
        ValidatePassword(request.Password, "password");
        if (!request.AcceptTerms)
            throw Validation("accept_terms", "terms_required", "Bạn cần đồng ý điều khoản sử dụng.");

        if (await users.EmailExistsAsync(emailAddress, ct))
            throw new AppException(ErrorKind.Conflict, "email_taken", "Email này đã được đăng ký.");
        if (phone is not null && await users.PhoneExistsAsync(phone, ct))
            throw new AppException(ErrorKind.Conflict, "phone_taken", "Số điện thoại này đã được đăng ký.");

        var now = clock.GetUtcNow();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = emailAddress,
            Phone = phone,
            PasswordHash = hasher.Hash(request.Password),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            FullName = request.FullName.Trim(),
            Role = UserRole.Owner,
            Status = UserStatus.PendingVerification,
            TermsAcceptedAt = now,
        };
        users.Add(user);
        await SendVerificationAsync(user, now, ct);
    }

    // Kiểm tra mật khẩu, khóa tạm khi sai nhiều lần, rồi cấp phiên.
    public async Task<AuthSession> LoginAsync(LoginRequest request, IPAddress? ip, CancellationToken ct)
    {
        var login = request.Login.Trim();
        var user = login.Contains('@')
            ? await users.GetByEmailAsync(NormalizeEmail(login), ct)
            : await users.GetByPhoneAsync(NormalizePhoneForLookup(login), ct);

        // Luôn băm một lần dù tài khoản có tồn tại hay không.
        var passwordOk = hasher.Verify(user?.PasswordHash, request.Password);
        if (user is null) throw InvalidCredentials();

        var now = clock.GetUtcNow();
        if (user.LockoutEndAt > now)
        {
            Record(user, LoginResult.TemporarilyLocked, LoginMethod.Password, ip);
            await unitOfWork.SaveChangesAsync(ct);
            throw new AppException(ErrorKind.TooManyRequests, "account_temporarily_locked",
                "Đăng nhập sai quá nhiều lần. Vui lòng thử lại sau ít phút.");
        }

        if (!passwordOk)
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= _auth.MaxFailedAttempts)
            {
                user.AccessFailedCount = 0;
                user.LockoutEndAt = now.AddMinutes(_auth.LockoutMinutes);
            }
            Record(user, LoginResult.WrongPassword, LoginMethod.Password, ip);
            await unitOfWork.SaveChangesAsync(ct);
            throw InvalidCredentials();
        }

        await EnsureCanSignInAsync(user, LoginMethod.Password, ip, ct);
        user.AccessFailedCount = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = now;
        Record(user, LoginResult.Success, LoginMethod.Password, ip);
        return await IssueSessionAsync(user, now, ip, ct);
    }

    // Đăng nhập bằng Google: tạo tài khoản mới hoặc liên kết vào tài khoản cùng email.
    public async Task<AuthSession> GoogleLoginAsync(
        GoogleLoginRequest request, IPAddress? ip, CancellationToken ct)
    {
        var identity = await google.VerifyAsync(request.IdToken, ct)
            ?? throw new AppException(ErrorKind.Unauthorized, "invalid_google_token",
                "Không xác thực được tài khoản Google.");
        if (!identity.EmailVerified)
            throw new AppException(ErrorKind.Unauthorized, "google_email_not_verified",
                "Email Google chưa được xác thực.");

        var now = clock.GetUtcNow();
        var emailAddress = NormalizeEmail(identity.Email);
        var user = await users.GetByGoogleSubjectAsync(identity.Subject, ct);

        if (user is null)
        {
            user = await users.GetByEmailAsync(emailAddress, ct);
            if (user is null)
            {
                if (!request.AcceptTerms)
                    throw Validation("accept_terms", "terms_required", "Bạn cần đồng ý điều khoản sử dụng.");
                var name = string.IsNullOrWhiteSpace(identity.Name) ? emailAddress.Split('@')[0] : identity.Name.Trim();
                user = new User
                {
                    Id = Guid.NewGuid(),
                    Email = emailAddress,
                    GoogleSubject = identity.Subject,
                    SecurityStamp = Guid.NewGuid().ToString("N"),
                    FullName = name.Length > 100 ? name[..100] : name,
                    Role = UserRole.Owner,
                    Status = UserStatus.Active,
                    EmailConfirmedAt = now,
                    TermsAcceptedAt = now,
                };
                users.Add(user);
            }
            else
            {
                // Kiểm tra khóa trước khi liên kết, để tài khoản bị khóa không bị thay đổi gì.
                if (user.Status == UserStatus.Locked)
                    await EnsureCanSignInAsync(user, LoginMethod.Google, ip, ct);
                if (user.GoogleSubject is not null && user.GoogleSubject != identity.Subject)
                    throw new AppException(ErrorKind.Conflict, "google_account_mismatch",
                        "Email này đã liên kết với một tài khoản Google khác.");
                user.GoogleSubject = identity.Subject;
                if (user.EmailConfirmedAt is null)
                {
                    // Tài khoản chưa xác thực email có thể do người khác đăng ký trước bằng email này.
                    // Bỏ mật khẩu cũ và thu hồi phiên để họ không giữ được quyền truy cập.
                    user.PasswordHash = null;
                    user.SecurityStamp = Guid.NewGuid().ToString("N");
                    user.EmailConfirmedAt = now;
                    if (user.Status == UserStatus.PendingVerification) user.Status = UserStatus.Active;
                    await refreshTokens.RevokeAllActiveAsync(user.Id, now, ct);
                }
            }
        }

        await EnsureCanSignInAsync(user, LoginMethod.Google, ip, ct);
        user.LastLoginAt = now;
        Record(user, LoginResult.Success, LoginMethod.Google, ip);
        return await IssueSessionAsync(user, now, ip, ct);
    }

    // Đổi refresh token lấy phiên mới. Token đã xoay mà bị dùng lại thì thu hồi mọi phiên.
    public async Task<AuthSession> RefreshAsync(string? refreshToken, IPAddress? ip, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) throw InvalidRefresh();

        var now = clock.GetUtcNow();
        var stored = await refreshTokens.GetByHashAsync(tokens.Hash(refreshToken), ct) ?? throw InvalidRefresh();

        if (stored.RevokedAt is not null)
        {
            // Token đã được xoay vòng mà vẫn bị dùng lại: nghi bị đánh cắp, thu hồi cả chuỗi phiên.
            if (stored.ReplacedById is not null)
                await refreshTokens.RevokeAllActiveAsync(stored.UserId, now, ct);
            throw InvalidRefresh();
        }
        if (stored.ExpiresAt <= now || stored.User.Status != UserStatus.Active) throw InvalidRefresh();

        var (session, replacement) = BuildSession(stored.User, now, ip);
        stored.RevokedAt = now;
        stored.ReplacedById = replacement.Id;
        refreshTokens.Add(replacement);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    // Chỉ thu hồi token hiện tại. Token lạ hoặc đã thu hồi thì bỏ qua.
    public async Task LogoutAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var stored = await refreshTokens.GetByHashAsync(tokens.Hash(refreshToken), ct);
        if (stored is null || stored.RevokedAt is not null) return;
        stored.RevokedAt = clock.GetUtcNow();
        await unitOfWork.SaveChangesAsync(ct);
    }

    // Kích hoạt tài khoản bằng mã dùng một lần trong email.
    public async Task VerifyEmailAsync(string token, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var stored = await userTokens.GetUsableAsync(
            tokens.Hash(token.Trim()), UserTokenPurpose.EmailVerification, now, ct)
            ?? throw InvalidToken();

        stored.UsedAt = now;
        ConfirmEmail(stored.User, now);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // Im lặng khi email không tồn tại hoặc đang trong thời gian chờ, để không lộ tài khoản.
    public async Task ResendVerificationAsync(string emailAddress, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(emailAddress), ct);
        if (user is null || user.Status != UserStatus.PendingVerification) return;

        var now = clock.GetUtcNow();
        if (await IsInCooldownAsync(user.Id, UserTokenPurpose.EmailVerification, now, ct)) return;

        await userTokens.InvalidateUnusedAsync(user.Id, UserTokenPurpose.EmailVerification, now, ct);
        await SendVerificationAsync(user, now, ct);
    }

    // Gửi link đặt lại mật khẩu. Không báo lỗi khi email không tồn tại, để không lộ tài khoản.
    public async Task ForgotPasswordAsync(string emailAddress, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(emailAddress), ct);
        if (user is null || user.Status == UserStatus.Locked) return;

        var now = clock.GetUtcNow();
        if (await IsInCooldownAsync(user.Id, UserTokenPurpose.PasswordReset, now, ct)) return;

        await userTokens.InvalidateUnusedAsync(user.Id, UserTokenPurpose.PasswordReset, now, ct);
        var raw = tokens.GenerateToken();
        userTokens.Add(new UserToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Purpose = UserTokenPurpose.PasswordReset,
            TokenHash = tokens.Hash(raw),
            ExpiresAt = now.AddMinutes(_auth.PasswordResetMinutes),
        });
        await unitOfWork.SaveChangesAsync(ct);

        var link = $"{_auth.FrontendBaseUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(raw)}";
        await email.SendAsync(user.Email!, "Đặt lại mật khẩu Sổ Trọ",
            $"<p>Xin chào {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>" +
            $"<p>Bấm vào link sau để đặt lại mật khẩu (có hiệu lực {_auth.PasswordResetMinutes} phút):</p>" +
            $"<p><a href=\"{link}\">{link}</a></p>" +
            "<p>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>", ct);
    }

    // Đặt mật khẩu mới bằng mã trong email và thu hồi mọi phiên.
    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        ValidatePassword(request.NewPassword, "newPassword");
        var now = clock.GetUtcNow();
        var stored = await userTokens.GetUsableAsync(
            tokens.Hash(request.Token.Trim()), UserTokenPurpose.PasswordReset, now, ct)
            ?? throw InvalidToken();

        var user = stored.User;
        stored.UsedAt = now;
        user.PasswordHash = hasher.Hash(request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.AccessFailedCount = 0;
        user.LockoutEndAt = null;
        ConfirmEmail(user, now); // Nhận được email đặt lại nghĩa là chủ email.
        await unitOfWork.SaveChangesAsync(ct);
        await refreshTokens.RevokeAllActiveAsync(user.Id, now, ct);
    }

    // Đổi mật khẩu, thu hồi mọi phiên rồi cấp phiên mới cho thiết bị này.
    public async Task<AuthSession> ChangePasswordAsync(
        Guid userId, ChangePasswordRequest request, IPAddress? ip, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct)
            ?? throw new AppException(ErrorKind.Unauthorized, "unauthorized", "Phiên đăng nhập không hợp lệ.");
        ValidatePassword(request.NewPassword, "newPassword");

        if (user.PasswordHash is not null &&
            !hasher.Verify(user.PasswordHash, request.CurrentPassword ?? ""))
            throw Validation("currentPassword", "wrong_password", "Mật khẩu hiện tại không đúng.");

        var now = clock.GetUtcNow();
        user.PasswordHash = hasher.Hash(request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await unitOfWork.SaveChangesAsync(ct);
        await refreshTokens.RevokeAllActiveAsync(user.Id, now, ct);
        return await IssueSessionAsync(user, now, ip, ct);
    }

    // Thông tin tài khoản của phiên hiện tại.
    public async Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct)
            ?? throw new AppException(ErrorKind.Unauthorized, "unauthorized", "Phiên đăng nhập không hợp lệ.");
        return ToDto(user);
    }

    // ---- Hỗ trợ ----

    private async Task<AuthSession> IssueSessionAsync(User user, DateTimeOffset now, IPAddress? ip, CancellationToken ct)
    {
        var (session, refresh) = BuildSession(user, now, ip);
        refreshTokens.Add(refresh);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    private (AuthSession Session, RefreshToken Refresh) BuildSession(User user, DateTimeOffset now, IPAddress? ip)
    {
        var (access, accessExpires) = tokens.CreateAccessToken(user, now);
        var raw = tokens.GenerateToken();
        var refresh = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokens.Hash(raw),
            ExpiresAt = now.AddDays(_jwt.RefreshTokenDays),
            CreatedIp = ip,
        };
        return (new AuthSession(access, accessExpires, raw, refresh.ExpiresAt, ToDto(user)), refresh);
    }

    private async Task SendVerificationAsync(User user, DateTimeOffset now, CancellationToken ct)
    {
        var raw = tokens.GenerateToken();
        userTokens.Add(new UserToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Purpose = UserTokenPurpose.EmailVerification,
            TokenHash = tokens.Hash(raw),
            ExpiresAt = now.AddHours(_auth.EmailVerificationHours),
        });
        await unitOfWork.SaveChangesAsync(ct);

        var link = $"{_auth.FrontendBaseUrl.TrimEnd('/')}/verify-email?token={Uri.EscapeDataString(raw)}";
        await email.SendAsync(user.Email!, "Xác thực email Sổ Trọ",
            $"<p>Xin chào {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>" +
            $"<p>Bấm vào link sau để xác thực email (có hiệu lực {_auth.EmailVerificationHours} giờ):</p>" +
            $"<p><a href=\"{link}\">{link}</a></p>", ct);
    }

    private async Task<bool> IsInCooldownAsync(Guid userId, UserTokenPurpose purpose, DateTimeOffset now, CancellationToken ct)
    {
        var latest = await userTokens.GetLatestCreatedAtAsync(userId, purpose, ct);
        return latest is not null && latest > now.AddSeconds(-_auth.ResendCooldownSeconds);
    }

    private static void ConfirmEmail(User user, DateTimeOffset now)
    {
        user.EmailConfirmedAt ??= now;
        if (user.Status == UserStatus.PendingVerification) user.Status = UserStatus.Active;
    }

    // Ghi lại lần bị từ chối trước khi báo lỗi.
    private async Task EnsureCanSignInAsync(User user, LoginMethod method, IPAddress? ip, CancellationToken ct)
    {
        LoginResult? blocked = user.Status switch
        {
            UserStatus.Locked => LoginResult.AccountLocked,
            UserStatus.PendingVerification => LoginResult.EmailNotVerified,
            _ => null,
        };
        if (blocked is null) return;
        Record(user, blocked.Value, method, ip);
        await unitOfWork.SaveChangesAsync(ct);
        EnsureCanSignIn(user);
    }

    private void Record(User user, LoginResult result, LoginMethod method, IPAddress? ip)
    {
        var agent = client.UserAgent;
        loginEvents.Add(new LoginEvent
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Result = result,
            Method = method,
            Ip = ip,
            UserAgent = agent?.Length > 300 ? agent[..300] : agent,
        });
    }

    private static void EnsureCanSignIn(User user)
    {
        if (user.Status == UserStatus.Locked)
            throw new AppException(ErrorKind.Forbidden, "account_locked", "Tài khoản đã bị khóa. Vui lòng liên hệ hỗ trợ.");
        if (user.Status == UserStatus.PendingVerification)
            throw new AppException(ErrorKind.Forbidden, "email_not_verified", "Bạn cần xác thực email trước khi đăng nhập.");
    }

    private static UserDto ToDto(User user) => new(
        user.Id, user.Email, user.Phone, user.FullName, user.Role.ToString(), user.EmailConfirmedAt is not null);

    private static string NormalizeEmail(string value) => value.Trim().ToLowerInvariant();

    private static string NormalizePhoneForLookup(string value)
    {
        var digits = new string(value.Where(c => char.IsDigit(c) || c == '+').ToArray());
        return digits.StartsWith("+84") ? "0" + digits[3..] : digits;
    }

    private static string? NormalizePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var phone = NormalizePhoneForLookup(value);
        if (!PhoneRegex().IsMatch(phone))
            throw Validation("phone", "invalid_phone", "Số điện thoại không hợp lệ.");
        return phone;
    }

    private static void ValidatePassword(string password, string field)
    {
        if (password.Length < 8 || password.Length > 128 ||
            !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw Validation(field, "weak_password", "Mật khẩu cần 8 đến 128 ký tự, gồm cả chữ và số.");
    }

    private static AppException Validation(string field, string code, string message) =>
        new(ErrorKind.Validation, code, message, new Dictionary<string, string[]> { [field] = [message] });

    private static AppException InvalidCredentials() =>
        new(ErrorKind.Unauthorized, "invalid_credentials", "Email/số điện thoại hoặc mật khẩu không đúng.");

    private static AppException InvalidRefresh() =>
        new(ErrorKind.Unauthorized, "invalid_refresh_token", "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");

    private static AppException InvalidToken() =>
        new(ErrorKind.Validation, "invalid_token", "Link không hợp lệ hoặc đã hết hạn.");
}
