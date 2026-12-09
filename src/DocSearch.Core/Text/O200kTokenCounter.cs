using Microsoft.ML.Tokenizers;

namespace DocSearch.Core.Text;

/// <summary>
/// <c>o200k_base</c>, the BPE encoding of GPT-4o and later OpenAI models, from <c>Microsoft.ML.Tokenizers</c>. Its
/// vocabulary is embedded in the <c>Microsoft.ML.Tokenizers.Data.O200kBase</c> package: no download at run time.
/// </summary>
public sealed class O200kTokenCounter : ITokenCounter
{
    private static readonly Lazy<O200kTokenCounter> Shared = new(() => new O200kTokenCounter());

    private readonly Tokenizer _tokenizer = TiktokenTokenizer.CreateForEncoding("o200k_base");

    private O200kTokenCounter()
    {
    }

    /// <summary>The tokenizer is thread-safe and takes a moment to build; share one instance.</summary>
    public static O200kTokenCounter Instance => Shared.Value;

    public string Name => "o200k_base";

    public int CountTokens(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length == 0 ? 0 : _tokenizer.CountTokens(text);
    }
}
