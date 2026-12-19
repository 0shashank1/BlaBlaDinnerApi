using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using BlaBlaDinner.Infrastructure.Persistence;
using BlaBlaDinner.Infrastructure.Persistence.Queries;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.UnitTests.Persistence;

public class ReviewQueryTranslationTests
{
    [Fact]
    public void ListBySubject_TranslatesToNpgsqlSql()
    {
        // ToQueryString compiles the Npgsql translator without opening a connection, so this
        // catches untranslatable predicates/orderings in CI.
        var options = new DbContextOptionsBuilder<BlaBlaDinnerDbContext>()
            .UseNpgsql("Host=localhost;Database=translation-test;Username=test;Password=test")
            .Options;
        using var db = new BlaBlaDinnerDbContext(options);
        var subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;

        var sql = ReviewQueryBuilder.ListBySubject(
                db.Reviews, subject, ReviewStatus.Published, limit: 21,
                cursorSubmittedAtUtc: DateTime.UtcNow)
            .ToQueryString();

        Assert.Contains("\"SubjectType\"", sql);
        Assert.Contains("\"SubjectId\"", sql);
        Assert.Contains("\"SubmittedAtUtc\" <", sql);
        Assert.Contains("\"SubmittedAtUtc\" DESC, r.\"Id\" DESC", sql);
        Assert.Contains("LIMIT", sql);
    }
}
