# EXP-07 — final-test

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `88d2470+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions (80 answerable, 9 unanswerable), 267 queries in en, ru, sv |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `deepseek-flash-b4000` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 2 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order | Retrieval |
|---|---|---|---|---|---|
| `deepseek-flash-b4000` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 20 / 4,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `deepseek-flash` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `closed-book-deepseek-flash` | closed-book | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer-closed-book.v1` | — | — |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | context-recall |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash-b4000` | **0.91 [0.86, 0.95]** | **0.85 [0.78, 0.91]** | **0.99 [0.97, 1.00]** | **0.99 [0.98, 0.99]** | **0.86 [0.80, 0.92]** | **0.96 [0.89, 1.00]** | **0.01 [0.00, 0.03]** | **0.99 [0.98, 1.00]** | **0.91 [0.86, 0.95]** |
| `deepseek-flash` | 0.90 [0.85, 0.94] | 0.84 [0.77, 0.90] | **0.99 [0.97, 1.00]** | 0.98 [0.97, 0.99] | **0.86 [0.80, 0.92]** | **0.96 [0.89, 1.00]** | 0.02 [0.00, 0.05] | 0.99 [0.97, 1.00] | 0.90 [0.85, 0.95] |
| `closed-book-deepseek-flash` | 0.59 [0.50, 0.67] | 0.50 [0.40, 0.59] | — | — | — | 0.70 [0.52, 0.89] | 0.23 [0.16, 0.31] | **0.99 [0.97, 1.00]** | — |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|
| `deepseek-flash-b4000` | 0 | 0 | 1 | 0 | 0 | 15.8 / 3,853 | 4,461 / 118 | 1206 / 2250 ms | 1209 / 2254 ms | 0.0230 |
| `deepseek-flash` | 0 | 0 | 0 | 0 | 0 | 7.6 / 1,852 | 2,419 / 116 | 1195 / 2648 ms | 1198 / 2650 ms | 0.0138 |
| `closed-book-deepseek-flash` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 305 / 72 | 1060 / 1882 ms | 1060 / 1882 ms | 0.0032 |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `deepseek-flash-b4000` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,197 | 1,197 | 0 | 0 | no price |
| `deepseek-flash-b4000` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 535 | 268 | 1,191,109 | 31,584 | 0.061496 USD |
| `deepseek-flash-b4000` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 475 | 0 | 1,713,290 | 68,227 | 0.205443 USD |
| `deepseek-flash` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,197 | 1,197 | 0 | 0 | no price |
| `deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 535 | 270 | 641,082 | 30,843 | 0.036559 USD |
| `deepseek-flash` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 471 | 37 | 966,227 | 64,528 | 0.128887 USD |
| `closed-book-deepseek-flash` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 267 | 0 | 81,477 | 19,332 | 0.008499 USD |
| `closed-book-deepseek-flash` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 184 | 2 | 123,321 | 17,437 | 0.021051 USD |

## Paired comparison with `deepseek-flash-b4000`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `deepseek-flash` | -0.01 [-0.03, +0.01] | 0.00 [-0.02, +0.02] | 0.00 [-0.02, +0.02] | 0.00 [0.00, 0.00] | +0.01 [0.00, +0.02] |
| `closed-book-deepseek-flash` | -0.32 [-0.40, -0.25] | — | — | -0.26 [-0.44, -0.07] | +0.22 [+0.15, +0.30] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `deepseek-flash-b4000` | 0.94 | 0.98 | 1.00 | 0.91 | 0.99 | 1.00 | 0.88 | 0.99 | 0.98 |
| `deepseek-flash` | 0.94 | 0.99 | 1.00 | 0.90 | 0.99 | 1.00 | 0.86 | 0.98 | 0.96 |
| `closed-book-deepseek-flash` | 0.63 | — | 1.00 | 0.55 | — | 1.00 | 0.58 | — | 0.97 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (32) | paraphrase (13) | aggregation (13) | multi-hop (9) | unanswerable (9) | detail (9) | cross-book (4) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `deepseek-flash-b4000` | 0.97 | 0.82 | 0.83 | 0.83 | 0.96 | 0.94 | 1.00 |
| `deepseek-flash` | 0.97 | 0.81 | 0.79 | 0.85 | 0.96 | 0.94 | 1.00 |
| `closed-book-deepseek-flash` | 0.73 | 0.33 | 0.56 | 0.50 | 0.70 | 0.41 | 0.92 |

## Failures

### Worst answerable questions of `deepseek-flash-b4000`

**alice-023** (paraphrase, correctness 0.00): Which herb, according to the Duchess, sours people's temper? — reference: Camomile, which makes them bitter.

- en: "According to the Duchess, vinegar is what makes people sour. [alice/en/c09/p003]" — grade 0: The reference says the herb is camomile, which makes people bitter. The answer names vinegar, which is not an herb and does not match the reference.; evidence in the passages 1.00
- ru: "В приведённых отрывках Герцогиня не говорит, что какая-либо трава портит людям характер; вместо этого Алиса рассуждает, что перец делает людей вспыльчивыми, уксус — кислыми, а ромашка — горькими [alice/en/c09/p003]." — refused; evidence in the passages 1.00
- sv: "Enligt Hertiginnan är det vinäger som gör folk sura [alice/en/c09/p003]." — grade 0: The reference says the herb is camomile, which makes people bitter. The answer names vinegar, which is not an herb and does not match the reference.; evidence in the passages 1.00

**oz-023** (paraphrase, correctness 0.33): What had happened to the Lion's body while he lived in the green city? — reference: He had grown thinner: he said he had lost much flesh there.

- en: "The Lion says that city life does not agree with him and that he has lost much flesh since he lived there [oz/en/c20/p008]." — grade 2: The answer states that the Lion lost much flesh while living in the green city, which matches the reference's point that he grew thinner. The extra detail about city life not agreeing with him does not contradict the reference.; evidence in the passages 1.00
- ru: "В приведённых отрывках ничего не говорится о том, что случилось с телом Льва, пока он жил в Изумрудном городе. [oz/en/c12/p079, oz/en/c17/p030]" — refused; evidence in the passages 0.00
- sv: "Passagerna säger ingenting om vad som hände med Lejonets kropp medan han bodde i den gröna staden. [oz/en/c12/p001, oz/en/c12/p002]" — refused; evidence in the passages 0.00

**oz-045** (multi-hop, correctness 0.33): Whose life did the Tin Woodman save on the way, and how did she repay the travellers? — reference: The Queen of the Field Mice; her mice pulled the sleeping Lion out of the poppy field.

- en: "The Tin Woodman saved the life of the Queen of the Field Mice by killing the Wildcat [oz/en/c10/p012]. She repaid the travellers by ordering her mice to serve and obey the Tin Woodman [oz/en/c10/p012], and later the mice asked what they could do to repay him for saving their Queen [oz/en/c10/p018]." — grade 1: The answer correctly identifies the Queen of the Field Mice as the life saved, but it wrongly says the Tin Woodman killed a Wildcat to save her and describes the repayment as ordering mice to serve, whereas the reference says the mice pulled the sleeping Lion out of the poppy field. The core repayme …; evidence in the passages 0.00
- ru: "Железный Дровосек спас жизнь Королевы Полевых Мышей, отрубив голову Дикой Кошке [oz/en/c10/p003, oz/en/c10/p012]. В благодарность она велела всем мышам служить ему и повиноваться, а затем мыши помогли путешественникам — Скаcrow предложил им спасти спящего в маковом поле Трусливого Льва [oz/en/c10/p012, oz/en/c10/p019]." — grade 1: The answer says the Tin Woodman saved the Queen of the Field Mice (from the Wild Cat, which is not in the reference but is a detail not contradicting it), and that her mice later helped the travelers rescue the sleeping Lion from the poppy field, matching the reference. However, it wrongly says the  …; evidence in the passages 0.50
- sv: "Plåtmannen räddade livet på fältmusens drottning genom att hugga huvudet av vildkatten [oz/en/c10/p003, oz/en/c10/p012]. Hon tackade honom och sade att hennes folk härefter skulle tjäna honom och lyda hans minsta önskan [oz/en/c10/p005, oz/en/c10/p012]. Senare tackade hon Dorothy och de andra varmt för att de räddat henne och lovade att komma till deras hjälp om de kallade på dem [oz/en/c10/p037,  …" — grade 0: The answer identifies the wrong rescue: it says the Tin Woodman saved the Queen of the Field Mice by beheading a wildcat, whereas the reference says the field mice's queen was saved when her mice pulled the sleeping Lion out of the poppy field. The Queen of the Field Mice identity is correct, but th …; evidence in the passages 0.50

**jungle-book-028** (aggregation, correctness 0.50): Whom did Kotick ask for a safe island before he found one? — reference: A sea lion at Sea Lion's Neck, the walrus Sea Vitch, and at last the Sea Cows, whom he followed.

- en: "Kotick asked Sea Vitch the walrus, who told him to go and ask Sea Cow [jungle-book/en/c07/p058, jungle-book/en/c07/p062]. He then followed the Sea Cow, which led him to the safe island [jungle-book/en/c07/p083, jungle-book/en/c07/p087]." — grade 1: The answer names Sea Vitch the walrus and the Sea Cows (Sea Cow), which matches part of the reference, but omits the sea lion at Sea Lion's Neck that Kotick first asked. Since part of the reference is missing, it is only partly correct.; evidence in the passages 1.00
- ru: "Котик спрашивал у морского льва, который посоветовал ему отправиться на остров Моржовый и поговорить с Морским Витчем [jungle-book/en/c07/p051, jungle-book/en/c07/p052]. Морской Витч, в свою очередь, отослал его к Морской Корове [jungle-book/en/c07/p062]. Также он встречал старого альбатроса, который рассказал ему про остров Кергелен [jungle-book/en/c07/p069]." — grade 1: The answer correctly names the sea lion (morskoy lev), the walrus Sea Vitch, and the Sea Cows as the chain of informants. It adds an albatross and a different island name (Kerguelen) and mislabels the walrus's location, which partly conflicts with the reference, and it omits the Sea Lion's Neck loca …; evidence in the passages 0.67
- sv: "Sällejonet (the Sea Lion) föreslog att Kotick skulle gå till Walrus Islet och fråga Sea Vitch, som kanske visste något [jungle-book/en/c07/p052]. Sea Vitch svarade sedan att Kotick skulle fråga Sea Cow [jungle-book/en/c07/p062]." — grade 1: The answer names the Sea Lion, Sea Vitch (the walrus), and Sea Cow, matching the reference's sequence of those asked. It omits the detail that the first sea lion was at Sea Lion's Neck and does not mention that Kotick followed the Sea Cows, but the core list of who he asked is correct and nothing co …; evidence in the passages 0.67

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- en: "The camel said that in battle they all sat down, a hundred of them, in a big square while the men fired over their backs [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. The gun bullocks said their one way is to put all twenty yoke to the big gun when Two Tails trumpets, tug it across the plain, and graze while the big guns fire [jungle-book/en/c13/p060, jungle-book/en/c13/p062]. The troop-hors …" — grade 1: The answer covers the camels sitting in a square and the gun bullocks pulling the big guns across the plain, and adds the troop-horse lying down. It omits the screw-gun mules climbing mountains, the troop-horse trusting his rider and lance, and the elephant Two Tails being afraid, so it is only part …; evidence in the passages 0.33
- ru: "В лагере о том, как они ведут себя в бою, рассказывали верблюд, который садился в большой квадрат, пока люди стреляли через их спины [jungle-book/en/c13/p052, jungle-book/en/c13/p054], и быки, которые впрягались в двадцать ярм в большую пушку по сигналу Двух Хвостов [jungle-book/en/c13/p060, jungle-book/en/c13/p062]. Также конь говорил, что его учат ложиться и давать хозяину стрелять через него [j …" — grade 1: The answer mentions camels forming a square, bullocks pulling big guns, and a horse, but omits the screw-gun mules, the elephant Two Tails's fear, and gives a distorted account of the horse (lying down to let the rider shoot over him rather than trusting rider and lance). Partly correct with notable …; evidence in the passages 0.33
- sv: "Kamelen berättade att de satt ner i en stor fyrkant medan männen sköt över deras ryggar [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. Skruvkanonmulåsnan Billy sade att de är lärda att lyda mannen vid huvudet och stiga av eller in när han säger det [jungle-book/en/c13/p038]. Trupphästen berättade att han rider in bland skrikande män med knivar och håller reda på Dicks lans [jungle-book/en/c13 …" — grade 1: The answer covers the camels sitting in a square, the screw-gun mule, the troop-horse with his lance, and the bullocks pulling the big guns, matching most of the reference. It omits the elephant Two Tails being afraid, and mentions Two Tails only as trumpeting rather than conveying his fear, so the  …; evidence in the passages 0.67

**oz-031** (aggregation, correctness 0.50): What did the Wizard give the Scarecrow, the Tin Woodman and the Lion? — reference: Brains of bran mixed with pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.

- en: "The Wizard gave the Scarecrow brains made of bran mixed with pins and needles, which he stuffed into his head [oz/en/c17/p010, oz/en/c17/p011]. He gave the Tin Woodman a heart, cutting a hole in his breast to place it [oz/en/c17/p020]. He gave the Lion a drink from a green bottle that he said would become courage once swallowed [oz/en/c17/p034, oz/en/c17/p037]." — grade 1: The answer correctly gives the Scarecrow bran mixed with pins and needles as brains and the Lion courage, but for the Tin Woodman it says a heart without mentioning the silk heart stuffed with sawdust. It also describes the Lion's courage as a drink from a green bottle rather than a green-gold dish, …; evidence in the passages 0.67
- ru: "Волшебник дал Страшиле мозги, набив ими его голову [oz/en/c16/p080, oz/en/c17/p013]. Железному Дровосеку он вставил сердце, вырезав для этого отверстие в его груди [oz/en/c17/p020]. Льву он дал выпить содержимое зелёной бутылки, которое тот назвал мужеством [oz/en/c17/p034, oz/en/c17/p037, oz/en/c17/p038]." — grade 1: The answer says the Wizard gave the Scarecrow brains and the Tin Woodman a heart, and the Lion something to drink called courage. It omits the specific details (bran mixed with pins and needles, silk heart stuffed with sawdust, green-gold dish) and describes the Lion's drink as from a green bottle r …; evidence in the passages 0.33
- sv: "Trollkarlen gav Fågelskrämman hjärna (genom att fylla hans huvud med kli) och Plåtmannen ett hjärta, medan Lejonet fick mod att dricka ur en grön flaska [oz/en/c16/p080, oz/en/c17/p037, oz/en/c17/p038]. Lejonet fick drycken och gick sedan tillbaka till sina vänner och sade sig vara full av mod [oz/en/c17/p038, oz/en/c17/p040]." — grade 1: The answer correctly gives the Scarecrow brains (bran) and the Tin Man a heart, and the Lion courage from a drink. However, it says the Lion drank from a green bottle, while the reference says a green-gold dish, and it omits the pins and needles and the silk heart stuffed with sawdust details. Mostl …; evidence in the passages 0.33

**alice-014** (fact, correctness 0.67): Why did the Pigeon take Alice for a serpent? — reference: Alice's neck had grown so long that it curved about among the trees like a serpent's, and she admitted that she had eaten eggs.

- en: "The Pigeon took Alice for a serpent because of her long neck, saying it had never seen a little girl "with such a neck as that" [alice/en/c05/p072]. Alice's neck would bend easily in any direction "like a serpent," and the Pigeon screamed "Serpent!" at her [alice/en/c05/p059, alice/en/c05/p060]." — grade 1: The answer correctly identifies the long neck as the reason the Pigeon mistook Alice for a serpent, matching the reference's main point. It omits the detail that she admitted eating eggs, which is a missing part of the reference, so it is not fully complete.; evidence in the passages 1.00
- ru: "Голубка приняла Алису за змею, потому что у Алисы была очень длинная шея, которую та могла легко изгибать, словно змея [alice/en/c05/p059, alice/en/c05/p072]. Кроме того, Алиса призналась, что ела яйца, а Голубка считала, что все, кто ест яйца, — своего рода змеи [alice/en/c05/p073, alice/en/c05/p074]." — grade 2: The answer correctly states the long neck resembling a serpent and Alice admitting she ate eggs, which matches the reference. The extra claim that the Pigeon thinks egg-eaters are a kind of serpent is additional detail consistent with the book and not contradicting the reference.; evidence in the passages 1.00
- sv: "Duvan såg att Alice hade en mycket lång hals och sade att hon aldrig sett en liten flicka med en sådan hals, så hon måste vara en orm [alice/en/c05/p072]. Alice hade också just sträckt på halsen som en orm för att nå sina händer [alice/en/c05/p059]. Dessutom antog duvan att Alice letade efter ägg, eftersom ormar gör det [alice/en/c05/p075]." — grade 1: The answer correctly states the main reason: Alice's very long neck made the pigeon think she was a serpent. It omits the reference's point that Alice admitted to having eaten eggs, instead saying the pigeon assumed she was looking for eggs, which is a related but not identical detail. Core reason m …; evidence in the passages 1.00

**alice-019** (paraphrase, correctness 0.67): Why did the hurrying rabbit fear for his life when he could not find his things? — reference: He had lost the Duchess's fan and gloves and was sure she would have him executed.

- en: "The White Rabbit feared the Duchess would have him executed if he kept her waiting or lost her things, muttering "She'll get me executed, as sure as ferrets are ferrets!" [alice/en/c04/p001]. He also worried she would be savage if he had kept her waiting [alice/en/c02/p008]." — grade 2: The answer correctly identifies that the rabbit feared the Duchess would have him executed for losing her things, matching the reference. It adds that he also feared for keeping her waiting, which is an extra detail not contradicting the reference, though it slightly broadens the cause beyond the sp …; evidence in the passages 1.00
- ru: "Кролик боялся, что Герцогиня велит его казнить, если он заставит её ждать, и потому в тревоге искал свои вещи [alice/en/c04/p001, alice/en/c02/p008]." — grade 1: The answer says the rabbit feared the Duchess would have him executed, which matches the reference's core point. However, it does not mention the specific lost items (the fan and gloves) and instead frames the reason as keeping her waiting, so it is only partly complete.; evidence in the passages 1.00
- sv: "Kaninen fruktade att hertiginnan skulle få honom avrättad om han inte hittade sina saker: "She'll get me executed, as sure as ferrets are ferrets!" [alice/en/c04/p001]. Han muttrade också att hertiginnan skulle bli rasande om han höll henne väntande [alice/en/c02/p008]." — grade 1: The answer says the rabbit feared the Duchess would have him executed, matching the reference. It does not explicitly mention that the lost items were the Duchess's fan and gloves, which is a minor omission, but the core reason is correct and the extra detail about her anger is not contradictory.; evidence in the passages 1.00

**alice-028** (aggregation, correctness 0.67): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- en: "Alice ate a small cake marked "EAT ME" and drank from a bottle labelled "DRINK ME", which made her shrink to ten inches high [alice/en/c01/p025, alice/en/c01/p017, alice/en/c01/p022]. She also ate pebbles that had turned into little cakes, which made her shrink [alice/en/c04/p033, alice/en/c04/p034], and nibbled the two sides of the Caterpillar's mushroom, growing sometimes taller and sometimes sh …" — grade 1: The answer covers the DRINK ME bottle (shrink), the EAT ME cake, the pebble cakes (shrink), and the Caterpillar's mushroom (either way), matching most of the reference. It omits the bottle in the White Rabbit's house that made her grow, so it is only partly complete.; evidence in the passages 1.00
- ru: "Алиса ела маленький пирожок с надписью «EAT ME» и пила из бутылочки с надписью «DRINK ME» [alice/en/c01/p025, alice/en/c01/p015]. Она также ела кусочки гриба, от которых становилась то выше, то ниже [alice/en/c05/p048, alice/en/c05/p052, alice/en/c05/p053]. Кроме того, она выпила из бутылочки без надписи и съела одно из маленьких пирожных, на которые превратились камешки, отчего стала расти, а зат …" — grade 2: The answer covers the DRINK ME bottle, the EAT ME cake, the mushroom pieces (either way), and a bottle without a label plus the pebble cakes, though it describes the bottle-without-label and pebble-cake effects loosely and the 'shrink' for the DRINK ME bottle and 'grew' for the labelless bottle are  …; evidence in the passages 1.00
- sv: "Alice drack ur en flaska märkt "DRINK ME" och åt sedan en liten kaka märkt "EAT ME" [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p025, alice/en/c01/p027]. Hon åt också bitar av en svamp som Caterpillar sagt skulle göra henne längre eller kortare [alice/en/c05/p048, alice/en/c05/p050, alice/en/c05/p052, alice/en/c05/p053]. Senare åt hon små kakor som pebbles förvandlats till och krympte av d …" — grade 1: The answer covers the DRINK ME bottle, the EAT ME cake, the Caterpillar's mushroom, and the small pebble-cakes that shrank her, matching most of the reference. It omits the bottle in the White Rabbit's house that made her grow, so it is only partly complete.; evidence in the passages 1.00

**alice-031** (multi-hop, correctness 0.67): Why is it always six o'clock at the Hatter's tea-table? — reference: When the Hatter sang at the Queen's concert, she shouted that he was murdering the time; since then Time will not do anything he asks, so it is always tea-time.

- en: "The Hatter says that ever since he quarrelled with Time, Time won't do anything he asks, so it is always six o'clock [alice/en/c07/p057]. Because it is always tea-time, they have no time to wash the tea-things between whiles [alice/en/c07/p059]." — grade 1: The answer captures the core of the reference: the Hatter quarrelled with Time and Time won't do what he asks, so it stays tea-time/six o'clock. It omits the specific origin (the Queen's concert and the Queen shouting that he was murdering the time), so it is partly complete, but nothing it says con …; evidence in the passages 1.00
- ru: "Шляпник говорит, что всегда шесть часов, потому что он поссорился с Временем ещё в марте, и с тех пор Время не делает ничего, что он просит [alice/en/c07/p057, alice/en/c07/p048]. Поэтому у них всегда время пить чай, и нет времени мыть посуду между переменами [alice/en/c07/p059]." — grade 1: The answer correctly states the core reason: the Hatter quarrelled with Time and since then Time does not do what he asks, so it is always tea-time. It omits the specific trigger (singing at the Queen's concert and the Queen shouting that he was murdering time) and instead says the quarrel was in Ma …; evidence in the passages 1.00
- sv: "Hattmakaren säger att han grälade med Tiden i mars, och att Tiden sedan dess inte gör något han ber om: ”det är alltid sex nu” [alice/en/c07/p048, alice/en/c07/p057]. Därför är det alltid te-tid, och de hinner inte diska mellan omgångarna [alice/en/c07/p059]." — grade 2: The answer captures the core of the reference: the Hatter quarrelled with Time, Time now refuses to do what he asks, so it is always tea-time. It omits the detail about the Queen's concert and the shouting, but that is a missing detail rather than a contradiction, and the core causal explanation is  …; evidence in the passages 1.00

### Unanswerable questions that `deepseek-flash-b4000` answered (1 of 27 queries)

- jungle-book-042/sv (How did Akela die?): Akela dog inte i berättelsen; han levde och gick fri, eftersom Mowgli förbjöd flocken att döda honom [jungle-book/en/c01/p140]. Senare ledde Akela åter flocken och deltog i jakten [jungle-book/en/c05/p108, jungle-book/en/c05/p111].

### Largest correctness losses of `deepseek-flash` against `deepseek-flash-b4000`

**alice-028** (aggregation, -0.33): What did Alice eat or drink in Wonderland that changed her size?

- en: "Alice ate a small cake marked "EAT ME" but at first remained the same size, then finished it off [alice/en/c01/p025, alice/en/c01/p026, alice/en/c01/p027]. She drank from a bottle labelled "DRINK ME" that tasted of many things [alice/en/c01/p015, alice/en/c01/p017]. She also swallowed a pebble-turned-cake and began shrinking directly [alice/en/c04/p033, alice/en/c04/p034], and nibbled the two side …" — grade 1: The answer covers the DRINK ME bottle, the EAT ME cake, the pebble cakes (shrinking), and the Caterpillar's mushroom (grow and shrink), matching most of the reference. It omits the bottle in the White Rabbit's house that made her grow, so the answer is partly complete.; evidence in the passages 1.00
- ru: "Алиса ела маленький пирожок с надписью «EAT ME», но сначала он не изменил её размер [alice/en/c01/p025, alice/en/c01/p026]. Она пила из бутылочки с надписью «DRINK ME», и от неё она выросла [alice/en/c01/p015, alice/en/c01/p017, alice/en/c04/p006]. Она также ела кусочки гриба: от одного она стала уменьшаться, а от другого — расти [alice/en/c05/p048, alice/en/c05/p052, alice/en/c05/p053]." — grade 0: The answer says the 'DRINK ME' bottle made Alice grow, which contradicts the reference (it shrank her), and it says the 'EAT ME' cake did not change her size initially, whereas the reference says it made her grow. It does correctly mention mushroom pieces changing her size either way, but misses the …; evidence in the passages 0.75
- sv: "Alice drack ur en flaska märkt "DRINK ME" och åt sedan en liten kaka märkt "EAT ME" [alice/en/c01/p015, alice/en/c01/p025]. Hon åt också en bit av svampen, där den ena sidan gjorde henne längre och den andra kortare [alice/en/c05/p048, alice/en/c05/p052, alice/en/c05/p053]. Dessutom åt hon små kakor som pebbles förvandlats till och började krympa [alice/en/c04/p033, alice/en/c04/p034]." — grade 1: The answer covers the DRINK ME bottle (shrinks), the EAT ME cake (grows), the Caterpillar's mushroom (either way), and the little pebble cakes (shrinks), matching most of the reference. It omits the bottle found in the White Rabbit's house that made her grow, so it is only partly complete.; evidence in the passages 0.75

**oz-032** (aggregation, -0.17): What did the Wicked Witch of the West send against the travellers, one after another?

- en: "The Wicked Witch first sent a pack of great wolves to tear the travellers to pieces [oz/en/c13/p012, oz/en/c13/p013]. Next she sent a great flock of wild crows to peck out their eyes [oz/en/c13/p023, oz/en/c13/p024]. Then she sent a swarm of black bees to sting them to death [oz/en/c13/p031, oz/en/c13/p032], and finally she sent a dozen Winkie slaves armed with sharp spears [oz/en/c13/p036]." — grade 1: The answer lists wolves, crows, black bees, and Winkie slaves in the correct order, matching most of the reference. It omits the final sending of the Winged Monkeys, so it is incomplete.; evidence in the passages 0.80
- sv: "Den onda häxan skickade först en flock vargar, sedan en flock vilda kråkor och därefter ett svärm svarta bin mot resenärerna [oz/en/c13/p012, oz/en/c13/p023, oz/en/c13/p031]. Efter det sände hon sina slavar, vinkierna, med spjut [oz/en/c13/p036]." — grade 1: The answer lists wolves, crows, black bees, and the Winkie slaves with spears in the correct order, matching the reference. It omits the final Winged Monkeys, so it is only partly complete.; evidence in the passages 1.00

**oz-038** (aggregation, -0.17): In what order did Dorothy meet her three companions?

- ru: "Сначала Дороти встретила Страшилу, который спросил, кто она и куда идёт, и попросил взять его с собой [oz/en/c04/p040, oz/en/c04/p046]. Затем к ней присоединился Трусливый Лев, сказав, что пойдёт с ней, так как без капли смелости его жизнь невыносима [oz/en/c07/p040]. Третьим упоминается Железный Дровосек, которого Дороти называет своим другом вместе со Львом [oz/en/c09/p026]." — grade 0: The answer gets the order wrong: it places the Cowardly Lion second, before the Tin Woodman, whereas the reference has the Scarecrow, then the Tin Woodman, then the Lion. The Scarecrow being first is correct, but the rest of the sequence contradicts the reference.; evidence in the passages 0.00

**alice-019** (paraphrase, -0.17): Why did the hurrying rabbit fear for his life when he could not find his things?

- en: "The White Rabbit feared the Duchess would have him executed if he kept her waiting, and he muttered that she would get him executed as surely as ferrets are ferrets. [alice/en/c02/p008, alice/en/c04/p001]" — grade 1: The answer identifies the fear of execution by the Duchess, which matches the reference, but it omits the key cause: losing the Duchess's fan and gloves. It attributes the fear to keeping her waiting instead, which is partly off from the reference's reason.; evidence in the passages 1.00
- ru: "Кролик боялся, что Герцогиня велит его казнить, если он заставит её ждать, и потому в тревоге искал свои вещи [alice/en/c02/p008, alice/en/c04/p001]. Он бормотал: «The Duchess! The Duchess! ... She'll get me executed, as sure as ferrets are ferrets!» [alice/en/c04/p001]." — grade 1: The answer states the rabbit feared the Duchess would have him executed, which matches the reference's core point. However, it omits the specific detail that he had lost the Duchess's fan and gloves, which is the reason he could not find his things and the key missing element of the reference.; evidence in the passages 1.00
- sv: "Kaninen fruktade att hertiginnan skulle låta avrätta honom om han höll henne väntande, och muttrade därför oroligt medan han letade efter sina saker [alice/en/c04/p001, alice/en/c02/p008]." — grade 1: The answer says the rabbit feared the Duchess would have him executed for keeping her waiting while searching for his things, which matches the reference's core point of execution by the Duchess. It omits the specific items (fan and gloves) that were lost, making it partly incomplete but not contrad …; evidence in the passages 1.00

**jungle-book-027** (aggregation, -0.17): What did the monkeys do to amuse themselves in the ruined city?

- sv: "Aporna satt i kretsar på kungens rådskammare och klädde sig, sprang in och ut ur takenlösa hus och samlade murbruk och tegelstenar som de glömde bort, lekte i kungens trädgård och skakade ros- och apelsinträd, och de utforskade alla gångar och mörka tunnlar i palatset utan att minnas vad de sett [jungle-book/en/c03/p109]. De lekte också i den ruinerade staden och låtsades förakta djungelfolket, me …" — grade 1: The answer correctly mentions sitting in the king's council chamber, collecting plaster and bricks, and shaking rose and orange trees. However, it wrongly says they were dressing up instead of scratching for fleas, adds unsupported details like exploring tunnels and pretending to despise jungle folk …; evidence in the passages 1.00

### Largest correctness losses of `closed-book-deepseek-flash` against `deepseek-flash-b4000`

**alice-032** (multi-hop, -1.00): Who was the first witness at the trial, and what was he holding when he came in?

- en: "The question does not specify which book's trial is meant, and I cannot determine which trial is being asked about." — refused
- ru: "Вопрос не указывает, о какой из трёх книг идёт речь, и ни в одной из них нет сцены суда с таким свидетелем, поэтому ответить невозможно." — refused
- sv: "Jag kan inte svara på detta: ingen av de tre böckerna innehåller en rättegång med vittnen, så frågan kan inte besvaras utifrån böckernas text." — refused

**jungle-book-007** (fact, -1.00): Why did the villagers drive Mowgli away with stones after he killed Shere Khan?

- en: "In the book, after Mowgli kills Shere Khan, he is not driven away by the villagers with stones. He is driven out of the village earlier, when he is accused of being a sorcerer and a wolf, and the villagers throw stones at him and drive him away. After killing Shere Khan, Mowgli returns to the village and is accepted, but he later leaves the village on his own." — grade 0: The answer contradicts the reference by denying that the villagers drove Mowgli away with stones after killing Shere Khan, and misplaces the stoning as occurring earlier. It does mention the sorcerer and wolf accusations, but the core claim about the post-kill stoning is wrong.
- ru: "В книге не сказано, что жители деревни забросали Маугли камнями после убийства Шерхана; такого эпизода в «Книге джунглей» нет." — refused
- sv: "Boken skildrar inte att byborna jagar bort Mowgli med stenar efter Shere Khans död; efter händelsen lämnar han självmant byn och återvänder till djungeln." — refused

**jungle-book-016** (paraphrase, -1.00): Why does the Law forbid the animals to hunt humans?

- en: "The question does not specify which book's law is meant, and none of the three books describes a law forbidding animals to hunt humans." — refused
- ru: "В «Книге джунглей» Закон джунглей запрещает убивать людей, но причина этого прямо не объясняется; книга лишь говорит, что человек — самый слабый и беззащитный из зверей и что убивать его запрещено." — refused
- sv: "Boken anger inte någon sådan lag eller förklaring; The Jungle Book talar om djungelns lag men förbjuder inte djuren att jaga människor på det sätt frågan förutsätter." — refused

**jungle-book-018** (paraphrase, -1.00): What lesson did the old elephant's mother teach him while he was still a calf?

- en: "The book does not say; Kipling's story does not describe the old elephant's mother teaching him any lesson as a calf." — refused
- ru: "В книге Киплинга не упоминается мать старого слона и урок, который она дала ему в детстве; такого эпизода в тексте нет." — refused
- sv: "Boken säger inte att den gamla elefantens mor gav honom någon läxa när han var kalv." — refused

**jungle-book-022** (paraphrase, -1.00): What tells the cavalry horse that he is safe during a charge?

- en: "The book does not describe a cavalry horse in a charge or what tells it that it is safe." — refused
- ru: "В книгах «Волшебник страны Оз», «Алиса в Стране чудес» и «Книга джунглей» нет кавалерийского коня и не описывается, по чему он понимает, что в безопасности во время атаки." — refused
- sv: "Boken säger inget om någon kavallerihäst som vet att han är säker under en attack." — refused

## Conclusion

Test, 89 questions × en/ru/sv, judge `claude-haiku`; the choice was made on dev and written into the I08 plan before this run. The 4000-token budget is not better than 2000 (+0.01 [−0.01, +0.03]), so the default stays DeepSeek V4.1 Flash with 2000 tokens (k = 10): correctness 0.90 [0.85, 0.94], faithfulness 0.99, citation recall 0.86, refused unanswerable 0.96, wrongly refused 0.02, 1.2 s per answer, $0.014 per 100 queries. Closed-book loses 0.32. The worst answers are retrieval misses (`alice-023`: the Duchess's camomile) and partial lists of aggregation questions.

## Effective configurations

`deepseek-flash-b4000`:

```json
{
  "name": "deepseek-flash-b4000",
  "description": "RAG answer by DeepSeek V4.1 Flash (OpenRouter) with a 4000-token context (top 20 chunks).",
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
    "k": 20,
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
    "order": "rank"
  }
}
```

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

