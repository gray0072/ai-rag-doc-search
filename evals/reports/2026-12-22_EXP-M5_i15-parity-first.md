# EXP-M5 — i15-parity-first

| | |
|---|---|
| Date | 2026-12-22 |
| Commit | `8d83d58+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions (55 answerable, 6 unanswerable), 183 queries in en, ru, sv |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `recommended` |
| API | `recommended@api`: `POST http://127.0.0.1:5190/api/ask` (JSON, method `agent`, the golden language, no book filter); the service reported configuration `recommended` (`evals/configs/recommended.json`), chunking `paragraph-pack-256-o1`, embedding `gemini-embedding`, answer profile `deepseek-flash`, prompt `agent.v2`. The service's AI calls are not in the usage table; its context, tool calls and tokens are rebuilt from the response |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 4 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context), steps (agent) | Retrieval |
|---|---|---|---|---|---|
| `recommended` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v2` | ≤ 6 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `recommended@api` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v2` | ≤ 6 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | names | context-recall | context-full |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `recommended` | **0.97 [0.94, 0.99]** | **0.95 [0.88, 0.99]** | **0.98 [0.97, 1.00]** | **0.97 [0.95, 0.99]** | **0.91 [0.85, 0.97]** | **0.94 [0.83, 1.00]** | **0.01 [0.00, 0.03]** | **0.99 [0.98, 1.00]** | **0.88 [0.79, 0.95]** | **0.95 [0.91, 0.99]** | **0.92 [0.84, 0.98]** |
| `recommended@api` | **0.97 [0.94, 0.99]** | **0.95 [0.88, 0.99]** | **0.98 [0.97, 1.00]** | **0.97 [0.95, 0.99]** | **0.91 [0.85, 0.97]** | **0.94 [0.83, 1.00]** | **0.01 [0.00, 0.03]** | **0.99 [0.98, 1.00]** | **0.88 [0.79, 0.95]** | **0.95 [0.91, 0.99]** | **0.92 [0.84, 0.98]** |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side; for an agent all passages its tools showed), `context-full` all evidence spans in the passages. Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `recommended` | 0 | 1 | 0 | 0 | 0 | 12.9 / 3,128 | 7,334 / 251 | 4.65 / 3514 ms | 32 / 5520 ms | 0.0390 | 0.0307 (43%) |
| `recommended@api` | 0 | 1 | 0 | 0 | 0 | 12.9 / 3,130 | 7,336 / 251 | 3.80 / 11 ms | 32 / 126 ms | 0.0390 | 0.0306 (44%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `recommended` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,299 | 1,176 | 814 | 0 | 0.000122 USD |
| `recommended` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 793 | 470 | 1,239,251 | 24,815 | 0.048901 USD |
| `recommended` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 327 | 219 | 312,919 | 14,097 | 0.03834 USD |
| `recommended@api` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 327 | 320 | 30,328 | 1,019 | 0.003542 USD |

## Paired comparison with `recommended`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `recommended@api` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |

## API parity: `recommended@api` against `recommended`

| Queries | Same answer text | Same citations | Same context (passage ids and texts) | Same tool calls | Same metrics | Differ |
|---:|---:|---:|---:|---:|---:|---:|
| 183 | 179 | 180 | 177 | 177 | 182 | 6 |

Citations: the valid and the hallucinated ids, in order. Context: the passages in prompt order and the hash of the passage block the model read. Tool calls: tool, arguments, new passages and error of every call of an agent. Metrics: every metric of the query, judge verdicts included.

| Query | Differs in | In memory | API | Problems (API) |
|---|---|---|---|---|
| oz-025/ru | context, tool calls | Дороти боялась, что тётя Эм решит, будто с ней случилось что-то ужасное, и наденет траур, а дядя Генри не сможет себе этого позволить, если урожай в э … | Дороти боялась, что тётя Эм решит, будто с ней случилось что-то ужасное, и наденет траур, а дядя Генри не сможет себе этого позволить, если урожай в э … |  |
| oz-028/en | context, tool calls | The Scarecrow says the only thing in the world he is afraid of is a lighted match [oz/en/c04/p054, oz/en/c04/p056]. | The Scarecrow says the only thing in the world he is afraid of is a lighted match [oz/en/c04/p054, oz/en/c04/p056]. |  |
| oz-055/ru | answer, context, tool calls | В показанных отрывках Злая Волшебница Запада нигде не названа по имени — она везде именуется только «Wicked Witch of the West» [oz/en/c13/p002, oz/en/ … | В показанных отрывках Злая Волшебница Запада нигде не названа по имени — она всегда именуется только «Злой Волшебницей Запада» [oz/en/c13/p002, oz/en/ … |  |
| oz-060/en | answer, citations, context, tool calls | It is in The Wonderful Wizard of Oz: Dorothy's house is carried off by a cyclone and lands in the land of the Munchkins, in the country of the East, w … | It is in The Wonderful Wizard of Oz: Dorothy's house is carried away by a cyclone and lands in the land of the Munchkins, in the country of the East,  … |  |
| oz-060/sv | answer, citations, context, tool calls | Det är i The Wonderful Wizard of Oz (Trollkarlen från Oz): en cyklon lyfter Dorothys hus och bär det många mil i väg [oz/en/c02/p014, oz/en/c02/p015]. … | Det är i The Wonderful Wizard of Oz (Trollkarlen från Oz): en cyklon lyfter Dorothys hus och bär det många mil i väg [oz/en/c02/p015]. Huset sätts ner … |  |
| alice-021/ru | answer, citations, context, tool calls, metrics | Садовники-карты красили белые розы в красный цвет, потому что на этом месте должна была расти красная розовая куст, а они по ошибке посадили белый; ес … | Садовники-карты красили белые розы в красный цвет, потому что на этом месте должна была расти красная розовая куст, а они по ошибке посадили белый; ес … |  |

## Per language

| Run | en correctness | en faithfulness | en language | en names | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `recommended` | 0.98 | 1.00 | 1.00 | 0.82 | 0.95 | 0.98 | 1.00 | 0.91 | 0.96 | 0.97 | 0.98 | 0.90 |
| `recommended@api` | 0.98 | 1.00 | 1.00 | 0.82 | 0.95 | 0.98 | 1.00 | 0.91 | 0.96 | 0.97 | 0.98 | 0.90 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (20) | paraphrase (10) | aggregation (10) | multi-hop (6) | unanswerable (6) | detail (6) | cross-book (3) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `recommended` | 0.98 | 1.00 | 0.88 | 0.94 | 0.94 | 1.00 | 1.00 |
| `recommended@api` | 0.98 | 1.00 | 0.88 | 0.94 | 0.94 | 1.00 | 1.00 |

Evidence in the passages per answerable type: `context-full` (every evidence span) / `context-recall`.

| Run | fact | paraphrase | aggregation | multi-hop | detail | cross-book |
|---|---:|---:|---:|---:|---:|---:|
| `recommended` | 0.95 / 0.95 | 1.00 / 1.00 | 0.73 / 0.91 | 0.83 / 0.89 | 1.00 / 1.00 | 1.00 / 1.00 |
| `recommended@api` | 0.95 / 0.95 | 1.00 / 1.00 | 0.73 / 0.91 | 0.83 / 0.89 | 1.00 / 1.00 | 1.00 / 1.00 |

## Agent

| Run | Rounds per query (mean / max) | Searches | Reads | Tool errors | Stopped by the limit | Model calls | Context tokens (median / p95) | Model tokens in / out per query | Model time (median / p95) | Tool time (median / p95) |
|---|---|---:|---:|---:|---:|---:|---|---|---|---|
| `recommended` | 1.27 / 6 | 2.02 | 0.09 | 0 | 4 (2%) | 2.28 | 2,840 / 5,776 | 7,334 / 251 | 4.65 / 3514 ms | 27 / 3084 ms |
| `recommended@api` | 1.27 / 6 | 2.02 | 0.09 | 0 | 4 (2%) | 2.28 | 2,840 / 5,776 | 7,336 / 251 | 3.80 / 11 ms | 24 / 78 ms |

Per value a mean over queries. Rounds: model calls that asked for tools (several calls in one round run at the same time). Searches run the configuration's retrieval pipeline (embedding and reranker calls are in the usage table). Model calls: the rounds and the answer call(s).

Rounds / searches / reads per query by type:

| Run | fact | paraphrase | aggregation | multi-hop | unanswerable | detail | cross-book |
|---|---:|---:|---:|---:|---:|---:|---:|
| `recommended` | 1.1 / 1.6 / 0.0 | 1.2 / 1.7 / 0.1 | 1.2 / 2.6 / 0.1 | 1.5 / 2.4 / 0.2 | 2.3 / 3.1 / 0.2 | 1.0 / 1.6 / 0.0 | 1.0 / 1.8 / 0.0 |
| `recommended@api` | 1.1 / 1.6 / 0.0 | 1.2 / 1.7 / 0.1 | 1.2 / 2.6 / 0.1 | 1.5 / 2.4 / 0.2 | 2.3 / 3.1 / 0.2 | 1.0 / 1.6 / 0.0 | 1.0 / 1.8 / 0.0 |

## Failures

### Worst answerable questions of `recommended`

**alice-030** (aggregation, correctness 0.50): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- en: "The Queen first ordered the three gardeners (the cards painting the roses) beheaded — "Off with their heads!" — but Alice hid them in a flower-pot [alice/en/c08/p026, alice/en/c08/p027]. She also screamed "Off with her head!" at Alice herself [alice/en/c08/p018], and later ordered the Cheshire Cat's head cut off [alice/en/c08/p059]. During the croquet game she kept shouting "Off with his head!" or …" — grade 1: The answer correctly identifies the three gardeners, Alice herself, and the Cheshire Cat, matching the reference's core list. It omits the Duchess and the Hatter, which the reference includes, so it is only partly complete, but nothing it says contradicts the reference.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts order beheaded" [alice] +6, 1 search "off with her head" [alice] +4
- ru: "Во время визита Алисы Червонная Королева приказала отрубить головы трём садовникам-картам, которые красили розы: «Off with their heads!» [alice/en/c08/p026]. Позже она также приказала отрубить голову Чеширскому Коту [alice/en/c08/p059]." — grade 1: The answer correctly identifies the three gardeners and the Cheshire Cat, which match part of the reference. It omits Alice, the Duchess, and the Hatter mentioned in the reference, so the answer is only partly complete.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered behead" [alice] +6, 1 search "off with her head" [alice] +4
- sv: "Hjärter dam beordrade halshuggning av de tre trädgårdsmästarna ("Off with their heads!") [alice/en/c08/p026], av Alice själv ("Off with her head!") [alice/en/c08/p018, alice/en/c12/p062], av Cheshirekatten ("Off with his head!") [alice/en/c08/p059] och av hertiginnan, som fick välja mellan att gå eller mista huvudet [alice/en/c09/p032]. Under krocketspelet skrek hon dessutom "Off with his head!" e …" — grade 1: The answer names the three gardeners, Alice, the Cheshire Cat and the Duchess, all matching the reference. It omits the Hatter (mentioned in the reference via the Hatter's story), which makes it incomplete, but nothing contradicts the reference.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered behead" [alice] +6, 1 search "Off with her head Queen of Hearts" [alice] +4

**oz-036** (aggregation, correctness 0.50): What obstacles did the travellers meet on the way south to Glinda? — reference: Fighting trees, a wall around the China Country, a giant spider in a forest, and the Hammer-Heads on a hill.

- en: "On the way south the travellers first had to get through a thick wood whose trees attacked them: the branches seized the Scarecrow and tossed him back, and the Tin Woodman had to chop a branch to free Toto [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p019, oz/en/c20/p022, oz/en/c20/p023]. They then crossed the Dainty China Country, where they had to climb down a heavy ladder and jump from the wall [ …" — grade 1: The answer covers fighting trees, the China Country wall, and the Hammer-Heads on a hill, matching the reference. It omits the giant spider in the forest, so it is only partly complete.; evidence in the passages 0.50; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers going south to see Glinda" [oz] +7, 2 search "ditch across the road jumped over" [oz] +7, 2 search "Kalidahs beasts attacked travelers" [oz] +7, 3 read oz/en/c20/p011 8 +1, 3 read oz/en/c23/p011 10 +1
- ru: "На пути на юг к Глинде путешественники сначала прошли через лес, где деревья нападали на них: ветви схватили и отбросили Страшилу, но Дровосек разрубил ветку и освободил Тото [oz/en/c20/p016, oz/en/c20/p019, oz/en/c20/p022, oz/en/c20/p023]. Затем им преградила путь высокая белая фарфоровая стена, через которую они перебрались по лестнице, сделанной Дровосеком [oz/en/c20/p025, oz/en/c20/p027, oz/en …" — grade 1: The answer covers fighting trees, the porcelain/China Country wall, and the Hammer-Heads on a hill, which match the reference. It omits the giant spider in the forest and adds some extra details (swamp, Flying Monkeys) that do not contradict the reference, but the missing spider makes it only partly …; evidence in the passages 0.75; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers going south to Glinda" [oz] +7, 2 search "Fighting Trees attacked branches" [oz] +7, 2 search "ditch great wall china country" [oz] +8, 2 search "Hammer-Heads hill Winged Monkeys carried over" [oz] +8
- sv: "På vägen söderut mot Glinda mötte resenärerna först en tät skog med slående träd ("Fighting Trees") som grep och kastade tillbaka dem [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p021]. Därefter kom de till en hög porslinsmur som de måste klättra över med en stege [oz/en/c20/p025, oz/en/c20/p027], och sedan genom det ömtåliga Porslinslandet [oz/en/c21/p015, oz/en/c21/p042]. Till sist hindrades de av …" — grade 1: The answer covers fighting trees, the China Country wall, and the Hammer-Heads on a hill, all matching the reference. It omits the giant spider in the forest, so it is only partly complete.; evidence in the passages 0.75; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers could not pass wall of china" [oz] +7, 2 read oz/en/c23/p011 6 +1, 2 read oz/en/c20/p015 4 +1

**jungle-book-009** (fact, correctness 0.67): What was the name of the white seal's mother? — reference: Matkah, the wife of Sea Catch.

- en: "The white seal's mother was named Matkah. [jungle-book/en/c07/p017, jungle-book/en/c07/p020]" — grade 2: The answer correctly names the white seal's mother as Matkah, matching the reference. It omits that she is Sea Catch's wife, but that is extra context rather than a contradiction or a missing core fact.; evidence in the passages 0.00; agent: 1 search "white seal mother name" [jungle-book] +9
- ru: "В показанных отрывках нет белого котика и не названа его мать; упоминается только кошка Алисы Дина (Dinah), но она не названа матерью белого котика [alice/en/c01/p010, alice/en/c02/p022]." — refused; evidence in the passages 0.00; agent: 1 search "white kitten mother name" [alice] +8, 1 search "white cat kitten Dinah" [alice] +4, 2 search "kittens white kitten nurse" [alice] +8, 2 search "Snowdrop Kitty black kitten" [alice] +2, 3 search "Dinah washing her white kitten Snowdrop" [alice] +1, 3 search "nurse was sitting with the kitten" [alice] +2, 4 search "Dinah was washing her white kitten" [alice] +0, 4 search "black kitten Kitty Snowdrop" [alice] +1, 5 search "Alice's sister kitten Dinah washing" [alice] +0, 5 search ""Snowdrop"" [alice] +8, 6 read alice/en/c12/p070 10 +1, 6 search "Dinah washing her kitten before  …
- sv: "Den vita sälen Kotick hette Matkahs barn, och hans mor hette Matkah [jungle-book/en/c07/p017, jungle-book/en/c07/p074]." — grade 2: The answer states that the white seal's mother was named Matkah, which matches the reference. It adds that the seal is Kotick, which is consistent with the story and does not contradict the reference.; evidence in the passages 0.00; agent: 1 search "white seal mother" [jungle-book] +9

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant got the Snake Word for Mowgli: he took Mowgli down to a pool to get it from a water-snake, after Baloo had begged the Master Words from Hathi [jungle-book/en/c03/p020]. Baloo could not do it himself because he could not pronounce the Snake Word [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi the Wild Elephant as the one who got the Snake Word, that he took Mowgli to a pool to get it from a water-snake, and that Baloo could not pronounce it. It adds a harmless detail about Baloo begging the Master Words, which does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Snake Word for Mowgli" +7, 1 search "Baloo could not teach Snake Word" +6
- ru: "Мастер Слова выпросил у Хатхи Дикого Слона Балу, а Хатхи отвёл Маугли к пруду, где Змеиное слово дала ему водяная змея — сам Балу не мог его произнести [jungle-book/en/c03/p020]." — grade 2: The answer says Hathi took Mowgli to a pool where a water-snake gave him the Snake's word, and that Baloo could not pronounce it, matching the reference. It adds a detail that the Master of the Word asked Hathi for Baloo, which is extra and not contradictory, though it slightly muddles who received  …; evidence in the passages 1.00; agent: 1 search "Snake Word for Mowgli" [jungle-book] +7, 1 search "Baloo could not teach Snake Word" [jungle-book] +6, 2 read jungle-book/en/c03/p020 1 +0
- sv: "The passages I found do not show anyone receiving a "death sentence" (Ormordet) for Mowgli, nor do they say why Baloo could not carry it out himself. What they do show is that Baloo spoke for Mowgli at the Pack Council, saying "I speak for the man's cub... I have no gift of words, but I speak the truth" [jungle-book/en/c01/p055], and that Bagheera added a bull to Baloo's word to buy Mowgli's accep …" — refused; evidence in the passages 0.00; agent: 1 search "Mowgli death sentence Bagheera Baloo" [jungle-book] +8, 1 search "Baloo cannot speak for Mowgli at the council" [jungle-book] +6, 2 search "death sentence pronounced on Mowgli" [jungle-book] +6, 2 search "Baloo old and heavy could not go down to the village" [jungle-book] +8, 3 search "white cobra death sentence Mowgli" [jungle-book] +7, 3 search "Bagheera spoke the death sentence because Baloo was too old" [jungle-book] +4, 4 search "Mowgli pronounced the death of the village Letting in the Jungle" [jungle-book] +8, 4 search "Baloo could not go down to the village because h …

**jungle-book-024** (aggregation, correctness 0.83): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo, the Teacher of the Law, taught Mowgli the Law of the Jungle: the Wood and Water Laws, how to speak to bees, bats and water-snakes, the Strangers' Hunting Call, and the Master Words that protect him with birds, snakes and beasts [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught him to climb and showed him how to get honey, and warned him about the hidden trap and that he mu …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle, the Wood and Water Laws, and the Master Words, and that Bagheera taught climbing, honey-getting, and warned about traps. Extra details like speaking to bees and the cattle rule do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5
- ru: "Балу, учитель Закона Джунглей, обучил Маугли Закону Джунглей для всех народов джунглей (кроме Бандар-логов): Лесному и Водному законам, как отличать гнилую ветку от крепкой, как вежливо говорить с дикими пчёлами, что сказать летучей мыши Манг и как предупредить водяных змей, а также Охотничьему кличу чужаков и Мастерским Словам, дающим защиту от птиц, змей и зверей [jungle-book/en/c03/p003, jungle …" — grade 1: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws, and Master Words, matching the reference. However, it says Bagheera told Mowgli never to touch or eat cattle, rather than showing him how to climb for honey and warning about traps, so part of the Bagheera content i …; evidence in the passages 0.50; agent: 1 search "Baloo Bagheera taught Mowgli" [jungle-book] +8, 1 search "Bagheera taught Mowgli laws of the jungle" [jungle-book] +5
- sv: "Baloo lärde Mowgli Lagen för djungeln – skogens och vattnets lagar, hur man talar artigt till vilda bin och vattensnokar, främlingarnas jaktsignal och djungelns mästerord som skyddar honom mot fåglar, ormar och alla fyrfotingar utom hans egen flock [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera visade honom hur han skulle klättra i träden, visade honom en fälla och lärde honom att ha …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle including the Wood and Water laws and Master Words, and that Bagheera taught climbing and showed a trap. It adds extra details about cattle and bees that do not contradict the reference, so it is complete.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5

### Worst answerable questions of `recommended@api`

**alice-030** (aggregation, correctness 0.50): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- en: "The Queen first ordered the three gardeners (the cards painting the roses) beheaded — "Off with their heads!" — but Alice hid them in a flower-pot [alice/en/c08/p026, alice/en/c08/p027]. She also screamed "Off with her head!" at Alice herself [alice/en/c08/p018], and later ordered the Cheshire Cat's head cut off [alice/en/c08/p059]. During the croquet game she kept shouting "Off with his head!" or …" — grade 1: The answer correctly identifies the three gardeners, Alice herself, and the Cheshire Cat, matching the reference's core list. It omits the Duchess and the Hatter, which the reference includes, so it is only partly complete, but nothing it says contradicts the reference.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts order beheaded" [alice] +6, 1 search "off with her head" [alice] +4
- ru: "Во время визита Алисы Червонная Королева приказала отрубить головы трём садовникам-картам, которые красили розы: «Off with their heads!» [alice/en/c08/p026]. Позже она также приказала отрубить голову Чеширскому Коту [alice/en/c08/p059]." — grade 1: The answer correctly identifies the three gardeners and the Cheshire Cat, which match part of the reference. It omits Alice, the Duchess, and the Hatter mentioned in the reference, so the answer is only partly complete.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered behead" [alice] +6, 1 search "off with her head" [alice] +4
- sv: "Hjärter dam beordrade halshuggning av de tre trädgårdsmästarna ("Off with their heads!") [alice/en/c08/p026], av Alice själv ("Off with her head!") [alice/en/c08/p018, alice/en/c12/p062], av Cheshirekatten ("Off with his head!") [alice/en/c08/p059] och av hertiginnan, som fick välja mellan att gå eller mista huvudet [alice/en/c09/p032]. Under krocketspelet skrek hon dessutom "Off with his head!" e …" — grade 1: The answer names the three gardeners, Alice, the Cheshire Cat and the Duchess, all matching the reference. It omits the Hatter (mentioned in the reference via the Hatter's story), which makes it incomplete, but nothing contradicts the reference.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered behead" [alice] +6, 1 search "Off with her head Queen of Hearts" [alice] +4

**oz-036** (aggregation, correctness 0.50): What obstacles did the travellers meet on the way south to Glinda? — reference: Fighting trees, a wall around the China Country, a giant spider in a forest, and the Hammer-Heads on a hill.

- en: "On the way south the travellers first had to get through a thick wood whose trees attacked them: the branches seized the Scarecrow and tossed him back, and the Tin Woodman had to chop a branch to free Toto [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p019, oz/en/c20/p022, oz/en/c20/p023]. They then crossed the Dainty China Country, where they had to climb down a heavy ladder and jump from the wall [ …" — grade 1: The answer covers fighting trees, the China Country wall, and the Hammer-Heads on a hill, matching the reference. It omits the giant spider in the forest, so it is only partly complete.; evidence in the passages 0.50; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers going south to see Glinda" [oz] +7, 2 search "ditch across the road jumped over" [oz] +7, 2 search "Kalidahs beasts attacked travelers" [oz] +7, 3 read oz/en/c20/p011 8 +1, 3 read oz/en/c23/p011 10 +1
- ru: "На пути на юг к Глинде путешественники сначала прошли через лес, где деревья нападали на них: ветви схватили и отбросили Страшилу, но Дровосек разрубил ветку и освободил Тото [oz/en/c20/p016, oz/en/c20/p019, oz/en/c20/p022, oz/en/c20/p023]. Затем им преградила путь высокая белая фарфоровая стена, через которую они перебрались по лестнице, сделанной Дровосеком [oz/en/c20/p025, oz/en/c20/p027, oz/en …" — grade 1: The answer covers fighting trees, the porcelain/China Country wall, and the Hammer-Heads on a hill, which match the reference. It omits the giant spider in the forest and adds some extra details (swamp, Flying Monkeys) that do not contradict the reference, but the missing spider makes it only partly …; evidence in the passages 0.75; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers going south to Glinda" [oz] +7, 2 search "Fighting Trees attacked branches" [oz] +7, 2 search "ditch great wall china country" [oz] +8, 2 search "Hammer-Heads hill Winged Monkeys carried over" [oz] +8
- sv: "På vägen söderut mot Glinda mötte resenärerna först en tät skog med slående träd ("Fighting Trees") som grep och kastade tillbaka dem [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p021]. Därefter kom de till en hög porslinsmur som de måste klättra över med en stege [oz/en/c20/p025, oz/en/c20/p027], och sedan genom det ömtåliga Porslinslandet [oz/en/c21/p015, oz/en/c21/p042]. Till sist hindrades de av …" — grade 1: The answer covers fighting trees, the China Country wall, and the Hammer-Heads on a hill, all matching the reference. It omits the giant spider in the forest, so it is only partly complete.; evidence in the passages 0.75; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers could not pass wall of china" [oz] +7, 2 read oz/en/c23/p011 6 +1, 2 read oz/en/c20/p015 4 +1

**jungle-book-009** (fact, correctness 0.67): What was the name of the white seal's mother? — reference: Matkah, the wife of Sea Catch.

- en: "The white seal's mother was named Matkah. [jungle-book/en/c07/p017, jungle-book/en/c07/p020]" — grade 2: The answer correctly names the white seal's mother as Matkah, matching the reference. It omits that she is Sea Catch's wife, but that is extra context rather than a contradiction or a missing core fact.; evidence in the passages 0.00; agent: 1 search "white seal mother name" [jungle-book] +9
- ru: "В показанных отрывках нет белого котика и не названа его мать; упоминается только кошка Алисы Дина (Dinah), но она не названа матерью белого котика [alice/en/c01/p010, alice/en/c02/p022]." — refused; evidence in the passages 0.00; agent: 1 search "white kitten mother name" [alice] +8, 1 search "white cat kitten Dinah" [alice] +4, 2 search "kittens white kitten nurse" [alice] +8, 2 search "Snowdrop Kitty black kitten" [alice] +2, 3 search "Dinah washing her white kitten Snowdrop" [alice] +1, 3 search "nurse was sitting with the kitten" [alice] +2, 4 search "Dinah was washing her white kitten" [alice] +0, 4 search "black kitten Kitty Snowdrop" [alice] +1, 5 search "Alice's sister kitten Dinah washing" [alice] +0, 5 search ""Snowdrop"" [alice] +8, 6 read alice/en/c12/p070 10 +1, 6 search "Dinah washing her kitten before  …
- sv: "Den vita sälen Kotick hette Matkahs barn, och hans mor hette Matkah [jungle-book/en/c07/p017, jungle-book/en/c07/p074]." — grade 2: The answer states that the white seal's mother was named Matkah, which matches the reference. It adds that the seal is Kotick, which is consistent with the story and does not contradict the reference.; evidence in the passages 0.00; agent: 1 search "white seal mother" [jungle-book] +9

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant got the Snake Word for Mowgli: he took Mowgli down to a pool to get it from a water-snake, after Baloo had begged the Master Words from Hathi [jungle-book/en/c03/p020]. Baloo could not do it himself because he could not pronounce the Snake Word [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi the Wild Elephant as the one who got the Snake Word, that he took Mowgli to a pool to get it from a water-snake, and that Baloo could not pronounce it. It adds a harmless detail about Baloo begging the Master Words, which does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Snake Word for Mowgli" +7, 1 search "Baloo could not teach Snake Word" +6
- ru: "Мастер Слова выпросил у Хатхи Дикого Слона Балу, а Хатхи отвёл Маугли к пруду, где Змеиное слово дала ему водяная змея — сам Балу не мог его произнести [jungle-book/en/c03/p020]." — grade 2: The answer says Hathi took Mowgli to a pool where a water-snake gave him the Snake's word, and that Baloo could not pronounce it, matching the reference. It adds a detail that the Master of the Word asked Hathi for Baloo, which is extra and not contradictory, though it slightly muddles who received  …; evidence in the passages 1.00; agent: 1 search "Snake Word for Mowgli" [jungle-book] +7, 1 search "Baloo could not teach Snake Word" [jungle-book] +6, 2 read jungle-book/en/c03/p020 1 +0
- sv: "The passages I found do not show anyone receiving a "death sentence" (Ormordet) for Mowgli, nor do they say why Baloo could not carry it out himself. What they do show is that Baloo spoke for Mowgli at the Pack Council, saying "I speak for the man's cub... I have no gift of words, but I speak the truth" [jungle-book/en/c01/p055], and that Bagheera added a bull to Baloo's word to buy Mowgli's accep …" — refused; evidence in the passages 0.00; agent: 1 search "Mowgli death sentence Bagheera Baloo" [jungle-book] +8, 1 search "Baloo cannot speak for Mowgli at the council" [jungle-book] +6, 2 search "death sentence pronounced on Mowgli" [jungle-book] +6, 2 search "Baloo old and heavy could not go down to the village" [jungle-book] +8, 3 search "white cobra death sentence Mowgli" [jungle-book] +7, 3 search "Bagheera spoke the death sentence because Baloo was too old" [jungle-book] +4, 4 search "Mowgli pronounced the death of the village Letting in the Jungle" [jungle-book] +8, 4 search "Baloo could not go down to the village because h …

**jungle-book-024** (aggregation, correctness 0.83): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo, the Teacher of the Law, taught Mowgli the Law of the Jungle: the Wood and Water Laws, how to speak to bees, bats and water-snakes, the Strangers' Hunting Call, and the Master Words that protect him with birds, snakes and beasts [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught him to climb and showed him how to get honey, and warned him about the hidden trap and that he mu …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle, the Wood and Water Laws, and the Master Words, and that Bagheera taught climbing, honey-getting, and warned about traps. Extra details like speaking to bees and the cattle rule do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5
- ru: "Балу, учитель Закона Джунглей, обучил Маугли Закону Джунглей для всех народов джунглей (кроме Бандар-логов): Лесному и Водному законам, как отличать гнилую ветку от крепкой, как вежливо говорить с дикими пчёлами, что сказать летучей мыши Манг и как предупредить водяных змей, а также Охотничьему кличу чужаков и Мастерским Словам, дающим защиту от птиц, змей и зверей [jungle-book/en/c03/p003, jungle …" — grade 1: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws, and Master Words, matching the reference. However, it says Bagheera told Mowgli never to touch or eat cattle, rather than showing him how to climb for honey and warning about traps, so part of the Bagheera content i …; evidence in the passages 0.50; agent: 1 search "Baloo Bagheera taught Mowgli" [jungle-book] +8, 1 search "Bagheera taught Mowgli laws of the jungle" [jungle-book] +5
- sv: "Baloo lärde Mowgli Lagen för djungeln – skogens och vattnets lagar, hur man talar artigt till vilda bin och vattensnokar, främlingarnas jaktsignal och djungelns mästerord som skyddar honom mot fåglar, ormar och alla fyrfotingar utom hans egen flock [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera visade honom hur han skulle klättra i träden, visade honom en fälla och lärde honom att ha …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle including the Wood and Water laws and Master Words, and that Bagheera taught climbing and showed a trap. It adds extra details about cattle and bees that do not contradict the reference, so it is complete.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5

### Unanswerable questions that `recommended` answered (1 of 18 queries)

- jungle-book-040/en (What was the name of Teddy's father in “Rikki-Tikki-Tavi”?): The passages never give Teddy's father a name; he is only called "the big man" and "Teddy's father" [jungle-book/en/c09/p008, jungle-book/en/c09/p010].

### Largest correctness losses of `recommended@api` against `recommended`

None.

## Conclusion

First run of the answer parity (I15 step 6). 177 of 183 queries identical; 6 differ (oz-025/ru, oz-028/en, oz-055/ru, oz-060/en, oz-060/sv, alice-021/ru), all in a search result of the agent and then in its context and sometimes its answer. Each of these searches has a text that another language variant of the same question searched in the same in-memory run at the same time (`eval answers` runs 4 queries at once, and the en/ru/sv variants of a question are neighbors): both searches missed the cache, both called the provider (query embedding, then the listwise rerank), and the cache kept the last result. The in-memory query that lost the race used a result the cache no longer holds; the service, reading the cache, got the other one and made 6 provider calls ($0.001) where all its other calls were cache hits. So the difference is in the lab's run, not in the service: run again, with every call cached, the same command gave 183 of 183 identical ([i15-parity](2026-12-22_EXP-M5_i15-parity.md)). Metrics: one query changed a metric (alice-021/ru, citation precision 0.50 → 1.00); every paired difference rounds to 0.00. Cost of this run: $0.091 (DeepSeek $0.049 for the 75 new agent answers and their searches, Claude Haiku $0.042 for the judge).

## Effective configurations

`recommended`:

```json
{
  "name": "recommended",
  "description": "paragraph-pack 256 + 1 overlap, Gemini embedding, dense, DeepSeek listwise rerank of the top 20, k = 10; agent answers (DeepSeek V4.1 Flash, agent.v2, 6 rounds, 2000 new tokens per search).",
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
    "method": "agent",
    "profile": "deepseek-flash",
    "prompt": "agent.v2",
    "contextBudget": 2000,
    "steps": 6
  }
}
```

`recommended@api`:

```json
{
  "name": "recommended",
  "description": "paragraph-pack 256 + 1 overlap, Gemini embedding, dense, DeepSeek listwise rerank of the top 20, k = 10; agent answers (DeepSeek V4.1 Flash, agent.v2, 6 rounds, 2000 new tokens per search).",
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
    "method": "agent",
    "profile": "deepseek-flash",
    "prompt": "agent.v2",
    "contextBudget": 2000,
    "steps": 6
  }
}
```

