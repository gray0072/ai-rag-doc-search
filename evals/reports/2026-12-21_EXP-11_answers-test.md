# EXP-11 — answers-test

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `3ed22c9+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 52 questions (47 answerable, 5 unanswerable), 104 queries in ru, sv; books alice, jungle-book |
| Judge | claude-haiku (`anthropic/claude-haiku-5.5`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |
| Baseline | `en` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 6 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context) | Retrieval |
|---|---|---|---|---|---|
| `en` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `translate` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; query translate-to-en deepseek-flash; rerank llm deepseek-flash @20 |
| `native` | rag | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `answer.v1` | 10 / 2,000 / rank | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | names | context-recall |
|---|---|---|---|---|---|---|---|---|---|---|
| `en` | **0.92 [0.86, 0.97]** | **0.87 [0.78, 0.95]** | 0.97 [0.93, 0.99] | 0.97 [0.95, 0.99] | 0.87 [0.79, 0.94] | 0.90 [0.70, 1.00] | 0.02 [0.00, 0.05] | 0.98 [0.95, 1.00] | 0.76 [0.63, 0.88] | 0.89 [0.81, 0.96] |
| `translate` | 0.91 [0.85, 0.97] | 0.86 [0.77, 0.95] | **0.99 [0.97, 1.00]** | **0.99 [0.99, 1.00]** | **0.88 [0.81, 0.95]** | 0.90 [0.70, 1.00] | **0.01 [0.00, 0.03]** | 0.96 [0.92, 0.99] | **0.79 [0.67, 0.89]** | **0.93 [0.88, 0.98]** |
| `native` | 0.84 [0.74, 0.91] | 0.73 [0.61, 0.85] | **0.99 [0.98, 1.00]** | 0.97 [0.94, 0.99] | 0.00 [0.00, 0.00] | **1.00 [1.00, 1.00]** | 0.02 [0.00, 0.05] | **0.99 [0.97, 1.00]** | 0.70 [0.57, 0.84] | 0.00 [0.00, 0.00] |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side). Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `en` | 0 | 0 | 0 | 0 | 0 | 7.7 / 1,840 | 2,401 / 120 | 895 / 2175 ms | 901 / 2597 ms | 0.0147 | 0.0135 (18%) |
| `translate` | 0 | 0 | 0 | 0 | 0 | 7.8 / 1,833 | 2,404 / 119 | 1045 / 1930 ms | 1056 / 1932 ms | 0.0147 | 0.0135 (19%) |
| `native` | 0 | 0 | 0 | 0 | 0 | 7.9 / 1,869 | 2,621 / 131 | 1122 / 2160 ms | 1954 / 3088 ms | 0.0160 | 0.0151 (14%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `en` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,034 | 1,034 | 0 | 0 | no price |
| `en` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 209 | 141 | 163,648 | 8,739 | 0.009495 USD |
| `en` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 185 | 73 | 255,081 | 17,379 | 0.034198 USD |
| `translate` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,034 | 1,034 | 0 | 0 | no price |
| `translate` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 313 | 217 | 231,088 | 11,547 | 0.012959 USD |
| `translate` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 187 | 33 | 352,351 | 22,624 | 0.046547 USD |
| `native` | gemini-embedding | `google/gemini-embedding-001` | embedding | 2,702 | 2,702 | 0 | 0 | no price |
| `native` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 213 | 0 | 848,951 | 20,218 | 0.03968 USD |
| `native` | claude-haiku | `anthropic/claude-haiku-5.5` | chat | 184 | 1 | 381,058 | 27,550 | 0.051881 USD |

## Paired comparison with `en`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `translate` | -0.01 [-0.05, +0.04] | +0.02 [-0.01, +0.06] | +0.01 [-0.04, +0.07] | 0.00 [0.00, 0.00] | -0.01 [-0.03, 0.00] |
| `native` | -0.09 [-0.15, -0.03] | +0.02 [0.00, +0.05] | -0.87 [-0.94, -0.79] | +0.10 [0.00, +0.30] | 0.00 [0.00, 0.00] |

## Per language

| Run | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|
| `en` | 0.93 | 0.98 | 1.00 | 0.73 | 0.91 | 0.95 | 0.96 | 0.77 |
| `translate` | 0.91 | 1.00 | 0.98 | 0.82 | 0.91 | 0.98 | 0.94 | 0.73 |
| `native` | 0.82 | 0.99 | 1.00 | 0.65 | 0.85 | 1.00 | 0.98 | 0.74 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (19) | paraphrase (8) | aggregation (8) | multi-hop (5) | unanswerable (5) | detail (5) | cross-book (2) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.96 | 0.88 | 0.81 | 1.00 | 0.90 | 0.90 | 1.00 |
| `translate` | 0.96 | 0.81 | 0.78 | 1.00 | 0.90 | 1.00 | 1.00 |
| `native` | 0.91 | 0.81 | 0.75 | 0.90 | 1.00 | 0.60 | 1.00 |

## Failures

### Worst answerable questions of `en`

**alice-023** (paraphrase, correctness 0.00): Which herb, according to the Duchess, sours people's temper? — reference: Camomile, which makes them bitter.

- ru: "В приведённых отрывках Герцогиня не говорит о траве, которая портит характер. Алиса сама рассуждает, что перец делает людей вспыльчивыми, уксус — кислыми, а ромашка — горькими [alice/en/c09/p003]." — refused; evidence in the passages 1.00
- sv: "Hertiginnan säger att vinäger gör folk sura [alice/en/c09/p003]." — grade 0: The reference says the herb is camomile, which makes people bitter. The answer names vinegar as the thing that makes people sour, which is a different item and contradicts the reference.; evidence in the passages 1.00

**alice-028** (aggregation, correctness 0.50): What did Alice eat or drink in Wonderland that changed her size? — reference: The “DRINK ME” bottle (shrank), the “EAT ME” cake (grew), a bottle in the White Rabbit's house (grew), the little cakes made of pebbles (shrank), and pieces of the Caterpillar's mushroom (either way).

- ru: "Алиса выпила из бутылки с надписью «DRINK ME», и после этого стала ростом всего десять дюймов [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p022]. Она также съела маленький пирожок с надписью «EAT ME», но сначала осталась того же размера [alice/en/c01/p025, alice/en/c01/p026]. Кроме того, она ела кусочки гриба: от одного бока она становилась выше, от другого — ниже [alice/en/c05/p048, alice/ …" — grade 1: The answer correctly covers the DRINK ME bottle (shrinking), the EAT ME cake, and the mushroom pieces changing height in either direction, matching the reference. It omits the White Rabbit's bottle (which grew her) and the pebble cakes (which shrank her), so it is only partly complete.; evidence in the passages 0.50
- sv: "Alice drack ur en liten flaska märkt "DRINK ME" och åt sedan en liten kaka märkt "EAT ME" [alice/en/c01/p015, alice/en/c01/p025]. Hon åt också en av småstenarna som förvandlats till kakor och började då krympa [alice/en/c04/p033, alice/en/c04/p034]. Hon åt dessutom bitar av svampen som Caterpillar pekat ut, vilket fick henne att krympa och växa [alice/en/c05/p048, alice/en/c05/p052, alice/en/c05/p …" — grade 1: The answer covers the DRINK ME bottle (shrink), the EAT ME cake (grow), the pebble-cakes (shrink), and the Caterpillar's mushroom (either way), matching most of the reference. It omits the bottle in the White Rabbit's house that made her grow, so it is not fully complete.; evidence in the passages 0.75

**alice-036** (detail, correctness 0.50): How deep was the pool of tears? — reference: About four inches deep.

- ru: "Озеро слёз было около четырёх дюймов глубиной и доходило до половины зала [alice/en/c02/p007]." — grade 2: The answer states the lake of tears was about four inches deep, matching the reference; the added detail about reaching halfway up the hall is extra and does not contradict the reference.; evidence in the passages 1.00
- sv: "Passagerna säger inte hur djup tårsjön var; de nämner bara att Alice var upp till hakan i den och att hon grät den när hon var nio fot lång [alice/en/c02/p016]." — refused; evidence in the passages 0.00

**jungle-book-013** (fact, correctness 0.50): Where did the great review take place, and whom was the Viceroy receiving there? — reference: At Rawal Pindi; the Viceroy of India was receiving a visit from the Amir of Afghanistan.

- ru: "Великий парад всех тридцати тысяч человек был проведён после обеда, и Вайксен с рассказчиком сидели близко к вице-королю и эмиру Афганистана [jungle-book/en/c13/p140]. Вице-король принимал эмира Афганистана [jungle-book/en/c13/p140]." — grade 1: The answer correctly identifies that the Viceroy received the Amir of Afghanistan, but it omits the location, Rawal Pindi, which the reference includes as a required part of the answer.; evidence in the passages 0.00
- sv: "Passagerna anger inte var paraden ägde rum, men de säger att vicekungen tog emot Amir av Afghanistan där [jungle-book/en/c13/p140]." — grade 1: The answer correctly identifies that the Viceroy received the Amir of Afghanistan, but it fails to state the location (Rawal Pindi) and wrongly claims the passages do not specify where the parade took place, so it is only partly correct.; evidence in the passages 0.00

**jungle-book-028** (aggregation, correctness 0.50): Whom did Kotick ask for a safe island before he found one? — reference: A sea lion at Sea Lion's Neck, the walrus Sea Vitch, and at last the Sea Cows, whom he followed.

- ru: "Котик спрашивал у морского льва, который посоветовал ему отправиться на остров Моржа и поговорить с Си Витчем [jungle-book/en/c07/p052]. Си Витч в свою очередь велел ему спросить Морскую Корову [jungle-book/en/c07/p062]. Также он расспрашивал старого альбатроса, который советовал остров Кергелен [jungle-book/en/c07/p069]." — grade 1: The answer mentions the sea lion, the walrus Sea Vitch, and the Sea Cow, matching most of the reference. However, it adds an old albatross advising Kerguelen, which is not in the reference, and it does not clearly state that Kotik finally followed the Sea Cows to the island. The core chain is presen …; evidence in the passages 0.67
- sv: "Kotick frågade sjölejonet om det fanns någon sådan ö, och sjölejonet svarade att han inte hade hittat någon på tjugo år och skickade Kotick till valrossen Sea Vitch [jungle-book/en/c07/p050, jungle-book/en/c07/p051, jungle-book/en/c07/p052]. Han frågade också Sea Vitch, som först sa åt honom att gå och leta själv och sedan hänvisade honom till Sea Cow [jungle-book/en/c07/p058, jungle-book/en/c07/p …" — grade 1: The answer correctly names the sea lion and the walrus Sea Vitch as those Kotick asked, matching the reference. It omits the final step where he followed the Sea Cows, which is a missing part of the reference, though it mentions Sea Cow as the referral.; evidence in the passages 0.67

**jungle-book-029** (aggregation, correctness 0.50): Which animals of the camp told how they behave in battle? — reference: The screw-gun mules climb mountains, the troop-horse trusts his rider and his lance, the bullocks pull the big guns across the plain, the elephant Two Tails is afraid because he can see what will happen, and the camels sit down in a square.

- ru: "О том, как они ведут себя в бою, рассказывали верблюд, который садился в квадрат и ждал, пока через него стреляют [jungle-book/en/c13/p052, jungle-book/en/c13/p054, jungle-book/en/c13/p056], и быки, которые впрягаются в большое орудие и тянут его по равнине, а во время обстрела пасутся [jungle-book/en/c13/p060, jungle-book/en/c13/p062, jungle-book/en/c13/p064]. Также о своём способе говорил конь,  …" — grade 1: The answer mentions the camel sitting in a square, the bullocks pulling big guns across the plain, and the horse trusting its rider, which match parts of the reference. However, it omits the screw-gun mules climbing mountains and the elephant Two Tails being afraid, and it adds a questionable detail …; evidence in the passages 0.33
- sv: "Kamelen berättade att de satt ner i en stor fyrkant medan männen sköt över deras ryggar [jungle-book/en/c13/p052, jungle-book/en/c13/p054]. Dragoxarna sade att de spänner tjugo par för den stora kanonen när Two Tails trumpetar och drar den över slätten [jungle-book/en/c13/p060, jungle-book/en/c13/p062]. Även mulan Billy och trupphästen beskrev hur de lyder och går in bland män med knivar [jungle-b …" — grade 1: The answer covers the camels sitting in a square, the bullocks pulling the big guns across the plain, and the troop-horse, but it omits the screw-gun mules climbing mountains and the elephant Two Tails being afraid; it also mentions Billy the mule without the screw-gun mule detail and adds Two Tails …; evidence in the passages 0.67

**alice-015** (fact, correctness 0.75): How did the pool of tears come about? — reference: Alice, nine feet tall in the hall, cried so much that her tears made a pool about four inches deep.

- ru: "Озеро слез возникло из слез, которые Алиса выплакала, когда была ростом девять футов. [alice/en/c02/p016] Алиса жалеет, что так много плакала, и предполагает, что теперь ее ждет наказание — утонуть в собственных слезах. [alice/en/c02/p017]" — grade 1: The answer correctly states that the lake of tears came from Alice's tears when she was nine feet tall. It omits the detail about the pool being about four inches deep and adds a speculative claim about drowning, which is not in the reference but does not directly contradict the core explanation.; evidence in the passages 0.00
- sv: "Tårsjön var den pöl av tårar som Alice hade gråtit när hon var nio fot lång [alice/en/c02/p016]. Hon önskade att hon inte hade gråtit så mycket, eftersom hon nu fruktade att drunkna i sina egna tårar [alice/en/c02/p017]." — grade 2: The answer correctly identifies that the tear pool came from Alice crying while nine feet tall, matching the reference. It omits the detail about the pool being about four inches deep, but that is a minor omission and nothing contradicts the reference.; evidence in the passages 0.00

### Unanswerable questions that `en` answered (1 of 10 queries)

- jungle-book-042/sv (How did Akela die?): Akela dog, men han missade sitt byte och var därför kallad den Döda Vargen, och Shere Khan hånade honom som en tandlös dåre som var dömd att dö [jungle-book/en/c01/p118, jungle-book/en/c01/p121]. Han erbjöd sig att dö utan kamp för att rädda manvalpen, och Mowgli förklarade att Akela går fri och att …

### Largest correctness losses of `translate` against `en`

**alice-019** (paraphrase, -0.50): Why did the hurrying rabbit fear for his life when he could not find his things?

- ru: "Кролик боялся, что Герцогиня велит его казнить, если он заставил её ждать: он бормотал «The Duchess! The Duchess! Oh my dear paws! Oh my fur and whiskers! She’ll get me executed, as sure as ferrets are ferrets!» [alice/en/c04/p001]. В другой раз он говорил: «Oh! the Duchess, the Duchess! Oh! won’t she be savage if I’ve kept her waiting!» [alice/en/c02/p008]." — grade 1: The answer says the rabbit feared the Duchess would have him executed, which matches the reference's core claim. However, it attributes the fear to keeping the Duchess waiting rather than to losing her fan and gloves, which the reference states as the cause. The answer is therefore partly correct, m …; evidence in the passages 1.00
- sv: "Kaninen fruktade att hertiginnan skulle låta avrätta honom om han inte hittade sina saker, och han muttrade att hon skulle få honom avrättad [alice/en/c04/p001]. Han var också rädd att hertiginnan skulle bli rasande om han höll henne väntande [alice/en/c02/p008]." — grade 1: The answer correctly states the rabbit feared execution by the Duchess for not finding his things and mentions her anger, matching the reference's core claim. However, it does not specify that the lost items were the Duchess's fan and gloves, so it is only partly complete.; evidence in the passages 1.00

**alice-003** (fact, -0.25): What happened to Bill the Lizard when he climbed down the chimney of the White Rabbit's house?

- sv: "Alice sparkade till Bill när han klättrade i skorstenen, och sedan hördes en kör av röster som ropade "There goes Bill!" [alice/en/c04/p026, alice/en/c04/p027]. Bill sade själv att något kom emot honom som en Jack-in-the-box och att han for upp som en sky-rocket [alice/en/c04/p028]. Senare hölls den lilla ödlan Bill upp av två marsvin som gav honom något ur en flaska [alice/en/c04/p034]." — grade 1: The answer correctly mentions Alice kicking Bill and him flying up like a sky-rocket, matching the reference's core events. However, it garbles the sequence by attributing the sky-rocket image to Bill's own description and adds unrelated details (Jack-in-the-box, guinea pigs, bottle) that go beyond  …; evidence in the passages 1.00

**alice-014** (fact, -0.25): Why did the Pigeon take Alice for a serpent?

- sv: "Duvan trodde att Alice var en orm eftersom hon hade en sådan lång hals, och duvan hade aldrig sett en liten flicka med en sådan hals [alice/en/c05/p072]. Duvan antog också att Alice letade efter ägg, eftersom ormar gör det [alice/en/c05/p075]." — grade 1: The answer captures the long neck that made the pigeon think Alice was a serpent, but it omits the reference's point that Alice admitted to having eaten eggs; instead it adds that the pigeon assumed she was looking for eggs, which is a related but different framing. Part of the reference is present  …; evidence in the passages 1.00

**alice-028** (aggregation, -0.25): What did Alice eat or drink in Wonderland that changed her size?

- ru: "Алиса съела кусочек пирожного с надписью «EAT ME», но осталась того же размера [alice/en/c01/p025, alice/en/c01/p026]. Она выпила из бутылочки с надписью «DRINK ME» [alice/en/c01/p015, alice/en/c01/p017]. От гриба с одной стороны она становилась выше, а с другой — ниже [alice/en/c05/p048, alice/en/c05/p052, alice/en/c05/p053]. Также она съела одно из камешков-пирожных и начала уменьшаться [alice/e …" — grade 0: The answer claims that eating the 'EAT ME' cake left Alice the same size, contradicting the reference where the cake made her grow. It does correctly mention the DRINK ME bottle (shrinking), the mushroom (either way), and the pebble cakes (shrinking), but omits the bottle in the White Rabbit's house …; evidence in the passages 1.00
- sv: "Alice drack ur en flaska märkt "DRINK ME" och åt sedan en liten kaka märkt "EAT ME", men efter kakan förblev hon först samma storlek och åt sedan upp resten av den [alice/en/c01/p015, alice/en/c01/p017, alice/en/c01/p025, alice/en/c01/p026, alice/en/c01/p027]. Senare åt hon en av kakorna som stenarna förvandlats till och började genast krympa [alice/en/c04/p033, alice/en/c04/p034]. Hon åt också bi …" — grade 1: The answer correctly identifies the DRINK ME bottle (shrinking), the EAT ME cake, the pebble cakes (shrinking), and the mushroom pieces (either way). It omits the bottle in the White Rabbit's house that made her grow, so it is only partly complete, though nothing stated contradicts the reference.; evidence in the passages 1.00

**jungle-book-015** (fact, -0.25): What did Mowgli do with Shere Khan's skin?

- ru: "Маугли снял шкуру с убитого Шерхана, чтобы его слово было сдержано [jungle-book/en/c05/p073, jungle-book/en/c05/p074, jungle-book/en/c05/p105]. Затем он принёс шкуру к Советной скале и плясал на ней, распевая песню [jungle-book/en/c05/p109, jungle-book/en/c06/p001, jungle-book/en/c06/p002]." — grade 1: The answer says Mowgli took Shere Khan's skin and brought it to the Council Rock, which matches part of the reference. However, it omits that he spread it on Akela's flat stone and pegged it with bamboo slivers, and instead adds that he danced on it, which is not in the reference.; evidence in the passages 0.00

### Largest correctness losses of `native` against `en`

**alice-037** (detail, -1.00): What name was engraved on the brass plate on the White Rabbit's door?

- ru: "На медной дощечке на двери было выгравировано «Б. Кролик». [alice/ru/c04/p008]" — grade 0: The reference says the engraved name was 'W. RABBIT', while the answer gives 'Б. Кролик' (B. Krolik, i.e. 'B. Rabbit') and says the plate was copper rather than brass. The initial and surname differ from the reference, so the answer is wrong on the key detail.; evidence in the passages 0.00
- sv: "På mässingsplattan på dörren stod namnet DEN v. KANINEN [alice/sv/c04/p003]." — grade 0: The reference says the engraved name was 'W. RABBIT', while the answer gives 'DEN v. KANINEN', which is a different name and contradicts the reference.; evidence in the passages 0.00

**alice-019** (paraphrase, -0.50): Why did the hurrying rabbit fear for his life when he could not find his things?

- ru: "Кролик боялся, что Герцогиня велит его казнить, и потому тревожился о своих пропавших вещах [alice/ru/c04/p002]. Он также говорил, что Герцогиня «озвереет», если он задержится [alice/ru/c02/p015]." — grade 1: The answer says the rabbit feared the Duchess would have him executed, which matches the reference's core point. However, it omits the specific lost items (the Duchess's fan and gloves) that the reference identifies as the cause, so the answer is only partly complete.; evidence in the passages 0.00
- sv: "Kaninen muttrade att hertiginnan skulle låta avrätta honom om han inte hittade det han tappat [alice/sv/c04/p001]. Han var också rädd för att hertiginnan skulle bli rasande om hon fick vänta [alice/sv/c02/p010]." — grade 1: The answer states the core reason: the rabbit feared the Duchess would have him executed if he didn't find what he lost. It omits that the lost items were the fan and gloves, which is a missing detail, but nothing contradicts the reference. The added point about her getting angry if she waited is co …; evidence in the passages 0.00

**alice-036** (detail, -0.50): How deep was the pool of tears?

- ru: "Озеро слез было глубиной в восемь вершков [alice/ru/c02/p012]." — grade 0: The reference says the lake was about four inches deep; the answer says eight vershoks. A vershok is about 1.75 inches, so eight vershoks is roughly 14 inches, which contradicts the reference.; evidence in the passages 0.00
- sv: "Passagerna säger inte hur djup tårsjön var; de nämner bara att Alice låg ända till hakan i saltvatten och att hon hade gråtit en stor flod av tårar som rann längs salsgolvet [alice/sv/c02/p025, alice/sv/c02/p009]." — refused; evidence in the passages 0.00

**jungle-book-015** (fact, -0.50): What did Mowgli do with Shere Khan's skin?

- ru: "Маугли снял шкуру с Шер Хана, и это заняло у него с волками целый час, а закончили они уже в сумерках [jungle-book/ru/c05/p087, jungle-book/ru/c05/p101]. Он велел спрятать шкуру и отвести буйволов домой [jungle-book/ru/c05/p102], а затем взял шкуру и ушёл из деревни, не причинив ей вреда [jungle-book/ru/c05/p121]. Позже он принёс шкуру к Скале Совета, где плясал на ней и пел песню [jungle-book/ru/ …" — grade 1: The answer says Mowgli took the skin to the Council Rock, which matches part of the reference, but it wrongly says he danced and sang on it instead of spreading it on the flat stone and pegging it down with bamboo slivers. It also misses the pegging detail.; evidence in the passages 0.00
- sv: "Mowgli lovade att breda ut Shere Khans hud på Rådsklippan [jungle-book/sv/c01/p179]. Han kom med huden till Rådsklippan och vargmor såg den [jungle-book/sv/c05/p126, jungle-book/sv/c05/p127], och han dansade på huden där [jungle-book/sv/c06/p001, jungle-book/sv/c06/p023]." — grade 1: The answer says Mowgli spread Shere Khan's skin on the Council Rock, which matches part of the reference. It omits the detail of pegging it down with four bamboo slivers on Akela's flat stone, and adds a claim about dancing on the skin that is not in the reference.; evidence in the passages 0.00

**jungle-book-027** (aggregation, -0.50): What did the monkeys do to amuse themselves in the ruined city?

- ru: "Обезьяны носились вверх и вниз по террасам королевского сада, раскачивали кусты роз и апельсиновые деревья, забавляясь тем, как с них падают цветы и плоды [jungle-book/ru/c03/p118]. Они также исследовали проходы, тёмные коридоры и маленькие комнаты дворца, дрались, кричали и внезапно затевали игры [jungle-book/ru/c03/p118]. Кроме того, они танцевали, пели нелепые песни и дергали друг друга за хвос …" — grade 1: The answer correctly mentions shaking rose and orange trees for amusement, which matches part of the reference. It omits the council chamber flea-scratching and collecting plaster and bricks, and adds details (running on terraces, dancing, singing, pulling tails) not in the reference, so it is only  …; evidence in the passages 0.00
- sv: "Aporna satt i ring i förhallen till kungens konseljsal och klade sig efter loppor och låtsades vara människor, och de rände in och ut i de taklösa husen och samlade gipsstycken och ornamentsspillror [jungle-book/sv/c03/p121]. De undersökte gångar, tunnlar och mörka rum, drack vid brunnarna och smutsade ned vattnet, slogs och blev sams igen och skrek att ingen i djungeln var så vis och god som Band …" — grade 1: The answer captures the flea-scratching in the council chamber and the collecting of plaster/ornament fragments, which match the reference, but omits the shaking of rose and orange trees for sport and adds other activities (drinking at wells, dancing, singing) not in the reference; the core points a …; evidence in the passages 0.00

## Conclusion

- Confirms dev: **answers from the translations are worse**, correctness −0.09 [−0.15, −0.03] (ru 0.93 → 0.82, sv 0.91 → 0.85), with the same faithfulness: the answers follow the translation, the golden set follows the original.
- `translate-to-en` brings more evidence into the passages (context recall 0.89 → 0.93) but the same correctness (−0.01 [−0.05, +0.04]): the answer model already found the answer.
- The language checks that failed (en 2, translate 3 of 200) are Swedish answers that quote an English phrase of the book: a detector limit, not a wrong language.
- Default for ru and sv questions stays: the English original with the multilingual embedding, the question as asked.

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

`translate`:

```json
{
  "name": "translate",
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
      "method": "translate-to-en",
      "profile": "deepseek-flash",
      "prompt": "query-translate-to-en.v1",
      "count": 1,
      "original": false,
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

