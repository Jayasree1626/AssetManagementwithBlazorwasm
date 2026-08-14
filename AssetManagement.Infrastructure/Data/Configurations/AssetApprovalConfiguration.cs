using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;


/// Defines how approval-stage records are stored
/// for each asset request.

public sealed class AssetApprovalConfiguration
    : IEntityTypeConfiguration<AssetApproval>
{
    public void Configure(
        EntityTypeBuilder<AssetApproval> builder)
    {
        // Maps the entity to the AssetApprovals table.
        builder.ToTable("AssetApprovals");

        // Configures the primary key.
        builder.HasKey(approval =>
            approval.Id);

        builder.Property(approval =>
                approval.Id)
            .ValueGeneratedOnAdd();

        // Every approval must belong to an asset request.
        builder.Property(approval =>
                approval.AssetRequestId)
            .IsRequired();

        // Stores ReportingManager, LanManager, etc.
        // The enum is saved as an integer in SQL Server.
        builder.Property(approval =>
                approval.Stage)
            .HasConversion<int>()
            .IsRequired();

        // Controls the approval execution order.
        builder.Property(approval =>
                approval.Sequence)
            .IsRequired();

        // Stores the Identity ID from AspNetUsers.
        builder.Property(approval =>
                approval.ApproverUserId)
            .HasMaxLength(450)
            .IsRequired();

        // Stores Pending, Approved, Returned or Rejected
        // as an integer.
        builder.Property(approval =>
                approval.Decision)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(approval =>
                approval.Comments)
            .HasMaxLength(1000);

        builder.Property(approval =>
                approval.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(approval =>
                approval.ActionedAtUtc)
            .HasColumnType("datetime2");

        // One AssetRequest can contain many approval stages.
        builder.HasOne(approval =>
                approval.AssetRequest)
            .WithMany(request =>
                request.Approvals)
            .HasForeignKey(approval =>
                approval.AssetRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // A request can have only one configured record
        // for each approval stage in this initial workflow.
        builder.HasIndex(approval => new
        {
            approval.AssetRequestId,
            approval.Stage
        })
            .IsUnique();

        // Helps load all approvals waiting for a specific user.
        builder.HasIndex(approval => new
        {
            approval.ApproverUserId,
            approval.Decision
        });

        // Prevents duplicate sequence numbers
        // within the same request.
        builder.HasIndex(approval => new
        {
            approval.AssetRequestId,
            approval.Sequence
        })
            .IsUnique();
    }
}