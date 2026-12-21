# EXP-12 — agent-test

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `9971d88+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 54 questions (54 answerable, 0 unanswerable), 162 queries in en, ru, sv; types aggregation, multi-hop, fact |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `rag` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | cold: retrieval and answer calls were made for every query (`--cold`), 6 at a time |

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
| `rag` | 0.92 [0.88, 0.96] | 0.85 [0.76, 0.92] | 0.98 [0.96, 0.99] | **0.98 [0.96, 1.00]** | 0.83 [0.75, 0.89] | — | **0.00 [0.00, 0.00]** | **0.99 [0.97, 1.00]** | 0.75 [0.64, 0.85] | 0.88 [0.81, 0.94] | 0.80 [0.69, 0.89] |
| `multi-query` | 0.91 [0.87, 0.95] | 0.83 [0.75, 0.91] | **0.99 [0.98, 1.00]** | **0.98 [0.96, 0.99]** | 0.84 [0.78, 0.90] | — | **0.00 [0.00, 0.00]** | **0.99 [0.97, 1.00]** | 0.74 [0.63, 0.83] | 0.90 [0.84, 0.95] | 0.81 [0.71, 0.90] |
| `agent-3` | 0.93 [0.89, 0.97] | 0.87 [0.79, 0.94] | **0.99 [0.99, 1.00]** | 0.97 [0.96, 0.99] | 0.87 [0.80, 0.92] | — | 0.01 [0.00, 0.02] | **0.99 [0.97, 1.00]** | **0.86 [0.77, 0.93]** | **0.95 [0.91, 0.99]** | 0.91 [0.84, 0.98] |
| `agent-6` | **0.96 [0.93, 0.99]** | **0.93 [0.86, 0.98]** | 0.98 [0.97, 0.99] | 0.96 [0.94, 0.98] | **0.88 [0.83, 0.94]** | — | **0.00 [0.00, 0.00]** | 0.98 [0.96, 1.00] | 0.85 [0.78, 0.91] | **0.95 [0.92, 0.99]** | **0.92 [0.85, 0.98]** |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side; for an agent all passages its tools showed), `context-full` all evidence spans in the passages. Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `rag` | 0 | 0 | 0 | 0 | 0 | 7.5 / 1,838 | 2,393 / 127 | 1132 / 2187 ms | 2541 / 4503 ms | 0.0150 | 0.0139 (17%) |
| `multi-query` | 0 | 0 | 0 | 0 | 0 | 7.5 / 1,834 | 2,382 / 131 | 1077 / 2065 ms | 3794 / 5059 ms | 0.0151 | 0.0139 (21%) |
| `agent-3` | 0 | 1 | 0 | 0 | 0 | 11.6 / 2,838 | 6,192 / 262 | 2282 / 4785 ms | 3576 / 8019 ms | 0.0354 | 0.0288 (41%) |
| `agent-6` | 0 | 0 | 0 | 0 | 0 | 11.5 / 2,828 | 6,480 / 265 | 2241 / 4806 ms | 3694 / 7417 ms | 0.0366 | 0.0286 (48%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `rag` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,092 | 930 | 2,751 | 0 | 0.000413 USD |
| `rag` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 325 | 0 | 1,179,333 | 30,858 | 0.0558 USD |
| `rag` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 324 | 47 | 627,296 | 44,507 | 0.084983 USD |
| `multi-query` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,902 | 930 | 11,174 | 0 | 0.001676 USD |
| `multi-query` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 493 | 0 | 1,254,642 | 42,801 | 0.063749 USD |
| `multi-query` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 324 | 46 | 645,538 | 47,138 | 0.088123 USD |
| `agent-3` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,216 | 930 | 2,041 | 0 | 0.000306 USD |
| `agent-3` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 645 | 0 | 2,423,915 | 60,259 | 0.106028 USD |
| `agent-3` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 322 | 10 | 915,166 | 55,774 | 0.119404 USD |
| `agent-6` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,207 | 930 | 1,923 | 0 | 0.000288 USD |
| `agent-6` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 653 | 0 | 2,460,575 | 60,063 | 0.104649 USD |
| `agent-6` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 324 | 13 | 917,820 | 55,914 | 0.119739 USD |

## Paired comparison with `rag`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `multi-query` | -0.01 [-0.04, +0.02] | +0.01 [0.00, +0.02] | +0.01 [-0.03, +0.05] | — | 0.00 [0.00, 0.00] |
| `agent-3` | +0.01 [-0.03, +0.05] | +0.01 [0.00, +0.03] | +0.04 [-0.02, +0.10] | — | +0.01 [0.00, +0.02] |
| `agent-6` | +0.04 [+0.02, +0.07] | 0.00 [-0.02, +0.02] | +0.06 [0.00, +0.11] | — | 0.00 [0.00, 0.00] |

## Per language

| Run | en correctness | en faithfulness | en language | en names | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `rag` | 0.94 | 0.99 | 1.00 | 0.71 | 0.91 | 0.95 | 1.00 | 0.80 | 0.92 | 0.99 | 0.96 | 0.71 |
| `multi-query` | 0.93 | 1.00 | 1.00 | 0.74 | 0.93 | 0.98 | 1.00 | 0.77 | 0.89 | 0.99 | 0.96 | 0.70 |
| `agent-3` | 0.94 | 1.00 | 1.00 | 0.81 | 0.94 | 0.99 | 0.98 | 0.89 | 0.92 | 0.99 | 0.98 | 0.87 |
| `agent-6` | 0.98 | 0.98 | 1.00 | 0.82 | 0.95 | 0.97 | 1.00 | 0.91 | 0.95 | 0.99 | 0.94 | 0.82 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (32) | aggregation (13) | multi-hop (9) |
|---|---:|---:|---:|
| `rag` | 0.98 | 0.82 | 0.87 |
| `multi-query` | 0.97 | 0.82 | 0.85 |
| `agent-3` | 0.97 | 0.88 | 0.87 |
| `agent-6` | 0.99 | 0.90 | 0.96 |

Evidence in the passages per answerable type: `context-full` (every evidence span) / `context-recall`.

| Run | fact | aggregation | multi-hop |
|---|---:|---:|---:|
| `rag` | 0.96 / 0.96 | 0.46 / 0.70 | 0.70 / 0.83 |
| `multi-query` | 0.95 / 0.95 | 0.54 / 0.81 | 0.70 / 0.85 |
| `agent-3` | 0.97 / 0.97 | 0.87 / 0.96 | 0.78 / 0.89 |
| `agent-6` | 0.99 / 0.99 | 0.85 / 0.91 | 0.78 / 0.89 |

## Agent

| Run | Rounds per query (mean / max) | Searches | Reads | Tool errors | Stopped by the limit | Model calls | Context tokens (median / p95) | Model tokens in / out per query | Model time (median / p95) | Tool time (median / p95) |
|---|---|---:|---:|---:|---:|---:|---|---|---|---|
| `agent-3` | 1.15 / 3 | 1.77 | 0.09 | 0 | 5 (3%) | 2.15 | 2,614 / 5,251 | 6,192 / 262 | 2282 / 4785 ms | 1291 / 2544 ms |
| `agent-6` | 1.22 / 4 | 1.71 | 0.19 | 0 | 0 (0%) | 2.22 | 2,700 / 4,896 | 6,480 / 265 | 2241 / 4806 ms | 1361 / 2964 ms |

Per value a mean over queries. Rounds: model calls that asked for tools (several calls in one round run at the same time). Searches run the configuration's retrieval pipeline (embedding and reranker calls are in the usage table). Model calls: the rounds and the answer call(s).

Rounds / searches / reads per query by type:

| Run | fact | aggregation | multi-hop |
|---|---:|---:|---:|
| `agent-3` | 1.1 / 1.6 / 0.0 | 1.3 / 2.1 / 0.2 | 1.1 / 1.8 / 0.1 |
| `agent-6` | 1.1 / 1.5 / 0.1 | 1.4 / 2.1 / 0.3 | 1.3 / 1.9 / 0.3 |

## Failures

### Worst answerable questions of `rag`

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

**oz-045** (multi-hop, correctness 0.50): Whose life did the Tin Woodman save on the way, and how did she repay the travellers? — reference: The Queen of the Field Mice; her mice pulled the sleeping Lion out of the poppy field.

- en: "The Tin Woodman saved the life of the Queen of the Field Mice by killing the Wildcat [oz/en/c10/p012]. She told her mice to serve and obey him, and later asked what the mice could do to repay him for saving her life [oz/en/c10/p012, oz/en/c10/p018]." — grade 1: The answer correctly identifies the Queen of the Field Mice as the one saved by the Tin Woodman, but it does not state that her mice pulled the sleeping Lion out of the poppy field, which is the core of how she repaid the travellers. It instead describes the mice serving and obeying him, which is no …; evidence in the passages 0.00
- ru: "Железный Дровосек спас жизнь Королевы Полевых Мышей, отрубив голову Дикой Кошке [oz/en/c10/p003, oz/en/c10/p012]. В благодарность Королева велела всем мышам служить ему и повиноваться, а мыши спросили, чем они могут отплатить за спасение её жизни [oz/en/c10/p012, oz/en/c10/p018]." — grade 1: The answer correctly identifies the Queen of the Field Mice as the one saved and that she repaid them with service from the mice, but it wrongly says the Tin Woodman saved her by killing a Wildcat, which is not in the reference, and it omits that the mice pulled the sleeping Lion out of the poppy fi …; evidence in the passages 0.50
- sv: "Plåtmannen räddade livet på fältmusens drottning genom att hugga huvudet av vildkatten [oz/en/c10/p003, oz/en/c10/p012]. Hon tackade honom och sade att han hade gjort en stor och modig gärning, och befallde sina möss att tjäna honom och lyda hans minsta vink [oz/en/c10/p005, oz/en/c10/p009, oz/en/c10/p012]." — grade 1: The answer correctly identifies the Queen of the Field Mice as the one saved, but wrongly says the Tin Woodman saved her by beheading a wildcat, whereas the reference says her mice pulled the sleeping Lion out of the poppy field. The rescue event and who was rescued are misstated, so the answer cont …; evidence in the passages 0.50

**jungle-book-013** (fact, correctness 0.67): Where did the great review take place, and whom was the Viceroy receiving there? — reference: At Rawal Pindi; the Viceroy of India was receiving a visit from the Amir of Afghanistan.

- en: "The review took place at a place called Rawal Pindi, where thirty thousand men and thousands of animals were gathered [jungle-book/en/c13/p002]. There the Viceroy of India was receiving a visit from the Amir of Afghanistan [jungle-book/en/c13/p002]." — grade 2: The answer correctly identifies Rawal Pindi as the location and the Amir of Afghanistan as the visitor received by the Viceroy of India, matching the reference. The extra detail about thirty thousand men and animals does not contradict the reference.; evidence in the passages 1.00
- ru: "Великий парад проходил на равнине, где войска выстроились в линию и двинулись к вице-королю и эмиру Афганистана [jungle-book/en/c13/p140, jungle-book/en/c13/p141]. Вице-король принимал эмира Афганистана, который сидел рядом с ним [jungle-book/en/c13/p140]." — grade 1: The answer correctly identifies that the Viceroy received the Amir of Afghanistan, but it omits the location, Rawal Pindi, stating only 'на равнине' (on a plain) instead of naming the place.; evidence in the passages 0.00
- sv: "Paraden hölls på en stor slätt där trupperna spred ut sig i en linje [jungle-book/en/c13/p141]. Vicekungen tog emot emiren av Afghanistan [jungle-book/en/c13/p140]." — grade 1: The answer correctly identifies the Amir of Afghanistan as the person the Viceroy received, but omits the location Rawal Pindi and instead gives a vague description of a plain, so the location part of the question is missing.; evidence in the passages 0.00

**jungle-book-028** (aggregation, correctness 0.67): Whom did Kotick ask for a safe island before he found one? — reference: A sea lion at Sea Lion's Neck, the walrus Sea Vitch, and at last the Sea Cows, whom he followed.

- en: "Kotick asked Sea Vitch the walrus, who told him to go and ask Sea Cow [jungle-book/en/c07/p058, jungle-book/en/c07/p062]. Earlier he had also spoken with the Sea Lion, who said seals would always be driven unless they found an island where no men ever come [jungle-book/en/c07/p050]." — grade 1: The answer names the walrus Sea Vitch and mentions the Sea Lion (at Sea Lion's Neck context), matching most of the reference's people asked. It omits the final Sea Cows being followed as the one who actually led him to the island, though it mentions Sea Cow as the one Sea Vitch sent him to; this is  …; evidence in the passages 0.67
- ru: "Котик спрашивал у морского льва, который посоветовал ему обратиться к Моржу Си Вичу на Острове Моржей [jungle-book/en/c07/p052]. Си Вич сначала велел ему убираться, но после того, как Котик обозвал его «пожирателем ракушек», сказал идти к Морской Корове [jungle-book/en/c07/p059, jungle-book/en/c07/p062]. Также он расспрашивал старого альбатроса, который советовал Кергелен, и старого тюленя из Зате …" — grade 2: The answer correctly names the sea lion, the walrus Sea Vitch, and the Sea Cows as sources Kotik consulted, matching the reference. It adds an albatross and an old seal, which are extra details not contradicting the reference, though it does not explicitly state he followed the Sea Cows to the islan …; evidence in the passages 0.67
- sv: "Kotick frågade sjölejonet om det fanns en sådan ö [jungle-book/en/c07/p051], och senare frågade han Sea Vitch om det fanns någon plats för sälar där människor aldrig kommer [jungle-book/en/c07/p058]. Sea Vitch svarade att han skulle gå och fråga Sea Cow [jungle-book/en/c07/p062]." — grade 1: The answer names the sea lion and Sea Vitch (the walrus) correctly, and mentions the Sea Cow, but omits Sea Lion's Neck and implies Kotick asked the Sea Cows directly only through Sea Vitch; it captures most of the reference without contradicting it, so it is partly correct.; evidence in the passages 0.67

**oz-032** (aggregation, correctness 0.67): What did the Wicked Witch of the West send against the travellers, one after another? — reference: A pack of wolves, a flock of crows, a swarm of black bees, her Winkie slaves with spears, and finally the Winged Monkeys.

- en: "First she sent a pack of great wolves to tear them to pieces, then a flock of wild crows to peck out their eyes, then a swarm of black bees to sting them to death, and finally the Winged Monkeys, called with her Golden Cap, to destroy them all except the Lion. [oz/en/c13/p012, oz/en/c13/p013, oz/en/c13/p023, oz/en/c13/p024, oz/en/c13/p031, oz/en/c13/p032, oz/en/c13/p039, oz/en/c13/p048]" — grade 1: The answer lists wolves, crows, black bees, and the Winged Monkeys, matching the reference's sequence, and adds the Winkie slaves omission only partially: it omits the Winkie slaves with spears, which the reference includes.; evidence in the passages 0.80
- ru: "Злая Волшебница сначала послала на путников стаю больших волков [oz/en/c13/p012, oz/en/c13/p013], затем стаю диких ворон [oz/en/c13/p023, oz/en/c13/p024], потом рой чёрных пчёл [oz/en/c13/p031, oz/en/c13/p032], а после — дюжину своих рабов-Винки с острыми копьями [oz/en/c13/p036]. Наконец она надела Золотую Шапку и вызвала Крылатых Обезьян [oz/en/c13/p040, oz/en/c13/p046, oz/en/c13/p048]." — grade 2: The answer lists wolves, crows, black bees, Winkie slaves with spears, and finally the Winged Monkeys in the correct order, matching the reference fully.; evidence in the passages 1.00
- sv: "Den onda häxan skickade först en flock stora vargar, sedan en flock vilda kråkor och därefter ett svart bisvärm [oz/en/c13/p012, oz/en/c13/p023, oz/en/c13/p031]. Efter det sände hon en dussin av sina slavar, vinkierna, med spjut [oz/en/c13/p036]." — grade 1: The answer correctly lists wolves, crows, black bees, and the Winkie slaves with spears, matching the reference's sequence. It omits the final Winged Monkeys, so it is only partly complete.; evidence in the passages 1.00

**oz-042** (multi-hop, correctness 0.67): What became of the shoes of the witch that Dorothy's house fell on? — reference: Her feet dried up in the sun and only the silver shoes were left; the Witch of the North gave them to Dorothy, who wore them on her journey.

- en: "The dead Witch's feet disappeared, leaving only the silver shoes, which the Witch of the North gave to Dorothy to wear [oz/en/c03/p033, oz/en/c03/p034]. Dorothy later tried them on and they fitted her perfectly [oz/en/c04/p005, oz/en/c04/p007]. In the end, the Silver Shoes fell off during her flight through the air and were lost forever in the desert [oz/en/c24/p040]." — grade 2: The answer correctly states the feet disappeared leaving only the silver shoes, which were given to Dorothy by the Witch of the North, matching the reference. The extra claim that the shoes were later lost in the desert is not in the reference and is not a contradiction of the core answer, so it is  …; evidence in the passages 1.00
- ru: "Ноги мёртвой ведьмы исчезли полностью, и остались только серебряные башмачки [oz/en/c03/p033]. Волшебница Северного сказала, что ведьма так состарилась, что быстро высохла на солнце, а серебряные башмачки теперь принадлежат Дороти, и отдала их ей [oz/en/c03/p034]." — grade 2: The answer correctly states that only the silver shoes remained after the witch's body dried up in the sun, and that the Witch of the North gave them to Dorothy. It says the feet 'disappeared completely' rather than 'dried up', which is a minor wording difference, but the essential content matches t …; evidence in the passages 1.00
- sv: "Skorna togs av Dorothys hus från den döda häxan och gavs till Dorothy, som bar dem [oz/en/c03/p033, oz/en/c03/p034]. Senare stal den onda häxan i väst en av skorna, men efter att häxan smält tog Dorothy tillbaka den [oz/en/c13/p070, oz/en/c13/p083]. Till slut föll båda skorna av under Dorothys färd genom luften och förlorades för alltid i öknen [oz/en/c24/p040]." — grade 0: The answer says the shoes were taken from the dead witch and given to Dorothy, which matches the reference, but it wrongly claims the shoes were lost forever in the desert and adds a theft and recovery story not in the reference. The reference says Dorothy wore them on her journey, while the answer' …; evidence in the passages 1.00

**alice-003** (fact, correctness 0.83): What happened to Bill the Lizard when he climbed down the chimney of the White Rabbit's house? — reference: Alice gave him a sharp kick and he flew up out of the chimney like a sky-rocket.

- en: "Alice waited until she heard Bill scratching in the chimney, said "This is Bill," and gave one sharp kick [alice/en/c04/p026]. Afterwards Bill was heard in a feeble, squeaking voice saying something came at him like a Jack-in-the-box and up he went like a sky-rocket [alice/en/c04/p028]. Later the poor little Lizard, Bill, was seen outside being held up by two guinea-pigs who were giving it somethi …" — grade 2: The answer correctly states Alice gave Bill one sharp kick and he went up like a sky-rocket, matching the reference. The extra details about the guinea-pigs and bottle do not contradict the reference.; evidence in the passages 1.00
- ru: "Алиса ждала, пока услышит, как маленькое животное скребётся в дымоходе над ней, сказала себе «Это Билл» и дала ему один резкий пинок [alice/en/c04/p026]. Позже Билл, «бедный маленький Ящер», стоял в середине толпы, его поддерживали две морские свинки и давали ему что-то из бутылки [alice/en/c04/p034]." — grade 1: The answer correctly states that Alice gave Bill a sharp kick when he was in the chimney, matching the core of the reference. It omits that he then flew up out of the chimney like a sky-rocket, which is a missing part of the reference.; evidence in the passages 1.00
- sv: "Alice sparkade till Bill när han klättrade ner genom skorstenen, och han flög upp som en raket [alice/en/c04/p026, alice/en/c04/p028]. De andra ropade "There goes Bill!" och frågade vad som hänt honom [alice/en/c04/p027]. Senare hölls den lilla ödlan Bill upp av två marsvin som gav honom något ur en flaska [alice/en/c04/p034]." — grade 2: The answer correctly states that Alice kicked Bill and he flew up like a rocket, matching the reference. The extra details about the other animals and the guinea pigs do not contradict the reference.; evidence in the passages 1.00

**alice-014** (fact, correctness 0.83): Why did the Pigeon take Alice for a serpent? — reference: Alice's neck had grown so long that it curved about among the trees like a serpent's, and she admitted that she had eaten eggs.

- en: "The Pigeon took Alice for a serpent because of her long neck, which could bend easily in any direction like a serpent's, and because it believed she was after its eggs. [alice/en/c05/p059, alice/en/c05/p072, alice/en/c05/p075]" — grade 2: The answer captures both elements of the reference: Alice's long neck bending like a serpent's and the Pigeon's belief she was after its eggs. The admission of having eaten eggs is slightly reframed as the Pigeon's belief, but the core meaning matches.; evidence in the passages 1.00
- ru: "Голубка приняла Алису за змею, потому что у Алисы была очень длинная шея, которую та могла легко изгибать, как змея [alice/en/c05/p059, alice/en/c05/p072]. Кроме того, Голубка считала, что Алиса ищет яйца, как это делают змеи [alice/en/c05/p075]." — grade 1: The answer correctly gives the main reason: Alice's very long neck curving like a serpent's. It omits the reference's second element, that Alice admitted to having eaten eggs; instead it adds that the Pigeon thought she was hunting eggs, which is a different framing and partly close but not the admi …; evidence in the passages 1.00
- sv: "Duvan trodde att Alice var en orm eftersom Alice hade en lång hals och kunde böja den som en orm [alice/en/c05/p059, alice/en/c05/p072]. Duvan menade också att Alice letade efter ägg, och att flickor som äter ägg är en sorts orm [alice/en/c05/p074, alice/en/c05/p075]." — grade 2: The answer captures the long neck curving like a serpent, which matches the reference. It also covers the egg-eating point, though it frames it as Alice searching for eggs rather than her admitting she had eaten eggs; this is a minor deviation but the core reasons are present.; evidence in the passages 1.00

### Worst answerable questions of `agent-3`

**alice-028** (aggregation, correctness 0.50): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- en: "Alice drank from a bottle labelled "DRINK ME" and shrank to ten inches high [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. She ate a small cake marked "EAT ME" [alice/en/c01/p025, alice/en/c01/p027], and later ate little cakes (the pebbles turned into cakes) that made her shrink [alice/en/c04/p033, alice/en/c04/p034]. She also nibbled the Caterpillar's mushroom, one side making her gro …" — grade 1: The answer covers the DRINK ME bottle (shrink), the EAT ME cake (grow), the pebble cakes (shrink), and the Caterpillar's mushroom (either way), matching most of the reference. It omits the bottle in the White Rabbit's house that made her grow, so it is missing one item.; evidence in the passages 1.00; agent: 1 search "Alice grew larger after eating cake" [alice] +9, 1 search "drink me bottle shrink" [alice] +5, 1 search "mushroom made her grow taller" [alice] +6
- ru: "Алиса выпила из бутылки с надписью «DRINK ME» и уменьшилась до десяти дюймов [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Съев маленький пирожок с надписью «EAT ME», она не изменилась в размере [alice/en/c01/p025, alice/en/c01/p026], а позже съеденный пирожок (из камешков) заставил её уменьшаться [alice/en/c04/p033, alice/en/c04/p034]. Выпив из другой бутылки в комнате, она стала рас …" — grade 1: The answer correctly covers the DRINK ME bottle (shrink), the pebble cakes (shrink), a bottle in the rabbit's house (grow), and the mushroom pieces (either way). However, it wrongly says the EAT ME cake did not change her size, whereas the reference says it made her grow.; evidence in the passages 1.00; agent: 1 search "Alice eats cake grows taller" [alice] +9, 1 search "drink me bottle shrink" [alice] +8, 1 search "mushroom makes her grow" [alice] +4
- sv: "Alice åt en liten kaka märkt "EAT ME" och drack ur en flaska märkt "DRINK ME", vilket gjorde att hon växte och blev stor [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p025]. Hon drack också ur en annan liten flaska i kaninens hus, vilket gjorde att hon växte så mycket att hon inte kunde komma ut [alice/en/c04/p005, alice/en/c04/p006]. Hon åt också små kakor som blev till av stenarna och som  …" — grade 1: The answer covers the EAT ME cake and DRINK ME bottle, the bottle in the White Rabbit's house, the pebble cakes, and the mushroom pieces, matching the reference. However, it says the DRINK ME bottle made her grow, while the reference says it shrank, a contradiction; the EAT ME cake growing and pebbl …; evidence in the passages 1.00; agent: 1 search "Alice grew taller after eating or drinking" [alice] +9, 1 search "drink me bottle cake shrink grow" [alice] +4

**jungle-book-015** (fact, correctness 0.50): What did Mowgli do with Shere Khan's skin? — reference: He spread it on the flat stone of the Council Rock where Akela used to sit and pegged it down with four slivers of bamboo.

- en: "Mowgli skinned Shere Khan himself, intending the hide to look well on the Council Rock, and hid it before driving the buffaloes home [jungle-book/en/c05/p073, jungle-book/en/c05/p087, jungle-book/en/c05/p088]. After the villagers cast him out, he carried the hide to Mother Wolf's cave, saying he came with the hide of Shere Khan to keep his word [jungle-book/en/c05/p103, jungle-book/en/c05/p105]. I …" — grade 1: The answer says Mowgli skinned Shere Khan and intended the hide for the Council Rock, but it does not state that he spread it on the flat stone where Akela sat or pegged it down with bamboo slivers. It instead adds other details (carrying it to Mother Wolf's cave, dancing on it) that are not in the  …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan's skin" [jungle-book] +9, 2 read jungle-book/en/c05/p088 6 +1
- ru: "Маугли освежевал Шерхана и снял с него шкуру, чтобы она украшала Скалу Совета [jungle-book/en/c05/p073, jungle-book/en/c05/p087]. Он спрятал шкуру, а затем принёс её к пещере Матери Волчицы со словами, что сдержал слово [jungle-book/en/c05/p088, jungle-book/en/c05/p105]. Позже он положил шкуру на Скалу Совета, плясал на ней и пел песню, спрашивая волков, сдержал ли он слово [jungle-book/en/c05/p10 …" — grade 1: The answer says Mowgli skinned Shere Khan and laid the hide on the Council Rock, which matches the reference's core point. However, it omits the detail about pegging it with bamboo slivers and adds a dancing/song episode and a hiding detail not in the reference; the central action (placing it on the …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan's hide skin" [jungle-book] +9
- sv: "Mowgli flådde Shere Khan själv och bar hem skinnet till Mother Wolfs håla som bevis på att han hållit sitt ord [jungle-book/en/c05/p074, jungle-book/en/c05/p105]. Han spred ut skinnet på Council Rock, fäste det med fyra bambuspån och dansade och sjöng på det medan Akela låg på det [jungle-book/en/c05/p108, jungle-book/en/c05/p109]." — grade 1: The answer correctly says Mowgli spread the skin on the Council Rock and pegged it with four bamboo slivers, matching the reference. However, it adds wrong details: that he carried the skin home to Mother Wolf's cave and that he danced and sang on it while Akela lay on it (in the book Akela was not  …; evidence in the passages 1.00; agent: 1 search "Mowgli Shere Khan skin" [jungle-book] +10, 2 read jungle-book/en/c05/p080 6 +1, 3 search "hide spread on Council Rock Mowgli danced" [jungle-book] +6 (step limit)

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- en: "The troop-horse told how he charges among yelling men with knives beside Dick Cunliffe [jungle-book/en/c13/p039]. Billy the mule described climbing a mountain with a well-balanced saddle and keeping quiet while the guns are put together [jungle-book/en/c13/p044]. The baggage-camel said his kind sat down in a big square while the men fired over their backs [jungle-book/en/c13/p052, jungle-book/en/c …" — grade 1: The answer covers the troop-horse, the mules climbing mountains, the camels sitting in a square, and the bullocks pulling the guns across the plain, which match the reference. It omits the elephant Two Tails being afraid because he can see what will happen, and it does not mention the mules' climbin …; evidence in the passages 1.00; agent: 1 search "animals tell how they behave in battle" [jungle-book] +8, 1 search "council rock animals speak of fighting" [jungle-book] +7
- ru: "In "Her Majesty's Servants" the troop-horse tells how he charges with Dick and lets his master fire across him [jungle-book/en/c13/p043, jungle-book/en/c13/p055], the baggage-camel says the proper way is to sit down in a big square while the men fire over their backs [jungle-book/en/c13/p052, jungle-book/en/c13/p054], the gun bullocks say there is only one way — to put all twenty yoke to the big g …" — grade 1: The answer covers the troop-horse, camels sitting in a square, bullocks pulling the big guns, and the mule (Billy) climbing, matching most of the reference. It omits the elephant Two Tails being afraid because he can see what will happen, so the answer is missing a part of the reference.; evidence in the passages 0.67; agent: 1 search "animals in camp telling how they fight in battle" [jungle-book] +8, 1 search "camp animals boasting about fighting" [jungle-book] +6, 2 read jungle-book/en/c13/p040 8 +1
- sv: "I lägret berättade mulåsnan Billy, stridshästen, kamelen och skjutoxarna (gun-bullocks) hur de beter sig i strid: Billy beskriver att klättra upp på en bergshylla och hålla sig stilla medan kanonerna sätts ihop [jungle-book/en/c13/p044], stridshästen rider in bland män med knivar med Dick Cunliffe på ryggen [jungle-book/en/c13/p039], kamelen sätter sig ned i en stor fyrkant medan männen skjuter öv …" — grade 1: The answer covers the mule (Billy), troop-horse, camels sitting in a square, and gun-bullocks pulling the big gun, which match the reference. It omits the elephant Two Tails being afraid, and adds some details (like the mule climbing and the horse carrying Dick Cunliffe) that are roughly consistent. …; evidence in the passages 1.00; agent: 1 search "animals in camp tell how they fight in battle" [jungle-book] +7, 1 search "council rock animals speak of their fighting" [jungle-book] +5, 2 read jungle-book/en/c13/p030 8 +1

**oz-031** (aggregation, correctness 0.50): What did the Wizard give the Scarecrow, the Tin Woodman and the Lion? — reference: Brains of bran mixed with pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.

- en: "The Wizard gave the Scarecrow a mixture of bran, pins and needles as "bran-new brains" [oz/en/c17/p010, oz/en/c17/p011]. He gave the Tin Woodman a pretty heart made of silk and stuffed with sawdust [oz/en/c17/p022, oz/en/c17/p025]. He gave the Lion a drink from a square green bottle, which the Lion drank and felt "full of courage" [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p040]." — grade 1: The answer matches all three items: bran mixed with pins and needles as brains for the Scarecrow, a silk heart stuffed with sawdust for the Tin Woodman, and courage for the Lion. It says the Lion drank from a square green bottle rather than a green-gold dish, a minor detail that is a small discrepan …; evidence in the passages 1.00; agent: 1 search "Wizard gave Scarecrow brains" [oz] +6, 1 search "Wizard gave Tin Woodman heart" [oz] +6, 1 search "Wizard gave Lion courage" [oz] +7
- ru: "Страшиле Волшебник набил голову смесью отрубей, иголок и булавок — «новыми мозгами» [oz/en/c17/p010, oz/en/c17/p011]. Железному Дровосеку он вставил в грудь красивое сердце из шёлка, набитое опилками [oz/en/c17/p022, oz/en/c17/p025]. Льву он дал выпить содержимое зелёной бутылки, сказав, что это и есть храбрость [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]." — grade 1: The answer correctly states the brains (bran mixed with pins and needles), the silk heart stuffed with sawdust, and the courage given to the Lion. However, it says the Lion drank the contents of a green bottle, whereas the reference says he drank from a green-gold dish; this is a minor discrepancy i …; evidence in the passages 1.00; agent: 1 search "Wizard gave Scarecrow brains" [oz] +6, 1 search "Wizard gave Tin Woodman heart" [oz] +6, 1 search "Wizard gave Lion courage" [oz] +7
- sv: "Trollkarlen gav Fågelskrämman hjärnor av kli och nålar blandat med strå [oz/en/c17/p010, oz/en/c17/p011]. Plåtmannen fick ett hjärta av siden fyllt med sågspån, insatt genom ett fyrkantigt hål i bröstet [oz/en/c17/p022, oz/en/c17/p025]. Lejonet fick dricka en dryck ur en grön flaska, som trollkarlen sade skulle bli mod när det kom in i kroppen [oz/en/c17/p034, oz/en/c17/p037]." — grade 1: The answer correctly gives the Scarecrow brains of bran mixed with pins and needles, the Tin Man a silk heart stuffed with sawdust, and the Lion courage, though it says the drink was from a green bottle rather than a green-gold dish, a minor detail difference. Mostly matches the reference with one s …; evidence in the passages 1.00; agent: 1 search "Wizard gave Scarecrow brains" [oz] +6, 1 search "Wizard gave Tin Woodman heart" [oz] +6, 1 search "Wizard gave Lion courage" [oz] +7

**oz-041** (multi-hop, correctness 0.50): Why must the Winged Monkeys obey whoever owns the Golden Cap? — reference: Their king's grandfather dropped Quelala into a river as a joke; Quelala's bride Gayelette, who had the cap made for him as a wedding present, spared the Monkeys only on condition that they obey the owner of the cap three times.

- en: "The Winged Monkeys must obey the owner of the Golden Cap because of a condition set by the princess Gayelette: after they had mistreated Quelala, she spared them only on condition that they should ever after do three times the bidding of the owner of the Golden Cap [oz/en/c15/p037]. The Cap was made as a wedding present for Quelala, and the Monkeys agreed to the condition, becoming "three times th …" — grade 1: The answer correctly identifies Gayelette's condition sparing the Monkeys in exchange for obeying the Cap's owner three times, and that the Cap was a wedding present for Quelala. It omits the cause of the Monkeys' mistreatment (the king's grandfather dropping Quelala into a river as a joke), mention …; evidence in the passages 0.50; agent: 1 search "Winged Monkeys obey owner of Golden Cap" [oz] +6
- ru: "Летучие Обезьяны должны подчиняться владельцу Золотой Шапки, потому что принцесса Гайелетта пощадила их только на условии, что они вечно будут трижды исполнять волю владельца Шапки [oz/en/c15/p037]. Так они стали «трижды рабами» любого, кому принадлежит Шапка [oz/en/c15/p037]." — grade 1: The answer correctly states that Gayelette spared the Monkeys on condition they obey the cap's owner three times, but it omits the reason for the Monkeys' offense: the king's grandfather dropping Quelala into a river as a joke. That missing part makes the answer incomplete.; evidence in the passages 0.50; agent: 1 search "Winged Monkeys obey owner of Golden Cap" [oz] +6, 1 search "Golden Cap charm three times" [oz] +5
- sv: "De bevingade aporna måste lyda ägaren av den gyllene mössan som straff: prinsessan Gayelette skonade dem på villkoret att de för alltid skulle utföra ägarens befallningar tre gånger, och därför är de "three times the slaves of the owner of the Golden Cap" [oz/en/c15/p037]. Mössan hade gjorts som bröllopsgåva till Quelala, och den som bär den kan kalla på aporna tre gånger, vilka då lyder varje ord …" — grade 1: The answer captures the key points: Gayelette spared the Monkeys on condition they obey the cap owner three times, and the cap was a wedding gift to Quelala. It omits the detail about the king's grandfather dropping Quelala into a river as a joke, which is a missing part of the reference, and frames …; evidence in the passages 0.50; agent: 1 search "winged monkeys obey golden cap" [oz] +7, 1 search "golden cap charm monkeys three wishes" [oz] +5

**oz-021** (fact, correctness 0.67): What did the Winkies ask the Tin Woodman to do when the travellers were leaving? — reference: To stay and rule over them and the Yellow Land of the West.

- en: "The Winkies begged the Tin Woodman to stay and rule over them and the Yellow Land of the West [oz/en/c14/p026]." — grade 2: The answer states that the Winkies asked the Tin Woodman to stay and rule over them and the Yellow Land of the West, matching the reference fully.; evidence in the passages 1.00; agent: 1 search "Winkies asked Tin Woodman to rule them" [oz] +7, 1 search "Winkies begged Tin Woodman stay" [oz] +4
- ru: "Винки просили Железного Дровосека остаться и править ими и Жёлтой страной Запада, но, увидев, что путешественники решили уйти, подарили ему серебряную маслёнку, инкрустированную золотом и украшенную драгоценными камнями. [oz/en/c14/p026]" — grade 2: The answer states that the Winkies asked the Tin Woodman to stay and rule over them and the Yellow Land of the West, which matches the reference. The extra detail about the oil-can gift does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Winkie asked Tin Woodman to do something when travelers left" [oz] +8, 1 search "Winkies Tin Woodman axe" [oz] +4, 2 search "Winkies begged Tin Woodman to stay and rule over them" [oz] +3, 2 search "Winkies asked Woodman to chop trees for them" [oz] +4, 3 search "Winkies begged Woodman to stay and rule over them" [oz] +2, 3 search "Winkies request to Tin Woodman before departure" [oz] +3 (step limit)
- sv: "Passagerna visar att Winkierna bad Plåtmannen att stanna och härska över dem, och att de gav resenärerna gåvor och tre hurrarop när de gav sig av, men de säger ingenting om att Plåtmannen bad Winkierna att göra något särskilt när resenärerna lämnade dem. [oz/en/c14/p026, oz/en/c14/p029]" — refused; evidence in the passages 1.00; agent: 1 search "Tin Woodman asked the Winkies to do when travelers left" [oz] +8, 1 search "Winkies rule over the country Tin Woodman" [oz] +4, 2 search "Tin Woodman told Winkies to remember him and be kind to strangers" [oz] +4, 2 search "Winkies farewell Tin Woodman promised to return" [oz] +2, 3 search "Winkies begged Tin Woodman to stay and rule over them" [oz] +1, 3 search ""Winkies" "Tin Woodman" "promised"" [oz] +2 (step limit)

**alice-014** (fact, correctness 0.83): Why did the Pigeon take Alice for a serpent? — reference: Alice's neck had grown so long that it curved about among the trees like a serpent's, and she admitted that she had eaten eggs.

- en: "The Pigeon took Alice for a serpent because Alice's neck had stretched out and bent about easily in any direction, like a serpent's, and the Pigeon said it had never seen a little girl with such a neck as that. [alice/en/c05/p059, alice/en/c05/p072]" — grade 1: The answer captures the core reason that Alice's neck had stretched long and bent like a serpent's, matching the reference. It omits the detail that Alice admitted eating eggs, which is a missing part of the reference, but nothing it says contradicts the reference.; evidence in the passages 1.00; agent: 1 search "Pigeon Alice serpent" [alice] +7
- ru: "Голубка приняла Алису за змею, потому что у Алисы была очень длинная, изгибающаяся шея, и та «спускалась» к ней сверху, словно змея, вьющаяся по дереву [alice/en/c05/p059, alice/en/c05/p068]. Голубка прямо сказала, что видела много девочек, но ни у одной не было такой шеи, и потому Алиса — змея [alice/en/c05/p072]. Кроме того, Алиса призналась, что ела яйца, а голубка считала, что все, кто ест яйц …" — grade 2: The answer correctly identifies the key reasons: Alice's extremely long neck curving like a serpent's among the trees, and her admission that she ate eggs. It adds that the pigeon said she'd seen many girls without such necks, which is extra detail not contradicting the reference.; evidence in the passages 1.00; agent: 1 search "pigeon serpent Alice" [alice] +8
- sv: "Duvan kallade Alice för orm eftersom hennes hals böjde sig lätt i alla riktningar "like a serpent", och den sa att den aldrig sett en liten flicka med en sådan hals [alice/en/c05/p059, alice/en/c05/p072]. Dessutom hade Alice erkänt att hon ätit ägg, vilket fick duvan att mena att flickor i så fall är ett slags ormar [alice/en/c05/p073, alice/en/c05/p074]." — grade 2: The answer covers both points of the reference: Alice's long neck curving like a serpent's, and her admission of eating eggs leading the pigeon to think she was a serpent. It adds a claim that the pigeon never saw a little girl with such a neck, which is consistent with the story and does not contra …; evidence in the passages 1.00; agent: 1 search "pigeon serpent" [alice] +8

**alice-031** (multi-hop, correctness 0.83): Why is it always six o'clock at the Hatter's tea-table? — reference: When the Hatter sang at the Queen's concert, she shouted that he was murdering the time; since then Time will not do anything he asks, so it is always tea-time.

- en: "The Hatter quarrelled with Time last March, when the Queen of Hearts cried "He's murdering the time! Off with his head!" at his singing, and ever since then Time won't do anything he asks, so it is always six o'clock and always tea-time [alice/en/c07/p048, alice/en/c07/p055, alice/en/c07/p057, alice/en/c07/p059]." — grade 2: The answer captures the key points: the Hatter's quarrel with Time after the Queen's outburst that he was murdering the time at the concert, and Time's refusal since then to do what he asks, so it stays tea-time. Minor extra detail (last March, the Queen's exact words) does not contradict the refere …; evidence in the passages 1.00; agent: 1 search "Hatter tea-time six o'clock" [alice] +6
- ru: "Шляпник поссорился со Временем в марте, и с тех пор оно не выполняет его просьб — теперь всегда шесть часов [alice/en/c07/p048, alice/en/c07/p057]. Поэтому у них всегда время пить чай, и им некогда мыть посуду между переменами [alice/en/c07/p059]." — grade 1: The answer correctly states that the Hatter fell out with Time and Time no longer does what he asks, so it is always six o'clock/tea-time. It omits the key cause from the reference (the Queen's concert where the Hatter sang and was accused of murdering the time), and says a 'quarrel in March' instea …; evidence in the passages 1.00; agent: 1 search "Hatter tea party always six o'clock" [alice] +6
- sv: "Klockan står alltid på sex eftersom Hattmakaren grälade med Tiden ("him") i mars, och sedan dess gör Tiden inget som Hattmakaren ber om: "It's always six o'clock now" [alice/en/c07/p048, alice/en/c07/p057]. Därför är det alltid te-tid, och de hinner inte diska mellan omgångarna [alice/en/c07/p059]." — grade 2: The answer captures the core of the reference: the Hatter quarreled with Time (in March) and since then Time refuses to do what he asks, so it is always tea-time. It omits the specific detail that this happened when he sang at the Queen's concert and that Time was 'murdered', but the essential expla …; evidence in the passages 1.00; agent: 1 search "Hatter tea party always six o'clock" [alice] +6, 1 search "Time stuck at six o'clock tea" [alice] +5

**oz-042** (multi-hop, correctness 0.83): What became of the shoes of the witch that Dorothy's house fell on? — reference: Her feet dried up in the sun and only the silver shoes were left; the Witch of the North gave them to Dorothy, who wore them on her journey.

- en: "The silver shoes of the Wicked Witch of the East were given to Dorothy: the Witch of the North picked them up, shook the dust out of them and handed them to her [oz/en/c03/p033, oz/en/c03/p034]. Dorothy tried them on and they fitted her perfectly [oz/en/c04/p005, oz/en/c04/p007]. Later Glinda told her the shoes had the power to carry her anywhere in three steps, and Dorothy used them to return to  …" — grade 1: The answer correctly states the silver shoes were given to Dorothy by the Witch of the North after being picked up and shaken out, matching the reference. It omits that the witch's feet dried up in the sun, but this is a missing detail rather than a contradiction; the extra details about Glinda and  …; evidence in the passages 1.00; agent: 1 search "silver shoes witch Dorothy house fell on" [oz] +7
- ru: "Когда дом упал на Злую ведьму Востока, её ноги исчезли, и остались только серебряные башмачки [oz/en/c03/p033]. Волшебница Севера подняла их, вытряхнула пыль и отдала Дороти, сказав, что башмачки теперь её [oz/en/c03/p034]. Дороти носила их, и в конце они унесли её в Канзас, но при полёте по воздуху упали с ног и навсегда потерялись в пустыне [oz/en/c24/p040]." — grade 2: The answer correctly says the Witch's legs/feet vanished leaving only the silver shoes, that the Good Witch of the North gave them to Dorothy, and that she wore them. It adds that the shoes were lost in the desert on the flight to Kansas, which is extra detail not contradicting the reference. It omi …; evidence in the passages 1.00; agent: 1 search "witch's shoes silver shoes Dorothy" [oz] +8, 1 search "house fell on the Wicked Witch of the East shoes" [oz] +6
- sv: "Skorna var silverdojor som tillhörde den onda häxan i öst; när häxan torkade bort i solen tog den goda häxan i norr upp dem och gav dem till Dorothy, som bar dem [oz/en/c03/p033, oz/en/c03/p034]. Senare fick Dorothy veta att de kunde föra henne vart som helst i tre steg, och hon använde dem för att komma tillbaka till Kansas [oz/en/c24/p029, oz/en/c24/p033, oz/en/c24/p036]. Under färden genom luft …" — grade 2: The answer correctly states the wicked witch dried up in the sun, leaving the silver shoes, which the good Witch of the North gave to Dorothy. It adds extra details (magic to travel to Kansas, shoes lost in the desert) that do not contradict the reference, though it calls the witch of the east 'onda …; evidence in the passages 1.00; agent: 1 search "witch's shoes Dorothy house fell on" [oz] +7, 1 search "silver shoes given to Dorothy" [oz] +5

**oz-044** (multi-hop, correctness 0.83): How did the Wizard arrive in Oz, and why did the people believe he was a great wizard? — reference: His circus balloon was carried away by an air current and came down in Oz; the people saw him come out of the clouds and thought he was a great Wizard.

- en: "The Wizard was a balloonist from Omaha whose balloon's ropes got twisted, so it carried him through the air for a day and a night until it came down in a strange, beautiful country [oz/en/c16/p062, oz/en/c16/p068]. The people, seeing him come from the clouds, thought he was a great Wizard, and he let them think so because they were afraid of him and promised to do anything he wished [oz/en/c16/p06 …" — grade 2: The answer correctly describes the balloon being carried off by air currents (ropes twisted, carried a day and night) and coming down in Oz, and that the people saw him come from the clouds and thought he was a great Wizard. It adds details (Omaha, letting them believe, fear) that do not contradict  …; evidence in the passages 1.00; agent: 1 search "how the Wizard came to Oz balloon" [oz] +7, 1 search "people believed he was a great wizard" [oz] +6
- ru: "Волшебник был баллонистом из Омахи: однажды он поднялся в воздухе на шаре, верёвки запутались, и его унесло за облака в далёкую страну, где шар плавно опустился [oz/en/c16/p064, oz/en/c16/p068]. Люди, увидев, что он спустился с облаков, решили, что он великий волшебник, а он позволил им так думать, потому что они его боялись и обещали исполнять всё, что он пожелает [oz/en/c16/p069]. Он также скрыв …" — grade 2: The answer correctly states the balloon was carried away and came down in Oz, and that people saw him come out of the clouds and believed he was a great wizard. Extra details (Omaha, tangled ropes, him hiding and frightening subjects) do not contradict the reference, though the claim that the balloo …; evidence in the passages 1.00; agent: 1 search "Wizard came to Oz balloon" [oz] +7, 1 search "people believed Wizard great humbug" [oz] +7, 2 read oz/en/c16/p068 2 +0
- sv: "Trollkarlen kom till Oz i en luftballong: repen trasslade sig, ballongen flög upp över molnen och drev många mil tills den sakta landade i ett främmande, vackert land [oz/en/c16/p068]. Människorna där såg honom komma från molnen och trodde att han var en stor trollkarl, och han lät dem tro det eftersom de var rädda för honom och lovade att göra allt han ville [oz/en/c16/p069]. Han var egentligen b …" — grade 1: The answer correctly states the balloon traveled over the clouds and landed in Oz, and that people saw him come from the clouds and believed he was a great wizard. It adds extra details (tangled ropes, him pretending because they feared him) that do not contradict the reference. However, it does not …; evidence in the passages 1.00; agent: 1 search "how the Wizard came to Oz balloon" [oz] +7, 1 search "people thought he was a great wizard" [oz] +6

### Worst answerable questions of `agent-6`

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- en: "The troop-horse, Billy the mule, the baggage-camel and the gun-bullocks each described how they fight: the troop-horse goes in among yelling men with knives, watching Dick's lance and keeping bridle-wise [jungle-book/en/c13/p035, jungle-book/en/c13/p039]; Billy climbs a mountain with a well-balanced saddle and keeps quiet while the guns are put together [jungle-book/en/c13/p044]; the camel sat dow …" — grade 1: The answer covers the troop-horse, the mule climbing mountains, the camels sitting in a square, and the bullocks pulling the guns, matching most of the reference. However, it omits the elephant Two Tails being afraid because he foresees what will happen, instead mentioning him only as a trumpeting c …; evidence in the passages 1.00; agent: 1 search "animals tell how they behave in battle" [jungle-book] +8, 1 search "camp animals battle behavior" [jungle-book] +7, 2 read jungle-book/en/c13/p034 4 +1
- ru: "В лагере о том, как они ведут себя в бою, рассказывали конь-кавалерист (бросается в атаку с Диком, получал удар ножом), Билли-мул (взбирается с батареей в горы и прячется), вьючный верблюд (сто садились в большой квадрат, а люди стреляли через их спины) и быки-пушкари (все двадцать упряжек тянут большое орудие, когда «Два Хвоста» трубит). [jungle-book/en/c13/p043, jungle-book/en/c13/p044, jungle-b …" — grade 1: The answer names the troop-horse, the mule (climbing mountains with the battery), the camels sitting in a square, and the bullocks pulling the big guns, which match the reference. It omits the elephant Two Tails and his fear, and adds some details (e.g., hiding, knife wound) that aren't in the refer …; evidence in the passages 0.33; agent: 1 search "animals talking in camp about how they fight in battle" [jungle-book] +8, 1 search "camp animals tell stories of their fighting" [jungle-book] +2, 2 read jungle-book/en/c13/p040 8 +1
- sv: "I lägret berättade stridshästen (troop-horse) hur den går in bland skrikande män med knivar och håller reda på ryttarens lans [jungle-book/en/c13/p039], Billy-mulan hur man klättrar upp på en bergshäll med välbalanserad sadel och håller sig stilla medan kanonerna sätts ihop [jungle-book/en/c13/p044], och lastkamelerna hur de satt ned i en stor fyrkant medan männen sköt över deras ryggar [jungle-bo …" — grade 1: The answer covers the troop-horse, the mules (climbing), the camels sitting in a square, and the bullocks pulling the big guns, matching most of the reference. However, it omits the elephant Two Tails being afraid because he sees what will happen, and instead gives Two Tails a trumpeting role in the …; evidence in the passages 0.67; agent: 1 search "animals tell how they fight in battle" [jungle-book] +8, 1 search "camp animals describe their way of fighting" [jungle-book] +4, 2 read jungle-book/en/c13/p036 3 +1

**alice-028** (aggregation, correctness 0.67): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- en: "Alice drank from a bottle labelled "DRINK ME" and shrank to ten inches high [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. She ate a small cake marked "EAT ME" [alice/en/c01/p025, alice/en/c01/p027], and later drank from another little bottle in the Rabbit's house, which made her grow so large she filled the room [alice/en/c04/p005, alice/en/c04/p006]. She also ate pieces of the Caterp …" — grade 2: The answer covers all the reference items: the DRINK ME bottle (shrank), the EAT ME cake (grew), the bottle in the Rabbit's house (grew), the pebble-cakes (shrank), and the Caterpillar's mushroom (either way). The phrasing differs but the meaning matches, with no contradictions.; evidence in the passages 1.00; agent: 1 search "Alice grew larger after eating" [alice] +8, 1 search "Alice shrank small after drinking" [alice] +7, 1 search "cake marked eat me" [alice] +1, 1 search "mushroom made Alice grow" [alice] +5
- ru: "В Стране чудес Алиса выпила из бутылочки с надписью «DRINK ME» и уменьшилась до десяти дюймов [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Съев маленький пирожок с надписью «EAT ME», она стала расти [alice/en/c01/p025, alice/en/c01/p027]. Позже она выпила из другой бутылочки и выросла так, что упёрлась головой в потолок [alice/en/c04/p005, alice/en/c04/p006], а от кусочков гриба, кот …" — grade 1: The answer covers the DRINK ME bottle (shrinking), the EAT ME cake (growing), a second bottle that made her grow, and the mushroom pieces changing her height. It omits the pebble cakes that shrink her, so it is only partly complete.; evidence in the passages 1.00; agent: 1 search "Alice eats cake grows taller" [alice] +9, 1 search "drink me bottle shrink" [alice] +9, 1 search "mushroom makes her grow" [alice] +4
- sv: "Alice åt en liten kaka märkt "EAT ME" och drack ur en flaska märkt "DRINK ME", vilket fick henne att krympa [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p021, alice/en/c01/p025]. Hon drack också ur en annan flaska som fick henne att växa sig stor [alice/en/c04/p005, alice/en/c04/p006]. Senare åt hon bitar av en svamp som kunde göra henne både längre och kortare [alice/en/c05/p048, alice/en/ …" — grade 1: The answer covers the DRINK ME bottle (shrink), a bottle that made her grow, the mushroom pieces that could make her taller or shorter, and the EAT ME cake, though it says the EAT ME cake shrank her instead of growing her, which contradicts the reference. It also omits the pebble cakes and the White …; evidence in the passages 1.00; agent: 1 search "Alice grew larger eating cake" [alice] +9, 1 search "drink me bottle Alice shrank" [alice] +4, 1 search "mushroom made Alice grow taller" [alice] +9

**oz-031** (aggregation, correctness 0.67): What did the Wizard give the Scarecrow, the Tin Woodman and the Lion? — reference: Brains of bran mixed with pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.

- en: "The Wizard gave the Scarecrow a mixture of bran, pins and needles for brains, which he stuffed into his head [oz/en/c17/p010, oz/en/c17/p011]. He gave the Tin Woodman a pretty heart made of silk and stuffed with sawdust, placed in a square hole cut in his breast [oz/en/c17/p022, oz/en/c17/p025]. He gave the Lion a drink from a square green bottle, telling him it would be courage once swallowed [oz …" — grade 1: The answer correctly describes brains of bran mixed with pins and needles, a silk heart stuffed with sawdust, and courage given as a drink. However, it says the Lion's courage was a drink from a square green bottle, whereas the reference says a green-gold dish. This is a contradicting detail, so the …; evidence in the passages 1.00; agent: 1 search "Wizard gave Scarecrow brains" [oz] +7, 1 search "Wizard gave Tin Woodman heart" [oz] +6, 1 search "Wizard gave Lion courage" [oz] +7
- ru: "Волшебник дал Страшиле «мозги» из отрубей, смешанных с множеством булавок и иголок, которыми набил ему голову [oz/en/c17/p010, oz/en/c17/p011]. Железному Дровосеку он вставил в грудь красивое сердце из шёлка, набитое опилками [oz/en/c17/p022, oz/en/c17/p025]. Льву он дал выпить содержимое зелёной бутылки, сказав, что это и есть смелость [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]." — grade 2: The answer correctly states the brains of bran mixed with pins and needles for the Scarecrow and the silk heart stuffed with sawdust for the Tin Woodman. For the Lion it says he was given a drink from a green bottle as courage, which matches the reference's courage to drink from a green-gold dish, t …; evidence in the passages 1.00; agent: 1 search "Wizard gave Scarecrow brains" [oz] +6, 1 search "Wizard gave Tin Woodman heart" [oz] +6, 1 search "Wizard gave Lion courage" [oz] +7
- sv: "Trollkarlen gav Fågelskrämman hjärnor av kli och nålar blandat med strå [oz/en/c17/p010, oz/en/c17/p011], Plåtmannen ett hjärta av siden fyllt med sågspån [oz/en/c17/p022, oz/en/c17/p025] och Lejonet en dryck ur en grön flaska som skulle ge honom mod [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]." — grade 1: The answer correctly states brains of bran mixed with pins and needles for the Scarecrow and a silk heart stuffed with sawdust for the Tin Woodman, matching the reference. For the Lion it says a drink from a green bottle giving courage, whereas the reference says a green-gold dish; this is a minor d …; evidence in the passages 1.00; agent: 1 search "Wizard gives Scarecrow Tin Woodman Lion" [oz] +6, 1 search "Scarecrow brains Tin Woodman heart Lion courage" [oz] +4, 2 read oz/en/c17/p001 28 +1, 3 read oz/en/c17/p012 18 +1, 4 read oz/en/c17/p023 6 +1

**alice-014** (fact, correctness 0.83): Why did the Pigeon take Alice for a serpent? — reference: Alice's neck had grown so long that it curved about among the trees like a serpent's, and she admitted that she had eaten eggs.

- en: "The Pigeon took Alice for a serpent because her neck had stretched out and would bend easily in any direction, so she could curve it down like a serpent [alice/en/c05/p059]. The Pigeon said it had seen many little girls but never one with such a neck, and since Alice admitted she had tasted eggs, it concluded she must be a kind of serpent [alice/en/c05/p072, alice/en/c05/p073, alice/en/c05/p074]." — grade 2: The answer correctly identifies the long, serpent-like neck that could bend in any direction and the admission of eating eggs as the reasons, matching the reference. The extra detail about the Pigeon's remarks about little girls is consistent with the book and does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Pigeon serpent Alice" [alice] +8
- ru: "Голубка приняла Алису за змею, потому что у Алисы была очень длинная, изгибающаяся шея, и Голубка сказала, что никогда не видела девочки с такой шеей. Кроме того, Голубка решила, что Алиса ищет яйца, как змея. [alice/en/c05/p059, alice/en/c05/p072, alice/en/c05/p075]" — grade 1: The answer correctly gives the long, curving neck as the reason Pigeon took Alice for a serpent, matching part of the reference. It omits the reference's detail that Alice admitted to eating eggs, and instead adds a claim that Pigeon thought Alice was searching for eggs like a snake, which is a diff …; evidence in the passages 1.00; agent: 1 search "pigeon takes Alice for a serpent" [alice] +7, 2 read alice/en/c05/p072 1 +0
- sv: "Duvan trodde att Alice var en orm eftersom hennes hals hade blivit lång och böjlig som en orm, och för att hon hade ätit ägg – duvan menade att flickor som äter ägg då är "en sorts orm" [alice/en/c05/p059, alice/en/c05/p072, alice/en/c05/p074]." — grade 2: The answer captures both reasons in the reference: Alice's neck had grown long like a serpent's, and she admitted to eating eggs. The extra remark about girls who eat eggs being 'a sort of serpent' is consistent with the book and does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "dove thinks Alice is a serpent" [alice] +8

**jungle-book-015** (fact, correctness 0.83): What did Mowgli do with Shere Khan's skin? — reference: He spread it on the flat stone of the Council Rock where Akela used to sit and pegged it down with four slivers of bamboo.

- en: "Mowgli skinned Shere Khan himself, hiding the hide and taking the buffaloes home [jungle-book/en/c05/p073, jungle-book/en/c05/p087, jungle-book/en/c05/p088]. He carried it to the Council Rock, spread it out on the flat stone where Akela used to sit, and pegged it down with four slivers of bamboo [jungle-book/en/c05/p103, jungle-book/en/c05/p105, jungle-book/en/c05/p108]. He then danced and leapt o …" — grade 2: The answer correctly states Mowgli spread the skin on the flat stone of the Council Rock where Akela sat and pegged it with four slivers of bamboo, matching the reference. Extra details (dancing, Akela lying on it) do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Mowgli Shere Khan's skin" [jungle-book] +9, 2 read jungle-book/en/c05/p088 3 +1, 2 search "spread the hide on the Council Rock" [jungle-book] +4
- ru: "Маугли снял шкуру с убитого Шерхана, чтобы она хорошо смотрелась на Скале Совета [jungle-book/en/c05/p073]. Он спрятал её, а затем принёс шкуру к пещере Матери Волчицы, сказав, что сдержал слово [jungle-book/en/c05/p088, jungle-book/en/c05/p105]. Позже он разложил полосатую шкуру на Скале Совета, плясал на ней и пел песню перед волками [jungle-book/en/c05/p109]." — grade 1: The answer says Mowgli spread the skin on the Council Rock, which matches the reference's core point. However, it omits the detail of pegging it down with four bamboo slivers and adds extra claims (hiding it, bringing it to the cave, dancing) that aren't in the reference; the central action is corre …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan hide skin" [jungle-book] +9
- sv: "Mowgli flådde Shere Khan själv med sin kniv och tog hans hud som sin egen trofé [jungle-book/en/c05/p073, jungle-book/en/c05/p076, jungle-book/en/c05/p087]. Han bar huden till Council Rock, spände ut den på den platta stenen där Akela brukade sitta och fäste den med bambuspjälkar [jungle-book/en/c05/p105, jungle-book/en/c05/p108]. Sedan dansade han på huden och sjöng sin sång medan vargarna ylade  …" — grade 2: The answer correctly states Mowgli spread the skin on the flat stone of the Council Rock where Akela sat and pegged it with bamboo slivers, matching the reference. The extra details (he skinned it himself, danced on it, sang) are not in the reference but do not contradict it, though the bamboo pegs  …; evidence in the passages 1.00; agent: 1 search "Mowgli Shere Khan skin" [jungle-book] +10, 2 read jungle-book/en/c05/p081 6 +1, 3 search "hide spread on Council Rock Mowgli danced" [jungle-book] +6

**jungle-book-028** (aggregation, correctness 0.83): Whom did Kotick ask for a safe island before he found one? — reference: A sea lion at Sea Lion's Neck, the walrus Sea Vitch, and at last the Sea Cows, whom he followed.

- en: "Kotick first asked the Sea Lion whether there was an island where men never come, and the Sea Lion sent him to Sea Vitch the walrus [jungle-book/en/c07/p050, jungle-book/en/c07/p051, jungle-book/en/c07/p052]. Sea Vitch told him to go and ask Sea Cow [jungle-book/en/c07/p062]." — grade 2: The answer correctly identifies the Sea Lion and the walrus Sea Vitch, and mentions being sent to Sea Cow, which matches the Sea Cows in the reference. It omits that Kotick finally followed the Sea Cows to find the island, but this is a minor omission rather than a contradiction.; evidence in the passages 0.67; agent: 1 search "Kotick safe island ask" [jungle-book] +9
- ru: "Сначала Котик спросил морского льва (Sea Lion) у Sea Lion's Neck, и тот посоветовал ему найти остров, куда не приходят люди, но сам такого острова не знал [jungle-book/en/c07/p046, jungle-book/en/c07/p050, jungle-book/en/c07/p051, jungle-book/en/c07/p052]. Затем он спросил старого моржа Sea Vitch на Walrus Islet, и тот отослал его к Sea Cow [jungle-book/en/c07/p058, jungle-book/en/c07/p062]. Морск …" — grade 2: The answer names the sea lion at Sea Lion's Neck, the walrus Sea Vitch, and the Sea Cows who led him to the island, matching the reference's sequence. It adds a detail about the sea lion advising an island without people, which does not contradict the reference.; evidence in the passages 1.00; agent: 1 search "Kotick asked safe island" [jungle-book] +10, 1 search "Kotick sea cow island where no man comes" [jungle-book] +6, 2 read jungle-book/en/c07/p045 6 +1
- sv: "Kotick frågade först sjölejonet (Sea Lion), som sade att han måste hitta en ö där inga människor någonsin kommer [jungle-book/en/c07/p050]. Sedan frågade han valrossen Sea Vitch, som sade åt honom att gå och fråga Sea Cow [jungle-book/en/c07/p058, jungle-book/en/c07/p062]. Han frågade också en gammal albatross, som sade att Kerguelen Island var den rätta platsen [jungle-book/en/c07/p069]." — grade 1: The answer names the sea lion and the walrus Sea Vitch correctly, but it omits the Sea Cows (who were the ones he finally followed) and adds an albatross and Kerguelen Island that are not in the reference, so it is only partly correct.; evidence in the passages 1.00; agent: 1 search "Kotick asked about a safe island" [jungle-book] +9, 1 search "Kotick asked where to find a place with no men" [jungle-book] +3, 2 read jungle-book/en/c07/p044 6 +1, 2 read jungle-book/en/c07/p066 3 +1

**oz-041** (multi-hop, correctness 0.83): Why must the Winged Monkeys obey whoever owns the Golden Cap? — reference: Their king's grandfather dropped Quelala into a river as a joke; Quelala's bride Gayelette, who had the cap made for him as a wedding present, spared the Monkeys only on condition that they obey the owner of the cap three times.

- en: "The Winged Monkeys must obey the owner of the Golden Cap because of a condition set by Princess Gayelette: after the Monkeys played a trick on Quelala, she spared them only on condition that they should ever after do three times the bidding of the owner of the Golden Cap [oz/en/c15/p037]. The Cap had been made as a wedding present for Quelala, and the Monkeys agreed to the condition, becoming "thr …" — grade 2: The answer correctly identifies Princess Gayelette's condition sparing the Monkeys, the Cap as Quelala's wedding present, and the three-times obedience requirement. It omits the detail of the king's grandfather dropping Quelala into a river as a joke, attributing the trick only vaguely to the Monkey …; evidence in the passages 0.50; agent: 1 search "Winged Monkeys obey owner of the Golden Cap" [oz] +6
- ru: "Летучие Обезьяны должны подчиняться владельцу Золотой Шапки, потому что принцесса Гайелетта пощадила их лишь на условии, что они вечно будут трижды исполнять волю владельца Шапки [oz/en/c15/p037]. Их дед согласился на это условие, и так обезьяны стали «трижды рабами» любого владельца Золотой Шапки [oz/en/c15/p037]." — grade 1: The answer correctly states that Gayelette spared the Monkeys on condition that they obey the cap's owner three times, matching the reference. It omits the reason for the monkeys' punishment (the king's grandfather dropping Quelala into a river as a joke), which is a missing part of the reference, a …; evidence in the passages 0.50; agent: 1 search "Winged Monkeys obey owner of Golden Cap" [oz] +6, 1 search "Golden Cap charm three times" [oz] +6
- sv: "De måste lyda ägaren av den gyllene mössan som straff: prinsessan Gayelette skonade dem endast på villkoret att de för alltid skulle utföra ägarens befallningar tre gånger [oz/en/c15/p037]. Detta hände efter att apornas kung (berättarens farfar) hade släppt Quelala i floden och förstört hans kläder [oz/en/c15/p035, oz/en/c15/p036]. Så blev de "tre gånger slavar under ägaren av den gyllene mössan,  …" — grade 2: The answer covers the key points: the Monkeys' king's grandfather dropped Quelala into a river as a joke, and Gayelette spared them on condition they obey the cap's owner three times. It says 'för alltid' and adds that Quelala's clothes were ruined, which are minor extras; the 'three times' conditio …; evidence in the passages 1.00; agent: 1 search "winged monkeys obey owner of the Golden Cap" [oz] +7, 1 search "why must the Winged Monkeys obey whoever holds the Golden Cap" [oz] +3, 2 read oz/en/c15/p032 5 +1

**oz-042** (multi-hop, correctness 0.83): What became of the shoes of the witch that Dorothy's house fell on? — reference: Her feet dried up in the sun and only the silver shoes were left; the Witch of the North gave them to Dorothy, who wore them on her journey.

- en: "The Witch of the East's body dried up in the sun, leaving only her silver shoes, which the Witch of the North picked up, shook the dust from, and gave to Dorothy to wear [oz/en/c03/p033, oz/en/c03/p034]. Dorothy carried them into the house and later tried them on; they fitted her perfectly, so she wore them on her journey to the Emerald City [oz/en/c03/p036, oz/en/c04/p007]." — grade 2: The answer correctly states that the witch dried up in the sun leaving only silver shoes, which the Witch of the North gave to Dorothy to wear on her journey. It adds details (Witch of the East, shaking off dust, fitting perfectly) that do not contradict the reference.; evidence in the passages 1.00; agent: 1 search "silver shoes witch of the East Dorothy" +7
- ru: "Когда дом упал на Злую Ведьму Востока, её ноги исчезли, и остались только серебряные башмачки [oz/en/c03/p033]. Волшебница Севера отдала их Дороти, и та стала их носить [oz/en/c03/p034, oz/en/c04/p007]. Позже Дороти узнала, что башмачки могут перенести её куда угодно, и с их помощью вернулась в Канзас [oz/en/c24/p029, oz/en/c24/p036]." — grade 2: The answer correctly states that the witch's feet disappeared leaving only the silver shoes, which the Good Witch of the North gave to Dorothy to wear. It says the feet 'disappeared' rather than 'dried up in the sun', a minor wording difference, and adds an extra detail about returning to Kansas tha …; evidence in the passages 1.00; agent: 1 search "witch's shoes silver shoes Dorothy house fell" [oz] +7, 1 search "Wicked Witch of the East shoes given to Dorothy" [oz] +4
- sv: "Skorna var silverskorna som tillhörde den onda häxan i Öst; häxan torkade bort i solen och skorna gavs till Dorothy, som bar dem på sin färd [oz/en/c03/p033, oz/en/c03/p034]. Glinda berättade att skorna kunde föra henne vart som helst i tre steg, och Dorothy klappade ihop klackarna tre gånger och flög hem till Kansas [oz/en/c24/p029, oz/en/c24/p033, oz/en/c24/p036]. När hon landade var hon i strum …" — grade 1: The answer correctly says the witch dried up in the sun and the silver shoes went to Dorothy, who wore them on her journey, matching the reference. However, it wrongly attributes the shoes to the Witch of the East (the reference says the Witch of the North gave them) and adds a contradicting ending  …; evidence in the passages 1.00; agent: 1 search "silver shoes witch of the East Dorothy" [oz] +7, 2 read oz/en/c24/p033 4 +1, 3 read oz/en/c24/p038 3 +1

### Unanswerable questions that `rag` answered (0 of 0 queries)


### Largest correctness losses of `multi-query` against `rag`

**jungle-book-015** (fact, -0.33): What did Mowgli do with Shere Khan's skin?

- ru: "Маугли освежевал Шерхана и снял с него шкуру, чтобы она украшала Скалу Совета [jungle-book/en/c05/p073, jungle-book/en/c05/p074]. Позже он принёс шкуру к пещере Матери Волчицы и сказал, что пришёл со шкурой Шерхана, чтобы сдержать слово [jungle-book/en/c05/p105]. Шкура была разложена на Скале Совета, и Маугли плясал на ней, распевая песню [jungle-book/en/c05/p109]." — grade 1: The answer says Mowgli skinned Tiger and laid the hide on the Council Rock, which matches the reference's core point. However it omits the detail of pegging it down with four bamboo slivers and adds claims (carried to the Mother Wolf's cave, dancing on it) not in the reference; the spreading on the  …; evidence in the passages 0.00
- sv: "Mowgli tog Shere Khans skinn och dansade på det vid Council Rock medan han sjöng en sång [jungle-book/en/c05/p109, jungle-book/en/c06/p001]. Han lade också skinnet på klippan så att vargarna kunde se det [jungle-book/en/c05/p109]." — grade 1: The answer says Mowgli laid the skin on the rock at the Council Rock so the wolves could see it, which matches the reference's placement, but it wrongly adds that he danced on it while singing and omits that he pegged it down with four bamboo slivers on Akela's former seat.; evidence in the passages 0.00

**oz-038** (aggregation, -0.33): In what order did Dorothy meet her three companions?

- en: "Dorothy first met the Scarecrow, whom she lifted off his pole beside the road [oz/en/c04/p027, oz/en/c04/p037]. Later she met the Tin Woodman, standing motionless beside a partly chopped tree [oz/en/c06/p010, oz/en/c06/p011]. The passages do not describe her meeting the third companion, so the full order cannot be given from them." — grade 1: The answer correctly gives the first two companions in order (Scarecrow, then Tin Woodman) but says the third companion, the Cowardly Lion, is not described, so the full order is missing. This is partly correct.; evidence in the passages 0.67
- ru: "Сначала Дороти встретила Страшилу, стоявшего на шесте в кукурузном поле [oz/en/c04/p027, oz/en/c04/p037]. Позже, уже в лесу, она встретила человека, сделанного целиком из олова, — Дровосека [oz/en/c06/p010, oz/en/c06/p011]. О третьем спутнике в отрывках ничего не сказано." — grade 1: The answer correctly gives the first two companions in order (Scarecrow in the cornfield, then the Tin Woodman in the forest) but omits the third companion, the Cowardly Lion, and wrongly claims nothing is said about him.; evidence in the passages 0.67
- sv: "Dorothy mötte först Fågelskrämman, som stod på en påle i ett majsfält [oz/en/c04/p027, oz/en/c04/p037]. Senare, i skogen, träffade hon Plåtmanen, som stod med en lyft yxa bredvid ett delvis fällt träd [oz/en/c06/p010, oz/en/c06/p011]. Passagerna nämner inte Toto som en av de tre följeslagarna i frågan, och någon tredje följeslagare utöver dessa två beskrivs inte." — grade 1: The answer correctly gives the first two companions in order (Scarecrow in cornfield, Tin Woodman in forest) but omits the Cowardly Lion, the third companion, and wrongly claims no third companion is described, contradicting the reference.; evidence in the passages 0.67

**oz-041** (multi-hop, -0.33): Why must the Winged Monkeys obey whoever owns the Golden Cap?

- en: "Gayelette spared the Winged Monkeys on condition that they should ever after do three times the bidding of the owner of the Golden Cap, and the Monkeys agreed to this condition [oz/en/c15/p037]. The Cap had been made as a wedding present for Quelala [oz/en/c15/p037]." — grade 1: The answer correctly explains the condition Gayelette imposed (obey the Cap's owner three times) and that the Cap was a wedding present for Quelala, but omits the origin of the grudge: the king's grandfather dropping Quelala into a river as a joke. That missing part makes the answer only partly comp …; evidence in the passages 0.50
- ru: "Летучие Обезьяны должны подчиняться владельцу Золотой Шапки, потому что Гейелетта пощадила их на условии, что они вечно будут трижды исполнять волю владельца Шапки [oz/en/c15/p037]. Дед рассказчика и остальные Обезьяны сразу согласились на это условие, и так они стали трижды рабами любого владельца Золотой Шапки [oz/en/c15/p037]." — grade 1: The answer correctly states that Gayelette spared the Monkeys on the condition that they obey the cap's owner three times. However, it omits the cause: the king's grandfather dropping Quelala into a river as a joke, and the cap being a wedding present for Quelala. It also says 'вечно', which is a mi …; evidence in the passages 0.50
- sv: "Gayelette skonade aporna på villkor att de för alltid skulle göra tre gånger vad ägaren av den gyllene mössan befallde [oz/en/c15/p037]. Mössan hade gjorts som bröllopsgåva till Quelala, och därför är aporna tre gånger slavar under ägaren av den gyllene mössan, vem det än är [oz/en/c15/p037]." — grade 1: The answer correctly states the condition Gayelette set (obey the cap's owner three times) and that the cap was a wedding gift to Quelala, but omits the reason behind it: the monkey king's grandfather dropped Quelala into a river as a joke. The answer's claim that the monkeys obey 'for ever' conflic …; evidence in the passages 0.50

**jungle-book-008** (fact, -0.17): Where were the beaches on which the seals of “The White Seal” gathered every spring?

- en: "The passages say the seals gathered at Novastoshnah, or North East Point, on the Island of St. Paul, in the Bering Sea [jungle-book/en/c07/p003]. They came there in the summer months by hundreds and hundreds of thousands [jungle-book/en/c07/p004]." — grade 1: The answer names Novastoshnah on the Island of St. Paul in the Bering Sea, matching the reference. The extra detail about 'North East Point' and summer arrival is consistent with the story and does not contradict the reference, though the reference says spring rather than summer, which is a minor mi …; evidence in the passages 1.00

**oz-044** (multi-hop, -0.17): How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?

- sv: "Han kom dit i en ballong vars rep trasslade sig, så att den flög högt över molnen och bar honom många mil bort tills den långsamt landade i ett främmande och vackert land [oz/en/c16/p068, oz/en/c16/p069]. Folket som såg honom komma från molnen trodde att han var en stor trollkarl, och han lät dem tro det eftersom de var rädda för honom [oz/en/c16/p069]." — grade 1: The answer correctly states he came by balloon that was carried away high above the clouds to Oz, and that people saw him come from the clouds and believed he was a great wizard. The reference attributes the drift to an air current, while the answer says the balloon's rope got tangled; this is a min …; evidence in the passages 1.00

### Largest correctness losses of `agent-3` against `rag`

**jungle-book-015** (fact, -0.50): What did Mowgli do with Shere Khan's skin?

- en: "Mowgli skinned Shere Khan himself, intending the hide to look well on the Council Rock, and hid it before driving the buffaloes home [jungle-book/en/c05/p073, jungle-book/en/c05/p087, jungle-book/en/c05/p088]. After the villagers cast him out, he carried the hide to Mother Wolf's cave, saying he came with the hide of Shere Khan to keep his word [jungle-book/en/c05/p103, jungle-book/en/c05/p105]. I …" — grade 1: The answer says Mowgli skinned Shere Khan and intended the hide for the Council Rock, but it does not state that he spread it on the flat stone where Akela sat or pegged it down with bamboo slivers. It instead adds other details (carrying it to Mother Wolf's cave, dancing on it) that are not in the  …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan's skin" [jungle-book] +9, 2 read jungle-book/en/c05/p088 6 +1
- ru: "Маугли освежевал Шерхана и снял с него шкуру, чтобы она украшала Скалу Совета [jungle-book/en/c05/p073, jungle-book/en/c05/p087]. Он спрятал шкуру, а затем принёс её к пещере Матери Волчицы со словами, что сдержал слово [jungle-book/en/c05/p088, jungle-book/en/c05/p105]. Позже он положил шкуру на Скалу Совета, плясал на ней и пел песню, спрашивая волков, сдержал ли он слово [jungle-book/en/c05/p10 …" — grade 1: The answer says Mowgli skinned Shere Khan and laid the hide on the Council Rock, which matches the reference's core point. However, it omits the detail about pegging it with bamboo slivers and adds a dancing/song episode and a hiding detail not in the reference; the central action (placing it on the …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan's hide skin" [jungle-book] +9
- sv: "Mowgli flådde Shere Khan själv och bar hem skinnet till Mother Wolfs håla som bevis på att han hållit sitt ord [jungle-book/en/c05/p074, jungle-book/en/c05/p105]. Han spred ut skinnet på Council Rock, fäste det med fyra bambuspån och dansade och sjöng på det medan Akela låg på det [jungle-book/en/c05/p108, jungle-book/en/c05/p109]." — grade 1: The answer correctly says Mowgli spread the skin on the Council Rock and pegged it with four bamboo slivers, matching the reference. However, it adds wrong details: that he carried the skin home to Mother Wolf's cave and that he danced and sang on it while Akela lay on it (in the book Akela was not  …; evidence in the passages 1.00; agent: 1 search "Mowgli Shere Khan skin" [jungle-book] +10, 2 read jungle-book/en/c05/p080 6 +1, 3 search "hide spread on Council Rock Mowgli danced" [jungle-book] +6 (step limit)

**oz-021** (fact, -0.33): What did the Winkies ask the Tin Woodman to do when the travellers were leaving?

- sv: "Passagerna visar att Winkierna bad Plåtmannen att stanna och härska över dem, och att de gav resenärerna gåvor och tre hurrarop när de gav sig av, men de säger ingenting om att Plåtmannen bad Winkierna att göra något särskilt när resenärerna lämnade dem. [oz/en/c14/p026, oz/en/c14/p029]" — refused; evidence in the passages 1.00; agent: 1 search "Tin Woodman asked the Winkies to do when travelers left" [oz] +8, 1 search "Winkies rule over the country Tin Woodman" [oz] +4, 2 search "Tin Woodman told Winkies to remember him and be kind to strangers" [oz] +4, 2 search "Winkies farewell Tin Woodman promised to return" [oz] +2, 3 search "Winkies begged Tin Woodman to stay and rule over them" [oz] +1, 3 search ""Winkies" "Tin Woodman" "promised"" [oz] +2 (step limit)

**oz-041** (multi-hop, -0.33): Why must the Winged Monkeys obey whoever owns the Golden Cap?

- en: "The Winged Monkeys must obey the owner of the Golden Cap because of a condition set by the princess Gayelette: after they had mistreated Quelala, she spared them only on condition that they should ever after do three times the bidding of the owner of the Golden Cap [oz/en/c15/p037]. The Cap was made as a wedding present for Quelala, and the Monkeys agreed to the condition, becoming "three times th …" — grade 1: The answer correctly identifies Gayelette's condition sparing the Monkeys in exchange for obeying the Cap's owner three times, and that the Cap was a wedding present for Quelala. It omits the cause of the Monkeys' mistreatment (the king's grandfather dropping Quelala into a river as a joke), mention …; evidence in the passages 0.50; agent: 1 search "Winged Monkeys obey owner of Golden Cap" [oz] +6
- ru: "Летучие Обезьяны должны подчиняться владельцу Золотой Шапки, потому что принцесса Гайелетта пощадила их только на условии, что они вечно будут трижды исполнять волю владельца Шапки [oz/en/c15/p037]. Так они стали «трижды рабами» любого, кому принадлежит Шапка [oz/en/c15/p037]." — grade 1: The answer correctly states that Gayelette spared the Monkeys on condition they obey the cap's owner three times, but it omits the reason for the Monkeys' offense: the king's grandfather dropping Quelala into a river as a joke. That missing part makes the answer incomplete.; evidence in the passages 0.50; agent: 1 search "Winged Monkeys obey owner of Golden Cap" [oz] +6, 1 search "Golden Cap charm three times" [oz] +5
- sv: "De bevingade aporna måste lyda ägaren av den gyllene mössan som straff: prinsessan Gayelette skonade dem på villkoret att de för alltid skulle utföra ägarens befallningar tre gånger, och därför är de "three times the slaves of the owner of the Golden Cap" [oz/en/c15/p037]. Mössan hade gjorts som bröllopsgåva till Quelala, och den som bär den kan kalla på aporna tre gånger, vilka då lyder varje ord …" — grade 1: The answer captures the key points: Gayelette spared the Monkeys on condition they obey the cap owner three times, and the cap was a wedding gift to Quelala. It omits the detail about the king's grandfather dropping Quelala into a river as a joke, which is a missing part of the reference, and frames …; evidence in the passages 0.50; agent: 1 search "winged monkeys obey golden cap" [oz] +7, 1 search "golden cap charm monkeys three wishes" [oz] +5

**oz-044** (multi-hop, -0.17): How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?

- sv: "Trollkarlen kom till Oz i en luftballong: repen trasslade sig, ballongen flög upp över molnen och drev många mil tills den sakta landade i ett främmande, vackert land [oz/en/c16/p068]. Människorna där såg honom komma från molnen och trodde att han var en stor trollkarl, och han lät dem tro det eftersom de var rädda för honom och lovade att göra allt han ville [oz/en/c16/p069]. Han var egentligen b …" — grade 1: The answer correctly states the balloon traveled over the clouds and landed in Oz, and that people saw him come from the clouds and believed he was a great wizard. It adds extra details (tangled ropes, him pretending because they feared him) that do not contradict the reference. However, it does not …; evidence in the passages 1.00; agent: 1 search "how the Wizard came to Oz balloon" [oz] +7, 1 search "people thought he was a great wizard" [oz] +6

### Largest correctness losses of `agent-6` against `rag`

**jungle-book-015** (fact, -0.17): What did Mowgli do with Shere Khan's skin?

- ru: "Маугли снял шкуру с убитого Шерхана, чтобы она хорошо смотрелась на Скале Совета [jungle-book/en/c05/p073]. Он спрятал её, а затем принёс шкуру к пещере Матери Волчицы, сказав, что сдержал слово [jungle-book/en/c05/p088, jungle-book/en/c05/p105]. Позже он разложил полосатую шкуру на Скале Совета, плясал на ней и пел песню перед волками [jungle-book/en/c05/p109]." — grade 1: The answer says Mowgli spread the skin on the Council Rock, which matches the reference's core point. However, it omits the detail of pegging it down with four bamboo slivers and adds extra claims (hiding it, bringing it to the cave, dancing) that aren't in the reference; the central action is corre …; evidence in the passages 0.00; agent: 1 search "Mowgli Shere Khan hide skin" [jungle-book] +9

### Problems (fallbacks of retrieval, answer and judge)

- `multi-query` oz-034/sv: rerank: numbers out of 1..20: -1; numbers missing: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20
- `agent-3` alice-029/en: search: rerank: numbers out of 1..20: -1; numbers missing: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20

## Conclusion

Test split, the 54 questions of the types `aggregation` (13), `multi-hop` (9) and `fact` (32, the control group) in
en/ru/sv; every call made (`--cold`), 6 queries at a time. One model (DeepSeek V4.1 Flash, thinking off) answers,
writes the multi-query texts, reranks and drives the agent; the agent's searches run the `rag` retrieval pipeline. The
agent prompt was fixed on dev (`agent.v2`: answer in the question's language; JSON taken out of a reply with text
around it), nothing was tuned on test.

- **Quality.** `agent-6` is better than single-shot RAG: correctness +0.04 [+0.02, +0.07] (0.96 vs 0.92), citation
  recall +0.06 [0.00, +0.11], faithfulness equal. The gain is on the hard types: aggregation 0.82 → 0.90, multi-hop
  0.87 → 0.96 (small types: 13 and 9 questions); `fact` 0.98 → 0.99, no change. It comes from retrieval: the agent
  finds every evidence span of an aggregation question in 85% of the queries, RAG in 46% (`context-full`;
  over all types +0.12 [+0.05, +0.21]). `agent-3` is equal to RAG (+0.01 [−0.03, +0.05]; aggregation 0.88, its
  context-full as high as `agent-6`), and `agent-6` − `agent-3` is +0.03 [+0.01, +0.06] here, but on dev `agent-3` was
  the better one (0.96 vs 0.95): the limit itself hardly binds (3% of `agent-3` queries hit it, none of `agent-6`, which
  used at most 4 rounds), so this is variance of the agent's choices, not an effect of the limit.
- **Multi-query is not enough.** Five LLM-written queries fused with the question raise context recall a little (0.88
  → 0.90) but not answers (−0.01 [−0.04, +0.02]). The agent writes queries for the parts of the question (one search
  per character, per event) and limits them to the book; multi-query paraphrases the whole question.
- **What the agent does.** Mostly one round with about two searches at the same time (decomposition), a second round in
  12–17% of the queries, `read` rarely (0.1–0.2 per query). Failures: it stops before every item of a list is found
  (the giant spider of the road south, the Duchess among the Queen's victims), and it translates a ru/sv question into
  its own English queries, sometimes wrongly ("белый котик" became "white kitten", dev). 2 Swedish answers were in
  English.
- **Cost and latency.** Agent model input 6.5k tokens per query (2.7× RAG: the history is sent again each round; the
  provider cached 48% of it), 1.7 searches (each a rerank call). End to end at the configured price, judge excluded:
  RAG $0.035, multi-query $0.040, agent $0.065 per 100 queries (1.9×). Latency median (p95): RAG 2.5 s (4.5),
  multi-query 3.8 s (5.1), agent-6 3.7 s (7.4): 1.5× RAG, because the searches of a round run at the same time and most
  questions need one round.
- **Decision.** No change of the baseline in this experiment; `agent-6` is the best answer method measured and the
  first candidate for the final combination (I13): +0.04 on test, the same direction on dev (+0.02 [−0.01, +0.06], dev
  near its ceiling), at 1.9× the cost and 1.5× the latency.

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

