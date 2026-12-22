/** Milliseconds as "812 ms" or "3.4 s". */
export function formatMs(ms: number): string {
  return ms < 1000 ? `${String(Math.round(ms))} ms` : `${(ms / 1000).toFixed(1)} s`;
}

/** A token count with thousands separators: "9,000". */
export function formatTokens(tokens: number): string {
  return tokens.toLocaleString("en-US");
}

/** US dollars, four decimals below a cent ("$0.0012"); null: no price. */
export function formatUsd(usd: number | null | undefined): string | null {
  if (usd === null || usd === undefined) {
    return null;
  }
  return `$${usd.toFixed(usd > 0 && usd < 0.01 ? 4 : 2)}`;
}

const languageNames: Record<string, string> = { en: "English", ru: "Russian", sv: "Swedish" };

export function languageName(code: string | null | undefined): string {
  return code ? (languageNames[code] ?? code) : "";
}

/** A date as "Dec 22, 14:05" in the browser's time zone. */
export function formatDate(iso: string): string {
  return new Date(iso).toLocaleString("en-US", {
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  });
}
