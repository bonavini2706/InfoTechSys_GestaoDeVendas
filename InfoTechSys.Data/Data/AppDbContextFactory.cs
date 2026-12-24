using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InfoTechSys.Data.Data;

public class AppDbContextFactory
    : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();

        options.UseSqlServer(
            @"Server=(localdb)\MSSQLLocalDB;Database=InfoTechSysDB;Trusted_Connection=True;TrustServerCertificate=True;");

        return new AppDbContext(options.Options);
    }
}