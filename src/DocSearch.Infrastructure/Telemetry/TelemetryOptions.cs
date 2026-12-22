using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Telemetry;

/// <summary>
/// The <c>Telemetry</c> section (I19, spec 13 §5). Traces and metrics are always on (ServiceDefaults); this only decides
/// whether spans carry content.
/// </summary>
public sealed class TelemetryOptions
{
    public const string SectionName = "Telemetry";

    /// <summary>
    /// Spans carry the content: the messages, tool arguments and responses of the GenAI spans (<c>EnableSensitiveData</c>
    /// of Microsoft.Extensions.AI), the agent's tool arguments and the question and answer of the <c>ask</c> span. Off by
    /// default: a question is user data and a prompt holds thousands of tokens of book text. Allowed only in Development
    /// and in the integration tests; the service refuses to start with it elsewhere.
    /// </summary>
    public bool CaptureContent { get; set; }

    internal sealed class Validation(IHostEnvironment environment) : IValidateOptions<TelemetryOptions>
    {
        /// <summary>The environment of the integration tests.</summary>
        private const string Testing = "Testing";

        public ValidateOptionsResult Validate(string? name, TelemetryOptions options) =>
            options.CaptureContent && !environment.IsDevelopment() && !environment.IsEnvironment(Testing)
                ? ValidateOptionsResult.Fail(
                    $"{SectionName}:CaptureContent is allowed only in Development (environment '{environment.EnvironmentName}'): spans would carry "
                    + "questions, prompts and book text.")
                : ValidateOptionsResult.Success;
    }
}
