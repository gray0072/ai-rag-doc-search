using System.Globalization;
using System.Text.Json;
using DocSearch.Core.Answering;
using DocSearch.Pipeline.Answering;
using Microsoft.AspNetCore.Http.Features;

namespace DocSearch.Api.Modules.Answers;

/// <summary>
/// The Server-Sent Events of <c>POST /api/ask</c> (spec 09 §4), written to the response by hand: each event is
/// <c>event: &lt;name&gt;</c>, one line <c>data: &lt;JSON&gt;</c> and a blank line, flushed at once. It is the agent's
/// observer, so the <c>model</c>, <c>search</c> and <c>read</c> events go out in the order of the trace, while the agent
/// works. The agent calls the observer one call at a time, so writes never overlap.
/// </summary>
internal sealed class AskEventStream(HttpResponse response, JsonSerializerOptions json) : IAgentObserver
{
    public const string ContentType = "text/event-stream";

    /// <summary>True when the first event was written: from then on a failure is an <c>error</c> event, not a status code.</summary>
    public bool Started { get; private set; }

    /// <summary>Whether the request asks for the stream: <c>Accept</c> names <c>text/event-stream</c>.</summary>
    public static bool IsRequested(HttpRequest request) =>
        request.GetTypedHeaders().Accept.Any(a => string.Equals(a.MediaType.Value, ContentType, StringComparison.OrdinalIgnoreCase));

    public async Task WriteAsync(string name, object data, CancellationToken cancellationToken)
    {
        if (!Started)
        {
            Started = true;
            response.StatusCode = StatusCodes.Status200OK;
            response.ContentType = ContentType;
            response.Headers.CacheControl = "no-cache";
            // Proxies such as nginx buffer responses unless told not to; the events must arrive while the agent works.
            response.Headers["X-Accel-Buffering"] = "no";
            response.HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        }

        await response.WriteAsync(Format(name, JsonSerializer.Serialize(data, data.GetType(), json)), cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }

    public async ValueTask ModelCalledAsync(AgentModelCall modelCall, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(modelCall);
        await WriteAsync(
            "model",
            new AskModelEvent(modelCall.Step, modelCall.Kind, Math.Round(modelCall.Ms, 1), modelCall.InputTokens, modelCall.OutputTokens, modelCall.Text),
            cancellationToken);
    }

    public async ValueTask ToolCalledAsync(AgentToolCall toolCall, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(toolCall);
        if (ToEvent(toolCall) is { } toolEvent)
        {
            await WriteAsync(toolEvent.Name, toolEvent.Data, cancellationToken);
        }
    }

    /// <summary>One event: the name line, one data line (the JSON has no line breaks), a blank line.</summary>
    public static string Format(string name, string data) => $"event: {name}\ndata: {data}\n\n";

    /// <summary>
    /// The <c>search</c> or <c>read</c> event of a tool call, its arguments read from the JSON the model sent. A call of
    /// a tool that does not exist has no event (the JSON response lists it under <c>steps</c>).
    /// </summary>
    public static (string Name, object Data)? ToEvent(AgentToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);
        var arguments = Parse(call.Arguments);
        var ms = Math.Round(call.Ms, 1);
        return call.Tool switch
        {
            AgentTools.Search => (AgentTools.Search, new AskSearchEvent(
                call.Step, Text(arguments, "query"), Text(arguments, "book") ?? Books(arguments), call.Passages, call.Tokens, ms, call.Error)),
            AgentTools.Read => (AgentTools.Read, new AskReadEvent(
                call.Step, Text(arguments, "id"), Integer(arguments, "n"), call.Passages, call.Tokens, ms, call.Error)),
            _ => null,
        };
    }

    private static JsonElement? Parse(string arguments)
    {
        try
        {
            using var document = JsonDocument.Parse(arguments);
            return document.RootElement.ValueKind == JsonValueKind.Object ? document.RootElement.Clone() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement? arguments, string name) =>
        arguments is { } e && e.TryGetProperty(name, out var value)
            ? value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Null => null,
                _ => value.GetRawText(),
            }
            : null;

    /// <summary>The <c>n</c> of <c>read</c>: a number, or a number in a string (the agent accepts both); default 3, as the tool's.</summary>
    private static int? Integer(JsonElement? arguments, string name)
    {
        if (arguments is not { } e || !e.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return 3;
        }

        var text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
        if (string.IsNullOrWhiteSpace(text))
        {
            return 3;
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && number == Math.Floor(number) && Math.Abs(number) < 1000
            ? (int)number
            : null;
    }

    /// <summary>The books of a RAG retrieval with a filter, comma-separated.</summary>
    private static string? Books(JsonElement? arguments) =>
        arguments is { } e && e.TryGetProperty("books", out var books) && books.ValueKind == JsonValueKind.Array
            ? string.Join(",", books.EnumerateArray().Select(b => b.GetString()))
            : null;
}
