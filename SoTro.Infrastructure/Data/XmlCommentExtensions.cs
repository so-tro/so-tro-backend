using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SoTro.Domain.Common;

namespace SoTro.Infrastructure.Data;

/// <summary>Đưa ghi chú trong code thành comment của database.</summary>
internal static class XmlCommentExtensions
{
    /// <summary>
    /// Lấy ghi chú /// summary của entity và thuộc tính trong Domain làm comment cho bảng và cột.
    /// </summary>
    public static void ApplyXmlComments(this ModelBuilder modelBuilder)
    {
        // File SoTro.Domain.xml được sinh khi build và nằm cạnh SoTro.Domain.dll.
        var path = Path.ChangeExtension(typeof(AuditableEntity).Assembly.Location, ".xml");

        var summaries = XDocument.Load(path)
            .Descendants("member")
            .Where(member => member.Element("summary") is not null)
            .ToDictionary(
                member => member.Attribute("name")!.Value,
                member => member.Element("summary")!.Value.Trim());

        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            if (summaries.TryGetValue($"T:{entity.ClrType.FullName}", out var tableComment))
            {
                entity.SetComment(tableComment);
            }

            foreach (var property in entity.GetProperties())
            {
                // DeclaringType để lấy đúng ghi chú của thuộc tính kế thừa, ví dụ CreatedAt.
                var member = property.PropertyInfo;
                if (member is not null && summaries.TryGetValue(
                        $"P:{member.DeclaringType!.FullName}.{member.Name}", out var columnComment))
                {
                    property.SetComment(columnComment + DescribeEnum(property, summaries));
                }
            }
        }
    }

    /// <summary>
    /// Liệt kê ý nghĩa từng giá trị của cột kiểu enum. Trả về chuỗi rỗng nếu cột không phải enum.
    /// </summary>
    private static string DescribeEnum(IMutableProperty property, Dictionary<string, string> summaries)
    {
        var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        if (!type.IsEnum)
        {
            return string.Empty;
        }

        // Ghi theo đúng thứ được lưu trong database: tên nếu lưu dạng chuỗi, ngược lại là số.
        var storedAsText = property.GetProviderClrType() == typeof(string);

        var values = Enum.GetNames(type).Select(name =>
        {
            var stored = storedAsText ? name : Convert.ToInt64(Enum.Parse(type, name)).ToString();
            var meaning = summaries.GetValueOrDefault($"F:{type.FullName}.{name}", name);
            return $"{stored} = {meaning}";
        });

        return $" Giá trị: {string.Join("; ", values)}.";
    }
}
