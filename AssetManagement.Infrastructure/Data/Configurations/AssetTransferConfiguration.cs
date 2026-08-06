using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

public sealed class AssetTransferConfiguration
    : IEntityTypeConfiguration<AssetTransfer>
{
    public void Configure(
        EntityTypeBuilder<AssetTransfer> builder)
    {
        builder.ToTable("AssetTransfers");

        builder.HasKey(transfer =>
            transfer.Id);

        builder.Property(transfer =>
                transfer.Id)
            .ValueGeneratedOnAdd();

        builder.Property(transfer =>
                transfer.AssetId)
            .IsRequired();

        builder.HasIndex(transfer =>
            transfer.AssetId);

        builder.Property(transfer =>
                transfer.FromUserId)
            .HasMaxLength(450);

        builder.Property(transfer =>
                transfer.ToUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasIndex(transfer =>
            transfer.ToUserId);

        builder.Property(transfer =>
                transfer.FromLocation)
            .HasMaxLength(150);

        builder.Property(transfer =>
                transfer.ToLocation)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(transfer =>
                transfer.TransferredAtUtc)
            .IsRequired();

        builder.Property(transfer =>
                transfer.TransferredByUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(transfer =>
                transfer.Notes)
            .HasMaxLength(500);
    }
}