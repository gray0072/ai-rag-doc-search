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

## 3. Enrichment (orthogonal to the strategy)

| Id | What is added | Cost |
|---|---|---|
| `none` | Nothing. | — |
| `book-chapter` | A header line `The Wonderful Wizard of Oz › Chapter XV. The Discovery of Oz, the Terrible`. | Free. |
| `llm-context` | Contextual retrieval: an LLM reads the chapter (or the book) and writes 1–2 sentences that place the chunk in it ("Dorothy and her friends meet the Wizard for the second time; the Scarecrow asks for brains"). Resolves pronouns and names that the chunk itself lacks. | One LLM call per chunk with a long prompt; prompt caching of the chapter helps with cloud models. Cached (FR-I4). |
| `neighbors` | At answer time, the paragraphs before and after a hit are added (`expandParagraphs`). | More tokens in the answer prompt. |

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
