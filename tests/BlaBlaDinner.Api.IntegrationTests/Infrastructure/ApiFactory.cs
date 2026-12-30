using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using System.Text;
using BlaBlaDinner.Infrastructure.Authentication;
using BlaBlaDinner.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ProfileGuestId = BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects.GuestId;
using ProfileHostId = BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects.HostId;

namespace BlaBlaDinner.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API pipeline with deterministic JWT settings and in-memory persistence ports.
/// Reset() between tests keeps every test isolated while still exercising routing, authentication,
/// authorization, model binding, validation, MediatR and domain behaviour end to end.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string JwtSecret = "integration-test-secret-with-at-least-32-bytes";
    public const string JwtIssuer = "BlaBlaDinner";
    public const string JwtAudience = "BlaBlaDinner";
    public static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly JwtTokenGenerator _tokenGenerator = new(
        new DateTimeProvider(),
        Options.Create(new JwtSettings
        {
            Secret = JwtSecret,
            Issuer = JwtIssuer,
            Audience = JwtAudience,
            ExpiryMinutes = 60
        }));

    public InMemoryUserAccountRepository Accounts { get; } = new();
    public InMemoryGuestProfileRepository GuestProfiles { get; } = new();
    public InMemoryHostProfileRepository HostProfiles { get; } = new();
    public InMemoryMenuRepository Menus { get; } = new();
    public InMemoryDinnerRepository Dinners { get; } = new();
    public InMemoryBookingRepository Bookings { get; } = new();
    public InMemoryReviewOpportunityRepository ReviewOpportunities { get; } = new();
    public InMemoryReviewRepository Reviews { get; } = new();
    public InMemoryRatingSummaryRepository RatingSummaries { get; } = new();
    public RecordingUnitOfWork UnitOfWork { get; } = new();
    public InMemoryDinnerSearchRepository DinnerSearch { get; }
    public ResettableMemoryCache ResponseCache { get; } = new();

    public ApiFactory()
    {
        DinnerSearch = new InMemoryDinnerSearchRepository(Dinners, new DateTimeProvider());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // UseSetting is visible to Program's ConfigurationManager when AddInfrastructure binds auth.
        builder.UseSetting("JwtSettings:Secret", JwtSecret);
        builder.UseSetting("JwtSettings:Issuer", JwtIssuer);
        builder.UseSetting("JwtSettings:Audience", JwtAudience);
        builder.UseSetting("JwtSettings:ExpiryMinutes", "60");
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            "Host=localhost;Database=blabladinner_integration;Username=test;Password=test");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=localhost;Database=blabladinner_integration;Username=test;Password=test",
                ["JwtSettings:Secret"] = JwtSecret,
                ["JwtSettings:Issuer"] = JwtIssuer,
                ["JwtSettings:Audience"] = JwtAudience,
                ["JwtSettings:ExpiryMinutes"] = "60"
            }));

        builder.ConfigureTestServices(services =>
        {
            // Program binds JwtSettings before the test-specific in-memory configuration is visible,
            // so replace the auth options explicitly rather than relying on configuration order.
            var settings = new JwtSettings
            {
                Secret = JwtSecret,
                Issuer = JwtIssuer,
                Audience = JwtAudience,
                ExpiryMinutes = 60
            };
            services.RemoveAll<IOptions<JwtSettings>>();
            services.AddSingleton(Options.Create(settings));
            services.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                options => options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = settings.Issuer,
                    ValidAudience = settings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(settings.Secret))
                });

            services.RemoveAll<IUserRepository>();
            services.RemoveAll<IUserAccountRepository>();
            services.RemoveAll<IGuestProfileRepository>();
            services.RemoveAll<IHostProfileRepository>();
            services.RemoveAll<IMenuRepository>();
            services.RemoveAll<IDinnerRepository>();
            services.RemoveAll<IDinnerSearchRepository>();
            services.RemoveAll<IBookingRepository>();
            services.RemoveAll<IReviewOpportunityRepository>();
            services.RemoveAll<IReviewRepository>();
            services.RemoveAll<IRatingSummaryRepository>();
            services.RemoveAll<IUnitOfWork>();

            services.AddSingleton<IUserAccountRepository>(Accounts);
            services.AddSingleton<IGuestProfileRepository>(GuestProfiles);
            services.AddSingleton<IHostProfileRepository>(HostProfiles);
            services.AddSingleton<IMenuRepository>(Menus);
            services.AddSingleton<IDinnerRepository>(Dinners);
            services.AddSingleton<IDinnerSearchRepository>(DinnerSearch);
            services.AddSingleton<IBookingRepository>(Bookings);
            services.AddSingleton<IReviewOpportunityRepository>(ReviewOpportunities);
            services.AddSingleton<IReviewRepository>(Reviews);
            services.AddSingleton<IRatingSummaryRepository>(RatingSummaries);
            services.AddSingleton<IUnitOfWork>(UnitOfWork);
            services.AddSingleton<IMemoryCache>(ResponseCache);
        });
    }

    public void Reset()
    {
        Accounts.Reset();
        GuestProfiles.Reset();
        HostProfiles.Reset();
        Menus.Reset();
        Dinners.Reset();
        Bookings.Reset();
        ReviewOpportunities.Reset();
        Reviews.Reset();
        RatingSummaries.Reset();
        UnitOfWork.Reset();
        ResponseCache.Reset();
    }

    public Guid SeedAdmin() => SeedUser([Role.Admin]);

    public Guid SeedUser(
        IReadOnlyCollection<Role>? roles = null,
        AccountStatus? status = null)
    {
        var id = Guid.NewGuid();
        var account = UserAccount.Rehydrate(
            UserId.Rehydrate(id),
            EmailAddress.Rehydrate($"user-{id}@test.local"),
            PasswordHash.Rehydrate("integration-test-hash"),
            roles ?? [Role.Guest],
            status ?? AccountStatus.Active,
            LoginSecurity.Create(),
            [],
            version: 1,
            Now,
            Now);
        Accounts.Seed(account);
        return id;
    }

    public Guid SeedGuestProfile(string displayName = "Integration Guest")
    {
        var userId = SeedUser([Role.Guest]);
        var profile = GuestProfile.Create(
            ProfileGuestId.Rehydrate(userId),
            userId,
            DisplayName.Create(displayName).Value,
            Now).Value;
        GuestProfiles.Seed(profile);
        return userId;
    }

    public Guid SeedHostProfile() => SeedHostProfile(Guid.NewGuid());

    public Guid SeedHostProfile(Guid userId, string displayName = "Integration Host")
    {
        var profile = HostProfile.Create(
            ProfileHostId.Rehydrate(userId),
            userId,
            DisplayName.Create(displayName).Value,
            Now).Value;
        HostProfiles.Seed(profile);
        return userId;
    }

    public Guid SeedVerifiedHostProfile()
    {
        var id = Guid.NewGuid();
        var profile = HostProfile.Create(
            ProfileHostId.Create(id).Value,
            id,
            DisplayName.Create("Integration Host").Value,
            Now).Value;
        profile.Verify(Guid.NewGuid(), Now);
        profile.PullDomainEvents();
        HostProfiles.Seed(profile);
        return id;
    }

    public (Guid ReviewId, SubjectRef Subject, int Score) SeedPublishedReviewWithSummary()
    {
        var subject = SubjectRef.Rehydrate(SubjectType.Host, Guid.NewGuid());
        var review = Review.Submit(
            ReviewId.CreateUnique(),
            BlaBlaDinner.Domain.Reviews.Shared.BookingId.Rehydrate(Guid.NewGuid()),
            BlaBlaDinner.Domain.Reviews.Shared.DinnerId.Rehydrate(Guid.NewGuid()),
            ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Guest).Value,
            subject,
            Guid.NewGuid(),
            RatingScore.Create(5).Value,
            [],
            ReviewText.Create("Good", "A pleasant evening.").Value,
            Now).Value;

        var summary = RatingSummary.Create(subject, Now).Value;
        var add = summary.Add(review.Id.Value, review.Version, review.Rating.Overall.Value, Now);
        if (add.IsError)
        {
            throw new InvalidOperationException(string.Join("; ", add.Errors.Select(e => e.Code)));
        }

        Reviews.Seed(review);
        RatingSummaries.Seed(summary);
        return (review.Id.Value, subject, review.Rating.Overall.Value);
    }

    public string CreateToken(Guid userId, params string[] roleNames)
    {
        var roles = roleNames.Select(name => name switch
        {
            "ADMIN" => Role.Admin,
            "HOST" => Role.Host,
            _ => Role.Guest
        }).ToArray();

        var account = UserAccount.Rehydrate(
            UserId.Rehydrate(userId),
            EmailAddress.Rehydrate($"user-{userId}@test.local"),
            PasswordHash.Rehydrate("integration-test-hash"),
            roles,
            AccountStatus.Active,
            LoginSecurity.Create(),
            [],
            version: 1,
            Now,
            Now);

        return _tokenGenerator.GenerateToken(account).Value;
    }
}
