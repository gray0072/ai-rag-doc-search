using System.Collections.Concurrent;
using DocSearch.AI.Prompts;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Pipeline;

/// <summary>What writing the chunk contexts produced: a context per chunk id (absent: none) and the chunks that got none.</summary>
public sealed record ChunkContexts(IReadOnlyDictionary<string, string> ById, IReadOnlyList<string> Problems);

/// <summary>
/// Contextual retrieval (spec 04 §3, <c>llm-context</c>, EXP-08): for every chunk an LLM reads the whole chapter and the
/// chunk and writes one or two sentences that place the chunk in the chapter (names for pronouns, who speaks, where
/// it happens). The context is indexed before the chunk.
/// <para>
/// The user message starts with the chapter and ends with the chunk, so all calls of one chapter share a long prefix;
/// providers with prompt caching (DeepSeek, OpenAI, Gemini do it automatically) bill a repeated prefix at a fraction of
/// the price. The chunks of a chapter are written one after another, so the first call has stored the prefix when the
/// next one arrives; chapters run in parallel. Responses are cached (FR-I4): a second build reads them.
/// </para>
/// <para>
/// The chapter and the chunk are untrusted data in the user message. An empty answer leaves the chunk without context
/// and is counted as a problem; a failed call (after the provider's retries) fails the build.
/// </para>
/// </summary>
public sealed class ChunkContextWriter(IChatClient client, PromptTemplate prompt, int parallel, int maxTokens)
{
    private readonly string _system = prompt.Render(new Dictionary<string, string>());

    public async Task<ChunkContexts> WriteAsync(IReadOnlyList<Edition> editions, IReadOnlyList<Chunk> chunks, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(editions);
        ArgumentNullException.ThrowIfNull(chunks);
        var byEdition = editions.ToDictionary(e => e.Id, StringComparer.Ordinal);
        var contexts = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        var problems = new ConcurrentBag<string>();
        var chapters = chunks.GroupBy(c => (c.Edition, c.Chapter)).ToList();
        await Parallel.ForEachAsync(
            chapters,
            new ParallelOptions { MaxDegreeOfParallelism = parallel, CancellationToken = cancellationToken },
            async (chapter, ct) =>
            {
                var edition = byEdition[chapter.Key.Edition];
                var document = Document(edition, chapter.Key.Chapter);
                foreach (var chunk in chapter)
                {
                    var context = await WriteOneAsync(document, chunk, ct).ConfigureAwait(false);
                    if (context.Length == 0)
                    {
                        problems.Add($"{chunk.Id}: empty context");
                    }
                    else
                    {
                        contexts[chunk.Id] = context;
                    }
                }
            }).ConfigureAwait(false);
        return new ChunkContexts(contexts, [.. problems.Order(StringComparer.Ordinal)]);
    }

    /// <summary>The chapter as the model reads it: book title, chapter title, the paragraphs.</summary>
    public static string Document(Edition edition, int chapter)
    {
        ArgumentNullException.ThrowIfNull(edition);
        var c = edition.Chapters[chapter - 1];
        return $"{edition.Title}\n{c.Title}\n\n{string.Join("\n\n", c.Paragraphs.Select(p => p.Text.Trim()))}";
    }

    private async Task<string> WriteOneAsync(string document, Chunk chunk, CancellationToken cancellationToken)
    {
        List<ChatMessage> messages =
        [
            new(ChatRole.System, _system),
            new(ChatRole.User, $"<document>\n{document}\n</document>\n\n<chunk>\n{chunk.MatchText.Trim()}\n</chunk>"),
        ];
        var options = new ChatOptions { Temperature = 0, MaxOutputTokens = maxTokens };
        var response = await client.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
        return string.Join(" ", (response.Text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
