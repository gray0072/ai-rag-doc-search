# Session S18 — 2026-12-22 — I16–I22: the rest of M5 and the showcase

> [Docs](../../README.md) › [Prompt history](../README.md) › S18

- **Iteration:** I16, I17, I18, I19, I20, I21, I22
- **Agent:** Claude Code (an agent per iteration, in parallel worktrees where the iterations are independent, then a review agent)
- **Outcome:** I16–I22 done, one commit each, then a review commit. Agents in parallel worktrees: I16, I17, I19, I20
  and the I22 guide; then I18 and I21 in parallel; then the rest of I22 and the review. Merged by hand (I16's
  `LibraryReader` changed to read I17's served version; I19's migration generated again after I17's). Retrieval and
  answer parity stayed 183 of 183 on dev (I17, I18). One paragraph changed in *Oz*: 1 of 279 texts embedded,
  $0.00003 against $0.009. I21 found that the rerank prompt used the platform line break, so Linux missed the cache;
  now a fixed CRLF. The review fixed a budget bypass (deleting a conversation reset the daily spend; new `spend`
  table), the indexer's cost count, and CRLF in the CI files. No access leak was found. Tests 538 → 646, web tests 51 +
  5 e2e. Cloud spend ≈ $0.01. Prompt 2 (2026-12-23): main had been pushed already; the `ci-cache` release asset
  was published (its missing file had failed the `eval` job), the prompt log pushed. Owner steps left: enable Pages
  (the Docs workflow fails with 404 until then), the social preview, About website and topics.

---

## Prompt 1

English:

```text
we do all the iterations I16-I22 to the end. one commit per iteration. use agents where things can be parallelized.
at the end an agent for review and fixes, and a commit.
```

Original (ru):

```text
делаем все итерации I16-I22 до конца. на каждую итерацию свой коммит. используй агентов где можно распараллелить.
в конце агент на ревью и фикс и коммит.
```

## Prompt 2

English:

```text
publish ci-cache and push
```

Original (ru):

```text
опубликуй ci-cache и запушь
```
