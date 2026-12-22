import type { Language } from "@/api/types";

/**
 * Example questions on the empty chat: dev questions of the golden set (evals/datasets/golden.jsonl), so the
 * service answers them from the AI cache the lab filled (no model cost in a demo). One per language and a refusal.
 */
export const exampleQuestions: { question: string; language: Language; note: string }[] = [
  {
    question: "Who threw the Tin Woodman onto the rocks, and who mended him afterwards?",
    language: "en",
    note: "multi-hop, English",
  },
  {
    question: "Кто получил Змеиное слово для Маугли и почему Балу не мог сделать это сам?",
    language: "ru",
    note: "multi-hop, Russian",
  },
  {
    question:
      "Vilken jurymedlem slutade med att skriva med ett finger istället för en penna, och varför?",
    language: "sv",
    note: "multi-hop, Swedish",
  },
  {
    question: "What was Dorothy's surname?",
    language: "en",
    note: "not in the book: a refusal",
  },
];
