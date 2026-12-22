using System.CommandLine;
using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DocSearch.AI.Providers;
using DocSearch.Core.Answering;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Answering;
using DocSearch.Pipeline;

namespace DocSearch.Lab.Eval;

// The JSON of the service's conversation endpoints (spec 09 §4 "Conversations"), only the fields the sampling reads.

/// <summary>A conversation of <c>GET /api/conversations</c>.</summary>
public sealed record LiveConversationItem(string Id, string Title, int Turns, DateTimeOffset UpdatedAt);

/// <summary>A conversation of <c>GET /api/conversations/{id}</c>.</summary>
public sealed record LiveConversation(string Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, IReadOnlyList<LiveTurn> Turns);

/// <summary>A stored turn: the question, the answer and the cited paragraphs resolved to their text.</summary>
public sealed record LiveTurn(
    string Id, int Seq, string Question, string? StandaloneQuestion, string Language, string Method, LiveTurnAnswer Answer,
    IReadOnlyList<LiveCitation> Citations, LiveTurnUsage? Usage, DateTimeOffset CreatedAt);

public sealed record LiveTurnAnswer(bool Answerable, string Text);

public sealed record LiveCitation(string Id, string BookTitle, LiveChapter Chapter, string Text);

public sealed record LiveChapter(string Id, int Number, string Title);

public sealed record LiveTurnUsage(long InputTokens, long OutputTokens, decimal? CostUsd);

/// <summary>One sampled turn: what was asked and answered, the judge's claims and the metrics that apply.</summary>
public sealed record LiveOutcome
{
    public required string Conversation { get; init; }

    public required string Turn { get; init; }

    public required int Seq { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required string Question { get; init; }

    public string? StandaloneQuestion { get; init; }

    public required string Language { get; init; }

    public required string Method { get; init; }

    public required bool Answerable { get; init; }

    public required string Answer { get; init; }

    public required IReadOnlyList<string> Citations { get; init; }

    public IReadOnlyList<JudgedClaim>? Claims { get; init; }

    public decimal? CostUsd { get; init; }

    public required IReadOnlyDictionary<string, double> Metrics { get; init; }

    public IReadOnlyList<string>? Problems { get; init; }
}

/// <summary>The report of <c>lab eval live</c>.</summary>
public sealed record LiveReport
{
    public required string Date { get; init; }

    public required string Api { get; init; }

    public required int Days { get; init; }

    public required DateTimeOffset Since { get; init; }

    /// <summary>Conversations the list returned (the service lists the latest 50).</summary>
    public required int Conversations { get; init; }

    /// <summary>Turns in the window, before sampling.</summary>
    public required int TurnsInWindow { get; init; }

    public JudgeInfo? Judge { get; init; }

    public required IReadOnlyDictionary<string, Estimate> Summary { get; init; }

    public required IReadOnlyList<UsageLine> Usage { get; init; }

    public required IReadOnlyList<LiveOutcome> Turns { get; init; }
}

/// <summary>
/// <c>lab eval live</c> (I20, spec 14 §4): samples the answers the service stored (its conversations) and judges them
/// without a reference: refusals, answers without citations, the answer language, and faithfulness of the claims to the
/// cited paragraphs (the judge-faithfulness prompt over the citations' text, because a turn does not store its full
/// context). Meant to run weekly against a running service; the report shows the numbers and the turns to read.
/// </summary>
public static class LiveCommands
{
    public const string Refused = "refused";
    public const string Uncited = AnswerMetrics.Uncited;
    public const string Language = AnswerMetrics.Language;
    public const string Faithfulness = AnswerMetrics.Faithfulness;
    public const string Unsupported = "unsupported";
    public const string FollowUp = "follow-up";
    public const string Cost = "cost-usd";

    public static IReadOnlyList<string> Metrics { get; } = [Refused, Uncited, Language, Faithfulness, Unsupported, FollowUp, Cost];

    /// <summary>The environment variable with the administrator's email, when <c>--email</c> is not given.</summary>
    public const string AdminEmailVariable = "DOCSEARCH_ADMIN_EMAIL";

    /// <summary>The default environment variable with the administrator's password.</summary>
    public const string AdminPasswordVariable = "DOCSEARCH_ADMIN_PASSWORD";

    /// <summary>The service's auth cookie (I18, ADR-0015).</summary>
    private const string AuthCookie = "ds_auth";

    /// <summary>Turns listed per section of the report.</summary>
    private const int Listed = 15;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static Command Create(Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider, Func<HttpMessageHandler>? apiTransport)
    {
        var api = new Option<string>("--api") { Description = "Base URL of the service (http://127.0.0.1:5190).", Required = true };
        var days = new Option<int>("--days") { Description = "Turns stored in the last n days.", DefaultValueFactory = _ => 7 };
        var count = new Option<int>("--count", "-n") { Description = "Turns to sample (a fixed sample: the turn ids in hash order).", DefaultValueFactory = _ => 40 };
        var judge = new Option<string>("--judge", "-j") { Description = $"Chat profile of the faithfulness judge (another family than the answer model). Default: {AnswerCommands.DefaultJudge}.", DefaultValueFactory = _ => AnswerCommands.DefaultJudge };
        var noJudge = new Option<bool>("--no-judge") { Description = "Do not judge: refusals, citations, language and cost only." };
        var label = new Option<string?>("--label") { Description = "Report label. Default: live-<days>d." };
        var email = new Option<string?>("--email")
        {
            Description = $"Email of an administrator of the service (I18: every user's conversations are under /api/admin/conversations). Default: the environment variable {AdminEmailVariable}.",
        };
        var passwordVariable = new Option<string>("--password-env")
        {
            Description = "The environment variable that holds the administrator's password (never on the command line).",
            DefaultValueFactory = _ => AdminPasswordVariable,
        };
        var command = new Command("live", "Sample the service's stored answers (GET /api/admin/conversations, signed in as an administrator) and judge them without a reference: refusals, citations, language, faithfulness to the cited paragraphs (spec 14).")
        {
            api, days, count, judge, noJudge, label, email, passwordVariable,
        };
        command.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var url = r.GetValue(api)!;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            {
                throw new ArgumentException($"--api needs an http(s) URL, not '{url}'.");
            }

            if (r.GetValue(days) < 1 || r.GetValue(count) < 1)
            {
                throw new ArgumentException("--days and --count must be at least 1.");
            }

            var adminEmail = r.GetValue(email) ?? Environment.GetEnvironmentVariable(AdminEmailVariable);
            var variable = r.GetValue(passwordVariable)!;
            var adminPassword = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrEmpty(adminPassword))
            {
                throw new ArgumentException(
                    $"lab eval live reads every user's conversations as an administrator (I18): give --email (or {AdminEmailVariable}) and the password in the environment variable {variable}.");
            }

            var since = timeProvider.GetUtcNow().AddDays(-r.GetValue(days));
            // The cookie is read from the sign-in response and sent by hand: a CookieContainer does not send the Secure
            // auth cookie over plain http (the API's launch profile on 127.0.0.1).
            using var http = new HttpClient(apiTransport?.Invoke() ?? new SocketsHttpHandler { UseProxy = !uri.IsLoopback, UseCookies = false }, disposeHandler: true)
            {
                Timeout = TimeSpan.FromMinutes(1),
            };
            var baseUrl = url.TrimEnd('/');
            await SignInAsync(http, baseUrl, adminEmail, adminPassword, ct).ConfigureAwait(false);
            var list = await GetAsync<List<LiveConversationItem>>(http, $"{baseUrl}/api/admin/conversations", ct).ConfigureAwait(false);
            var turns = new List<(LiveConversation Conversation, LiveTurn Turn)>();
            foreach (var item in list.Where(c => c.UpdatedAt >= since))
            {
                var conversation = await GetAsync<LiveConversation>(http, $"{baseUrl}/api/admin/conversations/{Uri.EscapeDataString(item.Id)}", ct).ConfigureAwait(false);
                turns.AddRange(conversation.Turns.Where(t => t.CreatedAt >= since).Select(t => (conversation, t)));
            }

            var sample = turns.OrderBy(t => GoldenSplit.Hash(t.Turn.Id), StringComparer.Ordinal).Take(r.GetValue(count)).ToList();
            output.WriteLine(Invariant($"{list.Count} conversations listed, {turns.Count} turns since {since:yyyy-MM-dd HH:mm} UTC, {sample.Count} sampled."));

            using var session = r.GetValue(noJudge) || sample.Count == 0 ? null : ai(error);
            AnswerJudge? answerJudge = null;
            JudgeInfo? judgeInfo = null;
            if (session is not null)
            {
                var profile = AiOptions.CanonicalName(session.Providers.Options.ChatProfiles, r.GetValue(judge)!);
                answerJudge = AnswerCommands.CreateJudge(session, profile, timeProvider);
                judgeInfo = new JudgeInfo(profile, session.Providers.Options.GetChatProfile(profile).Model, answerJudge.Prompts);
            }

            var outcomes = new LiveOutcome[sample.Count];
            await Parallel.ForEachAsync(Enumerable.Range(0, sample.Count), new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, async (i, token) =>
                outcomes[i] = await ScoreAsync(sample[i].Conversation, sample[i].Turn, answerJudge, token).ConfigureAwait(false)).ConfigureAwait(false);

            var report = new LiveReport
            {
                Date = timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Api = baseUrl,
                Days = r.GetValue(days),
                Since = since,
                Conversations = list.Count,
                TurnsInWindow = turns.Count,
                Judge = judgeInfo,
                Summary = Metrics.ToDictionary(m => m, m => Bootstrap.Mean([.. outcomes.Where(o => o.Metrics.ContainsKey(m)).Select(o => o.Metrics[m])]), StringComparer.Ordinal),
                Usage = session is null ? [] : EvalCommands.Usage(session.Ledger.Entries),
                Turns = outcomes,
            };

            var markdown = Write(report);
            output.WriteLine();
            output.WriteLine(markdown);
            var folder = r.GetValue(reports) ?? Path.Combine(RepositoryPaths.FindRoot(), ".cache", "live");
            Directory.CreateDirectory(folder);
            var stem = Path.Combine(folder, $"{report.Date}_{EvalCommands.Slug(r.GetValue(label) ?? $"live-{report.Days}d")}");
            await File.WriteAllTextAsync(stem + ".json", JsonSerializer.Serialize(report, RetrievalReport.JsonOptions) + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
            await File.WriteAllTextAsync(stem + ".md", markdown, new UTF8Encoding(false), ct).ConfigureAwait(false);
            output.WriteLine($"Report: {stem}.md");
            return 0;
        }));
        return command;
    }

    /// <summary>The metrics of one turn; the judge reads the cited paragraphs as the passages.</summary>
    internal static async Task<LiveOutcome> ScoreAsync(LiveConversation conversation, LiveTurn turn, AnswerJudge? judge, CancellationToken ct)
    {
        var metrics = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            [Refused] = turn.Answer.Answerable ? 0 : 1,
            [Language] = LanguageDetector.Detect(AnswerChecks.WithoutCitations(turn.Answer.Text)) == turn.Language ? 1 : 0,
            [FollowUp] = turn.StandaloneQuestion is null ? 0 : 1,
        };
        if (turn.Answer.Answerable)
        {
            metrics[Uncited] = turn.Citations.Count == 0 ? 1 : 0;
        }

        if (turn.Usage?.CostUsd is { } cost)
        {
            metrics[Cost] = (double)cost;
        }

        IReadOnlyList<JudgedClaim>? claims = null;
        List<string> problems = [];
        if (judge is not null && turn.Answer.Answerable && turn.Citations.Count > 0)
        {
            var passages = string.Join("\n\n", turn.Citations.Select((c, i) => $"Passage {i + 1}: {c.BookTitle}, {c.Chapter.Title}\n[{c.Id}] {c.Text}"));
            var ids = turn.Citations.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
            var judged = await judge.JudgeAsync(turn.StandaloneQuestion ?? turn.Question, null, passages, ids, turn.Answer.Text, ct).ConfigureAwait(false);
            problems.AddRange(judged.Problems);
            if (judged.Verdict.Claims is { Count: > 0 } c)
            {
                claims = c;
                metrics[Faithfulness] = c.Count(x => x.Supported) / (double)c.Count;
                metrics[Unsupported] = c.Any(x => !x.Supported) ? 1 : 0;
            }
        }

        return new LiveOutcome
        {
            Conversation = conversation.Id,
            Turn = turn.Id,
            Seq = turn.Seq,
            CreatedAt = turn.CreatedAt,
            Question = turn.Question,
            StandaloneQuestion = turn.StandaloneQuestion,
            Language = turn.Language,
            Method = turn.Method,
            Answerable = turn.Answer.Answerable,
            Answer = turn.Answer.Text,
            Citations = [.. turn.Citations.Select(c => c.Id)],
            Claims = claims,
            CostUsd = turn.Usage?.CostUsd,
            Metrics = metrics,
            Problems = problems.Count == 0 ? null : problems,
        };
    }

    /// <summary>The Markdown report: the numbers with 95% CIs, the mix, and the turns a person should read.</summary>
    internal static string Write(LiveReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var md = new StringBuilder();
        md.AppendLine(Invariant($"# Live answers, {report.Date}"));
        md.AppendLine();
        md.AppendLine("Written by `lab eval live` (I20, spec 14). The answers are judged without a reference: faithfulness is checked against the cited paragraphs only, so a claim supported by an uncited passage counts as unsupported (a lower bound).");
        md.AppendLine();
        md.AppendLine("| | |");
        md.AppendLine("|---|---|");
        md.AppendLine(Invariant($"| Service | {report.Api} |"));
        md.AppendLine(Invariant($"| Window | {report.Days} days, since {report.Since:yyyy-MM-dd HH:mm} UTC |"));
        md.AppendLine(Invariant($"| Sample | {report.Turns.Count} of {report.TurnsInWindow} turns in {report.Conversations} listed conversations (the service lists the latest 50) |"));
        md.AppendLine(Invariant($"| Judge | {(report.Judge is { } j ? $"{j.Profile} (`{j.Model}`), {j.Prompts}" : "none")} |"));
        var cost = report.Usage.Sum(u => u.CostUsd ?? 0);
        md.AppendLine(Invariant($"| Judge cost | ${cost:0.0000} ({report.Usage.Sum(u => u.Items)} calls, {report.Usage.Sum(u => u.CachedItems)} from cache) |"));
        md.AppendLine();
        md.AppendLine("## Summary");
        md.AppendLine();
        md.AppendLine("| Metric | Mean [95% CI] | Turns | Meaning |");
        md.AppendLine("|---|---|---:|---|");
        foreach (var (metric, meaning) in new[]
        {
            (Refused, "the answer says the books do not answer it"),
            (Uncited, "an answer without a citation (answers only)"),
            (Language, "the answer is in the question's language"),
            (Faithfulness, "share of the answer's claims the cited paragraphs support (judged answers)"),
            (Unsupported, "an answer with at least one unsupported claim (judged answers)"),
            (FollowUp, "a follow-up, rewritten before it was answered"),
            (Cost, "USD per turn as the service priced it"),
        })
        {
            var e = report.Summary[metric];
            var value = e.Count == 0 ? "—" : metric == Cost ? Invariant($"{e.Mean:0.00000} [{e.Low:0.00000}, {e.High:0.00000}]") : Invariant($"{e.Mean:0.00} [{e.Low:0.00}, {e.High:0.00}]");
            md.AppendLine(Invariant($"| {metric} | {value} | {e.Count} | {meaning} |"));
        }

        md.AppendLine();
        md.AppendLine("| Method | Language | Turns | Refused | Faithfulness |");
        md.AppendLine("|---|---|---:|---:|---:|");
        foreach (var group in report.Turns.GroupBy(t => (t.Method, t.Language)).OrderBy(g => g.Key.Method, StringComparer.Ordinal).ThenBy(g => g.Key.Language, StringComparer.Ordinal))
        {
            var judged = group.Where(t => t.Metrics.ContainsKey(Faithfulness)).ToList();
            md.AppendLine(Invariant($"| {group.Key.Method} | {group.Key.Language} | {group.Count()} | {group.Average(t => t.Metrics[Refused]):0.00} | {(judged.Count == 0 ? "—" : judged.Average(t => t.Metrics[Faithfulness]).ToString("0.00", CultureInfo.InvariantCulture))} |"));
        }

        Section(md, "Unsupported claims", "Claims the cited paragraphs do not support: a grounding error, or support in a passage the answer did not cite.",
            report.Turns.Where(t => t.Claims?.Any(c => !c.Supported) == true),
            t => string.Join("; ", t.Claims!.Where(c => !c.Supported).Select(c => $"\"{c.Claim}\"")));
        Section(md, "Refusals", "A refusal is right when the books do not answer the question, and a retrieval or routing failure when they do.",
            report.Turns.Where(t => !t.Answerable), _ => null);
        Section(md, "Answers without citations", "An answer that cites nothing cannot be checked by a reader.",
            report.Turns.Where(t => t.Metrics.GetValueOrDefault(Uncited) == 1), _ => null);
        Section(md, "Answers in another language", "The answer language should be the question's.",
            report.Turns.Where(t => t.Metrics[Language] == 0), _ => null);
        Section(md, "Judge problems", "Turns the judge could not score.",
            report.Turns.Where(t => t.Problems is { Count: > 0 }), t => string.Join("; ", t.Problems!));
        return md.ToString();
    }

    private static void Section(StringBuilder md, string title, string note, IEnumerable<LiveOutcome> turns, Func<LiveOutcome, string?> detail)
    {
        var list = turns.ToList();
        md.AppendLine();
        md.AppendLine(Invariant($"## {title} ({list.Count})"));
        md.AppendLine();
        md.AppendLine(note);
        md.AppendLine();
        if (list.Count == 0)
        {
            md.AppendLine("None.");
            return;
        }

        foreach (var t in list.Take(Listed))
        {
            var question = t.StandaloneQuestion is { } s ? $"{Flat(t.Question)} → {Flat(s)}" : Flat(t.Question);
            var extra = detail(t) is { } d ? $" — {Flat(d)}" : "";
            md.AppendLine(Invariant($"- `{t.Conversation}` turn {t.Seq} ({t.Method}, {t.Language}): {question} — answer: {Flat(t.Answer, 200)}{extra}"));
        }

        if (list.Count > Listed)
        {
            md.AppendLine(Invariant($"- … and {list.Count - Listed} more in the JSON."));
        }
    }

    private static string Flat(string text, int length = 160)
    {
        var flat = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Replace("|", "\\|", StringComparison.Ordinal);
        return flat.Length <= length ? flat : flat[..length] + "…";
    }

    /// <summary>
    /// Signs in with <c>POST /api/auth/login</c> and sends the auth cookie (<c>ds_auth</c>) with every later request of
    /// <paramref name="http"/>.
    /// </summary>
    private static async Task SignInAsync(HttpClient http, string baseUrl, string email, string password, CancellationToken ct)
    {
        var url = $"{baseUrl}/api/auth/login";
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(new Uri(url), new { email, password }, Json, ct).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException($"POST {url}: {ex.Message} Is the API running?", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                throw new HttpRequestException($"Sign-in as {email} failed ({(int)response.StatusCode}): {(body.Length <= 300 ? body : body[..300])}", null, response.StatusCode);
            }

            var cookie = response.Headers.TryGetValues("Set-Cookie", out var values)
                ? values.Select(v => v.Split(';')[0].Trim()).FirstOrDefault(v => v.StartsWith(AuthCookie + "=", StringComparison.Ordinal))
                : null;
            if (cookie is null)
            {
                throw new InvalidDataException($"POST {url} set no {AuthCookie} cookie.");
            }

            http.DefaultRequestHeaders.Add("Cookie", cookie);
        }
    }

    private static async Task<T> GetAsync<T>(HttpClient http, string url, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync(new Uri(url), ct).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException($"GET {url}: {ex.Message} Is the API running?", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                throw new HttpRequestException($"GET {url} returned {(int)response.StatusCode}: {(body.Length <= 300 ? body : body[..300])}", null, response.StatusCode);
            }

            return await response.Content.ReadFromJsonAsync<T>(Json, ct).ConfigureAwait(false)
                ?? throw new InvalidDataException($"GET {url} returned no JSON.");
        }
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
