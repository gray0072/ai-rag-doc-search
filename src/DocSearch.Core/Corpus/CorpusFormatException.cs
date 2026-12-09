namespace DocSearch.Core.Corpus;

/// <summary>A book file breaks the format of spec 03 §2. The message names the file and the line.</summary>
public sealed class CorpusFormatException : Exception
{
    public CorpusFormatException(string source, int line, string reason)
        : base($"{source}:{line}: {reason}")
    {
        SourceName = source;
        Line = line;
        Reason = reason;
    }

    public CorpusFormatException()
        : this("<unknown>", 0, "Invalid book file.")
    {
    }

    public CorpusFormatException(string message)
        : this("<unknown>", 0, message)
    {
    }

    public CorpusFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
        SourceName = "<unknown>";
        Reason = message;
    }

    /// <summary>The file path (or a name given by the caller).</summary>
    public string SourceName { get; }

    /// <summary>1-based line number.</summary>
    public int Line { get; }

    public string Reason { get; }
}
