# EXP-10 — latency probe: long context with and without the provider's prompt cache

| | |
|---|---|
| Date | 2026-12-21 |
| Model | DeepSeek V4.1 Flash (`deepseek/deepseek-v4.1-flash-1017`) on OpenRouter, default provider routing, temperature 0, reasoning off, at most 200 output tokens, streamed |
| Prompt | `answer.v1` as the system prompt; the passage block of `evals/configs/exp-10/all.json` (all three English books, 51 chapters) or its first 25 chapters (*The Wonderful Wizard of Oz*), then one of 6 English questions |
| Calls | 6 per row, one at a time |
| Cached | the same prompt every call: after the first call the provider reads the whole prefix from its cache |
| Uncached | a unique first line (`Request <uuid>.`) before the system prompt: no prefix matches |
| Script | [tools/probes/long_context_latency.py](../../tools/probes/long_context_latency.py); data: [JSON](2026-12-21_EXP-10_latency-probe.json) |

The lab cannot measure this: the provider caches a repeated prefix by itself, so every long-context answer of the
main run was a cache hit, and the lab does not stream (no time to first token).

| Context | Mode | Input tokens | Read from cache | Time to first token, median (ms) | Range (ms) | Total, median (ms) | Total, max (ms) | USD per call (OpenRouter) | USD per M input |
|---|---|---:|---:|---:|---|---:|---:|---:|---:|
| book (oz) | cached | 58,022 | 100% | 684 | 506–1,207 | 1,233 | 1,592 | 0.00041 | 0.007 |
| book (oz) | uncached | 58,047 | 0% | 1,732 | 1,208–3,388 | 2,092 | 4,120 | 0.00470 | 0.081 |
| all | cached | 177,208 | 100% | 630 | 591–704 | 1,234 | 1,433 | 0.00113 | 0.006 |
| all | uncached | 177,233 | 0% | 3,202 | 1,579–10,672 | 3,772 | 10,996 | 0.02581 | 0.146 |

## Conclusion

- A cached prefix makes the length of the context almost free in time: 0.6–0.7 s to the first token for 58k and 177k
  tokens alike. Without the cache the prefill shows: 1.7 s (book) and 3.2 s (all books, up to 10.7 s) to the first
  token.
- Uncached calls cost far more than the configured price ($0.036 per M input, the cheap end of the providers):
  OpenRouter sent them to providers that billed $0.08–0.15 per M. The listed prices of this model's 60+ providers run
  from $0.02 to $1.2 per M input; cached input costs $0.001–0.015 per M. A long-context deployment should pin a
  cheap provider that caches (OpenRouter `provider.order`), or the cost per question is not predictable.
- Small sample (6 calls per row, one afternoon): the medians show the size of the effect, not a precise value.
