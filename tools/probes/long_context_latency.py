"""EXP-10 latency probe: DeepSeek V4.1 Flash on OpenRouter with a whole book or all three books in the prompt.

Measures time to first token and total time of streamed answers, with the provider's prompt cache (the same prompt
prefix every call) and without it (a unique first line of the system prompt defeats prefix caching). The lab cannot do
this: the provider caches automatically and the lab does not stream.

Usage (Git Bash, from the repository root; the key never touches a file):

    dotnet run --project src/DocSearch.Lab -- ask "What did the Wizard give the Scarecrow?" \
        -c evals/configs/exp-10/all.json --passages > context.txt
    OPENROUTER_KEY=$(dotnet user-secrets list --project src/DocSearch.Lab | sed -n 's/^AI:Providers:openrouter:ApiKey = //p') \
        python -I tools/probes/long_context_latency.py context.txt src/DocSearch.AI/Prompts/answer.v1.md latency.json

Cost: about $0.2 (24 calls; the uncached ones go to whichever provider OpenRouter picks).
"""

import json
import os
import statistics
import sys
import time
import urllib.request
import uuid

MODEL = "deepseek/deepseek-v4.1-flash-1017"
QUESTIONS = [
    "Who gave Dorothy the silver shoes?",
    "What did the Wizard give the Tin Woodman?",
    "Where did the Scarecrow get his brains?",
    "How did Dorothy get back to Kansas?",
    "What was in the Wizard's green bottle?",
    "Who killed the Wicked Witch of the West?",
]


def contexts(path):
    """The passage block printed by `lab ask --passages` (51 chapters): Oz alone (25 chapters) and all three books."""
    blocks = open(path, encoding="utf-8").read().split("\n\nPassage ")
    blocks[50] = blocks[50].split("\n\n")[0]  # the answer printed after the passages
    if len(blocks) != 51 or not blocks[25].startswith("26: Alice"):
        sys.exit(f"Unexpected passage block: {len(blocks)} passages")
    return {"book (oz)": "\n\nPassage ".join(blocks[:25]), "all": "\n\nPassage ".join(blocks)}


def call(key, system, context, question):
    body = {
        "model": MODEL,
        "temperature": 0,
        "max_tokens": 200,
        "reasoning_effort": "none",
        "stream": True,
        "stream_options": {"include_usage": True},
        "messages": [
            {"role": "system", "content": system},
            {"role": "user", "content": f"<passages>\n{context}\n</passages>\n\nQuestion: {question}"},
        ],
    }
    request = urllib.request.Request(
        "https://openrouter.ai/api/v1/chat/completions",
        data=json.dumps(body).encode("utf-8"),
        headers={"Authorization": f"Bearer {key}", "Content-Type": "application/json"},
    )
    started, first, usage = time.perf_counter(), None, {}
    with urllib.request.urlopen(request, timeout=300) as response:
        for raw in response:
            line = raw.decode("utf-8").strip()
            if not line.startswith("data: ") or line == "data: [DONE]":
                continue
            data = json.loads(line[6:])
            if first is None and data.get("choices") and data["choices"][0].get("delta", {}).get("content"):
                first = time.perf_counter() - started
            usage = data.get("usage") or usage
    return first, time.perf_counter() - started, usage


def main():
    context_file, prompt_file, out_file = sys.argv[1:4]
    key = os.environ["OPENROUTER_KEY"]
    system = open(prompt_file, encoding="utf-8").read()
    rows = []
    for name, context in contexts(context_file).items():
        for mode in ["cached", "uncached"]:
            for question in QUESTIONS:
                prompt = system if mode == "cached" else f"Request {uuid.uuid4()}.\n{system}"
                ttft, total, usage = call(key, prompt, context, question)
                rows.append({
                    "context": name,
                    "mode": mode,
                    "ttft_ms": round((ttft or total) * 1000),
                    "total_ms": round(total * 1000),
                    "input": usage.get("prompt_tokens"),
                    "cached": (usage.get("prompt_tokens_details") or {}).get("cached_tokens", 0),
                    "cost": usage.get("cost"),
                })
                print(rows[-1], flush=True)
    with open(out_file, "w", encoding="utf-8", newline="\n") as f:
        json.dump(rows, f, indent=1)
    for name in ["book (oz)", "all"]:
        for mode in ["cached", "uncached"]:
            r = [x for x in rows if x["context"] == name and x["mode"] == mode]
            print(
                f"{name} {mode}: ttft median {statistics.median(x['ttft_ms'] for x in r):.0f} ms, "
                f"total median {statistics.median(x['total_ms'] for x in r):.0f} ms, max {max(x['total_ms'] for x in r)} ms, "
                f"cached share {sum(x['cached'] or 0 for x in r) / sum(x['input'] or 1 for x in r):.2f}, "
                f"USD {sum(x['cost'] or 0 for x in r):.4f}"
            )


if __name__ == "__main__":
    main()
