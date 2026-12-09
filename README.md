# DocSearch — RAG research over long documents

A learning project: question answering with citations over three public-domain books, built to **measure** the
decisions of a document RAG system rather than guess them: how to chunk, which embedding model, whether hybrid search,
rerankers and contextual retrieval pay off, and whether RAG is needed at all when a book fits into the context window.

The sibling of [ai-rag-film-search](https://github.com/gray0072/ai-rag-film-search), which searched a catalog of short
records; here the source is long continuous text.

| | |
|---|---|
| **Corpus** | *The Wonderful Wizard of Oz*, *Alice's Adventures in Wonderland*, *The Jungle Book*: English originals, Russian and Swedish public-domain translations, as readable Markdown in [data/books](data/books/README.md) |
| **Questions** | English, Russian, Swedish; answers in the language of the question, with paragraph citations, or "the book does not say" |
| **Stack** | .NET 10, Microsoft.Extensions.AI, LM Studio (local) or OpenRouter (cloud), in-memory indexes, a console research lab |
| **Method** | Golden set with evidence spans, recall at a token budget, LLM judge calibrated against hand labels, dev/test split, bootstrap confidence intervals |
| **Status** | Corpus model and lab console ready ([I01](docs/plan/iterations/I01-skeleton-corpus.md)); next: AI providers and caches ([I02](docs/plan/iterations/I02-ai-providers-caches.md)) |

## Run

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test                                                         # unit tests
dotnet run --project src/DocSearch.Lab -- corpus stats              # statistics of the seven editions
dotnet run --project src/DocSearch.Lab -- corpus show oz/en/c02/p001
dotnet run --project src/DocSearch.Lab -- corpus find "silver shoes"
```

## Read

- [Spec overview](docs/spec/00-overview.md): what and why, how it transfers to documents at work
- [Research plan](docs/spec/08-research-plan.md): 13 experiments with hypotheses
- [Roadmap](docs/plan/roadmap.md)
- [Findings](docs/research/findings.md): what the experiments showed (empty until I04)

## License

Code and docs: [MIT](LICENSE). The books are in the public domain; sources and translators are listed in
[data/books](data/books/README.md).
