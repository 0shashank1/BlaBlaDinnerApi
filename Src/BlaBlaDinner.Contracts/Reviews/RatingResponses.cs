using System.Text.Json.Serialization;

namespace BlaBlaDinner.Contracts.Reviews;

public record RatingSummaryResponse(
    ReviewSubjectResponse Subject,
    int Count,
    decimal Average,
    DistributionResponse Distribution);

/// <summary>Keys are the literal score values 1..5, matching the public rating contract.</summary>
public record DistributionResponse(
    [property: JsonPropertyName("1")] int One,
    [property: JsonPropertyName("2")] int Two,
    [property: JsonPropertyName("3")] int Three,
    [property: JsonPropertyName("4")] int Four,
    [property: JsonPropertyName("5")] int Five);
