using DocSearch.Core.Corpus;

namespace DocSearch.UnitTests.Corpus;

public sealed class EditionParserTests
{
    /// <summary>The Markdown hard line break of verse (two trailing spaces), explicit so editors do not trim it.</summary>
    private const string Br = "  ";

    private const string Book = $"""
        # A Small Book

        <!-- author: Somebody -->
        <!-- language: en -->
        <!-- translator: — -->
        <!-- source: Test fixture -->

        ## Chapter I. The Start

        The first paragraph, with “quotes” and _emphasis_.

        > A verse line{Br}
        > and the second line

        ## Chapter II. The End

        Only one paragraph here.
        """;

    [Fact]
    public void Parse_reads_title_metadata_chapters_and_paragraphs()
    {
        var edition = Parse(Book);

        edition.Id.ShouldBe("small/en");
        edition.Title.ShouldBe("A Small Book");
        edition.Author.ShouldBe("Somebody");
        edition.Translator.ShouldBeNull();
        edition.Source.ShouldBe("Test fixture");
        edition.Chapters.Select(c => c.Title).ShouldBe(["Chapter I. The Start", "Chapter II. The End"]);
        edition.Chapters.Select(c => c.Id).ShouldBe(["small/en/c01", "small/en/c02"]);
        edition.Paragraphs.Select(p => p.Id.ToString()).ShouldBe(["small/en/c01/p001", "small/en/c01/p002", "small/en/c02/p001"]);
        edition.Paragraphs.Select(p => p.Ordinal).ShouldBe([0, 1, 2]);
    }

    [Fact]
    public void Parse_removes_markup_and_keeps_verse_line_breaks()
    {
        var edition = Parse(Book);

        edition.Paragraphs[0].Kind.ShouldBe(ParagraphKind.Prose);
        edition.Paragraphs[0].Text.ShouldBe("The first paragraph, with “quotes” and emphasis.");
        edition.Paragraphs[1].Kind.ShouldBe(ParagraphKind.Verse);
        edition.Paragraphs[1].Text.ShouldBe("A verse line\nand the second line");
    }

    [Fact]
    public void Parse_removes_emphasis_inside_words_and_across_verse_lines()
    {
        var edition = Parse($"""
            # Emphasis

            ## One

            “_Un_important, your Majesty means,” said the White Rabbit.

            > _Children of the Camp are we,{Br}
            > Pack and harness, pad and load!_
            """);

        edition.Paragraphs[0].Text.ShouldBe("“Unimportant, your Majesty means,” said the White Rabbit.");
        edition.Paragraphs[1].Text.ShouldBe("Children of the Camp are we,\nPack and harness, pad and load!");
    }

    [Fact]
    public void Parse_builds_the_normalized_text_and_offsets_point_into_it()
    {
        var edition = Parse(Book);

        edition.Text.ShouldBe("""
            Chapter I. The Start

            The first paragraph, with “quotes” and emphasis.

            A verse line
            and the second line

            Chapter II. The End

            Only one paragraph here.
            """.ReplaceLineEndings("\n"));
        foreach (var paragraph in edition.Paragraphs)
        {
            edition.Text[paragraph.Start..paragraph.End].ShouldBe(paragraph.Text);
        }

        var first = edition.Chapters[0];
        edition.Text[first.Start..first.End].ShouldStartWith("Chapter I. The Start");
        edition.Text[first.Start..first.End].ShouldEndWith("and the second line");
    }

    [Fact]
    public void Parse_accepts_crlf_line_ends()
    {
        var edition = Parse(Book.ReplaceLineEndings("\r\n"));

        edition.Paragraphs.Count.ShouldBe(3);
        edition.Paragraphs[1].Text.ShouldBe("A verse line\nand the second line");
    }

    [Fact]
    public void FindParagraph_returns_null_for_ids_outside_the_edition()
    {
        var edition = Parse(Book);

        edition.FindParagraph(ParagraphId.Parse("small/en/c02/p001"))!.Text.ShouldBe("Only one paragraph here.");
        edition.FindParagraph(ParagraphId.Parse("small/en/c02/p002")).ShouldBeNull();
        edition.FindParagraph(ParagraphId.Parse("small/en/c03/p001")).ShouldBeNull();
        edition.FindParagraph(ParagraphId.Parse("small/ru/c01/p001")).ShouldBeNull();
    }

    [Theory]
    [InlineData("Just text\n\n## Chapter\n\nText.", 1, "must start with the title")]
    [InlineData("# Title\n\n<!-- author -->\n\n## Chapter\n\nText.", 3, "Malformed metadata")]
    [InlineData("# Title\n\n<!-- language: ru -->\n\n## Chapter\n\nText.", 3, "declares language 'ru'")]
    [InlineData("# Title\n\nText before.\n\n## Chapter\n\nText.", 3, "before the first chapter")]
    [InlineData("# Title\n\n## Chapter\n\n### Section\n\nText.", 5, "headings are allowed")]
    [InlineData("# Title\n\n## Chapter\nText right after.", 4, "followed by a blank line")]
    [InlineData("# Title\n\n## Chapter\n\nLine one\nline two.", 6, "prose paragraph must be one line")]
    [InlineData("# Title\n\n## Chapter\n\n> verse without break\n> second", 5, "hard break")]
    [InlineData("# Title\n\n## Chapter\n\n> verse  \nnot verse", 6, "must start with '> '")]
    [InlineData("# Title\n\n## Chapter\n\nText.\n\n<!-- key: late -->", 7, "only right after the title")]
    [InlineData("# Title\n\n<!-- author: A -->", 3, "no chapters")]
    public void Parse_reports_format_violations_with_line_numbers(string content, int line, string reason)
    {
        var error = Should.Throw<CorpusFormatException>(() => EditionParser.Parse(content, "small", "en", "small/en.md"));

        error.Line.ShouldBe(line);
        error.Reason.ShouldContain(reason);
        error.Message.ShouldStartWith($"small/en.md:{line}: ");
    }

    private static Edition Parse(string content) => EditionParser.Parse(content, "small", "en", "small/en.md");
}
