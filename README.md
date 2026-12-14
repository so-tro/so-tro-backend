# Sổ Trọ - Backend

.NET 9 Web API, EF Core, PostgreSQL 17.

## Yêu cầu

- .NET SDK 9
- Docker Desktop

## Chạy dự án

Mở Docker Desktop trước, sau đó chạy từ thư mục gốc của repo (repo `so-tro-config` đặt cạnh repo này):

```bash
# 1. Database (localhost:5432), cần file .env, xem so-tro-config/.env.example
docker compose --project-directory ../so-tro-config up -d

# 2. API (http://localhost:5026)
cd SoTro.Api
dotnet run
```

## Cấu trúc (Clean Architecture)

| Project | Nội dung | Tham chiếu |
|---|---|---|
| `SoTro.Domain` | `Entities`, `Enums`, `Exceptions`, `Common`: nghiệp vụ lõi, không phụ thuộc thư viện ngoài | không |
| `SoTro.Application` | `Interfaces` (`Repositories`, `Services`), `Services` (xử lý nghiệp vụ), `DTOs`, `Validators` | Domain |
| `SoTro.Infrastructure` | `Data` (DbContext, cấu hình bảng, migration), `Repositories`, `Services` (tích hợp ngoài) | Application |
| `SoTro.Api` | `Controllers`, `Program.cs` | Application, Infrastructure (chỉ để đăng ký DI) |

Controller chỉ gọi qua Application, không dùng trực tiếp `AppDbContext`.

Migration (chạy từ thư mục gốc của repo):

```bash
dotnet tool restore   # cài dotnet-ef đúng phiên bản, chạy một lần
dotnet ef database update -p SoTro.Infrastructure -s SoTro.Api
dotnet ef migrations add <Ten> -p SoTro.Infrastructure -s SoTro.Api -o Data/Migrations
```

## Cấu hình

Cấu hình khi chạy dev nằm trong `SoTro.Api/appsettings.Development.json`:

- `ConnectionStrings:Default`: phải khớp với tài khoản trong `so-tro-config/.env`.
- `Cors:AllowedOrigins`: địa chỉ của frontend, mặc định là http://localhost:3000.

Mật khẩu `sotro_dev` chỉ dùng cho máy local.

## Tài khoản quản trị

Admin không có trang đăng ký. Đặt hai biến môi trường rồi chạy API một lần (PowerShell):

```powershell
dotnet ef database update -p SoTro.Infrastructure -s SoTro.Api
$env:Admin__Email = "admin@example.com"
$env:Admin__Password = "<mật khẩu ít nhất 12 ký tự>"
dotnet run --project SoTro.Api
```

API tạo tài khoản nếu email chưa có. Email đã có tài khoản thì giữ nguyên, không nâng quyền và không đổi mật khẩu.
Đăng nhập ở trang đăng nhập thường, admin được đưa vào `/admin`. Không ghi mật khẩu vào file trong repo.
