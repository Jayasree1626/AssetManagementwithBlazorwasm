using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;


namespace AssetManagement.Infrastructure.Data;

public sealed class AssetManagementDbContext
    : IdentityDbContext<ApplicationUser>
{

    public DbSet<RefreshToken> RefreshTokens =>
    Set<RefreshToken>();
    public AssetManagementDbContext(
        DbContextOptions<AssetManagementDbContext> options)
        : base(options)
    {
    }

    public DbSet<Asset> Assets => Set<Asset>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AssetManagementDbContext).Assembly);
    }

    public DbSet<AssetTransfer> AssetTransfers =>
    Set<AssetTransfer>();
}