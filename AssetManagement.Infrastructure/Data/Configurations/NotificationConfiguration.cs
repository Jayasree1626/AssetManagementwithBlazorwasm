using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Data.Configurations;

/// <summary>
/// Defines how in-application notifications
/// are stored in SQL Server.
/// </summary>
public sealed class NotificationConfiguration
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(
        EntityTypeBuilder<Notification> builder)
    {
        // Maps the entity to the Notifications table.
        builder.ToTable("Notifications");

        // Configures the primary key.
        builder.HasKey(notification =>
            notification.Id);

        builder.Property(notification =>
                notification.Id)
            .ValueGeneratedOnAdd();

        // Stores AspNetUsers.Id of the notification recipient.
        builder.Property(notification =>
                notification.UserId)
            .HasMaxLength(450)
            .IsRequired();

        // Short notification heading.
        builder.Property(notification =>
                notification.Title)
            .HasMaxLength(200)
            .IsRequired();

        // Full notification message.
        builder.Property(notification =>
                notification.Message)
            .HasMaxLength(1000)
            .IsRequired();

        // AssetRequestId remains nullable because a future
        // notification may not be related to a request.
        builder.Property(notification =>
            notification.AssetRequestId);

        // A new notification is unread by default.
        builder.Property(notification =>
                notification.IsRead)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(notification =>
                notification.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(notification =>
                notification.ReadAtUtc)
            .HasColumnType("datetime2");

        // One AssetRequest can generate many notifications.
        // SetNull preserves a user's notification if the related
        // draft request is deleted.
        builder.HasOne(notification =>
                notification.AssetRequest)
            .WithMany(request =>
                request.Notifications)
            .HasForeignKey(notification =>
                notification.AssetRequestId)
            .OnDelete(DeleteBehavior.SetNull);

        // Used to display a user's unread notifications,
        // newest first.
        builder.HasIndex(notification => new
        {
            notification.UserId,
            notification.IsRead,
            notification.CreatedAtUtc
        });

        // Helps load notifications belonging to one request.
        builder.HasIndex(notification =>
            notification.AssetRequestId);
    }
}