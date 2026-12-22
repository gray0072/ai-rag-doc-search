# 1. The problem

> [Docs](../README.md) › [Guide](README.md) › 1. The problem

People ask questions about documents that are too long to read for one answer: a product manual, a contract, a set of
policies, a book. They want a short answer and the place in the document that says it, so they can check it. This
chapter describes the problem, the stand-in corpus of this project, the kinds of questions it must answer, and why the
model's own knowledge is not enough.

## The business problem

A useful answer over long documents has five properties:

1. **Correct**: it says what the document says.
2. **Faithful**: every claim is supported by the text the model was given, not by what it remembers.
3. **Cited**: it names the paragraphs it used, so a reader can open them.
4. **Honest about gaps**: when the document does not say, the answer says so instead of guessing.
5. **In the user's language**: a Russian or Swedish question gets a Russian or Swedish answer, also when the document
   is in English.

Three things make this hard for long documents:

- **The text does not fit, or costs too much.** A question needs a few paragraphs; sending everything every time is
  slow and expensive (chapter [10](10-long-context.md) measures exactly how expensive).
- **The answer is in several places.** "List the gifts of the Wizard" needs three scenes; a search that returns the
  best single passage finds one of them.
- **Questions use other words, or another language,** than the text. Keyword search does not find a Russian question
  in an English book.

## The corpus: three books as a stand-in

| Book | English | Translations in the corpus |
|---|---|---|
| *The Wonderful Wizard of Oz* (Baum, 1900) | yes | — |
| *Alice's Adventures in Wonderland* (Carroll, 1865) | yes | Russian (1923, a free retelling), Swedish (1921) |
| *The Jungle Book* (Kipling, 1894) | yes | Russian (1916, without most songs), Swedish (1915) |

Why books: they are long, public domain (so the text and every quote can be in the repository,
[ADR-0003](../adr/0003-corpus-public-domain-editions.md)), and they have free translations. The English corpus is about
190k tokens ([summary](../research/summary.md)). In the service database it is 3 documents, 51 chapters and 2,845
paragraphs (Oz 1,109, Alice 799, Jungle Book 937), cut into 930 chunks of up to 256 tokens
([I14 Result](../plan/iterations/I14-service-skeleton-search-api.md#numbers)). Every paragraph has a stable id such as
`oz/en/c02/p001`; answers cite these ids. Files and sources: [data/books](../../data/books/README.md).

## The questions

The golden set has 150 questions, each in English, Russian and Swedish (450 queries), with 207 evidence spans: short
exact quotes from the English text ([I03 Result](../plan/iterations/I03-golden-set.md#result),
[spec 07 §1](../spec/07-evaluation.md#1-golden-set)). The types are chosen to stress different parts of the pipeline:

| Type | Questions | Example | What it stresses |
|---|---:|---|---|
| `fact` | 52 | "What was the Tin Woodman's job before he was enchanted?" | basic retrieval |
| `paraphrase` | 23 | "Which animal could vanish leaving only its smile?" | other words than the text |
| `aggregation` | 23 | "List the gifts of the Wizard." | several evidence spans, often in different chapters |
| `multi-hop` | 15 | "Who killed the witch that had enslaved the Winkies, and with what?" | chaining two facts |
| `unanswerable` | 15 | "What was Dorothy's surname?" | refusing instead of guessing |
| `detail` | 15 | "How many times can the owner of the Golden Cap call the Winged Monkeys?" | small exact facts |
| `cross-book` | 7 | "Who orders executions in the story?" (no book named) | finding the right document |

Chapter [2](02-evaluation-method.md) explains how the set was made and how answers to it are scored.

## Why not just ask the model?

The models know these famous books, so a fair first question is whether retrieval is needed at all. Two measurements
say yes:

- **EXP-01, closed-book** (30 English test questions, no passages, graded by hand): DeepSeek V4.1 Flash answered 43%
  [27%, 61%] correctly and refused 37%; Gemma 4 E4B (local) 13% [5%, 30%]
  ([deepseek-flash sheet](../../evals/reports/2026-12-10_EXP-01_closed-book-deepseek-flash.md),
  [gemma-e4b sheet](../../evals/reports/2026-12-10_EXP-01_closed-book-gemma-e4b.md)). The hypothesis was "at least
  60%": refuted. The wrong answers were confident: sorrel instead of camomile, the Lion carried out of the poppies
  ([EXP-01 test report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md#conclusion)).
- **EXP-07, closed-book with the judge** (test, 89 questions × 3 languages): correctness 0.59 [0.50, 0.67] against
  0.90 [0.85, 0.94] with retrieval, a difference of −0.32 [−0.40, −0.25]; it also refused 23% of answerable questions
  and answered 30% of unanswerable ones ([EXP-07 test](../../evals/reports/2026-12-11_EXP-07_final-test.md)).

So the golden questions ask about details the models do not remember, and a correct answer mostly proves that
retrieval worked. Documents at work are worse for the model: it has never seen them.

## The shape of the solution

Every pipeline in this guide has the same parts. The chapters vary one part at a time.

```mermaid
flowchart LR
    Q[Question<br/>en / ru / sv] --> E[Embed the question]
    E --> S[Search the chunk vectors<br/>top 20]
    S --> R[Rerank<br/>an LLM orders the 20]
    R --> C[Context<br/>passages within 2000 tokens]
    C --> A[Answer model<br/>JSON: answer + paragraph ids<br/>or 'the book does not say']
    subgraph Index [Built once]
      B[Books] --> K[Chunk] --> V[Embed chunks]
    end
    V --> S
```

The recommended pipeline adds one thing: the answer model can call the search itself several times (an agent,
chapter [12](12-agents.md)).

## What was not tested

Be careful when you transfer the results. The research did not test documents with tables, lists and headings (the
books are plain prose), corpora larger than a context window, fine-tuned models, local answer models larger than 12B,
or real users' questions ([summary](../research/summary.md#what-is-known-what-is-noise-what-was-not-tested)).
Chapter [13](13-final-combination.md) lists what probably transfers to documents at work and what probably does not.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- corpus stats                        # per edition: chapters, paragraphs, words, tokens
dotnet run --project src/DocSearch.Lab -- corpus show oz/en/c02/p001 -c 2     # a paragraph with 2 neighbors on each side
dotnet run --project src/DocSearch.Lab -- corpus find "silver shoes" -e oz/en # paragraph ids that contain a quote
dotnet run --project src/DocSearch.Lab -- eval closed-book -p deepseek-flash -n 30   # answers without retrieval
dotnet run --project src/DocSearch.Lab -- ask "Who is Toto?"                  # a cited answer with the baseline pipeline
```

`ask` and `eval` need the OpenRouter key for questions that are not in `.cache/ai-cache.db`
([AGENTS.md](../../AGENTS.md#commands)).

---

**Next:** [2. The evaluation method](02-evaluation-method.md) ·
**See also:** [Spec 00](../spec/00-overview.md) · [Spec 03: corpus](../spec/03-corpus.md) ·
[Research summary](../research/summary.md) · [Guide index](README.md)
