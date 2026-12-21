"""Main effects and two-way interactions of a 2^k factorial of retrieval runs (EXP-13).

Reads a report JSON of `lab eval retrieval` whose run names are the factor levels joined by '-'
(`pp256-gemini-none-rerank`) and writes a Markdown section: the mean of every run, the main effect of each factor
(mean of its level-2 runs minus mean of its level-1 runs), the effect of each factor at each level of every other
factor, and the interaction (effect at level 2 of the other factor minus effect at level 1). Statistics as the lab
reports them: answerable queries only, a question's languages averaged first, 95% bootstrap CI over questions
(1000 resamples, fixed seed).

    python -I tools/eval/factorial.py evals/reports/<report>.json --levels pp256,gemini,none,rerank \
        --names chunking,embedding,enrichment,reranker [-m recall@B2000 -m mrr] [-o out.md]
"""

import argparse
import itertools
import json
import random
import sys
from collections import defaultdict


def per_question(run, metric):
    values = defaultdict(list)
    for q in run["queries"]:
        m = q.get("metrics") or {}
        if metric in m:
            values[q["question"]].append(m[metric])
    return {k: sum(v) / len(v) for k, v in values.items()}


def contrast(table, questions, plus, minus):
    """Per question: mean over the runs in plus minus mean over the runs in minus."""
    out = []
    for q in questions:
        a = sum(table[r][q] for r in plus) / len(plus)
        b = sum(table[r][q] for r in minus) / len(minus)
        out.append(a - b)
    return out


def ci(values, rng, resamples=1000):
    n = len(values)
    mean = sum(values) / n
    means = sorted(sum(values[rng.randrange(n)] for _ in range(n)) / n for _ in range(resamples))
    return mean, means[int(0.025 * resamples)], means[int(0.975 * resamples) - 1]


def fmt(est):
    mean, lo, hi = est
    sign = lambda x: f"{x:+.2f}".replace("+0.00", "0.00").replace("-0.00", "0.00")
    bold = lo > 0 or hi < 0
    text = f"{sign(mean)} [{sign(lo)}, {sign(hi)}]"
    return f"**{text}**" if bold else text


def main():
    p = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    p.add_argument("report")
    p.add_argument("--levels", required=True, help="level 1 of each factor, comma-separated, in name order")
    p.add_argument("--names", required=True, help="factor names, comma-separated")
    p.add_argument("-m", "--metric", action="append", help="metrics (default recall@B2000, mrr, recall@10)")
    p.add_argument("-o", "--output")
    a = p.parse_args()
    metrics = a.metric or ["recall@B2000", "mrr", "recall@10"]
    base = a.levels.split(",")
    names = a.names.split(",")
    report = json.load(open(a.report, encoding="utf-8"))
    runs = {r["name"]: r for r in report["runs"]}
    levels = [r.split("-") for r in runs]
    if any(len(l) != len(base) for l in levels):
        sys.exit("every run name must have one level per factor")
    second = []
    for i, b in enumerate(base):
        others = sorted({l[i] for l in levels} - {b})
        if len(others) != 1:
            sys.exit(f"factor {names[i]} needs exactly two levels, got {sorted({l[i] for l in levels})}")
        second.append(others[0])
    if len(runs) != 2 ** len(base):
        sys.exit(f"a full factorial needs {2 ** len(base)} runs, the report has {len(runs)}")

    lines = [f"## Factorial analysis ({report['split']})", ""]
    lines.append(
        "Effects are differences of means over questions (a question's languages averaged first), 95% bootstrap CI "
        "over questions; bold: the CI excludes 0. A main effect is the mean of the 8 runs at level 2 minus the mean "
        "of the 8 runs at level 1. An interaction A × B is the effect of A with B at level 2 minus the effect of A "
        "with B at level 1. Script: `tools/eval/factorial.py`.")
    lines.append("")
    lines.append("| Factor | Level 1 | Level 2 |")
    lines.append("|---|---|---|")
    for n, b, s in zip(names, base, second):
        lines.append(f"| {n} | `{b}` | `{s}` |")
    lines.append("")

    for metric in metrics:
        rng = random.Random(13)
        table = {name: per_question(run, metric) for name, run in runs.items()}
        questions = sorted(set.intersection(*(set(t) for t in table.values())))
        lines.append(f"### {metric}")
        lines.append("")
        lines.append(f"Runs ({len(questions)} questions):")
        lines.append("")
        lines.append("| Run | " + " | ".join(names) + f" | {metric} |")
        lines.append("|---|" + "---|" * len(names) + "---:|")
        for name in sorted(runs, key=lambda r: -sum(table[r][q] for q in questions)):
            mean = sum(table[name][q] for q in questions) / len(questions)
            lines.append(f"| `{name}` | " + " | ".join(name.split("-")) + f" | {mean:.3f} |")
        lines.append("")

        def at(i, level, fixed=None):
            return [r for r in runs if r.split("-")[i] == level and (fixed is None or r.split("-")[fixed[0]] == fixed[1])]

        lines.append("Main effects (level 2 − level 1):")
        lines.append("")
        lines.append("| Factor | Effect |")
        lines.append("|---|---|")
        for i, n in enumerate(names):
            lines.append(f"| {n}: `{second[i]}` − `{base[i]}` | {fmt(ci(contrast(table, questions, at(i, second[i]), at(i, base[i])), rng))} |")
        lines.append("")
        lines.append("Effect of a factor at each level of another, and the interaction:")
        lines.append("")
        lines.append("| Factor | Other factor | Effect at other = level 1 | Effect at other = level 2 | Interaction |")
        lines.append("|---|---|---|---|---|")
        for i, j in itertools.permutations(range(len(names)), 2):
            e1 = contrast(table, questions, at(i, second[i], (j, base[j])), at(i, base[i], (j, base[j])))
            e2 = contrast(table, questions, at(i, second[i], (j, second[j])), at(i, base[i], (j, second[j])))
            inter = [y - x for x, y in zip(e1, e2)]
            lines.append(
                f"| {names[i]} | {names[j]} (`{base[j]}` / `{second[j]}`) | {fmt(ci(e1, rng))} | {fmt(ci(e2, rng))} | {fmt(ci(inter, rng))} |")
        lines.append("")

    text = "\n".join(lines) + "\n"
    if a.output:
        with open(a.output, "a", encoding="utf-8", newline="\n") as f:
            f.write("\n" + text)
    else:
        sys.stdout.reconfigure(encoding="utf-8")
        sys.stdout.write(text)


if __name__ == "__main__":
    main()
