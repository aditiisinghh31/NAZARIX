using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Nazarix.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core migration tooling so migrations can be scaffolded
/// without requiring live database secrets in source-controlled configuration files.
/// </summary>
public sealed class NazarixDbContextFactory : IDesignTimeDbContextFactory<NazarixDbContext>
{
    public NazarixDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Nazarix")
            ?? "Server=localhost,1433;Database=Nazarix;Trusted_Connection=False;Encrypt=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<NazarixDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new NazarixDbContext(optionsBuilder.Options);
    }
}
