using DocSearch.AI.Prompts;
using DocSearch.AI.Providers;

namespace DocSearch.Pipeline;

/// <summary>
/// What the pipeline needs from its host to call models (ADR-0008): the providers, which carry the AI cache and the
/// usage ledger, and the versioned prompts. The lab's AI session implements it; the service registers a
/// <see cref="PipelineAi"/> over its own providers. The host owns and disposes the providers.
/// </summary>
public interface IPipelineAi
{
    AiProviders Providers { get; }

    PromptLibrary Prompts { get; }
}

/// <summary>The plain <see cref="IPipelineAi"/>: providers and prompts the host created (for example in its DI container).</summary>
public sealed class PipelineAi(AiProviders providers, PromptLibrary prompts) : IPipelineAi
{
    public AiProviders Providers { get; } = providers ?? throw new ArgumentNullException(nameof(providers));

    public PromptLibrary Prompts { get; } = prompts ?? throw new ArgumentNullException(nameof(prompts));
}
