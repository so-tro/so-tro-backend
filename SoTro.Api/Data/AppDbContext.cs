using Microsoft.EntityFrameworkCore;

namespace SoTro.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}