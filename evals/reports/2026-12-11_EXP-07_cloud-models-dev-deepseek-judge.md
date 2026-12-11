# EXP-07 — cloud-models-dev-deepseek-judge

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `88d2470+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions (55 answerable, 6 unanswerable), 183 queries in en, ru, sv |
| Judge | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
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
| `deepseek-flash` | **0.95 [0.92, 0.98]** | **0.92 [0.85, 0.97]** | **1.00 [0.99, 1.00]** | **1.00 [0.99, 1.00]** | **0.89 [0.82, 0.95]** | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | **0.94 [0.89, 0.98]** |
| `claude-haiku` | **0.95 [0.92, 0.98]** | **0.92 [0.85, 0.96]** | 0.97 [0.96, 0.99] | 0.97 [0.96, 0.99] | **0.89 [0.82, 0.95]** | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.03]** | 0.99 [0.98, 1.00] | **0.94 [0.89, 0.98]** |
| `gpt-6-luna` | **0.95 [0.92, 0.98]** | **0.92 [0.85, 0.96]** | 0.98 [0.96, 0.99] | 0.96 [0.93, 0.98] | 0.85 [0.78, 0.92] | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.02]** | 0.99 [0.98, 1.00] | **0.94 [0.89, 0.98]** |
| `closed-book-deepseek-flash` | 0.58 [0.49, 0.68] | 0.48 [0.39, 0.59] | — | — | — | 0.50 [0.22, 0.78] | 0.21 [0.13, 0.30] | **1.00 [1.00, 1.00]** | — |
| `closed-book-claude-haiku` | 0.48 [0.37, 0.59] | 0.41 [0.30, 0.53] | — | — | — | 0.72 [0.39, 1.00] | 0.33 [0.22, 0.44] | **1.00 [1.00, 1.00]** | — |
| `closed-book-gpt-6-luna` | 0.63 [0.53, 0.72] | 0.56 [0.45, 0.68] | — | — | — | 0.83 [0.61, 1.00] | 0.12 [0.06, 0.19] | **1.00 [1.00, 1.00]** | — |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|
| `deepseek-flash` | 0 | 0 | 2 | 0 | 0 | 7.6 / 1,849 | 2,411 / 114 | 1.25 / 1.79 ms | 8.93 / 12 ms | 0.0137 |
| `claude-haiku` | 0 | 0 | 0 | 0 | 0 | 7.6 / 1,849 | 3,676 / 180 | 1.31 / 2.82 ms | 9.39 / 15 ms | 0.0458 |
| `gpt-6-luna` | 0 | 0 | 0 | 0 | 1 | 7.6 / 1,849 | 2,361 / 86 | 0.72 / 1.17 ms | 3.03 / 11 ms | 0.0279 |
| `closed-book-deepseek-flash` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 291 / 72 | 0.61 / 1.01 ms | 0.61 / 1.01 ms | 0.0031 |
| `closed-book-claude-haiku` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 616 / 109 | 0.61 / 0.89 ms | 0.61 / 0.89 ms | 0.0116 |
| `closed-book-gpt-6-luna` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 298 / 49 | 0.56 / 0.79 ms | 0.56 / 0.79 ms | 0.0054 |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `deepseek-flash` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 692 | 692 | 0 | 0 | no price |
| `claude-haiku` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `claude-haiku` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 509 | 509 | 0 | 0 | no price |
| `claude-haiku` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 183 | 183 | 0 | 0 | no price |
| `gpt-6-luna` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `gpt-6-luna` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 511 | 268 | 326,215 | 16,475 | 0.018798 USD |
| `gpt-6-luna` | gpt-6-luna | `openai/gpt-6-luna` | chat | 183 | 183 | 0 | 0 | no price |
| `closed-book-deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 313 | 191 | 46,473 | 6,536 | 0.003725 USD |
| `closed-book-claude-haiku` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 183 | 183 | 0 | 0 | no price |
| `closed-book-claude-haiku` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 111 | 1 | 43,709 | 5,956 | 0.003456 USD |
| `closed-book-gpt-6-luna` | gpt-6-luna | `openai/gpt-6-luna` | chat | 183 | 183 | 0 | 0 | no price |
| `closed-book-gpt-6-luna` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 145 | 8 | 49,961 | 7,071 | 0.004016 USD |

## Paired comparison with `deepseek-flash`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `claude-haiku` | 0.00 [-0.02, +0.02] | -0.02 [-0.04, -0.01] | 0.00 [-0.05, +0.04] | 0.00 [0.00, 0.00] | 0.00 [-0.02, +0.02] |
| `gpt-6-luna` | 0.00 [-0.02, +0.02] | -0.02 [-0.03, 0.00] | -0.04 [-0.09, +0.01] | 0.00 [0.00, 0.00] | -0.01 [-0.02, 0.00] |
| `closed-book-deepseek-flash` | -0.37 [-0.47, -0.28] | — | — | -0.50 [-0.78, -0.22] | +0.20 [+0.12, +0.28] |
| `closed-book-claude-haiku` | -0.48 [-0.59, -0.37] | — | — | -0.28 [-0.61, 0.00] | +0.32 [+0.21, +0.42] |
| `closed-book-gpt-6-luna` | -0.33 [-0.44, -0.23] | — | — | -0.17 [-0.39, 0.00] | +0.11 [+0.05, +0.19] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash` | 0.95 | 1.00 | 1.00 | 0.95 | 0.99 | 1.00 | 0.95 | 1.00 | 1.00 |
| `claude-haiku` | 0.97 | 0.99 | 1.00 | 0.96 | 0.96 | 0.98 | 0.92 | 0.98 | 1.00 |
| `gpt-6-luna` | 0.95 | 0.98 | 1.00 | 0.98 | 0.98 | 0.98 | 0.93 | 0.98 | 1.00 |
| `closed-book-deepseek-flash` | 0.69 | — | 1.00 | 0.53 | — | 1.00 | 0.54 | — | 1.00 |
| `closed-book-claude-haiku` | 0.56 | — | 1.00 | 0.47 | — | 1.00 | 0.39 | — | 1.00 |
| `closed-book-gpt-6-luna` | 0.68 | — | 1.00 | 0.64 | — | 1.00 | 0.56 | — | 1.00 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (20) | paraphrase (10) | aggregation (10) | multi-hop (6) | unanswerable (6) | detail (6) | cross-book (3) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `deepseek-flash` | 0.99 | 1.00 | 0.87 | 0.94 | 1.00 | 0.94 | 0.89 |
| `claude-haiku` | 1.00 | 0.97 | 0.83 | 0.94 | 1.00 | 1.00 | 0.89 |
| `gpt-6-luna` | 1.00 | 1.00 | 0.83 | 0.94 | 1.00 | 0.97 | 0.89 |
| `closed-book-deepseek-flash` | 0.67 | 0.55 | 0.67 | 0.47 | 0.50 | 0.19 | 0.89 |
| `closed-book-claude-haiku` | 0.53 | 0.42 | 0.58 | 0.36 | 0.72 | 0.11 | 0.89 |
| `closed-book-gpt-6-luna` | 0.74 | 0.58 | 0.73 | 0.39 | 0.83 | 0.19 | 1.00 |

## Failures

### Worst answerable questions of `deepseek-flash`

**alice-030** (aggregation, correctness 0.50): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- en: "The Queen ordered the three gardeners beheaded ("Off with their heads!") [alice/en/c08/p026]. She also screamed "Off with her head!" at Alice [alice/en/c08/p018], and during the croquet game she repeatedly shouted "Off with his head!" or "Off with her head!" at players, so that all players except the King, the Queen and Alice were under sentence of execution [alice/en/c09/p036]. She also ordered t …" — grade 1: The answer includes the three gardeners, Alice, the Cheshire Cat, and players generally, but omits the Duchess, who is named in the reference.; evidence in the passages 0.50
- ru: "Королева приказала отрубить головы трём садовникам, которые возились у розового дерева [alice/en/c08/p026]. Она также кричала «Отрубить ей голову!» об Алисе, когда та сказала, что это не её дело [alice/en/c08/p017, alice/en/c08/p018]. Кроме того, она велела отрубить голову Чеширскому Коту [alice/en/c08/p058, alice/en/c08/p059]." — grade 1: The answer includes the three gardeners, Alice, and the Cheshire Cat, but omits the Duchess (and the Hatter from the Hatter's story), which are part of the reference.; evidence in the passages 0.50
- sv: "Hjärter dam beordrade att trädgårdsmästarna skulle halshuggas, och soldaterna rapporterade att deras huvuden var borta [alice/en/c08/p026, alice/en/c08/p029]. Hon skrek också "Off with her head!" om Alice [alice/en/c08/p018] och beordrade att Cheshirekatten skulle halshuggas [alice/en/c08/p059]." — grade 1: The answer includes the three gardeners, Alice, and the Cheshire Cat, but omits the Duchess (and the Hatter from the Hatter's story).; evidence in the passages 0.50

**oz-036** (aggregation, correctness 0.50): What obstacles did the travellers meet on the way south to Glinda? — reference: Fighting trees, a wall around the China Country, a giant spider in a forest, and the Hammer-Heads on a hill.

- en: "The road south was said to be full of dangers, with wild beasts in the woods and a race of queer men who did not like strangers crossing their country [oz/en/c19/p036]. In a thick wood, the branches of the first trees bent down, seized the Scarecrow and tossed him back, and the Tin Woodman had to chop a branch in two so the party could pass [oz/en/c20/p015, oz/en/c20/p016, oz/en/c20/p022, oz/en/c2 …" — grade 1: The answer mentions the fighting trees and the china wall, which match the reference, but it omits the giant spider in the forest and the Hammer-Heads on the hill.; evidence in the passages 0.50
- ru: "На пути на юг путешественникам грозили дикие звери в лесах и странный народ, не любящий чужаков [oz/en/c19/p036]. В лесу деревья напали на них: ветви схватили Страшилу и отбросили его, а Дровосек разрубил ветку и освободил путь [oz/en/c20/p016, oz/en/c20/p022, oz/en/c20/p023]. Затем на холме безрукие Гаммерхеды преградили им дорогу, и один из них сбил Страшилу ударом головы [oz/en/c23/p005, oz/en/ …" — grade 1: The answer mentions the fighting trees and the Hammer-Heads, but omits the wall around the China Country and the giant spider in the forest.; evidence in the passages 0.75
- sv: "På vägen söderut mötte de Fighting Trees, som grep och kastade tillbaka Scarecrow, men Tin Woodman högg av grenarna så att de kunde passera [oz/en/c20/p019, oz/en/c20/p022, oz/en/c20/p023]. De mötte också en hög vit porslinsmur som de måste klättra över [oz/en/c20/p025, oz/en/c20/p027]. Senare hindrades de av de armlösa Hammer-Heads, vars huvud sköt fram och stötte Scarecrow nedför backen [oz/en/c …" — grade 1: The answer mentions the Fighting Trees, the porcelain wall (China Country), and the Hammer-Heads, but omits the giant spider in the forest, which is part of the reference.; evidence in the passages 0.50

**alice-039** (detail, correctness 0.67): What were the names of the three sisters in the Dormouse's story? — reference: Elsie, Lacie and Tillie.

- en: "The three little sisters were named Elsie, Lacie, and Tillie [alice/en/c07/p070]." — grade 2: The answer matches the reference exactly, listing all three names: Elsie, Lacie, and Tillie.; evidence in the passages 1.00
- ru: "В passages нет ни Сони, ни истории, рассказанной ею; в главе о безумном чаепитии Сурок рассказывает о трёх сёстрах по имени Элси, Лэси и Тилли, но Соня там не упоминается [alice/en/c07/p070]." — refused; evidence in the passages 1.00
- sv: "De tre systrarna hette Elsie, Lacie och Tillie [alice/en/c07/p070]." — grade 2: The answer gives exactly the three names from the reference: Elsie, Lacie and Tillie.; evidence in the passages 1.00

**jungle-book-024** (aggregation, correctness 0.67): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- en: "Baloo taught Mowgli the Law of the Jungle, including the Wood and Water Laws and the Master Words of the Jungle [jungle-book/en/c03/p003, jungle-book/en/c03/p008]. Bagheera taught Mowgli that he must never kill or eat cattle, and showed him how to climb for honey [jungle-book/en/c01/p071, jungle-book/en/c01/p071]." — grade 1: The answer correctly states Baloo's teachings (Law of the Jungle, Wood and Water Laws, Master Words) and Bagheera's teaching of climbing for honey. It adds the cattle rule (which is accurate to the book) but omits Bagheera's warning about traps, so one part of the reference is missing.; evidence in the passages 1.00
- ru: "Балу учил Маугли Закону Джунглей: отличать гнилую ветку от крепкой, вежливо говорить с дикими пчёлами, с Мангом-Летучей Мышью и предупреждать водяных змей, а также Зову Чужака на охоте [jungle-book/en/c03/p003]. Кроме того, Балу обучал его Мастерским Словам Джунглей, которые защищают от птиц, Змеиного народа и всех четвероногих охотников, кроме собственной стаи [jungle-book/en/c03/p008]. Багира же …" — grade 2: The answer covers Baloo teaching the Law of the Jungle and the Master Words, and Bagheera showing how to get honey and warning about cattle/traps (the bull purchase relates to the warning about not touching cattle). It matches the reference's core content, with extra details that do not contradict i …; evidence in the passages 1.00
- sv: "Baloo lärde Mowgli djungelns lag, inklusive djungelns mästarord som skyddar honom mot fåglar och ormfolket [jungle-book/en/c03/p008, jungle-book/en/c03/p003]. Bagheera berättade för Mowgli att han aldrig får röra eller äta nötboskap, på grund av tjuren som köpte honom in i flocken [jungle-book/en/c01/p071]. Passagerna nämner inte att Bagheera lärde honom något annat." — grade 1: The answer correctly states that Baloo taught Mowgli the Law of the Jungle and the Master Words, matching the reference. However, it does not mention Bagheera showing Mowgli how to climb for honey or warning him about traps; instead it gives a different detail (not touching cattle) and claims nothin …; evidence in the passages 0.50

**jungle-book-034** (multi-hop, correctness 0.67): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- en: "Hathi the Wild Elephant took Mowgli down to a pool to get the Snake Word from a water-snake, because Baloo could not pronounce it [jungle-book/en/c03/p020]." — grade 2: The answer matches the reference exactly in meaning: Hathi took Mowgli to a pool to get the Snake Word from a water-snake, and Baloo could not pronounce it.; evidence in the passages 1.00
- ru: "Змеиное слово для Маугли получил Хатхи Дикий Слон, который свёл Маугли к водоёму, чтобы взять его у водяной змеи [jungle-book/en/c03/p020]. Балу не мог сделать это сам, потому что не умел произносить это слово [jungle-book/en/c03/p020]." — grade 2: The answer matches the reference fully: Hathi the Wild Elephant obtained the Snake Word for Mowgli from a water-snake at a pool, and Baloo could not do it because he could not pronounce it.; evidence in the passages 1.00
- sv: "Passagerna nämner inget om något "Ormord" för Mowgli, och de förklarar inte heller varför Baloo inte kunde göra det själv; de visar i stället att Baloo och Bagheera gick för att hämta Kaa för att rädda Mowgli från Bandar-log [jungle-book/en/c03/p060, jungle-book/en/c03/p064]." — refused; evidence in the passages 0.00

**oz-060** (cross-book, correctness 0.67): In which story is a girl's house carried away by a cyclone, and where does it land? — reference: The Wonderful Wizard of Oz: Dorothy's house from Kansas lands in the country of the Munchkins, on the Wicked Witch of the East.

- en: "In The Wonderful Wizard of Oz, a cyclone lifts Dorothy's house and carries it miles away, setting it down gently in a country of marvelous beauty [oz/en/c02/p014, oz/en/c02/p015, oz/en/c03/p003]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz and that Dorothy's house is carried by a cyclone, but it does not specify that it lands in the country of the Munchkins/on the Wicked Witch of the East, only saying 'a country of marvelous beauty.'; evidence in the passages 1.00
- ru: "Дом Дороти уносит циклоном, и он приземляется в стране чудесной красоты, среди зелёных лужаек, деревьев с плодами и цветов [oz/en/c02/p014, oz/en/c02/p015, oz/en/c03/p003]." — grade 1: The answer identifies Dorothy's house being carried by a cyclone, but it does not name the story (The Wonderful Wizard of Oz) and gives a vague description of the landing place instead of the land of the Munchkins / on the Wicked Witch of the East.; evidence in the passages 0.50
- sv: "I berättelsen om Dorothy i Kansas blåser en cyklon bort hennes hus, och det landar i ett vackert land där hon möter munchkinerna [oz/en/c02/p014, oz/en/c03/p003, oz/en/c03/p007]." — grade 2: The answer identifies the story (Dorothy in Kansas, i.e., The Wonderful Wizard of Oz) and says the house lands in the land of the Munchkins, matching the reference. It omits the detail that it lands on the Wicked Witch of the East, but the core location is correct.; evidence in the passages 1.00

**jungle-book-002** (fact, correctness 0.83): Why did Shere Khan's mother call him Lungri? — reference: Lungri means the Lame One: he has been lame in one foot from birth, which is why he kills cattle.

- en: "Shere Khan's mother did not call him Lungri for nothing because he had been lame in one foot from his birth [jungle-book/en/c01/p012]." — grade 1: The answer states that Shere Khan was lame in one foot from birth, matching the reference's explanation of why he was called Lungri. It omits the explicit meaning 'the Lame One' and the detail about killing cattle, but the core reason is present.; evidence in the passages 1.00
- ru: "Мать Шерхана называла его Лунгри (Хромой) потому, что он был хром на одну лапу с рождения [jungle-book/en/c01/p012]." — grade 2: The answer correctly states that Lungri means 'the Lame One' and that he was lame in one foot from birth, matching the reference. The detail about killing cattle is omitted but not contradicted.; evidence in the passages 1.00
- sv: "Shere Khans mor kallade honom Lungri [den lame] därför att han hade varit lam i en fot sedan födseln [jungle-book/en/c01/p012]." — grade 2: The answer states that his mother called him Lungri (the Lame One) because he had been lame in one foot since birth, matching the reference. The detail about killing cattle is omitted but not required for the core meaning.; evidence in the passages 1.00

### Unanswerable questions that `deepseek-flash` answered (0 of 18 queries)


### Largest correctness losses of `claude-haiku` against `deepseek-flash`

**jungle-book-019** (paraphrase, -0.33): What excuse did the camel give for stampeding through the tents at night?

- sv: "Passagerna säger inte att kamelen gav någon ursäkt för att ha stormat genom lägret. Kamelen säger i stället att de hade dåliga drömmar på natten och var rädda [jungle-book/en/c13/p015], och när muldjuret konfronterar den säger det bara att den skulle bli bestraffad på morgonen [jungle-book/en/c13/p008]." — refused; evidence in the passages 1.00

**jungle-book-026** (aggregation, -0.17): Which snakes did Rikki-tikki fight in the garden and the house?

- ru: "Рикки-Тикки сражался с коброй Карайт, которую убил укусом, а затем с коброй Нагом и его женой Нагайной [jungle-book/en/c09/p038, jungle-book/en/c09/p054]. Нагайна пыталась напасть на Тедди в веранде и в итоге была вынуждена бежать, после чего Рикки-Тикки продолжил бой с ней [jungle-book/en/c09/p090, jungle-book/en/c09/p102]. Точно указано, что Нага и Карайт — это кобры, а в отрывках нет прямого ук …" — grade 1: The answer names Karait, Nag and Nagaina, matching the reference snakes. However, it incorrectly calls Karait a cobra (the reference describes him as a little dusty brown snakeling, distinct from the cobras Nag and Nagaina).; evidence in the passages 0.00

**oz-035** (aggregation, -0.17): Where did each of Dorothy's three companions end up as a ruler?

- sv: "Scarecrow blev härskare över Smaragdstaden, eftersom Oz gjorde honom till sin efterträdare och folket gillade honom. [oz/en/c24/p012, oz/en/c19/p005] Tin Woodman ville härska över Winkies i Västerlandets gula land, men passagerna säger inte uttryckligen att han blev deras härskare, eftersom han fick ett gyllene oljekanna och lämnade dem. [oz/en/c24/p017, oz/en/c14/p026] Lejonet blev kung över djur …" — grade 1: The answer correctly states the Scarecrow rules the Emerald City and the Lion became king of the beasts in the forest. For the Tin Woodman it says he wanted to rule the Winkies in the West but claims the passages don't explicitly say he became their ruler, which contradicts the reference stating he  …; evidence in the passages 1.00

### Largest correctness losses of `gpt-6-luna` against `deepseek-flash`

**jungle-book-026** (aggregation, -0.33): Which snakes did Rikki-tikki fight in the garden and the house?

- en: "In the garden, Rikki-tikki fought Nagaina; in the house, he fought Nag and Karait. [jungle-book/en/c09/p102, jungle-book/en/c09/p038, jungle-book/en/c09/p058]" — grade 1: The answer names all three snakes (Karait, Nag, Nagaina) but assigns the wrong locations: Nagaina was fought in the house, and Nag was fought in the garden, not the reverse.; evidence in the passages 0.00
- sv: "I huset slogs Rikki-tikki med Karait och Nag; i trädgården slogs han med Nagaina. [jungle-book/en/c09/p038, jungle-book/en/c09/p099, jungle-book/en/c09/p109]" — grade 1: The answer names Karait, Nag and Nagaina, matching the reference snakes, but it misplaces the fights: Karait was fought in the garden, not the house, and Nag was fought in the bathroom (house), while Nagaina was fought both in the house and garden. The reference does not specify locations, but the a …; evidence in the passages 0.33

**oz-033** (aggregation, -0.17): In which forms did Oz appear to Dorothy and each of her three companions?

- en: "Oz appeared to Dorothy as an enormous Head, to the Scarecrow as a lovely Lady, and to the Tin Woodman as a terrible Beast. The passages do not say which form Oz appeared to the Lion in. [oz/en/c12/p025, oz/en/c12/p054, oz/en/c12/p069, oz/en/c16/p036, oz/en/c16/p037, oz/en/c16/p038]" — grade 1: The answer correctly gives the forms for Dorothy, the Scarecrow, and the Tin Woodman, but omits the Lion's form (a Ball of Fire) and incorrectly says the passages do not state it.; evidence in the passages 1.00

**oz-047** (detail, -0.17): At what time did the frightened Wizard tell the travellers to come to the Throne Room after the Witch was dead?

- sv: "Han bad dem komma till tronsalen nästa morgon klockan nio minuter över nio. [oz/en/c16/p013, oz/en/c16/p015]" — grade 1: The answer states 'next morning at nine minutes past nine', which matches the reference's 'four minutes after nine o'clock the next morning' in the morning/next day part but gives the wrong minute (nine instead of four).; evidence in the passages 1.00

### Largest correctness losses of `closed-book-deepseek-flash` against `deepseek-flash`

**alice-033** (multi-hop, -1.00): Which juror ended up writing with a finger instead of a pencil, and why?

- en: "None of these three books (The Wonderful Wizard of Oz, Alice's Adventures in Wonderland, The Jungle Book) contains a jury or jurors writing with a finger instead of a pencil." — refused
- ru: "В книгах «Волшебник страны Оз», «Алиса в Стране чудес» и «Книга джунглей» нет присяжных, поэтому вопрос не относится к их содержанию." — refused
- sv: "Jag känner inte igen denna händelse från någon av de tre böckerna; frågan verkar inte gälla deras innehåll." — refused

**jungle-book-019** (paraphrase, -1.00): What excuse did the camel give for stampeding through the tents at night?

- en: "The book does not say this; no camel stampedes through tents at night in The Wonderful Wizard of Oz, Alice's Adventures in Wonderland, or The Jungle Book." — refused
- ru: "В «Книге джунглей» нет эпизода, где верблюд оправдывается за ночной бег сквозь палатки." — refused
- sv: "Den frågan gäller Kiplings dikt "How the Camel Got His Hind Legs" (ur Just So Stories), inte Djungelboken, och någon sådan ursäkt förekommer inte i Djungelboken." — refused

**jungle-book-035** (detail, -1.00): How long was Kaa the Rock Python?

- en: "The book does not state Kaa's length; it only describes him as a large rock python." — refused
- ru: "Книга не указывает точную длину Каа; в «Книге джунглей» говорится лишь, что он очень крупный питон, но конкретных измерений не приводится." — refused
- sv: "Boken anger inte hur lång Kaa var; Kipling beskriver honom som en stor klipppyton men ger ingen längd." — refused

**jungle-book-037** (detail, -1.00): How many eggs did Rikki-tikki find in the melon bed?

- en: "Rikki-tikki found three eggs in the melon bed — the cobra Nagaina's eggs." — grade 0: The reference says twenty-five eggs; the answer says three, which contradicts the reference.
- ru: "В книге не говорится, сколько именно яиц нашёл Рикки-Тикки-Тави в грядке с дынями." — refused
- sv: "Boken nämner inte att Rikki-Tikki-Tavi hittade några ägg i en melonbädd; han hittade ormägg i en jordhög, men inga ägg i en melonbädd." — refused

**oz-020** (fact, -1.00): Why did the Wizard decide to let Dorothy see him?

- en: "The Wizard let Dorothy see him because he was tired of being bothered by her and wanted to get rid of her. He agreed to grant her request only if she would kill the Wicked Witch of the West first." — grade 0: The answer gives a different motive (tired of her, wanting to get rid of her) and does not mention the soldier telling him about the silver shoes and the mark on her forehead, which is the reference reason.
- ru: "Волшебник согласился принять Дороти, потому что она настаивала на встрече, а он не хотел, чтобы она и её друзья считали его обманщиком. Он тянул время и откладывал аудиенцию, но в конце концов уступил её просьбам." — grade 0: The answer explains the Wizard's reluctance and eventual concession, but does not mention the key reason from the reference: the soldier told him about Dorothy's silver shoes and the mark on her forehead.
- sv: "Trollkarlen (Oz) förklarade att han lät Dorothy och hennes följeslagare se honom eftersom de hade uppfyllt hans krav – Dorothy hade dödat den onda häxan från Öst och skaffat trollkarlen hennes trollstav – och han ville nu hålla sitt löfte att uppfylla deras önskningar. Han visade sig dock motvilligt, eftersom han hade låtsats vara en stor trollkarl och var rädd att avslöjas." — grade 0: The reference says the reason was that the soldier told him about her silver shoes and the mark on her forehead. The answer instead says it was because Dorothy had fulfilled his requirements (killed the Wicked Witch of the East, brought the wand) and he wanted to keep his promise, which is a differe …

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

- en: "Mowgli asked Kaa, the python, to tell Baloo and Bagheera where the monkeys were taking him, which Kaa did by sending the message through the jungle's creatures." — grade 0: The reference says Mowgli asked Rann the Kite, but the answer says he asked Kaa the python, which contradicts the reference.
- ru: "Маугли обратился к Каа, удаву, чтобы тот сообщил Балу и Багире, куда обезьяны унесли его. Каа передал им весть, и они отправились на выручку в город обезьян." — grade 0: The reference says Mowgli turned to Rann the Kite, but the answer says he turned to Kaa the python, which contradicts the reference.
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

- en: "The White Rabbit wrote with his finger because he had no pencil." — grade 0: The reference says Bill the Lizard wrote with a finger because Alice took away his squeaking pencil. The answer names the White Rabbit and gives a different reason, contradicting the reference.
- ru: "Присяжный № 7 писал пальцем: его карандаш сломался, и он обмакнул палец в чернила, чтобы продолжить писать." — grade 0: The reference says Bill the Lizard wrote with his finger because Alice took away his pencil; the answer instead says juror #7's pencil broke and he dipped his finger in ink, which contradicts the reference's cause.
- sv: "Boken säger inte vilken jurymedlem som skrev med ett finger i stället för en penna, eller varför." — refused

**jungle-book-009** (fact, -1.00): What was the name of the white seal's mother?

- en: "The book does not give the white seal's mother a name." — refused
- ru: "Не могу ответить: в этих книгах нет белого котика с названной матерью." — refused
- sv: "Boken anger inte vad den vita sälens mor hette." — refused

**jungle-book-019** (paraphrase, -1.00): What excuse did the camel give for stampeding through the tents at night?

- en: "The camel said he had seen a ghost." — grade 0: The reference says the camel's excuse was having bad dreams, but the answer says he claimed to have seen a ghost, which is a different excuse and contradicts the reference.
- ru: "В «Книге джунглей» нет эпизода, где верблюд оправдывает ночной бег сквозь палатки." — refused
- sv: "Kamelen sade att den hade fått en tagg i foten." — grade 0: The answer says the camel claimed to have a thorn in its foot, which contradicts the reference that the excuse was having had very bad dreams.

**jungle-book-035** (detail, -1.00): How long was Kaa the Rock Python?

- en: "The book does not state Kaa’s length." — refused
- ru: "В книге длина скального питона Каа не указана." — refused
- sv: "Boken anger inte hur lång Kaa var." — refused

**jungle-book-037** (detail, -1.00): How many eggs did Rikki-tikki find in the melon bed?

- en: "Rikki-tikki-tavi is from a story in *The Jungle Book*, but the book does not state how many eggs he found in the melon bed." — refused
- ru: "Он нашел пять яиц." — grade 0: The reference says twenty-five eggs, but the answer says five eggs, which contradicts the reference.
- sv: "Boken anger inte hur många ägg Rikki-tikki-tavi hittade i melonbädden." — refused

## Conclusion

The same answers as the [Haiku-judged report](2026-12-11_EXP-07_cloud-models-dev.md), judged by DeepSeek V4.1 Flash (another family than Claude and Luna, the same as the DeepSeek answers). Correctness moves by at most 0.02 and the ranking is unchanged: the model comparison does not depend on the judge.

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

