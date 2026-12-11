using System.Text;
using System.Text.Json.Nodes;

namespace DocSearch.AI.Providers;

/// <summary>
/// Sets top-level fields of a JSON request body (<see cref="ChatProfileOptions.ExtraBody"/>): provider options the
/// OpenAI SDK has no property for, such as OpenRouter's <c>"reasoning": { "effort": "none" }</c>. Other requests pass
/// unchanged.
/// </summary>
internal sealed class JsonBodyPatchHandler(IReadOnlyDictionary<string, string> fields) : DelegatingHandler
{
    private readonly Dictionary<string, JsonNode?> _fields = fields.ToDictionary(f => f.Key, f => JsonNode.Parse(f.Value), StringComparer.Ordinal);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is { } content && content.Headers.ContentType?.MediaType == "application/json")
        {
            var body = await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (JsonNode.Parse(body) is JsonObject json)
            {
                foreach (var (key, value) in _fields)
                {
                    json[key] = value?.DeepClone();
                }

                request.Content = new StringContent(json.ToJsonString(), Encoding.UTF8, "application/json");
            }
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The fields in a stable form for cache keys: sorted by name, values as compact JSON.</summary>
    public static string Describe(IReadOnlyDictionary<string, string> fields) =>
        string.Join(",", fields.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}={JsonNode.Parse(f.Value)?.ToJsonString()}"));
}
