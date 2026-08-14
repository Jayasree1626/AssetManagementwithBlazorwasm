using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

/// <summary>
/// Configures which application user handles an approval stage
/// for a particular department.
/// </summary>
public sealed class DepartmentApproverConfiguration
    : IEntityTypeConfiguration<DepartmentApprover>
{
    public void Configure(
        EntityTypeBuilder<DepartmentApprover> builder)
    {
        // Maps the entity to the DepartmentApprovers table.
        builder.ToTable("DepartmentApprovers");

        // Configures the primary key.
        builder.HasKey(approver =>
            approver.Id);

        builder.Property(approver =>
                approver.Id)
            .ValueGeneratedOnAdd();

        // Every approver mapping belongs to a department.
        builder.Property(approver =>
                approver.DepartmentId)
            .IsRequired();

        // Stores ReportingManager or LanManager as an integer.
        builder.Property(approver =>
                approver.Stage)
            .HasConversion<int>()
            .IsRequired();

        // Stores the related AspNetUsers.Id value.
        builder.Property(approver =>
                approver.ApproverUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(approver =>
                approver.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(approver =>
                approver.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        // One department can contain many approval mappings.
        builder.HasOne(approver =>
                approver.Department)
            .WithMany(department =>
                department.Approvers)
            .HasForeignKey(approver =>
                approver.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // For this learning workflow, one department has
        // only one configured approver for each stage.
        builder.HasIndex(approver => new
        {
            approver.DepartmentId,
            approver.Stage
        })
            .IsUnique();

        // Helps locate all department-stage mappings
        // assigned to a particular application user.
        builder.HasIndex(approver =>
            approver.ApproverUserId);
    }
}