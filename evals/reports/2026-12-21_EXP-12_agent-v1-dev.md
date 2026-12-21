# EXP-12 — agent-v1-dev (prompt agent.v1, before the JSON extraction fix)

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
| `agent-3` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v1` | ≤ 3 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `agent-6` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v1` | ≤ 6 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | names | context-recall | context-full |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.93 [0.88, 0.98] | 0.88 [0.79, 0.96] | **0.99 [0.97, 1.00]** | **0.98 [0.96, 0.99]** | 0.85 [0.76, 0.94] | — | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | 0.69 [0.56, 0.81] | 0.92 [0.84, 0.98] | 0.88 [0.77, 0.96] |
| `multi-query` | 0.94 [0.90, 0.99] | 0.90 [0.81, 0.97] | 0.97 [0.95, 0.99] | **0.98 [0.96, 1.00]** | 0.86 [0.76, 0.94] | — | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | 0.71 [0.57, 0.83] | 0.90 [0.81, 0.97] | 0.84 [0.72, 0.94] |
| `agent-3` | **0.97 [0.94, 1.00]** | **0.94 [0.89, 0.99]** | 0.98 [0.96, 1.00] | 0.97 [0.96, 0.99] | 0.87 [0.79, 0.95] | — | **0.01 [0.00, 0.03]** | 0.98 [0.95, 1.00] | **0.85 [0.75, 0.95]** | **0.95 [0.88, 0.99]** | 0.91 [0.81, 0.98] |
| `agent-6` | 0.95 [0.91, 0.99] | 0.93 [0.84, 0.99] | 0.98 [0.95, 0.99] | 0.96 [0.94, 0.98] | **0.89 [0.81, 0.96]** | — | 0.02 [0.00, 0.05] | 0.98 [0.95, 1.00] | **0.85 [0.75, 0.94]** | **0.95 [0.88, 0.99]** | **0.92 [0.82, 0.99]** |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side; for an agent all passages its tools showed), `context-full` all evidence spans in the passages. Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `rag` | 0 | 0 | 2 | 0 | 0 | 7.6 / 1,839 | 2,399 / 130 | 2.46 / 4.68 ms | 16 / 254 ms | 0.0152 | 0.0146 (9%) |
| `multi-query` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,864 | 2,413 / 127 | 1094 / 2238 ms | 1103 / 2344 ms | 0.0151 | 0.0141 (15%) |
| `agent-3` | 0 | 16 | 0 | 0 | 0 | 12.9 / 3,151 | 7,345 / 306 | 2289 / 4689 ms | 4022 / 7326 ms | 0.0418 | 0.0357 (32%) |
| `agent-6` | 0 | 19 | 0 | 0 | 1 | 13.2 / 3,198 | 8,139 / 315 | 2338 / 6011 ms | 3598 / 9632 ms | 0.0451 | 0.0370 (38%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `rag` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,038 | 1,038 | 0 | 0 | no price |
| `rag` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 216 | 216 | 0 | 0 | no price |
| `rag` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 214 | 214 | 0 | 0 | no price |
| `multi-query` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,578 | 1,578 | 0 | 0 | no price |
| `multi-query` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 324 | 225 | 239,597 | 12,535 | 0.0139 USD |
| `multi-query` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 214 | 43 | 399,816 | 27,697 | 0.05383 USD |
| `agent-3` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,138 | 960 | 1,277 | 0 | 0.000192 USD |
| `agent-3` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 462 | 22 | 1,719,713 | 44,846 | 0.077742 USD |
| `agent-3` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 214 | 4 | 660,581 | 38,099 | 0.085108 USD |
| `agent-6` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,148 | 1,029 | 888 | 0 | 0.000133 USD |
| `agent-6` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 482 | 93 | 1,506,941 | 42,108 | 0.066522 USD |
| `agent-6` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 212 | 12 | 627,078 | 37,097 | 0.081256 USD |

## Paired comparison with `rag`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `multi-query` | +0.01 [-0.02, +0.05] | -0.02 [-0.03, 0.00] | 0.00 [-0.02, +0.04] | — | 0.00 [-0.03, +0.03] |
| `agent-3` | +0.04 [0.00, +0.08] | -0.01 [-0.02, 0.00] | +0.02 [-0.01, +0.06] | — | 0.00 [-0.03, +0.03] |
| `agent-6` | +0.02 [-0.01, +0.07] | -0.01 [-0.03, 0.00] | +0.04 [0.00, +0.08] | — | +0.01 [0.00, +0.03] |

## Per language

| Run | en correctness | en faithfulness | en language | en names | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.96 | 0.99 | 1.00 | 0.66 | 0.94 | 1.00 | 1.00 | 0.74 | 0.89 | 0.97 | 1.00 | 0.64 |
| `multi-query` | 0.93 | 1.00 | 1.00 | 0.71 | 0.94 | 0.97 | 1.00 | 0.74 | 0.96 | 0.96 | 1.00 | 0.65 |
| `agent-3` | 0.99 | 0.98 | 1.00 | 0.81 | 0.93 | 0.98 | 1.00 | 0.92 | 0.99 | 0.98 | 0.94 | 0.83 |
| `agent-6` | 0.97 | 0.96 | 1.00 | 0.80 | 0.94 | 0.99 | 1.00 | 0.92 | 0.94 | 0.98 | 0.94 | 0.83 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (20) | aggregation (10) | multi-hop (6) |
|---|---:|---:|---:|
| `rag` | 0.98 | 0.82 | 0.94 |
| `multi-query` | 0.99 | 0.85 | 0.94 |
| `agent-3` | 0.98 | 0.92 | 1.00 |
| `agent-6` | 0.98 | 0.90 | 0.94 |

Evidence in the passages per answerable type: `context-full` (every evidence span) / `context-recall`.

| Run | fact | aggregation | multi-hop |
|---|---:|---:|---:|
| `rag` | 0.97 / 0.97 | 0.67 / 0.80 | 0.94 / 0.94 |
| `multi-query` | 0.95 / 0.95 | 0.63 / 0.78 | 0.83 / 0.92 |
| `agent-3` | 0.95 / 0.95 | 0.77 / 0.91 | 1.00 / 1.00 |
| `agent-6` | 0.95 / 0.95 | 0.83 / 0.94 | 0.94 / 0.94 |

## Agent

| Run | Rounds per query (mean / max) | Searches | Reads | Tool errors | Stopped by the limit | Model calls | Context tokens (median / p95) | Model tokens in / out per query | Model time (median / p95) | Tool time (median / p95) |
|---|---|---:|---:|---:|---:|---:|---|---|---|---|
| `agent-3` | 1.16 / 3 | 1.93 | 0.09 | 0 | 3 (3%) | 2.31 | 2,902 / 5,758 | 7,345 / 306 | 2289 / 4689 ms | 1672 / 3492 ms |
| `agent-6` | 1.21 / 6 | 2.02 | 0.09 | 0 | 1 (1%) | 2.39 | 2,869 / 6,107 | 8,139 / 315 | 2338 / 6011 ms | 1246 / 3317 ms |

Per value a mean over queries. Rounds: model calls that asked for tools (several calls in one round run at the same time). Searches run the configuration's retrieval pipeline (embedding and reranker calls are in the usage table). Model calls: the rounds and the answer call(s).

Rounds / searches / reads per query by type:

| Run | fact | aggregation | multi-hop |
|---|---:|---:|---:|
| `agent-3` | 1.0 / 1.6 / 0.0 | 1.4 / 2.6 / 0.2 | 1.2 / 1.9 / 0.2 |
| `agent-6` | 1.1 / 1.6 / 0.0 | 1.4 / 2.6 / 0.2 | 1.4 / 2.4 / 0.2 |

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

**alice-030** (aggregation, correctness 0.67): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- en: "The Queen first ordered the three gardeners (the card-painters) to be beheaded: "Off with their heads!" [alice/en/c08/p026]. She also ordered Alice's head off [alice/en/c08/p018] and the Cheshire Cat's head off [alice/en/c08/p059]." — grade 1: The answer names the three gardeners, Alice, and the Cheshire Cat, which match most of the reference. It omits the Duchess, so the answer is only partly complete.; evidence in the passages 0.50; agent: 1 search "Queen of Hearts order beheaded" [alice] +6
- ru: "Во время визита Алисы Червонная Королева приказала отрубить головы трём садовникам, которые перекрашивали розы («Off with their heads!»), но Алиса спрятала их в цветочный горшок [alice/en/c08/p026, alice/en/c08/p027]. Кроме того, она приказала отрубить голову Чеширскому Коту («Off with his head!») [alice/en/c08/p059]." — grade 1: The answer correctly names the three gardeners and the Cheshire Cat, which match part of the reference. It omits Alice herself, the Duchess, and the Hatter, so it is only partly complete.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered behead" [alice] +6, 1 search "off with her head" [alice] +4
- sv: "Hjärter dam beordrade halshuggning av de tre trädgårdsmästarna (spelkorten som målade rosorna röda), av Alice själv, av Cheshirekatten och av Hattmakaren ("He's murdering the time! Off with his head!") [alice/en/c08/p026, alice/en/c08/p018, alice/en/c08/p059, alice/en/c07/p055]. Dessutom skrek hon "Off with his head!" eller "Off with her head!" om spelarna på krocketplanen och dömde alla utom kung …" — grade 2: The answer names the three gardeners, Alice herself, the Cheshire Cat, and the Hatter, matching the reference, and adds extra details about the croquet players and the Duchess that do not contradict it. The Duchess is included as a target in the reference, and the answer mentions her too, so the ans …; evidence in the passages 1.00; agent: 1 search "Queen of Hearts ordered beheading" [alice] +6, 1 search ""Off with his head"" [alice] +4, 2 search "Knave of Hearts stole tarts trial Queen sentence" [alice] +7, 2 search "Duchess baby pig Queen order execution" [alice] +7

**jungle-book-009** (fact, correctness 0.67): What was the name of the white seal's mother? — reference: Matkah, the wife of Sea Catch.

- en: "The white seal's mother was named Matkah. [jungle-book/en/c07/p017, jungle-book/en/c07/p020]" — grade 2: The answer correctly names the white seal's mother as Matkah, matching the reference. It omits that she is Sea Catch's wife, but that is extra context rather than a contradiction or a missing core fact.; evidence in the passages 0.00; agent: 1 search "white seal mother" [jungle-book] +9
- ru: "В показанных отрывках нет белого котика и его матери: в «Алисе» упоминается только кошка Дина, а в «Книге джунглей» — белый тюлень Котик, сын Матка́ (Matkah) [alice/en/c01/p010, jungle-book/en/c07/p017]." — refused; evidence in the passages 0.00; agent: 1 search "white cat mother name" +8, 1 search "white kitten mother" +3, 2 search "white kitten Dinah's kitten" [alice] +8, 2 search "white cat mother name" [oz] +7
- sv: "Den vita sälen Kotick hade en mor som hette Matkah [jungle-book/en/c07/p017, jungle-book/en/c07/p020]." — grade 2: The answer states that the white seal Kotick's mother was named Matkah, which matches the reference that Matkah was the wife of Sea Catch; the extra detail about Kotick is consistent and not contradictory.; evidence in the passages 0.00; agent: 1 search "white seal mother" [jungle-book] +9

**oz-036** (aggregation, correctness 0.67): What obstacles did the travellers meet on the way south to Glinda? — reference: Fighting trees, a wall around the China Country, a giant spider in a forest, and the Hammer-Heads on a hill.

- en: "The road south was said to be full of dangers: wild beasts in the woods and a race of queer men who did not like strangers crossing their country [oz/en/c19/p036]. On the way they were attacked by the Fighting Trees, which seized and tossed the Scarecrow and caught Toto [oz/en/c20/p019, oz/en/c20/p023], and they had to climb a high china wall and cross the Dainty China Country, where the Lion brok …" — grade 2: The answer covers all four reference obstacles: the Fighting Trees, the wall around the China Country, the giant spider in the forest, and the Hammer-Heads on the hill. Extra details such as the queer men, bogs, and Winged Monkeys do not contradict the reference.; evidence in the passages 0.75; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "Glinda the Good Witch of the South" [oz] +7, 2 search "ditch crossing the travellers jumped" [oz] +8, 2 search "china country wall climbed down" [oz] +5, 3 search "spider attacked the Lion in the forest" [oz] +7, 3 search "Hammer-Heads how did they get over the hill" [oz] +6 (step limit)
- ru: "На пути на юг к Глинде путешественники сначала попали в густой лес, где деревья нападали на них: ветви схватили Страшилу и отбросили его назад, а Тото схватила и трясла маленькая ветка, пока Дровосек не срубил её [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p023]. Затем перед ними встала крутая скала, принадлежавшая Безруким Молотоголовым (Hammer-Heads), которые не позволяли пересечь холм и своими в …" — grade 1: The answer mentions fighting trees and the Hammer-Heads on a hill, which match the reference, but it omits the wall around the China Country and the giant spider in the forest, and it adds a route through the Quadling country that is not part of the reference's list. Since part of the reference is m …; evidence in the passages 0.50; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers going south country of the Quadlings" [oz] +5, 2 read oz/en/c20/p010 9 +1, 2 search "great ditch river crossing Lion jumped" [oz] +8, 3 search "Winged Monkeys summoned to carry over hill Hammer-Heads" [oz] +7 (step limit)
- sv: "På vägen söderut mötte resenärerna först en tät skog med stridande träd, som grep och kastade tillbaka dem [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p021]. Därefter kom de till det märkliga porslinslandet, som de måste korsa [oz/en/c21/p015]. Till sist hindrades de av den branta klippiga kullen som bevakades av de armlösa Hammer-Heads, vilka sköt ut sina huvuden och rullade ner både Fågelskrämman …" — grade 1: The answer mentions fighting trees, the China Country (porcelain land) that must be crossed, and the Hammer-Heads on a hill, matching most of the reference. It omits the giant spider in the forest, so it is only partly complete.; evidence in the passages 0.50; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers going south country of the Quadlings" [oz] +6, 2 read oz/en/c20/p010 9 +1, 2 read oz/en/c23/p010 6 +1

**jungle-book-024** (aggregation, correctness 0.83): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo, the Teacher of the Law, taught Mowgli the Law of the Jungle, including the Wood and Water Laws, the Strangers' Hunting Call, and the Master Words that protect him with the birds and the Snake People [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught Mowgli how to climb and swing through the branches, showed him how to get honey, and warned him about the hidden trap and that …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle, Wood and Water Laws, and Master Words, and that Bagheera showed how to get honey and warned about traps. It adds extra details (Strangers' Hunting Call, climbing, cattle rule) that do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5
- ru: "Балу, «Учитель Закона», учил Маугли Закону Джунглей: распознавать гнилые и крепкие ветки, вежливо говорить с дикими пчёлами, с летучей мышью Манг и водяными змеями, а также Странничьему Охотничьему Зову [jungle-book/en/c03/p003]. Он также учил его Мастерским Словам Джунглей, которые защищают от птиц, Змеиного народа и всех четвероногих охотников, кроме собственной стаи [jungle-book/en/c03/p008]. Б …" — grade 1: The answer covers Baloo teaching the Law of the Jungle and the Master Words, and Bagheera showing how to climb for honey. It omits the Wood and Water Laws explicitly (though mentions ветки and water snakes in passing) and omits Bagheera's warning about traps, which is part of the reference. Adds ext …; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5
- sv: "Baloo, "the Teacher of the Law", taught Mowgli the Law of the Jungle: the Wood and Water Laws, how to speak politely to bees, bats and water-snakes, and the Strangers' Hunting Call [jungle-book/en/c03/p003]. He also taught him the Master Words of the Jungle that protect him with birds, the Snake People and all four-footed hunters except his own pack [jungle-book/en/c03/p008, jungle-book/en/c03/p02 …" — grade 2: The answer correctly states Baloo taught the Law of the Jungle, the Wood and Water Laws and the Master Words, and that Bagheera showed Mowgli how to climb for honey and warned him about a trap. The extra detail about cattle and Baloo's other lessons does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Baloo taught Mowgli" [jungle-book] +7, 1 search "Bagheera taught Mowgli" [jungle-book] +5, 2 search "Bagheera showed Mowgli how to climb honey" [jungle-book] +2

### Worst answerable questions of `agent-6`

**alice-030** (aggregation, correctness 0.50): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- en: "The Queen first ordered the three gardeners (the cards painting the roses) to be beheaded — "Off with their heads!" — though Alice hid them in a flower-pot [alice/en/c08/p026, alice/en/c08/p027]. She also screamed "Off with her head!" at Alice herself, and later ordered the Cheshire Cat's head cut off [alice/en/c08/p018, alice/en/c08/p059]. During the croquet game she kept shouting "Off with his h …" — grade 1: The answer covers the three gardeners, Alice herself, and the Cheshire Cat, matching most of the reference list. It omits the Duchess and the Hatter's earlier mention, so it is only partly complete.; evidence in the passages 0.50; agent: 1 search "Queen of Hearts order beheaded" [alice] +6
- ru: "Во время визита Алисы на крокетной площадке Королева приказала отрубить головы трём садовникам, которые по ошибке посадили белую розу вместо красной и красили её в красный цвет [alice/en/c08/p010, alice/en/c08/p026]. Алиса спрятала их в большой цветочный горшок, сказав: «Вас не обезглавят!» [alice/en/c08/p027]. Позже Королева также приказала отрубить голову Чеширскому Коту [alice/en/c08/p059]." — grade 1: The answer correctly identifies the three gardeners and mentions the Cheshire Cat, which matches part of the reference. However, it omits Alice herself, the Duchess, and the Hatter, which the reference includes, so the answer is only partly complete.; evidence in the passages 1.00; agent: 1 search "Queen of Hearts ordered behead" [alice] +6, 1 search ""Off with his head"" [alice] +4, 2 search "Queen of Hearts visit Alice croquet ground gardeners roses" [alice] +7
- sv: "Hjärter dam beordrade halshuggning av de tre trädgårdsmästarna ("Off with their heads!") [alice/en/c08/p026]. Hon skrek också "Off with her head!" om Alice [alice/en/c08/p018] och om Cheshirekatten ("Off with his head!") [alice/en/c08/p059], och under krocketspelet lät hon avrätta spelare på löpande band [alice/en/c09/p036]." — grade 1: The answer correctly names the three gardeners and Alice and the Cheshire Cat as targets of the Queen's execution orders, matching the reference. It omits the Duchess and the Hatter, so it is only partly complete, though nothing stated contradicts the reference.; evidence in the passages 0.75; agent: 1 search "Queen of Hearts ordered beheading" [alice] +6, 1 search "Off with her head Queen of Hearts" [alice] +4

**oz-036** (aggregation, correctness 0.50): What obstacles did the travellers meet on the way south to Glinda? — reference: Fighting trees, a wall around the China Country, a giant spider in a forest, and the Hammer-Heads on a hill.

- en: "On the way south the travellers were attacked by fighting trees that seized and threw them back, until the Tin Woodman chopped the branches [oz/en/c20/p016, oz/en/c20/p022]. They then had to climb a high china wall [oz/en/c20/p025, oz/en/c20/p027] and cross the Dainty China Country [oz/en/c21/p015]. Finally, the armless Hammer-Heads on a rocky hill refused to let them pass and knocked the Scarecro …" — grade 1: The answer covers fighting trees, the China Country wall, and the Hammer-Heads on a hill, matching three of the four obstacles. It omits the giant spider in the forest, which is a missing part of the reference.; evidence in the passages 0.75; agent: 1 search "travellers on the way south to Glinda obstacles" [oz] +7, 1 search "journey south to Glinda country" [oz] +7, 2 read oz/en/c23/p010 10 +1, 2 search "ditch river crossing travelers" [oz] +7, 3 search "Kalidahs chase travelers over the ditch" [oz] +2, 3 search "poppy field sleep travelers" [oz] +8, 4 search "river current raft carried downstream" [oz] +8
- ru: "На пути на юг к Глинде путешественники сначала прошли через густой лес, где деревья нападали на них и отбрасывали назад, но Дровосек разрубил ветви топором [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p022, oz/en/c20/p023]. Затем они пересекли страну фарфора [oz/en/c21/p015]. Главным препятствием стал крутой холм, занятый безрукими Головобойцами (Hammer-Heads), которые сбивали путников растягивающим …" — grade 1: The answer covers fighting trees in the forest and the Hammer-Heads on a hill, but omits the wall around the China Country and the giant spider; it mentions passing through the china country without the wall and the spider is absent. Partly correct.; evidence in the passages 0.50; agent: 1 search "journey south to Glinda obstacles" [oz] +7, 1 search "travelers could not cross river or ditch" [oz] +7, 2 read oz/en/c23/p011 6 +1, 2 read oz/en/c20/p015 4 +1
- sv: "På vägen söderut mötte resenärerna först en tät skog där de "stridande träden" grep och kastade tillbaka dem, tills Tinnmannen högg av grenarna med sin yxa [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p022, oz/en/c20/p023]. Därefter kom de till ett porslinsland där de måste gå mycket försiktigt för att inte krossa de sköra porslinsmänniskorna [oz/en/c21/p022, oz/en/c21/p042, oz/en/c21/p044]. Till si …" — grade 1: The answer mentions fighting trees, the China Country (porcelain land), and the Hammer-Heads on a hill, which match three of the reference's four obstacles. It omits the giant spider in the forest and instead does not mention the wall around the China Country, and adds details that are otherwise pla …; evidence in the passages 0.75; agent: 1 search "journey south to Glinda" [oz] +7, 1 search "obstacles on the way to the south country" [oz] +4, 2 search "Fighting Trees attacked by trees" [oz] +8, 2 search "ditch Kalidahs beasts jump across" [oz] +9, 2 search "China Country danger breaking china" [oz] +8, 3 read oz/en/c23/p011 6 +1

**jungle-book-009** (fact, correctness 0.67): What was the name of the white seal's mother? — reference: Matkah, the wife of Sea Catch.

- en: "The white seal Kotick's mother was named Matkah. [jungle-book/en/c07/p017, jungle-book/en/c07/p020, jungle-book/en/c07/p074]" — grade 2: The answer correctly names the white seal's mother as Matkah, matching the reference. It omits the detail that she was Sea Catch's wife, but this is not contradicted and the core answer is correct.; evidence in the passages 0.00; agent: 1 search "white seal mother name" [jungle-book] +9
- ru: "В показанных отрывках нет белого котика и его матери: в «Алисе» упоминается только кошка Дина, а в «Книге джунглей» — белый тюлень Котик, сын Матки [alice/en/c01/p010, jungle-book/en/c07/p017]." — refused; evidence in the passages 0.00; agent: 1 search "white cat mother" +8, 1 search "white kitten" +4, 2 search "white cat Dinah kittens" [alice] +9, 2 search "white kitten mother cat name" [alice] +4, 3 search "white kitten Snowdrop mother" [alice] +1, 3 search "white cat mother of white kitten" [oz] +7, 4 search "kitten white cat mother name" +2, 4 search "white cat's mother" +0
- sv: "Den vita sälens mor hette Matkah. [jungle-book/en/c07/p017, jungle-book/en/c07/p020]" — grade 2: The answer states the white seal's mother was named Matkah, which matches the reference answer (Matkah, wife of Sea Catch). It omits Sea Catch, but the question asks only for the mother's name, so the answer is complete.; evidence in the passages 0.00; agent: 1 search "white seal mother" [jungle-book] +9

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant got the Snake Word for Mowgli: he took Mowgli down to a pool to get it from a water-snake [jungle-book/en/c03/p020]. Baloo could not do it himself because he could not pronounce the Snake Word [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi the Wild Elephant as the one who got the Snake Word from a water-snake at a pool, and correctly states Baloo could not pronounce it, matching the reference fully.; evidence in the passages 1.00; agent: 1 search "Snake Word Mowgli" [jungle-book] +7, 1 search "Baloo could not speak snake language" [jungle-book] +6
- ru: "Мастер Слов попросил у слона Хатхи, и Хатхи отвёл Маугли к пруду, где Змеиное слово дала водяная змея, потому что сам Балу не мог его произнести [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi as the one who took Mowgli to the pool where a water-snake gave the Snake-word, and that Baloo could not pronounce it, matching the reference. The mention of 'Master of Words' is an extra detail that does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Snake word for Mowgli" [jungle-book] +6, 1 search "Baloo could not say snake word" [jungle-book] +6
- sv: "Passagerna visar inte att någon fick Ormordet för Mowgli, och de säger inget om att Baloo skulle ha vägrat eller inte kunnat utföra det; i stället är det Mowgli själv som dödar Shere Khan med bufflarnas hjälp och tar hans hud [jungle-book/en/c05/p072, jungle-book/en/c05/p073]." — refused; evidence in the passages 0.00; agent: 1 search "death of the Red Flower Mowgli Bagheera Baloo" [jungle-book] +9, 1 search "Baloo cannot go to the man village" [jungle-book] +7, 2 search "Shere Khan hide Mowgli killed tiger" [jungle-book] +8, 2 search "Baloo old stiff cannot climb trees" [jungle-book] +8, 3 search "Baloo too old to go down to the village men" [jungle-book] +2, 3 search "Bagheera go to the man village and bring Red Flower" [jungle-book] +1, 4 search ""I cannot" Baloo "I am old" village" [jungle-book] +1, 4 search "Mowgli must kill Shere Khan himself Bagheera cannot help" [jungle-book] +5, 5 search ""Baloo"  …

### Unanswerable questions that `rag` answered (0 of 0 queries)


### Largest correctness losses of `multi-query` against `rag`

**oz-043** (multi-hop, -0.33): Who threw the Tin Woodman onto the rocks, and who mended him afterwards?

- en: "The passages do not say who threw the Tin Woodman onto the rocks; they only say he was found battered and bent on the rocky plain [oz/en/c14/p006]. He was mended afterwards by the Winkies' tinsmiths, who worked on him for three days and four nights [oz/en/c14/p011]." — refused; evidence in the passages 0.50

**jungle-book-002** (fact, -0.17): Why did Shere Khan's mother call him Lungri?

- ru: "Мать Шерхана называла его Лунгри, что значит «Хромой», потому что он был хром на одну лапу с рождения [jungle-book/en/c01/p012]." — grade 1: The answer states that Lungri means 'the Lame One' and that Sher Khan has been lame in one paw from birth, matching the reference. It omits the detail that this is why he kills cattle, which is a missing part of the reference but not a contradiction.; evidence in the passages 1.00

### Largest correctness losses of `agent-3` against `rag`

**jungle-book-009** (fact, -0.33): What was the name of the white seal's mother?

- ru: "В показанных отрывках нет белого котика и его матери: в «Алисе» упоминается только кошка Дина, а в «Книге джунглей» — белый тюлень Котик, сын Матка́ (Matkah) [alice/en/c01/p010, jungle-book/en/c07/p017]." — refused; evidence in the passages 0.00; agent: 1 search "white cat mother name" +8, 1 search "white kitten mother" +3, 2 search "white kitten Dinah's kitten" [alice] +8, 2 search "white cat mother name" [oz] +7

### Largest correctness losses of `agent-6` against `rag`

**jungle-book-009** (fact, -0.33): What was the name of the white seal's mother?

- ru: "В показанных отрывках нет белого котика и его матери: в «Алисе» упоминается только кошка Дина, а в «Книге джунглей» — белый тюлень Котик, сын Матки [alice/en/c01/p010, jungle-book/en/c07/p017]." — refused; evidence in the passages 0.00; agent: 1 search "white cat mother" +8, 1 search "white kitten" +4, 2 search "white cat Dinah kittens" [alice] +9, 2 search "white kitten mother cat name" [alice] +4, 3 search "white kitten Snowdrop mother" [alice] +1, 3 search "white cat mother of white kitten" [oz] +7, 4 search "kitten white cat mother name" +2, 4 search "white cat's mother" +0

## Conclusion

First dev run with prompt `agent.v1`, kept for the record; superseded by [agent-dev](2026-12-21_EXP-12_agent-dev.md).
It showed 16–19 retries (final replies with text before a fenced JSON answer) and Swedish answers in English (sv language
0.94), fixed for the next run by taking the JSON out of the reply and by prompt `agent.v2`.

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
    "prompt": "agent.v1",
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
    "prompt": "agent.v1",
    "contextBudget": 2000,
    "steps": 6
  }
}
```

