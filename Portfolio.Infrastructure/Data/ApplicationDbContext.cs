using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Entities.Email;
using Portfolio.Domain.Entities.Monitoring;
using Portfolio.Infra.Identity;

namespace Portfolio.Infra.Data;

/// <summary>
/// Represents the application's Entity Framework database context.
/// </summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> dbContextOptions)
    : IdentityDbContext<ApplicationUser>(dbContextOptions)
{
    // Email entities
    public DbSet<EmailMessageEntity> EmailMessages { get; set; }
    public DbSet<EmailCampaignEntity> EmailCampaigns { get; set; }
    public DbSet<EmailCampaignRecipientEntity> EmailCampaignRecipients { get; set; }
    public DbSet<UserEmailPreferenceEntity> UserEmailPreferences { get; set; }
    public DbSet<UserEmailCategoryPreferenceEntity> UserEmailCategoryPreferences { get; set; }
    public DbSet<EmailConsentHistoryEntity> EmailConsentHistory { get; set; }
    public DbSet<EmailSuppressionEntity> EmailSuppressions { get; set; }
    public DbSet<EmailRequestEntity> EmailRequests { get; set; }
    public DbSet<EmailEventEntity> EmailEvents { get; set; }
    public DbSet<EmailOutboxEntity> EmailOutboxes { get; set; }
    public DbSet<EmailDeadLetterEntity> EmailDeadLetters { get; set; }

    // Monitoring entities
    public DbSet<ApiRequestMetricEntity> ApiRequestMetrics { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EmailMessageEntity>(entity =>
        {
            // Relationships
            // Identify relationship with events and campaigns
            entity.HasMany(e => e.Events)
                .WithOne(e => e.EmailMessage)
                .HasForeignKey(e => e.EmailMessageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Campaign)
                .WithMany(x => x.EmailMessages)
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique indexes
            // Provider message IDs identify accepted email requests and are unique.
            entity.HasIndex(x => x.ProviderMessageId)
                .IsUnique()
                .HasFilter($"\"{nameof(EmailMessageEntity.ProviderMessageId)}\" IS NOT NULL");

            // Processing indexes
            // Supports processing lock recovery and worker queries.
            entity.HasIndex(x => new
            {
                x.Status,
                x.ProcessingLockUntilUtc,
            });

            // Supports retry processing.
            entity.HasIndex(x => new
            {
                x.Status,
                x.LastAttemptUtc,
            });

            // Lookup indexes
            entity.HasIndex(x => x.CorrelationId);

            entity.HasIndex(x => x.CampaignId);
        });

        modelBuilder.Entity<EmailCampaignEntity>(entity =>
        {
            // Configure database column types and nullability.

            entity.Property(x => x.Name)
                .HasMaxLength(200);

            entity.Property(x => x.TemplateKey)
                .HasMaxLength(100);

            entity.Property(x => x.TemplateData)
                .HasColumnType("jsonb")
                .IsRequired(false);
        });

        modelBuilder.Entity<EmailCampaignRecipientEntity>(entity =>
        {
            // Relationships
            // Identify relationship with users, campaigns, and email messages.
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Campaign)
                .WithMany(x => x.Recipients)
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.EmailMessage)
                .WithOne()
                .HasForeignKey<EmailCampaignRecipientEntity>(x => x.EmailMessageId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique indexes
            // Prevent duplicate users for the same campaign.
            entity.HasIndex(x => new
            {
                x.CampaignId, x.UserId
            })
            .IsUnique();

            // Ensure an email message is associated with at most one campaign recipient.
            entity.HasIndex(x => x.EmailMessageId)
                .IsUnique()
                .HasFilter($"\"{nameof(EmailCampaignRecipientEntity.EmailMessageId)}\" IS NOT NULL");

            // Lookup indexes
            entity.HasIndex(x => new {
                x.CampaignId, x.Status 
            });
        });

        modelBuilder.Entity<UserEmailPreferenceEntity>(entity =>
        {
            // Relationships
            // Identify relationship with users and global preferences.
            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<UserEmailPreferenceEntity>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure UserId as the primary key.
            entity.HasKey(x => x.UserId);
        });

        modelBuilder.Entity<UserEmailCategoryPreferenceEntity>(entity =>
        {
            // Relationships
            // Associate each category preference with its user's global email preferences.
            entity.HasOne(x => x.Preference)
                .WithMany(x => x.CategoryPreferences)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure the composite primary key
            entity.HasKey(x => new
            {
                x.UserId,
                x.Category
            });

            // Lookup indexes
            // Support queries filtering category preferences by category and opt-in status.
            entity.HasIndex(x => new
            {
                x.Category,
                x.IsOptedIn
            });
        });

        modelBuilder.Entity<EmailConsentHistoryEntity>(entity =>
        {
            // Relationships
            // Identify relationship with users and preferences.
            entity.HasOne(x => x.Preference)
                .WithMany(x => x.ConsentHistory)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Lookup indexes
            entity.HasIndex(x => new { x.UserId, x.CreatedUtc });

            // Configure database column lengths and nullability.
            entity.Property(x => x.Source)
                .HasMaxLength(100);

            entity.Property(x => x.ConsentVersion)
                .HasMaxLength(100)
                .IsRequired();
        });

        modelBuilder.Entity<EmailSuppressionEntity>(entity =>
        {
            // Unique indexes
            // Prevent duplicate suppression records for the same email address and reason
            entity.HasIndex(x => new
            {
                x.NormalizedEmailAddress,
                x.Reason
            }).IsUnique();

            // Configure database column lengths and nullability.
            entity.Property(x => x.NormalizedEmailAddress)
                .HasMaxLength(320)
                .IsRequired();
        });

        modelBuilder.Entity<EmailEventEntity>(entity =>
        {
            // Unique indexes
            // Prevent duplicate event records when the transport provider redelivers a notification.
            entity.HasIndex(x => x.TransportMessageId)
                .IsUnique()
                .HasFilter($"\"{nameof(EmailEventEntity.TransportMessageId)}\" IS NOT NULL");

            // Lookup indexes
            // Optimize queries retrieving events by email message.
            entity.HasIndex(x => x.EmailMessageId);
        });

        modelBuilder.Entity<EmailOutboxEntity>(entity =>
        {
            // Processing indexes
            // Supports pending outbox processing and lock recovery.
            entity.HasIndex(x => new
            {
                x.ProcessedUtc,
                x.ProcessingLockUntilUtc,
                x.CreatedUtc
            });

            // Unique indexes
            // Ensure each email message has only one outbox record.
            entity.HasIndex(x => x.EmailMessageId)
                .IsUnique();

            // Lookup indexes
            // Support locating outbox records by processing lock token.
            entity.HasIndex(x => x.ProcessingLockToken);
        });

        modelBuilder.Entity<EmailDeadLetterEntity>(entity =>
        {
            // Unique indexes
            // Prevent duplicate dead-letter records for the same queue message.
            entity.HasIndex(x => x.QueueMessageId)
                .IsUnique();

            // Lookup indexes
            // Optimize queries retrieving dead-letter records by email message.
            entity.HasIndex(x => x.EmailMessageId);
        });

        modelBuilder.Entity<ApiRequestMetricEntity>(entity =>
        {
            // Confirms the composite primary key and provides necessary index for lookup/updates
            entity.HasKey(x => new
            {
                x.TimeBucketUtc,
                x.Route,
                x.Method,
                x.StatusCode
            });

            // Configure database column lengths and nullability
            entity.Property(x => x.Route)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.Method)
                .HasMaxLength(10)
                .IsRequired();
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UpdateAuditTimestamps();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        UpdateAuditTimestamps();

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void UpdateAuditTimestamps()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Property(x => x.CreatedUtc).CurrentValue = utcNow;
                    entry.Property(x => x.ModifiedUtc).CurrentValue = null;
                    break;

                case EntityState.Modified:
                    entry.Property(x => x.CreatedUtc).IsModified = false;
                    entry.Property(x => x.ModifiedUtc).CurrentValue = utcNow;
                    break;
            }
        }
    }
}
