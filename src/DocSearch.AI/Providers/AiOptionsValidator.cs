namespace DocSearch.AI.Providers;

/// <summary>
/// Checks the <c>AI</c> section before the first call, so a typo in a profile fails with a clear message instead of an
/// HTTP error. A missing cloud key is reported only when a profile of that provider is used (<see cref="CheckApiKey"/>):
/// the lab must work locally without an OpenRouter key.
/// </summary>
public static class AiOptionsValidator
{
    public static IReadOnlyList<string> Validate(AiOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.CachePath))
        {
            errors.Add("AI:CachePath is required.");
        }

        if (options.DefaultChatProfile.Length > 0 && !options.ChatProfiles.ContainsKey(options.DefaultChatProfile))
        {
            errors.Add($"AI:DefaultChatProfile '{options.DefaultChatProfile}' is not one of AI:ChatProfiles ({Names(options.ChatProfiles.Keys)}).");
        }

        if (options.DefaultEmbeddingProfile.Length > 0 && !options.EmbeddingProfiles.ContainsKey(options.DefaultEmbeddingProfile))
        {
            errors.Add($"AI:DefaultEmbeddingProfile '{options.DefaultEmbeddingProfile}' is not one of AI:EmbeddingProfiles ({Names(options.EmbeddingProfiles.Keys)}).");
        }

        foreach (var (name, provider) in options.Providers)
        {
            var path = $"AI:Providers:{name}";
            if (!Uri.TryCreate(provider.Endpoint, UriKind.Absolute, out var endpoint)
                || (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
            {
                errors.Add($"{path}:Endpoint must be an absolute http(s) URL.");
            }

            if (provider.TimeoutSeconds <= 0)
            {
                errors.Add($"{path}:TimeoutSeconds must be positive.");
            }

            if (provider.MaxRetries is < 0 or > 10)
            {
                errors.Add($"{path}:MaxRetries must be between 0 and 10.");
            }

            if (provider.RetryDelayMs is < 1 or > 60_000)
            {
                errors.Add($"{path}:RetryDelayMs must be between 1 and 60000.");
            }

            if (provider.ModelsPaths.Any(p => !p.StartsWith('/')))
            {
                errors.Add($"{path}:ModelsPaths must start with '/'.");
            }
        }

        foreach (var (name, profile) in options.ChatProfiles)
        {
            var path = $"AI:ChatProfiles:{name}";
            ValidateModel(errors, options, path, profile);

            if (profile.Temperature is < 0 or > 2)
            {
                errors.Add($"{path}:Temperature must be between 0 and 2.");
            }

            if (profile.MaxOutputTokens is <= 0)
            {
                errors.Add($"{path}:MaxOutputTokens must be positive.");
            }

            foreach (var (field, json) in profile.ExtraBody)
            {
                try
                {
                    System.Text.Json.Nodes.JsonNode.Parse(json);
                }
                catch (System.Text.Json.JsonException)
                {
                    errors.Add($"{path}:ExtraBody:{field} must be JSON text, e.g. {{ \"effort\": \"none\" }} or \"none\".");
                }
            }
        }

        foreach (var (name, profile) in options.EmbeddingProfiles)
        {
            var path = $"AI:EmbeddingProfiles:{name}";
            ValidateModel(errors, options, path, profile);

            if (profile.Dimensions <= 0)
            {
                errors.Add($"{path}:Dimensions must be positive.");
            }

            if (profile.BatchSize is < 1 or > 2048)
            {
                errors.Add($"{path}:BatchSize must be between 1 and 2048.");
            }
        }

        foreach (var (name, profile) in options.RerankProfiles)
        {
            ValidateModel(errors, options, $"AI:RerankProfiles:{name}", profile);
        }

        foreach (var (model, pricing) in options.Pricing)
        {
            if (pricing.InputPerMTokUsd < 0 || pricing.OutputPerMTokUsd < 0 || pricing.CachedInputPerMTokUsd < 0)
            {
                errors.Add($"AI:Pricing:{model} prices must not be negative.");
            }
        }

        return errors;
    }

    /// <summary>Throws when the provider of a profile needs a key and has none (checked when the profile is used).</summary>
    public static void CheckApiKey(string providerName, ProviderOptions provider)
    {
        if (provider.RequiresApiKey && string.IsNullOrWhiteSpace(provider.ApiKey))
        {
            throw new InvalidOperationException(
                $"AI:Providers:{providerName}:ApiKey is not set. Put it in the user secrets of the host: "
                + $"`dotnet user-secrets set AI:Providers:{providerName}:ApiKey <key> --project src/DocSearch.Lab` "
                + "(the lab) or `--project src/DocSearch.Api` (the service).");
        }
    }

    private static void ValidateModel(List<string> errors, AiOptions options, string path, ModelProfileOptions profile)
    {
        if (!options.Providers.ContainsKey(profile.Provider))
        {
            errors.Add($"{path}:Provider '{profile.Provider}' is not one of AI:Providers ({Names(options.Providers.Keys)}).");
        }

        if (string.IsNullOrWhiteSpace(profile.Model))
        {
            errors.Add($"{path}:Model is required.");
        }

        if (profile.TimeoutSeconds is <= 0)
        {
            errors.Add($"{path}:TimeoutSeconds must be positive.");
        }
    }

    private static string Names(IEnumerable<string> names) => string.Join(", ", names);
}
