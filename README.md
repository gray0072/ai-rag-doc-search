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
| **Status** | Corpus model, lab console, AI providers with on-disk caches, model inventory ([I02](docs/plan/iterations/I02-ai-providers-caches.md)); golden set v1 with 150 questions in en/ru/sv, awaiting the owner's review ([I03](docs/plan/iterations/I03-golden-set.md), [datasets](evals/datasets/README.md)); retrieval evaluation runner and the first baselines ([I04](docs/plan/iterations/I04-retrieval-eval-baselines.md), [evaluations](evals/README.md), [findings](docs/research/findings.md)); chunking study: seven strategies measured, default `paragraph-pack` 256 ([I05](docs/plan/iterations/I05-chunking-study.md)); embedding study: eleven models, prefixes and Matryoshka dimensions measured, baseline now Gemini embedding via OpenRouter ([I06](docs/plan/iterations/I06-embedding-study.md)); hybrid search, book routing and rerankers: the baseline now reranks the top 20 with an LLM (DeepSeek via OpenRouter), hybrid and routing add nothing ([I07](docs/plan/iterations/I07-hybrid-rerank.md)); grounded answers with citations and refusals, a judge calibrated on hand labels, answer model DeepSeek via OpenRouter (local: Gemma 4 12B) ([I08](docs/plan/iterations/I08-grounded-answers.md)); enrichment (contextual retrieval) and query transformations measured, none pays off on dev ([I09](docs/plan/iterations/I09-enrichment-query.md)); RAG versus long context: the whole book answers better at a higher cost, RAG stays ([I10](docs/plan/iterations/I10-rag-vs-long-context.md)); cross-lingual retrieval: ru/sv questions search the English original ([I11](docs/plan/iterations/I11-cross-lingual.md)); an agent with search and read tools beats single-shot RAG on aggregation and multi-hop questions at 1.9× the cost ([I12](docs/plan/iterations/I12-agentic.md)); final combination: the baseline retrieval stays, the recommended pipeline answers with the agent ([I13](docs/plan/iterations/I13-final.md), [research summary](docs/research/summary.md)); next: the service (M5, planned: [roadmap](docs/plan/roadmap.md), first iteration [I14](docs/plan/iterations/I14-service-skeleton-search-api.md)) |

## Run

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). AI commands need
[LM Studio](https://lmstudio.ai) with the server on (`lms server start`) and the model loaded
(`lms load google/gemma-4-e4b`, `lms load text-embedding-embeddinggemma-300m`), or an OpenRouter key for the cloud
profiles. The baseline configuration embeds with Gemini, reranks and answers with DeepSeek through OpenRouter (texts and
questions not yet cached need the key); the EXP-01..03 configurations use EmbeddingGemma locally. Local rerankers
(EXP-06) run in llama.cpp's `llama-server` (see AGENTS.md). Profiles and models: [docs/research/models.md](docs/research/models.md).

```bash
dotnet test                                                         # unit tests (no LM Studio, no network)
dotnet run --project src/DocSearch.Lab -- corpus stats              # statistics of the seven editions
dotnet run --project src/DocSearch.Lab -- corpus show oz/en/c02/p001
dotnet run --project src/DocSearch.Lab -- corpus find "silver shoes"
dotnet run --project src/DocSearch.Lab -- models list               # what LM Studio and OpenRouter offer
dotnet run --project src/DocSearch.Lab -- embed "Dorothy" "Дороти"  # vectors and their cosine (cached in .cache/)
dotnet run --project src/DocSearch.Lab -- chat "Who is Toto?"       # one answer of the default chat profile
dotnet run --project src/DocSearch.Lab -- search "Who gave the Lion courage?" -c evals/configs/baseline.json
dotnet run --project src/DocSearch.Lab -- ask "Who gave the Lion courage?"                  # answer with citations
dotnet run --project src/DocSearch.Lab -- ask "What did Alice eat or drink?" -c evals/configs/recommended.json  # the agent
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-01/bm25.json -c evals/configs/exp-01/dense.json
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/baseline.json -s dev     # judged answers (costs cents)

# OpenRouter profiles need a key (stored outside the repository):
dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Lab
```

## Read

- [Spec overview](docs/spec/00-overview.md): what and why, how it transfers to documents at work
- [Research plan](docs/spec/08-research-plan.md): 13 experiments with hypotheses
- [Roadmap](docs/plan/roadmap.md)
- [Research summary](docs/research/summary.md): the recommended pipeline, decisions with numbers, cost, what transfers to work
- [Findings](docs/research/findings.md): what the experiments showed
- [Evaluations](evals/README.md): golden set, configurations, metrics, reports

## License

Code and docs: [MIT](LICENSE). The books are in the public domain; sources and translators are listed in
[data/books](data/books/README.md).
