# EXP-13 — answers-test

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `d60b401+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions (80 answerable, 9 unanswerable), 267 queries in en, ru, sv |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `rag` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 6 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context), steps (agent) | Retrieval |
|---|---|---|---|---|---|
| `rag` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `agent-6` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v2` | ≤ 6 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `routed-book` | long-context | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | scope `routed-book` | book router deepseek-flash book-router.v1 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | names | context-recall | context-full |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.92 [0.88, 0.95] | 0.87 [0.80, 0.93] | 0.97 [0.96, 0.99] | 0.98 [0.96, 0.99] | 0.86 [0.80, 0.92] | **0.96 [0.89, 1.00]** | 0.02 [0.00, 0.05] | **0.99 [0.98, 1.00]** | 0.75 [0.65, 0.83] | 0.90 [0.85, 0.95] | 0.85 [0.76, 0.92] |
| `agent-6` | **0.95 [0.91, 0.98]** | **0.91 [0.86, 0.95]** | 0.98 [0.97, 0.99] | 0.97 [0.95, 0.98] | **0.90 [0.85, 0.94]** | 0.93 [0.78, 1.00] | **0.01 [0.00, 0.03]** | **0.99 [0.97, 1.00]** | **0.86 [0.79, 0.91]** | 0.95 [0.91, 0.98] | 0.93 [0.88, 0.97] |
| `routed-book` | 0.93 [0.89, 0.96] | 0.89 [0.83, 0.94] | **0.99 [0.97, 1.00]** | **0.99 [0.99, 1.00]** | **0.90 [0.85, 0.95]** | **0.96 [0.89, 1.00]** | 0.02 [0.00, 0.04] | **0.99 [0.98, 1.00]** | 0.82 [0.74, 0.89] | **0.98 [0.96, 1.00]** | **0.98 [0.96, 1.00]** |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side; for an agent all passages its tools showed), `context-full` all evidence spans in the passages. Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `rag` | 0 | 0 | 1 | 0 | 0 | 7.5 / 1,847 | 2,393 / 114 | 1.13 / 1131 ms | 4.82 / 1211 ms | 0.0143 | 0.0133 (17%) |
| `agent-6` | 0 | 0 | 0 | 0 | 1 | 12.4 / 3,007 | 8,293 / 269 | 4.64 / 5063 ms | 17 / 10092 ms | 0.0433 | 0.0320 (53%) |
| `routed-book` | 0 | 0 | 0 | 0 | 1 | 18.4 / 59,496 | 61,156 / 116 | 4.38 / 7.78 ms | 5.53 / 11 ms | 0.2260 | 0.0707 (98%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `rag` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,197 | 1,197 | 0 | 0 | no price |
| `rag` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 535 | 500 | 88,456 | 3,302 | 0.004511 USD |
| `rag` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 471 | 439 | 80,577 | 4,588 | 0.010352 USD |
| `agent-6` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,498 | 1,243 | 1,847 | 0 | 0.000277 USD |
| `agent-6` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 1,253 | 647 | 2,580,071 | 48,692 | 0.099041 USD |
| `agent-6` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 478 | 307 | 498,241 | 25,220 | 0.062434 USD |
| `routed-book` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 534 | 530 | 307,431 | 318 | 0.011187 USD |
| `routed-book` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 473 | 473 | 0 | 0 | no price |

## Paired comparison with `rag`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `agent-6` | +0.03 [0.00, +0.06] | 0.00 [-0.01, +0.02] | +0.04 [0.00, +0.08] | -0.04 [-0.19, +0.11] | -0.01 [-0.04, +0.01] |
| `routed-book` | +0.01 [-0.02, +0.05] | +0.01 [0.00, +0.03] | +0.04 [0.00, +0.08] | 0.00 [0.00, 0.00] | 0.00 [-0.03, +0.03] |

## Per language

| Run | en correctness | en faithfulness | en language | en names | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.95 | 0.99 | 1.00 | 0.72 | 0.92 | 0.96 | 1.00 | 0.76 | 0.89 | 0.97 | 0.98 | 0.72 |
| `agent-6` | 0.96 | 0.97 | 1.00 | 0.81 | 0.94 | 0.97 | 1.00 | 0.92 | 0.93 | 0.99 | 0.97 | 0.82 |
| `routed-book` | 0.94 | 0.99 | 1.00 | 0.79 | 0.94 | 0.97 | 1.00 | 0.84 | 0.92 | 1.00 | 0.98 | 0.80 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (32) | paraphrase (13) | aggregation (13) | multi-hop (9) | unanswerable (9) | detail (9) | cross-book (4) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `rag` | 0.98 | 0.85 | 0.82 | 0.87 | 0.96 | 0.94 | 1.00 |
| `agent-6` | 0.99 | 0.90 | 0.90 | 0.94 | 0.93 | 0.91 | 1.00 |
| `routed-book` | 0.98 | 0.86 | 0.90 | 0.89 | 0.96 | 0.91 | 1.00 |

Evidence in the passages per answerable type: `context-full` (every evidence span) / `context-recall`.

| Run | fact | paraphrase | aggregation | multi-hop | detail | cross-book |
|---|---:|---:|---:|---:|---:|---:|
| `rag` | 0.96 / 0.96 | 0.92 / 0.92 | 0.46 / 0.70 | 0.70 / 0.83 | 0.96 / 0.96 | 1.00 / 1.00 |
| `agent-6` | 0.99 / 0.99 | 0.97 / 0.97 | 0.85 / 0.91 | 0.78 / 0.89 | 0.93 / 0.93 | 0.83 / 0.83 |
| `routed-book` | 1.00 / 1.00 | 0.95 / 0.95 | 1.00 / 1.00 | 1.00 / 1.00 | 0.93 / 0.93 | 1.00 / 1.00 |

## Agent

| Run | Rounds per query (mean / max) | Searches | Reads | Tool errors | Stopped by the limit | Model calls | Context tokens (median / p95) | Model tokens in / out per query | Model time (median / p95) | Tool time (median / p95) |
|---|---|---:|---:|---:|---:|---:|---|---|---|---|
| `agent-6` | 1.48 / 6 | 2.13 | 0.19 | 0 | 11 (4%) | 2.48 | 2,665 / 5,756 | 8,293 / 269 | 4.64 / 5063 ms | 11 / 4743 ms |

Per value a mean over queries. Rounds: model calls that asked for tools (several calls in one round run at the same time). Searches run the configuration's retrieval pipeline (embedding and reranker calls are in the usage table). Model calls: the rounds and the answer call(s).

Rounds / searches / reads per query by type:

| Run | fact | paraphrase | aggregation | multi-hop | unanswerable | detail | cross-book |
|---|---:|---:|---:|---:|---:|---:|---:|
| `agent-6` | 1.1 / 1.5 / 0.1 | 1.4 / 2.0 / 0.2 | 1.4 / 2.1 / 0.3 | 1.4 / 1.9 / 0.3 | 3.3 / 5.0 / 0.4 | 1.4 / 2.2 / 0.0 | 1.1 / 1.3 / 0.1 |

## Evidence position in a long context

Correctness of answerable queries by where their evidence sits in the passage block (0 start, 1 end; mean over the evidence spans), queries in brackets: the "lost in the middle" check.

| Run | start (0–⅓) | middle (⅓–⅔) | end (⅔–1) |
|---|---:|---:|---:|
| `routed-book` | 0.96 (78) | 0.98 (71) | 0.91 (87) |

## Failures

### Worst answerable questions of `rag`

**alice-023** (paraphrase, correctness 0.00): Which herb, according to the Duchess, sours people's temper? — reference: Camomile, which makes them bitter.

- en: "According to Alice's reasoning, which she is pleased to have discovered as a new kind of rule, it is vinegar that makes people sour [alice/en/c09/p003]. The passages do not show the Duchess herself stating this [alice/en/c09/p003]." — grade 0: The reference says the herb is camomile, which the Duchess says makes people bitter. The answer names vinegar and attributes the idea to Alice, not the Duchess, so it is wrong.; evidence in the passages 1.00
- ru: "В приведённых отрывках Герцогиня не говорит о траве, которая портит характер. Алиса сама рассуждает, что перец делает людей вспыльчивыми, уксус — кислыми, а ромашка — горькими [alice/en/c09/p003]." — refused; evidence in the passages 1.00
- sv: "Hertiginnan säger att vinäger gör folk sura [alice/en/c09/p003]." — grade 0: The reference says the herb is camomile, which makes people bitter. The answer names vinegar as the thing that makes people sour, which is a different item and contradicts the reference.; evidence in the passages 1.00

**oz-023** (paraphrase, correctness 0.33): What had happened to the Lion's body while he lived in the green city? — reference: He had grown thinner: he said he had lost much flesh there.

- en: "The Lion said that city life did not agree with him and that he had lost much flesh since he lived there [oz/en/c20/p008]." — grade 2: The answer states the Lion lost much flesh while in the green city, matching the reference's point that he grew thinner. The extra detail about city life not agreeing with him does not contradict the reference.; evidence in the passages 1.00
- ru: "В приведённых отрывках ничего не говорится о том, что случилось с телом Льва, пока он жил в Изумрудном городе; упоминается лишь, что Лев получил от Оза напиток, который тот назвал мужеством [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]." — refused; evidence in the passages 0.00
- sv: "Passagerna beskriver hur Dorothy och hennes följe får gröna glasögon och går in i Smaragdstaden, men de säger ingenting om vad som hände med Lejonets kropp medan han bodde där [oz/en/c11/p056, oz/en/c12/p001]." — refused; evidence in the passages 0.00

**alice-028** (aggregation, correctness 0.50): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- en: "Alice ate a small cake marked "EAT ME" and finished it off [alice/en/c01/p025, alice/en/c01/p027]. She also drank from a bottle labeled "DRINK ME" and soon finished it off [alice/en/c01/p015, alice/en/c01/p017]. Later she swallowed one of the pebbles-turned-cakes and began shrinking directly [alice/en/c04/p033, alice/en/c04/p034], and she nibbled bits of the Caterpillar's mushroom, one side making …" — grade 1: The answer covers the EAT ME cake, the DRINK ME bottle, the pebble cakes that shrink her, and the Caterpillar's mushroom changing her size either way. It omits the bottle in the White Rabbit's house that made her grow, so it is only partly complete.; evidence in the passages 1.00
- ru: "Алиса съела пирожок с надписью «EAT ME», но сначала осталась того же размера [alice/en/c01/p025, alice/en/c01/p026]. Она выпила из бутылочки с надписью «DRINK ME», и после этого стала всего десять дюймов ростом [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Позже она ела кусочки гриба: от одного бока она становилась выше, от другого — ниже [alice/en/c05/p048, alice/en/c05/p052, alice/e …" — grade 1: The answer correctly mentions the 'DRINK ME' bottle (shrinking) and the 'EAT ME' cake, and the mushroom pieces changing height in either direction. However, it wrongly says the EAT ME cake initially left her the same size (it made her grow), and it omits the bottle in the White Rabbit's house and th …; evidence in the passages 0.50
- sv: "Alice drack ur en flaska märkt "DRINK ME" och åt sedan en liten kaka märkt "EAT ME" [alice/en/c01/p015, alice/en/c01/p025]. Hon åt också en av de små kakorna som pebbles förvandlats till och började krympa [alice/en/c04/p033, alice/en/c04/p034]. Hon bet också i svampens båda sidor, vilket fick hennes haka att slå i foten och henne att krympa [alice/en/c05/p051, alice/en/c05/p052, alice/en/c05/p053 …" — grade 1: The answer covers the DRINK ME bottle (shrinking), the EAT ME cake, and the little pebble cakes (shrinking), plus the mushroom. It omits the bottle in the White Rabbit's house that made her grow, so the answer is only partly complete.; evidence in the passages 0.50

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- en: "The baggage-camel said that in battle they all sat down, a hundred of them, in a big square while the men fired over their backs [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. The gun bullocks said they put all twenty yoke to the big gun when Two Tails trumpets and tug it across the level plain, grazing while the big guns fire [jungle-book/en/c13/p060, jungle-book/en/c13/p062]. The troop-hors …" — grade 1: The answer covers the camels sitting in a square, the gun bullocks pulling the big gun across the plain, and the troop-horse's trust in his rider. It omits the screw-gun mules climbing mountains and the elephant Two Tails being afraid because he can see what will happen, and it adds a detail (lying  …; evidence in the passages 0.33
- ru: "О том, как они ведут себя в бою, рассказывали верблюд, который садился в большой квадрат, пока через него стреляли, и быки, которые впрягались в большие пушки и везли их через равнину [jungle-book/en/c13/p052, jungle-book/en/c13/p054, jungle-book/en/c13/p060, jungle-book/en/c13/p062]. Также о своём поведении в бою говорил слон, который трубит, чтобы показать, что не пойдёт ближе к дыму [jungle-boo …" — grade 1: The answer covers the camels sitting in a square, the bullocks pulling big guns, and the elephant's behavior, but omits the screw-gun mules climbing mountains and the troop-horse trusting his rider and lance. It also describes the elephant as trumpeting to refuse going near smoke, whereas the refere …; evidence in the passages 0.33
- sv: "Kamelen berättade att de satt ner i en stor fyrkant medan männen sköt över deras ryggar [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. Skjutoxarna sade att de spänner tjugo par för den stora kanonen när Two Tails trumpetar och betar sedan tills de spänns för igen [jungle-book/en/c13/p060, jungle-book/en/c13/p062, jungle-book/en/c13/p064]. Även mulan Billy och trupphästen beskrev hur de lyder  …" — grade 1: The answer covers the camels sitting in a square, the bullocks pulling the big guns, and the troop-horse, but it omits the screw-gun mules climbing mountains (it mentions a mule Billy in a vague way) and the elephant Two Tails' fear is mentioned only as trumpeting, not as him seeing what will happen …; evidence in the passages 0.67

**oz-031** (aggregation, correctness 0.50): What did the Wizard give the Scarecrow, the Tin Woodman and the Lion? — reference: Brains of bran mixed with pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.

- en: "The Wizard gave the Scarecrow brains made of bran mixed with pins and needles, which he stuffed into his head [oz/en/c17/p010, oz/en/c17/p011]. He gave the Tin Woodman a heart, cutting a hole in his breast to place it [oz/en/c17/p020]. He gave the Lion a drink from a green bottle that he said would be courage once swallowed [oz/en/c17/p034, oz/en/c17/p037]." — grade 1: The answer correctly gives the Scarecrow bran-and-pins brains and the Lion courage, but for the Tin Woodman it omits the silk heart stuffed with sawdust, and it says the Lion drank from a green bottle rather than a green-gold dish, so it is only partly accurate.; evidence in the passages 0.67
- ru: "Волшебник дал Страшиле мозги, Железному Дровосеку — сердце, а Льву — смелость [oz/en/c16/p024, oz/en/c16/p025, oz/en/c16/p026]. Лев выпил напиток из зелёной бутылки, который, по словам Оза, становится смелостью, если его проглотить [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]. О том, что именно получил Страшила и как вставили сердце Дровосеку, в отрывках подробно не сказано [oz/en/c16/p080, oz …" — grade 1: The answer correctly identifies brains, heart, and courage as the gifts, but omits the specifics of the reference (bran mixed with pins and needles, silk heart stuffed with sawdust, drinking from a green-gold dish) and says those details are not described, and mentions a green bottle instead of a di …; evidence in the passages 0.33
- sv: "Trollkarlen gav Fågelskrämman hjärnor, Plåtmannen ett hjärta och Lejonet mod. Lejonet fick dricka ur en grön flaska och kände sig sedan fullt av mod. [oz/en/c16/p080, oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p040]" — grade 1: The answer correctly names brains, a heart, and courage for the three characters, but it omits the details of the reference: bran mixed with pins and needles, a silk heart stuffed with sawdust, and the drink from a green-gold dish (it instead says a green bottle). Part of the reference is present, b …; evidence in the passages 0.33

**alice-031** (multi-hop, correctness 0.67): Why is it always six o'clock at the Hatter's tea-table? — reference: When the Hatter sang at the Queen's concert, she shouted that he was murdering the time; since then Time will not do anything he asks, so it is always tea-time.

- en: "The Hatter says that ever since he quarrelled with Time, Time won't do anything he asks, so it is always six o'clock [alice/en/c07/p057]. Because it is always tea-time, they have no time to wash the tea-things between whiles [alice/en/c07/p059]." — grade 1: The answer captures the core of the reference: the Hatter quarrelled with Time and Time won't do what he asks, so it stays tea-time/six o'clock. It omits the specific origin (the Queen's concert and the Queen shouting that he was murdering the time), so it is partly complete, but nothing it says con …; evidence in the passages 1.00
- ru: "Шляпник говорит, что с тех пор, как он поссорился с Временем, оно не делает ничего, о чём он просит, и теперь всегда шесть часов [alice/en/c07/p057]. Из-за этого у них всегда время пить чай, и нет времени мыть посуду между переменами [alice/en/c07/p059]." — grade 1: The answer captures the core of the reference: since the quarrel with Time, Time won't do what the Hatter asks, so it is always six o'clock/tea-time. It omits the specific trigger (singing at the Queen's concert and the Queen shouting he was murdering time), but that is a missing detail rather than  …; evidence in the passages 1.00
- sv: "Hattmakaren säger att han grälade med Tiden i mars, och sedan dess vill Tiden inte göra något han ber om: "It's always six o'clock now" [alice/en/c07/p048, alice/en/c07/p057]. Därför är det alltid te-tid och de hinner inte diska mellan omgångarna [alice/en/c07/p059]." — grade 2: The answer captures the core of the reference: the Hatter quarrelled with Time (in March) and since then Time won't do what he asks, so it is always tea-time. It omits the detail that the Queen's concert and the Queen shouting 'murdering the time' triggered it, but this is a minor omission and nothi …; evidence in the passages 1.00

**alice-036** (detail, correctness 0.67): How deep was the pool of tears? — reference: About four inches deep.

- en: "The pool of tears was about four inches deep and reached half down the hall [alice/en/c02/p007]." — grade 2: The answer states the pool was about four inches deep, matching the reference. The extra detail about reaching half down the hall is consistent with the book and does not contradict the reference.; evidence in the passages 1.00
- ru: "Озеро слёз было около четырёх дюймов глубиной и доходило до половины зала [alice/en/c02/p007]." — grade 2: The answer states the lake of tears was about four inches deep, matching the reference; the added detail about reaching halfway up the hall is extra and does not contradict the reference.; evidence in the passages 1.00
- sv: "Passagerna säger inte hur djup tårsjön var; de nämner bara att Alice var upp till hakan i den och att hon grät den när hon var nio fot lång [alice/en/c02/p016]." — refused; evidence in the passages 0.00

**jungle-book-013** (fact, correctness 0.67): Where did the great review take place, and whom was the Viceroy receiving there? — reference: At Rawal Pindi; the Viceroy of India was receiving a visit from the Amir of Afghanistan.

- en: "The review took place at a place called Rawal Pindi, where thirty thousand men and thousands of animals were gathered [jungle-book/en/c13/p002]. There the Viceroy of India was receiving a visit from the Amir of Afghanistan [jungle-book/en/c13/p002]." — grade 2: The answer correctly identifies Rawal Pindi as the location and the Amir of Afghanistan as the visitor received by the Viceroy of India, matching the reference. The extra detail about thirty thousand men and animals does not contradict the reference.; evidence in the passages 1.00
- ru: "Великий парад проходил на равнине, где войска выстроились в линию и двинулись к вице-королю и эмиру Афганистана [jungle-book/en/c13/p140, jungle-book/en/c13/p141]. Вице-король принимал эмира Афганистана, который сидел рядом с ним [jungle-book/en/c13/p140]." — grade 1: The answer correctly identifies that the Viceroy received the Amir of Afghanistan, but it omits the location, Rawal Pindi, stating only 'на равнине' (on a plain) instead of naming the place.; evidence in the passages 0.00
- sv: "Passagerna anger inte var paraden ägde rum, men de säger att vicekungen tog emot Amir av Afghanistan där [jungle-book/en/c13/p140]." — grade 1: The answer correctly identifies that the Viceroy received the Amir of Afghanistan, but it fails to state the location (Rawal Pindi) and wrongly claims the passages do not specify where the parade took place, so it is only partly correct.; evidence in the passages 0.00

**jungle-book-028** (aggregation, correctness 0.67): Whom did Kotick ask for a safe island before he found one? — reference: A sea lion at Sea Lion's Neck, the walrus Sea Vitch, and at last the Sea Cows, whom he followed.

- en: "Kotick asked Sea Vitch the walrus, who told him to go and ask Sea Cow [jungle-book/en/c07/p058, jungle-book/en/c07/p062]. Earlier he had also spoken with the Sea Lion, who said seals would always be driven unless they found an island where no men ever come [jungle-book/en/c07/p050]." — grade 1: The answer names the walrus Sea Vitch and mentions the Sea Lion (at Sea Lion's Neck context), matching most of the reference's people asked. It omits the final Sea Cows being followed as the one who actually led him to the island, though it mentions Sea Cow as the one Sea Vitch sent him to; this is  …; evidence in the passages 0.67
- ru: "Котик спрашивал у морского льва, который посоветовал ему обратиться к Моржу Си Вичу на Острове Моржей [jungle-book/en/c07/p052]. Си Вич сначала велел ему убираться, но после того, как Котик обозвал его «пожирателем ракушек», сказал идти к Морской Корове [jungle-book/en/c07/p059, jungle-book/en/c07/p062]. Также он расспрашивал старого альбатроса, который советовал Кергелен, и старого тюленя из Зате …" — grade 2: The answer correctly names the sea lion, the walrus Sea Vitch, and the Sea Cows as sources Kotik consulted, matching the reference. It adds an albatross and an old seal, which are extra details not contradicting the reference, though it does not explicitly state he followed the Sea Cows to the islan …; evidence in the passages 0.67
- sv: "Kotick frågade sjölejonet om det fanns en sådan ö [jungle-book/en/c07/p051], och senare frågade han Sea Vitch om det fanns någon plats för sälar där människor aldrig kommer [jungle-book/en/c07/p058]. Sea Vitch svarade att han skulle gå och fråga Sea Cow [jungle-book/en/c07/p062]." — grade 1: The answer names the sea lion and Sea Vitch (the walrus) correctly, and mentions the Sea Cow, but omits Sea Lion's Neck and implies Kotick asked the Sea Cows directly only through Sea Vitch; it captures most of the reference without contradicting it, so it is partly correct.; evidence in the passages 0.67

**oz-024** (paraphrase, correctness 0.67): Why was the little old man from Omaha glad to give up his throne and leave? — reference: He was tired of being a humbug and wanted to go back to Kansas and work in a circus again.

- en: "Oz says he is tired of being such a humbug, and that if he left the Palace his people would discover he is not a Wizard and be vexed with him for deceiving them, so he has to stay shut up in his rooms all day, which gets tiresome [oz/en/c18/p014]. He would much rather go back to Kansas with Dorothy and be in a circus again [oz/en/c18/p014]." — grade 2: The answer captures both key points of the reference: Oz is tired of being a humbug and wants to return to Kansas to work in a circus again. The extra details about being shut up in the Palace and fear of discovery do not contradict the reference.; evidence in the passages 1.00
- ru: "Оз сказал, что устал быть таким обманщиком: если бы он вышел из дворца, люди обнаружили бы, что он не волшебник, и рассердились бы на него за обман, поэтому ему приходилось сидеть взаперти, и это ему надоело [oz/en/c18/p014]. Он предпочёл бы вернуться в Канзас с Дороти и снова выступать в цирке [oz/en/c18/p014]." — grade 2: The answer states the key points of the reference: Oz was tired of being a humbug (обманщик) and wanted to return to Kansas and work in the circus again. The extra detail about being confined to the palace does not contradict the reference.; evidence in the passages 1.00
- sv: "Passagerna säger inte att mannen från Omaha var glad över att ge upp sin tron och lämna; de visar tvärtom att han lämnade i en ballong medan folket sörjde förlusten av honom [oz/en/c18/p030, oz/en/c18/p031, oz/en/c18/p033]." — refused; evidence in the passages 0.00

### Worst answerable questions of `agent-6`

**alice-023** (paraphrase, correctness 0.17): Which herb, according to the Duchess, sours people's temper? — reference: Camomile, which makes them bitter.

- en: "According to Alice's reflection (echoing the Duchess's kitchen lesson), it is vinegar that makes people sour, while pepper makes them hot-tempered and camomile makes them bitter [alice/en/c09/p003]." — grade 1: The answer names camomile as making people bitter, matching the reference, but wrongly says vinegar is the sourness-causing ingredient, which the reference does not mention and which partly contradicts the question's framing of an herb.; evidence in the passages 1.00; agent: 1 search "Duchess temper sour herb" [alice] +8
- ru: "По словам Герцогини, характер людям портит горчица: «flamingoes and mustard both bite» — и фламинго, и горчица кусаются [alice/en/c09/p015]. (Мысль о перце, от которого люди становятся вспыльчивыми, принадлежит Алисе, а не Герцогине [alice/en/c09/p003].)" — grade 0: The reference says the herb is camomile, which makes people bitter; the answer names mustard instead, which contradicts the reference.; evidence in the passages 1.00; agent: 1 search "Duchess temper grass" [alice] +8, 1 search "Duchess mustard temper" [alice] +3
- sv: "Enligt Alice är det peppar som gör folk hetsiga, medan vinäger gör dem sura – men det är Alice själv som säger det, inte hertiginnan [alice/en/c09/p003]. Hertiginnan säger bara att allt har en moral [alice/en/c09/p006]." — grade 0: The reference says the herb making people bitter is camomile. The answer instead names pepper and vinegar, attributes the statements to Alice, and says the Duchess only mentions morals; this contradicts the reference.; evidence in the passages 1.00; agent: 1 search "Duchess pepper makes people sour" [alice] +7

**oz-051** (detail, correctness 0.33): What was Quelala wearing when the Monkeys dropped him into the river? — reference: A rich costume of pink silk and purple velvet.

- en: "Quelala was dressed in a rich costume of pink silk and purple velvet. [oz/en/c15/p035]" — grade 2: The answer states that Quelala wore a rich costume of pink silk and purple velvet, which matches the reference exactly in meaning and detail.; evidence in the passages 1.00; agent: 1 search "Quelala Monkeys dropped into river" [oz] +8
- ru: "В показанных отрывках нет сцены, где обезьяны сбрасывают Келалу в реку, и не сказано, во что он был одет; в «Toomai of the Elephants» упоминается лишь, что у маленького Туомая был на себе «only one rag» [jungle-book/en/c11/p009]." — refused; evidence in the passages 0.00; agent: 1 search "Kelaia thrown into river by monkeys" [jungle-book] +8, 1 search "Kelaia dressed clothes" [jungle-book] +10, 2 search "Kelaia the elephant driver's son" [jungle-book] +8, 2 search "monkeys threw him into the river" [jungle-book] +3, 3 search "Kala Nag river bridge monkeys threw driver" [jungle-book] +9, 3 search "Kelaia silver anklets" [jungle-book] +8, 4 search "Kelaia the driver's son fell into river" [jungle-book] +3, 4 search "Kelaia" [jungle-book] +7, 5 search "monkeys dropped him into the river from the bridge" [jungle-book] +3, 5 search "Kelaia was dressed in a cloth a …
- sv: "Passagerna nämner inte Quelala eller att aporna släppte ner honom i floden, så det finns inget svar på vad han hade på sig." — refused; evidence in the passages 0.00; agent: 1 search "Quelala monkeys dropped into river" [jungle-book] +8, 1 search "Quelala clothes" [jungle-book] +8, 2 search "Quelala" [jungle-book] +9, 2 search "monkeys threw him into the river" [jungle-book] +3, 3 search "Quelala the man who married the monkey king's daughter" [jungle-book] +8, 3 search "monkeys let him down into the river" [jungle-book] +2, 4 search "Quelala wedding present necklace of pearls" [jungle-book] +7, 4 search "monkeys dropped him in the river he was dressed in fine clothes" [jungle-book] +4, 5 search "Quelala the handsomest man in the country" [jungle-book] +7 …

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- en: "The troop-horse, Billy the mule, the baggage-camel and the gun-bullocks each described how they fight: the troop-horse goes in among yelling men with knives, watching Dick's lance and keeping bridle-wise [jungle-book/en/c13/p035, jungle-book/en/c13/p039]; Billy climbs a mountain with a well-balanced saddle and keeps quiet while the guns are put together [jungle-book/en/c13/p044]; the camel sat dow …" — grade 1: The answer covers the troop-horse, the mule climbing mountains, the camels sitting in a square, and the bullocks pulling the guns, matching most of the reference. However, it omits the elephant Two Tails being afraid because he foresees what will happen, instead mentioning him only as a trumpeting c …; evidence in the passages 1.00; agent: 1 search "animals tell how they behave in battle" [jungle-book] +8, 1 search "camp animals battle behavior" [jungle-book] +7, 2 read jungle-book/en/c13/p034 4 +1
- ru: "В лагере о том, как они ведут себя в бою, рассказывали конь-кавалерист (бросается в атаку с Диком, получал удар ножом), Билли-мул (взбирается с батареей в горы и прячется), вьючный верблюд (сто садились в большой квадрат, а люди стреляли через их спины) и быки-пушкари (все двадцать упряжек тянут большое орудие, когда «Два Хвоста» трубит). [jungle-book/en/c13/p043, jungle-book/en/c13/p044, jungle-b …" — grade 1: The answer names the troop-horse, the mule (climbing mountains with the battery), the camels sitting in a square, and the bullocks pulling the big guns, which match the reference. It omits the elephant Two Tails and his fear, and adds some details (e.g., hiding, knife wound) that aren't in the refer …; evidence in the passages 0.33; agent: 1 search "animals talking in camp about how they fight in battle" [jungle-book] +8, 1 search "camp animals tell stories of their fighting" [jungle-book] +2, 2 read jungle-book/en/c13/p040 8 +1
- sv: "I lägret berättade stridshästen (troop-horse) hur den går in bland skrikande män med knivar och håller reda på ryttarens lans [jungle-book/en/c13/p039], Billy-mulan hur man klättrar upp på en bergshäll med välbalanserad sadel och håller sig stilla medan kanonerna sätts ihop [jungle-book/en/c13/p044], och lastkamelerna hur de satt ned i en stor fyrkant medan männen sköt över deras ryggar [jungle-bo …" — grade 1: The answer covers the troop-horse, the mules (climbing), the camels sitting in a square, and the bullocks pulling the big guns, matching most of the reference. However, it omits the elephant Two Tails being afraid because he sees what will happen, and instead gives Two Tails a trumpeting role in the …; evidence in the passages 0.67; agent: 1 search "animals tell how they fight in battle" [jungle-book] +8, 1 search "camp animals describe their way of fighting" [jungle-book] +4, 2 read jungle-book/en/c13/p036 3 +1

**alice-028** (aggregation, correctness 0.67): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- en: "Alice drank from a bottle labelled "DRINK ME" and shrank to ten inches high [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. She ate a small cake marked "EAT ME" [alice/en/c01/p025, alice/en/c01/p027], and later drank from another little bottle in the Rabbit's house, which made her grow so large she filled the room [alice/en/c04/p005, alice/en/c04/p006]. She also ate pieces of the Caterp …" — grade 2: The answer covers all the reference items: the DRINK ME bottle (shrank), the EAT ME cake (grew), the bottle in the Rabbit's house (grew), the pebble-cakes (shrank), and the Caterpillar's mushroom (either way). The phrasing differs but the meaning matches, with no contradictions.; evidence in the passages 1.00; agent: 1 search "Alice grew larger after eating" [alice] +8, 1 search "Alice shrank small after drinking" [alice] +7, 1 search "cake marked eat me" [alice] +1, 1 search "mushroom made Alice grow" [alice] +5
- ru: "В Стране чудес Алиса выпила из бутылочки с надписью «DRINK ME» и уменьшилась до десяти дюймов [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Съев маленький пирожок с надписью «EAT ME», она стала расти [alice/en/c01/p025, alice/en/c01/p027]. Позже она выпила из другой бутылочки и выросла так, что упёрлась головой в потолок [alice/en/c04/p005, alice/en/c04/p006], а от кусочков гриба, кот …" — grade 1: The answer covers the DRINK ME bottle (shrinking), the EAT ME cake (growing), a second bottle that made her grow, and the mushroom pieces changing her height. It omits the pebble cakes that shrink her, so it is only partly complete.; evidence in the passages 1.00; agent: 1 search "Alice eats cake grows taller" [alice] +9, 1 search "drink me bottle shrink" [alice] +9, 1 search "mushroom makes her grow" [alice] +4
- sv: "Alice åt en liten kaka märkt "EAT ME" och drack ur en flaska märkt "DRINK ME", vilket fick henne att krympa [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p021, alice/en/c01/p025]. Hon drack också ur en annan flaska som fick henne att växa sig stor [alice/en/c04/p005, alice/en/c04/p006]. Senare åt hon bitar av en svamp som kunde göra henne både längre och kortare [alice/en/c05/p048, alice/en/ …" — grade 1: The answer covers the DRINK ME bottle (shrink), a bottle that made her grow, the mushroom pieces that could make her taller or shorter, and the EAT ME cake, though it says the EAT ME cake shrank her instead of growing her, which contradicts the reference. It also omits the pebble cakes and the White …; evidence in the passages 1.00; agent: 1 search "Alice grew larger eating cake" [alice] +9, 1 search "drink me bottle Alice shrank" [alice] +4, 1 search "mushroom made Alice grow taller" [alice] +9

**oz-023** (paraphrase, correctness 0.67): What had happened to the Lion's body while he lived in the green city? — reference: He had grown thinner: he said he had lost much flesh there.

- en: "While he stayed in the Emerald City, the Lion had green spectacles locked onto his eyes like everyone else, and when he entered Oz's Throne Room the heat of the Ball of Fire singed his whiskers. Otherwise he was lodged in a pleasant room in the Palace, where he sprang onto the bed and rolled himself up like a cat to sleep. [oz/en/c11/p056, oz/en/c12/p080, oz/en/c12/p017]" — grade 0: The answer discusses green spectacles, singed whiskers, and his comfortable room, but never mentions that the Lion grew thinner or lost flesh, which is the reference answer. The answer is therefore wrong on the key point.; evidence in the passages 0.00; agent: 1 search "Lion lived in the green city Emerald City" [oz] +8, 1 search "Lion body green city what happened" [oz] +3, 2 search "Lion slept in the palace room green" [oz] +5, 2 search "Lion's mane cut or shaved" [oz] +8, 3 search "Lion whiskers singed Ball of Fire" [oz] +6, 3 search "Lion's tail tied with ribbon" [oz] +2, 4 search "Lion's mane singed whiskers burned" [oz] +2, 4 search "Lion slept bed rolled up like a cat purred" [oz] +5, 5 search "Lion's whiskers singed heat Ball of Fire crept back" [oz] +1, 5 search "Lion green spectacles locked on eyes" [oz] +2, 6 search "Lion mane si …
- ru: "Пока Лев жил в Изумрудном городе, он потерял много мяса (похудел): уходя из города, он говорит, что городская жизнь ему совсем не подходит и что с тех пор, как он жил там, он «потерял много flesh» [oz/en/c20/p008]." — grade 2: The answer states that the Lion lost much flesh (weight) while living in the Emerald City, which matches the reference that he had grown thinner and lost much flesh there. The extra details about his leaving remarks do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Lion body in the Emerald City" [oz] +8, 1 search "Lion lived in the green city" [oz] +5, 2 read oz/en/c20/p008 -2 +1
- sv: "Lejonet sade att han hade förlorat mycket hull ("lost much flesh") medan han bodde i staden, eftersom stadslivet inte passade honom [oz/en/c20/p008]." — grade 2: The answer states that the Lion said he had lost much flesh while living in the city, which matches the reference that he had grown thinner and lost much flesh there. The added explanation about city life not suiting him is extra detail that does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Lion lived in the Emerald City body" [oz] +7, 1 search "Lion stuffed with straw body" [oz] +7, 2 read oz/en/c20/p008 0 +0

**oz-031** (aggregation, correctness 0.67): What did the Wizard give the Scarecrow, the Tin Woodman and the Lion? — reference: Brains of bran mixed with pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.

- en: "The Wizard gave the Scarecrow a mixture of bran, pins and needles as "bran-new brains" [oz/en/c17/p010, oz/en/c17/p011]. He gave the Tin Woodman a pretty heart made of silk and stuffed with sawdust [oz/en/c17/p022, oz/en/c17/p025]. He gave the Lion a drink from a square green bottle, which the Lion drank and felt full of courage [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p040]." — grade 1: The answer correctly identifies the Scarecrow's bran, pins and needles brains, the Tin Woodman's silk heart stuffed with sawdust, and the Lion's courage drink. However, it says the Lion's courage came from a drink from a 'square green bottle' rather than the reference's 'green-gold dish', a detail t …; evidence in the passages 1.00; agent: 1 search "Wizard gave Scarecrow brains" [oz] +6, 1 search "Wizard gave Tin Woodman heart" [oz] +6, 1 search "Wizard gave Lion courage" [oz] +7
- ru: "Волшебник дал Страшиле «мозги» из отрубей, смешанных с множеством булавок и иголок, которыми набил ему голову [oz/en/c17/p010, oz/en/c17/p011]. Железному Дровосеку он вставил в грудь красивое сердце из шёлка, набитое опилками [oz/en/c17/p022, oz/en/c17/p025]. Льву он дал выпить содержимое зелёной бутылки, сказав, что это и есть смелость [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]." — grade 2: The answer correctly states the brains of bran mixed with pins and needles for the Scarecrow and the silk heart stuffed with sawdust for the Tin Woodman. For the Lion it says he was given a drink from a green bottle as courage, which matches the reference's courage to drink from a green-gold dish, t …; evidence in the passages 1.00; agent: 1 search "Wizard gave Scarecrow brains" [oz] +6, 1 search "Wizard gave Tin Woodman heart" [oz] +6, 1 search "Wizard gave Lion courage" [oz] +7
- sv: "Trollkarlen gav Fågelskrämman hjärnor av kli och nålar blandat med strå [oz/en/c17/p010, oz/en/c17/p011], Plåtmannen ett hjärta av siden fyllt med sågspån [oz/en/c17/p022, oz/en/c17/p025] och Lejonet en dryck ur en grön flaska som skulle ge honom mod [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]." — grade 1: The answer correctly states brains of bran mixed with pins and needles for the Scarecrow and a silk heart stuffed with sawdust for the Tin Woodman, matching the reference. For the Lion it says a drink from a green bottle giving courage, whereas the reference says a green-gold dish; this is a minor d …; evidence in the passages 1.00; agent: 1 search "Wizard gives Scarecrow Tin Woodman Lion" [oz] +6, 1 search "Scarecrow brains Tin Woodman heart Lion courage" [oz] +4, 2 read oz/en/c17/p001 28 +1, 3 read oz/en/c17/p012 18 +1, 4 read oz/en/c17/p023 6 +1

**oz-042** (multi-hop, correctness 0.67): What became of the shoes of the witch that Dorothy's house fell on? — reference: Her feet dried up in the sun and only the silver shoes were left; the Witch of the North gave them to Dorothy, who wore them on her journey.

- en: "The silver shoes of the Wicked Witch of the East were given to Dorothy, who wore them on her journey [oz/en/c03/p033, oz/en/c03/p034, oz/en/c04/p007]. When she finally used them to fly home to Kansas, they fell off in her flight through the air and were lost forever in the desert, so she arrived in her stocking-feet [oz/en/c24/p036, oz/en/c24/p040]." — grade 1: The answer correctly states the silver shoes were given to Dorothy and worn on her journey, matching the reference. However, it omits that the witch's feet dried up in the sun leaving only the shoes, and it wrongly names the witch as the Wicked Witch of the East (the reference says the Witch of the  …; evidence in the passages 1.00; agent: 1 search "silver shoes witch of the East Dorothy" +7, 2 read oz/en/c24/p033 6 +1, 3 search "silver shoes lost fell off in the air Kansas" +6
- ru: "Когда дом упал на Злую Ведьму Востока, её ноги исчезли, и остались только серебряные башмачки [oz/en/c03/p033]. Волшебница Севера отдала их Дороти, и та стала их носить [oz/en/c03/p034, oz/en/c04/p007]. Позже Дороти узнала, что башмачки могут перенести её куда угодно, и с их помощью вернулась в Канзас [oz/en/c24/p029, oz/en/c24/p036]." — grade 2: The answer correctly states that the witch's feet disappeared leaving only the silver shoes, which the Good Witch of the North gave to Dorothy to wear. It says the feet 'disappeared' rather than 'dried up in the sun', a minor wording difference, and adds an extra detail about returning to Kansas tha …; evidence in the passages 1.00; agent: 1 search "witch's shoes silver shoes Dorothy house fell" [oz] +7, 1 search "Wicked Witch of the East shoes given to Dorothy" [oz] +4
- sv: "Skorna var silverskorna som tillhörde den onda häxan i Öst; häxan torkade bort i solen och skorna gavs till Dorothy, som bar dem på sin färd [oz/en/c03/p033, oz/en/c03/p034]. Glinda berättade att skorna kunde föra henne vart som helst i tre steg, och Dorothy klappade ihop klackarna tre gånger och flög hem till Kansas [oz/en/c24/p029, oz/en/c24/p033, oz/en/c24/p036]. När hon landade var hon i strum …" — grade 1: The answer correctly says the witch dried up in the sun and the silver shoes went to Dorothy, who wore them on her journey, matching the reference. However, it wrongly attributes the shoes to the Witch of the East (the reference says the Witch of the North gave them) and adds a contradicting ending  …; evidence in the passages 1.00; agent: 1 search "silver shoes witch of the East Dorothy" [oz] +7, 2 read oz/en/c24/p033 4 +1, 3 read oz/en/c24/p038 3 +1

**alice-014** (fact, correctness 0.83): Why did the Pigeon take Alice for a serpent? — reference: Alice's neck had grown so long that it curved about among the trees like a serpent's, and she admitted that she had eaten eggs.

- en: "The Pigeon took Alice for a serpent because her neck had stretched out and would bend easily in any direction, so she could curve it down like a serpent [alice/en/c05/p059]. The Pigeon said it had seen many little girls but never one with such a neck, and since Alice admitted she had tasted eggs, it concluded she must be a kind of serpent [alice/en/c05/p072, alice/en/c05/p073, alice/en/c05/p074]." — grade 2: The answer correctly identifies the long, serpent-like neck that could bend in any direction and the admission of eating eggs as the reasons, matching the reference. The extra detail about the Pigeon's remarks about little girls is consistent with the book and does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Pigeon serpent Alice" [alice] +8
- ru: "Голубка приняла Алису за змею, потому что у Алисы была очень длинная, изгибающаяся шея, и Голубка сказала, что никогда не видела девочки с такой шеей. Кроме того, Голубка решила, что Алиса ищет яйца, как змея. [alice/en/c05/p059, alice/en/c05/p072, alice/en/c05/p075]" — grade 1: The answer correctly gives the long, curving neck as the reason Pigeon took Alice for a serpent, matching part of the reference. It omits the reference's detail that Alice admitted to eating eggs, and instead adds a claim that Pigeon thought Alice was searching for eggs like a snake, which is a diff …; evidence in the passages 1.00; agent: 1 search "pigeon takes Alice for a serpent" [alice] +7, 2 read alice/en/c05/p072 1 +0
- sv: "Duvan trodde att Alice var en orm eftersom hennes hals hade blivit lång och böjlig som en orm, och för att hon hade ätit ägg – duvan menade att flickor som äter ägg då är "en sorts orm" [alice/en/c05/p059, alice/en/c05/p072, alice/en/c05/p074]." — grade 2: The answer captures both reasons in the reference: Alice's neck had grown long like a serpent's, and she admitted to eating eggs. The extra remark about girls who eat eggs being 'a sort of serpent' is consistent with the book and does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "dove thinks Alice is a serpent" [alice] +8

**alice-019** (paraphrase, correctness 0.83): Why did the hurrying rabbit fear for his life when he could not find his things? — reference: He had lost the Duchess's fan and gloves and was sure she would have him executed.

- en: "The White Rabbit feared the Duchess would have him executed if he had kept her waiting or lost her things: he muttered "The Duchess! The Duchess! Oh my dear paws! Oh my fur and whiskers! She'll get me executed, as sure as ferrets are ferrets!" as he searched for the fan and white kid gloves [alice/en/c04/p001]. Earlier he had hurried along worrying "won't she be savage if I've kept her waiting!" [ …" — grade 2: The answer correctly identifies the Duchess as the source of the fear and that the rabbit was searching for the fan and gloves, and that he expected execution. It says 'if he had kept her waiting or lost her things', which covers the reference's loss of the fan and gloves; it adds extra quoted conte …; evidence in the passages 1.00; agent: 1 search "rabbit hurrying feared for his life could not find gloves and fan" [alice] +10
- ru: "Кролик боялся, что Герцогиня велит его казнить: он повторял «The Duchess! The Duchess! Oh my dear paws! Oh my fur and whiskers! She'll get me executed, as sure as ferrets are ferrets!», разыскивая оброненные веер и белые перчатки [alice/en/c04/p001]. В другой раз он спешил из страха, что Герцогиня рассердится, если он заставит её ждать [alice/en/c02/p008]." — grade 2: The answer correctly states the rabbit feared the Duchess would have him executed because he was searching for the lost fan and gloves, matching the reference. The extra remark about another occasion does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "White Rabbit frightened for his life could not find his gloves and fan" [alice] +9, 1 search "Rabbit afraid the Queen will kill him missing gloves" [alice] +3
- sv: "Den vita kaninen fruktade för sitt liv eftersom han var rädd att hertiginnan skulle låta avrätta honom om han hade låtit henne vänta eller förlorat hennes saker: han muttrade "The Duchess! The Duchess! Oh my dear paws! Oh my fur and whiskers! She'll get me executed, as sure as ferrets are ferrets!" [alice/en/c04/p001]. Han hade också bråttom eftersom han inte ville göra hertiginnan vred om han höl …" — grade 1: The answer identifies the fear of being executed by the Duchess as the reason, which matches the reference, but it does not clearly state the specific cause that he had lost her fan and gloves; instead it vaguely says he lost 'her things' or kept her waiting, so the key detail is only partly capture …; evidence in the passages 1.00; agent: 1 search "White Rabbit afraid of being late, looking for gloves and fan" [alice] +9, 1 search "Rabbit feared for his life, Duchess will be angry" [alice] +6

**jungle-book-015** (fact, correctness 0.83): What did Mowgli do with Shere Khan's skin? — reference: He spread it on the flat stone of the Council Rock where Akela used to sit and pegged it down with four slivers of bamboo.

- en: "Mowgli skinned Shere Khan himself, hiding the hide and taking the buffaloes home [jungle-book/en/c05/p073, jungle-book/en/c05/p087, jungle-book/en/c05/p088]. He carried it to the Council Rock, spread it out on the flat stone where Akela used to sit, and pegged it down with four slivers of bamboo [jungle-book/en/c05/p103, jungle-book/en/c05/p105, jungle-book/en/c05/p108]. He then danced and leapt o …" — grade 2: The answer correctly states Mowgli spread the skin on the flat stone of the Council Rock where Akela sat and pegged it with four slivers of bamboo, matching the reference. Extra details (dancing, Akela lying on it) do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Mowgli Shere Khan's skin" [jungle-book] +9, 2 read jungle-book/en/c05/p088 3 +1, 2 search "spread the hide on the Council Rock" [jungle-book] +4
- ru: "Маугли снял шкуру с убитого Шерхана, чтобы она хорошо смотрелась на Скале Совета [jungle-book/en/c05/p073]. Он спрятал её, а затем принёс шкуру к пещере Матери Волчицы, сказав, что сдержал слово [jungle-book/en/c05/p088, jungle-book/en/c05/p105]. Позже он разложил полосатую шкуру на Скале Совета, плясал на ней и пел песню перед волками [jungle-book/en/c05/p109]." — grade 1: The answer says Mowgli spread the skin on the Council Rock, which matches the reference's core point. However, it omits the detail of pegging it down with four bamboo slivers and adds extra claims (hiding it, bringing it to the cave, dancing) that aren't in the reference; the central action is corre …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan hide skin" [jungle-book] +9
- sv: "Mowgli flådde Shere Khan själv med sin kniv och tog hans hud som sin egen trofé [jungle-book/en/c05/p073, jungle-book/en/c05/p076, jungle-book/en/c05/p087]. Han bar huden till Council Rock, spände ut den på den platta stenen där Akela brukade sitta och fäste den med bambuspjälkar [jungle-book/en/c05/p105, jungle-book/en/c05/p108]. Sedan dansade han på huden och sjöng sin sång medan vargarna ylade  …" — grade 2: The answer correctly states Mowgli spread the skin on the flat stone of the Council Rock where Akela sat and pegged it with bamboo slivers, matching the reference. The extra details (he skinned it himself, danced on it, sang) are not in the reference but do not contradict it, though the bamboo pegs  …; evidence in the passages 1.00; agent: 1 search "Mowgli Shere Khan skin" [jungle-book] +10, 2 read jungle-book/en/c05/p081 6 +1, 3 search "hide spread on Council Rock Mowgli danced" [jungle-book] +6

### Unanswerable questions that `rag` answered (1 of 27 queries)

- jungle-book-042/sv (How did Akela die?): Akela dog, men han missade sitt byte och var därför kallad den Döda Vargen, och Shere Khan hånade honom som en tandlös dåre som var dömd att dö [jungle-book/en/c01/p118, jungle-book/en/c01/p121]. Han erbjöd sig att dö utan kamp för att rädda manvalpen, och Mowgli förklarade att Akela går fri och att …

### Largest correctness losses of `agent-6` against `rag`

**oz-051** (detail, -0.67): What was Quelala wearing when the Monkeys dropped him into the river?

- ru: "В показанных отрывках нет сцены, где обезьяны сбрасывают Келалу в реку, и не сказано, во что он был одет; в «Toomai of the Elephants» упоминается лишь, что у маленького Туомая был на себе «only one rag» [jungle-book/en/c11/p009]." — refused; evidence in the passages 0.00; agent: 1 search "Kelaia thrown into river by monkeys" [jungle-book] +8, 1 search "Kelaia dressed clothes" [jungle-book] +10, 2 search "Kelaia the elephant driver's son" [jungle-book] +8, 2 search "monkeys threw him into the river" [jungle-book] +3, 3 search "Kala Nag river bridge monkeys threw driver" [jungle-book] +9, 3 search "Kelaia silver anklets" [jungle-book] +8, 4 search "Kelaia the driver's son fell into river" [jungle-book] +3, 4 search "Kelaia" [jungle-book] +7, 5 search "monkeys dropped him into the river from the bridge" [jungle-book] +3, 5 search "Kelaia was dressed in a cloth a …
- sv: "Passagerna nämner inte Quelala eller att aporna släppte ner honom i floden, så det finns inget svar på vad han hade på sig." — refused; evidence in the passages 0.00; agent: 1 search "Quelala monkeys dropped into river" [jungle-book] +8, 1 search "Quelala clothes" [jungle-book] +8, 2 search "Quelala" [jungle-book] +9, 2 search "monkeys threw him into the river" [jungle-book] +3, 3 search "Quelala the man who married the monkey king's daughter" [jungle-book] +8, 3 search "monkeys let him down into the river" [jungle-book] +2, 4 search "Quelala wedding present necklace of pearls" [jungle-book] +7, 4 search "monkeys dropped him in the river he was dressed in fine clothes" [jungle-book] +4, 5 search "Quelala the handsomest man in the country" [jungle-book] +7 …

**alice-019** (paraphrase, -0.17): Why did the hurrying rabbit fear for his life when he could not find his things?

- sv: "Den vita kaninen fruktade för sitt liv eftersom han var rädd att hertiginnan skulle låta avrätta honom om han hade låtit henne vänta eller förlorat hennes saker: han muttrade "The Duchess! The Duchess! Oh my dear paws! Oh my fur and whiskers! She'll get me executed, as sure as ferrets are ferrets!" [alice/en/c04/p001]. Han hade också bråttom eftersom han inte ville göra hertiginnan vred om han höl …" — grade 1: The answer identifies the fear of being executed by the Duchess as the reason, which matches the reference, but it does not clearly state the specific cause that he had lost her fan and gloves; instead it vaguely says he lost 'her things' or kept her waiting, so the key detail is only partly capture …; evidence in the passages 1.00; agent: 1 search "White Rabbit afraid of being late, looking for gloves and fan" [alice] +9, 1 search "Rabbit feared for his life, Duchess will be angry" [alice] +6

**jungle-book-015** (fact, -0.17): What did Mowgli do with Shere Khan's skin?

- ru: "Маугли снял шкуру с убитого Шерхана, чтобы она хорошо смотрелась на Скале Совета [jungle-book/en/c05/p073]. Он спрятал её, а затем принёс шкуру к пещере Матери Волчицы, сказав, что сдержал слово [jungle-book/en/c05/p088, jungle-book/en/c05/p105]. Позже он разложил полосатую шкуру на Скале Совета, плясал на ней и пел песню перед волками [jungle-book/en/c05/p109]." — grade 1: The answer says Mowgli spread the skin on the Council Rock, which matches the reference's core point. However, it omits the detail of pegging it down with four bamboo slivers and adds extra claims (hiding it, bringing it to the cave, dancing) that aren't in the reference; the central action is corre …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan hide skin" [jungle-book] +9

### Largest correctness losses of `routed-book` against `rag`

**oz-030** (paraphrase, -0.67): Which beasts, half bear and half tiger, chased the travellers across the gulf?

- en: "The passages do not mention any beasts that were half bear and half tiger chasing travellers across a gulf." — refused; evidence in the passages 0.00
- sv: "Passagerna nämner inga djur som är hälften björn och hälften tiger, och ingen sådan varelse jagar resenärer över en avgrund. [jungle-book/en/c01/p001, jungle-book/en/c03/p001]" — refused; evidence in the passages 0.00

**oz-041** (multi-hop, -0.33): Why must the Winged Monkeys obey whoever owns the Golden Cap?

- en: "Gayelette spared the Winged Monkeys on the condition that they should ever after do three times the bidding of the owner of the Golden Cap, which had been made as a wedding present for Quelala [oz/en/c15/p037]." — grade 1: The answer correctly states that Gayelette spared the Monkeys on condition they obey the Cap's owner three times, and that the cap was a wedding present for Quelala. It omits the cause of the enmity (the king's grandfather dropping Quelala into a river as a joke), which is a missing part of the refe …; evidence in the passages 1.00
- ru: "Летучие Обезьяны должны трижды исполнять волю владельца Золотой Шапки, потому что принцесса Гейелетта наложила на них это условие: они схватили и сбросили в реку Квелалу, и в наказание обязались вечно служить владельцу Шапки [oz/en/c15/p037]. Шапка была сделана как свадебный подарок Квелале [oz/en/c15/p037]." — grade 1: The answer correctly identifies the obligation to obey the cap owner three times and that the cap was a wedding gift to Quelala from Gayelette. However, it says the Monkeys themselves seized and dropped Quelala into the river, whereas the reference says the king's grandfather did so as a joke, and i …; evidence in the passages 1.00
- sv: "De bevingade aporna måste lyda ägaren av den gyllene mössan därför att prinsessan Gayelette straffade dem efter att de hade kastat Quelala i floden, och sedan skonade dem på villkoret att de för alltid skulle utföra ägarens befallningar tre gånger [oz/en/c15/p037]. Mössan hade gjorts som bröllopsgåva till Quelala [oz/en/c15/p037]." — grade 1: The answer captures the core: Gayelette spared the Monkeys on condition they obey the cap owner, after they threw Quelala into the river, and the cap was a wedding gift. It omits that the Monkey king's grandfather did it as a joke, and says 'för alltid' instead of the reference's three times, which  …; evidence in the passages 1.00

**oz-046** (detail, -0.33): How many times can the owner of the Golden Cap call the Winged Monkeys?

- sv: "Passagerna nämner ingen gyllene mössa och inga bevingade apor, så frågan kan inte besvaras utifrån dem." — refused; evidence in the passages 0.00

**oz-051** (detail, -0.33): What was Quelala wearing when the Monkeys dropped him into the river?

- ru: "В приведённых отрывках нет персонажа по имени Келала и нет сцены, где обезьяны сбрасывают его в реку. Упоминается только, что Мовгли был пленён Бандар-логом и унесён по деревьям в Холодные Логова [jungle-book/en/c03/p044]." — refused; evidence in the passages 0.00

**jungle-book-011** (fact, -0.17): How did Nag finally die in the bathroom?

- sv: "Ja, Rikki-tikki höll fast Nag vid huvudet i badrummet tills den stora mannen sköt honom med hagelbössan [jungle-book/en/c09/p063]. Rikki-tikki höll kvar med slutna ögon och trodde att han var död, men huvudet rörde sig inte [jungle-book/en/c09/p064]." — grade 1: The answer states Rikki-tikki held Nag by the head in the bathroom until the big man shot him with a shotgun, which matches the reference's core. It omits the detail that the man was woken by the noise and fired both barrels behind the hood, and the added line about Rikki-tikki's eyes is extra but n …; evidence in the passages 1.00

## Conclusion

Test split, all 89 questions (80 answerable, 9 unanswerable) × en/ru/sv, judge `claude-haiku`. The run was warm: `rag`
and most `routed-book` answers and verdicts were cache hits from EXP-10, `agent-6` replayed EXP-12 for 54 questions and
ran the other 35 (so the latency columns show cache reads; cold latency is in the EXP-10 and EXP-12 reports).

- **`agent-6` is the best answer method over all types**: correctness +0.03 [0.00, +0.06] (0.95 vs 0.92), citation
  recall +0.04 [0.00, +0.08]; the gain is on `aggregation` (0.82 → 0.90), `multi-hop` (0.87 → 0.94) and `paraphrase`
  (0.85 → 0.90); `fact` is at the ceiling, `detail` 0.94 → 0.91 and refused unanswerable 0.96 → 0.93 (the agent answers
  `oz-052` in en and sv, RAG answers `jungle-book-042` in sv; inside the CI). On unanswerable questions the agent searches hardest (3.3 rounds, 5 searches) before it
  refuses. Hypothesis H7 met (+0.03, gain on aggregation and multi-hop, refusal not worse beyond the CI).
- **`routed-book` keeps only part of the long-context gain**: +0.01 [−0.02, +0.05] over RAG, where `book` with the
  golden book had +0.04 [+0.01, +0.06] in EXP-10. The router names the right book for 259 of 267 queries (97%) and
  "all" for 4 (answered correctly from all books); the 4 queries it sends to a wrong book all fail, and they alone
  explain the difference (every other answer is the EXP-10 answer). The misrouted questions are Oz questions whose
  words sound like *The Jungle Book*: the Kalidahs ("half bear and half tiger"), the Winged Monkeys (sv, ru). The
  answer model then says the passages do not mention it: wrong, but not invented. H6 refuted: a 3% routing error
  costs half the gain, because a wrong book loses the evidence for good.
- Cost at the configured prices: answer-model USD per 100 queries `rag` 0.014, `agent-6` 0.043 (plus ~2.1 reranked
  searches per query), `routed-book` 0.23 at the full input price, 0.071 with the provider cache as it was hit (98%).
- **Decision**: no default changes. RAG stays the default (cheapest, no routing risk, works for any corpus size); the
  agent is the recommended mode for list, comparison and multi-part questions; long context needs a safe book choice
  (route to all books when unsure, or let the user pick the document).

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

`routed-book`:

```json
{
  "name": "routed-book",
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
    "books": {
      "filter": "router",
      "profile": "deepseek-flash",
      "prompt": "book-router.v1"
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
    "scope": "routed-book"
  }
}
```

