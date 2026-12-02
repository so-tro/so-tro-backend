using Microsoft.EntityFrameworkCore;

namespace SoTro.Infrastructure.Data;

/// <summary>Quy ước chung cho mọi bảng.</summary>
internal static class ModelConventions
{
    /// <summary>
    /// Lưu enum dạng chuỗi và chặn xóa dây chuyền. Gọi sau khi đã áp dụng cấu hình từng bảng.
    /// </summary>
    public static void ApplyConventions(this ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (type.IsEnum)
                {
                    property.SetProviderClrType(typeof(string));
                    property.SetMaxLength(30);
                }
            }

            foreach (var foreignKey in entity.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}
