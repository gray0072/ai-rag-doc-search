# EXP-11 — answers-dev

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `3ed22c9+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 38 questions (34 answerable, 4 unanswerable), 76 queries in ru, sv; books alice, jungle-book |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `en` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 6 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context) | Retrieval |
|---|---|---|---|---|---|
| `en` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `native` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `both` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | names | context-recall |
|---|---|---|---|---|---|---|---|---|---|---|
| `en` | **0.93 [0.86, 0.99]** | **0.90 [0.81, 0.97]** | **0.99 [0.97, 1.00]** | **0.99 [0.97, 1.00]** | **0.91 [0.81, 0.99]** | **1.00 [1.00, 1.00]** | 0.03 [0.00, 0.07] | **1.00 [1.00, 1.00]** | **0.76 [0.63, 0.90]** | **0.92 [0.85, 0.99]** |
| `native` | 0.84 [0.75, 0.92] | 0.75 [0.63, 0.87] | 0.96 [0.92, 0.99] | 0.97 [0.93, 1.00] | 0.00 [0.00, 0.00] | **1.00 [1.00, 1.00]** | 0.03 [0.00, 0.07] | **1.00 [1.00, 1.00]** | 0.65 [0.48, 0.82] | 0.00 [0.00, 0.00] |
| `both` | 0.85 [0.76, 0.93] | 0.78 [0.65, 0.90] | 0.98 [0.97, 1.00] | 0.98 [0.96, 1.00] | 0.10 [0.04, 0.16] | **1.00 [1.00, 1.00]** | **0.01 [0.00, 0.04]** | **1.00 [1.00, 1.00]** | 0.69 [0.54, 0.84] | 0.72 [0.58, 0.84] |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `en` | 0 | 0 | 0 | 0 | 0 | 8.0 / 1,857 | 2,439 / 115 | 3.47 / 7.83 ms | 18 / 433 ms | 0.0145 | 0.0139 (10%) |
| `native` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,859 | 2,617 / 118 | 1204 / 2430 ms | 1210 / 2442 ms | 0.0154 | 0.0144 (14%) |
| `both` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,856 | 2,571 / 118 | 1099 / 2264 ms | 1104 / 2268 ms | 0.0152 | 0.0143 (13%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `en` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,006 | 1,006 | 0 | 0 | no price |
| `en` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 152 | 152 | 0 | 0 | no price |
| `en` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 132 | 132 | 0 | 0 | no price |
| `native` | gemini-embedding | `google/gemini-embedding-001` | embedding | 2,674 | 2,674 | 0 | 0 | no price |
| `native` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 155 | 79 | 198,967 | 9,026 | 0.010942 USD |
| `native` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 132 | 2 | 268,645 | 18,961 | 0.036345 USD |
| `both` | gemini-embedding | `google/gemini-embedding-001` | embedding | 2,674 | 2,674 | 0 | 0 | no price |
| `both` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 158 | 92 | 169,035 | 7,460 | 0.009231 USD |
| `both` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 134 | 27 | 234,633 | 14,577 | 0.030752 USD |

## Paired comparison with `en`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `native` | -0.09 [-0.16, -0.01] | -0.03 [-0.07, 0.00] | -0.91 [-0.99, -0.81] | 0.00 [0.00, 0.00] | 0.00 [-0.06, +0.06] |
| `both` | -0.07 [-0.15, 0.00] | -0.01 [-0.02, 0.00] | -0.82 [-0.91, -0.71] | 0.00 [0.00, 0.00] | -0.01 [-0.07, +0.03] |

## Per language

| Run | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|
| `en` | 0.94 | 1.00 | 1.00 | 0.80 | 0.91 | 0.98 | 1.00 | 0.72 |
| `native` | 0.79 | 0.97 | 1.00 | 0.69 | 0.88 | 0.95 | 1.00 | 0.60 |
| `both` | 0.82 | 0.98 | 1.00 | 0.70 | 0.88 | 0.99 | 1.00 | 0.64 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (12) | paraphrase (6) | aggregation (6) | multi-hop (4) | unanswerable (4) | detail (4) | cross-book (2) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | 1.00 | 1.00 | 0.75 | 0.88 | 1.00 | 0.88 | 1.00 |
| `native` | 0.90 | 1.00 | 0.58 | 0.94 | 1.00 | 0.63 | 1.00 |
| `both` | 0.90 | 1.00 | 0.58 | 0.94 | 1.00 | 0.75 | 1.00 |

## Failures

### Worst answerable questions of `en`

**jungle-book-024** (aggregation, correctness 0.25): What did Baloo and Bagheera each teach Mowgli? — reference: Baloo, the Teacher of the Law, taught him the Law of the Jungle, the Wood and Water Laws and the Master Words; Bagheera showed him how to climb for honey and warned him about traps.

- ru: "Балу учил Маугли Закону Джунглей: отличать гнилую ветку от крепкой, вежливо говорить с дикими пчёлами, с Мангом-Летучей Мышью и предупреждать водяных змей, а также Зову Чужака на охоте [jungle-book/en/c03/p003]. Кроме того, Балу обучал его Мастерским Словам Джунглей, которые защищают от птиц, Змеиного народа и всех четвероногих охотников, кроме собственной стаи [jungle-book/en/c03/p008]. Багира же …" — grade 1: The answer covers Baloo teaching the Law of the Jungle and the Master Words, and Bagheera showing how to climb for honey, matching the reference. It omits the Wood and Water Laws explicitly and adds a detail about not touching cattle, which is extra and not contradictory; the Wood/Water Laws are onl …; evidence in the passages 1.00
- sv: "Baloo lärde Mowgli djungelns lag, inklusive djungelns mästarord som skyddar honom mot fåglar och ormfolket [jungle-book/en/c03/p008, jungle-book/en/c03/p003]. Bagheera berättade för Mowgli att han aldrig får röra eller äta nötboskap, på grund av tjuren som köpte honom in i flocken [jungle-book/en/c01/p071]. Passagerna nämner inte att Bagheera lärde honom något annat." — grade 0: The answer correctly says Baloo taught the Law of the Jungle and Master Words, but it omits the Wood and Water Laws. For Bagheera it gives a different lesson (not to eat cattle) and wrongly claims the passages mention nothing else he taught, missing the honey-climbing and trap warnings.; evidence in the passages 0.50

**alice-030** (aggregation, correctness 0.50): Whom did the Queen of Hearts order to be beheaded during Alice's visit? — reference: The three gardeners, Alice herself, the Duchess and the Cheshire Cat (and, by the Hatter's story, the Hatter long before).

- ru: "Королева приказала отрубить головы трём садовникам, которые возились у розового дерева [alice/en/c08/p026]. Она также кричала «Отрубить ей голову!» об Алисе, когда та сказала, что это не её дело [alice/en/c08/p017, alice/en/c08/p018]. Кроме того, она велела отрубить голову Чеширскому Коту [alice/en/c08/p058, alice/en/c08/p059]." — grade 1: The answer names the three gardeners and the Cheshire Cat, and mentions Alice being condemned, all matching the reference. It omits the Duchess and the Hatter, so it is only partly complete, but nothing stated contradicts the reference.; evidence in the passages 0.50
- sv: "Hjärter dam beordrade att trädgårdsmästarna skulle halshuggas, och soldaterna rapporterade att deras huvuden var borta [alice/en/c08/p026, alice/en/c08/p029]. Hon skrek också "Off with her head!" om Alice [alice/en/c08/p018] och beordrade att Cheshirekatten skulle halshuggas [alice/en/c08/p059]." — grade 1: The answer correctly names the three gardeners and the Cheshire Cat as ordered to be beheaded, but omits Alice herself and the Duchess, and it only partially covers the reference list (it also mentions Alice as a target, which is correct, so the omission is just the Duchess). The core set is largely …; evidence in the passages 0.50

**alice-039** (detail, correctness 0.50): What were the names of the three sisters in the Dormouse's story? — reference: Elsie, Lacie and Tillie.

- ru: "В passages нет ни Сони, ни истории, рассказанной ею; в главе о безумном чаепитии Сурок рассказывает о трёх сёстрах по имени Элси, Лэси и Тилли, но Соня там не упоминается [alice/en/c07/p070]." — refused; evidence in the passages 1.00
- sv: "De tre systrarna hette Elsie, Lacie och Tillie [alice/en/c07/p070]." — grade 2: The answer names the three sisters as Elsie, Lacie and Tillie, exactly matching the reference answer, with only Swedish phrasing differing.; evidence in the passages 1.00

**jungle-book-034** (multi-hop, correctness 0.50): Who got the Snake Word for Mowgli, and why could Baloo not do it himself? — reference: Hathi the Wild Elephant took Mowgli to a pool to get it from a water-snake, because Baloo could not pronounce it.

- ru: "Змеиное слово для Маугли получил Хатхи Дикий Слон, который свёл Маугли к водоёму, чтобы взять его у водяной змеи [jungle-book/en/c03/p020]. Балу не мог сделать это сам, потому что не умел произносить это слово [jungle-book/en/c03/p020]." — grade 2: The answer correctly identifies Hathi the Wild Elephant as the one who took Mowgli to the pool to get the Snake-word from the water-snake, and correctly states that Baloo could not pronounce it, matching the reference fully.; evidence in the passages 1.00
- sv: "Passagerna nämner inget om något "Ormord" för Mowgli, och de förklarar inte heller varför Baloo inte kunde göra det själv; de visar i stället att Baloo och Bagheera gick för att hämta Kaa för att rädda Mowgli från Bandar-log [jungle-book/en/c03/p060, jungle-book/en/c03/p064]." — refused; evidence in the passages 0.00

**jungle-book-026** (aggregation, correctness 0.75): Which snakes did Rikki-tikki fight in the garden and the house? — reference: Karait, the little dusty brown snakeling, and the cobras Nag and Nagaina.

- ru: "В саду Рикки-Тикки убил Карейта, прыгнув ему на спину и укусив, отчего змея парализовало [jungle-book/en/c09/p038]. В доме он столкнулся с большой коброй Нагом, который заполз в ванную комнату [jungle-book/en/c09/p058], а затем с Нагайной, которая свернулась у стула Тедди на веранде [jungle-book/en/c09/p090]." — grade 2: The answer correctly identifies Karait in the garden and the cobras Nag and Nagaina in the house, matching the reference. It omits the detail that Karait is a little dusty brown snakeling, but that is a minor descriptive detail not essential to the answer.; evidence in the passages 0.00
- sv: "Rikki-tikki kämpade mot Karait, som han bet ihjäl i trädgården [jungle-book/en/c09/p038]. Han kämpade också mot kobrorna Nag och Nagaina, och efteråt förkunnade Coppersmith att både Nag och Nagaina var döda [jungle-book/en/c09/p099, jungle-book/en/c09/p109]." — grade 1: The answer names Karait in the garden and the cobras Nag and Nagaina, matching the reference's snakes. It does not mention the little dusty brown snakeling, so it is incomplete, but nothing it says contradicts the reference.; evidence in the passages 0.33

### Unanswerable questions that `en` answered (0 of 8 queries)


### Largest correctness losses of `native` against `en`

**alice-016** (fact, -0.50): Who suggested the Caucus-race, and why?

- ru: "Попка предложил устроить марафонский бег как самый быстрый способ всех высушить. [alice/ru/c03/p021] Он также сказал, что лучший способ объяснить, что такое марафонский бег, — это устроить его. [alice/ru/c03/p026]" — grade 0: The answer names the Parrot (Попка) instead of the Dodo, which contradicts the reference; the purpose (drying the wet animals) matches, but the proposer is wrong.; evidence in the passages 0.00

**alice-026** (aggregation, -0.50): What lessons did the Mock Turtle have at school in the sea?

- ru: "Фальшивая Черепаха говорит, что в морской школе их учили чихать и пищать, а также четырём действиям арифметики: «свержению, почитанию, уважению и дивлению» [alice/ru/c09/p089]. Ещё там был учитель рискованна, преподававший «рискование, терпение и расспрашивание масляными глазками» [alice/ru/c09/p097]. Обязательный курс она проходила, а необязательные предметы — французский, музыка и стирка — были  …" — grade 1: The answer mentions some lessons (sneezing and squeaking/reeling and writhing, arithmetic branches, a teacher of 'mystery/Seaography'-like subject in 'рискование' and 'расспрашивание') but gives different or mistranslated arithmetic branches and omits Drawling, Stretching and Fainting in Coils, addi …; evidence in the passages 0.00
- sv: "Den falska sköldpaddskalven berättar att de hade ämnen som "fräsning och rivning och smekning", det vill säga ambition, distraktion, struntifikation och demission [alice/sv/c09/p075]. De lärde sig också hissa och hala av en gammal sjöbjörn [alice/sv/c09/p072]. Dessutom nämns en gammal val som enligt GRAMMATICA LATINA lärde gossarna grina och enligt GRAMMATICA GRÆCA lärde dem bräka [alice/sv/c09/p0 …" — grade 1: The answer lists some lessons (ambition, distraction, uglification/struntifikation, derision/demission, and 'fräsning och rivning' for Reeling and Writhing) but garbles several, adds invented subjects (sjöbjörn hissa och hala, grina/bräka from a whale), and omits Mystery with Seaography and Drawling …; evidence in the passages 0.00

**alice-038** (detail, -0.50): How many hours of lessons did the Mock Turtle have on the first day?

- ru: "В отрывках не сказано, сколько часов уроков было у Черепахи Квази в первый день; говорится лишь о расписании и предметах в морской школе [alice/ru/c09/p085, alice/ru/c09/p089]." — refused; evidence in the passages 0.00

**alice-039** (detail, -0.50): What were the names of the three sisters in the Dormouse's story?

- ru: "Трёх сестёр звали Саня, Маня и Таня [alice/ru/c07/p091]." — grade 0: The reference names the three sisters as Elsie, Lacie and Tillie; the answer gives different names (Саня, Маня, Таня), which contradicts the reference.; evidence in the passages 0.00
- sv: "De hette Lilli, Mimmi och Ninni [alice/sv/c07/p077]." — grade 0: The answer gives different names (Lilli, Mimmi, Ninni) than the reference (Elsie, Lacie, Tillie), so it is wrong.; evidence in the passages 0.00

**jungle-book-006** (fact, -0.50): Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?

- sv: "Passagerna säger inte att någon bad Mowgli berätta för Baloo och Bagheera var aporna förde honom; de visar i stället att Mowgli själv förstod att han måste få bud till Baloo och Bagheera och spanade uppåt efter Chil Glada [jungle-book/sv/c03/p055]." — refused; evidence in the passages 0.00

### Largest correctness losses of `both` against `en`

**alice-026** (aggregation, -0.75): What lessons did the Mock Turtle have at school in the sea?

- ru: "Фальшивая Черепаха училась «чихать и пищать», а затем четырём действиям арифметики: свержению, почитанию, уважению и дивлению [alice/ru/c09/p089]. Ещё там был учитель рискованна, преподававший рискование, терпение и расспрашивание масляными глазками [alice/ru/c09/p097]." — grade 0: The answer lists some lessons but gets many wrong: 'Reeling and Writhing' is rendered as 'чихать и пищать' (sneezing and squeaking), the arithmetic branches are given as invented items (свержение, почитание, уважение, дивление) instead of Ambition, Distraction, Uglification and Derision, and Mystery …; evidence in the passages 1.00
- sv: "Den Falska Sköldpaddskalven följde bara "den vanliga kursen", som började med matta och kalla ämnen och sedan blev rätta och täcka [alice/sv/c09/p070, alice/sv/c09/p072]. Han hade fräsning och rivning och smekning, det vill säga ambition och distraktion och struntifikation och demission [alice/sv/c09/p075]. Han nämner också lektionstimmar som varade tio timmar första dagen och nio den följande [al …" — grade 1: The answer mentions only some of the reference lessons: it garbles 'Reeling and Writhing' into 'fräsning och rivning' and renders the arithmetic branches (Ambition, Distraction, Uglification, Derision) approximately, but omits Mystery with Seaography and Drawling, Stretching and Fainting in Coils, a …; evidence in the passages 1.00

**alice-016** (fact, -0.50): Who suggested the Caucus-race, and why?

- ru: "Попка предложил марафонский бег как самый быстрый способ высушить всех собравшихся [alice/ru/c03/p021]. Он сказал, что лучший способ объяснить, что это такое, — устроить его [alice/ru/c03/p026]." — grade 0: The answer names the wrong character: it says Попка (Parrot) proposed the race, while the reference says the Dodo. The purpose (drying off the wet animals) is roughly matched, but the attribution is wrong.; evidence in the passages 1.00

**alice-039** (detail, -0.50): What were the names of the three sisters in the Dormouse's story?

- ru: "В истории Сони трех сестер звали Саня, Маня и Таня [alice/ru/c07/p091]." — grade 0: The reference names the three sisters as Elsie, Lacie and Tillie. The answer gives different names (Саня, Маня, Таня), which contradicts the reference.; evidence in the passages 1.00
- sv: "De hette Lilli, Mimmi och Ninni [alice/sv/c07/p077]." — grade 0: The answer gives different names (Lilli, Mimmi, Ninni) than the reference (Elsie, Lacie, Tillie), so it is wrong.; evidence in the passages 1.00

**jungle-book-006** (fact, -0.50): Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?

- sv: "Passagerna säger inte att någon bad Mowgli berätta för Baloo och Bagheera var aporna förde honom; de visar i stället att Mowgli själv förstod att han måste få bud till Baloo och Bagheera och spanade uppåt efter Chil Glada [jungle-book/sv/c03/p055]." — refused; evidence in the passages 0.00

**jungle-book-023** (aggregation, -0.50): Who spoke for Mowgli at the Council Rock when he was a cub, and how?

- ru: "За Маугли на Скале Совета заступился Балу: он поднялся на задние лапы и проревел, что высказывается за человеческого детеныша, что в нем нет ничего дурного и что он будет его учить [jungle-book/ru/c02/p071, jungle-book/ru/c02/p072]. Акела отметил, что Балу высказался и спросил, кто ещё подаст голос за детеныша [jungle-book/ru/c02/p073]. Позже Багира сказала Акеле, что люди и их щенята умны и со вр …" — grade 1: The answer correctly identifies Baloo speaking for Mowgli and promising to teach him, but omits that Bagheera bought Mowgli's life with a newly killed bull; instead it mentions Bagheera only in a later context, so the reference's second element is missing.; evidence in the passages 0.00
- sv: "Baloo, den sömniga bruna björnen som undervisar vargungarna i Djungelns Lag, reste sig och sade att han åtog sig människoungens talan, att det inte finns något ont i en människas unge, och att han själv skulle bli hans lärare [jungle-book/sv/c01/p067, jungle-book/sv/c01/p068]. Akela sade då att de behövde ännu en och frågade vem som ville föra talan jämte Baloo [jungle-book/sv/c01/p069]." — grade 1: The answer correctly states that Baloo spoke for Mowgli and offered to be his teacher, matching part of the reference. However, it omits that Bagheera bought Mowgli's life with a newly killed bull, which is a required part of the reference, so the answer is incomplete.; evidence in the passages 0.50

### Problems (fallbacks of retrieval, answer and judge)

- `native` jungle-book-031/ru: rerank: numbers out of 1..20: -1; numbers missing: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20
- `both` jungle-book-031/ru: rerank: numbers out of 1..20: -1; numbers missing: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20

## Conclusion

- **Answers from the translations are worse**: correctness −0.09 [−0.16, −0.01] (`native`) and −0.07 [−0.15, 0.00] (`both`, the translation and the original in one ranking). The worst case is the Russian *Alice* (0.91 → 0.74), a free adaptation of 1923: the Dodo is "Попка" (a parrot), the Dormouse's three sisters are "Саня, Маня и Таня", the Mock Turtle's lessons are different puns. The Swedish *Alice* renames too ("Lilli, Mimmi, Ninni"). These answers are faithful to their passages (faithfulness 0.96–0.98) but wrong about the original, which the golden set asks about.
- `both` does not rescue it: with the English evidence in the passages (context recall 0.72) the model still prefers the passages in the question's language.
- Names (`names`: share of the glossary names of the question the answer repeats): 0.76 over the English text, 0.65 over the translations; the answer model's own translations of names are not the glossary's either (en *Alice* ru 0.58: "Сурок" for "Соня").
- Answer language is right in every answer; citation metrics of `native` are 0 by construction (cited paragraphs of a translation never overlap the English evidence).

## Effective configurations

`en`:

```json
{
  "name": "en",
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

`native`:

```json
{
  "name": "native",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question",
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

`both`:

```json
{
  "name": "both",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question+en",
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

