# EXP-08 — neighbors-dev

| | |
|---|---|
| Date | 2026-12-15 |
| Commit | `04b3fe6+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions (55 answerable, 6 unanswerable), 183 queries in en, ru, sv |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `neighbors-0-b2000` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 4 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order | Retrieval |
|---|---|---|---|---|---|
| `neighbors-0-b2000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `neighbors-1-b2000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank / ±1 paragraphs | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `neighbors-2-b2000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank / ±2 paragraphs | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `neighbors-0-b4000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 4,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `neighbors-1-b4000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 4,000 / rank / ±1 paragraphs | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | context-recall |
|---|---|---|---|---|---|---|---|---|---|
| `neighbors-0-b2000` | 0.94 [0.90, 0.98] | 0.90 [0.84, 0.96] | 0.99 [0.98, 1.00] | **0.99 [0.97, 1.00]** | **0.89 [0.82, 0.95]** | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.03]** | **1.00 [1.00, 1.00]** | 0.94 [0.89, 0.98] |
| `neighbors-1-b2000` | 0.94 [0.90, 0.97] | 0.89 [0.81, 0.95] | **1.00 [0.99, 1.00]** | **0.99 [0.98, 1.00]** | 0.88 [0.81, 0.94] | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.03]** | 0.99 [0.97, 1.00] | 0.92 [0.87, 0.97] |
| `neighbors-2-b2000` | 0.94 [0.89, 0.97] | 0.88 [0.80, 0.95] | 0.99 [0.99, 1.00] | **0.99 [0.98, 1.00]** | 0.87 [0.80, 0.93] | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.02]** | 0.99 [0.97, 1.00] | 0.92 [0.86, 0.96] |
| `neighbors-0-b4000` | 0.95 [0.91, 0.98] | 0.90 [0.83, 0.96] | 0.99 [0.98, 1.00] | **0.99 [0.97, 1.00]** | **0.89 [0.82, 0.95]** | 0.94 [0.83, 1.00] | **0.01 [0.00, 0.03]** | 0.98 [0.96, 1.00] | **0.95 [0.90, 0.98]** |
| `neighbors-1-b4000` | **0.96 [0.92, 0.99]** | **0.93 [0.85, 0.98]** | 0.99 [0.97, 1.00] | **0.99 [0.98, 1.00]** | **0.89 [0.82, 0.95]** | 0.94 [0.83, 1.00] | **0.01 [0.00, 0.02]** | 0.99 [0.97, 1.00] | **0.95 [0.90, 0.98]** |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|
| `neighbors-0-b2000` | 0 | 0 | 2 | 0 | 0 | 7.6 / 1,849 | 2,411 / 114 | 2.36 / 5.32 ms | 12 / 35 ms | 0.0144 |
| `neighbors-1-b2000` | 0 | 0 | 0 | 0 | 0 | 5.5 / 1,825 | 2,398 / 108 | 995 / 1781 ms | 998 / 1784 ms | 0.0141 |
| `neighbors-2-b2000` | 0 | 0 | 0 | 1 | 0 | 4.6 / 1,776 | 2,346 / 111 | 1004 / 1702 ms | 1006 / 1703 ms | 0.0140 |
| `neighbors-0-b4000` | 0 | 0 | 0 | 0 | 0 | 9.7 / 2,411 | 2,995 / 111 | 979 / 1739 ms | 981 / 1741 ms | 0.0164 |
| `neighbors-1-b4000` | 0 | 0 | 0 | 0 | 0 | 9.4 / 3,132 | 3,728 / 114 | 1021 / 1882 ms | 1023 / 1884 ms | 0.0191 |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `neighbors-0-b2000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `neighbors-0-b2000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 366 | 366 | 0 | 0 | no price |
| `neighbors-0-b2000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 326 | 326 | 0 | 0 | no price |
| `neighbors-1-b2000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `neighbors-1-b2000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 366 | 183 | 438,903 | 19,944 | 0.024341 USD |
| `neighbors-1-b2000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 326 | 34 | 651,800 | 41,616 | 0.085988 USD |
| `neighbors-2-b2000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `neighbors-2-b2000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 366 | 183 | 429,388 | 20,405 | 0.02393 USD |
| `neighbors-2-b2000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 328 | 39 | 641,627 | 41,824 | 0.085075 USD |
| `neighbors-0-b4000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `neighbors-0-b4000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 366 | 206 | 493,414 | 18,305 | 0.025303 USD |
| `neighbors-0-b4000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 327 | 75 | 722,805 | 37,416 | 0.090989 USD |
| `neighbors-1-b4000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,113 | 1,113 | 0 | 0 | no price |
| `neighbors-1-b4000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 366 | 185 | 677,188 | 20,695 | 0.031753 USD |
| `neighbors-1-b4000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 329 | 41 | 971,070 | 42,041 | 0.118128 USD |

## Paired comparison with `neighbors-0-b2000`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `neighbors-1-b2000` | 0.00 [-0.02, +0.02] | 0.00 [-0.01, +0.01] | -0.01 [-0.04, +0.02] | 0.00 [0.00, 0.00] | 0.00 [-0.02, +0.02] |
| `neighbors-2-b2000` | -0.01 [-0.03, +0.02] | 0.00 [-0.01, +0.01] | -0.02 [-0.05, +0.01] | 0.00 [0.00, 0.00] | -0.01 [-0.02, 0.00] |
| `neighbors-0-b4000` | 0.00 [-0.01, +0.02] | 0.00 [-0.01, +0.01] | 0.00 [-0.03, +0.02] | -0.06 [-0.17, 0.00] | 0.00 [0.00, 0.00] |
| `neighbors-1-b4000` | +0.02 [0.00, +0.04] | -0.01 [-0.03, +0.01] | 0.00 [-0.02, +0.02] | -0.06 [-0.17, 0.00] | -0.01 [-0.02, 0.00] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `neighbors-0-b2000` | 0.96 | 1.00 | 1.00 | 0.94 | 1.00 | 1.00 | 0.93 | 0.98 | 1.00 |
| `neighbors-1-b2000` | 0.94 | 1.00 | 1.00 | 0.95 | 0.99 | 0.98 | 0.94 | 1.00 | 0.98 |
| `neighbors-2-b2000` | 0.95 | 1.00 | 1.00 | 0.95 | 0.99 | 0.98 | 0.91 | 0.99 | 0.98 |
| `neighbors-0-b4000` | 0.96 | 0.99 | 1.00 | 0.94 | 1.00 | 0.97 | 0.94 | 0.99 | 0.98 |
| `neighbors-1-b4000` | 0.96 | 0.99 | 1.00 | 0.97 | 0.97 | 1.00 | 0.95 | 1.00 | 0.97 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (20) | paraphrase (10) | aggregation (10) | multi-hop (6) | unanswerable (6) | detail (6) | cross-book (3) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `neighbors-0-b2000` | 0.98 | 1.00 | 0.82 | 0.94 | 1.00 | 0.94 | 0.89 |
| `neighbors-1-b2000` | 1.00 | 0.97 | 0.80 | 0.94 | 1.00 | 1.00 | 0.78 |
| `neighbors-2-b2000` | 0.98 | 0.97 | 0.80 | 0.94 | 1.00 | 1.00 | 0.83 |
| `neighbors-0-b4000` | 0.99 | 0.98 | 0.85 | 0.94 | 0.94 | 0.94 | 0.83 |
| `neighbors-1-b4000` | 1.00 | 1.00 | 0.87 | 0.94 | 0.94 | 1.00 | 0.83 |

## Failures

### Worst answerable questions of `neighbors-0-b2000`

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

### Unanswerable questions that `neighbors-0-b2000` answered (0 of 18 queries)


### Largest correctness losses of `neighbors-1-b2000` against `neighbors-0-b2000`

**oz-027** (paraphrase, -0.33): Why could the good old witch not free the little blue people herself?

- en: "The passages do not mention any "little blue people"; they say the Wicked Witch of the East held the Munchkins in bondage, and the Witch of the North explains she could not have set them free herself because she was not as powerful as the Wicked Witch was [oz/en/c03/p015, oz/en/c03/p021]." — refused; evidence in the passages 1.00

**jungle-book-026** (aggregation, -0.17): Which snakes did Rikki-tikki fight in the garden and the house?

- en: "Rikki-tikki fought Nag, whom he caught by the hood in the bathroom and who was dead before the big man blew him in two [jungle-book/en/c09/p099]. He also fought Nagaina, Nag's mate, chasing her down the path and into the rat-hole where she and Nag used to live [jungle-book/en/c09/p103, jungle-book/en/c09/p104]." — grade 1: The answer correctly names the cobras Nag and Nagaina that Rikki-tikki fought, but omits Karait, the little dusty brown snakeling, which is part of the reference answer.; evidence in the passages 0.00
- sv: "Rikki-tikki slogs med kobrorna Nag och Nagaina [jungle-book/en/c09/p109]. Han fångade Nag vid huvan i badrummet [jungle-book/en/c09/p099], och Nagaina kämpade han mot på verandan och förföljde henne nedför stigen [jungle-book/en/c09/p102, jungle-book/en/c09/p103]." — grade 1: The answer correctly names the cobras Nag and Nagaina, but omits Karait, the small dusty brown snakeling, which is part of the reference answer. This makes it partly correct.; evidence in the passages 0.33

**jungle-book-044** (cross-book, -0.17): In which story is a human baby raised by wolves?

- ru: "В истории «Братья Маугли» из «Книги джунглей» человеческого младенца воспитывают волки: Мать-Волк (Ракша) решает оставить его и называет его Маугли, а затем он растёт среди волчат [jungle-book/en/c01/p046, jungle-book/en/c01/p070, jungle-book/en/c01/p071]." — grade 1: The answer correctly identifies The Jungle Book and that wolves raise the human infant Mowgli, mentioning Mother Wolf (Raksha). It omits Father Wolf and the Seeonee Pack, and includes a slightly garbled title ('Братья Маугли'), but the core fact matches the reference.; evidence in the passages 1.00

**oz-035** (aggregation, -0.17): Where did each of Dorothy's three companions end up as a ruler?

- ru: "Страшила стал правителем Изумрудного города [oz/en/c24/p012, oz/en/c19/p005]. Железный Дровосек хотел вернуться в страну Мигунов и править ими [oz/en/c24/p017]. Лев стал королём зверей в большом старом лесу за холмом Тыквоголовых [oz/en/c24/p020, oz/en/c22/p025]." — grade 1: The answer correctly states the Scarecrow rules the Emerald City and the Lion becomes king of the beasts in the forest. However, it says the Tin Woodman wanted to return to the Winkies and rule them, which matches the reference's Winkies-in-the-West rule only partly; it doesn't clearly state he beca …; evidence in the passages 1.00

**oz-060** (cross-book, -0.17): In which story is a girl's house carried away by a cyclone, and where does it land?

- en: "The story is The Wonderful Wizard of Oz: a cyclone lifts the house and carries it miles away [oz/en/c02/p014, oz/en/c02/p015]. The house lands in a country of marvelous beauty, among the Munchkins [oz/en/c03/p003, oz/en/c03/p007]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz, the cyclone carrying the house, and the landing among the Munchkins. It omits that the house falls on the Wicked Witch of the East, which is a missing detail but not a contradiction.; evidence in the passages 1.00
- ru: "Дом Дороти подхватывает циклон и уносит на много миль [oz/en/c02/p014, oz/en/c02/p015]. Приземляется он мягко — для циклона — посреди страны дивной красоты [oz/en/c03/p003]." — grade 1: The answer correctly identifies the story as Dorothy's house being carried off by a cyclone, but it omits the key details from the reference: the book (The Wonderful Wizard of Oz), the landing place (the country of the Munchkins), and that it falls on the Wicked Witch of the East. It only says 'a la …; evidence in the passages 0.50
- sv: "I The Wonderful Wizard of Oz blåser en cyklon bort Dorothys hus, som virvlar runt och lyfts genom luften [oz/en/c02/p014, oz/en/c02/p015]. Huset sätts ner mycket försiktigt i ett land av förunderlig skönhet [oz/en/c03/p003]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz and the cyclone blowing away Dorothy's house, but it does not state where the house lands (the Munchkin country, on the Wicked Witch of the East); it only vaguely says a land of wonderful beauty.; evidence in the passages 0.50

### Largest correctness losses of `neighbors-2-b2000` against `neighbors-0-b2000`

**jungle-book-017** (paraphrase, -0.33): What name did the panther give to the flame that every beast fears?

- sv: "Pantern Bagheera kallade elden för" — grade 0: The answer is truncated and never states the name of the fire; it does not provide 'The Red Flower' or any equivalent, so the reference content is missing.; evidence in the passages 1.00

**jungle-book-026** (aggregation, -0.33): Which snakes did Rikki-tikki fight in the garden and the house?

- en: "Rikki-tikki fought Nag, whom he caught by the hood in the bathroom and who was dead before the big man blew him in two [jungle-book/en/c09/p099]. He also fought Nagaina, who was coiled by Teddy's chair on the veranda and whom he chased down into the rat-hole [jungle-book/en/c09/p090, jungle-book/en/c09/p104]." — grade 1: The answer correctly names the cobras Nag and Nagaina, but omits Karait, the little dusty brown snakeling, which is part of the reference answer. Since part of the reference is missing, it is only partly correct.; evidence in the passages 0.00
- ru: "Рикки-Тикки сражался с маленькой коричневой змейкой Караит, которую он убил укусом в спину [jungle-book/en/c09/p036, jungle-book/en/c09/p038]. В доме он готовился сразиться с коброй Нагом, пробравшимся в ванную комнату [jungle-book/en/c09/p052, jungle-book/en/c09/p058, jungle-book/en/c09/p062]. Про сад в отрывках прямо не сказано, но Нагайна говорит, что сад станет их с Нагом, когда бунгало опусте …" — grade 1: The answer correctly identifies Karait (the small brown snake killed by Rikki-Tikki) and Nag, the cobra in the bathroom, but omits Nagaina, the other cobra the reference names. It is therefore only partly correct.; evidence in the passages 0.00
- sv: "Rikki-tikki slogs med Nag och Nagaina, som var kobror [jungle-book/en/c09/p109]. Han dödade Nag i badrummet [jungle-book/en/c09/p099] och Nagaina i hennes hål, varefter han sade att änkan aldrig skulle komma ut igen [jungle-book/en/c09/p106]." — grade 1: The answer names the cobras Nag and Nagaina correctly, but omits Karait, the little dusty brown snakeling, which is part of the reference. That makes it partly correct.; evidence in the passages 0.33

**oz-002** (fact, -0.17): Why did the Tin Woodman's own axe keep cutting off parts of his body?

- ru: "Злая Волшебница Востока заколдовала его топор, потому что старуха, у которой жила девушка, пообещала ей двух овец и корову за то, чтобы та помешала женитьбе [oz/en/c06/p044]. Поэтому топор скользил и отрубал ему ногу, руки, голову и в конце разрубил тело пополам [oz/en/c06/p044, oz/en/c06/p045, oz/en/c06/p046]." — grade 1: The answer correctly identifies the Wicked Witch of the East as the one who enchanted the axe and gives the motive of preventing the marriage to the Munchkin girl. It misattributes the promise to an old woman who promised sheep and a cow, but the reference says the witch herself was promised by the  …; evidence in the passages 1.00
- sv: "Den onda häxan från Öst förtrollade hans yxa, och när han högg som bäst lät hon yxan slinta så att den skar av honom kroppsdelarna [oz/en/c06/p044, oz/en/c06/p045, oz/en/c06/p046]." — grade 1: The answer correctly identifies the Wicked Witch of the East as the one who enchanted the axe, matching the reference. It omits the reason (her promise to an old woman that he would not marry the Munchkin girl), which is a missing part of the reference.; evidence in the passages 1.00

**oz-060** (cross-book, -0.17): In which story is a girl's house carried away by a cyclone, and where does it land?

- en: "In The Wonderful Wizard of Oz, the house is carried miles away by a cyclone [oz/en/c02/p015]. It lands gently in the midst of a country of marvelous beauty [oz/en/c03/p003]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz and that the house is carried away by a cyclone and lands. However, it omits the key specific detail from the reference: the landing place is the Munchkin country, and the house lands on the Wicked Witch of the East. It only vaguely says 'a  …; evidence in the passages 0.50
- ru: "Дом Дороти подхватывает циклоном и уносит на много миль [oz/en/c02/p014, oz/en/c02/p015]. Циклон опускает дом очень мягко посреди страны дивной красоты [oz/en/c03/p003]." — grade 1: The answer correctly identifies Dorothy's house being carried off by a cyclone and landing gently, which matches the reference's core event. However, it omits the key specifics from the reference: the story (The Wonderful Wizard of Oz), and the precise landing location (the country of the Munchkins, …; evidence in the passages 0.50
- sv: "I The Wonderful Wizard of Oz blåser en cyklon bort Dorothys hus, som virvlar upp i luften och bärs många mil i väg [oz/en/c02/p014, oz/en/c02/p015]. Huset sätts ner mitt i ett land av underbar skönhet [oz/en/c03/p003]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz and that the cyclone carries Dorothy's house away and sets it down in a beautiful land. It omits the specific detail that it lands in the Munchkin country on the Wicked Witch of the East, so it is only partly complete.; evidence in the passages 0.50

### Largest correctness losses of `neighbors-0-b4000` against `neighbors-0-b2000`

**oz-026** (paraphrase, -0.17): What made the companions go astray when they walked back from the west?

- ru: "Когда путники шли на восток, в полдень солнце оказалось у них над головами, и они не знали, где восток, а где запад, поэтому заблудились в больших полях [oz/en/c15/p001]. День за днём они видели перед собой только алые поля [oz/en/c15/p004]." — grade 1: The answer says they were walking east (not returning from the west) and gives the noon sun overhead and getting lost in fields, which matches the core of the reference. However, it misstates the direction of travel as east rather than returning from the west, which contradicts the question's premis …; evidence in the passages 1.00

**oz-060** (cross-book, -0.17): In which story is a girl's house carried away by a cyclone, and where does it land?

- en: "In The Wonderful Wizard of Oz, the cyclone set the house down very gently in the midst of a country of marvelous beauty, the land of the Munchkins [oz/en/c03/p003, oz/en/c03/p007]. The house was carried miles and miles away through the air by the cyclone [oz/en/c02/p015]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz and that the house lands in the land of the Munchkins. It omits that the house falls on the Wicked Witch of the East, but this is a missing detail rather than a contradiction.; evidence in the passages 1.00
- ru: "Дом Дороти уносит циклоном, и он приземляется в стране чудесной красоты, среди зелёных лужаек, деревьев с плодами и цветов [oz/en/c02/p014, oz/en/c02/p015, oz/en/c03/p003]." — grade 1: The answer correctly identifies Dorothy's house being carried off by a cyclone but says it lands in a land of beauty with green lawns, fruit trees and flowers, omitting that it lands in the Munchkin country and kills the Wicked Witch of the East. The landing place is described vaguely and the key de …; evidence in the passages 0.50
- sv: "I The Wonderful Wizard of Oz blåser en cyklon bort Dorothys hus, som virvlar runt och lyfts upp i luften för att bäras många mil [oz/en/c02/p014, oz/en/c02/p015]. Huset landar mjukt i ett land av underbar skönhet, där Dorothy möter munchkinerna [oz/en/c03/p003, oz/en/c03/p007]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz, the cyclone carrying Dorothy's house, and that it lands in the land of the Munchkins. It omits that the house lands on the Wicked Witch of the East, which is a missing detail but not a contradiction.; evidence in the passages 1.00

### Largest correctness losses of `neighbors-1-b4000` against `neighbors-0-b2000`

**oz-060** (cross-book, -0.17): In which story is a girl's house carried away by a cyclone, and where does it land?

- en: "In The Wonderful Wizard of Oz, Dorothy's house is carried away by a cyclone [oz/en/c02/p014, oz/en/c02/p015]. The cyclone sets the house down very gently in the midst of a country of marvelous beauty, the land of the Munchkins [oz/en/c03/p003, oz/en/c03/p007]." — grade 1: The answer correctly identifies The Wonderful Wizard of Oz, Dorothy's house carried by a cyclone, and that it lands in the land of the Munchkins. It omits that it lands on the Wicked Witch of the East, which is a missing detail but not a contradiction.; evidence in the passages 1.00
- ru: "В истории о Дороти дом уносит циклоном: дом поднялся в воздух и его несло мили и мили [oz/en/c02/p014, oz/en/c02/p015]. Циклон опустил дом очень мягко посреди страны чудесной красоты [oz/en/c03/p003]." — grade 1: The answer correctly identifies Dorothy's house being carried off by a cyclone and says it lands in a beautiful country, but it omits the specific location (Munchkin country) and that the house lands on the Wicked Witch of the East, which are key parts of the reference.; evidence in the passages 0.50
- sv: "I berättelsen om Dorothy i Kansas blåser en cyklon bort hennes hus, som virvlar runt och lyfts upp i luften [oz/en/c02/p014, oz/en/c02/p015]. Cyklonen sätter ner huset mycket försiktigt i ett land av förunderlig skönhet, där hon möter de underligaste människor [oz/en/c03/p003, oz/en/c03/p004]." — grade 1: The answer correctly identifies the story as Dorothy from Kansas and that the cyclone carries her house away, but it does not say where the house lands (the Munchkin country, on the Wicked Witch of the East), only describing a vague 'land of wonderful beauty'. Missing the key landing detail makes it …; evidence in the passages 1.00

## Conclusion

Dev, DeepSeek answers judged by Claude Haiku.

- Neighbor paragraphs do not change answers: ±1 / ±2 paragraphs at 2000 tokens 0.00 / −0.01 correctness (fewer
  passages fit the budget); at 4000 tokens ±1 is +0.02 [0.00, +0.04] over 2000 tokens without neighbors, at 1.3× the
  answer cost, and 4000 alone is 0.00. No default change; not run on test.

## Effective configurations

`neighbors-0-b2000`:

```json
{
  "name": "neighbors-0-b2000",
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

`neighbors-1-b2000`:

```json
{
  "name": "neighbors-1-b2000",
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
    "neighbors": 1
  }
}
```

`neighbors-2-b2000`:

```json
{
  "name": "neighbors-2-b2000",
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
    "neighbors": 2
  }
}
```

`neighbors-0-b4000`:

```json
{
  "name": "neighbors-0-b4000",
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
    "contextBudget": 4000,
    "order": "rank",
    "neighbors": 0
  }
}
```

`neighbors-1-b4000`:

```json
{
  "name": "neighbors-1-b4000",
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
    "contextBudget": 4000,
    "order": "rank",
    "neighbors": 1
  }
}
```

