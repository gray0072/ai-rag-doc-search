# 04 — Chunking

> [Docs](../README.md) › [Spec](00-overview.md) › 04

A chunk is what gets embedded and retrieved. The strategy decides what a search hit looks like: too small and it lacks
the context to be understood ("she said so" — who?), too large and one vector blurs several topics and the answer
prompt fills with noise. Which strategy and size work best for these books is an open question for EXP-02, EXP-03 and
EXP-08; this document defines the candidates so that they can be compared on equal terms.

## 1. Common rules

- Chunks never cross a chapter boundary (a chapter is a natural topic boundary; crossing it is a variant only if EXP-02
  shows a reason).
- Every chunk records the paragraph ids it covers and its character span in the normalized text (FR-I2). A chunk that
  cuts a paragraph records the partial span.
- Sizes are in tokens of the neutral tokenizer ([02 §5](02-architecture.md#5-tokens)).
- The **text that is embedded** and the **text that is shown to the answer model** may differ: a header or an LLM context
  can be added to the embedded text only, to both, or to neither. The configuration says which.
- A strategy is deterministic: same input and parameters, same chunks.

## 2. Strategies

| Id | Strategy | Parameters | What it tests |
|---|---|---|---|
| `fixed` | Fixed token windows, cut anywhere | `size` 128 / 256 / 512 / 1024, `overlap` 0 / 10% / 20% | The naive baseline every tutorial starts with. |
| `sentence-pack` | Whole sentences packed up to a size | `maxTokens`, `overlapSentences` | Does respecting sentence boundaries beat cutting anywhere? |
| `paragraph-pack` | Whole paragraphs packed up to a size; a paragraph longer than the size is split by sentences | `maxTokens`, `overlapParagraphs` | Structure-aware chunking (the "recursive splitter" idea, using the book's own structure). |
| `paragraph` | One paragraph per chunk (long ones split by sentences, tiny ones merged with the next) | `minTokens`, `maxTokens` | The natural citable unit as the chunk. |
| `sentence-window` | One sentence per indexed vector; the hit is expanded to ±`window` sentences for the answer | `window` 1 / 2 / 3 | Precise matching with context added after retrieval. |
| `parent-child` | Small chunks (e.g. 128) are indexed; a hit returns its parent (e.g. the paragraph-pack chunk of 1024 that contains it), deduplicated | `childTokens`, `parentTokens` | "Small to big": match precisely, answer with context. |
| `semantic` | Split where the embedding similarity of neighboring sentences drops below a percentile | `breakpointPercentile`, `minTokens`, `maxTokens` | Topic-aware splitting; costs one embedding per sentence at index time. |
| `scene` (stretch) | An LLM marks scene boundaries in a chapter; chunks follow scenes | model, prompt version | Is narrative structure worth an LLM pass? |
| `proposition` (stretch) | An LLM rewrites a chunk into short self-contained statements, each indexed, pointing back to the source paragraph | model, prompt version | Dense-X style retrieval; expensive. |
| `late` (stretch) | Late chunking: embed the whole chapter token by token, pool per chunk | needs a long-context embedding model with token outputs | Probably not possible through LM Studio's API; kept as a stretch to try with a local Python sidecar or skip. |

**Default (I05, EXP-02/03):** `paragraph-pack`, `maxTokens` 256, `overlapParagraphs` 1. On test it raises
recall@B1000 from 0.41 to 0.64 and recall@B2000 from 0.59 to 0.71 against `fixed-512`, with no loss at recall@k and
half the tokens@10 ([findings](../research/findings.md)). Small chunks matter more than the strategy: `fixed-128` and
`fixed-256` gain most of it too; sentence windows and semantic splitting do not pay on these books.

### 2.1 Implementation rules (I05)

- **Units.** The structure-aware strategies work on sentences (the rule-based splitter of [03 §3](03-corpus.md)) inside
  paragraphs; a sentence never crosses a paragraph. The chapter heading is the first unit of a chapter (a block of one
  sentence), so the first chunk carries the chapter title, as with `fixed`.
- **Packing.** Units are added while the real text (separators included) stays within the size; a unit larger than
  the size is a chunk of its own (`sentence-pack`), or is split by sentences (`paragraph-pack`, `paragraph`,
  `semantic`). Overlap is in whole units: the next chunk starts `overlap` units before the end of the previous one.
- **Indexed piece versus returned chunk.** `sentence-window` and `parent-child` index a small piece (a sentence, a
  child) and return a larger chunk (its window, its parent). The index has one entry per piece; the entry's chunk is
  the returned span. A hit whose piece lies inside a chunk already in the result list is dropped, so a parent comes
  back once, at the rank of its best child, and a window is not returned again for a neighbor it already contains.
  Windows that only partly overlap are both returned and their tokens counted twice (the honest cost). Metrics and
  token budgets use the returned chunk: that is what an answer model reads.
- **`semantic`.** Distances are `1 − cosine` between single neighboring sentences (embedded as documents with the
  index's embedding profile, through the cache; the same texts as `sentence-window`), and the percentile is taken per
  chapter. Segments are then fitted to `minTokens`..`maxTokens` as in `paragraph`.
- **Configuration names and defaults.** `fixed`: `size` 512, `overlap` 0 (tokens). `sentence-pack`: `maxTokens` 256,
  `overlapSentences` 0. `paragraph-pack`: `maxTokens` 512, `overlapParagraphs` 0. `paragraph`: `minTokens` 64,
  `maxTokens` 512. `sentence-window`: `window` 2. `parent-child`: `childTokens` 128, `parentTokens` 1024 (parents are
  `paragraph-pack` chunks, children `sentence-pack` chunks inside them). `semantic`: `breakpointPercentile` 95,
  `minTokens` 64, `maxTokens` 512.
- Chunk ids: `oz/en/c02#003` (number within the chapter); a child `oz/en/c02#003.02` (parent 3, child 2); the
  window of sentence 42 `oz/en/c02#042`.
- `lab chunks inspect -c <config> --chapter oz/en/c05` prints the chunks of a chapter with token counts.

## 3. Enrichment (orthogonal to the strategy)

| Id | What is added | Cost |
|---|---|---|
| `none` | Nothing. | — |
| `book-chapter` | A header line `The Wonderful Wizard of Oz › Chapter XV. The Discovery of Oz, the Terrible`. | Free. |
| `llm-context` | Contextual retrieval: an LLM reads the chapter (or the book) and writes 1–2 sentences that place the chunk in it ("Dorothy and her friends meet the Wizard for the second time; the Scarecrow asks for brains"). Resolves pronouns and names that the chunk itself lacks. | One LLM call per chunk with a long prompt; prompt caching of the chapter helps with cloud models. Cached (FR-I4). |
| `neighbors` | At answer time, the paragraphs before and after a hit are added (`expandParagraphs`). | More tokens in the answer prompt. |

Implementation (I09): `index.headers` (`none`, `book-chapter`) and `index.context` (the writer's chat profile and the
prompt `chunk-context.v1`) add an *index prefix* to every chunk: the header line, then the context. The prefix is
embedded and scored by BM25 before the chunk text, and never shown to the answer model. The writer gets the whole
chapter first and the chunk last in the user message, so all calls of a chapter share a prefix that providers with
prompt caching bill at a fraction (DeepSeek: 68% of the input tokens came from its cache, $0.13 for the 930 chunks of
the English corpus). `neighbors` is `answer.neighbors`: whole paragraphs of the chapter around each passage, counted
against the budget.

**Result (EXP-08): the default stays `none`.** Neither enrichment changed retrieval on dev or test, with Gemini or
with EmbeddingGemma, with or without the reranker; neighbors did not change answer correctness. Contexts make the
chunks of one scene alike, so the top 10 fills with one episode and an aggregation question loses its evidence from
another chapter ([findings](../research/findings.md)).

## 4. Why this matters for fiction (and for work documents)

- **Dialogue.** A large part of the books is short dialogue lines ("“Of course,” said the Scarecrow."). Paragraph-level
  chunks are tiny and lose who speaks; fixed windows cut a conversation in the middle. In company documents the same
  happens with tables, lists and FAQ entries.
- **Names and pronouns.** The Tin Woodman is "the Woodman", "the tin man", "Nick Chopper", "he". A chunk without the name
  is hard to find. Enrichment targets this.
- **Facts spread out.** What the Scarecrow, the Tin Woodman and the Lion each receive from Oz is in one chapter but in
  different scenes; a question about all three needs several chunks or a large one.
- **Repetition.** The same events are retold by characters (Dorothy tells her story several times), so there are many
  near-duplicate chunks; diversification (MMR) may matter.

## 5. Comparing strategies fairly

Bigger chunks trivially contain more evidence per hit, so recall@k alone favors them. Comparisons therefore use
**recall at a fixed token budget** (the top chunks that fit into, e.g., 1000 / 2000 / 4000 tokens) next to recall@k, and
report the average number of tokens a configuration sends to the answer model ([07 §4](07-evaluation.md#4-retrieval-metrics)).

---

**Previous:** [03 — Corpus](03-corpus.md) · **Next:** [05 — Retrieval](05-retrieval.md)
