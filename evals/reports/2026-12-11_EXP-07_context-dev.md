# EXP-07 — context-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `88d2470+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 30 questions (27 answerable, 3 unanswerable), 90 queries in en, ru, sv |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `deepseek-flash` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 2 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order | Retrieval |
|---|---|---|---|---|---|
| `deepseek-flash` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `deepseek-flash-b1000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 1,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `deepseek-flash-b4000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 20 / 4,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `deepseek-flash-b8000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 40 / 8,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `deepseek-flash-book-order` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / book | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `deepseek-flash-no-rerank` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding |
| `deepseek-flash-oracle` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | oracle gemini-embedding |
| `deepseek-flash-think` | rag | deepseek-flash-think (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | context-recall |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash` | 0.95 [0.89, 0.99] | 0.93 [0.84, 0.99] | **0.99 [0.96, 1.00]** | **0.99 [0.97, 1.00]** | 0.87 [0.74, 0.96] | **1.00 [1.00, 1.00]** | 0.01 [0.00, 0.04] | **1.00 [1.00, 1.00]** | 0.92 [0.83, 0.99] |
| `deepseek-flash-b1000` | 0.96 [0.91, 1.00] | 0.93 [0.84, 1.00] | **0.99 [0.97, 1.00]** | 0.98 [0.96, 1.00] | 0.86 [0.75, 0.95] | **1.00 [1.00, 1.00]** | 0.01 [0.00, 0.04] | **1.00 [1.00, 1.00]** | 0.90 [0.81, 0.98] |
| `deepseek-flash-b4000` | **0.99 [0.96, 1.00]** | **0.98 [0.93, 1.00]** | **0.99 [0.97, 1.00]** | 0.98 [0.96, 1.00] | 0.88 [0.76, 0.97] | 0.89 [0.67, 1.00] | **0.00 [0.00, 0.00]** | 0.98 [0.94, 1.00] | 0.94 [0.87, 1.00] |
| `deepseek-flash-b8000` | 0.98 [0.94, 1.00] | 0.96 [0.89, 1.00] | 0.98 [0.96, 1.00] | 0.97 [0.94, 0.99] | 0.88 [0.78, 0.97] | 0.89 [0.67, 1.00] | **0.00 [0.00, 0.00]** | 0.99 [0.97, 1.00] | 0.99 [0.96, 1.00] |
| `deepseek-flash-book-order` | 0.96 [0.91, 1.00] | 0.94 [0.85, 1.00] | **0.99 [0.97, 1.00]** | **0.99 [0.97, 1.00]** | 0.88 [0.78, 0.96] | **1.00 [1.00, 1.00]** | **0.00 [0.00, 0.00]** | **1.00 [1.00, 1.00]** | 0.92 [0.83, 0.99] |
| `deepseek-flash-no-rerank` | 0.88 [0.78, 0.96] | 0.84 [0.73, 0.94] | 0.98 [0.96, 1.00] | **0.99 [0.97, 1.00]** | 0.85 [0.73, 0.95] | 0.89 [0.67, 1.00] | 0.07 [0.01, 0.17] | 0.99 [0.97, 1.00] | 0.81 [0.68, 0.93] |
| `deepseek-flash-oracle` | 0.85 [0.73, 0.94] | 0.80 [0.67, 0.93] | **0.99 [0.98, 1.00]** | **0.99 [0.96, 1.00]** | **0.97 [0.92, 1.00]** | **1.00 [1.00, 1.00]** | 0.11 [0.02, 0.22] | 0.99 [0.97, 1.00] | **1.00 [1.00, 1.00]** |
| `deepseek-flash-think` | 0.97 [0.92, 1.00] | 0.95 [0.86, 1.00] | **0.99 [0.97, 1.00]** | 0.97 [0.95, 0.99] | 0.89 [0.77, 0.98] | **1.00 [1.00, 1.00]** | 0.01 [0.00, 0.04] | **1.00 [1.00, 1.00]** | 0.92 [0.83, 0.99] |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|
| `deepseek-flash` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,852 | 2,412 / 115 | 1.26 / 1.94 ms | 8.46 / 12 ms | 0.0137 |
| `deepseek-flash-b1000` | 0 | 0 | 0 | 0 | 0 | 3.5 / 872 | 1,407 / 115 | 0.65 / 0.99 ms | 2.99 / 4.92 ms | 0.0092 |
| `deepseek-flash-b4000` | 0 | 0 | 0 | 0 | 0 | 15.8 / 3,857 | 4,466 / 115 | 0.78 / 1.08 ms | 3.15 / 4.05 ms | 0.0230 |
| `deepseek-flash-b8000` | 0 | 0 | 2 | 0 | 0 | 32.9 / 7,815 | 8,492 / 119 | 0.98 / 1.32 ms | 3.35 / 4.39 ms | 0.0412 |
| `deepseek-flash-book-order` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,852 | 2,404 / 117 | 0.74 / 1.01 ms | 3.16 / 5.12 ms | 0.0138 |
| `deepseek-flash-no-rerank` | 0 | 0 | 0 | 0 | 0 | 7.6 / 1,863 | 2,424 / 110 | 0.76 / 0.97 ms | 2.01 / 2.82 ms | 0.0137 |
| `deepseek-flash-oracle` | 0 | 0 | 0 | 0 | 0 | 1.2 / 322 | 843 / 96 | 0.62 / 1.05 ms | 0.62 / 1.05 ms | 0.0062 |
| `deepseek-flash-think` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,852 | 2,433 / 357 | 0.79 / 1.13 ms | 3.22 / 4.78 ms | 0.0199 |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `deepseek-flash` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,020 | 1,020 | 0 | 0 | no price |
| `deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 180 | 180 | 0 | 0 | no price |
| `deepseek-flash` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 160 | 160 | 0 | 0 | no price |
| `deepseek-flash-b1000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,020 | 1,020 | 0 | 0 | no price |
| `deepseek-flash-b1000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 180 | 180 | 0 | 0 | no price |
| `deepseek-flash-b1000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 160 | 16 | 209,019 | 20,835 | 0.031319 USD |
| `deepseek-flash-b4000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,020 | 1,020 | 0 | 0 | no price |
| `deepseek-flash-b4000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 180 | 180 | 0 | 0 | no price |
| `deepseek-flash-b4000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 163 | 19 | 578,218 | 21,334 | 0.068489 USD |
| `deepseek-flash-b8000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,020 | 1,020 | 0 | 0 | no price |
| `deepseek-flash-b8000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 180 | 180 | 0 | 0 | no price |
| `deepseek-flash-b8000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 163 | 18 | 1,065,830 | 22,130 | 0.117648 USD |
| `deepseek-flash-book-order` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,020 | 1,020 | 0 | 0 | no price |
| `deepseek-flash-book-order` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 180 | 180 | 0 | 0 | no price |
| `deepseek-flash-book-order` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 162 | 23 | 316,762 | 21,033 | 0.042193 USD |
| `deepseek-flash-no-rerank` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,020 | 1,020 | 0 | 0 | no price |
| `deepseek-flash-no-rerank` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 90 | 90 | 0 | 0 | no price |
| `deepseek-flash-no-rerank` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 151 | 17 | 307,567 | 19,378 | 0.040446 USD |
| `deepseek-flash-oracle` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 90 | 90 | 0 | 0 | no price |
| `deepseek-flash-oracle` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 144 | 16 | 128,182 | 17,401 | 0.021519 USD |
| `deepseek-flash-think` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,020 | 1,020 | 0 | 0 | no price |
| `deepseek-flash-think` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 90 | 90 | 0 | 0 | no price |
| `deepseek-flash-think` | deepseek-flash-think | `deepseek/deepseek-v4.1-flash-1017` | chat | 90 | 90 | 0 | 0 | no price |
| `deepseek-flash-think` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 160 | 13 | 324,342 | 21,170 | 0.043019 USD |

## Paired comparison with `deepseek-flash`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `deepseek-flash-b1000` | +0.01 [-0.01, +0.02] | 0.00 [-0.02, +0.03] | 0.00 [-0.05, +0.03] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `deepseek-flash-b4000` | +0.04 [+0.01, +0.08] | 0.00 [-0.02, +0.03] | +0.02 [-0.01, +0.05] | -0.11 [-0.33, 0.00] | -0.01 [-0.04, 0.00] |
| `deepseek-flash-b8000` | +0.03 [+0.01, +0.07] | 0.00 [-0.02, +0.02] | +0.02 [-0.02, +0.08] | -0.11 [-0.33, 0.00] | -0.01 [-0.04, 0.00] |
| `deepseek-flash-book-order` | +0.01 [-0.01, +0.04] | 0.00 [-0.02, +0.02] | +0.01 [-0.04, +0.06] | 0.00 [0.00, 0.00] | -0.01 [-0.04, 0.00] |
| `deepseek-flash-no-rerank` | -0.07 [-0.18, +0.01] | 0.00 [-0.02, +0.01] | -0.01 [-0.05, +0.03] | -0.11 [-0.33, 0.00] | +0.06 [0.00, +0.15] |
| `deepseek-flash-oracle` | -0.10 [-0.23, -0.01] | +0.01 [-0.01, +0.02] | +0.11 [+0.02, +0.22] | 0.00 [0.00, 0.00] | +0.10 [+0.01, +0.22] |
| `deepseek-flash-think` | +0.02 [0.00, +0.04] | 0.00 [-0.02, +0.02] | +0.02 [0.00, +0.05] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash` | 0.98 | 0.99 | 1.00 | 0.98 | 1.00 | 1.00 | 0.89 | 0.96 | 1.00 |
| `deepseek-flash-b1000` | 0.96 | 0.99 | 1.00 | 0.98 | 0.98 | 1.00 | 0.93 | 1.00 | 1.00 |
| `deepseek-flash-b4000` | 0.98 | 0.99 | 1.00 | 1.00 | 0.99 | 1.00 | 0.98 | 0.98 | 0.93 |
| `deepseek-flash-b8000` | 0.98 | 0.99 | 1.00 | 0.98 | 0.97 | 1.00 | 0.98 | 0.99 | 0.97 |
| `deepseek-flash-book-order` | 0.98 | 1.00 | 1.00 | 0.96 | 1.00 | 1.00 | 0.94 | 0.96 | 1.00 |
| `deepseek-flash-no-rerank` | 0.89 | 0.98 | 1.00 | 0.96 | 0.97 | 1.00 | 0.78 | 1.00 | 0.97 |
| `deepseek-flash-oracle` | 0.83 | 0.99 | 1.00 | 0.83 | 0.99 | 1.00 | 0.87 | 0.99 | 0.97 |
| `deepseek-flash-think` | 0.98 | 0.99 | 1.00 | 0.98 | 0.99 | 1.00 | 0.94 | 0.99 | 1.00 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (7) | paraphrase (7) | aggregation (6) | multi-hop (4) | unanswerable (3) | detail (3) |
|---|---:|---:|---:|---:|---:|---:|
| `deepseek-flash` | 0.98 | 1.00 | 0.86 | 0.92 | 1.00 | 1.00 |
| `deepseek-flash-b1000` | 1.00 | 1.00 | 0.86 | 0.92 | 1.00 | 1.00 |
| `deepseek-flash-b4000` | 1.00 | 1.00 | 0.94 | 1.00 | 0.89 | 1.00 |
| `deepseek-flash-b8000` | 1.00 | 1.00 | 0.92 | 1.00 | 0.89 | 1.00 |
| `deepseek-flash-book-order` | 1.00 | 1.00 | 0.92 | 0.92 | 1.00 | 0.94 |
| `deepseek-flash-no-rerank` | 1.00 | 0.86 | 0.75 | 0.79 | 0.89 | 1.00 |
| `deepseek-flash-oracle` | 0.76 | 0.90 | 0.83 | 0.79 | 1.00 | 1.00 |
| `deepseek-flash-think` | 1.00 | 1.00 | 0.92 | 0.92 | 1.00 | 1.00 |

## Failures

### Worst answerable questions of `deepseek-flash`

**jungle-book-024** (aggregation, correctness 0.33): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo taught Mowgli the Law of the Jungle, including the Wood and Water Laws and the Master Words of the Jungle [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught Mowgli that he must never kill or eat cattle, and showed him how to climb for honey [jungle-book/en/c01/p071, jungle-book/en/c01/p071]." — grade 1: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws and Master Words, and that Bagheera showed him how to climb for honey. It omits Bagheera's warning about traps, which is a partial omission, but adds a claim about cattle that does not contradict the reference.; evidence in the passages 1.00
- ru: "Балу учил Маугли Закону Джунглей: отличать гнилую ветку от крепкой, вежливо говорить с дикими пчёлами, с Мангом-Летучей Мышью и предупреждать водяных змей, а также Зову Чужака на охоте [jungle-book/en/c03/p003]. Кроме того, Балу обучал его Мастерским Словам Джунглей, которые защищают от птиц, Змеиного народа и всех четвероногих охотников, кроме собственной стаи [jungle-book/en/c03/p008]. Багира же …" — grade 1: The answer covers Baloo teaching the Law of the Jungle and the Master Words, and Bagheera showing how to climb for honey, matching the reference. It omits the Wood and Water Laws explicitly and adds a detail about not touching cattle, which is extra and not contradictory; the Wood/Water Laws are onl …; evidence in the passages 1.00
- sv: "Baloo lärde Mowgli djungelns lag, inklusive djungelns mästarord som skyddar honom mot fåglar och ormfolket [jungle-book/en/c03/p008, jungle-book/en/c03/p003]. Bagheera berättade för Mowgli att han aldrig får röra eller äta nötboskap, på grund av tjuren som köpte honom in i flocken [jungle-book/en/c01/p071]. Passagerna nämner inte att Bagheera lärde honom något annat." — grade 0: The answer correctly says Baloo taught the Law of the Jungle and Master Words, but it omits the Wood and Water Laws. For Bagheera it gives a different lesson (not to eat cattle) and wrongly claims the passages mention nothing else he taught, missing the honey-climbing and trap warnings.; evidence in the passages 0.50

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant took Mowgli down to a pool to get the Snake Word from a water-snake, because Baloo could not pronounce it [jungle-book/en/c03/p020]." — grade 2: The answer states that Hathi the Wild Elephant took Mowgli to a pool to get the Snake Word from a water-snake, and that Baloo could not pronounce it, matching the reference in all essential details.; evidence in the passages 1.00
- ru: "Змеиное слово для Маугли получил Хатхи Дикий Слон, который свёл Маугли к водоёму, чтобы взять его у водяной змеи [jungle-book/en/c03/p020]. Балу не мог сделать это сам, потому что не умел произносить это слово [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi the Wild Elephant as the one who took Mowgli to the pool to get the Snake-word from the water-snake, and correctly states that Baloo could not pronounce it, matching the reference fully.; evidence in the passages 1.00
- sv: "Passagerna nämner inget om något "Ormord" för Mowgli, och de förklarar inte heller varför Baloo inte kunde göra det själv; de visar i stället att Baloo och Bagheera gick för att hämta Kaa för att rädda Mowgli från Bandar-log [jungle-book/en/c03/p060, jungle-book/en/c03/p064]." — refused; evidence in the passages 0.00

**jungle-book-026** (aggregation, correctness 0.83): Which snakes did Rikki-tikki fight in the garden and the house? — reference: Karait, the little dusty brown snakeling, and the cobras Nag and Nagaina.

- en: "Rikki-tikki fought Karait, a snake he killed in the garden after Teddy shouted that the mongoose was killing a snake [jungle-book/en/c09/p038]. He also fought Nag, the big black cobra, whom he caught by the hood in the bathroom and who was dead before the big man blew him in two [jungle-book/en/c09/p025, jungle-book/en/c09/p099]. He then fought Nagaina, Nag's widow, on the veranda [jungle-book/en/ …" — grade 2: The answer names Karait, Nag, and Nagaina, matching the reference's cobras and the small snake Karait. It omits the detail that Karait was a little dusty brown snakeling and says Karait was killed after Teddy shouted, which is consistent with the story; nothing contradicts the reference.; evidence in the passages 0.00
- ru: "В саду Рикки-Тикки убил Карейта, прыгнув ему на спину и укусив, отчего змея парализовало [jungle-book/en/c09/p038]. В доме он столкнулся с большой коброй Нагом, который заполз в ванную комнату [jungle-book/en/c09/p058], а затем с Нагайной, которая свернулась у стула Тедди на веранде [jungle-book/en/c09/p090]." — grade 2: The answer correctly identifies Karait in the garden and the cobras Nag and Nagaina in the house, matching the reference. It omits the detail that Karait is a little dusty brown snakeling, but that is a minor descriptive detail not essential to the answer.; evidence in the passages 0.00
- sv: "Rikki-tikki kämpade mot Karait, som han bet ihjäl i trädgården [jungle-book/en/c09/p038]. Han kämpade också mot kobrorna Nag och Nagaina, och efteråt förkunnade Coppersmith att både Nag och Nagaina var döda [jungle-book/en/c09/p099, jungle-book/en/c09/p109]." — grade 1: The answer names Karait in the garden and the cobras Nag and Nagaina, matching the reference's snakes. It does not mention the little dusty brown snakeling, so it is incomplete, but nothing it says contradicts the reference.; evidence in the passages 0.33

**oz-014** (fact, correctness 0.83): How did the Lion kill the giant spider that terrorised the beasts of the forest? — reference: He jumped on its back while it slept and knocked its head off with one blow of his paw.

- en: "The Lion sprang onto the sleeping spider's back and, with one blow of his clawed paw, knocked the spider's head from its body, then watched until its long legs stopped wiggling and it was dead [oz/en/c22/p022]." — grade 2: The answer matches the reference: the Lion jumped onto the sleeping spider's back and knocked its head off with one blow of his paw. The added detail about the legs stopping does not contradict the reference.; evidence in the passages 1.00
- ru: "Лев прыгнул прямо на спину спящего паука и одним ударом тяжёлой лапы, вооружённой острыми когтями, оторвал чудовищу голову от тела [oz/en/c22/p022]. Затем он смотрел, пока длинные ноги не перестали шевелиться, и понял, что паук мёртв [oz/en/c22/p022]." — grade 2: The answer states the lion jumped onto the sleeping spider's back and removed its head with one blow of his paw, matching the reference. The added detail about claws and the spider's legs stopping does not contradict the reference.; evidence in the passages 1.00
- sv: "Lejonet hoppade direkt på monstrets rygg och slog med en kraftig tass, beväpnad med vassa klor, av spindelns huvud från kroppen [oz/en/c22/p022]. Sedan hoppade han ner och betraktade den tills de långa benen slutade vrida sig och han visste att den var död [oz/en/c22/p022]." — grade 1: The answer states the Lion jumped onto the spider's back and knocked its head off with one blow of his paw, matching the reference. The added detail that the spider was awake and the Lion watched it die is extra and does not contradict the reference's 'while it slept' detail, but the answer omits th …; evidence in the passages 1.00

### Unanswerable questions that `deepseek-flash` answered (0 of 9 queries)


### Largest correctness losses of `deepseek-flash-b1000` against `deepseek-flash`

**jungle-book-026** (aggregation, -0.17): Which snakes did Rikki-tikki fight in the garden and the house?

- en: "Rikki-tikki says he caught Nag by the hood in the bathroom the night before, and that Nag was dead before the big man blew him in two [jungle-book/en/c09/p099]. He then fights Nagaina, Nag's widow, on the veranda and chases her when she runs off with the last egg [jungle-book/en/c09/p100, jungle-book/en/c09/p101, jungle-book/en/c09/p102, jungle-book/en/c09/p103]." — grade 1: The answer correctly names the cobras Nag and Nagaina, but omits Karait, the little dusty brown snakeling, which is part of the reference. Since part of the reference is missing, it is only partly correct.; evidence in the passages 0.00
- sv: "Rikki-tikki kämpade mot kobrorna Nag och Nagaina, och efteråt förkunnade Coppersmith att båda var döda [jungle-book/en/c09/p108, jungle-book/en/c09/p109]. Berättelsen säger att alla kobror var döda och att ingen kobRA längre vågade visa sitt huvud innanför murarna [jungle-book/en/c09/p113, jungle-book/en/c09/p114]." — grade 1: The answer correctly names Nag and Nagaina, but omits Karait, the little dusty brown snakeling, which the reference includes. It is therefore only partly correct.; evidence in the passages 0.33

### Largest correctness losses of `deepseek-flash-b4000` against `deepseek-flash`

None.

### Largest correctness losses of `deepseek-flash-b8000` against `deepseek-flash`

None.

### Largest correctness losses of `deepseek-flash-book-order` against `deepseek-flash`

**oz-047** (detail, -0.17): At what time did the frightened Wizard tell the travellers to come to the Throne Room after the Witch was dead?

- ru: "Испуганный Волшебник велел им прийти в тронный зал на следующее утро в четыре минуты десятого [oz/en/c16/p013]. На следующее утро солдат пришёл за ними ровно в девять, и через четыре минуты они вошли в тронный зал [oz/en/c16/p015]." — grade 1: The answer gives the time as 'four minutes past nine' (четыре минуты десятого in the first sentence, which is 9:04 and equals 'four minutes after nine'? Actually the answer states the time as 'в четыре минуты десятого', i.e. 9:04 only if read as 'four minutes to ten', which is wrong; 'четыре минуты  …; evidence in the passages 1.00

### Largest correctness losses of `deepseek-flash-no-rerank` against `deepseek-flash`

**oz-025** (paraphrase, -1.00): Why did Dorothy fear that her disappearance would cost her family money?

- en: "The passages do not say that Dorothy feared her disappearance would cost her family money; they only show her wanting to return because she is sure her aunt and uncle will worry about her [oz/en/c03/p037]." — refused; evidence in the passages 0.00
- ru: "В приведённых отрывках об этом ничего не говорится: Дороти лишь беспокоится, что тётя и дядя будут волноваться о ней [oz/en/c03/p037], а о денежных расходах из-за её исчезновения речи нет." — refused; evidence in the passages 0.00
- sv: "Passagerna säger ingenting om att Dorothys försvinnande skulle kosta hennes familj pengar; det enda som nämns är att hon är orolig för att moster och farbror ska bekymra sig om henne [oz/en/c03/p037]." — refused; evidence in the passages 0.00

**oz-033** (aggregation, -0.67): In which forms did Oz appear to Dorothy and each of her three companions?

- en: "The Guardian of the Gate says Oz can take any form, and some say he looks like a bird, an elephant, or a cat, or appears as a beautiful fairy or a brownie [oz/en/c11/p026]. The passages do not say which specific form Oz took for Dorothy, the Scarecrow, the Tin Woodman, or the Lion individually [oz/en/c16/p016]." — grade 0: The answer claims the passages do not specify which form Oz took for each companion, but the reference states the specific forms (Head, Lady, Beast, Ball of Fire). The answer therefore fails to give any of the correct individual forms and says the information is unknown.; evidence in the passages 0.00
- sv: "Passagerna säger att Oz kan anta vilken form som helst och att somliga säger att han ser ut som en fågel, en elefant eller en katt, medan andra ser honom som en vacker fe eller en brownie [oz/en/c11/p026]. De nämner dock inte vilka skepnader han visade sig i för Dorothy och var och en av hennes tre följeslagare; det står bara att de förväntade sig att se honom i den form han tidigare antagit [oz/e …" — refused; evidence in the passages 0.00

**oz-043** (multi-hop, -0.33): Who threw the Tin Woodman onto the rocks, and who mended him afterwards?

- sv: "Passagerna säger inte vem som kastade Plåtmannen mot klipporna; de säger bara att han låg illa tilltygad och böjd på slätten och att tinsmederna bland Winkiefolket lagade honom [oz/en/c14/p006, oz/en/c14/p011]." — refused; evidence in the passages 0.50

**jungle-book-026** (aggregation, -0.17): Which snakes did Rikki-tikki fight in the garden and the house?

- en: "Rikki-tikki fought Nag, the big cobra, and Nagaina, who was coiled by Teddy's chair and later fought him on the veranda. [jungle-book/en/c09/p058, jungle-book/en/c09/p090, jungle-book/en/c09/p102]" — grade 1: The answer correctly names the cobras Nag and Nagaina, but omits Karait, the little dusty brown snakeling, which is part of the reference. That makes it partly correct.; evidence in the passages 0.00
- sv: "Rikki-tikki slogs med kobrorna Nag och Nagaina, som båda fanns i trädgården och tog sig in i huset. Nag tog sig in genom badrummets sluice [jungle-book/en/c09/p053, jungle-book/en/c09/p058], och Nagaina slogs mot honom på verandan [jungle-book/en/c09/p102]." — grade 1: The answer correctly names the cobras Nag and Nagaina, but omits Karait, the little dusty brown snakeling, which is part of the reference answer. Since part of the reference is missing, the answer is only partly correct.; evidence in the passages 0.00

**jungle-book-023** (aggregation, -0.17): Who spoke for Mowgli at the Council Rock when he was a cub, and how?

- sv: "Baloo, den sömniga brunbjörnen som lär vargungarna djungelns lag, reste sig och sade att han talade för människovalpen och själv skulle lära honom [jungle-book/en/c01/p054, jungle-book/en/c01/p055]. Akela sade att Baloo hade talat och frågade vem som talade utöver Baloo, eftersom lagen kräver att minst två medlemmar av flocken som inte är föräldrarna talar för en valp [jungle-book/en/c01/p056, jun …" — grade 1: The answer correctly states that Baloo spoke for Mowgli and promised to teach him. It omits that Bagheera bought Mowgli's life with a newly killed bull, which is part of the reference, so the answer is only partly complete.; evidence in the passages 0.50

### Largest correctness losses of `deepseek-flash-oracle` against `deepseek-flash`

**oz-005** (fact, -1.00): How did the Tin Woodman save the Queen of the Field Mice?

- en: "The passages do not say how the Tin Woodman saved the Queen of the Field Mice; they only describe him killing a Wildcat that was chasing a little gray field mouse, not the Queen. [oz/en/c10/p002, oz/en/c10/p003]" — refused; evidence in the passages 1.00
- ru: "В приведённых отрывках Железный Дровосек спасает маленькую серую полевую мышь, а не Королеву полевых мышей: он отрубает голову преследовавшему её дикому коту [oz/en/c10/p002, oz/en/c10/p003]." — refused; evidence in the passages 1.00
- sv: "Passagerna beskriver att Plåtmannen dödade en vildkatt som jagade en liten grå fältmus, men de nämner inte att han räddade fältmössens drottning [oz/en/c10/p002, oz/en/c10/p003]." — refused; evidence in the passages 1.00

**jungle-book-031** (multi-hop, -0.83): Which sea creature finally led Kotick to the safe island, and how does it talk?

- en: "The passages do not say which creature led Kotick to a safe island; they only show Sea Vitch telling Kotick to ask Sea Cow, and Sea Cow communicating by waving its foreflipper in a clumsy telegraphic code because it cannot talk [jungle-book/en/c07/p062, jungle-book/en/c07/p082]." — refused; evidence in the passages 1.00
- ru: "В приведённых отрывках не говорится, что морское существо привело Котика к безопасному острову; сказано лишь, что Котик нашёл Морскую Корову, которая не умеет говорить, так как у неё шесть костей в шее вместо семи, и общается, махая передним ластом вроде неуклюжего телеграфного кода [jungle-book/en/c07/p081, jungle-book/en/c07/p082]." — refused; evidence in the passages 1.00
- sv: "Passagerna nämner inte vem som till slut ledde Kotick till den säkra ön, men de säger att Kotick hittade Sea Cow och att Sea Cow inte kan tala eftersom han bara har sex ben i nacken; i stället gör han en slags klumpig telegrafisk kod genom att vifta sin framflipper upp och ner [jungle-book/en/c07/p081, jungle-book/en/c07/p082]." — grade 1: The answer says the passages don't name who led Kotick to safety, which contradicts the reference that the Sea Cow led him there; it only partly matches by correctly describing the Sea Cow's inability to speak and its flipper signaling.; evidence in the passages 1.00

**jungle-book-009** (fact, -0.67): What was the name of the white seal's mother?

- en: "The passages do not name the white seal's mother; they only mention Matkah, the wife of Sea Catch, without saying she is the white seal's mother [jungle-book/en/c07/p008]." — refused; evidence in the passages 1.00
- sv: "Passagerna nämner inte den vita sälens mor; de handlar om Sea Catch och hans fru Matkah, men säger inget om att hon är den vita sälens mor [jungle-book/en/c07/p008, jungle-book/en/c07/p012]." — refused; evidence in the passages 1.00

**jungle-book-021** (paraphrase, -0.67): What state was the huge old bull seal in after his fights on the beach?

- en: "The passages do not describe a huge old bull seal after his fights; they describe Sea Catch, who was scratched and bleeding in twenty places, with one eye almost out and his sides torn to ribbons [jungle-book/en/c07/p011]." — refused; evidence in the passages 1.00
- ru: "В отрывках говорится только о Си Кэтче, который был исцарапан и кровоточил в двадцати местах, с почти выбитым глазом и разодранными в клочья боками; об «огромном старом котике» в них ничего не сказано [jungle-book/en/c07/p011]." — refused; evidence in the passages 1.00

**jungle-book-026** (aggregation, -0.17): Which snakes did Rikki-tikki fight in the garden and the house?

- ru: "В саду Рикки-Тикки столкнулся с Караитом, пыльным коричневым змейкой, чей укус так же опасен, как у кобры [jungle-book/en/c09/p036]. В доме он сражался с Нагом, которого застрелил большой человек, и позже сообщается, что Нагайна мертва [jungle-book/en/c09/p063, jungle-book/en/c09/p108, jungle-book/en/c09/p109]." — grade 1: The answer correctly identifies Karait, the dusty brown snakeling, in the garden and Nag in the house. However, it omits Nagaina as a fighter (it only mentions her death later) and frames her as something reported, so the reference's three snakes are only partly covered.; evidence in the passages 1.00
- sv: "Rikki-tikki kämpade mot Karait, den dammiga bruna lilla ormen, och mot kobran Nag, som han höll fast tills mannen sköt den [jungle-book/en/c09/p036, jungle-book/en/c09/p063]. Senare berättar han att Nagaina är död [jungle-book/en/c09/p108, jungle-book/en/c09/p109]." — grade 1: The answer names Karait (the dusty brown little snake) and the cobra Nag, which matches part of the reference, but it omits Nagaina as a snake Rikki-tikki fought; it only mentions her death later, so the list is incomplete.; evidence in the passages 1.00

### Largest correctness losses of `deepseek-flash-think` against `deepseek-flash`

None.

## Conclusion

Dev, 30 questions (fixed sample), DeepSeek V4.1 Flash. Only the 4000-token budget (top 20) beat 2000 outside the CI (+0.04), and it answered one unanswerable query; 8000 adds nothing more, 1000 loses nothing. Book order and thinking do not help (thinking triples the output tokens). Without the reranker correctness falls by 0.07 and wrong refusals rise. Oracle passages (only the evidence paragraphs, 320 tokens) are worse than retrieval: without the surrounding text the model refuses answerable questions (0.11). Candidate for test: budget 4000 against 2000.

## Effective configurations

`deepseek-flash`:

```json
{
  "name": "deepseek-flash",
  "description": "RAG answer by DeepSeek V4.1 Flash (OpenRouter), 2000-token context in rank order.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`deepseek-flash-b1000`:

```json
{
  "name": "deepseek-flash-b1000",
  "description": "RAG answer by DeepSeek V4.1 Flash (OpenRouter) with a 1000-token context (top 10 chunks).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 1000,
    "order": "rank"
  }
}
```

`deepseek-flash-b4000`:

```json
{
  "name": "deepseek-flash-b4000",
  "description": "RAG answer by DeepSeek V4.1 Flash (OpenRouter) with a 4000-token context (top 20 chunks).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 20,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 4000,
    "order": "rank"
  }
}
```

`deepseek-flash-b8000`:

```json
{
  "name": "deepseek-flash-b8000",
  "description": "RAG answer by DeepSeek V4.1 Flash (OpenRouter) with a 8000-token context (top 40 chunks).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 40,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 8000,
    "order": "rank"
  }
}
```

`deepseek-flash-book-order`:

```json
{
  "name": "deepseek-flash-book-order",
  "description": "RAG answer by DeepSeek V4.1 Flash (OpenRouter), passages in the order of the book instead of rank.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "book"
  }
}
```

`deepseek-flash-no-rerank`:

```json
{
  "name": "deepseek-flash-no-rerank",
  "description": "RAG answer by DeepSeek V4.1 Flash on dense retrieval without the reranker (the I07 baseline before EXP-06).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`deepseek-flash-oracle`:

```json
{
  "name": "deepseek-flash-oracle",
  "description": "RAG answer by DeepSeek V4.1 Flash on the oracle passages (the chunks that hold the evidence): the ceiling of retrieval.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "oracle",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`deepseek-flash-think`:

```json
{
  "name": "deepseek-flash-think",
  "description": "RAG answer by DeepSeek V4.1 Flash with reasoning (effort medium).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash-think",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

