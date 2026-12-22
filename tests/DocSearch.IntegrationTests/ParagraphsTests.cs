using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.Api.Modules.Paragraphs;
using DocSearch.Core.Corpus;
using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;

namespace DocSearch.IntegrationTests;

/// <summary>
/// <c>GET /api/paragraphs/{id}</c> (I15) over the imported books (the search tests' fixture: its own database with the
/// books imported through the fake provider): the paragraph and its neighbors in the same chapter, checked against the
/// corpus files, the chapter edges, and the 400 and 404 Problem Details.
/// </summary>
public sealed class ParagraphsTests(SearchApiFixture fixture, PostgresFixture postgres) : IClassFixture<SearchApiFixture>
{
    private static readonly Lazy<Task<BookCorpus>> Corpus = new(() =>
        BookCorpus.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), "data", "books")));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_paragraph_comes_with_two_neighbors_on_each_side_by_default()
    {
        var oz = await EditionAsync("oz/en");
        var chapter = oz.Chapters.Single(c => c.Number == 2);
        var target = chapter.Paragraphs[5];

        var response = await GetAsync($"/api/paragraphs/{target.Id}");

        response.Id.ShouldBe(target.Id.ToString());
        response.Book.ShouldBe("oz");
        response.Edition.ShouldBe("oz/en");
        response.Language.ShouldBe("en");
        response.BookTitle.ShouldBe(oz.Title);
        response.Chapter.ShouldBe(new ParagraphChapter("oz/en/c02", 2, chapter.Title));
        ShouldMatch(response.Paragraphs, chapter.Paragraphs.Skip(3).Take(5), target);
        response.HasBefore.ShouldBeTrue();
        response.HasAfter.ShouldBeTrue();
    }

    [Fact]
    public async Task Before_and_after_set_the_window()
    {
        var oz = await EditionAsync("oz/en");
        var chapter = oz.Chapters.Single(c => c.Number == 3);
        var target = chapter.Paragraphs[10];

        var none = await GetAsync($"/api/paragraphs/{target.Id}?before=0&after=0");
        var wide = await GetAsync($"/api/paragraphs/{target.Id}?before=4&after=1");

        ShouldMatch(none.Paragraphs, [target], target);
        none.HasBefore.ShouldBeTrue();
        none.HasAfter.ShouldBeTrue();
        ShouldMatch(wide.Paragraphs, chapter.Paragraphs.Skip(6).Take(6), target);
    }

    [Fact]
    public async Task The_window_stops_at_the_edges_of_the_chapter()
    {
        var oz = await EditionAsync("oz/en");
        var chapter = oz.Chapters.Single(c => c.Number == 2);
        var first = chapter.Paragraphs[0];
        var last = chapter.Paragraphs[^1];

        var atStart = await GetAsync($"/api/paragraphs/{first.Id}");
        var atEnd = await GetAsync($"/api/paragraphs/{last.Id}?before=1&after=20");
        var whole = await GetAsync($"/api/paragraphs/{chapter.Paragraphs[1].Id}?before=20&after=20");

        // The previous chapter's last paragraph is not a neighbor.
        ShouldMatch(atStart.Paragraphs, chapter.Paragraphs.Take(3), first);
        atStart.HasBefore.ShouldBeFalse();
        atStart.HasAfter.ShouldBeTrue();
        ShouldMatch(atEnd.Paragraphs, chapter.Paragraphs.TakeLast(2), last);
        atEnd.HasBefore.ShouldBeTrue();
        atEnd.HasAfter.ShouldBeFalse();
        ShouldMatch(whole.Paragraphs, chapter.Paragraphs.Take(22), chapter.Paragraphs[1]);
        whole.HasBefore.ShouldBeFalse();
        whole.HasAfter.ShouldBe(chapter.Paragraphs.Count > 22);
    }

    [Fact]
    public async Task Verse_paragraphs_keep_their_kind_and_line_breaks()
    {
        var alice = await EditionAsync("alice/en");
        var verse = alice.Paragraphs.First(p => p.Kind == ParagraphKind.Verse && p.Text.Contains('\n', StringComparison.Ordinal));

        var response = await GetAsync($"/api/paragraphs/{verse.Id}?before=0&after=0");

        var item = response.Paragraphs.ShouldHaveSingleItem();
        item.Kind.ShouldBe("verse");
        item.Text.ShouldBe(verse.Text);
        item.Text.ShouldContain('\n');
    }

    [Fact]
    public async Task Kind_is_lower_case_in_the_json()
    {
        using var client = fixture.Factory.CreateClient();

        var json = JsonNode.Parse(await client.GetStringAsync("/api/paragraphs/oz/en/c02/p001?before=0&after=0", Ct))!;

        json["paragraphs"]![0]!["kind"]!.GetValue<string>().ShouldBe("prose");
        json["paragraphs"]![0]!["target"]!.GetValue<bool>().ShouldBeTrue();
        json["chapter"]!["id"]!.GetValue<string>().ShouldBe("oz/en/c02");
    }

    [Fact]
    public async Task An_id_with_escaped_slashes_is_found()
    {
        var response = await GetAsync("/api/paragraphs/oz%2Fen%2Fc02%2Fp001");

        response.Id.ShouldBe("oz/en/c02/p001");
    }

    [Theory]
    [InlineData("oz/en/c02/p999")]
    [InlineData("oz/en/c99/p001")]
    [InlineData("narnia/en/c01/p001")]
    [InlineData("oz/ru/c01/p001")]
    public async Task An_unknown_paragraph_is_404(string id)
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync($"/api/paragraphs/{id}", Ct);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, ParagraphsModule.Codes.ParagraphNotFound);
    }

    [Theory]
    [InlineData("/api/paragraphs/oz/en/c02")]
    [InlineData("/api/paragraphs/oz/en/c2/p1")]
    [InlineData("/api/paragraphs/oz/en/c02/p000")]
    [InlineData("/api/paragraphs/oz/en/c02/p001/extra")]
    [InlineData("/api/paragraphs/Oz/EN/c02/p001")]
    [InlineData("/api/paragraphs/")]
    public async Task A_malformed_id_is_400(string path)
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync(path, Ct);

        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, ParagraphsModule.Codes.InvalidParagraphId);
        problem["errors"]!["id"].ShouldNotBeNull();
    }

    [Theory]
    [InlineData("before=-1", "before")]
    [InlineData("before=21", "before")]
    [InlineData("after=-1", "after")]
    [InlineData("before=2&after=21", "after")]
    public async Task Neighbors_out_of_range_are_400(string query, string field)
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync($"/api/paragraphs/oz/en/c02/p001?{query}", Ct);

        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, ParagraphsModule.Codes.NeighborsOutOfRange);
        problem["errors"]![field].ShouldNotBeNull();
    }

    [Fact]
    public async Task A_paragraph_is_404_while_nothing_is_imported()
    {
        var connectionString = await postgres.CreateDatabaseAsync($"empty_{Guid.NewGuid():N}");
        await using var factory = new DocSearchApiFactory(postgres, connectionString);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/paragraphs/oz/en/c02/p001", Ct);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, ParagraphsModule.Codes.ParagraphNotFound);
    }

    [Fact]
    public async Task OpenApi_lists_the_endpoint()
    {
        using var client = fixture.Factory.CreateClient();

        var document = JsonNode.Parse(await client.GetStringAsync("/openapi/v1.json", Ct))!;

        var operation = document["paths"]!["/api/paragraphs/{id}"]!["get"].ShouldNotBeNull();
        operation["operationId"]!.GetValue<string>().ShouldBe("GetParagraph");
        operation["parameters"]!.AsArray().Select(p => p!["name"]!.GetValue<string>()).ShouldBe(["id", "before", "after", "version"], ignoreOrder: true);
        operation["responses"]!["200"].ShouldNotBeNull();
        operation["responses"]!["400"].ShouldNotBeNull();
        operation["responses"]!["404"].ShouldNotBeNull();
    }

    private static async Task<Edition> EditionAsync(string id) => (await Corpus.Value).FindEdition(id).ShouldNotBeNull();

    private static void ShouldMatch(IReadOnlyList<ParagraphItem> actual, IEnumerable<Paragraph> expected, Paragraph target)
    {
        var expectedList = expected.ToList();
        actual.Select(p => p.Id).ShouldBe(expectedList.Select(p => p.Id.ToString()));
        for (var i = 0; i < expectedList.Count; i++)
        {
            var (item, paragraph) = (actual[i], expectedList[i]);
            item.Kind.ShouldBe(paragraph.Kind == ParagraphKind.Verse ? "verse" : "prose");
            item.Start.ShouldBe(paragraph.Start);
            item.End.ShouldBe(paragraph.End);
            item.Text.ShouldBe(paragraph.Text);
            item.Target.ShouldBe(paragraph.Id == target.Id);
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

    private async Task<ParagraphResponse> GetAsync(string path)
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.GetAsync(path, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<ParagraphResponse>(JsonSerializerOptions.Web, Ct)).ShouldNotBeNull();
    }
}
