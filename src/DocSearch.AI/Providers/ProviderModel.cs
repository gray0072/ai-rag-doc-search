using System.Globalization;
using System.Text.Json;

namespace DocSearch.AI.Providers;

/// <summary>
/// A model from a provider's model list (<c>GET /models</c>). Fields other than the id are filled when the provider
/// sends them: OpenRouter sends the context length and prices per token, LM Studio's <c>/api/v0/models</c> the type,
/// state, quantization and maximum context length.
/// </summary>
public sealed record ProviderModel(
    string Id,
    string ListPath,
    string? Type,
    string? State,
    string? Quantization,
    int? ContextLength,
    decimal? InputPerMTokUsd,
    decimal? OutputPerMTokUsd)
{
    public static IReadOnlyList<ProviderModel> ParseList(string json, string listPath)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"The model list at {listPath} has no 'data' array.");
        }

        var models = new List<ProviderModel>();
        foreach (var item in data.EnumerateArray())
        {
            if (String(item, "id") is not { } id)
            {
                continue;
            }

            decimal? input = null, output = null;
            if (item.TryGetProperty("pricing", out var pricing) && pricing.ValueKind == JsonValueKind.Object)
            {
                input = PerMillion(String(pricing, "prompt"));
                output = PerMillion(String(pricing, "completion"));
            }

            models.Add(new ProviderModel(
                id,
                listPath,
                String(item, "type"),
                String(item, "state"),
                String(item, "quantization"),
                Int(item, "context_length") ?? Int(item, "max_context_length"),
                input,
                output));
        }

        return models;
    }

    private static string? String(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int? Int(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var n) ? n : null;

    /// <summary>OpenRouter prices are USD per token as strings ("0.0000001"); -1 means "varies" (routers).</summary>
    private static decimal? PerMillion(string? perToken) =>
        decimal.TryParse(perToken, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value >= 0
            ? value * 1_000_000m
            : null;
}
