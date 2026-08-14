using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;


/// Defines how AssetRequest is stored in SQL Server,
/// including its columns, indexes and relationships.

public sealed class AssetRequestConfiguration
    : IEntityTypeConfiguration<AssetRequest>
{
    public void Configure(
        EntityTypeBuilder<AssetRequest> builder)
    {
        // Maps the entity to the AssetRequests table.
        builder.ToTable("AssetRequests");

        // Configures the primary key.
        builder.HasKey(request =>
            request.Id);

        builder.Property(request =>
                request.Id)
            .ValueGeneratedOnAdd();

        // User-friendly number such as AR-2026-00001.
        builder.Property(request =>
                request.RequestNumber)
            .HasMaxLength(30)
            .IsRequired();

        // Every request must have a unique request number.
        builder.HasIndex(request =>
                request.RequestNumber)
            .IsUnique();

        // Stores the application user's Identity ID.
        builder.Property(request =>
                request.RequestedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        // Stores the employee's business identifier.
        builder.Property(request =>
                request.EmployeeId)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(request =>
                request.DepartmentId)
            .IsRequired();

        // EF Core stores enums as integers by default.
        builder.Property(request =>
                request.Category)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(request =>
                request.Priority)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(request =>
                request.Status)
            .HasConversion<int>()
            .IsRequired();

        // Nullable because drafts and completed requests
        // may not currently belong to an approval stage.
        builder.Property(request =>
                request.CurrentApprovalStage)
            .HasConversion<int>();

        // Stores the stage where a returned request
        // must continue after correction.
        builder.Property(request =>
                request.ReturnToStage)
            .HasConversion<int>();

        builder.Property(request =>
                request.PreferredModel)
            .HasMaxLength(150);

        builder.Property(request =>
                request.BusinessJustification)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(request =>
                request.SubmittedAtUtc)
            .HasColumnType("datetime2");

        builder.Property(request =>
                request.AssignedAtUtc)
            .HasColumnType("datetime2");

        builder.Property(request =>
                request.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(request =>
                request.UpdatedAtUtc)
            .HasColumnType("datetime2");

        // One Department can have many AssetRequests.
        // Restrict protects historical requests if someone
        // attempts to delete a department.
        builder.HasOne(request =>
                request.Department)
            .WithMany(department =>
                department.AssetRequests)
            .HasForeignKey(request =>
                request.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // A request may eventually be connected to one
        // physical asset. An asset isn't selected initially.
        //
        // WithMany() is used because the existing Asset entity
        // currently has no AssetRequests collection.
        builder.HasOne(request =>
                request.AssignedAsset)
            .WithMany()
            .HasForeignKey(request =>
                request.AssignedAssetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Prevents the same physical asset from being assigned
        // to more than one asset request.
        builder.HasIndex(request =>
                request.AssignedAssetId)
            .IsUnique()
            .HasFilter(
                "[AssignedAssetId] IS NOT NULL");

        // Helps load an employee's requests efficiently.
        builder.HasIndex(request =>
            request.RequestedByUserId);

        // Supports department-based filtering and approval lists.
        builder.HasIndex(request =>
            request.DepartmentId);

        // Supports QuickGrid status filtering.
        builder.HasIndex(request =>
            request.Status);

        // Supports the "My Approvals" queue.
        builder.HasIndex(request =>
            request.CurrentApprovalStage);

        // Supports sorting and date-range reports.
        builder.HasIndex(request =>
            request.SubmittedAtUtc);

        // Common combined filter used by approvers:
        // Department + current status.
        builder.HasIndex(request => new
        {
            request.DepartmentId,
            request.Status
        });
    }
}