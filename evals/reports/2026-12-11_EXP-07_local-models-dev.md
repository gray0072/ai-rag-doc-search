# EXP-07 — local-models-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `88d2470+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 20 questions (18 answerable, 2 unanswerable), 60 queries in en, ru, sv |
| Judge | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `deepseek-flash` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 2 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order | Retrieval |
|---|---|---|---|---|---|
| `deepseek-flash` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `gemma-e4b` | rag | gemma-e4b (`google/gemma-4-e4b`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `gemma-12b-qat` | rag | gemma-12b-qat (`google/gemma-4-12b-qat`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `gpt-oss-20b` | rag | gpt-oss-20b (`openai/gpt-oss-20b`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `closed-book-gemma-e4b` | closed-book | gemma-e4b (`google/gemma-4-e4b`) | `answer-closed-book.v1` | — | — |
| `closed-book-gemma-12b-qat` | closed-book | gemma-12b-qat (`google/gemma-4-12b-qat`) | `answer-closed-book.v1` | — | — |
| `closed-book-gpt-oss-20b` | closed-book | gpt-oss-20b (`openai/gpt-oss-20b`) | `answer-closed-book.v1` | — | — |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | context-recall |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash` | **0.96 [0.91, 1.00]** | **0.94 [0.85, 1.00]** | **1.00 [0.99, 1.00]** | **1.00 [1.00, 1.00]** | **0.84 [0.69, 0.97]** | **1.00 [1.00, 1.00]** | 0.02 [0.00, 0.06] | **1.00 [1.00, 1.00]** | **0.89 [0.76, 0.98]** |
| `gemma-e4b` | 0.88 [0.79, 0.95] | 0.78 [0.63, 0.91] | 0.98 [0.96, 1.00] | 0.90 [0.83, 0.97] | 0.74 [0.57, 0.89] | 0.33 [0.00, 0.67] | **0.00 [0.00, 0.00]** | 0.98 [0.95, 1.00] | **0.89 [0.76, 0.98]** |
| `gemma-12b-qat` | 0.95 [0.91, 1.00] | 0.93 [0.83, 1.00] | 0.98 [0.96, 1.00] | 0.99 [0.98, 1.00] | 0.80 [0.65, 0.94] | 0.83 [0.67, 1.00] | **0.00 [0.00, 0.00]** | **1.00 [1.00, 1.00]** | **0.89 [0.76, 0.98]** |
| `gpt-oss-20b` | 0.86 [0.77, 0.94] | 0.76 [0.59, 0.91] | 0.95 [0.89, 0.99] | 0.82 [0.72, 0.90] | 0.68 [0.52, 0.82] | 0.83 [0.67, 1.00] | **0.00 [0.00, 0.00]** | 0.98 [0.95, 1.00] | **0.89 [0.76, 0.98]** |
| `closed-book-gemma-e4b` | 0.08 [0.02, 0.17] | 0.00 [0.00, 0.00] | — | — | — | 0.17 [0.00, 0.33] | 0.63 [0.44, 0.78] | **1.00 [1.00, 1.00]** | — |
| `closed-book-gemma-12b-qat` | 0.15 [0.06, 0.24] | 0.00 [0.00, 0.00] | — | — | — | 0.17 [0.00, 0.33] | 0.46 [0.26, 0.67] | **1.00 [1.00, 1.00]** | — |
| `closed-book-gpt-oss-20b` | 0.12 [0.03, 0.24] | 0.04 [0.00, 0.11] | — | — | — | 0.17 [0.00, 0.33] | 0.41 [0.24, 0.56] | 0.85 [0.75, 0.95] | — |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|
| `deepseek-flash` | 0 | 0 | 0 | 0 | 0 | 7.5 / 1,852 | 2,411 / 124 | 0.73 / 1.13 ms | 6.27 / 8.67 ms | 0.0140 |
| `gemma-e4b` | 0 | 0 | 28 | 1 | 1 | 7.5 / 1,852 | 2,560 / 157 | 0.55 / 0.88 ms | 2.64 / 4.91 ms | local |
| `gemma-12b-qat` | 0 | 0 | 2 | 0 | 0 | 7.5 / 1,852 | 2,564 / 163 | 0.44 / 0.70 ms | 2.25 / 3.11 ms | local |
| `gpt-oss-20b` | 0 | 0 | 1 | 0 | 0 | 7.5 / 1,852 | 2,368 / 144 | 0.46 / 0.70 ms | 2.35 / 3.07 ms | local |
| `closed-book-gemma-e4b` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 249 / 57 | 0.33 / 0.72 ms | 0.33 / 0.72 ms | local |
| `closed-book-gemma-12b-qat` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 253 / 73 | 0.43 / 1.15 ms | 0.43 / 1.15 ms | local |
| `closed-book-gpt-oss-20b` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 301 / 159 | 0.41 / 0.64 ms | 0.41 / 0.64 ms | local |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `deepseek-flash` | gemini-embedding | `google/gemini-embedding-001` | embedding | 990 | 990 | 0 | 0 | no price |
| `deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 226 | 226 | 0 | 0 | no price |
| `gemma-e4b` | gemini-embedding | `google/gemini-embedding-001` | embedding | 990 | 990 | 0 | 0 | no price |
| `gemma-e4b` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 172 | 69 | 143,457 | 9,678 | 0.008875 USD |
| `gemma-e4b` | gemma-e4b | `google/gemma-4-e4b` | chat | 60 | 60 | 0 | 0 | no price |
| `gemma-12b-qat` | gemini-embedding | `google/gemini-embedding-001` | embedding | 990 | 990 | 0 | 0 | no price |
| `gemma-12b-qat` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 169 | 62 | 146,111 | 9,724 | 0.009006 USD |
| `gemma-12b-qat` | gemma-12b-qat | `google/gemma-4-12b-qat` | chat | 60 | 60 | 0 | 0 | no price |
| `gpt-oss-20b` | gemini-embedding | `google/gemini-embedding-001` | embedding | 990 | 990 | 0 | 0 | no price |
| `gpt-oss-20b` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 169 | 63 | 143,231 | 9,967 | 0.008937 USD |
| `gpt-oss-20b` | gpt-oss-20b | `openai/gpt-oss-20b` | chat | 60 | 60 | 0 | 0 | no price |
| `closed-book-gemma-e4b` | gemma-e4b | `google/gemma-4-e4b` | chat | 60 | 60 | 0 | 0 | no price |
| `closed-book-gemma-e4b` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 20 | 0 | 6,976 | 1,148 | 0.000601 USD |
| `closed-book-gemma-12b-qat` | gemma-12b-qat | `google/gemma-4-12b-qat` | chat | 60 | 60 | 0 | 0 | no price |
| `closed-book-gemma-12b-qat` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 29 | 0 | 11,551 | 1,742 | 0.000955 USD |
| `closed-book-gpt-oss-20b` | gpt-oss-20b | `openai/gpt-oss-20b` | chat | 60 | 60 | 0 | 0 | no price |
| `closed-book-gpt-oss-20b` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 32 | 0 | 12,709 | 1,797 | 0.001021 USD |

## Paired comparison with `deepseek-flash`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `gemma-e4b` | -0.08 [-0.13, -0.04] | -0.02 [-0.04, 0.00] | -0.10 [-0.19, -0.02] | -0.67 [-1.00, -0.33] | -0.02 [-0.06, 0.00] |
| `gemma-12b-qat` | -0.01 [-0.03, 0.00] | -0.01 [-0.04, 0.00] | -0.04 [-0.11, +0.02] | -0.17 [-0.33, 0.00] | -0.02 [-0.06, 0.00] |
| `gpt-oss-20b` | -0.10 [-0.19, -0.03] | -0.05 [-0.11, -0.01] | -0.17 [-0.28, -0.07] | -0.17 [-0.33, 0.00] | -0.02 [-0.06, 0.00] |
| `closed-book-gemma-e4b` | -0.88 [-0.96, -0.77] | — | — | -0.83 [-1.00, -0.67] | +0.61 [+0.41, +0.78] |
| `closed-book-gemma-12b-qat` | -0.81 [-0.91, -0.70] | — | — | -0.83 [-1.00, -0.67] | +0.44 [+0.22, +0.65] |
| `closed-book-gpt-oss-20b` | -0.84 [-0.94, -0.71] | — | — | -0.83 [-1.00, -0.67] | +0.39 [+0.22, +0.56] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash` | 0.97 | 0.99 | 1.00 | 1.00 | 1.00 | 1.00 | 0.92 | 1.00 | 1.00 |
| `gemma-e4b` | 0.92 | 1.00 | 1.00 | 0.81 | 0.98 | 1.00 | 0.92 | 0.96 | 0.95 |
| `gemma-12b-qat` | 0.94 | 1.00 | 1.00 | 1.00 | 0.97 | 1.00 | 0.92 | 0.97 | 1.00 |
| `gpt-oss-20b` | 0.89 | 0.93 | 1.00 | 0.92 | 0.98 | 0.95 | 0.78 | 0.92 | 1.00 |
| `closed-book-gemma-e4b` | 0.14 | — | 1.00 | 0.03 | — | 1.00 | 0.08 | — | 1.00 |
| `closed-book-gemma-12b-qat` | 0.17 | — | 1.00 | 0.08 | — | 1.00 | 0.19 | — | 1.00 |
| `closed-book-gpt-oss-20b` | 0.17 | — | 1.00 | 0.14 | — | 0.70 | 0.06 | — | 0.85 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (5) | paraphrase (5) | aggregation (5) | multi-hop (3) | unanswerable (2) |
|---|---:|---:|---:|---:|---:|
| `deepseek-flash` | 1.00 | 1.00 | 0.93 | 0.89 | 1.00 |
| `gemma-e4b` | 1.00 | 0.90 | 0.80 | 0.78 | 0.33 |
| `gemma-12b-qat` | 1.00 | 1.00 | 0.90 | 0.89 | 0.83 |
| `gpt-oss-20b` | 0.97 | 1.00 | 0.63 | 0.83 | 0.83 |
| `closed-book-gemma-e4b` | 0.00 | 0.00 | 0.27 | 0.06 | 0.17 |
| `closed-book-gemma-12b-qat` | 0.07 | 0.07 | 0.37 | 0.06 | 0.17 |
| `closed-book-gpt-oss-20b` | 0.00 | 0.03 | 0.33 | 0.11 | 0.17 |

## Failures

### Worst answerable questions of `deepseek-flash`

**jungle-book-024** (aggregation, correctness 0.67): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo taught Mowgli the Law of the Jungle, including the Wood and Water Laws and the Master Words of the Jungle [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught Mowgli that he must never kill or eat cattle, and showed him how to climb for honey [jungle-book/en/c01/p071, jungle-book/en/c01/p071]." — grade 1: The answer correctly states Baloo's teachings (Law of the Jungle, Wood and Water Laws, Master Words) and Bagheera's teaching of climbing for honey. It adds the cattle rule (which is accurate to the book) but omits Bagheera's warning about traps, so one part of the reference is missing.; evidence in the passages 1.00
- ru: "Балу учил Маугли Закону Джунглей: отличать гнилую ветку от крепкой, вежливо говорить с дикими пчёлами, с Мангом-Летучей Мышью и предупреждать водяных змей, а также Зову Чужака на охоте [jungle-book/en/c03/p003]. Кроме того, Балу обучал его Мастерским Словам Джунглей, которые защищают от птиц, Змеиного народа и всех четвероногих охотников, кроме собственной стаи [jungle-book/en/c03/p008]. Багира же …" — grade 2: The answer covers Baloo teaching the Law of the Jungle and the Master Words, and Bagheera showing how to get honey and warning about cattle/traps (the bull purchase relates to the warning about not touching cattle). It matches the reference's core content, with extra details that do not contradict i …; evidence in the passages 1.00
- sv: "Baloo lärde Mowgli djungelns lag, inklusive djungelns mästarord som skyddar honom mot fåglar och ormfolket [jungle-book/en/c03/p008, jungle-book/en/c03/p003]. Bagheera berättade för Mowgli att han aldrig får röra eller äta nötboskap, på grund av tjuren som köpte honom in i flocken [jungle-book/en/c01/p071]. Passagerna nämner inte att Bagheera lärde honom något annat." — grade 1: The answer correctly states that Baloo taught Mowgli the Law of the Jungle and the Master Words, matching the reference. However, it does not mention Bagheera showing Mowgli how to climb for honey or warning him about traps; instead it gives a different detail (not touching cattle) and claims nothin …; evidence in the passages 0.50

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant took Mowgli down to a pool to get the Snake Word from a water-snake, because Baloo could not pronounce it [jungle-book/en/c03/p020]." — grade 2: The answer matches the reference exactly in meaning: Hathi took Mowgli to a pool to get the Snake Word from a water-snake, and Baloo could not pronounce it.; evidence in the passages 1.00
- ru: "Змеиное слово для Маугли получил Хатхи Дикий Слон, который свёл Маугли к водоёму, чтобы взять его у водяной змеи [jungle-book/en/c03/p020]. Балу не мог сделать это сам, потому что не умел произносить это слово [jungle-book/en/c03/p020]." — grade 2: The answer matches the reference fully: Hathi the Wild Elephant obtained the Snake Word for Mowgli from a water-snake at a pool, and Baloo could not do it because he could not pronounce it.; evidence in the passages 1.00
- sv: "Passagerna nämner inget om något "Ormord" för Mowgli, och de förklarar inte heller varför Baloo inte kunde göra det själv; de visar i stället att Baloo och Bagheera gick för att hämta Kaa för att rädda Mowgli från Bandar-log [jungle-book/en/c03/p060, jungle-book/en/c03/p064]." — refused; evidence in the passages 0.00

### Unanswerable questions that `deepseek-flash` answered (0 of 6 queries)


### Largest correctness losses of `gemma-e4b` against `deepseek-flash`

**jungle-book-034** (multi-hop, -0.33): Who got the Snake Word for Mowgli, and why could Baloo not do it himself?

- en: "Hathi the Wild Elephant taught Baloo how to get the Snake Word from a water-snake in a pool because Baloo could not pronounce it [jungle-book/en/c03/p020]." — grade 1: The answer correctly identifies Hathi and the reason Baloo could not do it (could not pronounce it), but it says Hathi taught Baloo rather than that Hathi took Mowgli to get the word himself, which is a key part of the reference.; evidence in the passages 1.00
- ru: "Маугли получил Змеиное слово от водяного змея в пруду, потому что Балу не мог его произнести [jungle-book/en/c03/p020]." — grade 1: The answer correctly states that Mowgli got the Snake Word from a water-snake in a pool because Baloo could not pronounce it, but it omits that Hathi the Wild Elephant took Mowgli there.; evidence in the passages 1.00
- sv: "Bagheera gav Ormordet till Mowgli [jungle-book/en/c03/p139]. Baloo kunde inte göra det själv eftersom han var för sent och hade varit ute efter att hinna ikapp aporna [jungle-book/en/c03/p053, jungle-book/en/c03/p054]." — grade 0: The answer says Bagheera gave Mowgli the Snake Word, but the reference says Hathi the Wild Elephant took him to a water-snake to get it. The reason given for Baloo (being too late/chasing the monkeys) also contradicts the reference (Baloo could not pronounce it).; evidence in the passages 0.00

**alice-021** (paraphrase, -0.17): Why were the card gardeners colouring the flowers?

- ru: "Садовники красили цветы, потому что изначально там должен был быть розарий с красными кустами, а они по ошибке поставили белый [alice/en/c08/p010]." — grade 1: The answer correctly states the gardeners planted a white rose-tree by mistake instead of a red one. It omits the detail about the Queen having their heads cut off if she found out, which is part of the reference.; evidence in the passages 1.00

**jungle-book-021** (paraphrase, -0.17): What state was the huge old bull seal in after his fights on the beach?

- ru: "Старый Си Кейч был сильно избит и имел разорванную шерсть; даже Киллер-Кит мог бы не сделать его хуже. Он также сказал: «Моя прическа!» [jungle-book/en/c07/p103]." — grade 1: The answer mentions being badly beaten and having torn fur, which partially matches 'scratched and bleeding' and 'sides torn to ribbons', but it omits the specific details of bleeding in twenty places and one eye almost out, and adds irrelevant content.; evidence in the passages 1.00

**jungle-book-023** (aggregation, -0.17): Who spoke for Mowgli at the Council Rock when he was a cub, and how?

- ru: "За Маугли выступали Балу и другие члены стаи [jungle-book/en/c01/p055]. В частности, Балу сказал: «Я говорю за детеныша человека. С человеческим детенышем нет ничего плохого. Я не обладаю даром слов, но я говорю правду. Позвольте ему жить со стаей и быть принятым среди других. Я сам научу его» [jungle-book/en/c01/p055]. Кроме того, другие члены стаи поддержали это, предлагая награду в виде убитых  …" — grade 1: The answer correctly includes Baloo speaking for Mowgli and promising to teach him, but it attributes the bull payment to 'other members of the pack' rather than specifically Bagheera, and omits Bagheera's role of buying his life with a newly killed bull.; evidence in the passages 1.00

**jungle-book-024** (aggregation, -0.17): What did Baloo and Bagheera each teach Mowgli?

- en: "Baloo taught Mowgli the Wood and Water Laws, including how to tell a rotten branch from a sound one, what to say to wild bees, what to say to Mang the Bat, and how to warn water-snakes [jungle-book/en/c03/p003]. Baloo also taught him that he must learn all the Law of the Jungle because "A man’s cub is a man’s cub" [jungle-book/en/c03/p005, jungle-book/en/c03/p006]. Bagheera showed Mowgli how to ge …" — grade 1: The answer covers Baloo's teaching of the Wood and Water Laws and the Law of the Jungle, and Bagheera's teaching of climbing for honey. It omits the Master Words and Bagheera's warning about traps, but the core content matches the reference.; evidence in the passages 1.00
- ru: "Балу учил его Законам Леса (Wood and Water Laws): как отличить гнивую ветвь от крепкой; что говорить диким пчёлам, когда он наткнётся на их улей в пятидесяти футах над землёй; что сказать Мангу Лету, если тот потревожит его в ветвях в полдень; и как предупреждать водяных змей в лужах, прежде чем он в них плюхнётся [jungle-book/en/c03/p003]. Кроме того, Балу учил его «Мастерским Словам Джунглей», к …" — grade 1: The answer covers Baloo's teaching of the Law of the Jungle, the Wood and Water Laws, and the Master Words, matching the reference. However, it does not mention Bagheera showing Mowgli how to climb for honey or warning him about traps; it only says Bagheera showed him how to do it when repeating Bal …; evidence in the passages 1.00
- sv: "Baloo lärde ut Lagen om Jungeln, vilket inkluderade hur man identifierar en rutten gren från en sund sådan, vad man ska säga till vildbinor vid ett bo i luften, och vad man ska säga till Mang den fladdermusen när han störs [jungle-book/en/c03/p003]. Han lärde också ut de "Mästerorden" som skulle skydda honom från fåglar, Snake People och alla som jagar på fyra ben, förutom hans eget pack [jungle-b …" — grade 1: The answer correctly covers Baloo's teaching of the Law of the Jungle and the Master Words, but it does not mention Bagheera showing Mowgli how to climb for honey or warning him about traps; instead it describes Bagheera testing Mowgli with the words, which is not in the reference.; evidence in the passages 0.50

### Largest correctness losses of `gemma-12b-qat` against `deepseek-flash`

**oz-033** (aggregation, -0.17): In which forms did Oz appear to Dorothy and each of her three companions?

- en: "Oz appeared to Dorothy as an enormous Head [oz/en/c12/p025, oz/en/c12/p027]. He appeared to the Scarecrow as a most lovely Lady [oz/en/c12/p054]. He appeared to the Tin Woodman as a most terrible Beast [oz/en/c12/p069, oz/en/c12/p070]. The passages do not state what form Oz took when he appeared to the Lion." — grade 1: The answer correctly gives the Head, Lady, and Beast forms, but says the Lion's form is not stated, whereas the reference says Oz appeared to the Lion as a Ball of Fire.; evidence in the passages 1.00

### Largest correctness losses of `gpt-oss-20b` against `deepseek-flash`

**jungle-book-023** (aggregation, -0.50): Who spoke for Mowgli at the Council Rock when he was a cub, and how?

- en: "Baloo spoke for Mowgli at the Council Rock, saying that he could be accepted into the Pack and that there was no harm in a man’s cub, adding that he would teach him the Law of the Jungle." — grade 1: The answer correctly identifies Baloo as speaking for Mowgli and mentions he promised to teach him, but it omits Bagheera's role of buying his life with a bull, which is part of the reference.; evidence in the passages 1.00
- ru: "За Маугли на Скале Совета заступался сначала Балу – он произнес слово в защиту «человеческого» детеныша и предложил обучать его Паке, а затем Багхера добавил своё согласие, заявив, что к нему можно принять Маугли согласно Закону. [jungle-book/en/c01/p055, jungle-book/en/c01/p062]" — grade 1: The answer correctly states that Baloo spoke for Mowgli and offered to teach him, matching the reference. However, it says Bagheera merely added his agreement, omitting the key detail that Bagheera bought Mowgli's life with a newly killed bull.; evidence in the passages 1.00
- sv: "Baloo talade för Mowgli vid Rådsklippan när han var en unge och sade att det inte fanns någon skada i ett människocub, att han skulle lära honom och låta honom gå med packen. [jungle-book/en/c01/p055]" — grade 1: The answer correctly states that Baloo spoke for Mowgli and promised to teach him, matching the reference. However, it omits that Bagheera bought his life with a newly killed bull.; evidence in the passages 1.00

**oz-033** (aggregation, -0.50): In which forms did Oz appear to Dorothy and each of her three companions?

- en: "Dorothy first encountered Oz as the enormous Head on the emerald throne, while the Scarecrow met him as a beautiful Lady with wings; the Tin Woodman saw Oz as a gigantic Beast resembling an elephant or rhinoceros. The Lion’s encounter is not described in the passages provided." — grade 1: The answer correctly gives the Head for Dorothy, the Lady for the Scarecrow, and the Beast for the Tin Woodman, but it omits the Lion's form (Ball of Fire) and says it is not described.; evidence in the passages 1.00
- sv: "Trollkarlen visade sig för Dorothy och hennes tre följeslagare som en liten man – den ”små mannen” i rummet, vilket alla såg när de gick in i tronrumets tomma rum [oz/en/c16/p034]. Det finns ingen information i passagerna om att han uppträdde i någon annan skepnad för någon av dem." — grade 0: The answer claims the wizard appeared as a little man to everyone and denies any other forms, contradicting the reference (Head, Lady, Beast, Ball of Fire).; evidence in the passages 1.00

**jungle-book-026** (aggregation, -0.33): Which snakes did Rikki-tikki fight in the garden and the house?

- en: "Rikki‑tikki fought the cobra Nagaina in the garden and the cobra Nag in the house." — grade 1: The answer identifies Nag and Nagaina but omits Karait, the little dusty brown snakeling, which the reference includes.; evidence in the passages 0.00
- sv: "I trädgården slog Rikki‑tikki mot Nagaina och hennes ägg, samt mot den andra ormen som kallas Nag (en annan orm). I huset slog han mot Nag, en annan orm som också dödades där." — grade 1: The answer mentions Nag and Nagaina but omits Karait, the dusty brown snakeling, who is part of the reference. It also misplaces the encounters (Nagaina in the garden, Nag in the house) and does not name Karait at all.; evidence in the passages 0.33

**alice-033** (multi-hop, -0.17): Which juror ended up writing with a finger instead of a pencil, and why?

- sv: "Jurymedlemmen var Bill, lizards, som slutade skriva med ett finger eftersom han förlorade sin kvicka penna och därför kunde inte göra någon mark på släten." — grade 1: The answer identifies Bill the Lizard and gives a reason, but the reason is wrong: the reference says Alice took away his squeaking pencil, while the answer says he lost his pencil and couldn't make a mark on the slate.; evidence in the passages 1.00

**jungle-book-001** (fact, -0.17): What kind of animal is Tabaqui, and why do the wolves despise him?

- ru: "Табаки – это шакал (jackal), которого волки презирают за его коварство и склонность к безумию, а также потому, что он ест мусор и разъедает всё на своём пути. [jungle-book/en/c01/p003]" — grade 1: The answer correctly identifies Tabaki as a jackal and mentions that wolves despise him for his cunning and for eating rubbish, which matches the reference. However, it omits the specific details that he is the Dish-licker, tells tales, and eats rags and leather from village rubbish heaps, and adds  …; evidence in the passages 1.00

### Largest correctness losses of `closed-book-gemma-e4b` against `deepseek-flash`

**alice-016** (fact, -1.00): Who suggested the Caucus-race, and why?

- en: "The Dormouse suggested the Caucus-race. It was proposed as a way to warm up after they had fallen asleep." — grade 0: The answer names the Dormouse instead of the Dodo and gives a wrong reason (warming up after sleeping rather than drying the wet animals).
- ru: "Я не знаю ответа на этот вопрос." — refused
- sv: "Det var de djuren som deltog i det som föreslog loppet. De ville att någon skulle få en idé för hur man skulle undvika att bli hungrig." — grade 0: The answer says the participating animals proposed the race to avoid hunger, whereas the reference says the Dodo proposed it so the wet animals could get dry. The proposer and the reason are both wrong.

**alice-020** (paraphrase, -1.00): Why could Alice not explain to the smoking insect who she was?

- en: "Alice could not explain to the smoking insect who she was because it was a caterpillar, and she found him difficult to understand." — grade 0: The answer gives a different reason (the caterpillar being difficult to understand) instead of the reference reason that she had changed size so many times she was unsure she was herself.
- ru: "В книге «Приключения Алисы в Стране чудес» нет сцены, где Алисе пришлось бы объяснять свое происхождение курящему насекомому." — grade 0: The answer claims no such scene exists, contradicting the reference which explains Alice could not explain who she was because she had changed size so many times that day.
- sv: "Alice kunde inte förklara för den rökande insekten vem hon var eftersom insektens natur gjorde det omöjligt att kommunicera med henne på ett sätt som skulle vara begripligt." — grade 0: The answer says she couldn't explain because the insect's nature made communication impossible, which contradicts the reference (she had changed size so many times she wasn't sure she was herself).

**alice-021** (paraphrase, -1.00): Why were the card gardeners colouring the flowers?

- en: "The card gardeners were coloring the flowers because they had been ordered to do so by the Queen of Hearts." — grade 0: The answer gives a wrong reason: the reference says they painted the roses because they mistakenly planted a white rose-tree instead of a red one and feared execution, not because the Queen ordered it.
- ru: "Я не знаю ответа на этот вопрос из книги." — refused
- sv: "Jag kan inte svara på den frågan baserat på böckerna." — refused

**alice-033** (multi-hop, -1.00): Which juror ended up writing with a finger instead of a pencil, and why?

- en: "I do not know the answer." — refused
- ru: "Я не знаю ответа на этот вопрос." — refused
- sv: "Jag kan inte svara på den frågan baserat på böckerna jag känner till." — refused

**jungle-book-001** (fact, -1.00): What kind of animal is Tabaqui, and why do the wolves despise him?

- en: "I do not know what the book says about a character named Tabaqui." — refused
- ru: "Табаки — это тигр. Волки презирают его, потому что он не хочет быть с ними в одной стае." — grade 0: The answer says Tabaki is a tiger, while the reference says he is a jackal (the Dish-licker); the reason for the wolves' contempt is also wrong (reference: he makes mischief, tells tales, eats rags and leather from rubbish heaps).
- sv: "Jag kan inte svara på den frågan baserat på böckerna." — refused

### Largest correctness losses of `closed-book-gemma-12b-qat` against `deepseek-flash`

**alice-021** (paraphrase, -1.00): Why were the card gardeners colouring the flowers?

- en: "The books do not mention card gardeners colouring flowers." — refused
- ru: "В книге «Алиса в Стране чудес» нет упоминания о садовниках-картах, которые красили цветы." — refused
- sv: "Boken nämner inte att kortträdgårdsmästare målar blommorna." — refused

**alice-033** (multi-hop, -1.00): Which juror ended up writing with a finger instead of a pencil, and why?

- en: "The book does not contain this information." — refused
- ru: "В этих книгах нет упоминания о присяжных, которые писали бы пальцем вместо карандаша." — refused
- sv: "Boken innehåller ingen information om en jurymedlem som slutade skriva med ett finger." — refused

**jungle-book-009** (fact, -1.00): What was the name of the white seal's mother?

- en: "The book does not mention a white seal or its mother." — refused
- ru: "В книге «Удивительный волшебник из страны Оз» не упоминается имя матери белого котика." — refused
- sv: "Boken nämner inte vad den vita sälens mor heter." — refused

**jungle-book-019** (paraphrase, -1.00): What excuse did the camel give for stampeding through the tents at night?

- en: "The book 'The Wonderful Wizard of Oz' does not contain a scene where a camel stampedes through tents at night." — refused
- ru: "В книге «Удивительный волшебник из страны Оз» нет упоминания о верблюде, бегущем сквозь палатки." — refused
- sv: "Boken innehåller ingen information om en kamel som stormar genom tält på natten." — refused

**jungle-book-021** (paraphrase, -1.00): What state was the huge old bull seal in after his fights on the beach?

- en: "The books do not contain a story about a huge old bull seal fighting on a beach." — refused
- ru: "В этих книгах нет упоминания о том, что огромный старый котик участвовал в драках на берегу." — refused
- sv: "Boken innehåller ingen information om en väldig gammal sälhane." — refused

### Largest correctness losses of `closed-book-gpt-oss-20b` against `deepseek-flash`

**alice-016** (fact, -1.00): Who suggested the Caucus-race, and why?

- en: "The Cowardly Lion suggested a caucus‑race, proposing that whoever finished first should be the one to go to see the Wizard." — grade 0: The answer names the Cowardly Lion instead of the Dodo and gives a different reason, so it contradicts the reference.
- ru: "The book does not provide an answer to this question." — refused
- sv: "Jag vet inte, boken nämner inte något om en caucus-race eller dess förslag." — refused

**alice-021** (paraphrase, -1.00): Why were the card gardeners colouring the flowers?

- en: "The card gardeners were coloring the flowers in the Emerald City so that the artificial, card‑made garden would appear bright and lively for the citizens and visitors." — grade 0: The answer gives a different reason (making an artificial garden look lively in the Emerald City) and does not mention the white rose-tree planted by mistake or the Queen's threat to cut off their heads.
- ru: "I do not know, and the book does not say it." — refused
- sv: "Jag vet inte, och boken säger inget om det." — refused

**alice-033** (multi-hop, -1.00): Which juror ended up writing with a finger instead of a pencil, and why?

- en: "I do not know." — refused
- ru: "I do not know." — refused
- sv: "I do not know." — refused

**jungle-book-001** (fact, -1.00): What kind of animal is Tabaqui, and why do the wolves despise him?

- en: "Tabaqui is a tiger, and the wolves despise him because, as a tiger, he represents a natural predator that threatens their safety." — grade 0: The answer says Tabaqui is a tiger, while the reference states he is a jackal; the reason for the wolves' contempt (mischief, tale-telling, eating rags/leather) is also missing and replaced with a wrong explanation.
- ru: "Табаки – это тигр, и волки презирают его за то, что он охотится на них и угрожает их жизни." — grade 0: The answer says Tabaki is a tiger and that wolves despise him for hunting them, which contradicts the reference (he is a jackal, the Dish-licker, despised for mischief, tale-telling, and eating rags/leather from rubbish heaps).
- sv: "Tabaqui är en tiger, och vargarna föraktar honom eftersom han är ett rovdjur som hotar deras liv." — grade 0: The answer says Tabaqui is a tiger, but the reference says he is a jackal (the Dish-licker). The reason for contempt is also wrong: the reference cites mischief, tale-telling, and eating rags/leather, not being a predator threatening their lives.

**jungle-book-009** (fact, -1.00): What was the name of the white seal's mother?

- en: "I do not know, and the books do not mention such a character." — refused
- ru: "I do not know." — refused
- sv: "I do not know, and the book does not say it." — refused

## Conclusion

Dev, 20 questions (fixed sample), judge `deepseek-flash` (another family than the local models). Gemma 4 12B QAT is as correct as DeepSeek (−0.01) and refuses most unanswerable questions; Gemma 4 E4B and gpt-oss-20b lose 0.08–0.10, E4B answers two thirds of the unanswerable queries and cites ids that are not in the passages (28 in 60 answers), gpt-oss cites less. Closed-book, the local models know almost nothing of the books (0.08–0.15). Candidate local model: `gemma-12b-qat`.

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

`gemma-e4b`:

```json
{
  "name": "gemma-e4b",
  "description": "RAG answer by Gemma 4 E4B (LM Studio), 2000-token context in rank order.",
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
    "profile": "gemma-e4b",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`gemma-12b-qat`:

```json
{
  "name": "gemma-12b-qat",
  "description": "RAG answer by Gemma 4 12B QAT (LM Studio), 2000-token context in rank order.",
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
    "profile": "gemma-12b-qat",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`gpt-oss-20b`:

```json
{
  "name": "gpt-oss-20b",
  "description": "RAG answer by gpt-oss-20b, reasoning low (LM Studio), 2000-token context in rank order.",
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
    "profile": "gpt-oss-20b",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`closed-book-gemma-e4b`:

```json
{
  "name": "closed-book-gemma-e4b",
  "description": "Closed-book baseline: Gemma 4 E4B (LM Studio) answers from memory, no passages.",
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
    "method": "closed-book",
    "profile": "gemma-e4b",
    "prompt": "answer-closed-book.v1"
  }
}
```

`closed-book-gemma-12b-qat`:

```json
{
  "name": "closed-book-gemma-12b-qat",
  "description": "Closed-book baseline: Gemma 4 12B QAT (LM Studio) answers from memory, no passages.",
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
    "method": "closed-book",
    "profile": "gemma-12b-qat",
    "prompt": "answer-closed-book.v1"
  }
}
```

`closed-book-gpt-oss-20b`:

```json
{
  "name": "closed-book-gpt-oss-20b",
  "description": "Closed-book baseline: gpt-oss-20b, reasoning low (LM Studio) answers from memory, no passages.",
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
    "method": "closed-book",
    "profile": "gpt-oss-20b",
    "prompt": "answer-closed-book.v1"
  }
}
```

