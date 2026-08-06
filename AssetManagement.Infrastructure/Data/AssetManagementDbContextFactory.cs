using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace AssetManagement.Infrastructure.Data;

public sealed class AssetManagementDbContextFactory
    : IDesignTimeDbContextFactory<AssetManagementDbContext>
{
    public AssetManagementDbContext CreateDbContext(string[] args)
    {
        var basePath = Directory.GetCurrentDirectory();
        var apiProjectPath = Path.Combine(
            basePath,
            "..",
            "AssetManagement.Api");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.Exists(apiProjectPath)
                ? apiProjectPath
                : basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString(
            "AssetManagementDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'AssetManagementDatabase' was not found.");

        var optionsBuilder =
            new DbContextOptionsBuilder<AssetManagementDbContext>();

        optionsBuilder.UseSqlServer(connectionString);

        return new AssetManagementDbContext(optionsBuilder.Options);
    }
}
