using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

/// <summary>
/// Defines how request audit-history records are stored.
/// Audit rows preserve important workflow transitions.
/// </summary>
public sealed class AssetRequestAuditConfiguration
    : IEntityTypeConfiguration<AssetRequestAudit>
{
    public void Configure(
        EntityTypeBuilder<AssetRequestAudit> builder)
    {
        // Maps the entity to the AssetRequestAudits table.
        builder.ToTable("AssetRequestAudits");

        // Configures the primary key.
        builder.HasKey(audit =>
            audit.Id);

        builder.Property(audit =>
                audit.Id)
            .ValueGeneratedOnAdd();

        // Every audit record belongs to a request.
        builder.Property(audit =>
                audit.AssetRequestId)
            .IsRequired();

        // Examples: Created, Submitted, Approved,
        // Returned, Resubmitted, Rejected and Assigned.
        builder.Property(audit =>
                audit.Action)
            .HasMaxLength(50)
            .IsRequired();

        // OldStatus can be null for the initial creation action.
        builder.Property(audit =>
                audit.OldStatus)
            .HasConversion<int>();

        builder.Property(audit =>
                audit.NewStatus)
            .HasConversion<int>()
            .IsRequired();

        // Stores the AspNetUsers.Id value of the user
        // who performed this action.
        builder.Property(audit =>
                audit.PerformedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(audit =>
                audit.Details)
            .HasMaxLength(2000);

        builder.Property(audit =>
                audit.PerformedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        // One request can contain many audit records.
        builder.HasOne(audit =>
                audit.AssetRequest)
            .WithMany(request =>
                request.AuditHistory)
            .HasForeignKey(audit =>
                audit.AssetRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // Supports loading a request timeline efficiently.
        builder.HasIndex(audit => new
        {
            audit.AssetRequestId,
            audit.PerformedAtUtc
        });

        // Supports reports such as:
        // "How many requests were approved this month?"
        builder.HasIndex(audit => new
        {
            audit.Action,
            audit.PerformedAtUtc
        });

        // Supports audit searches by the user
        // who performed an action.
        builder.HasIndex(audit =>
            audit.PerformedByUserId);
    }
}