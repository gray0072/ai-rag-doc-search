# EXP-10 — rag-vs-long-context-test

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `31b2fd9+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions (80 answerable, 9 unanswerable), 267 queries in en, ru, sv |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `rag` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | cold: retrieval and answer calls were made for every query (`--cold`), 6 at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context) | Retrieval |
|---|---|---|---|---|---|
| `rag` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `long-oracle-chapter` | long-context | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | scope `oracle-chapter` | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `long-retrieved-chapter` | long-context | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | scope `retrieved-chapter` | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `long-book` | long-context | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | scope `book` | — |
| `long-all` | long-context | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | scope `all` | — |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | context-recall |
|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.91 [0.87, 0.95] | 0.86 [0.79, 0.92] | 0.98 [0.96, 0.99] | 0.98 [0.96, 0.99] | 0.85 [0.79, 0.91] | **0.96 [0.89, 1.00]** | 0.02 [0.00, 0.05] | **0.99 [0.98, 1.00]** | 0.90 [0.85, 0.95] |
| `long-oracle-chapter` | 0.93 [0.88, 0.97] | 0.89 [0.83, 0.94] | **1.00 [0.99, 1.00]** | **0.99 [0.98, 0.99]** | **0.90 [0.85, 0.94]** | **0.96 [0.89, 1.00]** | 0.02 [0.00, 0.05] | **0.99 [0.98, 1.00]** | **1.00 [1.00, 1.00]** |
| `long-retrieved-chapter` | 0.92 [0.88, 0.96] | 0.88 [0.82, 0.94] | 0.99 [0.98, 1.00] | **0.99 [0.98, 1.00]** | 0.88 [0.82, 0.93] | **0.96 [0.89, 1.00]** | 0.03 [0.00, 0.07] | **0.99 [0.98, 1.00]** | 0.94 [0.89, 0.98] |
| `long-book` | **0.95 [0.91, 0.98]** | **0.91 [0.85, 0.95]** | 0.99 [0.97, 1.00] | **0.99 [0.99, 1.00]** | **0.90 [0.85, 0.95]** | **0.96 [0.89, 1.00]** | **0.00 [0.00, 0.00]** | **0.99 [0.98, 1.00]** | **1.00 [1.00, 1.00]** |
| `long-all` | 0.94 [0.90, 0.97] | 0.89 [0.83, 0.94] | 0.98 [0.97, 0.99] | **0.99 [0.98, 1.00]** | 0.88 [0.83, 0.93] | 0.89 [0.78, 0.96] | **0.00 [0.00, 0.01]** | **0.99 [0.98, 1.00]** | **1.00 [1.00, 1.00]** |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `rag` | 0 | 0 | 1 | 0 | 0 | 7.6 / 1,850 | 2,391 / 116 | 1114 / 2001 ms | 2789 / 4760 ms | 0.0144 | 0.0135 (14%) |
| `long-oracle-chapter` | 0 | 0 | 0 | 1 | 0 | 1.1 / 5,353 | 5,979 / 109 | 1084 / 2721 ms | 1192 / 3221 ms | 0.0270 | 0.0197 (47%) |
| `long-retrieved-chapter` | 0 | 0 | 0 | 0 | 0 | 1.0 / 5,239 | 5,861 / 109 | 1070 / 3294 ms | 2673 / 6004 ms | 0.0266 | 0.0167 (65%) |
| `long-book` | 0 | 0 | 0 | 0 | 1 | 18.0 / 57,635 | 59,245 / 116 | 1063 / 1894 ms | 1063 / 1894 ms | 0.2191 | 0.0659 (99%) |
| `long-all` | 0 | 0 | 0 | 0 | 1 | 51.0 / 173,091 | 177,217 / 114 | 1314 / 2146 ms | 1314 / 2146 ms | 0.6437 | 0.1831 (100%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `rag` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,197 | 930 | 4,319 | 0 | 0.000648 USD |
| `rag` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 540 | 0 | 1,948,574 | 47,867 | 0.091724 USD |
| `rag` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 471 | 72 | 896,440 | 60,865 | 0.120077 USD |
| `long-oracle-chapter` | gemini-embedding | `google/gemini-embedding-001` | embedding | 957 | 930 | 284 | 0 | 0.000043 USD |
| `long-oracle-chapter` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 295 | 0 | 1,729,941 | 30,999 | 0.058194 USD |
| `long-oracle-chapter` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 473 | 42 | 2,175,937 | 61,079 | 0.248133 USD |
| `long-retrieved-chapter` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,197 | 930 | 4,319 | 0 | 0.000648 USD |
| `long-retrieved-chapter` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 536 | 0 | 2,853,445 | 45,954 | 0.098109 USD |
| `long-retrieved-chapter` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 465 | 96 | 1,743,878 | 54,178 | 0.201477 USD |
| `long-book` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 267 | 0 | 15,818,624 | 31,182 | 0.175861 USD |
| `long-book` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 481 | 74 | 1,972,753 | 61,638 | 0.228094 USD |
| `long-all` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 267 | 0 | 47,317,118 | 30,440 | 0.488847 USD |
| `long-all` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 481 | 83 | 1,941,913 | 60,007 | 0.224195 USD |

## Paired comparison with `rag`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `long-oracle-chapter` | +0.02 [-0.02, +0.05] | +0.02 [+0.01, +0.03] | +0.05 [+0.01, +0.10] | 0.00 [0.00, 0.00] | 0.00 [-0.03, +0.02] |
| `long-retrieved-chapter` | +0.01 [-0.03, +0.04] | +0.02 [0.00, +0.03] | +0.01 [-0.03, +0.05] | 0.00 [0.00, 0.00] | +0.01 [-0.01, +0.05] |
| `long-book` | +0.04 [+0.01, +0.06] | +0.01 [-0.01, +0.03] | +0.05 [+0.01, +0.10] | 0.00 [0.00, 0.00] | -0.02 [-0.04, 0.00] |
| `long-all` | +0.03 [0.00, +0.06] | 0.00 [-0.01, +0.02] | +0.03 [-0.02, +0.07] | -0.07 [-0.19, 0.00] | -0.02 [-0.04, 0.00] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.94 | 0.99 | 1.00 | 0.91 | 0.96 | 1.00 | 0.88 | 0.97 | 0.98 |
| `long-oracle-chapter` | 0.94 | 0.99 | 1.00 | 0.94 | 1.00 | 1.00 | 0.90 | 1.00 | 0.98 |
| `long-retrieved-chapter` | 0.93 | 0.99 | 1.00 | 0.93 | 1.00 | 1.00 | 0.90 | 1.00 | 0.98 |
| `long-book` | 0.95 | 0.99 | 1.00 | 0.95 | 0.97 | 1.00 | 0.94 | 1.00 | 0.98 |
| `long-all` | 0.96 | 0.98 | 1.00 | 0.93 | 0.97 | 1.00 | 0.93 | 0.99 | 0.98 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (32) | paraphrase (13) | aggregation (13) | multi-hop (9) | unanswerable (9) | detail (9) | cross-book (4) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `rag` | 0.98 | 0.82 | 0.83 | 0.85 | 0.96 | 0.94 | 1.00 |
| `long-oracle-chapter` | 0.97 | 0.82 | 0.91 | 0.91 | 0.96 | 0.96 | 1.00 |
| `long-retrieved-chapter` | 0.96 | 0.86 | 0.81 | 0.94 | 0.96 | 0.94 | 1.00 |
| `long-book` | 0.98 | 0.91 | 0.90 | 0.89 | 0.96 | 0.98 | 1.00 |
| `long-all` | 0.99 | 0.92 | 0.85 | 0.85 | 0.89 | 0.94 | 1.00 |

## Evidence position in a long context

Correctness of answerable queries by where their evidence sits in the passage block (0 start, 1 end; mean over the evidence spans), queries in brackets: the "lost in the middle" check.

| Run | start (0–⅓) | middle (⅓–⅔) | end (⅔–1) |
|---|---:|---:|---:|
| `long-oracle-chapter` | — | 0.94 (9) | — |
| `long-book` | 0.96 (81) | 0.98 (72) | 0.91 (87) |
| `long-all` | 0.94 (102) | 0.93 (78) | 0.95 (60) |

## Failures

### Worst answerable questions of `rag`

**alice-023** (paraphrase, correctness 0.00): Which herb, according to the Duchess, sours people's temper? — reference: Camomile, which makes them bitter.

- en: "According to the Duchess, it is vinegar that makes people sour. [alice/en/c09/p003]" — grade 0: The reference says the herb is camomile, which makes people bitter. The answer names vinegar, which is not an herb and does not match the reference, so it is wrong.; evidence in the passages 1.00
- ru: "В приведённых отрывках Герцогиня не говорит о траве, которая портит характер; вместо этого Алиса размышляет, что перец делает людей вспыльчивыми, уксус — кислыми, а ромашка — горькими [alice/en/c09/p003]." — refused; evidence in the passages 1.00
- sv: "Hertiginnan säger att vinäger gör folk sura [alice/en/c09/p003]." — grade 0: The reference says the herb is camomile, which makes people bitter. The answer names vinegar as the thing that makes people sour, which is a different item and contradicts the reference.; evidence in the passages 1.00

**oz-023** (paraphrase, correctness 0.33): What had happened to the Lion's body while he lived in the green city? — reference: He had grown thinner: he said he had lost much flesh there.

- en: "The Lion said that city life did not agree with him and that he had lost much flesh since he lived there [oz/en/c20/p008]." — grade 2: The answer states the Lion lost much flesh while in the green city, matching the reference's point that he grew thinner. The extra detail about city life not agreeing with him does not contradict the reference.; evidence in the passages 1.00
- ru: "В отрывках ничего не говорится о том, что произошло с телом Льва, пока он жил в Изумрудном городе; упоминается лишь, что ему, как и остальным, надели и заперли зеленые очки [oz/en/c11/p056]." — refused; evidence in the passages 0.00
- sv: "Passagerna beskriver hur Dorothy och hennes följe får gröna glasögon på sig och leds in i Smaragdstaden, men de säger ingenting om vad som hände med Lejonets kropp medan han bodde där [oz/en/c11/p056, oz/en/c11/p057, oz/en/c12/p001]." — refused; evidence in the passages 0.00

**alice-028** (aggregation, correctness 0.50): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- en: "Alice drank from a bottle marked "DRINK ME" and found it very nice [alice/en/c01/p015, alice/en/c01/p017]. She also ate a small cake marked "EAT ME" [alice/en/c01/p025], and later swallowed a little cake made from a pebble, which made her shrink [alice/en/c04/p033, alice/en/c04/p034]. She also nibbled bits of the Caterpillar's mushroom, one side making her grow taller and the other shorter [alice/ …" — grade 1: The answer covers the DRINK ME bottle, the EAT ME cake, the pebble cakes, and the Caterpillar's mushroom, all matching the reference. It omits the bottle in the White Rabbit's house, so it is only partly complete, but nothing contradicts the reference.; evidence in the passages 1.00
- ru: "Алиса съела маленький торт с надписью «EAT ME», но сначала он не изменил её размер [alice/en/c01/p025, alice/en/c01/p026]. Она выпила из бутылочки с надписью «DRINK ME» и стала всего десять дюймов ростом [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Позже она ела кусочки гриба: от одного её подбородок ударил в ногу, а от другого она росла то выше, то ниже, пока не вернулась к обычному …" — grade 1: The answer mentions the DRINK ME bottle (shrinking), the EAT ME cake, and the Caterpillar's mushroom pieces, which match parts of the reference. However, it wrongly says the EAT ME cake did not change her size at first (reference says it made her grow), and it omits the White Rabbit's bottle and the …; evidence in the passages 0.75
- sv: "Alice drack ur en liten flaska märkt "DRINK ME" och åt sedan en liten kaka märkt "EAT ME" [alice/en/c01/p015, alice/en/c01/p025]. Hon åt också bitar av en svamp som Caterpillar sagt skulle göra henne längre eller kortare [alice/en/c05/p048, alice/en/c05/p051, alice/en/c05/p052]. Hon drack dessutom ur en flaska utan etikett som fick henne att växa [alice/en/c04/p005, alice/en/c04/p006]." — grade 1: The answer covers the DRINK ME bottle (shrinks), the EAT ME cake (grows), the mushroom pieces from the Caterpillar (either way), and an unlabeled bottle that made her grow (matching the White Rabbit's house bottle). It omits the pebble cakes that shrink her, so it is partly complete.; evidence in the passages 0.75

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- en: "The gun bullocks said they put all twenty yoke to the big gun when Two Tails trumpets, then tug it across the plain and graze while the guns fire [jungle-book/en/c13/p060, jungle-book/en/c13/p062]. The baggage-camel said they sat down, a hundred of them, in a big square while the men fired over their backs [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. The troop-horse also mentioned being tau …" — grade 1: The answer covers the bullocks pulling the big guns across the plain and the camels sitting down in a square, which match the reference. It omits the screw-gun mules climbing mountains, the elephant Two Tails being afraid, and the troop-horse trusting his rider and lance; the troop-horse detail give …; evidence in the passages 0.33
- ru: "О том, как они ведут себя в бою, рассказывали верблюд, который садился в большой квадрат, пока через него стреляли [jungle-book/en/c13/p052, jungle-book/en/c13/p054], и быки, которые впрягались в большое орудие и тянули его по равнине [jungle-book/en/c13/p060, jungle-book/en/c13/p062]." — grade 1: The answer correctly mentions the camels sitting in a square and the bullocks pulling the big guns across the plain, which match the reference. However, it omits the screw-gun mules, the troop-horse, and the elephant Two Tails, so it is only partly complete.; evidence in the passages 0.33
- sv: "Kamelen berättade att de satt ner i en stor fyrkant medan männen sköt över deras ryggar [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. Stridshästen beskrev hur han går in bland skrikande män med knivar och håller reda på Dicks lans [jungle-book/en/c13/p039]. Billy-mulan sade att de är lärda att lyda mannen vid huvudet [jungle-book/en/c13/p038], och de två skjutoxarna förklarade att de spänner …" — grade 1: The answer correctly covers the camels sitting in a square, the troop-horse trusting his rider and lance, and the bullocks pulling the big guns. It omits the screw-gun mules climbing mountains and the elephant Two Tails being afraid because he sees what will happen; instead it wrongly says Two Tails …; evidence in the passages 0.67

**oz-031** (aggregation, correctness 0.50): What did the Wizard give the Scarecrow, the Tin Woodman and the Lion? — reference: Brains of bran mixed with pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.

- en: "The Wizard gave the Scarecrow a head stuffed with bran, pins and needles, which he called "bran-new brains" [oz/en/c17/p010, oz/en/c17/p011]. He gave the Tin Woodman a heart, after cutting a hole in his breast to put it in [oz/en/c17/p020]. He gave the Lion a drink from a green bottle, which the Lion drank until the dish was empty and which made him feel full of courage [oz/en/c17/p034, oz/en/c17/ …" — grade 1: The answer correctly identifies brains of bran with pins and needles for the Scarecrow and courage from a drink for the Lion, but it gives the Tin Woodman a heart without mentioning it was silk stuffed with sawdust, and it describes the Lion's drink as from a green bottle rather than a green-gold di …; evidence in the passages 0.67
- ru: "Волшебник дал Страшиле мозги, Железному Дровосеку — сердце, а Льву — смелость в виде напитка из зелёной бутылки. Страшила почувствовал себя мудрым, а Лев, выпив содержимое, сказал, что полон смелости. [oz/en/c17/p013, oz/en/c17/p015, oz/en/c17/p034, oz/en/c17/p038, oz/en/c17/p040]" — grade 1: The answer correctly names brains for the Scarecrow, a heart for the Tin Woodman, and courage for the Lion, matching the reference's core items. It omits the specific details (bran mixed with pins and needles, silk heart stuffed with sawdust, green-gold dish) and says the courage came from a green b …; evidence in the passages 0.33
- sv: "Trollkarlen lovade Fågelskrämman hjärna, Plåtmannen ett hjärta och Lejonet mod [oz/en/c16/p024, oz/en/c16/p025, oz/en/c16/p026]. Lejonet fick sedan mod att dricka ur en grön flaska, varefter det kände sig fullt av mod [oz/en/c17/p034, oz/en/c17/p038, oz/en/c17/p040]. Vad Fågelskrämman och Plåtmannen faktiskt fick framgår inte av styckena [oz/en/c16/p080]." — grade 1: The answer correctly identifies the gifts in general terms (brain, heart, courage) and the lion's courage drink, but it misses the specific details of the reference: the bran-and-pins brains and silk heart stuffed with sawdust, and wrongly says the drink was from a green bottle rather than a green-g …; evidence in the passages 0.33

**oz-041** (multi-hop, correctness 0.50): Why must the Winged Monkeys obey whoever owns the Golden Cap? — reference: Their king's grandfather dropped Quelala into a river as a joke; Quelala's bride Gayelette, who had the cap made for him as a wedding present, spared the Monkeys only on condition that they obey the owner of the cap three times.

- en: "Gayelette spared the Winged Monkeys on condition that they should ever after do three times the bidding of the owner of the Golden Cap, and the Monkeys agreed to this condition [oz/en/c15/p037]. The Cap had been made as a wedding present for Quelala, and whoever owns it can call three times upon the Winged Monkeys, who must obey any order given [oz/en/c15/p037, oz/en/c13/p039]." — grade 1: The answer correctly explains the condition Gayelette set (obeying the Cap owner three times) and that the Cap was a wedding present for Quelala. It omits the reason the Monkeys were in trouble in the first place (the king's grandfather dropping Quelala into a river as a joke), which is part of the  …; evidence in the passages 0.50
- ru: "Летучие Обезьяны должны подчиняться владельцу Золотой Шапки, потому что принцесса Гейелетта пощадила их при условии, что они вечно будут трижды исполнять волю владельца Шапки [oz/en/c15/p037]. Шапка была сделана как свадебный подарок Квелале [oz/en/c15/p037]." — grade 1: The answer correctly states the core condition: Gayelette spared the Monkeys on condition they obey the cap's owner three times, and that the cap was a wedding gift for Quelala. It omits the cause of the conflict (the king's grandfather dropping Quelala into a river as a joke), which is part of the  …; evidence in the passages 0.50
- sv: "Gayelette skonade aporna på villkor att de för alltid skulle göra tre gånger vad ägaren av den gyllene mössan befallde [oz/en/c15/p037]. Mössan hade gjorts som bröllopsgåva till Quelala, och därför är aporna tre gånger slavar under ägaren av den gyllene mössan, vem det än är [oz/en/c15/p037]." — grade 1: The answer correctly states the condition Gayelette set (obey the cap's owner three times) and that the cap was a wedding gift to Quelala, but omits the reason behind it: the monkey king's grandfather dropped Quelala into a river as a joke. The answer's claim that the monkeys obey 'for ever' conflic …; evidence in the passages 1.00

**oz-045** (multi-hop, correctness 0.50): Whose life did the Tin Woodman save on the way, and how did she repay the travellers? — reference: The Queen of the Field Mice; her mice pulled the sleeping Lion out of the poppy field.

- en: "The Tin Woodman saved the life of the Queen of the Field Mice by killing the Wildcat [oz/en/c10/p012]. She repaid the travellers by ordering her mice to serve and obey the Tin Woodman, and later the mice were asked to save the Cowardly Lion from the poppy bed [oz/en/c10/p012, oz/en/c10/p019]." — grade 2: The answer correctly identifies the Queen of the Field Mice as the one saved and that her mice later rescued the Lion from the poppy bed, matching the reference. However, it wrongly says the Tin Woodman killed the Wildcat as the rescue act (the Woodman did kill the Wildcat, which is accurate in the  …; evidence in the passages 0.00
- ru: "Железный Дровосек спас жизнь Королевы Полевых Мышей, отрубив голову Дикой Кошке [oz/en/c10/p003, oz/en/c10/p007, oz/en/c10/p012]. В благодарность она велела всем мышам служить ему и повиноваться, а затем мыши предложили помочь путешественникам и по просьбе Страшилы согласились спасти спящего в маковом поле Трусливого Льва [oz/en/c10/p012, oz/en/c10/p018, oz/en/c10/p019]." — grade 1: The answer correctly identifies the Queen of the Field Mice as the one whose life the Tin Woodman saved and that her mice later rescued the sleeping Lion from the poppy field. However, it wrongly says the Tin Woodman killed the Wildcat to save her, which is not the reference's point, and it omits th …; evidence in the passages 0.50
- sv: "Plåtmannen räddade livet på fältmusens drottning genom att hugga huvudet av vildkatten [oz/en/c10/p003, oz/en/c10/p012]. Hon tackade genom att säga att han gjort en stor och modig gärning och befallde sina möss att tjäna honom och lyda hans minsta vink [oz/en/c10/p009, oz/en/c10/p012]." — grade 0: The answer correctly identifies the Queen of the Field Mice as the one saved, but it wrongly says the Tin Man killed a wildcat to save her; the reference says the mice pulled the sleeping Lion out of the poppy field. The thanks portion is extra detail not in the reference, and the core rescue event  …; evidence in the passages 0.50

**alice-019** (paraphrase, correctness 0.67): Why did the hurrying rabbit fear for his life when he could not find his things? — reference: He had lost the Duchess's fan and gloves and was sure she would have him executed.

- en: "The White Rabbit feared the Duchess would have him executed if he kept her waiting or failed to find his fan and gloves. [alice/en/c04/p001, alice/en/c02/p008]" — grade 2: The answer correctly identifies the fan and gloves and the Duchess's threat of execution, matching the reference. It adds a conditional about keeping her waiting, which is consistent and not contradictory.; evidence in the passages 1.00
- ru: "Кролик боялся, что Герцогиня велит его казнить, если он заставит её ждать, и потому тревожно искал свои вещи [alice/en/c02/p008, alice/en/c04/p001]. Он повторял: «The Duchess! The Duchess! Oh my dear paws! Oh my fur and whiskers! She’ll get me executed» [alice/en/c04/p001]." — grade 1: The answer says the rabbit feared the Duchess would have him executed and quotes the relevant line, matching the reference's core claim. It omits the specific detail that he had lost the Duchess's fan and gloves, so it is only partly complete.; evidence in the passages 1.00
- sv: "Den vita kaninen fruktade att hertiginnan skulle låta avrätta honom om han höll henne väntande, och han muttrade: "She'll get me executed, as sure as ferrets are ferrets!" [alice/en/c04/p001]. Han upprepade också oroat: "Oh! won't she be savage if I've kept her waiting!" [alice/en/c02/p008]." — grade 1: The answer says the rabbit feared the Duchess would have him executed, but attributes the fear to keeping her waiting rather than to losing her fan and gloves, which is the reference's stated cause. The missing cause makes it only partly correct.; evidence in the passages 1.00

**alice-036** (detail, correctness 0.67): How deep was the pool of tears? — reference: About four inches deep.

- en: "The pool of tears was about four inches deep and reached half down the hall [alice/en/c02/p007]." — grade 2: The answer states the pool was about four inches deep, matching the reference. The extra detail about reaching half down the hall is consistent with the book and does not contradict the reference.; evidence in the passages 1.00
- ru: "Озеро слёз было около четырёх дюймов глубиной и доходило до половины зала [alice/en/c02/p007]." — grade 2: The answer states the lake of tears was about four inches deep, matching the reference; the added detail about reaching halfway up the hall is extra and does not contradict the reference.; evidence in the passages 1.00
- sv: "Passagerna anger inte hur djup tårsjön var; de säger bara att Alice var upp till hakan i salt vatten och att hon simmade omkring i den [alice/en/c02/p016, alice/en/c02/p017]." — refused; evidence in the passages 0.00

**jungle-book-013** (fact, correctness 0.67): Where did the great review take place, and whom was the Viceroy receiving there? — reference: At Rawal Pindi; the Viceroy of India was receiving a visit from the Amir of Afghanistan.

- en: "The review took place at a place called Rawal Pindi, where thirty thousand men and thousands of animals were gathered [jungle-book/en/c13/p002]. There the Viceroy of India was receiving a visit from the Amir of Afghanistan [jungle-book/en/c13/p002]." — grade 2: The answer correctly identifies Rawal Pindi as the location and the Amir of Afghanistan as the visitor received by the Viceroy of India, matching the reference. The extra detail about thirty thousand men and animals does not contradict the reference.; evidence in the passages 1.00
- ru: "В проходах не указано точное место парада, но сказано, что вице-король и эмир Афганистана принимали парад, а на смотру присутствовали полки, кавалерия, орудия и слоны [jungle-book/en/c13/p140]. Вице-король принимал эмира Афганистана [jungle-book/en/c13/p140]." — grade 1: The answer correctly states that the Viceroy received the Amir of Afghanistan, but it fails to name the location (Rawal Pindi), explicitly saying the place is not specified, so part of the reference is missing.; evidence in the passages 0.00
- sv: "Passagerna anger inte var paraden ägde rum, men de säger att vicekungen tog emot Amir av Afghanistan där [jungle-book/en/c13/p140]." — grade 1: The answer correctly identifies that the Viceroy received the Amir of Afghanistan, but it fails to state the location (Rawal Pindi) and wrongly claims the passages do not specify where the parade took place, so it is only partly correct.; evidence in the passages 0.00

### Unanswerable questions that `rag` answered (1 of 27 queries)

- jungle-book-042/sv (How did Akela die?): Akela dog i slutet av kapitlet, då Mowgli driver bort vargarna med den brinnande grenen och säger att Akela går fri och att de inte får döda honom [jungle-book/en/c01/p140]. Kvar vid klippan blev endast Akela, Bagheera och omkring tio vargar som tagit Mowglis parti [jungle-book/en/c01/p140].

### Largest correctness losses of `long-oracle-chapter` against `rag`

**oz-024** (paraphrase, -0.67): Why was the little old man from Omaha glad to give up his throne and leave?

- en: "The passages do not say the man from Omaha was glad to give up his throne; they say Oz was tired of being a humbug and would rather go back to Kansas with Dorothy and be in a circus again [oz/en/c18/p014]." — refused; evidence in the passages 1.00
- ru: "В отрывках не говорится, что маленький старичок из Омахи был рад отказаться от трона и уехать; сказано лишь, что он устал быть обманщиком и предпочёл бы вернуться в Канзас и снова выступать в цирке [oz/en/c18/p014]." — refused; evidence in the passages 1.00
- sv: "Passages do not answer this question." — refused; evidence in the passages 1.00

**alice-011** (fact, -0.33): What rule did the King read out to send Alice out of the court?

- sv: "Kungen läste upp" — grade 0: The answer cuts off after 'Kungen läste upp' and never states the rule, so it does not match the reference answer about Rule Forty-two (persons more than a mile high must leave the court).; evidence in the passages 1.00

**alice-031** (multi-hop, -0.33): Why is it always six o'clock at the Hatter's tea-table?

- ru: "Шляпник говорит, что он поссорился со Временем в прошлом марте, и с тех пор Время не делает ничего, что он просит: «всегда шесть часов» [alice/en/c07/p057]. Поэтому у них всегда время пить чай, и им некогда мыть посуду между переменами [alice/en/c07/p059]." — grade 1: The answer correctly states that the Hatter quarrelled with Time, so Time no longer does what he asks and it is always six o'clock, hence always tea-time. It omits the specific cause (singing at the Queen's concert and the Queen shouting he was murdering the time), which is a missing part of the ref …; evidence in the passages 1.00
- sv: "Hattmakaren säger att han och Tiden grälade i mars, och sedan dess vill Tiden inte göra något han ber om, så klockan är alltid sex [alice/en/c07/p057]. Därför är det alltid te-tid och de hinner inte diska mellan omgångarna [alice/en/c07/p059]." — grade 1: The answer correctly conveys the core of the reference: the Hatter quarreled with Time, and since then Time won't do what he asks, so it is always tea-time. It adds a detail about March and dishwashing, which doesn't contradict the reference, but omits the specific cause (singing at the Queen's conc …; evidence in the passages 1.00

**oz-007** (fact, -0.33): Why does everyone in the Emerald City have to wear spectacles?

- ru: "Потому что без очков блеск и великолепие Изумрудного города ослепили бы их, и даже жители города должны носить очки день и ночь [oz/en/c11/p054]." — grade 1: The answer gives the core reason from the reference: without glasses the brightness and splendor of the Emerald City would blind them. It omits that Oz ordered the glasses locked on when the city was built, but the key reason is correct and nothing contradicts the reference.; evidence in the passages 1.00
- sv: "Därför att stadens ljusstyrka och glans annars skulle blända dem. [oz/en/c11/p054]" — grade 1: The answer gives the core reason from the reference: the city's brightness and glory would blind people without the glasses. It omits the detail that Oz ordered them locked on when the city was built, which is a missing part but not a contradiction.; evidence in the passages 1.00

**oz-018** (fact, -0.33): How did the travellers cross the river on the way to the Emerald City?

- ru: "Страшила предложил, чтобы Железный Дровосек построил плот, на котором можно переплыть на другой берег [oz/en/c08/p039]. Дровосек начал рубить небольшие деревья для плота, но к ночи работа не была закончена, и путники заночевали под деревьями [oz/en/c08/p040, oz/en/c08/p041]. В отрывках не сказано, как именно они в итоге переправились через реку." — grade 1: The answer correctly states that the Tin Woodman chopped small trees to build a raft, matching the reference's key point. However, it claims the crossing method is not described and the work was unfinished, whereas the reference states the raft was built and used, so the answer omits the actual cros …; evidence in the passages 1.00
- sv: "Resenärerna korsade inte floden i de givna avsnitten; Tin Woodman började bygga en flotte av små träd, men när natten kom var arbetet inte färdigt [oz/en/c08/p039, oz/en/c08/p040, oz/en/c08/p041]." — grade 1: The answer mentions the Tin Woodman starting to build a raft from small trees, which matches part of the reference, but it wrongly claims the travelers did not cross the river and omits that the raft was completed and used to cross; it is only partly correct.; evidence in the passages 1.00

### Largest correctness losses of `long-retrieved-chapter` against `rag`

**oz-038** (aggregation, -0.83): In what order did Dorothy meet her three companions?

- en: "The passages only describe Dorothy meeting the Scarecrow, so the order in which she met all three companions cannot be determined from them. [oz/en/c04/p030, oz/en/c04/p037]" — refused; evidence in the passages 0.33
- ru: "В приведённых отрывках Дороти встречает только Страшилу, и это происходит после того, как она покидает дом Бока и идёт по дороге из жёлтого кирпича [oz/en/c04/p027, oz/en/c04/p030]; о встрече с двумя другими спутниками в отрывках ничего не сказано." — refused; evidence in the passages 0.33
- sv: "Passagerna beskriver bara Dorothys möte med Fågelskrämman och nämner inte de andra följeslagarna, så ordningen kan inte fastställas." — refused; evidence in the passages 0.33

**oz-018** (fact, -0.67): How did the travellers cross the river on the way to the Emerald City?

- en: "The passages do not say how they crossed the river: the Tin Woodman was still building a raft when night came and the work was not done [oz/en/c08/p039, oz/en/c08/p040, oz/en/c08/p041]." — refused; evidence in the passages 1.00
- ru: "Путешественники переправились через реку на плоту: Дороти села в середину и держала Тото, а Страшила и Железный Дровосек стояли на другом конце с длинными шестами, чтобы толкать плот по воде [oz/en/c09/p002]. Однако быстрое течение унесло плот вниз по реке, и Лев прыгнул в воду и поплыл к берегу, а Железный Дровосек держался за кончик его хвоста [oz/en/c09/p003, oz/en/c09/p014, oz/en/c09/p015]. За …" — grade 1: The answer says they crossed on a raft, which matches the reference, but it omits that the Tin Woodman chopped down small trees to build the raft and instead describes the raft as already existing with the Scarecrow and Tin Woodman poling it. The core detail about the Tin Woodman building the raft i …; evidence in the passages 0.00
- sv: "De byggde en flotte av stockar som plåtsnickaren fogade samman med träpinnar, och Dorothy satt i mitten med Toto i famnen medan lejonet, fågelskrämman och plåtsnickaren stod på flotten och styrde med långa stänger [oz/en/c09/p002]. När den snabba strömmen svepte flotten nedströms och vattnet blev för djupt för stängerna, hoppade det fega lejonet i vattnet och simmade mot stranden medan plåtsnickar …" — grade 1: The answer says they built a raft of logs, which matches the reference's raft, but it omits that the Tin Woodman chopped down the small trees, and it adds a different sequence of events (the Lion swimming ashore while holding the Tin Woodman's tail) that goes beyond the reference. The core fact of t …; evidence in the passages 0.00

**alice-014** (fact, -0.33): Why did the Pigeon take Alice for a serpent?

- en: "The Pigeon took Alice for a serpent because of her immensely long neck, which rose like a stalk out of the leaves, and it said it had never seen a little girl with such a neck. [alice/en/c05/p057, alice/en/c05/p072]" — grade 1: The answer correctly identifies Alice's extremely long neck as the reason the Pigeon thought she was a serpent. It omits the reference's second part, that she admitted to having eaten eggs, so it is only partly complete.; evidence in the passages 1.00
- sv: "Duvan trodde att Alice var en orm eftersom Alice hade en mycket lång hals som reste sig som en stjälk, och duvan sade att den aldrig sett en liten flicka med en sådan hals [alice/en/c05/p057, alice/en/c05/p072]. Duvan hade också problem med ormar som kom ned från träden och ville åt dess ägg [alice/en/c05/p066, alice/en/c05/p068]." — grade 1: The answer correctly identifies Alice's very long neck as the reason the pigeon thought she was a serpent, but it omits the reference's second point that Alice admitted to eating eggs; it instead adds the pigeon's worry about serpents stealing eggs, which is not what the reference states.; evidence in the passages 1.00

**alice-035** (detail, -0.33): How tall was Alice after she drank from the first bottle?

- ru: "В приведённых отрывках не говорится о бутылочке и о том, какого роста стала Алиса после того, как выпила из неё; сказано лишь, что она выросла более чем до девяти футов, а затем уменьшилась примерно до двух футов из-за веера [alice/en/c02/p005, alice/en/c02/p014]." — refused; evidence in the passages 0.00

**oz-032** (aggregation, -0.17): What did the Wicked Witch of the West send against the travellers, one after another?

- en: "The Wicked Witch first sent a pack of great wolves to tear them to pieces [oz/en/c13/p012, oz/en/c13/p013]. Then she sent a flock of wild crows to peck out their eyes [oz/en/c13/p023, oz/en/c13/p024], and after that a swarm of black bees to sting them to death [oz/en/c13/p031, oz/en/c13/p032]. Finally she sent her Winkie slaves with sharp spears [oz/en/c13/p036]." — grade 1: The answer correctly lists wolves, crows, black bees, and Winkie slaves with spears in order, but omits the final group, the Winged Monkeys, which the reference includes. That makes it partly correct.; evidence in the passages 1.00
- sv: "Den onda häxan skickade först en flock stora vargar, sedan en flock vilda kråkor, därefter ett svärm svarta bin och till sist sina slavar, winkierna, beväpnade med spjut. [oz/en/c13/p012, oz/en/c13/p023, oz/en/c13/p031, oz/en/c13/p036]" — grade 1: The answer lists wolves, crows, black bees, and the Winkie slaves with spears, matching most of the reference. It omits the final item, the Winged Monkeys, so it is only partly complete.; evidence in the passages 1.00

### Largest correctness losses of `long-book` against `rag`

**alice-014** (fact, -0.17): Why did the Pigeon take Alice for a serpent?

- sv: "Duvan trodde att Alice var en orm eftersom Alice hade en sådan lång hals [alice/en/c05/p072]. Duvan sade att den sett många små flickor men aldrig en med en sådan hals [alice/en/c05/p072]." — grade 1: The answer correctly captures the key reason from the reference: Alice's neck was very long, like a serpent's. It omits the second part of the reference, that Alice admitted to having eaten eggs, so it is only partly complete.; evidence in the passages 1.00

**jungle-book-011** (fact, -0.17): How did Nag finally die in the bathroom?

- sv: "Ja, Rikki-tikki höll fast Nag vid huvudet i badrummet tills den stora mannen sköt honom med hagelbössan [jungle-book/en/c09/p063]. Rikki-tikki höll kvar med slutna ögon och trodde att han var död, men huvudet rörde sig inte [jungle-book/en/c09/p064]." — grade 1: The answer states Rikki-tikki held Nag by the head in the bathroom until the big man shot him with a shotgun, which matches the reference's core. It omits the detail that the man was woken by the noise and fired both barrels behind the hood, and the added line about Rikki-tikki's eyes is extra but n …; evidence in the passages 1.00

**oz-007** (fact, -0.17): Why does everyone in the Emerald City have to wear spectacles?

- sv: "Alla i Smaragdstaden måste bära glasögon eftersom stadens glans och prakt annars skulle blända dem, och till och med de som bor där måste bära dem natt och dag [oz/en/c11/p054]." — grade 1: The answer correctly states that without the glasses the city's brightness and splendor would blind the inhabitants, matching the core of the reference. It omits that Oz ordered them locked on when the city was built, but this is a minor omission rather than a contradiction.; evidence in the passages 1.00

**oz-042** (multi-hop, -0.17): What became of the shoes of the witch that Dorothy's house fell on?

- en: "The silver shoes of the Wicked Witch of the East were given to Dorothy, who wore them on her journey [oz/en/c03/p034, oz/en/c04/p007]. In the end, when Dorothy flew home to Kansas, the Silver Shoes fell off in her flight through the air and were lost forever in the desert [oz/en/c24/p040]." — grade 1: The answer correctly states the silver shoes were given to Dorothy and worn on her journey, matching the reference. It omits that the witch's feet dried up in the sun, leaving only the shoes, and adds a claim about the shoes being lost in the desert on her flight home, which is extra detail not cont …; evidence in the passages 1.00
- ru: "Серебряные башмачки, принадлежавшие ведьме, Дороти забрала себе и носила их [oz/en/c03/p034, oz/en/c04/p007]. Позже, когда Дороти тремя шагами вернулась в Канзас, башмачки слетели с неё во время полёта и навсегда потерялись в пустыне [oz/en/c24/p040]." — grade 1: The answer correctly says Dorothy took the silver shoes and wore them, which matches the reference's core point. However, it omits that the witch's feet dried up in the sun, leaving only the shoes, and adds a later detail (lost in the desert on return to Kansas) not in the reference; the omission is …; evidence in the passages 1.00
- sv: "Dorothy tog silver skorna som tillhört den döda häxan och bar dem, och de passade henne som om de var gjorda för henne [oz/en/c03/p034, oz/en/c04/p007]. Senare förlorade hon dem: under flykten genom luften föll de av och försvann för alltid i öknen [oz/en/c24/p040]." — grade 1: The answer correctly states Dorothy took the silver shoes of the dead witch and wore them, which matches the reference's core point. However, it adds that she later lost them in the desert, which is not in the reference and is not a contradiction of what the reference states; the reference's explici …; evidence in the passages 1.00

### Largest correctness losses of `long-all` against `rag`

**oz-050** (detail, -0.33): How many kinds of cookies did the Quadling farmer's wife serve the travellers?

- ru: "В отрывках не указано, сколько видов печенья подала жена фермера: сказано лишь, что она дала обед с тремя видами пирога и четырьмя видами печенья [oz/en/c23/p023]." — refused; evidence in the passages 1.00
- sv: "Quadlingbondens fru gav resenärerna en god middag med tre sorters kakor och fyra sorters småkakor, samt en skål mjölk till Toto [oz/en/c23/p023]." — grade 1: The reference says four kinds of cakes (with three kinds of cake, i.e., cakes in general counted as four kinds total). The answer states three kinds of cakes and four kinds of small cookies, which is a different breakdown; it gives the figure four but frames it as 'fyra sorters småkakor' alongside t …; evidence in the passages 1.00

**oz-032** (aggregation, -0.17): What did the Wicked Witch of the West send against the travellers, one after another?

- en: "The Wicked Witch of the West first sent a pack of great wolves to tear the travellers to pieces [oz/en/c13/p012, oz/en/c13/p013]. Then she sent a flock of wild crows to peck out their eyes [oz/en/c13/p023, oz/en/c13/p024], then a swarm of black bees to sting them to death [oz/en/c13/p031, oz/en/c13/p032], and finally a dozen of her Winkie slaves armed with sharp spears [oz/en/c13/p036]." — grade 1: The answer correctly lists wolves, crows, black bees, and Winkie slaves with spears, but omits the Winged Monkeys, which the reference includes as the final group. That is a partial omission, so it is only partly correct.; evidence in the passages 1.00
- ru: "Злая Волшебница Запада сначала послала на путников стаю больших волков, чтобы разорвать их на куски [oz/en/c13/p012, oz/en/c13/p013]. Затем она послала стаю диких ворон, чтобы выклевать им глаза и разорвать их [oz/en/c13/p023, oz/en/c13/p024]. После этого она послала рой чёрных пчёл, чтобы зажалить их насмерть [oz/en/c13/p031, oz/en/c13/p032], а затем дюжину своих рабов-Винки с острыми копьями [oz …" — grade 1: The answer correctly lists wolves, crows, black bees, and Winkie slaves with spears in order, matching most of the reference. It omits the final item, the Winged Monkeys, so the answer is incomplete.; evidence in the passages 1.00

**alice-028** (aggregation, -0.17): What did Alice eat or drink in Wonderland that changed her size?

- en: "Alice drank from a little bottle labelled "DRINK ME" and shrank to ten inches high [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. She also ate a small cake marked "EAT ME" in currants [alice/en/c01/p025]. Later, a fan she held made her shrink, and pebbles that turned into little cakes made her smaller again [alice/en/c02/p014, alice/en/c04/p033, alice/en/c04/p034]." — grade 1: The answer covers the DRINK ME bottle (shrank), the EAT ME cake (grew, implied by contrast), and the pebble cakes (shrank), but omits the bottle in the White Rabbit's house and the Caterpillar's mushroom pieces. Its mention of a fan is extra and not in the reference list of food or drink, so the ans …; evidence in the passages 1.00
- ru: "Алиса выпила из бутылочки с надписью «DRINK ME» и уменьшилась до десяти дюймов [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Съев пирожное с надписью «EAT ME», она снова не изменилась в размере [alice/en/c01/p025, alice/en/c01/p026]. Позже от пирожных, в которые превратились камешки, она стала уменьшаться [alice/en/c04/p033, alice/en/c04/p034]." — grade 0: The answer correctly identifies the DRINK ME bottle (shrink) and the pebble-cakes (shrink), but wrongly says the EAT ME cake left her size unchanged, whereas the reference says it made her grow. It also omits the bottle in the White Rabbit's house and the Caterpillar's mushroom.; evidence in the passages 1.00
- sv: "Alice drack ur en flaska märkt "DRINK ME" och krympte till tio tum [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Hon åt också en liten kaka märkt "EAT ME" [alice/en/c01/p025]. Senare växte hon av att dricka ur en annan flaska i kaninens hus [alice/en/c04/p005, alice/en/c04/p006] och krympte av kakor som blev till av småstenar [alice/en/c04/p033, alice/en/c04/p034]." — grade 1: The answer covers the DRINK ME bottle (shrank), the EAT ME cake, the bottle in the White Rabbit's house (grew), and the pebble cakes (shrank), matching most of the reference. It omits the Caterpillar's mushroom pieces, so it is only partly complete.; evidence in the passages 1.00

**alice-031** (multi-hop, -0.17): Why is it always six o'clock at the Hatter's tea-table?

- ru: "Шляпник объясняет, что он поссорился со Временем ещё в марте, и с тех пор Время не делает ничего, что бы он ни просил, — «всегда шесть часов» [alice/en/c07/p048, alice/en/c07/p057]. Поэтому у них всегда время пить чай, и им некогда мыть посуду между переменами [alice/en/c07/p059]." — grade 1: The answer says the Hatter quarreled with Time and since then Time won't do what he asks, so it's always six o'clock, matching the reference's core idea. However, it omits the Queen's concert and the specific cause (singing and being told he was murdering the time) and instead attributes the quarrel …; evidence in the passages 1.00

**jungle-book-027** (aggregation, -0.17): What did the monkeys do to amuse themselves in the ruined city?

- ru: "Обезьяны (Бандар-лог) водили хороводы, пели глупые песни и произносили речи, а также пытались плести из лиан, но быстро теряли интерес и начинали дёргать друг друга за хвосты или прыгать на четвереньках [jungle-book/en/c03/p110]. Они также сидели кругами в зале совета, искали блох и делали вид, что они люди, собирали обломки штукатурки и кирпичей, а потом забывали, куда их спрятали, и дрались [jun …" — grade 1: The answer covers the key reference points: sitting in the council chamber hunting fleas and collecting plaster and bricks. It adds extra details (dancing, singing, vine-weaving, fighting) that do not contradict the reference, but it omits the detail about shaking rose and orange trees for sport.; evidence in the passages 1.00

## Conclusion

Test split, all 89 questions in en/ru/sv; one answer model (DeepSeek V4.1 Flash, `answer.v1`, thinking off) for every
run, so only the context differs. No parameter was tuned: there is nothing to choose on dev, so the dev split was used
only for a 5-question smoke run.

- **Quality.** The whole book in context is better than the best RAG pipeline: correctness +0.04 [+0.01, +0.06]
  (0.95 vs 0.91), citation recall +0.05 [+0.01, +0.10], faithfulness equal. All three books: +0.03 [0.00, +0.06], but
  fewer refused unanswerable questions (0.89 vs 0.96, −0.07 [−0.19, 0.00]; 2 of its 3 such answers do say "the book
  does not tell" but set `answerable: true`). Whole chapters (oracle or retrieved) are equal to RAG in correctness and
  slightly more faithful (+0.02). The gain of the book comes where retrieval missed: most of the questions it wins had
  RAG context recall 0 or partial, mostly Russian and Swedish queries (sv correctness 0.88 → 0.94).
- **Lost in the middle: not seen.** `long-book` correctness by evidence position 0.96 / 0.98 / 0.91 (start / middle /
  end), `long-all` 0.94 / 0.93 / 0.95; `detail` questions 0.94 (RAG) → 0.98 (book). The hypothesis "loses on `detail`"
  is refuted for this model and these 43k–173k-token contexts.
- **Cost.** Per 100 queries at the configured full input price ($0.036 per M): RAG answer $0.014 (end to end with
  embedding and reranking $0.035), book $0.22 (15× the RAG answer, 6× RAG end to end), all books $0.64 (45×, 18×).
  The provider's prompt cache served 99–100% of the book input in this run (the books come first in the prompt):
  book $0.066 (1.9× RAG end to end), all $0.18 (5×). Without a cache the price depends on the OpenRouter provider
  ($0.02–1.2 per M input for this model); uncached probe calls were billed $0.10–0.14 per M, 3–4× the configured price.
- **Latency** (answers 6 at a time, `--cold`: every call was made). With a warm provider cache a whole-book answer takes as long as a RAG answer (1.1 s median, p95 1.9 s)
  and is faster end to end, because RAG adds query embedding and reranking (2.8 s median, p95 4.8 s). A sequential
  probe ([latency probe](2026-12-21_EXP-10_latency-probe.md), 6 calls each, streaming) without the cache: book time to first token 1.7 s, total 2.1 s (max 4.1 s); all books
  3.2 s, total 3.8 s (max 11 s); with the cache 0.6–0.7 s and 1.2 s.
- **Decision.** The RAG pipeline stays the default: the `book` scope takes the book from the golden set (the LLM
  router of EXP-05 misroutes 2% of test queries), the whole-corpus context refuses worse, the cost grows with the corpus and with every cache
  miss, and it does not run on the 8 GB laptop. `long-book` (with a book router) is a candidate for the final
  combination (I13).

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

`long-oracle-chapter`:

```json
{
  "name": "long-oracle-chapter",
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
    "method": "long-context",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "scope": "oracle-chapter"
  }
}
```

`long-retrieved-chapter`:

```json
{
  "name": "long-retrieved-chapter",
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
    "method": "long-context",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "scope": "retrieved-chapter"
  }
}
```

`long-book`:

```json
{
  "name": "long-book",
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
    "method": "long-context",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "scope": "book"
  }
}
```

`long-all`:

```json
{
  "name": "long-all",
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
    "method": "long-context",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "scope": "all"
  }
}
```

