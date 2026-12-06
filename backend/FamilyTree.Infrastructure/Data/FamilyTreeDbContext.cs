using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace FamilyTree.Infrastructure.Data;

public class FamilyTreeDbContext : DbContext
{
    private readonly ICurrentUserService? _currentUserService;

    public FamilyTreeDbContext(DbContextOptions<FamilyTreeDbContext> options, ICurrentUserService? currentUserService = null) : base(options)
    {
        _currentUserService = currentUserService;
    }

    public DbSet<Family> Families { get; set; }
    public DbSet<Person> Persons { get; set; }
    public DbSet<PersonRelationship> Relationships { get; set; }
    public DbSet<Address> Addresses { get; set; }
    public DbSet<Document> Documents { get; set; }
    public DbSet<FamilyEvent> FamilyEvents { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<FamilyTree.Domain.Entities.UserRole> UserRoles { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<Marriage> Marriages { get; set; }
    public DbSet<PersonFamilyMembership> PersonFamilyMemberships { get; set; }
    public DbSet<PersonName> PersonNames { get; set; }
    public DbSet<Location> Locations { get; set; }
    public DbSet<Media> Media { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<FamilySharing> FamilySharings { get; set; }
    public DbSet<FamilyContribution> FamilyContributions { get; set; }
    public DbSet<RelationshipTypeDefinition> RelationshipTypes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Family>(entity =>
        {
            entity.ToTable("Families");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.FamilyName).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.FamilyCode).IsRequired().HasMaxLength(30);
            entity.Property(e => e.OwnerId).IsRequired();
            entity.Property(e => e.TimeZoneId).IsRequired().HasMaxLength(100).HasDefaultValue("UTC");
            entity.Property(e => e.Origin).HasMaxLength(100);
            entity.Property(e => e.Country).HasMaxLength(100);
            entity.Property(e => e.Region).HasMaxLength(100);
            entity.Property(e => e.IsPrivate).HasDefaultValue(true);
            entity.HasIndex(e => e.OwnerId);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);
            entity.HasIndex(e => e.FamilyName);
            entity.HasIndex(e => e.FamilyCode).IsUnique();
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.TokenHash).IsRequired().HasMaxLength(64);
            entity.Property(e => e.ReplacedByTokenHash).HasMaxLength(64);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);
            entity.HasIndex(e => e.TokenHash).IsUnique();
            entity.HasIndex(e => new { e.UserId, e.SessionId });
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.ToTable("Persons");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.FamilyId).HasColumnName("FamilyId");
            entity.Property(e => e.BirthFamilyId).HasColumnName("BirthFamilyId");
            entity.Property(e => e.OriginalFamilyId).HasColumnName("OriginalFamilyId");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.MiddleName).HasMaxLength(50);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Visibility).HasDefaultValue(FamilyTree.Domain.Enums.PersonVisibility.FamilyOnly);
            entity.Property(e => e.DateOfBirthPrecision).HasDefaultValue(DatePrecision.Exact);
            entity.Property(e => e.DateOfDeathPrecision).HasDefaultValue(DatePrecision.Exact);
            entity.Property(e => e.IsDeceased).HasDefaultValue(false);
            entity.Property(e => e.HideDateOfBirth).HasDefaultValue(false);
            entity.Property(e => e.HidePhone).HasDefaultValue(false);
            entity.Property(e => e.HideEmail).HasDefaultValue(false);
            entity.Property(e => e.HideAddress).HasDefaultValue(false);
            entity.Property(e => e.HideDocuments).HasDefaultValue(false);
            entity.Property(e => e.HideProfile).HasDefaultValue(false);
            entity.Property(e => e.PlaceOfBirth).HasMaxLength(200);
            entity.Property(e => e.PlaceOfDeath).HasMaxLength(200);
            entity.Property(e => e.Biography).HasMaxLength(4000);
            entity.Property(e => e.Occupation).HasMaxLength(200);
            entity.Property(e => e.Education).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Family)
                .WithMany(f => f.Members)
                .HasForeignKey(e => e.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Names)
                .WithOne(n => n.Person)
                .HasForeignKey(n => n.PersonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.FamilyMemberships)
                .WithOne(m => m.Person)
                .HasForeignKey(m => m.PersonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.FirstName, e.LastName });
            entity.HasIndex(e => e.FamilyId);
            entity.HasIndex(e => e.LastName).HasDatabaseName("IX_Persons_LastName");
            entity.HasIndex(e => e.DateOfBirth).HasDatabaseName("IX_Persons_DateOfBirth");
            entity.HasIndex(e => e.IsAlive).HasDatabaseName("IX_Persons_IsLiving");
        });

        modelBuilder.Entity<PersonRelationship>(entity =>
        {
            entity.ToTable("Relationships");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.Category).HasDefaultValue(RelationshipCategory.Legacy);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Person)
                .WithMany(p => p.RelationshipsAsSource)
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.RelatedPerson)
                .WithMany(p => p.RelationshipsAsTarget)
                .HasForeignKey(e => e.RelatedPersonId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(e => e.PersonId).HasDatabaseName("IX_PR_FromPersonId");
            entity.HasIndex(e => e.RelatedPersonId).HasDatabaseName("IX_PR_ToPersonId");
            entity.HasIndex(e => e.RelationshipType).HasDatabaseName("IX_PR_RelationshipTypeId");
            entity.HasIndex(e => new { e.PersonId, e.RelatedPersonId, e.Category, e.Subtype })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0 AND [Category] > 0");
        });

        modelBuilder.Entity<RelationshipTypeDefinition>(entity =>
        {
            entity.ToTable("RelationshipTypes");
            entity.HasKey(e => e.RelationshipTypeId);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsDirectional).HasDefaultValue(true);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<PersonFamilyMembership>(entity =>
        {
            entity.ToTable("PersonFamilyMemberships");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.MembershipType).HasDefaultValue(MembershipType.Lineage);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Person)
                .WithMany()
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.Family)
                .WithMany()
                .HasForeignKey(e => e.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.FamilyId, e.PersonId });
            entity.HasIndex(e => e.FamilyId);
            entity.HasIndex(e => new { e.PersonId, e.FamilyId, e.MembershipType });
            entity.HasIndex(e => e.PersonId)
                .IsUnique()
                .HasFilter("[IsPrimary] = 1");
        });

        modelBuilder.Entity<PersonName>(entity =>
        {
            entity.ToTable("PersonNames");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.MiddleName).HasMaxLength(50);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.NameType).HasDefaultValue(NameType.BirthName);
            entity.Property(e => e.IsCurrent).HasDefaultValue(false);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Person)
                .WithMany()
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.PersonId);
            entity.HasIndex(e => e.IsCurrent);
            entity.HasIndex(e => new { e.PersonId, e.NameType, e.IsCurrent });
        });

        modelBuilder.Entity<Address>(entity =>
        {
            entity.ToTable("Addresses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.AddressLine1).IsRequired().HasMaxLength(100);
            entity.Property(e => e.AddressLine2).HasMaxLength(100);
            entity.Property(e => e.City).IsRequired().HasMaxLength(50);
            entity.Property(e => e.State).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Country).IsRequired().HasMaxLength(50);
            entity.Property(e => e.PostalCode).IsRequired().HasMaxLength(20);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Person)
                .WithMany(p => p.Addresses)
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Document>(entity =>
        {
            entity.ToTable("Documents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.DocumentName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.DocumentType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(100).HasDefaultValue("Other");
            entity.Property(e => e.FilePath).IsRequired();
            entity.Property(e => e.ContentType).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.VersionNumber).HasDefaultValue(1);
            entity.Property(e => e.IsCurrent).HasDefaultValue(true);
            entity.Property(e => e.AccessLevel).HasDefaultValue(FamilyTree.Domain.Enums.DocumentAccessLevel.FamilyOnly);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Person)
                .WithMany(p => p.Documents)
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.DocumentGroupId, e.VersionNumber }).IsUnique();
            entity.HasIndex(e => new { e.PersonId, e.IsCurrent });
        });

        modelBuilder.Entity<FamilyEvent>(entity =>
        {
            entity.ToTable("FamilyEvents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.EventType).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(200);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Family)
                .WithMany()
                .HasForeignKey(e => e.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Person)
                .WithMany()
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.LocationEntity)
                .WithMany()
                .HasForeignKey(e => e.LocationId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(e => new { e.FamilyId, e.EventDate });
            entity.HasIndex(e => new { e.PersonId, e.EventType });
            entity.HasIndex(e => e.FamilyId).HasDatabaseName("IX_FE_FamilyId");
            entity.HasIndex(e => e.PersonId).HasDatabaseName("IX_FE_PersonId");
            entity.HasIndex(e => e.EventDate).HasDatabaseName("IX_FE_EventDate");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("UserId");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.SecurityStamp).IsRequired().HasMaxLength(64);
            entity.Property(e => e.FailedLoginAttempts).HasDefaultValue(0);
            entity.Property(e => e.EmailConfirmed).HasDefaultValue(false);
            entity.Property(e => e.EmailNotificationsEnabled).HasDefaultValue(true);
            entity.Property(e => e.PushNotificationsEnabled).HasDefaultValue(true);
            entity.Property(e => e.BirthdayRemindersEnabled).HasDefaultValue(true);
            entity.Property(e => e.AnniversaryRemindersEnabled).HasDefaultValue(true);
            entity.Property(e => e.PreferredLanguage).IsRequired().HasMaxLength(5).HasDefaultValue("en");
            entity.Property(e => e.EmailVerificationTokenHash).HasMaxLength(64);
            entity.Property(e => e.PasswordResetTokenHash).HasMaxLength(64);
            entity.HasIndex(e => e.EmailVerificationTokenHash).IsUnique().HasFilter("[EmailVerificationTokenHash] IS NOT NULL");
            entity.HasIndex(e => e.PasswordResetTokenHash).IsUnique().HasFilter("[PasswordResetTokenHash] IS NOT NULL");
            entity.HasIndex(e => e.LockoutEnd);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasMany(e => e.UserRoles)
                .WithOne(ur => ur.User)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("RoleId");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasMany(e => e.UserRoles)
                .WithOne(ur => ur.Role)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<FamilyTree.Domain.Entities.UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("UserRoleId");
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasIndex(e => new { e.UserId, e.RoleId }).IsUnique();
        });

        // Marriage configuration
        modelBuilder.Entity<Marriage>(entity =>
        {
            entity.ToTable("Marriages");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.MarriagePlace).HasMaxLength(200);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Family)
                .WithMany(f => f.Marriages)
                .HasForeignKey(e => e.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Person1)
                .WithMany()
                .HasForeignKey(e => e.Person1Id)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.Person2)
                .WithMany()
                .HasForeignKey(e => e.Person2Id)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(e => new { e.Person1Id, e.Person2Id });
        });

        // Location configuration
        modelBuilder.Entity<Location>(entity =>
        {
            entity.ToTable("Locations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.LocationName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.Village).HasMaxLength(100);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.Country).HasMaxLength(100);
            entity.Property(e => e.LocationType).HasMaxLength(50);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Family)
                .WithMany(f => f.Locations)
                .HasForeignKey(e => e.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Person)
                .WithMany(p => p.Locations)
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(e => e.PersonId);
        });

        // Media configuration
        modelBuilder.Entity<Media>(entity =>
        {
            entity.ToTable("Media");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FilePath).IsRequired();
            entity.Property(e => e.ThumbnailPath).HasMaxLength(500);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.AlbumName).HasMaxLength(150);
            entity.Property(e => e.LocationName).HasMaxLength(200);
            entity.Property(e => e.Tags).HasMaxLength(500);
            entity.Property(e => e.UploadedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Family)
                .WithMany(f => f.Media)
                .HasForeignKey(e => e.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Person)
                .WithMany(p => p.Media)
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(e => new { e.FamilyId, e.PersonId });
        });

        // Notification configuration
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Message).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.RelatedEntityType).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.UserId, e.IsRead });
            entity.HasIndex(e => new { e.UserId, e.NotificationType, e.RelatedEntityId, e.OccurrenceDate })
                .IsUnique()
                .HasFilter("[RelatedEntityId] IS NOT NULL AND [OccurrenceDate] IS NOT NULL");
        });

        // AuditLog configuration
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.EntityName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.OldValues).HasMaxLength(4000);
            entity.Property(e => e.NewValues).HasMaxLength(4000);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(e => new { e.UserId, e.EntityName, e.ChangeDate });
        });

        modelBuilder.Entity<FamilyContribution>(entity =>
        {
            entity.ToTable("FamilyContributions");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.RowVersion).IsRowVersion();
            entity.Property(item => item.ProposalType).IsRequired().HasMaxLength(50);
            entity.Property(item => item.ProposedData).IsRequired();
            entity.Property(item => item.Status).HasConversion<int>();
            entity.Property(item => item.ReviewNote).HasMaxLength(1000);
            entity.Property(item => item.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(item => !item.IsDeleted);
            entity.HasIndex(item => new { item.FamilyId, item.Status, item.SubmittedAt });
            entity.HasIndex(item => item.SubmittedByUserId);
        });

        // FamilySharing configuration
        modelBuilder.Entity<FamilySharing>(entity =>
        {
            entity.ToTable("FamilySharings");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Family)
                .WithMany(f => f.SharedWith)
                .HasForeignKey(e => e.FamilyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.SharedWithUser)
                .WithMany(u => u.SharedFamilies)
                .HasForeignKey(e => e.SharedWithUserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.FamilyId, e.SharedWithUserId }).IsUnique();
            entity.HasIndex(e => e.FamilyId).HasDatabaseName("IX_FU_FamilyId");
            entity.HasIndex(e => e.SharedWithUserId).HasDatabaseName("IX_FU_UserId");
        });

        var adminRoleId = new Guid("8e4e50c3-eb85-40dc-b1ca-e78de748386a");
        var managerRoleId = new Guid("3b0aaf64-9669-4e02-a08e-52b28a678e2c");
        var viewerRoleId = new Guid("ca704889-1d43-471d-a45d-023a1f249d22");
        var userRoleId = new Guid("e64b7e57-9845-4bab-9ff6-5a2103b1a14c");
        var roleSeedDate = new DateTime(2026, 6, 21, 5, 51, 22, 38, DateTimeKind.Utc);

        modelBuilder.Entity<Role>().HasData(
            new Role { Id = adminRoleId, Name = "Admin", Description = "Administrator role", CreatedDate = roleSeedDate.AddTicks(4133) },
            new Role { Id = managerRoleId, Name = "FamilyManager", Description = "Family Manager role", CreatedDate = roleSeedDate.AddTicks(4136) },
            new Role { Id = viewerRoleId, Name = "Viewer", Description = "Viewer role", CreatedDate = roleSeedDate.AddTicks(4139) },
            new Role { Id = userRoleId, Name = "User", Description = "Standard platform user role", CreatedDate = roleSeedDate.AddTicks(4142) }
        );
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var trackedEntries = ChangeTracker.Entries<BaseEntity>()
            .Where(entry => entry.Entity is not AuditLog &&
                            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in trackedEntries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedDate = DateTime.UtcNow;
                entry.Entity.CreatedBy = _currentUserService?.Email ?? "system@local";
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedDate = DateTime.UtcNow;
                entry.Entity.ModifiedBy = _currentUserService?.Email ?? "system@local";
            }
        }

        var userId = Guid.TryParse(_currentUserService?.UserId, out var parsedUserId)
            ? parsedUserId
            : (Guid?)null;
        foreach (var entry in trackedEntries)
        {
            var oldValues = entry.State == EntityState.Added
                ? null
                : JsonSerializer.Serialize(entry.Properties.ToDictionary(property => property.Metadata.Name, property => property.OriginalValue));
            var newValues = entry.State == EntityState.Deleted
                ? null
                : JsonSerializer.Serialize(entry.Properties.ToDictionary(property => property.Metadata.Name, property => property.CurrentValue));

            AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Action = entry.State switch
                {
                    EntityState.Added => FamilyTree.Domain.Enums.AuditAction.Create,
                    EntityState.Deleted => FamilyTree.Domain.Enums.AuditAction.Delete,
                    _ when entry.Property(nameof(BaseEntity.IsDeleted)).OriginalValue is true &&
                           entry.Entity.IsDeleted is false => FamilyTree.Domain.Enums.AuditAction.Restore,
                    _ => entry.Entity.IsDeleted ? FamilyTree.Domain.Enums.AuditAction.Delete : FamilyTree.Domain.Enums.AuditAction.Update
                },
                EntityName = entry.Metadata.ClrType.Name,
                EntityId = entry.Entity.Id,
                OldValues = oldValues,
                NewValues = newValues,
                ChangeDate = DateTime.UtcNow,
                IpAddress = _currentUserService?.IpAddress,
                UserAgent = _currentUserService?.UserAgent
            });
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
