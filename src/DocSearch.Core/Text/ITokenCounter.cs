namespace DocSearch.Core.Text;

/// <summary>
/// Counts tokens with one model-neutral tokenizer, so chunk sizes and budgets are comparable across embedding and chat
/// models (spec 02 §5). Cost reports use the counts returned by the provider instead.
/// </summary>
public interface ITokenCounter
{
    /// <summary>Name of the encoding, part of every configuration that depends on token counts.</summary>
    string Name { get; }

    int CountTokens(string text);

    /// <summary>
    /// The character offset where each token of <paramref name="text"/> starts, strictly increasing; the first is 0.
    /// Fixed-size chunking cuts at these offsets (spec 04 §2, <c>fixed</c>).
    /// </summary>
    IReadOnlyList<int> GetTokenStarts(string text);
}
