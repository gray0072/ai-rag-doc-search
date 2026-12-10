# Closed-book answers — gemma-e4b

| | |
|---|---|
| Date | 2026-12-10 |
| Commit | `48c1d1c+dirty` |
| Model | gemma-e4b (`google/gemma-4-e4b`), prompt `closed-book.v1`, temperature of the profile |
| Sample | 30 answerable single-book questions of split `test`, in English, ordered by id hash; golden set hash `ded43441ae0f` |
| Usage | 30 calls, 0 from cache, 2,666 input / 843 output tokens, no price, 26 s |

Grade: 2 correct and complete, 1 partly correct, 0 wrong or "I do not know" (spec 07 §5). Graded by a reader against the reference answer.

| # | Id | Type | Question | Reference | Answer | Grade |
|---:|---|---|---|---|---|---:|
| 1 | jungle-book-025 | aggregation | Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys? | Bagheera, Baloo and Kaa the Rock Python. | I do not know which three animals came to the Cold Lairs to rescue Mowgli from the monkeys. | 0 |
| 2 | alice-023 | paraphrase | Which herb, according to the Duchess, sours people's temper? | Camomile, which makes them bitter. | The Duchess mentions that a certain herb is responsible for souring people's tempers. | 0 |
| 3 | jungle-book-022 | paraphrase | What tells the cavalry horse that he is safe during a charge? | He can see his rider Dick Cunliffe's lance to the right of his right eye. | I do not know what tells the cavalry horse that he is safe during a charge. | 0 |
| 4 | jungle-book-038 | detail | For how many years had Kala Nag served the Indian Government? | Forty-seven years. | I do not know how many years Kala Nag served the Indian Government. | 0 |
| 5 | alice-019 | paraphrase | Why did the hurrying rabbit fear for his life when he could not find his things? | He had lost the Duchess's fan and gloves and was sure she would have him executed. | The White Rabbit feared for his life because he was late and worried about being scolded or in trouble for his tardiness. His frantic search suggested a sense of panic related to his schedule. | 0 |
| 6 | oz-032 | aggregation | What did the Wicked Witch of the West send against the travellers, one after another? | A pack of wolves, a flock of crows, a swarm of black bees, her Winkie slaves with spears, and finally the Winged Monkeys. | The Wicked Witch of the West sent her minions, including flying monkeys, to attack Dorothy and her friends. She also used her magic to threaten them repeatedly. | 1 |
| 7 | oz-042 | multi-hop | What became of the shoes of the witch that Dorothy's house fell on? | Her feet dried up in the sun and only the silver shoes were left; the Witch of the North gave them to Dorothy, who wore them on her journey. | The shoes of the witch that Dorothy's house fell on were destroyed when they landed in the Wicked Witch's castle. They were melted by the magic of the Wicked Witch herself. | 0 |
| 8 | alice-017 | paraphrase | Which animal could vanish leaving only its smile? | The Cheshire Cat. | The Cheshire Cat was the animal that could vanish, leaving only its grin behind. | 2 |
| 9 | alice-014 | fact | Why did the Pigeon take Alice for a serpent? | Alice's neck had grown so long that it curved about among the trees like a serpent's, and she admitted that she had eaten eggs. | I do not know why the Pigeon took Alice for a serpent. | 0 |
| 10 | oz-017 | fact | What did Uncle Henry do when he saw the storm coming? | He ran to the sheds to look after the stock, the cows and horses. | I do not know what Uncle Henry did when he saw the storm coming. | 0 |
| 11 | jungle-book-030 | multi-hop | Who told Rikki-tikki where Nagaina's eggs were, and where were they hidden? | Darzee the Tailorbird; in the melon bed, at the end nearest the wall. | It was Chatto who told Rikki-tikki where Nagaina's eggs were; they were hidden in a nest under the roots of a tree. | 0 |
| 12 | jungle-book-032 | multi-hop | What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it? | He had to see the elephants dance (a joke meaning never); after he saw it he was named Toomai of the Elephants, like his great-grandfather. | Petersen Sahib said Little Toomai had to see a tiger to be worthy of entering the Keddahs. After seeing it, Little Toomai was called "Tiger Boy." | 0 |
| 13 | oz-024 | paraphrase | Why was the little old man from Omaha glad to give up his throne and leave? | He was tired of being a humbug and wanted to go back to Kansas and work in a circus again. | The little old man from Omaha was glad to give up his throne because he realized he was not truly a wizard and could not perform the magic feats that were expected of him. He preferred the simple life over the pretense of power. | 1 |
| 14 | oz-010 | fact | What two trades did the Wizard follow before he came to Oz? | He was a ventriloquist and then a balloonist with a circus. | The Wizard had been a ventriloquist and a magician before coming to Oz. | 1 |
| 15 | oz-006 | fact | How did the travellers get the sleeping Lion out of the poppy field? | The Tin Woodman built a wooden truck; thousands of field mice were tied to it with strings and pulled the Lion on it out of the poppies. | The travelers managed to get the sleeping Lion out of the poppy field by using a combination of effort and perhaps some natural elements, though the exact method isn't detailed in terms of a single action. They eventually got him free enough for him to be moved. | 0 |
| 16 | jungle-book-005 | fact | Where did the Bandar-log carry Mowgli? | To the Cold Lairs, a deserted ruined city in the jungle. | The Bandar-log carried Mowgli into their jungle lair, which was a place of wild revelry and mischief. They kept him there for some time before he managed to escape or be rescued. | 0 |
| 17 | alice-009 | fact | Who was on trial in the court of the King and Queen of Hearts, and for what? | The Knave of Hearts, for stealing the tarts the Queen of Hearts had made. | The Knave of Hearts was on trial before the King and Queen of Hearts, accused of having stolen tarts. | 2 |
| 18 | alice-003 | fact | What happened to Bill the Lizard when he climbed down the chimney of the White Rabbit's house? | Alice gave him a sharp kick and he flew up out of the chimney like a sky-rocket. | I do not know what happened to Bill the Lizard when he climbed down the chimney of the White Rabbit's house, as that detail is not in my memory of the book. | 0 |
| 19 | oz-041 | multi-hop | Why must the Winged Monkeys obey whoever owns the Golden Cap? | Their king's grandfather dropped Quelala into a river as a joke; Quelala's bride Gayelette, who had the cap made for him as a wedding present, spared the Monkeys only on condition that they obey the owner of the cap three times. | The Winged Monkeys are bound to obey whomever possesses the Golden Cap because it is a magical artifact that controls their will. Whoever wears or holds the cap gains absolute authority over them. | 0 |
| 20 | jungle-book-011 | fact | How did Nag finally die in the bathroom? | Rikki-tikki held on to his head, and the big man, woken by the noise, fired both barrels of a shotgun into him behind the hood. | I do not know how Nag finally died in the bathroom. | 0 |
| 21 | alice-025 | aggregation | Who got prizes after the Caucus-race, and what were they? | Everybody won: Alice handed round comfits from her pocket as prizes, and she herself was given her own thimble. | No one received any prizes after the Caucus-race; the dormouse was declared to have won by being put to sleep. They simply decided to have supper. | 0 |
| 22 | oz-018 | fact | How did the travellers cross the river on the way to the Emerald City? | The Tin Woodman chopped down small trees and built a raft. | The travelers crossed the river by boat, which was provided for them. | 0 |
| 23 | jungle-book-028 | aggregation | Whom did Kotick ask for a safe island before he found one? | A sea lion at Sea Lion's Neck, the walrus Sea Vitch, and at last the Sea Cows, whom he followed. | I do not know who Kotick asked for a safe island before finding one. | 0 |
| 24 | oz-022 | paraphrase | Which two companions could cross the deadly flower field without dozing off, and why? | The Scarecrow and the Tin Woodman, because they are not made of flesh. | The Scarecrow and the Tin Woodman could cross the deadly flower field because they were both inanimate objects and thus could not fall asleep. | 2 |
| 25 | alice-037 | detail | What name was engraved on the brass plate on the White Rabbit's door? | W. RABBIT. | The name engraved on the brass plate on the White Rabbit's door was "Here." | 0 |
| 26 | alice-018 | paraphrase | What made Alice run after the hurrying creature in a waistcoat? | Curiosity: she had never seen a rabbit with a waistcoat-pocket or a watch to take out of it. | Alice ran after the Cheshire Cat because it seemed to be disappearing and she was curious about its vanishing act. She was also intrigued by its cryptic nature as it faded away. | 0 |
| 27 | alice-005 | fact | What did the Caterpillar tell Alice about the two sides of the mushroom? | One side makes you grow taller, the other side makes you grow shorter. | The Caterpillar explained to Alice that eating different parts of the mushroom would cause her to grow either larger or smaller. He advised her to use it carefully to achieve the desired size. | 2 |
| 28 | jungle-book-018 | paraphrase | What lesson did the old elephant's mother teach him while he was still a calf? | That elephants who are afraid always get hurt. | The old elephant's mother taught him to be careful and cautious in his movements when he was still a calf. She also taught him about respecting the natural laws of the jungle. | 0 |
| 29 | alice-011 | fact | What rule did the King read out to send Alice out of the court? | Rule Forty-two: all persons more than a mile high to leave the court. | The Queen declared that the King had no right to make any rules and therefore sent Alice away from the court. She stated that she would have nothing to do with him or his pronouncements. | 0 |
| 30 | jungle-book-012 | fact | What does the name Kala Nag mean? | Black Snake. | I do not know what the name Kala Nag means. | 0 |

## Result

Graded by the agent (Claude Code, session S05) against the reference answers; the owner may re-grade. The judge of I08 will re-score these answers from the cache.

| | Count | Share [95% Wilson CI] |
|---|---:|---|
| Correct and complete (2) | 4 | 13% [5%, 30%] |
| Correct or partly correct (2 or 1) | 7 | 23% [12%, 41%] |
| Mean grade / 2 | | 0.18 |
| Refusals ("I do not know") | 9 | 30% |

Most answers are refusals or invented scenes: Chatto instead of Darzee, a tiger instead of the elephant dance, Alice running after the Cheshire Cat, a boat instead of a raft, "Here" on the brass plate. The four correct answers are the famous facts (the Cheshire Cat's grin, the Knave's trial, the two sides of the mushroom, the Scarecrow and Tin Woodman in the poppies).
