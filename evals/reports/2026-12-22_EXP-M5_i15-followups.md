# EXP-M5 — i15-followups

| | |
|---|---|
| Date | 2026-12-22 |
| Commit | `8d83d58+dirty` |
| Follow-ups | `evals/datasets/followups.jsonl`, file hash `d14edcc4d266`: 15 follow-ups on dev golden questions, 45 queries in en, ru, sv |
| Evidence | golden set v1, file hash `ded43441ae0f`: each follow-up is scored by the evidence of its golden question |
| Retrieval | `recommended` (configuration below), the same evaluator as `lab eval retrieval` |
| Rewrite | `QuestionCondenser` of the service: profile `deepseek-flash` (`deepseek/deepseek-v4.1-flash-1017`), prompt `query-condense.v1`, temperature 0, the follow-up's history in its language |
| Runs | `raw`: the follow-up as asked; `rewrite`: its rewrite (the follow-up when the rewrite kept it or failed); `golden`: the golden question (upper bound) |
| Statistics | mean over follow-ups, 95% bootstrap CI, 1000 resamples; paired differences on the same follow-ups |

## Hypothesis

Written before the run (spec 09 §4, I15 plan): Raw follow-ups lose most of the recall of the golden questions; rewrites are within 0.05 of the golden questions (recall@B2000 and MRR).

## Results

Mean [95% CI].

| Language | recall@B2000 raw | recall@B2000 rewrite | recall@B2000 golden | mrr raw | mrr rewrite | mrr golden |
|---|---|---|---|---|---|---|
| all | 0.84 [0.67, 1.00] | 0.84 [0.67, 1.00] | 0.87 [0.73, 1.00] | 0.79 [0.61, 0.94] | 0.84 [0.66, 0.99] | 0.85 [0.70, 0.99] |
| en | 0.83 [0.67, 1.00] | 0.86 [0.69, 1.00] | 0.87 [0.67, 1.00] | 0.83 [0.66, 1.00] | 0.88 [0.69, 1.00] | 0.84 [0.68, 1.00] |
| ru | 0.83 [0.67, 1.00] | 0.83 [0.67, 1.00] | 0.87 [0.67, 1.00] | 0.82 [0.63, 1.00] | 0.78 [0.58, 0.97] | 0.87 [0.68, 1.00] |
| sv | 0.86 [0.69, 1.00] | 0.83 [0.67, 1.00] | 0.89 [0.73, 1.00] | 0.73 [0.53, 0.93] | 0.87 [0.68, 1.00] | 0.85 [0.68, 1.00] |

## Paired differences

Against the golden question, on the same follow-ups, 95% CI; "no difference" when the interval contains 0.

| Language | Metric | rewrite − golden | Verdict | raw − golden | Verdict |
|---|---|---|---|---|---|
| all | recall@B2000 | -0.033 [-0.122, +0.044] | no difference | -0.033 [-0.122, +0.044] | no difference |
| all | mrr | -0.012 [-0.069, +0.046] | no difference | -0.060 [-0.152, +0.007] | no difference |
| en | recall@B2000 | -0.011 [-0.100, +0.067] | no difference | -0.033 [-0.100, 0.000] | no difference |
| en | mrr | +0.034 [-0.003, +0.102] | no difference | -0.011 [-0.134, +0.099] | no difference |
| ru | recall@B2000 | -0.033 [-0.100, 0.000] | no difference | -0.033 [-0.100, 0.000] | no difference |
| ru | mrr | -0.090 [-0.233, 0.000] | no difference | -0.053 [-0.167, +0.008] | no difference |
| sv | recall@B2000 | -0.056 [-0.244, +0.133] | no difference | -0.033 [-0.200, +0.167] | no difference |
| sv | mrr | +0.021 [-0.083, +0.167] | no difference | -0.116 [-0.260, -0.016] | worse |

## Hypothesis check

"Lose most of the recall": raw keeps less than half of the golden recall@B2000. "Within 0.05": the mean of rewrite − golden is at least −0.05 (the CI shows how sure that is with 15 follow-ups).

| Language | raw / golden recall@B2000 | Raw loses most | rewrite − golden recall@B2000 | rewrite − golden mrr | Rewrite within 0.05 |
|---|---:|---|---|---|---|
| all | 0.96 | no | -0.033 [-0.122, +0.044] | -0.012 [-0.069, +0.046] | yes |
| en | 0.96 | no | -0.011 [-0.100, +0.067] | +0.034 [-0.003, +0.102] | yes |
| ru | 0.96 | no | -0.033 [-0.100, 0.000] | -0.090 [-0.233, 0.000] | no |
| sv | 0.96 | no | -0.056 [-0.244, +0.133] | +0.021 [-0.083, +0.167] | no |

## Rewrites

Every follow-up with its rewrite and the golden question; the last column is recall@B2000 of raw / rewrite / golden. *kept*: the rewrite returned the follow-up unchanged.

| Follow-up | Lang | Asked | Rewrite | Golden question | Recall |
|---|---|---|---|---|---|
| fu-01 (oz-002) | en | And why did his own axe keep cutting him? | Why did the Tin Woodman's own axe keep cutting him? | Why did the Tin Woodman's own axe keep cutting off parts of his body? | 1.00 / 1.00 / 1.00 |
| fu-01 (oz-002) | ru | А почему его же топор постоянно его рубил? | *failed*: "question" is empty | Почему топор Железного Дровосека постоянно отрубал ему части тела? | 1.00 / 1.00 / 1.00 |
| fu-01 (oz-002) | sv | Och varför högg hans egen yxa honom hela tiden? | Varför högg Plåtmannens egen yxa honom hela tiden? | Varför fortsatte Plåtmannens egen yxa att hugga av honom kroppsdelar? | 1.00 / 1.00 / 1.00 |
| fu-02 (oz-011) | en | Whom did he leave to rule the city? | Whom did the Wizard leave to rule the Emerald City? | Whom did the Wizard leave to rule the Emerald City when he flew away? | 1.00 / 1.00 / 1.00 |
| fu-02 (oz-011) | ru | Кого он оставил править городом? | Кого Волшебник оставил править городом в Стране Оз? | Кого оставил Волшебник править в Изумрудном городе, когда улетел? | 1.00 / 1.00 / 1.00 |
| fu-02 (oz-011) | sv | Vem lämnade han kvar för att styra staden? | Vem lämnade trollkarlen kvar för att styra staden Oz? | Vem lämnade trollkarlen för att styra Smaragdstaden när han flög iväg? | 1.00 / 1.00 / 1.00 |
| fu-03 (oz-014) | en | How did he kill it? | How did the Lion kill the giant spider that was eating the beasts of the forest? | How did the Lion kill the giant spider that terrorised the beasts of the forest? | 1.00 / 1.00 / 1.00 |
| fu-03 (oz-014) | ru | Как он его убил? | *failed*: "question" is empty | Как Лев убил гигантского паука, который терроризировал лесных зверей? | 1.00 / 1.00 / 1.00 |
| fu-03 (oz-014) | sv | Hur dödade han den? | Hur dödade Lejonet den jättelika spindeln? | Hur dödade Lejonet den jättelika spindeln som terroriserade skogens djur? | 1.00 / 1.00 / 1.00 |
| fu-04 (oz-033) | en | In what shape did he appear to each of them? | In what shape did the Wizard of Oz appear to Dorothy, the Scarecrow, the Tin Woodman and the Lion? | In which forms did Oz appear to Dorothy and each of her three companions? | 1.00 / 1.00 / 1.00 |
| fu-04 (oz-033) | ru | В каком облике он явился каждому из них? | В каком облике Волшебник Оз явился Дороти, Страшиле, Железному Дровосеку и Льву? | В каких образах Волшебник являлся Дороти и каждому из её трёх спутников? | 1.00 / 1.00 / 1.00 |
| fu-04 (oz-033) | sv | I vilken skepnad visade han sig för var och en av dem? | I vilken skepnad visade trollkarlen Oz sig för Dorothy, Fågelskrämman, Plåtmannen och Lejonet? | I vilka skepnader visade sig trollkarlen för Dorothy och var och en av hennes tre följeslagare? | 1.00 / 1.00 / 1.00 |
| fu-05 (oz-040) | en | Who killed her, and with what? | Who killed the Wicked Witch of the West, and with what? | Who killed the witch that had enslaved the Winkies, and with what? | 0.50 / 0.50 / 1.00 |
| fu-05 (oz-040) | ru | Кто её убил и чем? | Кто убил Злую Волшебницу Запада и чем? | Кто и с помощью чего убил ведьму, поработившую винки? | 0.50 / 0.50 / 1.00 |
| fu-05 (oz-040) | sv | Vem dödade henne, och med vad? | Vem dödade den onda häxan i väster, och med vad? | Vem dödade häxan som hade förslavat winkierna, och med vad? | 0.50 / 0.50 / 1.00 |
| fu-06 (oz-048) | en | How many eyes did it have? | How many eyes did the terrible Beast that Oz appeared as, nearly as big as an elephant and sitting on the green throne, have? | How many eyes did the Beast have when Oz appeared to the Tin Woodman? | 1.00 / 1.00 / 1.00 |
| fu-06 (oz-048) | ru | Сколько у него было глаз? | Сколько глаз было у ужасного Зверя, в облике которого Оз принял Железного Дровосека? | Сколько глаз было у Зверя, когда Оз явился Железному Дровосеку? | 1.00 / 1.00 / 1.00 |
| fu-06 (oz-048) | sv | Hur många ögon hade det? | Hur många ögon hade odjuret som Oz tog emot Plåtmannen i skepnad av? | Hur många ögon hade Odjuret när trollkarlen visade sig för Plåtmannen? | 1.00 / 1.00 / 1.00 |
| fu-07 (alice-006) | en | What did it turn into when she carried it outside? | What did the Duchess's baby turn into when Alice carried it outside? | What did the Duchess's baby turn into after Alice carried it out of the house? | 1.00 / 1.00 / 1.00 |
| fu-07 (alice-006) | ru | Во что он превратился, когда она вынесла его на улицу? | Во что превратился младенец, которого Герцогиня дала понянчить Алисе, когда Алиса вынесла его на улицу? | Во что превратился младенец Герцогини, когда Алиса вынесла его из дома? | 1.00 / 1.00 / 1.00 |
| fu-07 (alice-006) | sv | Vad förvandlades den till när hon bar ut den? | Vad förvandlades Hertiginnans bebis till när Alice bar ut den? | Vad förvandlades Hertiginnans bebis till efter att Alice bar ut den ur huset? | 1.00 / 1.00 / 1.00 |
| fu-08 (alice-016) | en | Who suggested the race, and why? | In Alice's Adventures in Wonderland, who suggested the race to get dry, and why? | Who suggested the Caucus-race, and why? | 1.00 / 1.00 / 1.00 |
| fu-08 (alice-016) | ru | Кто предложил устроить бег и зачем? | Кто предложил устроить бег в «Алисе в Стране чудес» и зачем? | Кто предложил устроить Бег по кругу и зачем? | 1.00 / 1.00 / 1.00 |
| fu-08 (alice-016) | sv | Vem föreslog kapplöpningen, och varför? | Vem föreslog kapplöpningen i Alice i Underlandet, och varför? | Vem föreslog Caucus-racet och varför? | 1.00 / 1.00 / 1.00 |
| fu-09 (alice-021) | en | Why were they painting the roses? | Why were the gardeners shaped like playing cards painting the roses? | Why were the card gardeners colouring the flowers? | 1.00 / 1.00 / 1.00 |
| fu-09 (alice-021) | ru | Почему они красили розы? | Почему три садовника в виде игральных карт — Двойка, Пятёрка и Семёрка — красили розы в саду? | Почему садовники-карты красили цветы? | 1.00 / 1.00 / 1.00 |
| fu-09 (alice-021) | sv | Varför målade de rosorna? | *failed*: "question" is empty | Varför målade kortträdgårdsmästarna blommorna? | 1.00 / 1.00 / 1.00 |
| fu-10 (alice-033) | en | Why did he end up writing with his finger at the trial? | Why did Bill the Lizard end up writing with his finger at the trial of the Knave of Hearts? | Which juror ended up writing with a finger instead of a pencil, and why? | 1.00 / 1.00 / 1.00 |
| fu-10 (alice-033) | ru | Почему на суде ему в итоге пришлось писать пальцем? | Почему ящерице Биллю на суде над Червонным Валетом в итоге пришлось писать пальцем? | Какой из присяжных в итоге писал пальцем вместо карандаша и почему? | 1.00 / 1.00 / 1.00 |
| fu-10 (alice-033) | sv | Varför fick han till slut skriva med fingret under rättegången? | Varför fick Bill, den lilla ödlan, till slut skriva med fingret under rättegången mot Hjärter knekt? | Vilken jurymedlem slutade med att skriva med ett finger istället för en penna, och varför? | 1.00 / 1.00 / 1.00 |
| fu-11 (jungle-book-003) | en | And what did the black panther pay so that the Pack would accept him? | What did the black panther pay so that the Pack would accept Mowgli? | What price did Bagheera pay to have Mowgli accepted into the Pack? | 1.00 / 1.00 / 1.00 |
| fu-11 (jungle-book-003) | ru | А что заплатила чёрная пантера, чтобы стая приняла его? | Что заплатила чёрная пантера, чтобы стая приняла Маугли? | Какую цену заплатила Багира за то, чтобы Маугли приняли в стаю? | 1.00 / 1.00 / 1.00 |
| fu-11 (jungle-book-003) | sv | Och vad betalade den svarta pantern för att flocken skulle acceptera honom? | Vad betalade den svarta pantern Bagheera för att Seeonee-vargflocken skulle acceptera Mowgli? | Vad betalade Bagheera för att Mowgli skulle bli accepterad i flocken? | 1.00 / 1.00 / 1.00 |
| fu-12 (jungle-book-009) | en | What was his mother's name? | What was the name of Kotick's mother? | What was the name of the white seal's mother? | 0.00 / 0.00 / 0.00 |
| fu-12 (jungle-book-009) | ru | Как звали его мать? | Как звали мать Котика, белого морского котика, сына Морского Кота? | Как звали мать белого котика? | 0.00 / 0.00 / 0.00 |
| fu-12 (jungle-book-009) | sv | Vad hette hans mor? | Vad hette Koticks mor? | Vad hette den vita sälens mor? | 0.00 / 0.00 / 1.00 |
| fu-13 (jungle-book-026) | en | Which snakes did he have to fight there? | Which snakes did Rikki-tikki-tavi have to fight in Segowlee? | Which snakes did Rikki-tikki fight in the garden and the house? | 0.00 / 0.33 / 0.00 |
| fu-13 (jungle-book-026) | ru | С какими змеями ему пришлось там сражаться? | С какими змеями пришлось сражаться Рикки-Тикки-Тави в бунгало в Сигаули? | С какими змеями сражался Рикки-Тикки в саду и в доме? | 0.00 / 0.00 / 0.00 |
| fu-13 (jungle-book-026) | sv | Vilka ormar fick han slåss med där? | Vilka ormar fick Rikki-tikki-tavi slåss med i bungalowen i Segowlee? | Vilka ormar slogs Rikki-tikki med i trädgården och i huset? | 0.33 / 0.00 / 0.33 |
| fu-14 (jungle-book-034) | en | Who got the Snake Word for him, and why could the bear not do it himself? | Who got the Snake Word for Mowgli, and why could Baloo the bear not get it himself? | Who got the Snake Word for Mowgli, and why could Baloo not do it himself? | 1.00 / 1.00 / 1.00 |
| fu-14 (jungle-book-034) | ru | Кто добыл для него Змеиное слово и почему медведь не мог сделать это сам? | : Кто добыл для Маугли Змеиное слово и почему Балу не мог сделать это сам? | Кто получил Змеиное слово для Маугли и почему Балу не мог сделать это сам? | 1.00 / 1.00 / 1.00 |
| fu-14 (jungle-book-034) | sv | Vem fick Ormordet åt honom, och varför kunde björnen inte göra det själv? | Vem skaffade Ormordet åt Mowgli, och varför kunde Baloo inte göra det själv? | Vem fick Ormordet för Mowgli, och varför kunde inte Baloo göra det själv? | 1.00 / 1.00 / 0.00 |
| fu-15 (jungle-book-035) | en | How long was he? | How long was Kaa, the Rock Python? | How long was Kaa the Rock Python? | 1.00 / 1.00 / 1.00 |
| fu-15 (jungle-book-035) | ru | Какой он был длины? | Какой длины был Каа, скальный питон? | Какой длины был скальный питон Каа? | 1.00 / 1.00 / 1.00 |
| fu-15 (jungle-book-035) | sv | Hur lång var han? | Hur lång var Kaa? | Hur lång var Kaa, klippytonen? | 1.00 / 1.00 / 1.00 |

## Largest losses of `rewrite` against `golden`

Queries where `rewrite` has a lower recall@B2000 than the golden question, largest first (at most 10); first hit is the rank of the first chunk with evidence.

- `jungle-book-009/sv` (fact, fu-12): recall@B2000 0.00 vs 1.00 (−1.00), first hit none vs 3. Searched: "Vad hette Koticks mor?"; golden: "Vad hette den vita sälens mor?"; top 3: `jungle-book/en/c07#011`, `jungle-book/en/c07#040`, `jungle-book/en/c07#046`
- `oz-040/en` (multi-hop, fu-05): recall@B2000 0.50 vs 1.00 (−0.50), first hit 1 vs 1. Searched: "Who killed the Wicked Witch of the West, and with what?"; golden: "Who killed the witch that had enslaved the Winkies, and with what?"; top 3: `oz/en/c13#025`, `oz/en/c13#026`, `oz/en/c16#001`
- `oz-040/ru` (multi-hop, fu-05): recall@B2000 0.50 vs 1.00 (−0.50), first hit 1 vs 1. Searched: "Кто убил Злую Волшебницу Запада и чем?"; golden: "Кто и с помощью чего убил ведьму, поработившую винки?"; top 3: `oz/en/c13#025`, `oz/en/c13#026`, `oz/en/c16#001`
- `oz-040/sv` (multi-hop, fu-05): recall@B2000 0.50 vs 1.00 (−0.50), first hit 1 vs 1. Searched: "Vem dödade den onda häxan i väster, och med vad?"; golden: "Vem dödade häxan som hade förslavat winkierna, och med vad?"; top 3: `oz/en/c13#025`, `oz/en/c13#026`, `oz/en/c16#001`
- `jungle-book-026/sv` (aggregation, fu-13): recall@B2000 0.00 vs 0.33 (−0.33), first hit 22 vs 3. Searched: "Vilka ormar fick Rikki-tikki-tavi slåss med i bungalowen i Segowlee?"; golden: "Vilka ormar slogs Rikki-tikki med i trädgården och i huset?"; top 3: `jungle-book/en/c09#001`, `jungle-book/en/c09#002`, `jungle-book/en/c09#025`

## Largest losses of `raw` against `golden`

Queries where `raw` has a lower recall@B2000 than the golden question, largest first (at most 10); first hit is the rank of the first chunk with evidence.

- `jungle-book-009/sv` (fact, fu-12): recall@B2000 0.00 vs 1.00 (−1.00), first hit 53 vs 3. Searched: "Vad hette hans mor?"; golden: "Vad hette den vita sälens mor?"; top 3: `jungle-book/en/c07#047`, `jungle-book/en/c07#040`, `jungle-book/en/c07#046`
- `oz-040/en` (multi-hop, fu-05): recall@B2000 0.50 vs 1.00 (−0.50), first hit 3 vs 1. Searched: "Who killed her, and with what?"; golden: "Who killed the witch that had enslaved the Winkies, and with what?"; top 3: `oz/en/c03#006`, `oz/en/c03#005`, `oz/en/c13#025`
- `oz-040/ru` (multi-hop, fu-05): recall@B2000 0.50 vs 1.00 (−0.50), first hit 1 vs 1. Searched: "Кто её убил и чем?"; golden: "Кто и с помощью чего убил ведьму, поработившую винки?"; top 3: `oz/en/c13#025`, `oz/en/c13#026`, `oz/en/c03#006`
- `oz-040/sv` (multi-hop, fu-05): recall@B2000 0.50 vs 1.00 (−0.50), first hit 1 vs 1. Searched: "Vem dödade henne, och med vad?"; golden: "Vem dödade häxan som hade förslavat winkierna, och med vad?"; top 3: `oz/en/c13#025`, `oz/en/c13#026`, `oz/en/c03#006`

## Problems

- rewrite of `fu-01/ru` (answered as asked): "question" is empty
- rewrite of `fu-03/ru` (answered as asked): "question" is empty
- rewrite of `fu-09/sv` (answered as asked): "question" is empty

## Cost

Rewrites: 45 follow-ups, 48 calls (3 retries), 20,934 input and 1,196 output tokens (cached responses report the tokens of the original call). Model calls per phase (from the AI cache: items from cache):

| Phase | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|---:|
| rewrite calls | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 48 | 48 | 0 | 0 | 0 | 0 |
| raw | embedding | gemini-embedding | `google/gemini-embedding-001` | 45 | 45 | 0 | 0 | 0 | 0 |
| raw | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 47 | 47 | 0 | 0 | 0 | 0 |
| rewrite | embedding | gemini-embedding | `google/gemini-embedding-001` | 45 | 45 | 0 | 0 | 0 | 0 |
| rewrite | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 47 | 47 | 0 | 0 | 0 | 0 |
| golden | embedding | gemini-embedding | `google/gemini-embedding-001` | 45 | 45 | 0 | 0 | 0 | 0 |
| golden | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 45 | 45 | 0 | 0 | 0 | 0 |

Total paid in this run: 0 USD.

## Configuration

<details><summary><code>recommended</code></summary>

```json
{
  "name": "recommended",
  "description": "paragraph-pack 256 + 1 overlap, Gemini embedding, dense, DeepSeek listwise rerank of the top 20, k = 10; agent answers (DeepSeek V4.1 Flash, agent.v2, 6 rounds, 2000 new tokens per search).",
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

</details>

## Conclusion

- **Part 1 of the hypothesis is false.** Raw follow-ups keep 96% of the golden recall@B2000 in every language (0.84
  vs 0.87, no difference). The follow-ups of this set keep their distinctive predicate ("How long was he?", "Who killed
  her, and with what?"), and dense search plus the DeepSeek rerank over all three books still finds the passage. What
  raw follow-ups lose is rank: MRR 0.79 vs 0.85 (−0.060 [−0.152, +0.007]), and in Swedish −0.116 [−0.260, −0.016],
  the only significant difference of the run.
- **Part 2 holds overall and in English**, not in every language. Rewrite − golden is −0.033 recall@B2000 and −0.012
  MRR over all 45 queries (both intervals contain 0), and the rewrite recovers the rank that raw follow-ups lose
  (MRR 0.84 vs 0.79). Russian misses the 0.05 bound on MRR (−0.090) because two of its rewrites failed (below);
  Swedish misses it on recall (−0.056) because of one query, `jungle-book-009/sv`: the rewrite named the seal "Kotick"
  correctly, but the Swedish name does not match the English chunk as well as "the white seal" of the golden question.
  With 15 follow-ups per language the intervals are wide (±0.1 to ±0.2): these are per-language observations, not
  findings.
- **Three rewrites failed** (`fu-01/ru`, `fu-03/ru`, `fu-09/sv`): the model answered `{"question":""}` in both attempts.
  OpenRouter spreads DeepSeek calls over providers, and four direct calls to other providers could not reproduce it:
  one provider's constrained decoding writes an empty string. The fallback worked as designed (the follow-up is answered
  as asked, with a `rewrite: …` problem). One rewrite (`fu-14/ru`) starts with a stray ": "; it does not hurt retrieval.
- `oz-040` loses half of its recall in every variant, raw and rewrite alike: "the Wicked Witch of the West" does not
  reach the evidence about the enslaved Winkies, which only the golden wording names. This is a limit of the rewrite
  (it uses the name from the history, not the description), not of the retrieval.
- **Why rewrite anyway.** Recall measures retrieval only. The answer model sees the question, not the history, so "How
  long was he?" cannot be answered without the referent even when the right passage is retrieved. The rewrite costs
  one DeepSeek call per follow-up (~465 input and ~27 output tokens, about $0.000025) and is the service default.
- Cost: the first run paid $0.0187 (rewrites $0.0011, the rest rerank calls and query embeddings of raw and rewritten
  questions); the report above is the cached second run ($0).
