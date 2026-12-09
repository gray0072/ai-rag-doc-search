using DocSearch.Core.Text;
using DocSearch.Lab.Corpus;

namespace DocSearch.UnitTests.Lab;

/// <summary>The acceptance criteria of I01 on the real corpus (FR-C3, FR-C4).</summary>
public sealed class CorpusReportTests
{
    [Fact]
    public async Task Stats_lists_seven_editions_and_a_total()
    {
        var corpus = await TestCorpus.GetAsync();
        using var output = new StringWriter();

        CorpusReport.WriteStats(corpus, O200kTokenCounter.Instance, output);

        var rows = output.ToString().Split('\n').Where(l => l.StartsWith("| ", StringComparison.Ordinal)).ToList();
        rows.Count.ShouldBe(1 + 7 + 1);
        rows[1].ShouldStartWith("| alice/en | Alice's Adventures in Wonderland | 12 | 799 |");
        rows[^1].ShouldStartWith("| **Total** | 7 editions | 99 |");
    }

    [Fact]
    public async Task Show_prints_the_paragraph_with_its_chapter_and_neighbors()
    {
        var corpus = await TestCorpus.GetAsync();
        using var output = new StringWriter();
        using var error = new StringWriter();

        CorpusReport.WriteParagraph(corpus, "oz/en/c02/p001", 1, output, error).ShouldBe(0);

        var text = output.ToString();
        text.ShouldContain("## Chapter I. The Cyclone (oz/en/c02)");
        text.ShouldContain(">> [oz/en/c02/p001]");
        text.ShouldContain("Dorothy lived in the midst of the great Kansas prairies");
        text.ShouldContain("   [oz/en/c02/p002]");
        text.ShouldContain("   [oz/en/c01/p");
        text.ShouldContain("## Introduction (oz/en/c01)");
    }

    [Theory]
    [InlineData("oz/en/c99/p001", "not found")]
    [InlineData("oz/en/c02", "not a paragraph id")]
    public async Task Show_reports_unknown_ids(string id, string message)
    {
        var corpus = await TestCorpus.GetAsync();
        using var output = new StringWriter();
        using var error = new StringWriter();

        CorpusReport.WriteParagraph(corpus, id, 1, output, error).ShouldBe(1);

        error.ToString().ShouldContain(message);
    }

    [Fact]
    public async Task Find_lists_paragraph_ids_with_the_match_highlighted()
    {
        var corpus = await TestCorpus.GetAsync();
        using var output = new StringWriter();
        using var error = new StringWriter();

        CorpusReport.WriteMatches(corpus, "silver shoes", null, output, error).ShouldBe(0);

        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines[..^1].ShouldAllBe(l => l.StartsWith("oz/en/c", StringComparison.Ordinal) && l.Contains("[Silver Shoes]", StringComparison.OrdinalIgnoreCase));
        lines[^1].ShouldContain("match(es)");
    }

    [Fact]
    public async Task Find_filters_by_edition_book_or_language()
    {
        var corpus = await TestCorpus.GetAsync();
        using var error = new StringWriter();

        using (var output = new StringWriter())
        {
            CorpusReport.WriteMatches(corpus, "Маугли", "ru", output, error).ShouldBe(0);
            output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries)[..^1].ShouldAllBe(l => l.StartsWith("jungle-book/ru/", StringComparison.Ordinal));
        }

        using (var output = new StringWriter())
        {
            CorpusReport.WriteMatches(corpus, "Alice", "nope", output, error).ShouldBe(1);
            error.ToString().ShouldContain("No edition matches 'nope'");
        }
    }
}
