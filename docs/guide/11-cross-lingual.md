# 11. Cross-lingual retrieval

> [Docs](../README.md) › [Guide](README.md) › 11. Cross-lingual retrieval

Every golden question exists in English, Russian and Swedish, and the books are English originals with some free
translations. Three designs are possible: search the English text with a multilingual embedding and the question as
asked; translate the question into English first; or index the translations and search in the question's language.
This chapter compares them (EXP-11, iteration [I11](../plan/iterations/I11-cross-lingual.md)) and collects the
language effects that the earlier chapters found.

## The question

How should Russian and Swedish questions be served: as asked, translated, or against translated editions? Does
BM25 become useful once the question is in English?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-11--cross-lingual-retrieval-and-answers):

- Good multilingual embeddings close most of the gap without translation.
- Searching the Russian *Alice* fails often, because that adaptation changed the content.
- `translate-to-en` + hybrid search is the most robust setup.

## What the earlier chapters already showed

| Finding | Chapter |
|---|---|
| BM25 finds nothing for Russian questions over English text (recall@10 0.00), Swedish only shared names (0.16) | [5](05-hybrid-search-and-routing.md) |
| Swedish is the weak language of EmbeddingGemma (recall@B2000 en 0.71, ru 0.64, sv 0.42 with `fixed-512`) | [2](02-evaluation-method.md), [EXP-01 test](../../evals/reports/2026-12-10_EXP-01_baselines-test.md) |
| Gemini closes most of the gap: sv +0.21 recall@B2000 over EmbeddingGemma; an English-only model (`nomic`) fails ru/sv | [4](04-embeddings.md) |
| Matryoshka truncation costs ru/sv, not English: EmbeddingGemma at 128 dims en −0.03, ru −0.18, sv −0.17 | [4](04-embeddings.md) |
| Small chunks help ru/sv most: `paragraph-pack-256-o1` − `fixed-512` B2000 ru +0.13, sv +0.16, en +0.07 | [3](03-chunking.md) |
| An English rewrite of the question helps Swedish only (+0.05 dev, +0.06 test, dense) | [9](09-query-transformations.md) |
| The LLM reranker lifts Swedish MRR from 0.66 to 0.91 (dev) | [6](06-rerankers.md) |

## Setup

- **`en`** (the baseline): the English originals, Gemini embedding, the reranker, the question as asked.
- **`translate`**: DeepSeek translates a ru/sv question into English first (`query-translate-to-en.v1`); optionally
  plus the original question, or fused with BM25 (hybrid).
- **`native`**: the translations of *Alice* and *The Jungle Book* are indexed and searched in the question's language;
  **`both`**: originals and translations in one index. New Russian and Swedish Snowball analyzers for BM25.
- **Scoring**: the evidence is English, so chunks of a translation never overlap it. Retrieval over translations can
  only be scored per chapter (`--match chapter`, with a [chapter map](../../evals/datasets/chapter-map.json)); the
  real comparison of the translated indexes is the answers.

## Results

**Retrieval over the English original** ([translate dev](../../evals/reports/2026-12-21_EXP-11_translate-dev.md),
[translate test](../../evals/reports/2026-12-21_EXP-11_translate-test.md#conclusion), [I11 Result](../plan/iterations/I11-cross-lingual.md#result)):

| Comparison | dev | test |
|---|---|---|
| `en`, recall@10 en / ru / sv | 0.95 / 0.95 / 0.95 | 0.94 / 0.89 / 0.89 |
| `translate` − `en`, recall@10 ru / sv | 0.00 / 0.00 | +0.04 / +0.04 (all queries recall@B2000 +0.03 [0.00, +0.06]) |
| `translate` + hybrid − `en`, recall@10 | −0.07 in every language | |

**Answers** (judge Claude Haiku; ru/sv questions of *Alice* and *The Jungle Book*;
[answers test](../../evals/reports/2026-12-21_EXP-11_answers-test.md#conclusion),
[answers dev](../../evals/reports/2026-12-21_EXP-11_answers-dev.md)):

| Index | Correctness − `en` (0.92) | Notes |
|---|---|---|
| translations (`native`), test | **−0.09 [−0.15, −0.03]** | ru 0.93 → 0.82, sv 0.91 → 0.85; faithfulness 0.99 (`en` 0.97): faithful to the translation |
| `translate-to-en`, test | −0.01 [−0.05, +0.04] | context recall 0.89 → 0.93, same answers |
| originals and translations (`both`), dev | −0.07 [−0.15, 0.00] | |
| translations, dev | −0.09 [−0.16, −0.01] | ru *Alice* 0.91 → 0.74; glossary names kept 0.76 → 0.65 |

**With a weak embedding** (EmbeddingGemma, no reranker, dev): translating the question closes the Swedish gap, recall@10
0.65 → 0.75 (English 0.76), MRR 0.47 → 0.64; all queries MRR +0.06 [+0.02, +0.11]. The cost: +0.6–1.4 s and $0.0001 per
ru/sv query ([EmbeddingGemma dev](../../evals/reports/2026-12-21_EXP-11_embeddinggemma-dev.md)).

At chapter level every variant finds the evidence chapter (recall@10 0.99–1.00), so chapter matching cannot rank them
([editions dev](../../evals/reports/2026-12-21_EXP-11_editions-dev.md#conclusion)).

**Hypotheses.** Good multilingual embeddings close the gap: met. Searching the Russian *Alice* fails often: met for
answers (retrieval finds the right chapter; the chapter says something else). `translate-to-en` + hybrid is the most
robust: refuted (hybrid is worse).

## What failed and why

- **Translations change the content, and the answers follow them.** The free Russian *Alice* of 1923 makes the Dodo a
  parrot and names the three sisters "Саня, Маня и Таня"; the Swedish *Alice* renames them too. Answers from these
  passages are faithful to the translation and wrong about the original. With the original in the same index the model
  still preferred passages in the question's language ([findings, EXP-11](../research/findings.md)).
- **The model translates queries itself, and can get it wrong.** The agent of chapter [12](12-agents.md) writes its own
  English queries; "белый котик" became "white kitten" ([EXP-12 test](../../evals/reports/2026-12-21_EXP-12_agent-test.md#conclusion)).
- **A language detector has limits.** The few failed language checks were Swedish answers that quote an English phrase
  of the book, not answers in the wrong language.

## Decision

**Search the English original with the multilingual embedding, the question as asked, and answer in the question's
language.** Translated editions are not indexed. `translate-to-en` is the choice for a weaker (local) embedding, not a
default: with Gemini it changed no answers ([findings, current defaults](../research/findings.md#current-defaults)).
With the final pipeline, retrieval is close across languages: recall@B2000 en 0.93, ru 0.89, sv 0.88 on test
([EXP-13 test](../../evals/reports/2026-12-21_EXP-13_factorial-test.md#conclusion)).

## Takeaways

- One multilingual embedding over the original documents is the simple and strong design. Measure each language.
- **Do not index machine or free translations** as if they were the source. They change facts, and faithful answers to
  a wrong text are still wrong.
- Translate the question only where the embedding is weak in that language. It costs a chat call and about a second.
- Keyword search across languages needs the query translated, and even then it may not help a strong embedding.
- Answer in the question's language, but cite the original paragraphs: the citation is the check.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-11/en.json -c evals/configs/exp-11/translate.json -s dev -l ru sv
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-11/native.json --match chapter --book alice jungle-book -l ru sv
dotnet run --project src/DocSearch.Lab -- search "Кто подарил Дороти серебряные башмачки?" -c evals/configs/baseline.json -k 5   # use chcp 65001 in an old console
```

On Windows, Cyrillic text passed to `curl -d` from Git Bash is mangled: send a UTF-8 file instead
([AGENTS.md](../../AGENTS.md#local-environment-notes)).

---

**Previous:** [10. RAG versus long context](10-long-context.md) · **Next:** [12. Agents](12-agents.md) ·
**See also:** [Spec 05: retrieval](../spec/05-retrieval.md) · [ADR-0003: corpus editions](../adr/0003-corpus-public-domain-editions.md) ·
[I11 plan](../plan/iterations/I11-cross-lingual.md) · [Findings](../research/findings.md)
