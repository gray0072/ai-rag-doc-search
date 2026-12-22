using System.ClientModel;
using DocSearch.Api.Modules.Answers;
using DocSearch.Core.Answering;
using DocSearch.Infrastructure.Answers;
using DocSearch.Infrastructure.Search;

namespace DocSearch.IntegrationTests;

/// <summary>The pure parts of the answers module: the SSE format, the events of tool calls, which failures are the model's.</summary>
public sealed class AskEventStreamTests
{
    private static readonly string[] Chunks = ["oz/en/c01#001"];

    [Fact]
    public void An_event_is_a_name_line_a_data_line_and_a_blank_line() =>
        AskEventStream.Format("done", "{}").ShouldBe("event: done\ndata: {}\n\n");

    [Theory]
    [InlineData("""{"query":"silver shoes","book":"oz"}""", "silver shoes", "oz")]
    [InlineData("""{"query":"silver shoes"}""", "silver shoes", null)]
    [InlineData("""{"query":"silver shoes","books":["alice","oz"]}""", "silver shoes", "alice,oz")]
    [InlineData("not json", null, null)]
    public void A_search_call_is_a_search_event(string arguments, string? query, string? book)
    {
        var (name, data) = AskEventStream.ToEvent(new AgentToolCall(2, AgentTools.Search, arguments, Chunks, 120, 812.345))!.Value;

        name.ShouldBe("search");
        data.ShouldBeOfType<AskSearchEvent>().ShouldBeEquivalentTo(new AskSearchEvent(2, query, book, Chunks, 120, 812.3, null));
    }

    [Theory]
    [InlineData("""{"id":"oz/en/c01/p001","n":2}""", 2)]
    [InlineData("""{"id":"oz/en/c01/p001","n":"-3"}""", -3)]
    [InlineData("""{"id":"oz/en/c01/p001"}""", 3)]
    [InlineData("""{"id":"oz/en/c01/p001","n":"many"}""", null)]
    public void A_read_call_is_a_read_event(string arguments, int? n)
    {
        var (name, data) = AskEventStream.ToEvent(new AgentToolCall(1, AgentTools.Read, arguments, [], 0, 0, "nothing new"))!.Value;

        name.ShouldBe("read");
        var read = data.ShouldBeOfType<AskReadEvent>();
        read.Id.ShouldBe("oz/en/c01/p001");
        read.N.ShouldBe(n);
        read.Error.ShouldBe("nothing new");
    }

    [Fact]
    public void A_call_of_an_unknown_tool_has_no_event() =>
        AskEventStream.ToEvent(new AgentToolCall(1, "browse", "{}", [], 0, 0, "there is no tool 'browse'")).ShouldBeNull();

    [Fact]
    public void Model_failures_are_http_errors_and_timeouts_not_cancellations_or_embeddings()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        AnswerService.IsModelFailure(new HttpRequestException("down"), CancellationToken.None).ShouldBeTrue();
        AnswerService.IsModelFailure(new TimeoutException("slow"), CancellationToken.None).ShouldBeTrue();
        AnswerService.IsModelFailure(new ClientResultException("500"), CancellationToken.None).ShouldBeTrue();
        AnswerService.IsModelFailure(new TaskCanceledException("inner timeout"), CancellationToken.None).ShouldBeTrue();
        AnswerService.IsModelFailure(new OperationCanceledException(cancelled.Token), cancelled.Token).ShouldBeFalse();
        AnswerService.IsModelFailure(new EmbeddingUnavailableException("no key"), CancellationToken.None).ShouldBeFalse();
        AnswerService.IsModelFailure(new InvalidOperationException("bug"), CancellationToken.None).ShouldBeFalse();
    }
}
