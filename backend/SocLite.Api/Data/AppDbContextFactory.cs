using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SocLite.Api.Data;

/// <summary>
/// Factory usada apenas em tempo de design (ferramentas EF Core / migrations).
/// Evita executar o Program.cs durante 'dotnet ef'. A criação da migration não
/// exige conexão real ao banco; usa-se um fallback quando a env var não está setada.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=soclite;Username=soclite;Password=postgres";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
