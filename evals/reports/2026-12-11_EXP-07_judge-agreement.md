# EXP-07 — judge agreement with hand labels

Labels: `answer-labels.jsonl`, 40 answers (38 graded for correctness, 28 for faithfulness), labeled by agent. A judge with correctness kappa below 0.6 is not used for conclusions. Faithfulness kappa is n/a when the hand labels have one class.

| Judge | Model | Prompts | Correctness: Cohen's kappa | exact | judge failed | Faithful: accuracy | kappa | judge failed | USD |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| claude-sonnet | `anthropic/claude-sonnet-5.5` | `judge-correctness.v1, judge-faithfulness.v1` | 0.89 | 0.95 | 0 | 0.86 | n/a | 0 | 0.340006 USD |
| claude-haiku | `anthropic/claude-haiku-5.5` | `judge-correctness.v1, judge-faithfulness.v1` | 0.84 | 0.92 | 0 | 0.93 | n/a | 0 | 0.016902 USD |
| gpt-6-luna | `openai/gpt-6-luna` | `judge-correctness.v1, judge-faithfulness.v1` | 0.61 | 0.79 | 0 | 0.82 | n/a | 0 | 0.010114 USD |
| deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | `judge-correctness.v1, judge-faithfulness.v1` | 0.77 | 0.89 | 0 | 0.86 | n/a | 0 | 0.004848 USD |

## claude-sonnet

Correctness, rows human, columns judge:

| human \ judge | 0 | 1 | 2 | failed |
|---|---:|---:|---:|---:|
| 0 | 4 | 0 | 0 | 0 |
| 1 | 0 | 7 | 1 | 0 |
| 2 | 0 | 1 | 25 | 0 |

Disagreements:

- correctness oz-033/ru@claude-haiku: human 1, judge 2 (All four shapes, then contradicts itself: says the text does not tell which shape each saw.)
- correctness oz-060/en@claude-haiku: human 2, judge 1
- faithful oz-033/ru@claude-haiku: human True, judge False (All four shapes, then contradicts itself: says the text does not tell which shape each saw.)
- faithful jungle-book-040/en@gemma-e4b: human True, judge False (Unanswerable; says the name is not given, but not marked as a refusal.)
- faithful oz-036/ru@gemma-e4b: human True, judge False (Fighting trees and the china wall; spider and Hammer-Heads missing.)
- faithful oz-035/sv@claude-haiku: human True, judge False (Scarecrow and Lion right; doubts that the Tin Woodman ruled the Winkies although the passages say so.)

## claude-haiku

Correctness, rows human, columns judge:

| human \ judge | 0 | 1 | 2 | failed |
|---|---:|---:|---:|---:|
| 0 | 4 | 0 | 0 | 0 |
| 1 | 0 | 7 | 1 | 0 |
| 2 | 0 | 2 | 24 | 0 |

Disagreements:

- correctness jungle-book-001/ru@closed-book-gpt-6-luna: human 1, judge 2 (Jackal, mischief and tales; eating rags missing.)
- correctness oz-014/sv@deepseek-flash: human 2, judge 1
- correctness oz-060/en@claude-haiku: human 2, judge 1
- faithful oz-033/ru@claude-haiku: human True, judge False (All four shapes, then contradicts itself: says the text does not tell which shape each saw.)
- faithful oz-035/sv@claude-haiku: human True, judge False (Scarecrow and Lion right; doubts that the Tin Woodman ruled the Winkies although the passages say so.)

## gpt-6-luna

Correctness, rows human, columns judge:

| human \ judge | 0 | 1 | 2 | failed |
|---|---:|---:|---:|---:|
| 0 | 3 | 1 | 0 | 0 |
| 1 | 0 | 7 | 1 | 0 |
| 2 | 0 | 6 | 20 | 0 |

Disagreements:

- correctness oz-033/ru@claude-haiku: human 1, judge 2 (All four shapes, then contradicts itself: says the text does not tell which shape each saw.)
- correctness jungle-book-002/en@deepseek-flash: human 2, judge 1
- correctness oz-025/ru@closed-book-deepseek-flash: human 0, judge 1 (Invented reason (cost of a search), not mourning.)
- correctness oz-015/en@closed-book-gpt-6-luna: human 2, judge 1 (Golden Cap not named; the Winged Monkeys carried them.)
- correctness jungle-book-003/sv@gpt-6-luna: human 2, judge 1
- correctness oz-028/ru@closed-book-gpt-6-luna: human 2, judge 1 (Fire for a lighted match.)
- correctness oz-060/en@claude-haiku: human 2, judge 1
- correctness oz-002/sv@gemma-e4b: human 2, judge 1
- faithful oz-035/sv@claude-haiku: human True, judge False (Scarecrow and Lion right; doubts that the Tin Woodman ruled the Winkies although the passages say so.)
- faithful jungle-book-026/sv@gemma-e4b: human True, judge False (Correct snakes; the first two citations do not support the claim, other passages do.)
- faithful oz-055/ru@gemma-e4b: human True, judge False (Unanswerable; gives her title as her name instead of refusing.)
- faithful oz-005/ru@gemma-e4b: human True, judge False
- faithful oz-060/en@claude-haiku: human True, judge False

## deepseek-flash

Correctness, rows human, columns judge:

| human \ judge | 0 | 1 | 2 | failed |
|---|---:|---:|---:|---:|
| 0 | 4 | 0 | 0 | 0 |
| 1 | 0 | 5 | 3 | 0 |
| 2 | 0 | 1 | 25 | 0 |

Disagreements:

- correctness oz-033/ru@claude-haiku: human 1, judge 2 (All four shapes, then contradicts itself: says the text does not tell which shape each saw.)
- correctness jungle-book-024/en@gpt-6-luna: human 1, judge 2 (Baloo's part complete; Bagheera's honey yes, traps missing (cattle rule instead).)
- correctness jungle-book-002/en@deepseek-flash: human 2, judge 1
- correctness jungle-book-001/ru@closed-book-gpt-6-luna: human 1, judge 2 (Jackal, mischief and tales; eating rags missing.)
- faithful oz-033/ru@claude-haiku: human True, judge False (All four shapes, then contradicts itself: says the text does not tell which shape each saw.)
- faithful jungle-book-040/en@gemma-e4b: human True, judge False (Unanswerable; says the name is not given, but not marked as a refusal.)
- faithful oz-035/sv@claude-haiku: human True, judge False (Scarecrow and Lion right; doubts that the Tin Woodman ruled the Winkies although the passages say so.)
- faithful oz-060/en@claude-haiku: human True, judge False

## Conclusion

The 40 answers were labeled by the agent (a Claude model) standing in for the owner, before any judge was run; the
labels are not changed after seeing the judges. All four judges pass the 0.6 bar on correctness. Claude Haiku 5.5
becomes the default judge: kappa 0.84, close to Sonnet 5.5 (0.89) at 1/20 of the price. DeepSeek V4.1 Flash (0.77)
judges the answers of Claude models and of the local models. GPT-6 Luna (0.61) grades partial answers too strictly.
Every faithfulness label is "faithful", so its kappa is not defined; the judges call 7–18% of these answers unfaithful,
mostly answers that also say what the passages do not contain. Caveat: the labeler and the chosen judge are of one
family; the owner's relabeling is a follow-up of I08.
