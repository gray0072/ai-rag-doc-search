# EXP-07 — local-test

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `88d2470+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions (80 answerable, 9 unanswerable), 267 queries in en, ru, sv |
| Judge | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `gemma-12b-qat` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 2 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order | Retrieval |
|---|---|---|---|---|---|
| `gemma-12b-qat` | rag | gemma-12b-qat (`google/gemma-4-12b-qat`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `closed-book-gemma-12b-qat` | closed-book | gemma-12b-qat (`google/gemma-4-12b-qat`) | `answer-closed-book.v1` | — | — |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | context-recall |
|---|---|---|---|---|---|---|---|---|---|
| `gemma-12b-qat` | **0.90 [0.86, 0.94]** | **0.84 [0.77, 0.90]** | 0.98 [0.97, 0.99] | 0.95 [0.92, 0.98] | 0.81 [0.74, 0.87] | **0.85 [0.70, 1.00]** | **0.02 [0.00, 0.05]** | 0.98 [0.97, 1.00] | 0.90 [0.85, 0.95] |
| `closed-book-gemma-12b-qat` | 0.15 [0.10, 0.21] | 0.11 [0.06, 0.17] | — | — | — | 0.63 [0.37, 0.85] | 0.53 [0.43, 0.61] | **1.00 [1.00, 1.00]** | — |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|
| `gemma-12b-qat` | 1 | 1 | 23 | 5 | 1 | 7.6 / 1,852 | 2,581 / 150 | 14896 / 26262 ms | 14898 / 26263 ms | local |
| `closed-book-gemma-12b-qat` | 0 | 0 | 0 | 0 | 0 | 0.0 / 0 | 253 / 70 | 5984 / 8103 ms | 5984 / 8103 ms | local |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `gemma-12b-qat` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,197 | 1,197 | 0 | 0 | no price |
| `gemma-12b-qat` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 742 | 268 | 628,967 | 35,568 | 0.037196 USD |
| `gemma-12b-qat` | gemma-12b-qat | `google/gemma-4-12b-qat` | chat | 268 | 0 | 689,148 | 40,087 | no price |
| `closed-book-gemma-12b-qat` | gemma-12b-qat | `google/gemma-4-12b-qat` | chat | 267 | 0 | 67,753 | 18,829 | no price |
| `closed-book-gemma-12b-qat` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 114 | 0 | 42,501 | 6,103 | 0.003438 USD |

## Paired comparison with `gemma-12b-qat`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `closed-book-gemma-12b-qat` | -0.75 [-0.81, -0.68] | — | — | -0.22 [-0.48, +0.07] | +0.50 [+0.40, +0.60] |

## Per language

| Run | en correctness | en faithfulness | en language | ru correctness | ru faithfulness | ru language | sv correctness | sv faithfulness | sv language |
|---|---|---|---|---|---|---|---|---|---|
| `gemma-12b-qat` | 0.91 | 0.99 | 1.00 | 0.90 | 0.97 | 1.00 | 0.88 | 0.99 | 0.94 |
| `closed-book-gemma-12b-qat` | 0.21 | — | 1.00 | 0.11 | — | 1.00 | 0.13 | — | 1.00 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (32) | paraphrase (13) | aggregation (13) | multi-hop (9) | unanswerable (9) | detail (9) | cross-book (4) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `gemma-12b-qat` | 0.95 | 0.83 | 0.85 | 0.80 | 0.85 | 0.93 | 1.00 |
| `closed-book-gemma-12b-qat` | 0.07 | 0.17 | 0.32 | 0.06 | 0.63 | 0.04 | 0.67 |

## Failures

### Worst answerable questions of `gemma-12b-qat`

**alice-023** (paraphrase, correctness 0.33): Which herb, according to the Duchess, sours people's temper? — reference: Camomile, which makes them bitter.

- en: "According to the Duchess, vinegar is what makes people sour [alice/en/c09/p003]." — grade 0: The reference says camomile makes people bitter/sour, while the answer says vinegar, which contradicts the reference.; evidence in the passages 1.00
- ru: "По словам Герцогини, перец делает людей вспыльчивыми, уксус делает их кислыми, а ромашка делает их горькими [alice/en/c09/p003]." — grade 2: The answer correctly states that camomile (ромашка) makes people bitter, matching the reference. The extra details about pepper and vinegar do not contradict the reference.; evidence in the passages 1.00
- sv: "Enligt Hertiginnan är det vinäger som gör folk sura [alice/en/c09/p003]." — grade 0: The reference says camomile makes people bitter/sour, but the answer says vinegar, which contradicts the reference.; evidence in the passages 1.00

**oz-023** (paraphrase, correctness 0.33): What had happened to the Lion's body while he lived in the green city? — reference: He had grown thinner: he said he had lost much flesh there.

- en: "The Lion remarked that he had lost much flesh while living in the city [oz/en/c20/p008]." — grade 2: The answer states that the Lion lost much flesh, matching the reference's key point about growing thinner/losing flesh.; evidence in the passages 1.00
- ru: "В предоставленных отрывках нет информации о том, что произошло с телом Льва, пока он находился в зеленом городе; упоминается лишь то, что его усы обгорели от жара огненного шара в тронном зале [oz/en/c12/p080]." — refused; evidence in the passages 0.00
- sv: "Passagerna nämner inte vad som hände med Lejonets kropp medan han bodde i den gröna staden, eftersom texten inte beskriver att han bodde där [oz/en/c11/p056, oz/en/c11/p057, oz/en/c12/p004]." — refused; evidence in the passages 0.00

**oz-045** (multi-hop, correctness 0.33): Whose life did the Tin Woodman save on the way, and how did she repay the travellers? — reference: The Queen of the Field Mice; her mice pulled the sleeping Lion out of the poppy field.

- en: "The Tin Woodman saved the life of the Queen of the Field Mice by killing the Wildcat [oz/en/c10/p012]. In return, the Queen commanded that all the mice must serve him and obey his slightest wish [oz/en/c10/p012]." — grade 1: The answer correctly identifies the Queen of the Field Mice as the one saved, but it does not mention the repayment of pulling the sleeping Lion out of the poppy field; instead it gives a different repayment (mice serving him), which is not the reference's repayment.; evidence in the passages 0.00
- ru: "Железный Дровосек спас жизнь Королеве полевых мышей, убив дикого кота [oz/en/c10/p012]. В благодарность Королева велела всем мышам служить ему и подчиняться его малейшим желаниям [oz/en/c10/p012]." — grade 1: The answer correctly identifies that the Tin Woodman saved the Queen of the Field Mice, but it describes her gratitude as ordering the mice to serve him rather than the reference's specific act of pulling the sleeping Lion out of the poppy field.; evidence in the passages 0.50
- sv: "Passagerna nämner inte att någon räddade Plåtmannen på vägen; istället beskriver de hur han räddade en musdrottning från en vildkatt [oz/en/c10/p012] och hur han räddade Dorothy och Scissorn från vargar [oz/en/c13/p021]. Det framgår inte heller att någon tackade resenärerna för att ha räddat hans liv, utan han tackade dem för att de räddade honom från att vara fastrostad [oz/en/c06/p022]." — refused; evidence in the passages 0.50

**alice-019** (paraphrase, correctness 0.50): Why did the hurrying rabbit fear for his life when he could not find his things? — reference: He had lost the Duchess's fan and gloves and was sure she would have him executed.

- en: "The White Rabbit feared that the Duchess would execute him if he kept her waiting [alice/en/c04/p001, alice/en/c02/p008]." — grade 1: The answer captures the fear of execution by the Duchess, but it says he feared execution for keeping her waiting rather than for losing her fan and gloves, which is the key reason in the reference.; evidence in the passages 1.00
- ru: "Белый Кролик испугался, что Герцогиня казнит его, если он заставит её ждать [alice/en/c04/p001, alice/en/c02/p008]." — grade 1: The answer mentions the Duchess executing him, matching the reference, but omits the reason: he lost the Duchess's fan and gloves. It instead gives a different reason (making her wait).; evidence in the passages 1.00
- sv: "Den vita kaninen fruktade att honducken (The Duchess) skulle avrätta honom om han lät henne vänta [alice/en/c04/p001, alice/en/c02/p008]." — grade 1: The answer correctly states the rabbit feared the Duchess would execute him, but it does not mention that he had lost her fan and gloves, which is the reason given in the reference.; evidence in the passages 1.00

**alice-028** (aggregation, correctness 0.50): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- en: "Alice drank from a bottle with a label saying "DRINK ME" and found it very nice, though it did not change her size [alice/en/c01/p015, alice/en/c01/p017]. She ate a small cake marked "EAT ME" which she expected might change her size, but she remained the same size [alice/en/c01/p025, alice/en/c01/p026]. However, she did begin shrinking directly after swallowing one of the cakes that the pebbles ha …" — grade 1: The answer mentions the DRINK ME bottle and EAT ME cake but incorrectly says they did not change her size, contradicting the reference. It correctly includes the pebble cakes (shrinking) and the Caterpillar's mushroom, but omits the bottle in the White Rabbit's house that made her grow.; evidence in the passages 1.00
- ru: "Алиса пила из бутылочки с надписью «DRINK ME», которая заставила её вырасти [alice/en/c01/p015, alice/en/c01/p017, alice/en/c04/p006, alice/en/c04/p008]. Она также ела маленький кусочек торта с надписью «EAT ME», но он не изменил её роста [alice/en/c01/p025, alice/en/c01/p026]. Кроме того, Алиса ела кусочки гриба, которые заставляли её становиться то выше, то ниже [alice/en/c05/p048, alice/en/c05/ …" — grade 1: The answer mentions the DRINK ME bottle but says it made her grow (reference: it shrank her), and says the EAT ME cake did not change her height (reference: it made her grow). It correctly mentions the mushroom pieces causing her to grow taller or shorter, but omits the bottle in the White Rabbit's  …; evidence in the passages 0.75
- sv: "Alice drack ur en flaska märkt "DRINK ME", vilket fick henne att växa [alice/en/c04/p006]. Hon åt också en liten kaka märkt "EAT ME", men den fick henne inte att ändra storlek [alice/en/c01/p026]. Senare åt hon en bit av en svamp som fick henne att krympa [alice/en/c05/p053], och hon åt även en av flera små kakor som gjorde att hon krympte direkt [alice/en/c04/p034]." — grade 1: The answer mentions the DRINK ME bottle, EAT ME cake, mushroom, and pebble cakes, but it reverses the effects: the DRINK ME bottle made her shrink (not grow), and the EAT ME cake made her grow (not stay the same). It also omits the bottle in the White Rabbit's house.; evidence in the passages 0.75

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- en: "The baggage-camel describes sitting in a big square while men fired over their backs [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. The gun bullocks explain that they put all twenty yoke to the big gun to tug it across the level plain [jungle-book/en/c13/p060, jungle-book/en/c13/p062]. The troop-horse mentions that they are taught in riding school to lie down and let masters fire across them  …" — grade 1: The answer covers the camels, bullocks, and troop-horse, but omits the screw-gun mules and the elephant Two Tails, so part of the reference is missing.; evidence in the passages 0.33
- ru: "О способах ведения боя рассказывали верблюд, конь и волы. Верблюд описал, как они садились в большой квадрат, пока люди стреляли им по спинам [jungle-book/en/c13/p052, jungle-book/en/c13/p054], конь упомянул, что его учат ложиться в школе верховой езды [jungle-book/en/c13/p055], а волы рассказали о том, как они тянут большие пушки по равнине [jungle-book/en/c13/p062, jungle-book/en/c13/p059]." — grade 1: The answer mentions the camels sitting in a square, the horse (though it says he is taught to lie down rather than trusting his rider and lance), and the bullocks pulling the big guns. It omits the screw-gun mules climbing mountains and the elephant Two Tails being afraid.; evidence in the passages 0.33
- sv: "En kamel berättade att de satt ner i en stor kvadrat medan männen sköt över deras ryggar [jungle-book/en/c13/p054]. En trupphäst beskrev hur han går in bland skrikande män med knivar och håller sin position nära sin ryttare [jungle-book/en/c13/p039]. Två oxar (gun bullocks) förklarade att de använder stora kanoner och drar dem över den öppna slätten [jungle-book/en/c13/p060, jungle-book/en/c13/p06 …" — grade 1: The answer includes the camels sitting in a square, the troop-horse staying near his rider, and the bullocks pulling the big guns across the plain. It omits the screw-gun mules climbing mountains and the elephant Two Tails being afraid.; evidence in the passages 0.67

**oz-041** (multi-hop, correctness 0.50): Why must the Winged Monkeys obey whoever owns the Golden Cap? — reference: Their king's grandfather dropped Quelala into a river as a joke; Quelala's bride Gayelette, who had the cap made for him as a wedding present, spared the Monkeys only on condition that they obey the owner of the cap three times.

- en: "The Winged Monkeys must obey the owner of the Golden Cap because of a condition set by Gayelette, who spared them from being dropped in a river on the condition that they would ever after do three times the bidding of the owner of the Cap [oz/en/c15/p037]." — grade 1: The answer captures the key condition set by Gayelette that the Monkeys obey the cap's owner three times, but it misattributes the river-dropping to the Monkeys themselves rather than to Quelala, and omits that the cap was a wedding present made for Quelala.; evidence in the passages 0.50
- ru: "Летучие Обезьяны должны подчиняться владельцу Золотой Шапки из-за условий, установленных принцессой Gayelette. Она пообещала не бросать обезьян в реку при условии, что они будут трижды выполнять любые приказы владельца Золотой Шапки [oz/en/c15/p037]." — grade 1: The answer correctly states that Gayelette spared the monkeys on condition they obey the cap's owner three times. It omits the backstory about Quelala being dropped into the river as a joke by the king's grandfather, but the core condition is present.; evidence in the passages 0.50
- sv: "De bevingade aporna måste lyda ägaren av den gyllene mössan på grund av en förbannelse eller ett förtrollningsord som finns skrivet på mössans foder [oz/en/c15/p019, oz/en/c15/p040]. Genom att använda mössans charm kan ägaren kalla på aporna och ge dem tre order, vilka de sedan måste lyda [oz/en/c13/p039, oz/en/c15/p040]." — grade 1: The answer mentions the three orders and the cap's magic, but it attributes the obligation to a spell written on the cap's lining rather than to the correct backstory: the king's grandfather dropping Quelala in the river and Gayelette sparing the Monkeys on condition they obey the cap's owner three  …; evidence in the passages 1.00

**alice-003** (fact, correctness 0.67): What happened to Bill the Lizard when he climbed down the chimney of the White Rabbit's house? — reference: Alice gave him a sharp kick and he flew up out of the chimney like a sky-rocket.

- en: "Bill the Lizard was sent down the chimney by the Rabbit and was kicked by Alice, which caused him to be flustered and fly up like a sky-rocket [alice/en/c04/p025, alice/en/c04/p026, alice/en/c04/p028]. He was later found in the middle of a crowd of animals and birds, being held up by two guinea-pigs who were giving him something from a bottle [alice/en/c04/p034]." — grade 2: The answer states that Alice kicked Bill and he flew up like a sky-rocket, matching the reference. The extra details about the guinea-pigs do not contradict the reference.; evidence in the passages 1.00
- ru: "Когда Билль спускался по дымоходу, он был задет чем-то, что ударило его как «Jack-in-the-box», и он взлетел вверх как «sky-rocket» [alice/en/c04/p028]. После этого он был очень взволнован и не мог рассказать подробностей [alice/en/c04/p028]." — grade 1: The answer captures that Bill was hit and flew up like a sky-rocket, but it omits that Alice gave him a sharp kick (the cause), attributing it vaguely to 'something that hit him.' The core event is present but the key detail of Alice's kick is missing.; evidence in the passages 1.00
- sv: "När Bill kom ner genom skorstenen blev han flustrerad och berättade att något kom emot honom som en Jack-i-frågan, varpå han sköt upp som en himmelsraket [alice/en/c04/p028]. Han blev sedan hållen upp av två marsvin som gav honom något ur en flaska [alice/en/c04/p034]." — grade 1: The answer mentions Bill shooting up like a sky-rocket, but it omits that Alice gave him a sharp kick, and adds incorrect details (being flustered, guinea pigs holding him).; evidence in the passages 1.00

**alice-031** (multi-hop, correctness 0.67): Why is it always six o'clock at the Hatter's tea-table? — reference: When the Hatter sang at the Queen's concert, she shouted that he was murdering the time; since then Time will not do anything he asks, so it is always tea-time.

- en: "It is always six o'clock because the Hatter and the March Hare quarreled last March just before Time went mad [alice/en/c07/p048, alice/en/c07/p057]. Consequently, it is always tea-time, and they have no time to wash the tea-things between whiles [alice/en/c07/p059]." — grade 0: The answer gives a different explanation (quarrel with the March Hare and Time going mad) rather than the reference's reason (the Queen said he was murdering the time, so Time punishes him). It does mention it is always tea-time, but the causal explanation is wrong.; evidence in the passages 1.00
- ru: "Всегда шесть часов, потому что Шляпник поссорился с Временем в прошлом марте, и с тех пор Время ничего не делает по его просьбам [alice/en/c07/p057]. Из-за этого на чайном столе всегда стоит еда, так как у них нет времени мыть посуду между приемами [alice/en/c07/p059]." — grade 2: The answer correctly states that the Hatter quarreled with Time and since then Time does nothing he asks, which matches the reference. It omits the specific cause (singing at the Queen's concert and her accusation of murdering time), but the core explanation is present. The extra detail about not wa …; evidence in the passages 1.00
- sv: "Klockan är alltid sex eftersom Hattmakaren och Marsigubben bråkade med Tid förra mars, vilket gjorde att Tid inte längre gör något han blir ombedd att göra [alice/en/c07/p048, alice/en/c07/p057]. Detta innebär att det alltid är te-tid, och de har därför ingen tid att tvätta te-sakerna mellan varven [alice/en/c07/p059]." — grade 2: The answer captures the core reference: the Hatter quarreled with Time, so Time no longer does what he is asked, making it always tea-time. The reference's detail about singing at the Queen's concert and 'murdering the time' is replaced by a slightly different quarrel detail, but the essential expla …; evidence in the passages 1.00

**alice-035** (detail, correctness 0.67): How tall was Alice after she drank from the first bottle? — reference: Only ten inches high.

- en: "After drinking from the first bottle, Alice was now only ten inches high [alice/en/c01/p021, alice/en/c01/p022]." — grade 2: The answer states exactly what the reference states: Alice was only ten inches high after drinking from the first bottle.; evidence in the passages 1.00
- ru: "После того как Алиса выпила из первой бутылочки, она стала выше девяти футов [alice/en/c02/p005]." — grade 0: The reference says Alice became only ten inches high, while the answer says she became taller than nine feet, which contradicts the reference.; evidence in the passages 1.00
- sv: "Efter att ha druckit ur den första flaskan blev Alice endast tio tum hög [alice/en/c01/p021, alice/en/c01/p022]." — grade 2: The answer states that Alice became only ten inches high after drinking from the first bottle, matching the reference exactly in meaning.; evidence in the passages 1.00

### Unanswerable questions that `gemma-12b-qat` answered (4 of 27 queries)

- oz-054/en (How old was Dorothy when the cyclone carried her away?): Dorothy was a well-grown child for her age, but the passages do not state her specific age [oz/en/c03/p004].
- oz-054/sv (How old was Dorothy when the cyclone carried her away?): Passagen anger inte Dorothys exakta ålder, men den beskriver henne som ett välvuxet barn för sin ålder [oz/en/c03/p004].
- oz-056/ru (What was the Wizard's real name?): Волшебник на самом деле был обычным человеком, который называл себя Оз [oz/en/c16/p044, oz/en/c16/p060]. Он признался, что он не является великим волшебником, а просто обычный человек, который использовал различные уловки и трюки, чтобы казаться таковым [oz/en/c16/p044, oz/en/c16/p058].
- jungle-book-042/sv (How did Akela die?): Akela is described as a grim old wolf who has led the Pack for twelve seasons [jungle-book/en/c01/p119, jungle-book/en/c01/p120, jungle-book/en/c01/p136]. He is currently referred to as the Dead Wolf because he missed his kill [jungle-book/en/c01/p118].

### Largest correctness losses of `closed-book-gemma-12b-qat` against `gemma-12b-qat`

**alice-002** (fact, -1.00): What did Alice first take the Mouse in the pool for?

- en: "Alice first took the Mouse into the pool to help him out of the water. She reached out her hand to him, and he took it, and she pulled him out." — grade 0: The answer describes Alice helping the Mouse out of the water, but the reference asks what she mistook the Mouse for (a walrus or hippopotamus). The answer does not mention this at all.
- ru: "Алиса сначала приняла Мышь за маленького человека. Она даже попыталась предложить Мыши чай, когда та начала говорить." — grade 0: The reference says Alice first took the Mouse for a walrus or a hippopotamus, but the answer says she took it for a little person, which contradicts the reference.
- sv: "Alice trodde först att musen var en liten människa som hade blivit förvandlad till en mus. Hon undrade om den hade blivit förvandlad av någon som använde magi." — grade 0: The reference says Alice first thought the Mouse was a walrus or a hippopotamus; the answer instead says she thought it was a little human transformed into a mouse, which contradicts the reference.

**alice-007** (fact, -1.00): What riddle did the Hatter ask Alice at the tea-party?

- en: "The Hatter does not ask Alice a riddle at the tea-party; instead, he asks her to guess what she is supposed to do next, and they engage in various nonsensical conversations about time and tea." — grade 0: The answer denies that the Hatter asks a riddle and gives a different, incorrect description, contradicting the reference riddle about the raven and writing-desk.
- ru: "Шляпник загадал Алисе загадку: «Сколько раз в день нужно вымыть руки?». Когда Алиса не смогла ответить, он сказал, что она должна была ответить «всё время»." — grade 0: The answer gives a different riddle ("How many times a day should you wash your hands?") instead of the reference riddle "Why is a raven like a writing-desk?", so it contradicts the reference.
- sv: "Hattmakaren ställde inte en gåta till Alice, utan han ställde frågor som Alice inte kunde svara på, såsom" — grade 0: The answer denies that the Hatter posed a riddle, contradicting the reference which states the riddle 'Why is a raven like a writing-desk?'.

**alice-008** (fact, -1.00): According to the Queen, what is a Mock Turtle?

- en: "The Queen does not provide a specific definition of a Mock Turtle, but the Mock Turtle itself explains that it is a creature that is 'mock' because it is not a real turtle. It describes its existence as a sort of tragic, culinary fate." — grade 0: The reference says the Queen defines a Mock Turtle as the thing Mock Turtle Soup is made from. The answer says the Queen gives no definition and instead attributes an explanation to the Mock Turtle, so it misses and effectively contradicts the reference.
- ru: "В книге «Алиса в Стране чудес» нет упоминания о Черепахе Квази." — refused
- sv: "Boken innehåller ingen information om vad en Falsk sköldpadda är enligt drottningen." — refused

**alice-011** (fact, -1.00): What rule did the King read out to send Alice out of the court?

- en: "The King did not read out a specific rule to send Alice out; rather, the Queen of Hearts ordered her execution, and the King eventually declared the trial over. Alice was not sent out by a specific rule, but rather by the chaotic conclusion of the trial." — grade 0: The answer denies that a rule was read and gives a different account, contradicting the reference which states Rule Forty-two was read out.
- ru: "Король не зачитывал никакого конкретного правила для выселения Алисы; вместо этого он просто приказал ей немедленно покинуть суд, когда она начала вести себя непочтительно и не могла ответить на его вопросы." — grade 0: The answer says the King did not read any specific rule and instead just ordered Alice to leave, which contradicts the reference that he read Rule Forty-two about persons more than a mile high leaving the court.
- sv: "Kungen läste inte upp en specifik regel för att skicka bort henne, utan Alice blev istället bortvisad eftersom hon inte kunde svara på frågorna eller förstå rättegångens gång. När hon blev förvirrad och tystnade, lät han henne lämna platsen." — grade 0: The answer denies that the king read a specific rule and gives a different explanation, contradicting the reference (Rule Forty-two: all persons more than a mile high to leave the court).

**alice-015** (fact, -1.00): How did the pool of tears come about?

- en: "The pool of tears was created because the Mock Turtle was weeping for his lost children. He had been weeping for so long that his tears formed a large pool." — grade 0: The answer attributes the pool of tears to the Mock Turtle weeping for his lost children, which contradicts the reference where Alice's own tears formed the pool after she grew nine feet tall.
- ru: "В книге «Удивительный волшебник из страны Оз» нет упоминания об озере слез." — refused
- sv: "Boken innehåller ingen information om hur tårsjön uppstod." — refused

### Problems (fallbacks of retrieval, answer and judge)

- `gemma-12b-qat` alice-043/sv: answer: The answer is not valid JSON for the schema: Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. Path: $.citations[34] \| LineNumber: 37 \| BytePositionInLine: 21.

## Conclusion

Test, 89 questions × en/ru/sv, judge `deepseek-flash`. Gemma 4 12B QAT answers as correctly as the cloud default (0.90 [0.86, 0.94]; that run was judged by Haiku), but refuses fewer unanswerable questions (0.85), cites 23 ids that were not in the passages and takes ~15 s per answer with two parallel slots on the 8 GB laptop GPU. It is the local answer model. Closed-book it knows almost nothing (0.15) and refuses half of the answerable questions.

## Effective configurations

`gemma-12b-qat`:

```json
{
  "name": "gemma-12b-qat",
  "description": "RAG answer by Gemma 4 12B QAT (LM Studio), 2000-token context in rank order.",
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
    "profile": "gemma-12b-qat",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank"
  }
}
```

`closed-book-gemma-12b-qat`:

```json
{
  "name": "closed-book-gemma-12b-qat",
  "description": "Closed-book baseline: Gemma 4 12B QAT (LM Studio) answers from memory, no passages.",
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
    "profile": "gemma-12b-qat",
    "prompt": "answer-closed-book.v1"
  }
}
```

