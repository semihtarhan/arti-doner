using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ArtiDoner.Data;

/// <summary>
/// 'dotnet ef' komutlarının uygulamayı çalıştırmadan (ve seed tetiklemeden)
/// DbContext oluşturmasını sağlar.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<DonerDbContext>
{
    public DonerDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<DesignTimeDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection bulunamadı. dotnet user-secrets ile tanımlayın.");

        var options = new DbContextOptionsBuilder<DonerDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new DonerDbContext(options);
    }
}
