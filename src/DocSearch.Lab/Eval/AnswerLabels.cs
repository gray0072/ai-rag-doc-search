using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using DocSearch.AI.Usage;
using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;
using DocSearch.Lab.Pipeline;

namespace DocSearch.Lab.Eval;

/// <summary>
/// One answer of a labels file (judge calibration, spec 07 §5): what the model was asked and given, what it said, and the
/// labels a person fills in. <see cref="Reference"/> is set when correctness is graded (answerable questions),
/// <see cref="Context"/> when faithfulness is (answers with passages).
/// </summary>
public sealed record AnswerLabel
{
    /// <summary><c>oz-017/ru@deepseek-flash</c>.</summary>
    public required string Id { get; init; }

    /// <summary>The report and run the answer comes from.</summary>
    public required string Source { get; init; }

    public required string Query { get; init; }

    public required string Type { get; init; }

    public required string Question { get; init; }

    public string? Reference { get; init; }

    /// <summary>The passage block the model got, as it was rendered.</summary>
    public string? Context { get; init; }

    public required string Answer { get; init; }

    /// <summary>Hand label: 2 correct and complete, 1 partly, 0 wrong (null: not graded).</summary>
    public int? Correctness { get; init; }

    /// <summary>Hand label: every claim of the answer is supported by the passages (null: not graded).</summary>
    public bool? Faithful { get; init; }

    /// <summary>Who labeled: <c>owner</c>, <c>agent</c>, ….</summary>
    public string? Labeler { get; init; }

    public string? Notes { get; init; }
}

public static partial class AnswerLabels
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>The answers of a run that a judge would grade: not refusals, with the passage block rebuilt from the chunk ids.</summary>
    public static List<AnswerLabel> Candidates(AnswerRun run, string source, BookCorpus corpus, IReadOnlyList<GoldenQuestion> golden)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(corpus);
        ArgumentNullException.ThrowIfNull(golden);
        var byId = golden.ToDictionary(q => q.Id, StringComparer.Ordinal);
        var config = run.Config.Deserialize<PipelineConfig>(PipelineConfig.JsonOptions) ?? throw new InvalidDataException($"{source}: no configuration.");
        var questions = run.Queries.Where(o => !o.Refused && (o.Answerable || o.Passages.Count > 0)).ToList();
        Dictionary<string, Core.Chunking.Chunk>? chunks = null;
        if (questions.Any(o => o.Passages.Count > 0))
        {
            var chunker = IndexBuilder.CreateChunker(config.Index.Chunking);
            chunks = config.Editions.Select(e => corpus.FindEdition(e) ?? throw new InvalidDataException($"No edition '{e}'."))
                .SelectMany(chunker.Split)
                .ToDictionary(c => c.Id, StringComparer.Ordinal);
        }

        return
        [
            .. questions.Select(o =>
            {
                string? context = null;
                if (o.Passages.Count > 0)
                {
                    var ranked = o.Passages.Select(id => chunks![id]).ToList();
                    context = ContextAssembler.Assemble(
                        ranked, corpus.FindEdition, ranked.Count, int.MaxValue, PassageOrders.Rank, O200kTokenCounter.Instance, config.Answer?.Neighbors ?? 0).Render();
                }

                var question = byId.GetValueOrDefault(o.Question) ?? throw new InvalidDataException($"{source}: question {o.Question} is not in the golden set.");
                return new AnswerLabel
                {
                    Id = $"{o.Query}@{run.Name}",
                    Source = source,
                    Query = o.Query,
                    Type = o.Type,
                    Question = question.Question.Get(o.Language),
                    Reference = question.Answerable ? question.Answer : null,
                    Context = context,
                    Answer = o.Answer,
                };
            }),
        ];
    }

    /// <summary>
    /// <paramref name="count"/> answers, taken in turn from each pool in id-hash order (a fixed sample), at most one per
    /// question so the sheet covers many questions.
    /// </summary>
    public static IReadOnlyList<AnswerLabel> Draw(IReadOnlyList<List<AnswerLabel>> pools, int count)
    {
        ArgumentNullException.ThrowIfNull(pools);
        var queues = pools.Select(p => new Queue<AnswerLabel>(p.OrderBy(l => GoldenSplit.Hash(l.Id), StringComparer.Ordinal))).ToList();
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var drawn = new List<AnswerLabel>();
        while (drawn.Count < count && queues.Any(q => q.Count > 0))
        {
            foreach (var queue in queues)
            {
                while (queue.Count > 0)
                {
                    var next = queue.Dequeue();
                    if (taken.Add(next.Query[..next.Query.IndexOf('/', StringComparison.Ordinal)]))
                    {
                        drawn.Add(next);
                        break;
                    }
                }

                if (drawn.Count == count)
                {
                    break;
                }
            }
        }

        return drawn;
    }

    public static async Task SaveAsync(string path, IEnumerable<AnswerLabel> labels, CancellationToken cancellationToken)
    {
        var text = string.Concat(labels.Select(l => JsonSerializer.Serialize(l, Json) + "\n"));
        await File.WriteAllTextAsync(path, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    public static async Task<IReadOnlyList<AnswerLabel>> LoadAsync(string path, CancellationToken cancellationToken)
    {
        var lines = await File.ReadAllLinesAsync(path, cancellationToken).ConfigureAwait(false);
        var labels = new List<AnswerLabel>();
        for (var i = 0; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            try
            {
                labels.Add(JsonSerializer.Deserialize<AnswerLabel>(lines[i], Json) ?? throw new JsonException("null line"));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"{path}:{i + 1}: {ex.Message}", ex);
            }
        }

        var invalid = labels.FirstOrDefault(l => l.Correctness is not (null or 0 or 1 or 2) || (l.Correctness is not null && l.Reference is null) || (l.Faithful is not null && l.Context is null));
        return invalid is null
            ? labels
            : throw new InvalidDataException($"{path}: {invalid.Id}: correctness must be 0, 1 or 2 and needs a reference; faithful needs a context.");
    }

    /// <summary>The paragraph ids of a rendered passage block.</summary>
    public static IReadOnlySet<string> IdsOf(string context) =>
        IdLine().Matches(context ?? "").Select(m => m.Groups["id"].Value).ToHashSet(StringComparer.Ordinal);

    [GeneratedRegex(@"^\[(?<id>[a-z0-9]+(?:-[a-z0-9]+)*/[a-z]{2}/c\d{2,3}/p\d{3,4})\]", RegexOptions.Multiline)]
    private static partial Regex IdLine();
}

/// <summary>Agreement of one judge with the hand labels (spec 07 §5): Cohen's kappa for correctness, accuracy for faithfulness.</summary>
public sealed record JudgeAgreement(
    string Profile,
    string Model,
    string Prompts,
    IReadOnlyList<(AnswerLabel Item, int Human, int? Judge)> Grades,
    IReadOnlyList<(AnswerLabel Item, bool Human, bool? Judge)> Faithfulness,
    IReadOnlyList<UsageLine> Usage)
{
    /// <summary>A judge whose correctness kappa is below this is not used for conclusions.</summary>
    public const double MinKappa = 0.6;

    /// <summary>Cost of the judge calls from their tokens and the pricing table, cache hits included.</summary>
    public decimal? Usd { get; init; }

    public static JudgeAgreement Compute(string profile, string model, string prompts, IReadOnlyList<(AnswerLabel Item, JudgeVerdict Verdict)> verdicts, IReadOnlyList<UsageLine> usage)
    {
        ArgumentNullException.ThrowIfNull(verdicts);
        return new JudgeAgreement(
            profile,
            model,
            prompts,
            [.. verdicts.Where(v => v.Item.Correctness is not null).Select(v => (v.Item, v.Item.Correctness!.Value, v.Verdict.Grade))],
            [.. verdicts.Where(v => v.Item.Faithful is not null).Select(v => (v.Item, v.Item.Faithful!.Value, v.Verdict.Claims is null ? (bool?)null : v.Verdict.Claims.All(c => c.Supported)))],
            usage);
    }

    public double Kappa => Agreement.CohensKappa([.. Grades.Where(g => g.Judge is not null).Select(g => (g.Human, g.Judge!.Value))]);

    public double Exact => Agreement.Accuracy([.. Grades.Where(g => g.Judge is not null).Select(g => (g.Human, g.Judge!.Value))]);

    public double FaithfulAccuracy => Agreement.Accuracy([.. Faithfulness.Where(f => f.Judge is not null).Select(f => (f.Human, f.Judge!.Value))]);

    /// <summary>Not a number when the hand labels have one class: kappa is then 0 whatever the judge says.</summary>
    public double FaithfulKappa => Faithfulness.Select(f => f.Human).Distinct().Count() < 2
        ? double.NaN
        : Agreement.CohensKappa([.. Faithfulness.Where(f => f.Judge is not null).Select(f => (f.Human, f.Judge!.Value))]);

    private static string Format(double value) => double.IsNaN(value) ? "n/a" : value.ToString("0.00", CultureInfo.InvariantCulture);

    public static string Write(IReadOnlyList<JudgeAgreement> results, string file, IReadOnlyList<AnswerLabel> items)
    {
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(items);
        var md = new StringBuilder();
        var labelers = string.Join(", ", items.Select(i => i.Labeler ?? "unknown").Distinct(StringComparer.Ordinal));
        md.AppendLine("# EXP-07 — judge agreement with hand labels");
        md.AppendLine();
        md.AppendLine(Invariant($"Labels: `{Path.GetFileName(file)}`, {items.Count} answers ({items.Count(i => i.Correctness is not null)} graded for correctness, {items.Count(i => i.Faithful is not null)} for faithfulness), labeled by {labelers}. A judge with correctness kappa below {MinKappa:0.0} is not used for conclusions. Faithfulness kappa is n/a when the hand labels have one class."));
        md.AppendLine();
        md.AppendLine("| Judge | Model | Prompts | Correctness: Cohen's kappa | exact | judge failed | Faithful: accuracy | kappa | judge failed | USD |");
        md.AppendLine("|---|---|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var r in results)
        {
            var usd = r.Usd is { } cost ? AiUsageLedger.FormatCost(cost)
                : r.Usage.Any(u => u.CostUsd is not null) ? AiUsageLedger.FormatCost(r.Usage.Sum(u => u.CostUsd ?? 0)) : "—";
            md.AppendLine(Invariant(
                $"| {r.Profile} | `{r.Model}` | `{r.Prompts}` | {Format(r.Kappa)} | {Format(r.Exact)} | {r.Grades.Count(g => g.Judge is null)} | {Format(r.FaithfulAccuracy)} | {Format(r.FaithfulKappa)} | {r.Faithfulness.Count(f => f.Judge is null)} | {usd} |"));
        }

        foreach (var r in results)
        {
            md.AppendLine();
            md.AppendLine(Invariant($"## {r.Profile}"));
            md.AppendLine();
            md.AppendLine("Correctness, rows human, columns judge:");
            md.AppendLine();
            md.AppendLine("| human \\ judge | 0 | 1 | 2 | failed |");
            md.AppendLine("|---|---:|---:|---:|---:|");
            for (var h = 0; h <= 2; h++)
            {
                var row = r.Grades.Where(g => g.Human == h).ToList();
                md.AppendLine(Invariant($"| {h} | {row.Count(g => g.Judge == 0)} | {row.Count(g => g.Judge == 1)} | {row.Count(g => g.Judge == 2)} | {row.Count(g => g.Judge is null)} |"));
            }

            md.AppendLine();
            md.AppendLine("Disagreements:");
            md.AppendLine();
            var any = false;
            foreach (var (item, human, judge) in r.Grades.Where(g => g.Judge != g.Human))
            {
                md.AppendLine(Invariant($"- correctness {item.Id}: human {human}, judge {judge?.ToString(CultureInfo.InvariantCulture) ?? "failed"}{(item.Notes is null ? "" : $" ({item.Notes})")}"));
                any = true;
            }

            foreach (var (item, human, judge) in r.Faithfulness.Where(f => f.Judge != f.Human))
            {
                md.AppendLine(Invariant($"- faithful {item.Id}: human {human}, judge {judge?.ToString() ?? "failed"}{(item.Notes is null ? "" : $" ({item.Notes})")}"));
                any = true;
            }

            if (!any)
            {
                md.AppendLine("None.");
            }
        }

        return md.ToString();
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
