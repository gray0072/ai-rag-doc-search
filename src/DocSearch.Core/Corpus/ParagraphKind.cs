namespace DocSearch.Core.Corpus;

/// <summary>How a paragraph is written in the book file (spec 03 §2).</summary>
public enum ParagraphKind
{
    /// <summary>A prose paragraph: one line in the file.</summary>
    Prose,

    /// <summary>A verse block: a blockquote with hard line breaks; lines are kept as <c>\n</c> in the text.</summary>
    Verse,
}
