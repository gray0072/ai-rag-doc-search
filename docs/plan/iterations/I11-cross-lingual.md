# I11 — Cross-lingual retrieval

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I11

| | |
|---|---|
| **Status** | done |
| **Depends on** | I08 |
| **Experiments** | [EXP-11](../../spec/08-research-plan.md#exp-11--cross-lingual-retrieval-and-answers) |
| **Spec** | [00 §3](../../spec/00-overview.md#3-languages), [05 §3, §6](../../spec/05-retrieval.md) |
| **Requirements** | FR-R2 |

## Goal
Know the best way to serve Russian and Swedish questions over English documents, and what translated editions add.

## You will learn
Multilingual embeddings vs query translation; BM25 per language with stemming; evaluation when the evidence is in another language than the index.

## Tasks
- [x] `translate-to-en` query transformation; BM25 analyzers for ru and sv.
- [x] Indexes over `alice/ru|sv` and `jungle-book/ru|sv`; chapter-level matching for translated editions (chapters do not all correspond: mapped by an explicit chapter map, see Result).
- [x] Run EXP-11; answer language and name forms checked.
- [x] Update the default for ru and sv questions.

## Out of scope
- Aligning translations paragraph by paragraph.

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Result
Session S12 (2026-12-21), one session. Only cheap models (the owner's rule, now in [AGENTS.md](../../../AGENTS.md)):
DeepSeek V4.1 Flash translated, reranked and answered, Claude Haiku 5.5 judged, Gemini embedded; EmbeddingGemma ran
locally in LM Studio. **About $0.55 spent**: embedding the four translations $0.05, retrieval runs $0.22 (translations
and reranking), answer runs $0.28 (answers and the judge).

**Built**
- BM25 for Russian and Swedish: own Snowball stemmers and stop word lists (`RussianStemmer`, `SwedishStemmer`,
  `RussianAnalyzer`, `SwedishAnalyzer`, `TextAnalyzers`), one BM25 index per edition language inside `Bm25Retriever`.
  No package: the same reasoning as the own Porter stemmer of I07 (about 150 lines each, Lucene.NET would be a large
  dependency for two stemmers).
- Query method `translate-to-en` (prompt `query-translate-to-en.v1`); an English question is not sent.
- Indexes with translations: `Chunk.Language`, `SearchQuery.Editions`, `retrieval.editionLanguages` (`any`,
  `question`, `question+en`) applied by the pipeline before every search.
- Chapter-level evaluation: `evals/datasets/chapter-map.json` (checked against the corpus by `ChapterMap`),
  `eval retrieval --match chapter`, `EvidenceSpan.Chapter`, a coverage rule passed through `RetrievalMetrics`.
- `--book` for `eval retrieval` and `eval answers`; the answer metric `names` (`NameForms`: glossary names of the question
  that the answer repeats, matched by stems); `lab search` detects the question's language.
- Configs `evals/configs/exp-11/`; 3 new test classes, 33 new tests (346 → 379).

**Numbers** (details in [findings](../../research/findings.md))

| Comparison | Split | Result |
|---|---|---|
| ru/sv retrieval, English index (`en`): recall@10 by language | dev / test | en 0.95 / 0.94, ru 0.95 / 0.89, sv 0.95 / 0.89 |
| `translate-to-en` − `en`, recall@10 ru / sv | dev / test | 0.00 / 0.00; +0.04 / +0.04 (all queries B2000 +0.03 [0.00, +0.06]) |
| translate + hybrid − `en`, recall@10 | dev | −0.07 (every language) |
| EmbeddingGemma: translate − as asked, sv recall@10 / MRR (no reranker) | dev | 0.65 → 0.75 / 0.47 → 0.64 |
| Chapter-level recall@10, ru/sv, every variant | dev | 0.99–1.00 |
| Answers, translations as the index − `en` (correctness 0.92) | test | −0.09 [−0.15, −0.03] |
| Answers, `translate-to-en` − `en` | test | −0.01 [−0.05, +0.04] |
| Answers, both editions − `en` | dev | −0.07 [−0.15, 0.00] |

Reports: [translate dev](../../../evals/reports/2026-12-21_EXP-11_translate-dev.md),
[translate test](../../../evals/reports/2026-12-21_EXP-11_translate-test.md),
[editions dev](../../../evals/reports/2026-12-21_EXP-11_editions-dev.md),
[EmbeddingGemma dev](../../../evals/reports/2026-12-21_EXP-11_embeddinggemma-dev.md),
[answers dev](../../../evals/reports/2026-12-21_EXP-11_answers-dev.md),
[answers test](../../../evals/reports/2026-12-21_EXP-11_answers-test.md).

**Decisions**
- The default for ru and sv questions stays what the baseline already does: search the English original with the
  multilingual embedding, the question as asked, answer in the question's language. Written into spec 00 §3, 05 §3 and
  §6 and the "Current defaults" of the findings. No ADR: no default changed, no package added.
- Translated editions are not indexed: they change content (the free Russian *Alice* most: the Dodo is a parrot, the
  three sisters are "Саня, Маня и Таня"; the Swedish *Alice* renames them too), and the answers follow them. With the
  original in the same ranking the model still prefers the passages in the question's language.
- `translate-to-en` is a candidate for I13 and the choice for a weaker (local) embedding, not a default: no change on
  dev, a small retrieval gain on test that the answers do not show, +0.6–1.4 s per query.

**Deviations from the plan**
- The chapters do not all correspond (the Russian *Jungle Book* has a preface and 8 stories without most songs, the
  Swedish *Alice* an afterword), so an explicit chapter map replaced "map ids by title list".
- Chapter-level matching turned out too coarse to rank the variants (all at the ceiling), so the comparison of the
  translated indexes rests on the answer runs, and the name forms became a metric (`names`) instead of a manual check.
- Hypothesis results: "translate-to-en + hybrid is the most robust": refuted (hybrid worse); "searching the ru *Alice*
  fails often": met for answers, not for chapter retrieval; "good multilingual embeddings close most of the gap without
  translation": met.
- Added the EmbeddingGemma check (free, local) to test the third hypothesis with a weaker model.

**Follow-ups**
- I13: `translate-to-en` with the final pipeline, and with a local embedding model if the final pipeline has an offline
  variant.
- The glossary could be given to the translation prompt (exact name mapping); not tried, the model already keeps names.
- Golden questions with evidence in a translation (a translation-specific set) would let translated indexes be scored
  by spans; out of scope (ADR-0003 keeps the evidence English).

---

**Previous:** [I10](I10-rag-vs-long-context.md) · **Next:** [I12](I12-agentic.md) ·
**See also:** [Journal: M4](../../journal/m4-beyond-the-basics.md) · [Guide: cross-lingual retrieval](../../guide/11-cross-lingual.md) · [Roadmap](../roadmap.md)
