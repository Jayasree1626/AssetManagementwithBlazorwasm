using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data;

public sealed class AssetManagementDbContext
    : IdentityDbContext<ApplicationUser>
{
    public AssetManagementDbContext(
        DbContextOptions<AssetManagementDbContext> options)
        : base(options)
    {
    }

    public DbSet<Asset> Assets =>
        Set<Asset>();

    public DbSet<RefreshToken> RefreshTokens =>
        Set<RefreshToken>();

    public DbSet<AssetTransfer> AssetTransfers =>
        Set<AssetTransfer>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AssetManagementDbContext).Assembly);

        modelBuilder.Entity<ApplicationUser>(
            user =>
            {
                user.Property(x => x.WindowsUserName)
                    .HasMaxLength(256);

                user.Property(x => x.EmployeeId)
                    .HasMaxLength(50);

                user.Property(x => x.Department)
                    .HasMaxLength(100);

                user.HasIndex(x => x.WindowsUserName)
                    .IsUnique()
                    .HasFilter(
                        "[WindowsUserName] IS NOT NULL");

                user.HasIndex(x => x.EmployeeId)
                    .IsUnique()
                    .HasFilter(
                        "[EmployeeId] IS NOT NULL");
            });
    }
}