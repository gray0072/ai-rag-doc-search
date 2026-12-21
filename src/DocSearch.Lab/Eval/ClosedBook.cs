using System.CommandLine;
using System.Text;
using DocSearch.AI.Usage;
using DocSearch.Core.Evaluation;
using DocSearch.Lab.Ai;
using DocSearch.Pipeline;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Eval;

/// <summary>
/// <c>lab eval closed-book</c> (EXP-01): a chat model answers golden questions from memory, without retrieval, given
/// only the book's title. It shows how much a model already knows about these books, which decides how much a
/// correct answer of the RAG pipeline proves. A minimal answer call: the real answerer and the judge come in I08, so
/// the sheet has an empty grade column for a reader (0 wrong, 1 partly, 2 correct and complete, as in spec 07 §5).
/// </summary>
public static class ClosedBook
{
    public const string PromptName = "closed-book";

    public static Command CreateCommand(
        Option<string?> books, Option<string?> file, Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var profile = new Option<string?>("--profile", "-p") { Description = "Chat profile. Default: AI:DefaultChatProfile." };
        var count = new Option<int>("--count", "-n") { Description = "Questions in the sample.", DefaultValueFactory = _ => 30 };
        var split = new Option<string>("--split", "-s") { Description = "dev, test or all.", DefaultValueFactory = _ => Splits.Test };
        split.AcceptOnlyFromAmong(Splits.Dev, Splits.Test, "all");
        var experiment = new Option<string>("--exp", "-e") { Description = "Experiment id of the sheet's file name.", DefaultValueFactory = _ => "EXP-01" };
        var command = new Command("closed-book", "Answer a sample of answerable English questions without retrieval and write a sheet to grade.")
        {
            profile, count, split, experiment,
        };
        command.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var corpus = await EvalCommands.LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var (set, _) = await EvalCommands.LoadGoldenSetAsync(corpus, r.GetValue(file), ct).ConfigureAwait(false);
            var sample = Sample(set.Questions, r.GetValue(split)!, r.GetValue(count));

            using var session = ai(error);
            var profileName = r.GetValue(profile) ?? session.Providers.Options.DefaultChatProfile;
            var model = session.Providers.Options.GetChatProfile(profileName).Model;
            var client = session.Providers.CreateChatClient(profileName, cacheResponses: true);
            var prompt = session.Prompts.Get(PromptName);

            var rows = new List<(GoldenQuestion Question, string Answer)>();
            foreach (var question in sample)
            {
                var title = corpus.FindEdition($"{question.Book}/en")?.Title ?? question.Book;
                var response = await client.GetResponseAsync(
                    [
                        new ChatMessage(ChatRole.System, prompt.Render(new Dictionary<string, string> { ["book"] = title })),
                        new ChatMessage(ChatRole.User, question.Question.En),
                    ],
                    cancellationToken: ct).ConfigureAwait(false);
                rows.Add((question, response.Text.Trim()));
                output.WriteLine(EvalCommands.Invariant($"{question.Id}: {Flat(response.Text)}"));
            }

            var date = timeProvider.GetLocalNow().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var commit = await GitInfo.DescribeAsync(RepositoryPaths.FindRoot(), ct).ConfigureAwait(false);
            var folder = r.GetValue(reports) ?? Path.Combine(RepositoryPaths.FindRoot(), "evals", "reports");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, $"{date}_{r.GetValue(experiment)}_closed-book-{EvalCommands.Slug(profileName)}.md");
            var usage = session.Ledger.Totals();
            await File.WriteAllTextAsync(path, Sheet(rows, date, commit, set, r.GetValue(split)!, profileName, model, prompt.Id, usage), new UTF8Encoding(false), ct).ConfigureAwait(false);
            output.WriteLine();
            output.WriteLine($"Sheet: {path}");
            return 0;
        }));
        return command;
    }

    /// <summary>Answerable single-book questions of the split, in the order of their id hash (a fixed random sample).</summary>
    public static IReadOnlyList<GoldenQuestion> Sample(IReadOnlyList<GoldenQuestion> questions, string split, int count) =>
    [
        .. questions
            .Where(q => q.Answerable && q.Type != QuestionTypes.CrossBook && (split == "all" || q.Split == split))
            .OrderBy(q => GoldenSplit.Hash(q.Id), StringComparer.Ordinal)
            .Take(count),
    ];

    private static string Sheet(
        List<(GoldenQuestion Question, string Answer)> rows, string date, string commit, GoldenSet set, string split,
        string profile, string model, string promptId, IReadOnlyList<AiUsageTotal> usage)
    {
        var md = new StringBuilder();
        md.Append(EvalCommands.Invariant($"# Closed-book answers — {profile}\n\n"));
        md.Append("| | |\n|---|---|\n");
        md.Append(EvalCommands.Invariant($"| Date | {date} |\n| Commit | `{commit}` |\n| Model | {profile} (`{model}`), prompt `{promptId}`, temperature of the profile |\n"));
        md.Append(EvalCommands.Invariant($"| Sample | {rows.Count} answerable single-book questions of split `{split}`, in English, ordered by id hash; golden set hash `{set.Hash}` |\n"));
        foreach (var u in usage)
        {
            md.Append(EvalCommands.Invariant($"| Usage | {u.Items} calls, {u.CachedItems} from cache, {u.InputTokens:N0} input / {u.OutputTokens:N0} output tokens, {AiUsageLedger.FormatCost(u.CostUsd)}, {u.Elapsed.TotalSeconds:0} s |\n"));
        }

        md.Append("\nGrade: 2 correct and complete, 1 partly correct, 0 wrong or \"I do not know\" (spec 07 §5). Graded by a reader against the reference answer.\n\n");
        md.Append("| # | Id | Type | Question | Reference | Answer | Grade |\n|---:|---|---|---|---|---|---:|\n");
        var n = 0;
        foreach (var (q, answer) in rows)
        {
            md.Append(EvalCommands.Invariant($"| {++n} | {q.Id} | {q.Type} | {Cell(q.Question.En)} | {Cell(q.Answer)} | {Cell(answer)} | |\n"));
        }

        md.Append("\n## Result\n\n_Grades and the share of correct answers are filled in by the reader._\n");
        return md.ToString();
    }

    private static string Cell(string text) => Flat(text).Replace("|", "\\|", StringComparison.Ordinal);

    private static string Flat(string text) => string.Join(' ', text.Split((char[])['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
