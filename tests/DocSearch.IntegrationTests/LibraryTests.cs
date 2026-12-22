using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.Api.Modules.Library;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Reading;
using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;

namespace DocSearch.IntegrationTests;

/// <summary>
/// <c>GET /api/books</c> and <c>GET /api/chapters/{id}</c> (I16) over the imported books (the search tests' fixture: its
/// own database with the books imported through the fake provider), checked against the corpus files: the editions with
/// their chapters, whole chapters with their neighbors, and the 400 and 404 Problem Details.
/// </summary>
public sealed class LibraryTests(SearchApiFixture fixture, PostgresFixture postgres) : IClassFixture<SearchApiFixture>
{
    private static readonly Lazy<Task<BookCorpus>> Corpus = new(() =>
        BookCorpus.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), "data", "books")));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Books_lists_the_imported_editions_with_their_chapters()
    {
        using var client = fixture.Factory.CreateClient();

        var books = (await client.GetFromJsonAsync<List<LibraryBook>>("/api/books", JsonSerializerOptions.Web, Ct)).ShouldNotBeNull();

        books.Select(b => b.Edition).ShouldBe(["alice/en", "jungle-book/en", "oz/en"]);
        foreach (var book in books)
        {
            var edition = await EditionAsync(book.Edition);
            book.Book.ShouldBe(edition.Book);
            book.Language.ShouldBe("en");
            book.Title.ShouldBe(edition.Title);
            book.Author.ShouldBe(edition.Author);
            book.Translator.ShouldBeNull();
            book.Version.ShouldBe(1);
            book.Paragraphs.ShouldBe(edition.Paragraphs.Count);
            book.Chapters.Sum(c => c.Paragraphs).ShouldBe(book.Paragraphs);
            book.Chapters.ShouldBe(edition.Chapters.Select(c => new LibraryChapterSummary(c.Id, c.Number, c.Title, c.Paragraphs.Count)).ToList());
        }
    }

    [Fact]
    public async Task Books_is_an_empty_list_while_nothing_is_imported()
    {
        var connectionString = await postgres.CreateDatabaseAsync($"empty_{Guid.NewGuid():N}");
        await using var factory = new DocSearchApiFactory(postgres, connectionString);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/books", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!.AsArray().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_chapter_in_the_middle_has_all_its_paragraphs_and_both_neighbors()
    {
        var oz = await EditionAsync("oz/en");
        var chapter = oz.Chapters.Single(c => c.Number == 2);

        var response = await GetAsync("/api/chapters/oz/en/c02");

        response.Id.ShouldBe("oz/en/c02");
        response.Book.ShouldBe("oz");
        response.Edition.ShouldBe("oz/en");
        response.Language.ShouldBe("en");
        response.BookTitle.ShouldBe(oz.Title);
        response.Number.ShouldBe(2);
        response.Title.ShouldBe(chapter.Title);
        ShouldMatch(response.Paragraphs, chapter.Paragraphs);
        response.Previous.ShouldBe(Link(oz.Chapters[0]));
        response.Next.ShouldBe(Link(oz.Chapters[2]));
    }

    [Fact]
    public async Task The_first_and_the_last_chapter_have_one_neighbor()
    {
        var jungle = await EditionAsync("jungle-book/en");
        var (first, last) = (jungle.Chapters[0], jungle.Chapters[^1]);

        var atStart = await GetAsync($"/api/chapters/{first.Id}");
        var atEnd = await GetAsync($"/api/chapters/{last.Id}");

        atStart.Previous.ShouldBeNull();
        atStart.Next.ShouldBe(Link(jungle.Chapters[1]));
        ShouldMatch(atStart.Paragraphs, first.Paragraphs);
        atEnd.Previous.ShouldBe(Link(jungle.Chapters[^2]));
        atEnd.Next.ShouldBeNull();
        ShouldMatch(atEnd.Paragraphs, last.Paragraphs);
    }

    [Fact]
    public async Task Verse_paragraphs_keep_their_kind_and_line_breaks()
    {
        var alice = await EditionAsync("alice/en");
        var verse = alice.Paragraphs.First(p => p.Kind == ParagraphKind.Verse && p.Text.Contains('\n', StringComparison.Ordinal));

        var response = await GetAsync($"/api/chapters/{verse.Id.ChapterId}");

        var item = response.Paragraphs.Single(p => p.Id == verse.Id.ToString());
        item.Kind.ShouldBe("verse");
        item.Text.ShouldBe(verse.Text);
    }

    [Fact]
    public async Task The_json_is_camel_case_with_null_links_at_the_ends()
    {
        using var client = fixture.Factory.CreateClient();

        var json = JsonNode.Parse(await client.GetStringAsync("/api/chapters/oz/en/c01", Ct))!.AsObject();

        json["bookTitle"].ShouldNotBeNull();
        json["paragraphs"]![0]!["kind"]!.GetValue<string>().ShouldBe("prose");
        json["paragraphs"]![0]!["id"]!.GetValue<string>().ShouldBe("oz/en/c01/p001");
        json.ContainsKey("previous").ShouldBeTrue();
        json["previous"].ShouldBeNull();
        json["next"]!["id"]!.GetValue<string>().ShouldBe("oz/en/c02");
    }

    [Theory]
    [InlineData("/api/chapters/oz%2Fen%2Fc03")]
    [InlineData("/api/chapters/oz/en/c003")]
    public async Task An_escaped_or_three_digit_id_is_found_in_its_canonical_form(string path)
    {
        var response = await GetAsync(path);

        response.Id.ShouldBe("oz/en/c03");
        response.Number.ShouldBe(3);
    }

    [Theory]
    [InlineData("oz/en/c99")]
    [InlineData("narnia/en/c01")]
    [InlineData("alice/ru/c01")]
    [InlineData("oz/sv/c01")]
    public async Task An_unknown_chapter_is_404(string id)
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync($"/api/chapters/{id}", Ct);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, LibraryModule.Codes.ChapterNotFound);
    }

    [Theory]
    [InlineData("/api/chapters/oz/en")]
    [InlineData("/api/chapters/oz/en/c2")]
    [InlineData("/api/chapters/oz/en/c00")]
    [InlineData("/api/chapters/oz/en/c02/p001")]
    [InlineData("/api/chapters/Oz/EN/c02")]
    [InlineData("/api/chapters/")]
    public async Task A_malformed_id_is_400(string path)
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync(path, Ct);

        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, LibraryModule.Codes.InvalidChapterId);
        problem["errors"]!["id"].ShouldNotBeNull();
    }

    [Theory]
    [InlineData("oz/en/c02", "oz/en/c02", 2)]
    [InlineData("oz/en/c002", "oz/en/c02", 2)]
    [InlineData("jungle-book/en/c13", "jungle-book/en/c13", 13)]
    [InlineData("oz/en/c120", "oz/en/c120", 120)]
    public void ChapterId_parses_and_canonicalizes(string value, string canonical, int number)
    {
        ChapterId.TryParse(value, out var id).ShouldBeTrue();

        id.ToString().ShouldBe(canonical);
        id.Number.ShouldBe(number);
        id.Edition.ShouldBe(canonical[..canonical.LastIndexOf('/')]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("oz/en/c1")]
    [InlineData("oz/en/c0000")]
    [InlineData("oz/en/c000")]
    [InlineData("oz/eng/c01")]
    [InlineData("oz/en/c01/")]
    public void ChapterId_rejects_malformed_ids(string? value) =>
        ChapterId.TryParse(value, out _).ShouldBeFalse();

    [Fact]
    public async Task OpenApi_lists_the_endpoints()
    {
        using var client = fixture.Factory.CreateClient();

        var document = JsonNode.Parse(await client.GetStringAsync("/openapi/v1.json", Ct))!;

        var books = document["paths"]!["/api/books"]!["get"].ShouldNotBeNull();
        books["operationId"]!.GetValue<string>().ShouldBe("ListBooks");
        books["responses"]!["200"].ShouldNotBeNull();
        var chapter = document["paths"]!["/api/chapters/{id}"]!["get"].ShouldNotBeNull();
        chapter["operationId"]!.GetValue<string>().ShouldBe("GetChapter");
        chapter["responses"]!["200"].ShouldNotBeNull();
        chapter["responses"]!["400"].ShouldNotBeNull();
        chapter["responses"]!["404"].ShouldNotBeNull();
    }

    private static async Task<Edition> EditionAsync(string id) => (await Corpus.Value).FindEdition(id).ShouldNotBeNull();

    private static ChapterLink Link(Chapter chapter) => new(chapter.Id, chapter.Number, chapter.Title);

    private static void ShouldMatch(IReadOnlyList<ChapterParagraph> actual, IReadOnlyList<Paragraph> expected)
    {
        actual.Select(p => p.Id).ShouldBe(expected.Select(p => p.Id.ToString()));
        for (var i = 0; i < expected.Count; i++)
        {
            var (item, paragraph) = (actual[i], expected[i]);
            item.Kind.ShouldBe(paragraph.Kind == ParagraphKind.Verse ? "verse" : "prose");
            item.Start.ShouldBe(paragraph.Start);
            item.End.ShouldBe(paragraph.End);
            item.Text.ShouldBe(paragraph.Text);
        }
    }

    private static async Task<JsonNode> ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.ShouldBe(status, await response.Content.ReadAsStringAsync(Ct));
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
        problem["code"]!.GetValue<string>().ShouldBe(code);
        return problem;
    }

    private async Task<ChapterResponse> GetAsync(string path)
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.GetAsync(path, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<ChapterResponse>(JsonSerializerOptions.Web, Ct)).ShouldNotBeNull();
    }
}
