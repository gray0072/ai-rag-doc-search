# EXP-07 — cloud-models-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `88d2470+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions (55 answerable, 6 unanswerable), 183 queries in en, ru, sv |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `deepseek-flash` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 2 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order | Retrieval |
|---|---|---|---|---|---|
| `deepseek-flash` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `claude-haiku` | rag | claude-haiku (`anthropic/claude-haiku-5.5`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `gpt-6-luna` | rag | gpt-6-luna (`openai/gpt-6-luna`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `closed-book-deepseek-flash` | closed-book | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer-closed-book.v1` | — | — |
| `closed-book-claude-haiku` | closed-book | claude-haiku (`anthropic/claude-haiku-5.5`) | `answer-closed-book.v1` | — | — |
| `closed-book-gpt-6-luna` | closed-book | gpt-6-luna (`openai/gpt-6-luna`) | `answer-closed-book.v1` | — | — |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | context-recall |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash` | **0.94 [0.90, 0.98]** | **0.90 [0.84, 0.96]** | **0.99 [0.98, 1.00]** | **0.99 [0.97, 1.00]** | **0.89 [0.82, 0.95]** | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | **0.94 [0.89, 0.98]** |
| `claude-haiku` | **0.94 [0.90, 0.98]** | **0.90 [0.82, 0.96]** | 0.97 [0.95, 0.98] | 0.98 [0.96, 0.99] | **0.89 [0.82, 0.95]** | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.03]** | 0.99 [0.98, 1.00] | **0.94 [0.89, 0.98]** |
| `gpt-6-luna` | **0.94 [0.90, 0.97]** | **0.90 [0.82, 0.96]** | 0.96 [0.93, 0.98] | 0.95 [0.91, 0.98] | 0.85 [0.78, 0.92] | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.02]** | 0.99 [0.98, 1.00] | **0.94 [0.89, 0.98]** |
| `closed-book-deepseek-flash` | 0.57 [0.48, 0.67] | 0.48 [0.38, 0.59] | — | — | — | 0.50 [0.22, 0.78] | 0.21 [0.13, 0.30] | **1.00 [1.00, 1.00]** | — |
| `closed-book-claude-haiku` | 0.48 [0.37, 0.59] | 0.41 [0.30, 0.52] | — | — | — | 0.72 [0.39, 1.00] | 0.33 [0.22, 0.44] | **1.00 [1.00, 1.00]** | — |
| `closed-book-gpt-6-luna` | 0.61 [0.51, 0.71] | 0.53 [0.41, 0.65] | — | — | — | 0.83 [0.61, 1.00] | 0.12 [0.06, 0.19] | **1.00 [1.00, 1.00]** | — |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|
| `deepseek-flash` | 0 | 0 | 2 | 0 | 0 | 7.6 / 1,849 | 2,411 / 114 | 0.79 / 1.21 ms | 3.29 / 5.13 ms | 0.0137 |
| `claude-haiku` | 0 | 0 | 0 | 0 | 0 | 7.6 / 1,849 | 3,676 / 180 | 0.77 / 1.04 ms | 3.16 / 4.37 ms | 0.0458 |
| `gpt-6-luna` | 0 | 0 | 0 | 0 | 1 | 7.6 / 1,849 | 2,361 / 86 | 0.80 / 1.00 ms | 3.23 / 4.33 ms | 0.0279 |
| `closed-book-deepseek-flash` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 291 / 72 | 0.63 / 0.95 ms | 0.63 / 0.95 ms | 0.0031 |
| `closed-book-claude-haiku` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 616 / 109 | 0.59 / 0.91 ms | 0.59 / 0.91 ms | 0.0116 |
| `closed-book-gpt-6-luna` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 298 / 49 | 0.58 / 0.94 ms | 0.58 / 0.94 ms | 0.0054 |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `deepseek-flash` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 366 | 366 | 0 | 0 | no price |
| `deepseek-flash` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 326 | 15 | 653,230 | 42,837 | 0.086742 USD |
| `claude-haiku` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `claude-haiku` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 183 | 183 | 0 | 0 | no price |
| `claude-haiku` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 509 | 209 | 647,145 | 47,793 | 0.088611 USD |
| `gpt-6-luna` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `gpt-6-luna` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 183 | 183 | 0 | 0 | no price |
| `gpt-6-luna` | gpt-6-luna | `openai/gpt-6-luna` | chat | 183 | 183 | 0 | 0 | no price |
| `gpt-6-luna` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 328 | 20 | 643,368 | 36,530 | 0.082602 USD |
| `closed-book-deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 183 | 183 | 0 | 0 | no price |
| `closed-book-deepseek-flash` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 130 | 8 | 82,723 | 11,779 | 0.014162 USD |
| `closed-book-claude-haiku` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 294 | 184 | 76,494 | 11,015 | 0.013157 USD |
| `closed-book-gpt-6-luna` | gpt-6-luna | `openai/gpt-6-luna` | chat | 183 | 183 | 0 | 0 | no price |
| `closed-book-gpt-6-luna` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 145 | 8 | 88,567 | 12,562 | 0.015138 USD |

## Paired comparison with `deepseek-flash`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `claude-haiku` | 0.00 [-0.02, +0.02] | -0.02 [-0.04, -0.01] | 0.00 [-0.05, +0.04] | 0.00 [0.00, 0.00] | 0.00 [-0.02, +0.02] |
| `gpt-6-luna` | 0.00 [-0.03, +0.02] | -0.03 [-0.05, -0.01] | -0.04 [-0.09, +0.01] | 0.00 [0.00, 0.00] | -0.01 [-0.02, 0.00] |
| `closed-book-deepseek-flash` | -0.37 [-0.46, -0.28] | — | — | -0.50 [-0.78, -0.22] | +0.20 [+0.12, +0.28] |
| `closed-book-claude-haiku` | -0.47 [-0.58, -0.36] | — | — | -0.28 [-0.61, 0.00] | +0.32 [+0.21, +0.42] |
| `closed-book-gpt-6-luna` | -0.34 [-0.45, -0.23] | — | — | -0.17 [-0.39, 0.00] | +0.11 [+0.05, +0.19] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash` | 0.96 | 1.00 | 1.00 | 0.94 | 1.00 | 1.00 | 0.93 | 0.98 | 1.00 |
| `claude-haiku` | 0.96 | 0.99 | 1.00 | 0.95 | 0.97 | 0.98 | 0.91 | 0.96 | 1.00 |
| `gpt-6-luna` | 0.95 | 0.98 | 1.00 | 0.95 | 0.94 | 0.98 | 0.92 | 0.96 | 1.00 |
| `closed-book-deepseek-flash` | 0.69 | — | 1.00 | 0.53 | — | 1.00 | 0.50 | — | 1.00 |
| `closed-book-claude-haiku` | 0.58 | — | 1.00 | 0.48 | — | 1.00 | 0.36 | — | 1.00 |
| `closed-book-gpt-6-luna` | 0.68 | — | 1.00 | 0.59 | — | 1.00 | 0.55 | — | 1.00 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (20) | paraphrase (10) | aggregation (10) | multi-hop (6) | unanswerable (6) | detail (6) | cross-book (3) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `deepseek-flash` | 0.98 | 1.00 | 0.82 | 0.94 | 1.00 | 0.94 | 0.89 |
| `claude-haiku` | 1.00 | 0.95 | 0.82 | 0.94 | 1.00 | 1.00 | 0.83 |
| `gpt-6-luna` | 0.98 | 1.00 | 0.82 | 0.94 | 1.00 | 0.94 | 0.83 |
| `closed-book-deepseek-flash` | 0.68 | 0.53 | 0.67 | 0.36 | 0.50 | 0.19 | 0.89 |
| `closed-book-claude-haiku` | 0.52 | 0.45 | 0.58 | 0.36 | 0.72 | 0.11 | 0.89 |
| `closed-book-gpt-6-luna` | 0.69 | 0.58 | 0.73 | 0.36 | 0.83 | 0.19 | 1.00 |

## Failures

### Worst answerable questions of `deepseek-flash`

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

**alice-039** (detail, correctness 0.67): What were the names of the three sisters in the Dormouse's story? — reference: Elsie, Lacie and Tillie.

- en: "The three little sisters were named Elsie, Lacie, and Tillie [alice/en/c07/p070]." — grade 2: The answer names Elsie, Lacie, and Tillie as the three sisters, exactly matching the reference answer.; evidence in the passages 1.00
- ru: "В passages нет ни Сони, ни истории, рассказанной ею; в главе о безумном чаепитии Сурок рассказывает о трёх сёстрах по имени Элси, Лэси и Тилли, но Соня там не упоминается [alice/en/c07/p070]." — refused; evidence in the passages 1.00
- sv: "De tre systrarna hette Elsie, Lacie och Tillie [alice/en/c07/p070]." — grade 2: The answer names the three sisters as Elsie, Lacie and Tillie, exactly matching the reference answer, with only Swedish phrasing differing.; evidence in the passages 1.00

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant took Mowgli down to a pool to get the Snake Word from a water-snake, because Baloo could not pronounce it [jungle-book/en/c03/p020]." — grade 2: The answer states that Hathi the Wild Elephant took Mowgli to a pool to get the Snake Word from a water-snake, and that Baloo could not pronounce it, matching the reference in all essential details.; evidence in the passages 1.00
- ru: "Змеиное слово для Маугли получил Хатхи Дикий Слон, который свёл Маугли к водоёму, чтобы взять его у водяной змеи [jungle-book/en/c03/p020]. Балу не мог сделать это сам, потому что не умел произносить это слово [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi the Wild Elephant as the one who took Mowgli to the pool to get the Snake-word from the water-snake, and correctly states that Baloo could not pronounce it, matching the reference fully.; evidence in the passages 1.00
- sv: "Passagerna nämner inget om något "Ormord" för Mowgli, och de förklarar inte heller varför Baloo inte kunde göra det själv; de visar i stället att Baloo och Bagheera gick för att hämta Kaa för att rädda Mowgli från Bandar-log [jungle-book/en/c03/p060, jungle-book/en/c03/p064]." — refused; evidence in the passages 0.00

**oz-060** (cross-book, correctness 0.67): In which story is a girl's house carried away by a cyclone, and where does it land? — reference: The Wonderful Wizard of Oz: Dorothy's house from Kansas lands in the country of the Munchkins, on the Wicked Witch of the East.

- en: "In The Wonderful Wizard of Oz, a cyclone lifts Dorothy's house and carries it miles away, setting it down gently in a country of marvelous beauty [oz/en/c02/p014, oz/en/c02/p015, oz/en/c03/p003]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz and that Dorothy's house is carried by a cyclone, but it omits the specific landing place (Munchkin Country) and that it lands on the Wicked Witch of the East, so it is only partly complete.; evidence in the passages 1.00
- ru: "Дом Дороти уносит циклоном, и он приземляется в стране чудесной красоты, среди зелёных лужаек, деревьев с плодами и цветов [oz/en/c02/p014, oz/en/c02/p015, oz/en/c03/p003]." — grade 1: The answer correctly identifies Dorothy's house being carried off by a cyclone but says it lands in a land of beauty with green lawns, fruit trees and flowers, omitting that it lands in the Munchkin country and kills the Wicked Witch of the East. The landing place is described vaguely and the key de …; evidence in the passages 0.50
- sv: "I berättelsen om Dorothy i Kansas blåser en cyklon bort hennes hus, och det landar i ett vackert land där hon möter munchkinerna [oz/en/c02/p014, oz/en/c03/p003, oz/en/c03/p007]." — grade 2: The answer correctly identifies the story as Dorothy from Kansas (The Wonderful Wizard of Oz) and that the house lands in the land of the Munchkins. It omits that it lands on the Wicked Witch of the East, but this is a minor omission and does not contradict the reference.; evidence in the passages 1.00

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

### Unanswerable questions that `deepseek-flash` answered (0 of 18 queries)


### Largest correctness losses of `claude-haiku` against `deepseek-flash`

**jungle-book-019** (paraphrase, -0.33): What excuse did the camel give for stampeding through the tents at night?

- sv: "Passagerna säger inte att kamelen gav någon ursäkt för att ha stormat genom lägret. Kamelen säger i stället att de hade dåliga drömmar på natten och var rädda [jungle-book/en/c13/p015], och när muldjuret konfronterar den säger det bara att den skulle bli bestraffad på morgonen [jungle-book/en/c13/p008]." — refused; evidence in the passages 1.00

**oz-026** (paraphrase, -0.17): What made the companions go astray when they walked back from the west?

- sv: "Passagerna säger inte uttryckligen att följeslagarna gick vilse på väg tillbaka från väster; de beskriver att de var förlorade i de stora fälten av gula blommor, eftersom de vid middagstid inte visste vilket håll som var öst och väst. [oz/en/c15/p001] Det går därför bara delvis att besvara frågan, eftersom orsaken till att de tappade orienteringen inte beskrivs närmare än så. [oz/en/c15/p001]" — grade 1: The answer mentions the midday situation and that they could not tell east from west in the fields, which partly matches the reference. However, it wrongly claims the text does not explicitly say they got lost and that the cause is not described, whereas the reference states the sun being overhead a …; evidence in the passages 1.00

**oz-033** (aggregation, -0.17): In which forms did Oz appear to Dorothy and each of her three companions?

- ru: "Дороти Оз казался большой Головой [oz/en/c16/p036], Страшилке — прекрасной Дамой [oz/en/c16/p037], Железному Дровосеку — ужасным Зверем [oz/en/c16/p038], а Трусливому Льву — Огненным Шаром [oz/en/c16/p039]. Однако в тексте сказано, что Оз всем им ошибочно казался тем, кем они его себе представляли, и что сам он говорит, будто «делал вид» [oz/en/c16/p040]. Все четверо видели его в разных обличьях,  …" — grade 1: The answer gives all four correct images (Head for Dorothy, lovely Lady for Scarecrow, terrible Beast for Tin Woodman, Ball of Fire for Lion), matching the reference. However, it then adds a hedging claim that the text does not clearly say which form Oz took for each companion beyond Dorothy and Sca …; evidence in the passages 1.00

**oz-035** (aggregation, -0.17): Where did each of Dorothy's three companions end up as a ruler?

- sv: "Scarecrow blev härskare över Smaragdstaden, eftersom Oz gjorde honom till sin efterträdare och folket gillade honom. [oz/en/c24/p012, oz/en/c19/p005] Tin Woodman ville härska över Winkies i Västerlandets gula land, men passagerna säger inte uttryckligen att han blev deras härskare, eftersom han fick ett gyllene oljekanna och lämnade dem. [oz/en/c24/p017, oz/en/c14/p026] Lejonet blev kung över djur …" — grade 1: The answer correctly identifies the Scarecrow as ruler of the Emerald City and the Lion as king of the forest beasts, but it hedges on the Tin Woodman, saying it is not explicitly stated he became ruler of the Winkies, which contradicts the reference stating he ruled the Winkies in the West.; evidence in the passages 1.00

**oz-060** (cross-book, -0.17): In which story is a girl's house carried away by a cyclone, and where does it land?

- en: "In The Wonderful Wizard of Oz, the girl Dorothy's house is carried away by a cyclone, and it lands in a country of marvelous beauty, the Land of Oz, where it is set down very gently in the midst of the land of the Munchkins [oz/en/c02/p014, oz/en/c02/p015] [oz/en/c03/p003]. Dorothy's house was lifted high and carried miles and miles away before it came down [oz/en/c02/p015] [oz/en/c03/p003]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz, Dorothy's house carried by a cyclone, and that it lands in the land of the Munchkins, matching the reference. It omits that it falls on the Wicked Witch of the East, which is a missing detail but not a contradiction.; evidence in the passages 1.00
- ru: "В «Волшебнике страны Оз» дом Дороти уносит циклон, и он опускается в стране Мунчкинов, где девочка видит прекрасные места [oz/en/c02/p015] [oz/en/c02/p016] [oz/en/c03/p003]. Точное место, где дом приземляется, в отрывках назвать нельзя: сказано лишь, что циклон «очень бережно» опустил дом посреди страны удивительной красоты [oz/en/c03/p003]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz, Dorothy's house carried by the cyclone, and the land of the Munchkins. However, it omits that the house lands on the Wicked Witch of the East, and it wrongly claims the exact landing spot cannot be named from the passages.; evidence in the passages 0.50
- sv: "Det är i "The Wonderful Wizard of Oz" som en cyklon blåser bort Dorothys hus. Huset lyfts upp till toppen av cyklonen och bärs många mil bort, och det sätts ned försiktigt i ett land med underbar skönhet, där munchkinerna bor [oz/en/c02/p015] [oz/en/c02/p016] [oz/en/c03/p003]. Passagerna anger inte exakt vart huset landar än mer specifikt än så." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz, Dorothy's house carried by the cyclone, and that it lands in the land of the Munchkins. It omits that it falls on the Wicked Witch of the East, and wrongly claims the text doesn't specify the landing place more precisely.; evidence in the passages 1.00

### Largest correctness losses of `gpt-6-luna` against `deepseek-flash`

**oz-047** (detail, -0.33): At what time did the frightened Wizard tell the travellers to come to the Throne Room after the Witch was dead?

- sv: "Han bad dem komma till tronsalen nästa morgon klockan nio minuter över nio. [oz/en/c16/p013, oz/en/c16/p015]" — grade 0: The answer says the next morning at nine minutes past nine, while the reference says four minutes after nine. The time given is wrong, so this contradicts the reference.; evidence in the passages 1.00

**jungle-book-003** (fact, -0.17): What price did Bagheera pay to have Mowgli accepted into the Pack?

- en: "Bagheera paid a bull to have Mowgli accepted into the Pack. [jungle-book/en/c01/p062, jungle-book/en/c01/p070]" — grade 1: The answer says Bagheera paid a bull, which matches the core of the reference (a fat bull). It omits that the bull was newly killed and nearby, a detail missing but not contradicted, so it is partly complete.; evidence in the passages 1.00

**oz-033** (aggregation, -0.17): In which forms did Oz appear to Dorothy and each of her three companions?

- en: "Oz appeared to Dorothy as an enormous Head, to the Scarecrow as a lovely Lady, and to the Tin Woodman as a terrible Beast. The passages do not say which form Oz appeared to the Lion in. [oz/en/c12/p025, oz/en/c12/p054, oz/en/c12/p069, oz/en/c16/p036, oz/en/c16/p037, oz/en/c16/p038]" — grade 1: The answer correctly gives the Head, Lady, and Beast forms for Dorothy, the Scarecrow, and the Tin Woodman, but omits the Lion's form (Ball of Fire) and wrongly says the passages do not state it. This is partly correct.; evidence in the passages 1.00

**oz-060** (cross-book, -0.17): In which story is a girl's house carried away by a cyclone, and where does it land?

- en: "In *The Wonderful Wizard of Oz*, a cyclone carries Dorothy’s house to the Land of the Munchkins, where it lands in a beautiful country. [oz/en/c03/p003, oz/en/c03/p004]" — grade 1: The answer correctly identifies The Wonderful Wizard of Oz, Dorothy's house carried by a cyclone, and that it lands in the Munchkin country. It omits that it lands on the Wicked Witch of the East, which is a missing part of the reference.; evidence in the passages 1.00
- ru: "Дом Dorothy уносит циклон в истории «The Wonderful Wizard of Oz»; он приземляется среди прекрасной местности в стране Munchkins. [oz/en/c02/p015, oz/en/c03/p003]" — grade 1: The answer correctly identifies the story as The Wonderful Wizard of Oz and that the house lands in the country of the Munchkins. It omits that it lands on the Wicked Witch of the East, which is a missing detail, so it is only partly complete.; evidence in the passages 0.50
- sv: "Det händer i *The Wonderful Wizard of Oz*: cyklonen för bort Dorothys hus, som landar i ett land med stor skönhet, mitt bland grönskande ängar, träd och blommor. [oz/en/c02/p015, oz/en/c03/p003]" — grade 1: The answer correctly identifies The Wonderful Wizard of Oz and that Dorothy's house is carried off by the cyclone, but it says the house lands in a beautiful land of meadows and flowers, omitting that it lands in the Munchkin country on the Wicked Witch of the East.; evidence in the passages 1.00

### Largest correctness losses of `closed-book-deepseek-flash` against `deepseek-flash`

**alice-033** (multi-hop, -1.00): Which juror ended up writing with a finger instead of a pencil, and why?

- en: "None of these three books (The Wonderful Wizard of Oz, Alice's Adventures in Wonderland, The Jungle Book) contains a jury or jurors writing with a finger instead of a pencil." — refused
- ru: "В книгах «Волшебник страны Оз», «Алиса в Стране чудес» и «Книга джунглей» нет присяжных, поэтому вопрос не относится к их содержанию." — refused
- sv: "Jag känner inte igen denna händelse från någon av de tre böckerna; frågan verkar inte gälla deras innehåll." — refused

**jungle-book-019** (paraphrase, -1.00): What excuse did the camel give for stampeding through the tents at night?

- en: "The book does not say this; no camel stampedes through tents at night in The Wonderful Wizard of Oz, Alice's Adventures in Wonderland, or The Jungle Book." — refused
- ru: "В «Книге джунглей» нет эпизода, где верблюд оправдывается за ночной бег сквозь палатки." — refused
- sv: "Den frågan gäller Kiplings dikt "How the Camel Got His Hind Legs" (ur Just So Stories), inte Djungelboken, och någon sådan ursäkt förekommer inte i Djungelboken." — refused

**jungle-book-031** (multi-hop, -1.00): Which sea creature finally led Kotick to the safe island, and how does it talk?

- en: "A sea cow (a manatee-like creature) leads Kotick to the safe island; it speaks slowly and lazily, in a low, grunting voice, and tells him to follow it." — grade 0: The answer correctly identifies the Sea Cow as the creature that leads Kotick to the island. However, it says the Sea Cow speaks in a grunting voice, which contradicts the reference stating it cannot speak and communicates by waving its foreflipper as a telegraphic code. The core communication detai …
- ru: "Котика к безопасному острову привела морская корова (сирена, «морская корова» из рассказа «Белый котик»). Она говорит медленно и тихо, как и подобает морской корове, — в книге её речь описана как спокойная и неторопливая." — grade 0: The answer correctly identifies the sea cow as the creature that led Kotik to safety, but it wrongly says the sea cow speaks slowly and quietly, contradicting the reference that it cannot speak and communicates by waving its foreflipper as a clumsy telegraphic code.
- sv: "Det är en sjöko (havskon/Stellers sjöko), och hon talar på ett långsamt, släpande sätt med korta meningar. Hon berättar för Kotick om ön där människor aldrig kommer." — grade 0: The answer correctly identifies the Sea Cow, but says she speaks in short, drawn-out sentences, which contradicts the reference stating the Sea Cow cannot speak and communicates by waving her foreflipper as a clumsy telegraphic code.

**jungle-book-035** (detail, -1.00): How long was Kaa the Rock Python?

- en: "The book does not state Kaa's length; it only describes him as a large rock python." — refused
- ru: "Книга не указывает точную длину Каа; в «Книге джунглей» говорится лишь, что он очень крупный питон, но конкретных измерений не приводится." — refused
- sv: "Boken anger inte hur lång Kaa var; Kipling beskriver honom som en stor klipppyton men ger ingen längd." — refused

**jungle-book-037** (detail, -1.00): How many eggs did Rikki-tikki find in the melon bed?

- en: "Rikki-tikki found three eggs in the melon bed — the cobra Nagaina's eggs." — grade 0: The answer says three eggs, while the reference states twenty-five. The number is wrong and contradicts the reference.
- ru: "В книге не говорится, сколько именно яиц нашёл Рикки-Тикки-Тави в грядке с дынями." — refused
- sv: "Boken nämner inte att Rikki-Tikki-Tavi hittade några ägg i en melonbädd; han hittade ormägg i en jordhög, men inga ägg i en melonbädd." — refused

### Largest correctness losses of `closed-book-claude-haiku` against `deepseek-flash`

**alice-022** (paraphrase, -1.00): Why did the twelve creatures in the jury box write down who they were?

- en: "The question refers to a jury of twelve creatures in the jury box, which is from Alice's Adventures in Wonderland, but I do not recall the book stating why they wrote down their names, so I cannot answer this reliably." — refused
- ru: "В «Приключениях Алисы в Стране чудес» нет сцены, где двенадцать существ на скамье присяжных записывают, кто они такие, поэтому ответить на этот вопрос по самой книге я не могу." — refused
- sv: "Den frågan bygger på en händelse som inte finns i någon av de tre böckerna (Trollkarlen från Oz, Alice i Underlandet eller Djungelboken), så jag kan inte svara på den utifrån dem." — refused

**alice-033** (multi-hop, -1.00): Which juror ended up writing with a finger instead of a pencil, and why?

- en: "The question refers to a juror and a finger-writing detail, which is from Twelve Angry Men, not from The Wonderful Wizard of Oz, Alice's Adventures in Wonderland, or The Jungle Book, so I cannot answer it from these books." — refused
- ru: "В «Приключениях Алисы в Стране чудес» нет присяжного, который писал пальцем вместо карандаша, поэтому ответить на вопрос по самой книге я не могу." — refused
- sv: "Frågan rör en jury och en pennskrivande jurymedlem, vilket inte förekommer i någon av de tre böckerna: The Wonderful Wizard of Oz, Alice's Adventures in Wonderland eller The Jungle Book, så jag kan inte besvara den." — refused

**jungle-book-006** (fact, -1.00): Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?

- en: "Mowgli asked Kaa, the python, to tell Baloo and Bagheera where the monkeys were taking him, which Kaa did by sending the message through the jungle's creatures." — grade 0: The reference says Mowgli asked Rann the Kite, but the answer names Kaa the python, which contradicts the reference.
- ru: "Маугли обратился к Каа, удаву, чтобы тот сообщил Балу и Багире, куда обезьяны унесли его. Каа передал им весть, и они отправились на выручку в город обезьян." — grade 0: The reference answer identifies Rann the Kite as the one Mowgli asked to tell Baloo and Bagheera where the monkeys took him. The answer names Kaa the python instead, which contradicts the reference.
- sv: "Boken säger inte uttryckligen vem Mowgli bad om att få berätta för Baloo och Bagheera var aporna höll på att föra honom; jag kan inte säkert återge detta ur minnet utan att gissa." — refused

**jungle-book-009** (fact, -1.00): What was the name of the white seal's mother?

- en: "The Jungle Book does not name the white seal's mother; Kotick's mother is simply referred to as the mother seal." — refused
- ru: "В этих трёх книгах (Баум, Кэрролл, Киплинг) я не помню упоминания о белом котике и его матери, поэтому не могу ответить на этот вопрос." — refused
- sv: "Jag kan inte säkert svara på detta, och jag minns inte att boken Djungelboken nämner en vit säl eller dess mor med något namn." — refused

**jungle-book-019** (paraphrase, -1.00): What excuse did the camel give for stampeding through the tents at night?

- en: "I don't recall a camel stampeding through tents at night in any of these three books, so I cannot answer this from memory." — refused
- ru: "В сборнике «Книга джунглей» Киплинга нет эпизода с верблюдом, который бегает ночью сквозь палатки, поэтому я не могу назвать его оправдание." — refused
- sv: "Jag kan inte säga med säkerhet vilken ursäkt kamelen gav, eftersom jag inte minns den passagen i någon av de tre böckerna." — refused

### Largest correctness losses of `closed-book-gpt-6-luna` against `deepseek-flash`

**alice-033** (multi-hop, -1.00): Which juror ended up writing with a finger instead of a pencil, and why?

- en: "The White Rabbit wrote with his finger because he had no pencil." — grade 0: The answer names the wrong juror (the White Rabbit, who is not a juror in this context) and gives a different reason; the reference identifies Bill the Lizard, whose squeaking pencil Alice took away.
- ru: "Присяжный № 7 писал пальцем: его карандаш сломался, и он обмакнул палец в чернила, чтобы продолжить писать." — grade 0: The reference says Bill the Lizard wrote with his finger because Alice took away his squeaking pencil. The answer names Juror No. 7 and gives a different reason (his pencil broke, he dipped his finger in ink), which contradicts both the identity and the cause.
- sv: "Boken säger inte vilken jurymedlem som skrev med ett finger i stället för en penna, eller varför." — refused

**jungle-book-009** (fact, -1.00): What was the name of the white seal's mother?

- en: "The book does not give the white seal's mother a name." — refused
- ru: "Не могу ответить: в этих книгах нет белого котика с названной матерью." — refused
- sv: "Boken anger inte vad den vita sälens mor hette." — refused

**jungle-book-019** (paraphrase, -1.00): What excuse did the camel give for stampeding through the tents at night?

- en: "The camel said he had seen a ghost." — grade 0: The reference says the camel excused himself by having had very bad dreams; the answer instead claims he had seen a ghost, which contradicts the reference.
- ru: "В «Книге джунглей» нет эпизода, где верблюд оправдывает ночной бег сквозь палатки." — refused
- sv: "Kamelen sade att den hade fått en tagg i foten." — grade 0: The reference says the camel had very bad dreams; the answer claims it had a thorn in its foot, which contradicts the reference.

**jungle-book-035** (detail, -1.00): How long was Kaa the Rock Python?

- en: "The book does not state Kaa’s length." — refused
- ru: "В книге длина скального питона Каа не указана." — refused
- sv: "Boken anger inte hur lång Kaa var." — refused

**jungle-book-037** (detail, -1.00): How many eggs did Rikki-tikki find in the melon bed?

- en: "Rikki-tikki-tavi is from a story in *The Jungle Book*, but the book does not state how many eggs he found in the melon bed." — refused
- ru: "Он нашел пять яиц." — grade 0: The reference answer says twenty-five eggs, but the answer says five. The number is wrong, so it contradicts the reference.
- sv: "Boken anger inte hur många ägg Rikki-tikki-tavi hittade i melonbädden." — refused

## Conclusion

Dev, judge `claude-haiku` (it also judged its own family's answers here; the [DeepSeek-judged run](2026-12-11_EXP-07_cloud-models-dev-deepseek-judge.md) gives the same ranking). The three cloud models answer equally well from the retrieved passages (correctness 0.94); DeepSeek V4.1 Flash is a little more faithful and the cheapest ($0.014 per 100 queries against $0.046 for Haiku and $0.028 for Luna), so it is the candidate default. Every model refuses all unanswerable questions with retrieval; closed-book answers lose 0.33–0.47 of correctness and refuse wrongly both ways. Aggregation questions are the weakest type (0.82): answers miss items of a list.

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

`claude-haiku`:

```json
{
  "name": "claude-haiku",
  "description": "RAG answer by Claude Haiku 5.5 (OpenRouter), 2000-token context in rank order.",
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
    "profile": "claude-haiku",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`gpt-6-luna`:

```json
{
  "name": "gpt-6-luna",
  "description": "RAG answer by GPT-6 Luna (OpenRouter), 2000-token context in rank order.",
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
    "profile": "gpt-6-luna",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`closed-book-deepseek-flash`:

```json
{
  "name": "closed-book-deepseek-flash",
  "description": "Closed-book baseline: DeepSeek V4.1 Flash (OpenRouter) answers from memory, no passages.",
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
    "profile": "deepseek-flash",
    "prompt": "answer-closed-book.v1"
  }
}
```

`closed-book-claude-haiku`:

```json
{
  "name": "closed-book-claude-haiku",
  "description": "Closed-book baseline: Claude Haiku 5.5 (OpenRouter) answers from memory, no passages.",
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
    "profile": "claude-haiku",
    "prompt": "answer-closed-book.v1"
  }
}
```

`closed-book-gpt-6-luna`:

```json
{
  "name": "closed-book-gpt-6-luna",
  "description": "Closed-book baseline: GPT-6 Luna (OpenRouter) answers from memory, no passages.",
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
    "profile": "gpt-6-luna",
    "prompt": "answer-closed-book.v1"
  }
}
```

