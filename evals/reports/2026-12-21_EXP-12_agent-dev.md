# EXP-12 — agent-dev

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `9971d88+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 36 questions (36 answerable, 0 unanswerable), 108 queries in en, ru, sv; types aggregation, multi-hop, fact |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `rag` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 6 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context), steps (agent) | Retrieval |
|---|---|---|---|---|---|
| `rag` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `multi-query` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; query multi-query deepseek-flash; rerank llm deepseek-flash @20 |
| `agent-3` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v2` | ≤ 3 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `agent-6` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v2` | ≤ 6 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | names | context-recall | context-full |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.93 [0.88, 0.98] | 0.88 [0.79, 0.96] | **0.99 [0.97, 1.00]** | **0.98 [0.96, 0.99]** | 0.85 [0.76, 0.94] | — | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | 0.69 [0.56, 0.81] | 0.92 [0.84, 0.98] | **0.88 [0.77, 0.96]** |
| `multi-query` | 0.94 [0.90, 0.99] | 0.90 [0.81, 0.97] | 0.97 [0.95, 0.99] | **0.98 [0.96, 1.00]** | 0.86 [0.76, 0.94] | — | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | 0.71 [0.57, 0.83] | 0.90 [0.81, 0.97] | 0.84 [0.72, 0.94] |
| `agent-3` | **0.96 [0.92, 0.99]** | **0.93 [0.85, 0.98]** | **0.99 [0.97, 1.00]** | **0.98 [0.96, 0.99]** | **0.88 [0.80, 0.95]** | — | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | 0.83 [0.72, 0.93] | **0.94 [0.88, 0.99]** | **0.88 [0.77, 0.97]** |
| `agent-6` | 0.95 [0.90, 0.99] | 0.92 [0.83, 0.98] | 0.98 [0.96, 1.00] | 0.97 [0.94, 0.99] | 0.86 [0.77, 0.94] | — | 0.02 [0.00, 0.05] | 0.99 [0.97, 1.00] | **0.85 [0.75, 0.94]** | 0.93 [0.86, 0.98] | 0.87 [0.77, 0.95] |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side; for an agent all passages its tools showed), `context-full` all evidence spans in the passages. Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `rag` | 0 | 0 | 2 | 0 | 0 | 7.6 / 1,839 | 2,399 / 130 | 1.65 / 6.01 ms | 14 / 252 ms | 0.0152 | 0.0146 (9%) |
| `multi-query` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,864 | 2,413 / 127 | 3.21 / 9.43 ms | 27 / 140 ms | 0.0151 | 0.0141 (15%) |
| `agent-3` | 0 | 0 | 0 | 0 | 1 | 12.9 / 3,132 | 6,636 / 270 | 2294 / 6259 ms | 3586 / 8202 ms | 0.0374 | 0.0311 (37%) |
| `agent-6` | 0 | 1 | 0 | 0 | 0 | 13.1 / 3,171 | 7,296 / 277 | 2270 / 4707 ms | 3105 / 5787 ms | 0.0401 | 0.0328 (39%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `rag` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,038 | 1,038 | 0 | 0 | no price |
| `rag` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 216 | 216 | 0 | 0 | no price |
| `rag` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 214 | 214 | 0 | 0 | no price |
| `multi-query` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,578 | 1,578 | 0 | 0 | no price |
| `multi-query` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 324 | 324 | 0 | 0 | no price |
| `multi-query` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 214 | 214 | 0 | 0 | no price |
| `agent-3` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,134 | 1,054 | 609 | 0 | 0.000091 USD |
| `agent-3` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 440 | 122 | 1,128,573 | 34,608 | 0.051112 USD |
| `agent-3` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 214 | 17 | 627,173 | 37,549 | 0.081492 USD |
| `agent-6` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,147 | 1,061 | 728 | 0 | 0.000109 USD |
| `agent-6` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 457 | 125 | 1,237,698 | 35,825 | 0.054551 USD |
| `agent-6` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 212 | 27 | 586,170 | 34,293 | 0.075764 USD |

## Paired comparison with `rag`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `multi-query` | +0.01 [-0.02, +0.05] | -0.02 [-0.03, 0.00] | 0.00 [-0.02, +0.04] | — | 0.00 [-0.03, +0.03] |
| `agent-3` | +0.03 [-0.01, +0.07] | 0.00 [-0.01, +0.01] | +0.03 [-0.01, +0.08] | — | 0.00 [-0.03, +0.03] |
| `agent-6` | +0.02 [-0.01, +0.06] | -0.01 [-0.02, 0.00] | +0.01 [-0.03, +0.06] | — | +0.01 [0.00, +0.03] |

## Per language

| Run | en correctness | en faithfulness | en language | en names | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.96 | 0.99 | 1.00 | 0.66 | 0.94 | 1.00 | 1.00 | 0.74 | 0.89 | 0.97 | 1.00 | 0.64 |
| `multi-query` | 0.93 | 1.00 | 1.00 | 0.71 | 0.94 | 0.97 | 1.00 | 0.74 | 0.96 | 0.96 | 1.00 | 0.65 |
| `agent-3` | 0.97 | 0.99 | 1.00 | 0.80 | 0.92 | 0.98 | 1.00 | 0.89 | 0.99 | 0.99 | 1.00 | 0.81 |
| `agent-6` | 0.97 | 0.99 | 1.00 | 0.78 | 0.93 | 0.98 | 1.00 | 0.89 | 0.94 | 0.97 | 0.97 | 0.88 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (20) | aggregation (10) | multi-hop (6) |
|---|---:|---:|---:|
| `rag` | 0.98 | 0.82 | 0.94 |
| `multi-query` | 0.99 | 0.85 | 0.94 |
| `agent-3` | 0.98 | 0.88 | 1.00 |
| `agent-6` | 0.98 | 0.88 | 0.94 |

Evidence in the passages per answerable type: `context-full` (every evidence span) / `context-recall`.

| Run | fact | aggregation | multi-hop |
|---|---:|---:|---:|
| `rag` | 0.97 / 0.97 | 0.67 / 0.80 | 0.94 / 0.94 |
| `multi-query` | 0.95 / 0.95 | 0.63 / 0.78 | 0.83 / 0.92 |
| `agent-3` | 0.95 / 0.95 | 0.67 / 0.89 | 1.00 / 1.00 |
| `agent-6` | 0.95 / 0.95 | 0.73 / 0.91 | 0.83 / 0.89 |

## Agent

| Run | Rounds per query (mean / max) | Searches | Reads | Tool errors | Stopped by the limit | Model calls | Context tokens (median / p95) | Model tokens in / out per query | Model time (median / p95) | Tool time (median / p95) |
|---|---|---:|---:|---:|---:|---:|---|---|---|---|
| `agent-3` | 1.16 / 3 | 1.89 | 0.07 | 0 | 4 (4%) | 2.16 | 2,901 / 5,664 | 6,636 / 270 | 2294 / 6259 ms | 1008 / 3063 ms |
| `agent-6` | 1.20 / 6 | 2.01 | 0.09 | 0 | 2 (2%) | 2.21 | 2,714 / 6,103 | 7,296 / 277 | 2270 / 4707 ms | 305 / 2142 ms |

Per value a mean over queries. Rounds: model calls that asked for tools (several calls in one round run at the same time). Searches run the configuration's retrieval pipeline (embedding and reranker calls are in the usage table). Model calls: the rounds and the answer call(s).

Rounds / searches / reads per query by type:

| Run | fact | aggregation | multi-hop |
|---|---:|---:|---:|
| `agent-3` | 1.1 / 1.6 / 0.0 | 1.3 / 2.5 / 0.1 | 1.2 / 2.1 / 0.1 |
| `agent-6` | 1.1 / 1.6 / 0.0 | 1.2 / 2.6 / 0.1 | 1.5 / 2.4 / 0.2 |

## Failures

### Worst answerable questions of `rag`

**jungle-book-024** (aggregation, correctness 0.33): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo taught Mowgli the Law of the Jungle, including the Wood and Water Laws and the Master Words of the Jungle [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught Mowgli that he must never kill or eat cattle, and showed him how to climb for honey [jungle-book/en/c01/p071, jungle-book/en/c01/p071]." — grade 1: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws and Master Words, and that Bagheera showed him how to climb for honey. It omits Bagheera's warning about traps, which is a partial omission, but adds a claim about cattle that does not contradict the reference.; evidence in the passages 1.00
- ru: "Балу учил Маугли Закону Джунглей: отличать гнилую ветку от крепкой, вежливо говорить с дикими пчёлами, с Мангом-Летучей Мышью и предупреждать водяных змей, а также Зову Чужака на охоте [jungle-book/en/c03/p003]. Кроме того, Балу обучал его Мастерским Словам Джунглей, которые защищают от птиц, Змеиного народа и всех четвероногих охотников, кроме собственной стаи [jungle-book/en/c03/p008]. Багира же …" — grade 1: The answer covers Baloo teaching the Law of the Jungle and the Master Words, and Bagheera showing how to climb for honey, matching the reference. It omits the Wood and Water Laws explicitly and adds a detail about not touching cattle, which is extra and not contradictory; the Wood/Water Laws are onl …; evidence in the passages 1.00
- sv: "Baloo lärde Mowgli djungelns lag, inklusive djungelns mästarord som skyddar honom mot fåglar och ormfolket [jungle-book/en/c03/p008, jungle-book/en/c03/p003]. Bagheera berättade för Mowgli att han aldrig får röra eller äta nötboskap, på grund av tjuren som köpte honom in i flocken [jungle-book/en/c01/p071]. Passagerna nämner inte att Bagheera lärde honom något annat." — grade 0: The answer correctly says Baloo taught the Law of the Jungle and Master Words, but it omits the Wood and Water Laws. For Bagheera it gives a different lesson (not to eat cattle) and wrongly claims the passages mention nothing else he taught, missing the honey-climbing and trap warnings.; evidence in the passages 0.50

**alice-030** (aggregation, correctness 0.50): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- en: "The Queen ordered the three gardeners beheaded ("Off with their heads!") [alice/en/c08/p026]. She also screamed "Off with her head!" at Alice [alice/en/c08/p018], and during the croquet game she repeatedly shouted "Off with his head!" or "Off with her head!" at players, so that all players except the King, the Queen and Alice were under sentence of execution [alice/en/c09/p036]. She also ordered t …" — grade 1: The answer covers the three gardeners, Alice, and the Cheshire Cat, matching most of the reference's named targets. It omits the Duchess and the Hatter (from the Hatter's story), so it is only partly complete.; evidence in the passages 0.50
- ru: "Королева приказала отрубить головы трём садовникам, которые возились у розового дерева [alice/en/c08/p026]. Она также кричала «Отрубить ей голову!» об Алисе, когда та сказала, что это не её дело [alice/en/c08/p017, alice/en/c08/p018]. Кроме того, она велела отрубить голову Чеширскому Коту [alice/en/c08/p058, alice/en/c08/p059]." — grade 1: The answer names the three gardeners and the Cheshire Cat, and mentions Alice being condemned, all matching the reference. It omits the Duchess and the Hatter, so it is only partly complete, but nothing stated contradicts the reference.; evidence in the passages 0.50
- sv: "Hjärter dam beordrade att trädgårdsmästarna skulle halshuggas, och soldaterna rapporterade att deras huvuden var borta [alice/en/c08/p026, alice/en/c08/p029]. Hon skrek också "Off with her head!" om Alice [alice/en/c08/p018] och beordrade att Cheshirekatten skulle halshuggas [alice/en/c08/p059]." — grade 1: The answer correctly names the three gardeners and the Cheshire Cat as ordered to be beheaded, but omits Alice herself and the Duchess, and it only partially covers the reference list (it also mentions Alice as a target, which is correct, so the omission is just the Duchess). The core set is largely …; evidence in the passages 0.50

**oz-036** (aggregation, correctness 0.50): What obstacles did the travellers meet on the way south to Glinda? — reference: Fighting trees, a wall around the China Country, a giant spider in a forest, and the Hammer-Heads on a hill.

- en: "The road south was said to be full of dangers, with wild beasts in the woods and a race of queer men who did not like strangers crossing their country [oz/en/c19/p036]. In a thick wood, the branches of the first trees bent down, seized the Scarecrow and tossed him back, and the Tin Woodman had to chop a branch in two so the party could pass [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p022, oz/en/c2 …" — grade 1: The answer correctly mentions the fighting trees in the wood and the wall around the China Country, but omits the giant spider and the Hammer-Heads, so it is only partly complete.; evidence in the passages 0.50
- ru: "На пути на юг путешественникам грозили дикие звери в лесах и странный народ, не любящий чужаков [oz/en/c19/p036]. В лесу деревья напали на них: ветви схватили Страшилу и отбросили его, а Дровосек разрубил ветку и освободил путь [oz/en/c20/p016, oz/en/c20/p022, oz/en/c20/p023]. Затем на холме безрукие Гаммерхеды преградили им дорогу, и один из них сбил Страшилу ударом головы [oz/en/c23/p005, oz/en/ …" — grade 1: The answer mentions fighting trees and the Hammer-Heads on a hill, which match the reference, but omits the wall around the China Country and the giant spider in the forest, and adds vague unspecified dangers that are not in the reference.; evidence in the passages 0.75
- sv: "På vägen söderut mötte de Fighting Trees, som grep och kastade tillbaka Scarecrow, men Tin Woodman högg av grenarna så att de kunde passera [oz/en/c20/p019, oz/en/c20/p022, oz/en/c20/p023]. De mötte också en hög vit porslinsmur som de måste klättra över [oz/en/c20/p025, oz/en/c20/p027]. Senare hindrades de av de armlösa Hammer-Heads, vars huvud sköt fram och stötte Scarecrow nedför backen [oz/en/c …" — grade 1: The answer mentions the Fighting Trees, the porcelain wall, and the Hammer-Heads, which match the reference, but omits the giant spider in the forest, so it is only partly complete.; evidence in the passages 0.50

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant took Mowgli down to a pool to get the Snake Word from a water-snake, because Baloo could not pronounce it [jungle-book/en/c03/p020]." — grade 2: The answer states that Hathi the Wild Elephant took Mowgli to a pool to get the Snake Word from a water-snake, and that Baloo could not pronounce it, matching the reference in all essential details.; evidence in the passages 1.00
- ru: "Змеиное слово для Маугли получил Хатхи Дикий Слон, который свёл Маугли к водоёму, чтобы взять его у водяной змеи [jungle-book/en/c03/p020]. Балу не мог сделать это сам, потому что не умел произносить это слово [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi the Wild Elephant as the one who took Mowgli to the pool to get the Snake-word from the water-snake, and correctly states that Baloo could not pronounce it, matching the reference fully.; evidence in the passages 1.00
- sv: "Passagerna nämner inget om något "Ormord" för Mowgli, och de förklarar inte heller varför Baloo inte kunde göra det själv; de visar i stället att Baloo och Bagheera gick för att hämta Kaa för att rädda Mowgli från Bandar-log [jungle-book/en/c03/p060, jungle-book/en/c03/p064]." — refused; evidence in the passages 0.00

**jungle-book-026** (aggregation, correctness 0.83): Which snakes did Rikki-tikki fight in the garden and the house? — reference: Karait, the little dusty brown snakeling, and the cobras Nag and Nagaina.

- en: "Rikki-tikki fought Karait, a snake he killed in the garden after Teddy shouted that the mongoose was killing a snake [jungle-book/en/c09/p038]. He also fought Nag, the big black cobra, whom he caught by the hood in the bathroom and who was dead before the big man blew him in two [jungle-book/en/c09/p025, jungle-book/en/c09/p099]. He then fought Nagaina, Nag's widow, on the veranda [jungle-book/en/ …" — grade 2: The answer names Karait, Nag, and Nagaina, matching the reference's cobras and the small snake Karait. It omits the detail that Karait was a little dusty brown snakeling and says Karait was killed after Teddy shouted, which is consistent with the story; nothing contradicts the reference.; evidence in the passages 0.00
- ru: "В саду Рикки-Тикки убил Карейта, прыгнув ему на спину и укусив, отчего змея парализовало [jungle-book/en/c09/p038]. В доме он столкнулся с большой коброй Нагом, который заполз в ванную комнату [jungle-book/en/c09/p058], а затем с Нагайной, которая свернулась у стула Тедди на веранде [jungle-book/en/c09/p090]." — grade 2: The answer correctly identifies Karait in the garden and the cobras Nag and Nagaina in the house, matching the reference. It omits the detail that Karait is a little dusty brown snakeling, but that is a minor descriptive detail not essential to the answer.; evidence in the passages 0.00
- sv: "Rikki-tikki kämpade mot Karait, som han bet ihjäl i trädgården [jungle-book/en/c09/p038]. Han kämpade också mot kobrorna Nag och Nagaina, och efteråt förkunnade Coppersmith att både Nag och Nagaina var döda [jungle-book/en/c09/p099, jungle-book/en/c09/p109]." — grade 1: The answer names Karait in the garden and the cobras Nag and Nagaina, matching the reference's snakes. It does not mention the little dusty brown snakeling, so it is incomplete, but nothing it says contradicts the reference.; evidence in the passages 0.33

**oz-002** (fact, correctness 0.83): Why did the Tin Woodman's own axe keep cutting off parts of his body? — reference: The Wicked Witch of the East enchanted the axe, because she had promised an old woman that he would not marry the Munchkin girl he loved.

- en: "The Wicked Witch of the East enchanted his axe because the old woman promised her two sheep and a cow to prevent his marriage to the Munchkin girl [oz/en/c06/p044]. The enchanted axe then slipped and cut off his leg, and later his other leg, his arms, his head and finally split his body in two [oz/en/c06/p044, oz/en/c06/p045, oz/en/c06/p046]." — grade 2: The answer correctly identifies the Wicked Witch of the East as the enchanter, and that the motive was preventing his marriage to the Munchkin girl, matching the reference. It adds that the old woman was promised sheep and a cow, which is extra detail not contradicting the reference (the reference s …; evidence in the passages 1.00
- ru: "Злая Волшебница Востока заколдовала его топор, чтобы помешать ему жениться на прекрасной манчкинской девушке, и топор скользил, отрубая ему ногу, руки, голову и разрубая тело пополам [oz/en/c06/p044, oz/en/c06/p045, oz/en/c06/p046]." — grade 1: The answer correctly identifies the Wicked Witch of the East as the enchanter and states the goal of preventing marriage to the Munchkin girl, matching the reference. It omits the detail that the witch had promised an old woman, but that is a minor missing piece rather than a contradiction.; evidence in the passages 1.00
- sv: "Den onda häxan i Öst förtrollade hans yxa, och varje gång han högg till lät hon yxan slinta så att den skar av honom en kroppsdel [oz/en/c06/p044, oz/en/c06/p045]. Hon gjorde detta för att hon lovat den gamla kvinnan att han inte skulle gifta sig med den vackra munchkinflickan [oz/en/c06/p044, oz/en/c06/p045]. Till slut lät hon yxan slinta igen så att den skar rakt igenom hans kropp [oz/en/c06/p04 …" — grade 2: The answer states that the Wicked Witch of the East enchanted the axe and that she did so because she had promised the old woman he would not marry the Munchkin girl, matching the reference fully; extra details about the axe slipping are consistent with the story.; evidence in the passages 1.00

**oz-014** (fact, correctness 0.83): How did the Lion kill the giant spider that terrorised the beasts of the forest? — reference: He jumped on its back while it slept and knocked its head off with one blow of his paw.

- en: "The Lion sprang onto the sleeping spider's back and, with one blow of his clawed paw, knocked the spider's head from its body, then watched until its long legs stopped wiggling and it was dead [oz/en/c22/p022]." — grade 2: The answer matches the reference: the Lion jumped onto the sleeping spider's back and knocked its head off with one blow of his paw. The added detail about the legs stopping does not contradict the reference.; evidence in the passages 1.00
- ru: "Лев прыгнул прямо на спину спящего паука и одним ударом тяжёлой лапы, вооружённой острыми когтями, оторвал чудовищу голову от тела [oz/en/c22/p022]. Затем он смотрел, пока длинные ноги не перестали шевелиться, и понял, что паук мёртв [oz/en/c22/p022]." — grade 2: The answer states the lion jumped onto the sleeping spider's back and removed its head with one blow of his paw, matching the reference. The added detail about claws and the spider's legs stopping does not contradict the reference.; evidence in the passages 1.00
- sv: "Lejonet hoppade direkt på monstrets rygg och slog med en kraftig tass, beväpnad med vassa klor, av spindelns huvud från kroppen [oz/en/c22/p022]. Sedan hoppade han ner och betraktade den tills de långa benen slutade vrida sig och han visste att den var död [oz/en/c22/p022]." — grade 1: The answer states the Lion jumped onto the spider's back and knocked its head off with one blow of his paw, matching the reference. The added detail that the spider was awake and the Lion watched it die is extra and does not contradict the reference's 'while it slept' detail, but the answer omits th …; evidence in the passages 1.00

### Worst answerable questions of `agent-3`

**oz-036** (aggregation, correctness 0.50): What obstacles did the travellers meet on the way south to Glinda? — reference: Fighting trees, a wall around the China Country, a giant spider in a forest, and the Hammer-Heads on a hill.

- en: "On the road south the travellers first had to cross a thick wood whose first row of trees bent down their branches and flung the Scarecrow back, until the Tin Woodman chopped the branches and they passed under [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p022, oz/en/c20/p023]. They then climbed a high china wall with a ladder and crossed the Dainty China Country, where they had to be careful not to  …" — grade 1: The answer covers fighting trees, the China Country wall, and the Hammer-Heads on a hill, all matching the reference. It omits the giant spider in the forest, so the answer is incomplete.; evidence in the passages 0.75; agent: 1 search "journey south to Glinda obstacles" +7, 1 search "travelers way to Glinda country of the Quadlings" +6, 2 search "Fighting Trees attacked branches" +7, 2 search "ditch wall china country jump over" +7
- ru: "На пути на юг к Глинде путешественникам, по словам солдата, грозили дикие звери в лесах и племя странных людей, не любящих чужеземцев [oz/en/c19/p036]. В лесу на них напали боевые деревья, которые хватали и отбрасывали путников, пока Дровосек не разрубил ветви [oz/en/c20/p016, oz/en/c20/p019, oz/en/c20/p022, oz/en/c20/p023]. Затем они прошли через страну фарфора, где всё было хрупким [oz/en/c21/p0 …" — grade 1: The answer covers fighting trees, the China Country, and the Hammer-Heads on a hill, which match the reference. It omits the giant spider in the forest and adds some extra details (the warning about wild beasts and the Winged Monkeys carrying them over the hill), but nothing contradicts the referenc …; evidence in the passages 0.50; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers difficulties on the way to Glinda" [oz] +6, 2 search "Kalidahs chase travelers river tree" [oz] +8, 2 search "Hammer-Heads hill how did they get over" [oz] +7
- sv: "På vägen söderut mötte resenärerna först en tät skog där träden angrep dem: grenarna grep tag i Fågelskrämman och kastade tillbaka honom, och träden ville stoppa deras färd [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p021]. Därefter kom de till en hög vit porslinsmur som de måste resa en stege för att klättra över, och i Porslinslandet fick de gå mycket försiktigt för att inte förstöra de sköra inv …" — grade 1: The answer covers fighting trees, the porcelain/China Country wall, and the Hammer-Heads on a hill, matching the reference. It omits the giant spider in the forest, so it is only partly complete.; evidence in the passages 0.75; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers going south country of the Quadlings" [oz] +6, 2 read oz/en/c20/p010 9 +1, 2 search "great ditch river crossing Lion jumped" [oz] +8, 3 search "china country wall broke china people" [oz] +8 (step limit)

**alice-030** (aggregation, correctness 0.67): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- en: "The Queen of Hearts first ordered the three gardeners (the card-gardeners painting the roses) to be beheaded — "Off with their heads!" — and Alice hid them in a flower-pot [alice/en/c08/p026, alice/en/c08/p027]. She also screamed "Off with her head!" at Alice herself [alice/en/c08/p018], and later ordered the Cheshire Cat's head off [alice/en/c08/p059]." — grade 1: The answer correctly identifies the three gardeners and Alice herself, and mentions the Cheshire Cat, which match the reference. It omits the Duchess and the Hatter, making the answer incomplete relative to the reference, though it contains no contradictions.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts order beheaded" [alice] +6, 1 search "off with her head" [alice] +4
- ru: "Во время визита Алисы на площадке для крокета Червонная Королева приказала отрубить головы трём садовникам, которые перекрашивали розы: «Off with their heads!» [alice/en/c08/p026]. Позже она также приказала отрубить голову Чеширскому Коту [alice/en/c08/p059]." — grade 1: The answer correctly identifies the three gardeners and the Cheshire Cat, which match part of the reference, but omits Alice, the Duchess, and the Hatter mentioned in the reference, so it is only partly complete.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered behead" [alice] +6, 1 search "off with her head" [alice] +4
- sv: "Hjärter dam beordrade halshuggning av de tre trädgårdsmästarna ("Off with their heads!") [alice/en/c08/p026], av Alice själv ("Off with her head!") [alice/en/c08/p018, alice/en/c12/p062], av Cheshirekatten ("Off with his head!") [alice/en/c08/p059] och av Hattmakaren ("Off with his head!") [alice/en/c07/p055]; dessutom dömde hon under krocketspelet spelare och hotade hertiginnan [alice/en/c08/p043 …" — grade 2: The answer names the three gardeners, Alice, the Cheshire Cat and the Hatter as those the Queen ordered beheaded, matching the reference, and the Duchess is mentioned as threatened. The extra details about croquet players are not contradictory; the Duchess is only mentioned as threatened, not explic …; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered beheaded" [alice] +7, 1 search "Off with her head Queen of Hearts" [alice] +3

**jungle-book-009** (fact, correctness 0.67): What was the name of the white seal's mother? — reference: Matkah, the wife of Sea Catch.

- en: "The white seal Kotick's mother was named Matkah. [jungle-book/en/c07/p017, jungle-book/en/c07/p074]" — grade 2: The answer correctly names the white seal's mother as Matkah, matching the reference. It omits the detail that she was Sea Catch's wife, but this is not contradicted and the core answer is correct.; evidence in the passages 0.00; agent: 1 search "white seal mother" [jungle-book] +9
- ru: "В показанных отрывках нет белого котика и его матери: в «Алисе» упоминается только кошка Дина, а в «Книге джунглей» — белый тюлень Котик, сын Матка́ [alice/en/c01/p010, jungle-book/en/c07/p017]." — refused; evidence in the passages 0.00; agent: 1 search "white cat mother name" +8, 1 search "white kitten mother" +3, 2 search "white kitten Dinah" [alice] +9, 2 search "white cat kitten" [alice] +7, 3 search "white kitten mother cat name" [oz] +7, 3 search "white cat" [oz] +6 (step limit)
- sv: "Den vita sälen Kotick var son till Matkah, som var hans mor. [jungle-book/en/c07/p017, jungle-book/en/c07/p074]" — grade 2: The answer correctly identifies the white seal's mother as Matkah, matching the reference. It adds that the seal is Kotick, which is consistent with the story and does not contradict the reference, though it omits the detail that Matkah was Sea Catch's wife.; evidence in the passages 0.00; agent: 1 search "white seal mother" [jungle-book] +9

**jungle-book-024** (aggregation, correctness 0.83): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo, the Teacher of the Law, taught Mowgli the Law of the Jungle, including the Wood and Water Laws, the Strangers' Hunting Call, and the Master Words that protect him with birds, snakes and beasts [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught him to climb and to get honey, showed him a trap so he would mistrust men, and told him never to kill or eat cattle because he had b …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws and Master Words, and that Bagheera taught climbing for honey and showed a trap. It adds extra details (Strangers' Hunting Call, cattle rule) that do not contradict the reference, so it is complete.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5
- ru: "Балу учил Маугли Закону Джунглей: Лесному и Водному законам — как отличать гнилую ветку от крепкой, как вежливо говорить с дикими пчёлами, летучими мышами и водяными змеями, а также Охотничьему кличу чужаков [jungle-book/en/c03/p003]. Кроме того, он учил его «Главным словам» Джунглей, которые дают защиту у птиц, Змеиного народа и всех четвероногих [jungle-book/en/c03/p008, jungle-book/en/c03/p020] …" — grade 1: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws and Master Words, but it says Bagheera did not teach Maugli anything, contradicting the reference that Bagheera showed him how to climb for honey and warned about traps.; evidence in the passages 0.50; agent: 1 search "Baloo Bagheera taught Mowgli" [jungle-book] +8, 1 search "Baloo teaching law of the jungle" [jungle-book] +4
- sv: "Baloo, "the Teacher of the Law", lärde Mowgli djungelns lag: Wood and Water Laws, hur man skiljer en rutten gren från en frisk, hur man talar artigt till vilda bin, fladdermöss och vattensnokar, samt "the Strangers' Hunting Call" [jungle-book/en/c03/p003]. Han lärde honom också "the Master Words of the Jungle" som skyddar honom hos fåglar och ormfolk [jungle-book/en/c03/p008, jungle-book/en/c03/p0 …" — grade 2: The answer correctly states that Baloo taught the Law of the Jungle, Wood and Water Laws, and the Master Words, and that Bagheera showed how to climb for honey and warned about a trap. Extra details (cattle lesson, call, bees) do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5

**jungle-book-026** (aggregation, correctness 0.83): Which snakes did Rikki-tikki fight in the garden and the house? — reference: Karait, the little dusty brown snakeling, and the cobras Nag and Nagaina.

- en: "In the garden Rikki-tikki fought Karait, the dusty brown snakeling, and killed him with a bite to the back [jungle-book/en/c09/p036, jungle-book/en/c09/p038]. In the house he fought the big black cobra Nag in the bathroom, holding him by the head until the big man shot him [jungle-book/en/c09/p058, jungle-book/en/c09/p063, jungle-book/en/c09/p099]. He also fought Nag's wife Nagaina, first in the g …" — grade 2: The answer names Karait (the dusty brown snakeling), Nag, and Nagaina, matching all three snakes in the reference. Its extra details about locations and how each was killed do not contradict the reference.; evidence in the passages 0.67; agent: 1 search "Rikki-tikki fight snake garden" [jungle-book] +9, 1 search "Rikki-tikki fight snake house bathroom" [jungle-book] +7, 2 search "Rikki-tikki kills Nagaina in her hole" [jungle-book] +8
- ru: "В саду Рикки-Тикки сражался с маленьким пыльным коричневым змейкой Караитом (Karait), чей укус так же опасен, как у кобры [jungle-book/en/c09/p036, jungle-book/en/c09/p038]. В доме, в ванной комнате бунгало, он схватил за голову большого кобру Нага (Nag) [jungle-book/en/c09/p063, jungle-book/en/c09/p099]." — grade 1: The answer correctly names Karait, the small dusty brown snake, in the garden and Nag the cobra in the house, matching the reference. It omits Nagaina, the other cobra, which the reference includes, so it is only partly complete.; evidence in the passages 0.67; agent: 1 search "Rikki-Tikki fights snake in the garden" [jungle-book] +8, 1 search "Rikki-Tikki snake in the house bathroom" [jungle-book] +6
- sv: "I trädgården slogs Rikki-tikki med den lilla dammiga ormen Karait, som han bet så att den förlamades [jungle-book/en/c09/p036, jungle-book/en/c09/p038]. I huset dödade han kobrahanen Nag i badrummet, där han höll fast Nags huvud tills mannen sköt ormen [jungle-book/en/c09/p063, jungle-book/en/c09/p099]. Sedan slogs han med kobrahonan Nagaina på verandan och förföljde henne ner i hennes håla, varif …" — grade 2: The answer correctly identifies Karait in the garden, Nag in the bathroom, and Nagaina (who fled to her burrow), matching all snakes in the reference, with extra plausible details that do not contradict it.; evidence in the passages 0.67; agent: 1 search "Rikki-tikki fights snake in the garden" [jungle-book] +8, 1 search "Rikki-tikki snake in the house bathroom" [jungle-book] +7, 2 search "Rikki-tikki followed Nagaina into her hole" [jungle-book] +5

### Worst answerable questions of `agent-6`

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
- ru: "Маугли получил Змеиное слово от водяной змеи: Балу выпросил Мастерские слова у слона Хатхи, и Хатхи свёл Маугли к пруду, где водяная змея дала ему Змеиное слово [jungle-book/en/c03/p020]. Сам Балу не мог этого сделать, потому что не умел произносить Змеиное слово [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies that Mowgli got the Snake-word from the water-snake at a pool, with Hathi leading him there, and that Baloo could not pronounce it. It names the water-snake as the giver rather than Hathi, but the reference's core facts (Hathi brought him, water-snake gave it, Baloo c …; evidence in the passages 1.00; agent: 1 search "Snake Word for Mowgli" [jungle-book] +7, 1 search "Baloo could not teach Snake Word" [jungle-book] +6, 2 read jungle-book/en/c03/p020 1 +0
- sv: "The passages I found do not show anyone receiving a "death sentence" (Ormordet) for Mowgli, nor do they say why Baloo could not carry it out himself. What they do show is that Baloo spoke for Mowgli at the Pack Council, saying "I speak for the man's cub... I have no gift of words, but I speak the truth" [jungle-book/en/c01/p055], and that Bagheera added a bull to Baloo's word to buy Mowgli's accep …" — refused; evidence in the passages 0.00; agent: 1 search "Mowgli death sentence Bagheera Baloo" [jungle-book] +8, 1 search "Baloo cannot speak for Mowgli at the council" [jungle-book] +6, 2 search "death sentence pronounced on Mowgli" [jungle-book] +6, 2 search "Baloo old and heavy could not go down to the village" [jungle-book] +8, 3 search "white cobra death sentence Mowgli" [jungle-book] +7, 3 search "Bagheera spoke the death sentence because Baloo was too old" [jungle-book] +4, 4 search "Mowgli pronounced the death of the village Letting in the Jungle" [jungle-book] +8, 4 search "Baloo could not go down to the village because h …

**jungle-book-024** (aggregation, correctness 0.83): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo, the Teacher of the Law, taught Mowgli the Law of the Jungle: the Wood and Water Laws, how to speak to bees, bats and water-snakes, the Strangers' Hunting Call, and the Master Words that protect him with birds, snakes and beasts [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught him to climb and showed him how to get honey, and warned him about the hidden trap and that he mu …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle, the Wood and Water Laws, and the Master Words, and that Bagheera taught climbing, honey-getting, and warned about traps. Extra details like speaking to bees and the cattle rule do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5
- ru: "Балу, учитель Закона Джунглей, обучил Маугли Закону Джунглей для всех народов джунглей (кроме Бандар-логов): Лесному и Водному законам, как отличать гнилую ветку от крепкой, как вежливо говорить с дикими пчёлами, что сказать летучей мыши Манг и как предупредить водяных змей, а также Охотничьему кличу чужаков и Мастерским Словам, дающим защиту от птиц, змей и зверей [jungle-book/en/c03/p003, jungle …" — grade 1: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws, and Master Words, matching the reference. However, it says Bagheera told Mowgli never to touch or eat cattle, rather than showing him how to climb for honey and warning about traps, so part of the Bagheera content i …; evidence in the passages 0.50; agent: 1 search "Baloo Bagheera taught Mowgli" [jungle-book] +8, 1 search "Bagheera taught Mowgli laws of the jungle" [jungle-book] +5
- sv: "Baloo lärde Mowgli Lagen för djungeln – skogens och vattnets lagar, hur man talar artigt till vilda bin och vattensnokar, främlingarnas jaktsignal och djungelns mästerord som skyddar honom mot fåglar, ormar och alla fyrfotingar utom hans egen flock [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera visade honom hur han skulle klättra i träden, visade honom en fälla och lärde honom att ha …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle including the Wood and Water laws and Master Words, and that Bagheera taught climbing and showed a trap. It adds extra details about cattle and bees that do not contradict the reference, so it is complete.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5

### Unanswerable questions that `rag` answered (0 of 0 queries)


### Largest correctness losses of `multi-query` against `rag`

**oz-043** (multi-hop, -0.33): Who threw the Tin Woodman onto the rocks, and who mended him afterwards?

- en: "The passages do not say who threw the Tin Woodman onto the rocks; they only say he was found battered and bent on the rocky plain [oz/en/c14/p006]. He was mended afterwards by the Winkies' tinsmiths, who worked on him for three days and four nights [oz/en/c14/p011]." — refused; evidence in the passages 0.50

**jungle-book-002** (fact, -0.17): Why did Shere Khan's mother call him Lungri?

- ru: "Мать Шерхана называла его Лунгри, что значит «Хромой», потому что он был хром на одну лапу с рождения [jungle-book/en/c01/p012]." — grade 1: The answer states that Lungri means 'the Lame One' and that Sher Khan has been lame in one paw from birth, matching the reference. It omits the detail that this is why he kills cattle, which is a missing part of the reference but not a contradiction.; evidence in the passages 1.00

### Largest correctness losses of `agent-3` against `rag`

**jungle-book-009** (fact, -0.33): What was the name of the white seal's mother?

- ru: "В показанных отрывках нет белого котика и его матери: в «Алисе» упоминается только кошка Дина, а в «Книге джунглей» — белый тюлень Котик, сын Матка́ [alice/en/c01/p010, jungle-book/en/c07/p017]." — refused; evidence in the passages 0.00; agent: 1 search "white cat mother name" +8, 1 search "white kitten mother" +3, 2 search "white kitten Dinah" [alice] +9, 2 search "white cat kitten" [alice] +7, 3 search "white kitten mother cat name" [oz] +7, 3 search "white cat" [oz] +6 (step limit)

### Largest correctness losses of `agent-6` against `rag`

**jungle-book-009** (fact, -0.33): What was the name of the white seal's mother?

- ru: "В показанных отрывках нет белого котика и не названа его мать; упоминается только кошка Алисы Дина (Dinah), но она не названа матерью белого котика [alice/en/c01/p010, alice/en/c02/p022]." — refused; evidence in the passages 0.00; agent: 1 search "white kitten mother name" [alice] +8, 1 search "white cat kitten Dinah" [alice] +4, 2 search "kittens white kitten nurse" [alice] +8, 2 search "Snowdrop Kitty black kitten" [alice] +2, 3 search "Dinah washing her white kitten Snowdrop" [alice] +1, 3 search "nurse was sitting with the kitten" [alice] +2, 4 search "Dinah was washing her white kitten" [alice] +0, 4 search "black kitten Kitty Snowdrop" [alice] +1, 5 search "Alice's sister kitten Dinah washing" [alice] +0, 5 search ""Snowdrop"" [alice] +8, 6 read alice/en/c12/p070 10 +1, 6 search "Dinah washing her kitten before  …

## Conclusion

Dev split, the 36 questions of `aggregation` (10), `multi-hop` (6) and `fact` (20) in en/ru/sv; `rag` and
`multi-query` from the cache (warm latencies), the agents with prompt `agent.v2`. The first dev run
([agent-v1-dev](2026-12-21_EXP-12_agent-v1-dev.md), prompt `agent.v1`) showed two problems that this run fixes: 15% of
the final replies had text before a fenced JSON answer (16–19 retries; the agent now takes the JSON out of the reply),
and 3 of 36 Swedish answers were in English after English searches (`agent.v2` says so explicitly: sv language 0.94 →
1.00 for `agent-3`). Correctness did not change with the prompt (agent-3 0.97 → 0.96, agent-6 0.95 → 0.95).

- Agents are ahead of RAG inside the CI: agent-3 +0.03 [−0.01, +0.07], agent-6 +0.02 [−0.01, +0.06]; multi-query
  +0.01. Aggregation 0.82 → 0.88, multi-hop 0.94 → 1.00 (agent-3); `fact` unchanged (0.98). Dev is near its ceiling
  (RAG 0.93).
- The agents find more evidence of aggregation questions: context recall 0.80 → 0.89–0.91.
- Mostly one round of about two parallel searches; the limit stopped 4% (`agent-3`) and 2% (`agent-6`) of the queries.
- Nothing else was tuned: the step limits 3 and 6 of the research plan both go to test.

## Effective configurations

`rag`:

```json
{
  "name": "rag",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "order": "rank",
    "neighbors": 0
  }
}
```

`multi-query`:

```json
{
  "name": "multi-query",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "query": {
      "method": "multi-query",
      "profile": "deepseek-flash",
      "prompt": "query-multi.v1",
      "count": 5,
      "original": true,
      "fusionK": 60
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
    "order": "rank",
    "neighbors": 0
  }
}
```

`agent-3`:

```json
{
  "name": "agent-3",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "steps": 3
  }
}
```

`agent-6`:

```json
{
  "name": "agent-6",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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

