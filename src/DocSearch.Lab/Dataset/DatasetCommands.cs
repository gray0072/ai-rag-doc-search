using System.CommandLine;
using System.Globalization;
using System.Text;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Lab.Ai;
using DocSearch.Pipeline;

namespace DocSearch.Lab.Dataset;

/// <summary>
/// <c>lab dataset validate|stats|split|review|draft|translate</c>: building and checking the golden set (I03, spec 07 §1).
/// </summary>
public static class DatasetCommands
{
    public static Command Create(Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error)
    {
        var file = new Option<string?>("--file", "-f") { Description = $"Golden set file. Default: {GoldenSet.DefaultRelativePath} of the repository.", Recursive = true };
        var dataset = new Command("dataset", "Build and check the golden set (evals/datasets/golden.jsonl).");
        dataset.Options.Add(file);

        var requireReviewed = new Option<bool>("--require-reviewed") { Description = "Fail on questions the owner has not reviewed." };
        var showWarnings = new Option<bool>("--warnings", "-w") { Description = "Print warnings, not only their count." };
        var validate = new Command("validate", "Check the set against the corpus (FR-E1): quotes exactly once, three languages, ids, types, evidence.") { requireReviewed, showWarnings };
        validate.SetAction((r, ct) => WithSetAsync(r.GetValue(books), r.GetValue(file), error, (corpus, set) =>
            Task.FromResult(Validate(corpus, set, r.GetValue(requireReviewed), r.GetValue(showWarnings), output)), ct));

        var stats = new Command("stats", "Type mix against the target, books, splits, origin and review state.");
        stats.SetAction((r, ct) => WithSetAsync(r.GetValue(books), r.GetValue(file), error, (_, set) =>
        {
            WriteStats(GoldenSetStats.Compute(set.Questions), output);
            return Task.FromResult(0);
        }, ct));

        var split = new Command("split", "Assign dev/test by id hash, stratified by book and type, and rewrite the file.");
        split.SetAction((r, ct) => WithSetAsync(r.GetValue(books), r.GetValue(file), error, async (_, set) =>
        {
            var assigned = GoldenSplit.Assign(set.Questions);
            await GoldenSet.SaveAsync(set.Path, assigned, ct).ConfigureAwait(false);
            var changed = assigned.Zip(set.Questions).Count(p => p.First.Split != p.Second.Split);
            output.WriteLine(Invariant($"{assigned.Count(q => q.Split == Splits.Dev)} dev, {assigned.Count(q => q.Split == Splits.Test)} test; {changed} changed."));
            return 0;
        }, ct));

        var sheet = new Option<string?>("--out", "-o") { Description = "Markdown file. Default: evals/datasets/review/golden-review.md." };
        var review = new Command("review", "Write a review sheet: each question with its answer, translations and the paragraphs of its evidence.") { sheet };
        review.SetAction((r, ct) => WithSetAsync(r.GetValue(books), r.GetValue(file), error, async (corpus, set) =>
        {
            var path = r.GetValue(sheet) ?? Path.Combine(RepositoryPaths.FindRoot(), "evals", "datasets", "review", "golden-review.md");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            await File.WriteAllTextAsync(path, ReviewSheet.Write(corpus, set), new UTF8Encoding(false), ct).ConfigureAwait(false);
            output.WriteLine($"Review sheet: {path}");
            return 0;
        }, ct));

        dataset.Subcommands.Add(validate);
        dataset.Subcommands.Add(stats);
        dataset.Subcommands.Add(split);
        dataset.Subcommands.Add(review);
        dataset.Subcommands.Add(CreateDraftCommand(books, ai, output, error));
        dataset.Subcommands.Add(CreateTranslateCommand(books, file, ai, output, error));
        return dataset;
    }

    private static Command CreateDraftCommand(Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error)
    {
        var book = new Option<string>("--book", "-b") { Description = "Book id: oz, alice, jungle-book.", Required = true };
        var chapters = new Option<string?>("--chapters", "-c") { Description = "Chapter numbers (c-numbers of the ids): 2-6 or 2,4,7-9. Default: all." };
        var profile = new Option<string?>("--profile", "-p") { Description = "Chat profile. Default: AI:DefaultChatProfile." };
        var count = new Option<int>("--count", "-n") { Description = "Questions per chapter.", DefaultValueFactory = _ => 6 };
        var outFile = new Option<string?>("--out", "-o") { Description = "Draft file. Default: evals/datasets/drafts/<book>-c<from>-c<to>.<profile>.jsonl." };
        var draft = new Command("draft", "Draft candidate questions per chapter with a chat model into a review file (not used by evaluations).")
        {
            book, chapters, profile, count, outFile,
        };
        draft.SetAction((r, ct) => WithCorpusAsync(r.GetValue(books), error, corpus => RunAiAsync(ai, error, async session =>
        {
            var edition = corpus.FindEdition($"{r.GetValue(book)}/en")
                ?? throw new ArgumentException($"No English edition of '{r.GetValue(book)}'.");
            var selected = SelectChapters(edition, r.GetValue(chapters));
            var profileName = r.GetValue(profile) ?? session.Providers.Options.DefaultChatProfile;
            var model = session.Providers.Options.GetChatProfile(profileName).Model;
            var prompt = session.Prompts.Get(QuestionDrafter.PromptName);
            var drafter = new QuestionDrafter(session.Providers.CreateChatClient(profileName, cacheResponses: true), prompt, profileName, model);

            var path = r.GetValue(outFile) ?? Path.Combine(
                RepositoryPaths.FindRoot(), "evals", "datasets", "drafts",
                Invariant($"{edition.Book}-c{selected[0].Number:00}-c{selected[^1].Number:00}.{profileName}.jsonl"));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

            var all = new List<DraftQuestion>();
            await using (var writer = new StreamWriter(path, append: false, new UTF8Encoding(false)) { NewLine = "\n" })
            {
                foreach (var chapter in selected)
                {
                    var started = TimeProvider.System.GetTimestamp();
                    var drafts = await drafter.DraftChapterAsync(edition, chapter, r.GetValue(count), ct).ConfigureAwait(false);
                    foreach (var d in drafts)
                    {
                        await writer.WriteLineAsync(QuestionDrafter.Serialize(d)).ConfigureAwait(false);
                    }

                    await writer.FlushAsync(ct).ConfigureAwait(false);
                    all.AddRange(drafts);
                    output.WriteLine(Invariant(
                        $"{chapter.Id} {chapter.Title}: {drafts.Count} drafts, {drafts.Count(d => d.Problems.Count == 0)} clean, {TimeProvider.System.GetElapsedTime(started).TotalSeconds:0.0} s"));
                }
            }

            output.WriteLine();
            output.WriteLine(Invariant($"{all.Count} drafts, {all.Count(d => d.Problems.Count == 0)} clean, prompt {prompt.Id}, profile {profileName} ({model}): {path}"));
            foreach (var type in all.GroupBy(d => d.Type).OrderByDescending(g => g.Count()))
            {
                output.WriteLine(Invariant($"  {type.Key}: {type.Count()}"));
            }

            WriteUsage(session, output);
            return 0;
        }), ct));
        return draft;
    }

    private static Command CreateTranslateCommand(Option<string?> books, Option<string?> file, LabAiFactory ai, TextWriter output, TextWriter error)
    {
        var profile = new Option<string?>("--profile", "-p") { Description = "Chat profile. Default: AI:DefaultChatProfile." };
        var ids = new Option<string[]>("--ids") { Description = "Only these question ids.", AllowMultipleArgumentsPerToken = true };
        var force = new Option<bool>("--force") { Description = "Translate questions that already have ru and sv texts too." };
        var batch = new Option<int>("--batch") { Description = "Questions per request.", DefaultValueFactory = _ => 10 };
        var glossary = new Option<string?>("--glossary") { Description = "Name forms per book. Default: evals/datasets/glossary.json." };
        var translate = new Command("translate", "Fill the ru and sv variants of questions with a chat model and the book's name glossary.")
        {
            profile, ids, force, batch, glossary,
        };
        translate.SetAction((r, ct) => WithSetAsync(r.GetValue(books), r.GetValue(file), error, (_, set) => RunAiAsync(ai, error, async session =>
        {
            var glossaryPath = r.GetValue(glossary) ?? Path.Combine(RepositoryPaths.FindRoot(), "evals", "datasets", "glossary.json");
            var names = await QuestionTranslator.LoadGlossaryAsync(glossaryPath, ct).ConfigureAwait(false);
            var profileName = r.GetValue(profile) ?? session.Providers.Options.DefaultChatProfile;
            var prompt = session.Prompts.Get(QuestionTranslator.PromptName);
            var translator = new QuestionTranslator(session.Providers.CreateChatClient(profileName, cacheResponses: true), prompt);

            var only = r.GetValue(ids) is { Length: > 0 } list ? list.ToHashSet(StringComparer.Ordinal) : null;
            var todo = set.Questions
                .Where(q => only?.Contains(q.Id) ?? true)
                .Where(q => r.GetValue(force) || string.IsNullOrWhiteSpace(q.Question.Ru) || string.IsNullOrWhiteSpace(q.Question.Sv))
                .ToList();

            var translated = new Dictionary<string, TranslatedQuestion>(StringComparer.Ordinal);
            var failed = 0;
            foreach (var group in todo.GroupBy(q => q.Book))
            {
                foreach (var chunk in group.Chunk(Math.Max(1, r.GetValue(batch))))
                {
                    var (result, problems) = await translator.TranslateAsync(group.Key, chunk, names.GetValueOrDefault(group.Key) ?? [], ct).ConfigureAwait(false);
                    foreach (var (id, t) in result)
                    {
                        translated[id] = t;
                    }

                    foreach (var problem in problems)
                    {
                        await error.WriteLineAsync($"warning: {problem}").ConfigureAwait(false);
                    }

                    failed += chunk.Length - result.Count;
                    output.WriteLine(Invariant($"{group.Key}: {result.Count} of {chunk.Length} translated"));
                }
            }

            var updated = set.Questions
                .Select(q => translated.TryGetValue(q.Id, out var t) ? q with { Question = q.Question with { Ru = t.Ru.Trim(), Sv = t.Sv.Trim() } } : q)
                .ToList();
            await GoldenSet.SaveAsync(set.Path, updated, ct).ConfigureAwait(false);
            output.WriteLine(Invariant($"{translated.Count} translated, {failed} failed, prompt {prompt.Id}, profile {profileName}: {set.Path}"));
            WriteUsage(session, output);
            return failed == 0 ? 0 : 1;
        }), ct));
        return translate;
    }

    internal static int Validate(BookCorpus corpus, GoldenSet set, bool requireReviewed, bool showWarnings, TextWriter output)
    {
        var result = GoldenSetValidator.Validate(set.Questions, corpus, requireReviewed);
        foreach (var issue in result.Issues.Where(i => showWarnings || i.Severity == IssueSeverity.Error))
        {
            output.WriteLine(issue);
        }

        var errors = result.Errors.Count();
        output.WriteLine(Invariant(
            $"{set.Questions.Count} questions, {result.Evidence.Count} evidence spans resolved, {errors} errors, {result.Warnings.Count()} warnings (file {set.Hash})."));
        return errors == 0 ? 0 : 1;
    }

    internal static void WriteStats(GoldenSetStats stats, TextWriter output)
    {
        output.WriteLine(Invariant($"{stats.Count} questions ({stats.Count * QuestionText.Languages.Count} queries in en, ru, sv), {stats.EvidenceSpans} evidence spans, {stats.Reviewed} reviewed by the owner."));
        output.WriteLine();
        output.WriteLine("| Type | Questions | Share | Target | Deviation | dev | test |");
        output.WriteLine("|---|---:|---:|---:|---:|---:|---:|");
        foreach (var t in stats.Types)
        {
            var flag = Math.Abs(t.DeviationPoints) > GoldenSetStats.MaxDeviationPoints ? " !" : "";
            output.WriteLine(Invariant(
                $"| {t.Type} | {t.Count} | {t.Share * 100:0}% | {t.Target * 100:0}% | {t.DeviationPoints:+0.0;-0.0;0.0} pt{flag} | {stats.TypeSplits.GetValueOrDefault((t.Type, Splits.Dev))} | {stats.TypeSplits.GetValueOrDefault((t.Type, Splits.Test))} |"));
        }

        output.WriteLine();
        output.WriteLine("| Book | Questions | Target | dev | test |");
        output.WriteLine("|---|---:|---:|---:|---:|");
        foreach (var book in stats.Books.Keys.Union(GoldenSetStats.BookTargets.Keys).Order(StringComparer.Ordinal))
        {
            output.WriteLine(Invariant(
                $"| {book} | {stats.Books.GetValueOrDefault(book)} | {GoldenSetStats.BookTargets.GetValueOrDefault(book)} | {stats.BookSplits.GetValueOrDefault((book, Splits.Dev))} | {stats.BookSplits.GetValueOrDefault((book, Splits.Test))} |"));
        }

        output.WriteLine();
        output.WriteLine("Origin: " + string.Join(", ", stats.Origins.OrderBy(o => o.Key, StringComparer.Ordinal).Select(o => Invariant($"{o.Key} {o.Value}"))));
        output.WriteLine(stats.MixWithinTolerance
            ? Invariant($"Type mix within ±{GoldenSetStats.MaxDeviationPoints} points of the target.")
            : Invariant($"Type mix NOT within ±{GoldenSetStats.MaxDeviationPoints} points of the target (marked !)."));
    }

    public static IReadOnlyList<Chapter> SelectChapters(Edition edition, string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec))
        {
            return edition.Chapters;
        }

        var numbers = new SortedSet<int>();
        foreach (var part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var range = part.Split('-', 2);
            var from = int.Parse(range[0], CultureInfo.InvariantCulture);
            var to = range.Length == 2 ? int.Parse(range[1], CultureInfo.InvariantCulture) : from;
            for (var n = from; n <= to; n++)
            {
                numbers.Add(n);
            }
        }

        var missing = numbers.Where(n => n < 1 || n > edition.Chapters.Count).ToList();
        return missing.Count > 0
            ? throw new ArgumentException(Invariant($"{edition.Id} has chapters 1-{edition.Chapters.Count}; no {string.Join(", ", missing)}."))
            : [.. numbers.Select(n => edition.Chapters[n - 1])];
    }

    private static void WriteUsage(LabAiSession session, TextWriter output)
    {
        foreach (var total in session.Ledger.Totals())
        {
            output.WriteLine(Invariant(
                $"Usage {total.Profile} ({total.Model}): {total.Items} calls, {total.CachedItems} from cache, {total.InputTokens:N0} input / {total.OutputTokens:N0} output tokens, {AI.Usage.AiUsageLedger.FormatCost(total.CostUsd)}, {total.Elapsed.TotalSeconds:N0} s"));
        }
    }

    private static async Task<int> WithCorpusAsync(string? books, TextWriter error, Func<BookCorpus, Task<int>> action, CancellationToken ct)
    {
        BookCorpus corpus;
        try
        {
            corpus = await BookCorpus.LoadAsync(books ?? RepositoryPaths.FindBooksDirectory(), ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is CorpusFormatException or DirectoryNotFoundException)
        {
            await error.WriteLineAsync(ex.Message).ConfigureAwait(false);
            return 2;
        }

        try
        {
            return await action(corpus).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            await error.WriteLineAsync(ex.Message).ConfigureAwait(false);
            return 2;
        }
    }

    private static Task<int> WithSetAsync(string? books, string? file, TextWriter error, Func<BookCorpus, GoldenSet, Task<int>> action, CancellationToken ct) =>
        WithCorpusAsync(books, error, async corpus =>
        {
            var path = file ?? Path.Combine(RepositoryPaths.FindRoot(), GoldenSet.DefaultRelativePath);
            GoldenSet set;
            try
            {
                set = await GoldenSet.LoadAsync(path, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidDataException or FileNotFoundException or DirectoryNotFoundException)
            {
                await error.WriteLineAsync(ex.Message).ConfigureAwait(false);
                return 2;
            }

            return await action(corpus, set).ConfigureAwait(false);
        }, ct);

    private static async Task<int> RunAiAsync(LabAiFactory factory, TextWriter error, Func<LabAiSession, Task<int>> action)
    {
        try
        {
            using var session = factory(error);
            return await action(session).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await error.WriteLineAsync($"{ex.GetType().Name}: {ex.Message}").ConfigureAwait(false);
            return 3;
        }
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
