using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.UnitTests.AI;

namespace DocSearch.UnitTests.Lab;

/// <summary>The acceptance criteria of I02 against a fake provider: <c>lab embed</c>, <c>lab chat</c>, <c>lab models list</c>.</summary>
public sealed class AiCommandsTests : IDisposable
{
    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task Embed_twice_with_the_same_text_calls_the_model_once_and_logs_a_cache_hit()
    {
        (await RunAsync("embed", "Dorothy lived in Kansas.")).ShouldBe(0);
        (await RunAsync("embed", "Dorothy lived in Kansas.")).ShouldBe(0);

        _fake.Count("/embeddings").ShouldBe(1);
        _error.ToString().ShouldContain("info: embed embed: 1 texts, cache hits 0, misses 1");
        _error.ToString().ShouldContain("info: embed embed: 1 texts, cache hits 1, misses 0");
        _output.ToString().ShouldContain("Profile embed (fake-embed), document prefix \"passage: \"");
        _output.ToString().ShouldContain("[1] 8 dimensions, norm 1.0000");
    }

    [Fact]
    public async Task Embed_of_several_texts_prints_the_similarity_to_the_first()
    {
        (await RunAsync("embed", "--query", "silver shoes", "silver shoes", "golden cap")).ShouldBe(0);

        _output.ToString().ShouldContain("query prefix \"query: \"");
        _output.ToString().ShouldContain("[2] 8 dimensions, norm 1.0000, cosine to [1] 1.0000");
        _fake.Count("/embeddings").ShouldBe(2);
    }

    [Fact]
    public async Task Chat_prints_the_answer_the_prompt_version_and_the_cost()
    {
        (await RunAsync("chat", "Who is Dorothy?")).ShouldBe(0);
        (await RunAsync("chat", "Who is Dorothy?")).ShouldBe(0);

        var output = _output.ToString();
        output.ShouldContain("Dorothy is a girl from Kansas.");
        output.ShouldContain("Prompt lab-chat.v1, temperature 0");
        output.ShouldContain("40 input / 10 output tokens, 0.00006 USD");
        output.ShouldContain(", from cache");
        _fake.Count("/chat/completions").ShouldBe(1);
    }

    [Fact]
    public async Task Models_list_marks_the_models_that_profiles_use()
    {
        (await RunAsync("models", "list", "--provider", "local")).ShouldBe(0);

        var output = _output.ToString();
        output.ShouldContain("| fake-embed | /models | embeddings | loaded |  | 2,048 |  |  | embedding embed |");
        output.ShouldContain("| fake-chat | /models | llm |");
        output.ShouldContain("2 of 2 models shown.");
    }

    [Fact]
    public async Task A_provider_error_is_one_line_and_exit_code_3()
    {
        (await RunAsync("chat", "Hi", "--profile", "cloud-chat")).ShouldBe(3);

        _error.ToString().ShouldContain("AI:Providers:cloud:ApiKey is not set");
    }

    [Fact]
    public void The_lab_appsettings_are_valid_and_lists_are_not_doubled_by_the_binder()
    {
        var options = LabAi.LoadOptions(LabAi.LoadConfiguration());

        AiOptionsValidator.Validate(options).ShouldBeEmpty();
        options.EmbeddingProfiles.ShouldContainKey(options.DefaultEmbeddingProfile);
        options.ChatProfiles.ShouldContainKey(options.DefaultChatProfile);
        options.GetProvider("lmstudio").ModelsPaths.ShouldBe(["/../api/v0/models"]);
        options.ChatProfiles.Values.Where(p => p.Provider == "lmstudio").ShouldAllBe(p => p.Temperature == 0);
    }

    private Task<int> RunAsync(params string[] args)
    {
        var path = _folder.File("ai-cache.db");
        LabAiFactory factory = log => LabAi.Open(TestAi.Options(), SqliteAiCache.Open(path), log, _fake.CreateHandler);
        return LabCli.Create(_output, _error, factory).Parse(args).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);
    }
}
