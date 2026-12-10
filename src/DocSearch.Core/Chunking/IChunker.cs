using DocSearch.Core.Corpus;

namespace DocSearch.Core.Chunking;

/// <summary>
/// A chunking strategy (spec 04 §2). Chunks never cross a chapter boundary, and the same edition and parameters always
/// give the same chunks (spec 04 §1).
/// </summary>
public interface IChunker
{
    /// <summary>Strategy and parameters, for logs and reports: <c>fixed-512</c>.</summary>
    string Name { get; }

    IReadOnlyList<Chunk> Split(Edition edition);
}
