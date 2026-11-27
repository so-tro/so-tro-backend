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

Kiểm tra: http://localhost:5026/api/health

## Cấu hình

Cấu hình khi chạy dev nằm trong `SoTro.Api/appsettings.Development.json`:

- `ConnectionStrings:Default`: phải khớp với tài khoản trong `so-tro-config/.env`.
- `Cors:AllowedOrigins`: địa chỉ của frontend, mặc định là http://localhost:3000.

Mật khẩu `sotro_dev` chỉ dùng cho máy local.