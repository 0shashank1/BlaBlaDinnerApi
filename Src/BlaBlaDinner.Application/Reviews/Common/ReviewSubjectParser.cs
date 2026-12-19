using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;

namespace BlaBlaDinner.Application.Reviews.Common;

/// <summary>Translates the public string subject type into the domain vocabulary.</summary>
public static class ReviewSubjectParser
{
    public static ErrorOr<SubjectRef> Parse(string? typeName, Guid id)
    {
        var type = Enumeration.FromName<SubjectType>(typeName ?? string.Empty);
        if (type.IsError) return type.Errors;
        return SubjectRef.Create(type.Value, id);
    }
}
