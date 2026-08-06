using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

public sealed class AssetConfiguration
    : IEntityTypeConfiguration<Asset>
{
    public void Configure(
        EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("Assets");

        builder.HasKey(asset => asset.Id);

        builder.Property(asset => asset.Id)
            .ValueGeneratedOnAdd();

        builder.Property(asset => asset.AssetTag)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(asset => asset.AssetTag)
            .IsUnique();

        builder.Property(asset => asset.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(asset => asset.Category)
            .IsRequired();

        builder.Property(asset => asset.Status)
            .IsRequired();

        builder.Property(asset => asset.SerialNumber)
            .HasMaxLength(100);

        builder.Property(asset => asset.Manufacturer)
            .HasMaxLength(100);

        builder.Property(asset => asset.Model)
            .HasMaxLength(100);

        builder.Property(asset => asset.PurchasePrice)
            .HasPrecision(18, 2);

        builder.Property(asset => asset.Location)
            .HasMaxLength(150);
        builder.Property(asset => asset.AssignedToUserId)
    .HasMaxLength(450);

        builder.HasIndex(asset =>
            asset.AssignedToUserId);

        builder.HasMany(asset =>
                asset.TransferHistory)
            .WithOne(transfer =>
                transfer.Asset)
            .HasForeignKey(transfer =>
                transfer.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(asset => asset.CreatedAtUtc)
            .IsRequired();

        builder.Property(asset => asset.CreatedByUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(asset => asset.UpdatedByUserId)
            .HasMaxLength(450);
    }
}