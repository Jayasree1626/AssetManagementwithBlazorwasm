using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

/// <summary>
/// Defines how request comments are stored in SQL Server.
/// </summary>
public sealed class AssetRequestCommentConfiguration
    : IEntityTypeConfiguration<AssetRequestComment>
{
    public void Configure(
        EntityTypeBuilder<AssetRequestComment> builder)
    {
        // Maps this entity to the AssetRequestComments table.
        builder.ToTable("AssetRequestComments");

        // Configures the primary key.
        builder.HasKey(comment =>
            comment.Id);

        builder.Property(comment =>
                comment.Id)
            .ValueGeneratedOnAdd();

        // Every comment must belong to an asset request.
        builder.Property(comment =>
                comment.AssetRequestId)
            .IsRequired();

        // Stores AspNetUsers.Id of the person
        // who created the comment.
        builder.Property(comment =>
                comment.CreatedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        // A comment must contain text.
        builder.Property(comment =>
                comment.Comment)
            .HasMaxLength(2000)
            .IsRequired();

        // false = entered manually by a user
        // true  = generated automatically by the workflow
        builder.Property(comment =>
                comment.IsSystemComment)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(comment =>
                comment.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        // One asset request can have many comments.
        builder.HasOne(comment =>
                comment.AssetRequest)
            .WithMany(request =>
                request.Comments)
            .HasForeignKey(comment =>
                comment.AssetRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // Helps load comments for a request
        // in chronological order.
        builder.HasIndex(comment => new
        {
            comment.AssetRequestId,
            comment.CreatedAtUtc
        });

        // Helps find comments added by a particular user.
        builder.HasIndex(comment =>
            comment.CreatedByUserId);
    }
}