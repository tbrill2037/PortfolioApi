using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Entities.Email;
using Portfolio.Infra.Identity;

namespace Portfolio.Infra.Data;

/// <summary>
/// Represents the application's Entity Framework database context.
/// </summary>
public sealed class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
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

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> dbContextOptions)
        : base(dbContextOptions)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EmailMessageEntity>(entity =>
        {
            entity.HasMany(e => e.Events)
                .WithOne(e => e.EmailMessage)
                .HasForeignKey(e => e.EmailMessageId)
                .OnDelete(DeleteBehavior.Cascade);

            // Provider message IDs identify accepted email requests and are unique.
            entity.HasIndex(x => x.ProviderMessageId)
                .IsUnique()
                .HasFilter($"\"{nameof(EmailMessageEntity.ProviderMessageId)}\" IS NOT NULL");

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

            entity.HasIndex(x => x.CorrelationId);

            // Identify relationship with campaigns.
            entity.HasOne(x => x.Campaign)
                .WithMany(x => x.EmailMessages)
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.CampaignId);
        });

        modelBuilder.Entity<EmailCampaignEntity>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.TemplateKey)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.TemplateData)
                .HasColumnType("jsonb")
                .IsRequired(false);
        });

        modelBuilder.Entity<EmailCampaignRecipientEntity>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.CampaignId, x.UserId
            })
            .IsUnique();

            entity.HasIndex(x => x.EmailMessageId)
                .IsUnique()
                .HasFilter($"\"{nameof(EmailCampaignRecipientEntity.EmailMessageId)}\" IS NOT NULL");

            entity.HasIndex(x => new { x.CampaignId, x.Status });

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
        });

        modelBuilder.Entity<UserEmailPreferenceEntity>(entity =>
        {
            entity.HasKey(x => x.UserId);

            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<UserEmailPreferenceEntity>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserEmailCategoryPreferenceEntity>(entity =>
        {
            entity.HasKey(x => new
            {
                x.UserId,
                x.Category
            });

            entity.Property(x => x.UserId)
                .IsRequired();

            entity.HasIndex(x => new
            {
                x.Category,
                x.IsOptedIn
            });

            entity.HasOne(x => x.Preference)
                .WithMany(x => x.CategoryPreferences)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmailConsentHistoryEntity>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Source)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ConsentVersion)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Category)
                .IsRequired(false);

            entity.HasIndex(x => new { x.UserId, x.CreatedUtc });

            entity.HasOne(x => x.Preference)
                .WithMany(x => x.ConsentHistory)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmailSuppressionEntity>(entity =>
        {
            entity.Property(x => x.NormalizedEmailAddress)
                .HasMaxLength(320)
                .IsRequired();

            entity.HasIndex(x => new
            {
                x.NormalizedEmailAddress,
                x.Reason
            }).IsUnique();
        });

        modelBuilder.Entity<EmailEventEntity>(entity =>
        {
            // Prevent duplicate records when the transport provider redelivers a notification.
            entity.HasIndex(x => x.TransportMessageId)
                .IsUnique()
                .HasFilter($"\"{nameof(EmailEventEntity.TransportMessageId)}\" IS NOT NULL");

            entity.HasIndex(x => x.EmailMessageId);
        });

        modelBuilder.Entity<EmailOutboxEntity>(entity =>
        {
            // Supports pending outbox processing and lock recovery.
            entity.HasIndex(x => new
            {
                x.ProcessedUtc,
                x.ProcessingLockUntilUtc,
                x.CreatedUtc
            });

            entity.HasIndex(x => x.EmailMessageId)
                .IsUnique();

            entity.HasIndex(x => x.ProcessingLockToken);
        });

        modelBuilder.Entity<EmailDeadLetterEntity>(entity =>
        {
            entity.HasIndex(x => x.EmailMessageId);

            entity.HasIndex(x => x.QueueMessageId)
                .IsUnique();
        });
    }
}