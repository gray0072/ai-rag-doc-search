using System.CommandLine;
using DocSearch.Core.Chunking;
using DocSearch.Lab.Ai;
using DocSearch.Pipeline;
using static DocSearch.Lab.Eval.EvalCommands;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// <c>lab chunks inspect</c>: the chunks of one chapter under a configuration, with token counts and paragraph ids, to
/// look at a strategy before measuring it (I05). Expanded chunks (<c>sentence-window</c>, <c>parent-child</c>) are
/// printed once per returned span, with the indexed pieces under it.
/// </summary>
public static class ChunkCommands
{
    public static Command Create(Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error)
    {
        var config = new Option<string>("--config", "-c") { Description = "Pipeline configuration file.", Required = true };
        var set = new Option<string[]>("--set") { Description = "Override a configuration value (repeatable).", Arity = ArgumentArity.ZeroOrMore };
        var chapter = new Option<string>("--chapter") { Description = "Chapter id, e.g. oz/en/c05 (any edition, also one the configuration does not index).", Required = true };
        var width = new Option<int>("--width", "-w") { Description = "Characters of text per chunk; 0 prints the whole text.", DefaultValueFactory = _ => 0 };
        var inspect = new Command("inspect", "Print the chunks of a chapter with token counts and paragraph ids.") { config, set, chapter, width };
        inspect.SetAction((r, ct) => RunAsync(error, async () =>
        {
            var pipeline = PipelineConfigLoader.Load(r.GetValue(config)!, r.GetValue(set));
            var chapterId = r.GetValue(chapter)!;
            var slash = chapterId.LastIndexOf('/');
            var corpus = await LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var edition = (slash > 0 ? corpus.FindEdition(chapterId[..slash]) : null)
                ?? throw new ArgumentException($"No edition for chapter '{chapterId}' (expected e.g. oz/en/c05).");
            var target = edition.Chapters.FirstOrDefault(c => c.Id == chapterId)
                ?? throw new ArgumentException($"No chapter '{chapterId}'; {edition.Id} has c01..c{edition.Chapters.Count:00}.");

            using var session = ChunkingStrategies.NeedsEmbeddings(pipeline.Index.Chunking) ? ai(error) : null;
            var chunker = await PipelineFactory.CreateChunkerAsync(pipeline, [edition], session, ct).ConfigureAwait(false);
            var chunks = chunker.Split(edition).Where(c => c.Chapter == target.Number).ToList();
            var groups = chunks.GroupBy(c => (c.Start, c.End)).ToList();
            var tokens = groups.Select(g => g.First().Tokens).ToList();
            output.WriteLine(Invariant($"{chunker.Name} — {target.Id} {target.Title}"));
            output.WriteLine(Invariant(
                $"{groups.Count} chunks{(groups.Count != chunks.Count ? $" ({chunks.Count} indexed pieces)" : "")}, tokens per chunk {tokens.Min()} / {tokens.Average():0} / {tokens.Max()} (min / avg / max), {tokens.Sum():N0} in all"));
            var w = r.GetValue(width);
            foreach (var group in groups)
            {
                var c = group.First();
                output.WriteLine();
                output.WriteLine(Invariant($"{(group.Count() > 1 ? c.Id[..c.Id.LastIndexOf('.')] : c.Id)}  {c.Tokens} tokens  {Paragraphs(c)}"));
                output.WriteLine(Indent(Cut(c.Text, w)));
                foreach (var piece in group.Where(p => p.IsExpanded))
                {
                    output.WriteLine(Invariant($"  > {piece.Id[(piece.Id.IndexOf('#', StringComparison.Ordinal) + 1)..]} indexed ({piece.MatchTokens} tokens): {Cut(piece.MatchText, w == 0 ? 160 : w)}"));
                }
            }

            return 0;
        }));

        var command = new Command("chunks", "Look at the chunks of a configuration.");
        command.Subcommands.Add(inspect);
        return command;
    }

    internal static string Paragraphs(Chunk c) =>
        c.Paragraphs.Count == 0 ? "heading" : c.Paragraphs.Count == 1 ? c.Paragraphs[0].ToString() : $"{c.Paragraphs[0]} … p{c.Paragraphs[^1].Paragraph:000}";

    private static string Cut(string text, int width)
    {
        if (width <= 0)
        {
            return text;
        }

        var flat = text.ReplaceLineEndings(" ");
        return flat.Length <= width ? flat : flat[..width] + " …";
    }

    private static string Indent(string text) => "    " + text.ReplaceLineEndings("\n    ");
}
