using BlaBlaDinner.Application;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

// One-time bootstrap for the first ADMIN account. Later grants must use the admin-only
// POST /api/v1/admin/users/{id}/grant-admin endpoint so every grant is audited.
if (args.Length != 1 || !Guid.TryParse(args[0], out var userId) || userId == Guid.Empty)
{
    Console.Error.WriteLine("Usage: BootstrapAdmin <existing-user-guid>");
    return 2;
}

if (!string.Equals(Environment.GetEnvironmentVariable("CONFIRM_BOOTSTRAP"), "1", StringComparison.Ordinal))
{
    Console.Error.WriteLine("Set CONFIRM_BOOTSTRAP=1 to acknowledge this privileged one-time operation.");
    return 2;
}

var configuration = new ConfigurationManager();
configuration.AddEnvironmentVariables();
if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
{
    Console.Error.WriteLine("Set ConnectionStrings__DefaultConnection before running the bootstrap.");
    return 2;
}

var services = new ServiceCollection();
services.AddSingleton<IConfiguration>(configuration);
services.AddApplication();
services.AddPersistence(configuration);

await using var provider = services.BuildServiceProvider();
using var scope = provider.CreateScope();
var accounts = scope.ServiceProvider.GetRequiredService<IUserAccountRepository>();

var target = await accounts.FindByIdAsync(UserId.Rehydrate(userId));
if (target is null)
{
    Console.Error.WriteLine($"User {userId} does not exist; register first, then bootstrap.");
    return 1;
}

if (!target.Roles.Contains(Role.Admin))
{
    // The first grant cannot call the admin-only API (no admin exists yet), so it runs the same
    // audited domain transition used by the API command.
    var expectedVersion = target.Version;
    var grant = target.GrantAdminRole(
        userId,
        "Initial bootstrap from tools/BootstrapAdmin",
        DateTime.UtcNow);
    if (grant.IsError)
    {
        Console.Error.WriteLine(string.Join("; ", grant.Errors.Select(e => e.Code)));
        return 1;
    }

    await accounts.SaveAsync(target, expectedVersion);
    await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
}

Console.WriteLine($"User {userId} now has roles: {string.Join(", ", target.Roles.Select(role => role.Name))}");
return 0;
