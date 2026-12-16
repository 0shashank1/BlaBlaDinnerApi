using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Entities;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for the UserAccount aggregate (I-IAM-1..6). Sessions are owned children;
/// roles, status and security are stored as primitive columns. Domain events are deliberately
/// not mapped — they are drained with PullDomainEvents() and appended to an outbox by the
/// application layer at save time.
/// </summary>
public sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("UserAccounts");

        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id)
            .ValueGeneratedNever()
            .HasConversion(id => id.Value, value => UserId.Create(value));

        // EmailAddress.Create normalises to lower case, so a plain unique index is already
        // case-insensitive (I-IAM-1).
        builder.Property(account => account.Email)
            .HasColumnName("Email")
            .HasMaxLength(EmailAddress.MaxLength)
            .IsRequired()
            .HasConversion(email => email.Value, value => EmailAddress.Create(value));

        builder.HasIndex(account => account.Email)
            .HasDatabaseName("UX_UserAccounts_Email")
            .IsUnique();

        builder.Property(account => account.PasswordHash)
            .HasColumnName("PasswordHash")
            .HasMaxLength(500)
            .IsRequired()
            .HasConversion(hash => hash.Value, value => PasswordHash.Create(value));

        // Smart enums are persisted by their UPPER_SNAKE_CASE Name, never by an int id.
        builder.Property(account => account.Status)
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired()
            .HasConversion(
                status => status.Name,
                name => ParseAccountStatus(name));

        // Roles is a set of smart enums, stored as an array of names. EF cannot construct Role
        // from an owned-entity row (no public factory), so the conversion keeps the domain
        // vocabulary intact without leaking a persistence type into the domain.
        builder.Property(account => account.Roles)
            .HasColumnName("Roles")
            .IsRequired()
            .HasConversion(
                roles => roles.Select(role => role.Name).ToArray(),
                names => names.Select(ParseRole).ToArray());

        builder.OwnsOne(account => account.Security, security =>
        {
            security.Property(value => value.FailedLoginAttempts)
                .HasColumnName("FailedLoginAttempts")
                .IsRequired();
            security.Property(value => value.LockedUntil)
                .HasColumnName("LockedUntil");
            security.Property(value => value.PasswordChangedAt)
                .HasColumnName("PasswordChangedAt");
        });
        builder.Navigation(account => account.Security).IsRequired();

        // Optimistic concurrency for SaveAsync(account, expectedVersion).
        builder.Property(account => account.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(account => account.CreatedAtUtc)
            .HasColumnName("CreatedAtUtc")
            .IsRequired();
        builder.Property(account => account.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .IsRequired();

        builder.OwnsMany(account => account.Sessions, sessions =>
        {
            sessions.ToTable("UserAccountSessions");
            sessions.WithOwner().HasForeignKey("UserAccountId");
            sessions.HasKey(session => session.Id);

            sessions.Property(session => session.Id)
                .ValueGeneratedNever()
                .HasConversion(id => id.Value, value => SessionId.Create(value));

            sessions.Property(session => session.RefreshTokenHash)
                .HasColumnName("RefreshTokenHash")
                .HasMaxLength(200)
                .IsRequired();
            sessions.Property(session => session.Device)
                .HasColumnName("Device")
                .HasMaxLength(200)
                .IsRequired();
            sessions.Property(session => session.IssuedAtUtc)
                .HasColumnName("IssuedAtUtc")
                .IsRequired();
            sessions.Property(session => session.ExpiresAtUtc)
                .HasColumnName("ExpiresAtUtc")
                .IsRequired();
            sessions.Property(session => session.RevokedAtUtc)
                .HasColumnName("RevokedAtUtc");

            sessions.HasIndex("UserAccountId");
        });
        builder.Navigation(account => account.Sessions)
            .HasField("_sessions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // In-memory only; never persisted.
        builder.Ignore(account => account.DomainEvents);
    }

    private static AccountStatus ParseAccountStatus(string name) => name switch
    {
        "ACTIVE" => AccountStatus.Active,
        "SUSPENDED" => AccountStatus.Suspended,
        _ => throw new InvalidOperationException($"Unknown account status '{name}'.")
    };

    private static Role ParseRole(string name) => name switch
    {
        "GUEST" => Role.Guest,
        "HOST" => Role.Host,
        "ADMIN" => Role.Admin,
        _ => throw new InvalidOperationException($"Unknown role '{name}'.")
    };
}
