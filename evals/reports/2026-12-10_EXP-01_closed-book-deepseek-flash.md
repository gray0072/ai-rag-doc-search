# Closed-book answers — deepseek-flash

| | |
|---|---|
| Date | 2026-12-10 |
| Commit | `48c1d1c+dirty` |
| Model | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`), prompt `closed-book.v1`, temperature of the profile |
| Sample | 30 answerable single-book questions of split `test`, in English, ordered by id hash; golden set hash `ded43441ae0f` |
| Usage | 30 calls, 0 from cache, 2,374 input / 845 output tokens, 0.000318 USD, 23 s |

Grade: 2 correct and complete, 1 partly correct, 0 wrong or "I do not know" (spec 07 §5). Graded by a reader against the reference answer.

| # | Id | Type | Question | Reference | Answer | Grade |
|---:|---|---|---|---|---|---:|
| 1 | jungle-book-025 | aggregation | Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys? | Bagheera, Baloo and Kaa the Rock Python. | I don't know. | 0 |
| 2 | alice-023 | paraphrase | Which herb, according to the Duchess, sours people's temper? | Camomile, which makes them bitter. | According to the Duchess, the herb that sours people's temper is **sorrel**. | 0 |
| 3 | jungle-book-022 | paraphrase | What tells the cavalry horse that he is safe during a charge? | He can see his rider Dick Cunliffe's lance to the right of his right eye. | I don't know. | 0 |
| 4 | jungle-book-038 | detail | For how many years had Kala Nag served the Indian Government? | Forty-seven years. | I do not know how many years Kala Nag had served the Indian Government. | 0 |
| 5 | alice-019 | paraphrase | Why did the hurrying rabbit fear for his life when he could not find his things? | He had lost the Duchess's fan and gloves and was sure she would have him executed. | I don’t know — in *Alice’s Adventures in Wonderland*, the White Rabbit is frantic about being late and about losing his gloves and fan, but I don’t recall the book saying he feared for his life over not finding his things. | 0 |
| 6 | oz-032 | aggregation | What did the Wicked Witch of the West send against the travellers, one after another? | A pack of wolves, a flock of crows, a swarm of black bees, her Winkie slaves with spears, and finally the Winged Monkeys. | The Wicked Witch of the West sent a pack of wolves, then a flock of crows, then a swarm of bees, and finally her Winkie slaves with spears against the travellers. | 1 |
| 7 | oz-042 | multi-hop | What became of the shoes of the witch that Dorothy's house fell on? | Her feet dried up in the sun and only the silver shoes were left; the Witch of the North gave them to Dorothy, who wore them on her journey. | Dorothy took the Witch of the East’s silver shoes and later wore them on her journey to the Emerald City. | 2 |
| 8 | alice-017 | paraphrase | Which animal could vanish leaving only its smile? | The Cheshire Cat. | The Cheshire Cat could vanish leaving only its smile. | 2 |
| 9 | alice-014 | fact | Why did the Pigeon take Alice for a serpent? | Alice's neck had grown so long that it curved about among the trees like a serpent's, and she admitted that she had eaten eggs. | The Pigeon took Alice for a serpent because her long neck reminded it of a snake, and she admitted she had eaten eggs, which convinced the Pigeon she must be a serpent. | 2 |
| 10 | oz-017 | fact | What did Uncle Henry do when he saw the storm coming? | He ran to the sheds to look after the stock, the cows and horses. | Uncle Henry went to look after the livestock, but when the storm grew worse he stopped and told Aunt Em to head for the cellar, while Dorothy stayed behind. | 2 |
| 11 | jungle-book-030 | multi-hop | Who told Rikki-tikki where Nagaina's eggs were, and where were they hidden? | Darzee the Tailorbird; in the melon bed, at the end nearest the wall. | Darzee the tailor-bird told Rikki-tikki where Nagaina's eggs were, and they were hidden in the melon-bed near the bungalow. | 2 |
| 12 | jungle-book-032 | multi-hop | What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it? | He had to see the elephants dance (a joke meaning never); after he saw it he was named Toomai of the Elephants, like his great-grandfather. | Petersen Sahib said Little Toomai had to see the elephants dance before he could go into the Keddahs, and after he saw it he was called "Toomai of the Elephants." | 2 |
| 13 | oz-024 | paraphrase | Why was the little old man from Omaha glad to give up his throne and leave? | He was tired of being a humbug and wanted to go back to Kansas and work in a circus again. | I don't know. I recall that the Wizard was from Omaha and that he left Oz in a balloon, but I don't remember the specific reason he was glad to give up his throne and leave. | 0 |
| 14 | oz-010 | fact | What two trades did the Wizard follow before he came to Oz? | He was a ventriloquist and then a balloonist with a circus. | I don't know. | 0 |
| 15 | oz-006 | fact | How did the travellers get the sleeping Lion out of the poppy field? | The Tin Woodman built a wooden truck; thousands of field mice were tied to it with strings and pulled the Lion on it out of the poppies. | The travellers got the sleeping Lion out of the poppy field by having the Tin Woodman and the Scarecrow carry him, since they were not affected by the poppy fumes. | 0 |
| 16 | jungle-book-005 | fact | Where did the Bandar-log carry Mowgli? | To the Cold Lairs, a deserted ruined city in the jungle. | The Bandar-log carried Mowgli to the Cold Lairs, an abandoned ruined city. | 2 |
| 17 | alice-009 | fact | Who was on trial in the court of the King and Queen of Hearts, and for what? | The Knave of Hearts, for stealing the tarts the Queen of Hearts had made. | The Knave of Hearts was on trial for stealing the Queen's tarts. | 2 |
| 18 | alice-003 | fact | What happened to Bill the Lizard when he climbed down the chimney of the White Rabbit's house? | Alice gave him a sharp kick and he flew up out of the chimney like a sky-rocket. | Alice kicked him out of the chimney, and he shot up into the air like a rocket before landing, after which he was too shaken to speak. | 2 |
| 19 | oz-041 | multi-hop | Why must the Winged Monkeys obey whoever owns the Golden Cap? | Their king's grandfather dropped Quelala into a river as a joke; Quelala's bride Gayelette, who had the cap made for him as a wedding present, spared the Monkeys only on condition that they obey the owner of the cap three times. | The Winged Monkeys must obey whoever owns the Golden Cap because of a magical enchantment placed on the cap by the sorceress Gayelette, which binds them to serve its owner. | 1 |
| 20 | jungle-book-011 | fact | How did Nag finally die in the bathroom? | Rikki-tikki held on to his head, and the big man, woken by the noise, fired both barrels of a shotgun into him behind the hood. | Nag was killed when Mowgli and the other animals trapped him in the bathroom, and he was crushed against the wall by the falling masonry after Mowgli climbed up and pushed the broken pot down on him. | 0 |
| 21 | alice-025 | aggregation | Who got prizes after the Caucus-race, and what were they? | Everybody won: Alice handed round comfits from her pocket as prizes, and she herself was given her own thimble. | After the Caucus-race, Alice had to hand out the prizes, and everyone received a comfit; Alice herself received her own thimble as a prize. | 2 |
| 22 | oz-018 | fact | How did the travellers cross the river on the way to the Emerald City? | The Tin Woodman chopped down small trees and built a raft. | I don't know. | 0 |
| 23 | jungle-book-028 | aggregation | Whom did Kotick ask for a safe island before he found one? | A sea lion at Sea Lion's Neck, the walrus Sea Vitch, and at last the Sea Cows, whom he followed. | Kotick asked the sea cow (Steller's sea cow) for a safe island before he found one. | 1 |
| 24 | oz-022 | paraphrase | Which two companions could cross the deadly flower field without dozing off, and why? | The Scarecrow and the Tin Woodman, because they are not made of flesh. | The Scarecrow and the Tin Woodman could cross the deadly poppy field without dozing off, because the Scarecrow had no flesh to be overcome by the scent and the Tin Woodman was not alive and could not sleep. | 2 |
| 25 | alice-037 | detail | What name was engraved on the brass plate on the White Rabbit's door? | W. RABBIT. | I don’t know. | 0 |
| 26 | alice-018 | paraphrase | What made Alice run after the hurrying creature in a waistcoat? | Curiosity: she had never seen a rabbit with a waistcoat-pocket or a watch to take out of it. | Alice ran after the White Rabbit because she was curious about him and wanted to see where he was going, especially after he took a watch out of his waistcoat pocket. | 2 |
| 27 | alice-005 | fact | What did the Caterpillar tell Alice about the two sides of the mushroom? | One side makes you grow taller, the other side makes you grow shorter. | The Caterpillar told Alice that one side of the mushroom would make her grow taller and the other side would make her grow shorter. | 2 |
| 28 | jungle-book-018 | paraphrase | What lesson did the old elephant's mother teach him while he was still a calf? | That elephants who are afraid always get hurt. | I do not know, but I recall the old elephant’s mother taught him that the jungle was not a place to be a burden and that he was a part of the jungle. | 0 |
| 29 | alice-011 | fact | What rule did the King read out to send Alice out of the court? | Rule Forty-two: all persons more than a mile high to leave the court. | I don't know the exact rule the King reads out; I recall that the King tells Alice she must leave the court, but I can't reliably quote the specific rule. | 0 |
| 30 | jungle-book-012 | fact | What does the name Kala Nag mean? | Black Snake. | I don't know what the name Kala Nag means in The Jungle Book. | 0 |

## Result

Graded by the agent (Claude Code, session S05) against the reference answers; the owner may re-grade. The judge of I08 will re-score these answers from the cache.

| | Count | Share [95% Wilson CI] |
|---|---:|---|
| Correct and complete (2) | 13 | 43% [27%, 61%] |
| Correct or partly correct (2 or 1) | 16 | 53% [36%, 70%] |
| Mean grade / 2 | | 0.48 |
| Refusals ("I do not know") | 11 | 37% |

A third of the answers are refusals ("I don't know"). The wrong answers that are not refusals are confident inventions: sorrel instead of camomile, the Scarecrow and the Tin Woodman carrying the Lion out of the poppies, Mowgli and falling masonry killing Nag (it was the man's shotgun), the lesson of the old elephant. Correct answers include details (Darzee and the melon bed, the elephant dance, Toomai of the Elephants), so this model knows much of the books.
