using System.CommandLine;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Corpus;
using DocSearch.Lab.Dataset;
using DocSearch.Lab.Eval;
using DocSearch.Pipeline;

namespace DocSearch.Lab;

/// <summary>
/// The command tree of the lab: <c>lab corpus stats|show|find</c>, <c>lab models list</c>, <c>lab embed</c>,
/// <c>lab chat</c>, <c>lab cache stats</c>, <c>lab dataset validate|stats|split|review|draft|translate</c>,
/// <c>lab index build</c>, <c>lab chunks inspect</c>, <c>lab search</c>, <c>lab eval retrieval|diff|closed-book</c>; ask comes in I08.
/// </summary>
public static class LabCli
{
    /// <param name="output">Results of the commands.</param>
    /// <param name="error">Errors and log lines.</param>
    /// <param name="ai">Opens the AI session of a command; null for the configured providers (tests pass fakes).</param>
    /// <param name="timeProvider">Clock of timings and report dates; null for the system clock.</param>
    /// <param name="apiTransport">HTTP handler of <c>lab eval retrieval --api</c> and <c>lab eval answers --api</c>; null for a real connection (tests pass fakes).</param>
    public static RootCommand Create(
        TextWriter output, TextWriter error, LabAiFactory? ai = null, TimeProvider? timeProvider = null, Func<HttpMessageHandler>? apiTransport = null)
    {
        var books = new Option<string?>("--books")
        {
            Description = "Corpus folder. Default: data/books of the repository that contains the current folder.",
            Recursive = true,
        };

        var root = new RootCommand("DocSearch research lab: RAG experiments over three public-domain books.");
        root.Options.Add(books);
        root.Subcommands.Add(CreateCorpusCommand(books, output, error));
        root.Subcommands.Add(DatasetCommands.Create(books, ai ?? LabAi.Open, output, error));
        foreach (var command in AiCommands.Create(ai ?? LabAi.Open, output, error))
        {
            root.Subcommands.Add(command);
        }

        foreach (var command in EvalCommands.Create(books, ai ?? LabAi.Open, output, error, timeProvider ?? TimeProvider.System, apiTransport))
        {
            root.Subcommands.Add(command);
        }

        return root;
    }

    private static Command CreateCorpusCommand(Option<string?> books, TextWriter output, TextWriter error)
    {
        var corpus = new Command("corpus", "Inspect the corpus: statistics, paragraphs by id, quotes.");

        var stats = new Command("stats", "Per edition: chapters, paragraphs, words, tokens, shortest and longest paragraph.");
        stats.SetAction((result, ct) => RunAsync(result.GetValue(books), error, c =>
        {
            CorpusReport.WriteStats(c, O200kTokenCounter.Instance, output);
            return 0;
        }, ct));

        var id = new Argument<string>("id") { Description = "Paragraph id, e.g. oz/en/c02/p001." };
        var context = new Option<int>("--context", "-c")
        {
            Description = "Neighbor paragraphs to show on each side.",
            DefaultValueFactory = _ => 1,
        };
        var show = new Command("show", "Print a paragraph with its neighbors.") { id, context };
        show.SetAction((result, ct) => RunAsync(result.GetValue(books), error, c =>
            CorpusReport.WriteParagraph(c, result.GetValue(id)!, Math.Max(0, result.GetValue(context)), output, error), ct));

        var quote = new Argument<string>("quote") { Description = "Text to find (case-insensitive; quotes, dashes and whitespace are folded)." };
        var edition = new Option<string?>("--edition", "-e") { Description = "Edition (oz/en), book (oz) or language (ru). Default: all." };
        var find = new Command("find", "List the paragraphs that contain a quote.") { quote, edition };
        find.SetAction((result, ct) => RunAsync(result.GetValue(books), error, c =>
            CorpusReport.WriteMatches(c, result.GetValue(quote)!, result.GetValue(edition), output, error), ct));

        corpus.Subcommands.Add(stats);
        corpus.Subcommands.Add(show);
        corpus.Subcommands.Add(find);
        return corpus;
    }

    private static async Task<int> RunAsync(string? books, TextWriter error, Func<BookCorpus, int> action, CancellationToken cancellationToken)
    {
        try
        {
            var directory = books ?? RepositoryPaths.FindBooksDirectory();
            var corpus = await BookCorpus.LoadAsync(directory, cancellationToken).ConfigureAwait(false);
            return action(corpus);
        }
        catch (Exception ex) when (ex is CorpusFormatException or DirectoryNotFoundException)
        {
            await error.WriteLineAsync(ex.Message).ConfigureAwait(false);
            return 2;
        }
    }
}
