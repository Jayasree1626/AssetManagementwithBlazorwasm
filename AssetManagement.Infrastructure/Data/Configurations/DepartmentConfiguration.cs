using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

/// Defines how the Department entity is mapped
/// to the SQL Server Departments table.

public sealed class DepartmentConfiguration
    : IEntityTypeConfiguration<Department>
{
    public void Configure(
        EntityTypeBuilder<Department> builder)
    {
        // Specifies the SQL Server table name.
        builder.ToTable("Departments");

        // Configures Id as the primary key.
        builder.HasKey(department =>
            department.Id);

        // SQL Server generates the Id when a record is inserted.
        builder.Property(department =>
                department.Id)
            .ValueGeneratedOnAdd();

        // Department code is required and limited to 20 characters.
        // Examples: DEV, HR and FIN.
        builder.Property(department =>
                department.Code)
            .HasMaxLength(20)
            .IsRequired();

        // Department name is required and limited
        // to 100 characters.
        builder.Property(department =>
                department.Name)
            .HasMaxLength(100)
            .IsRequired();

        // A newly created department is active by default.
        builder.Property(department =>
                department.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Stores the database value as datetime2.
        builder.Property(department =>
                department.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        // No two departments can have the same code.
        builder.HasIndex(department =>
                department.Code)
            .IsUnique();

        // No two departments can have the same name.
        builder.HasIndex(department =>
                department.Name)
            .IsUnique();

        // One department can contain many asset requests.
        // AssetRequest.DepartmentId stores the foreign key.
       


        // One department can contain many approver mappings.
        builder.HasMany(department =>
                department.Approvers)
            .WithOne(approver =>
                approver.Department)
            .HasForeignKey(approver =>
                approver.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}