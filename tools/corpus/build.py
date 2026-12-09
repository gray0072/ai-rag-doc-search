"""Build the Markdown corpus (data/books/<book>/<lang>.md) from downloaded sources.

Usage: python -I build.py <download-dir> <output-dir>
<download-dir> holds pg55.txt, pg11.txt, pg236.txt (Project Gutenberg) and html/*.html (Wikisource, action=render),
as written by download.sh. Wikisource HTML is converted to text here (see html_to_text).
"""
import os, re, sys
from html.parser import HTMLParser

SRC, OUT = sys.argv[1], sys.argv[2]

# ---------- Wikisource HTML -> text ----------
SKIP_CLASSES = ("ws-noexport", "noprint", "mw-editsection", "reference", "references", "pagenumber",
                "licensetemplate", "mw-file-description")
SKIP_TAGS = {"style", "script", "table", "figure", "figcaption", "sup"}
BLOCK = {"p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "li", "dd", "dt", "blockquote", "center"}
VOID = {"br", "img", "hr", "meta", "link", "input", "wbr", "source", "col", "area", "base", "embed", "param", "track"}

class _P(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True); self.out = []; self.stack = []; self.skip = 0
    def handle_starttag(self, tag, attrs):
        a = dict(attrs); cls = a.get("class") or ""
        if tag in VOID:
            if tag == "br" and not self.skip: self.out.append("\n")
            return
        skip = (tag in SKIP_TAGS or any(c in cls for c in SKIP_CLASSES)
                or "display:none" in (a.get("style") or "").replace(" ", ""))
        self.stack.append((tag, skip))
        if skip: self.skip += 1; return
        if self.skip: return
        if tag in BLOCK: self.out.append("\n\n")
        if re.fullmatch(r"h[1-6]", tag): self.out.append("\u0001")
    def handle_endtag(self, tag):
        if tag in VOID: return
        while self.stack:
            t, sk = self.stack.pop()
            if sk: self.skip -= 1
            if t == tag: break
        if not self.skip and tag in BLOCK: self.out.append("\n\n")
    def handle_data(self, d):
        if not self.skip: self.out.append(d)

def html_to_text(path):
    p = _P(); p.feed(open(path, encoding="utf-8").read())
    t = "".join(p.out)
    t = t.replace("\xa0", " ").replace("\u200e", "").replace("\u00ad", "")
    lines = [re.sub(r"[ \t]+", " ", l).strip() for l in t.split("\n")]
    t = re.sub(r"\n{3,}", "\n\n", "\n".join(lines)).strip()
    return t  # headings start with \u0001

def blocks(text, join_lines):
    """Split into paragraphs. join_lines: single newlines inside a block are soft wraps (OCR);
    otherwise every line is its own paragraph."""
    out = []
    for b in re.split(r"\n\s*\n", text):
        b = b.strip()
        if not b: continue
        if join_lines: out.append(re.sub(r"\s*\n\s*", " ", b))
        else: out.extend(l.strip() for l in b.split("\n") if l.strip())
    return out

def drop_headings(paras, n_after=0):
    """Remove Wikisource heading paragraphs (and n_after following subtitle paragraphs of the first heading)."""
    res, i, first = [], 0, True
    while i < len(paras):
        if paras[i].startswith("\u0001"):
            i += 1
            if first: i += n_after; first = False
            continue
        res.append(paras[i]); i += 1
    return res

# ---------- Project Gutenberg ----------
def gutenberg_body(path):
    t = open(path, encoding="utf-8").read().replace("\r\n", "\n")
    s = t.index("\n", t.index("*** START OF")) + 1
    e = t.index("*** END OF")
    return t[s:e]

def gutenberg_paras(text):
    """Prose blocks are joined into one line; indented blocks are verse and keep their lines."""
    out = []
    for b in re.split(r"\n\s*\n", text):
        if not b.strip(): continue
        lines = [l for l in b.split("\n") if l.strip()]
        if all(l.startswith("  ") for l in lines):
            out.append(("verse", [l.strip() for l in lines]))
        else:
            out.append(("prose", re.sub(r"\s*\n\s*", " ", b.strip())))
    return out

def split_gutenberg(body, heading_re, title_from_next):
    """Return [(title, paras)] split at lines matching heading_re."""
    lines = body.split("\n"); idx = [i for i, l in enumerate(lines) if re.fullmatch(heading_re, l.strip())]
    chapters = []
    for k, i in enumerate(idx):
        end = idx[k + 1] if k + 1 < len(idx) else len(lines)
        head = lines[i].strip(); j = i + 1
        if title_from_next:
            while not lines[j].strip(): j += 1
            head = f"{head.rstrip('.')}. {lines[j].strip()}"; j += 1
        chapters.append((head, gutenberg_paras("\n".join(lines[j:end]))))
    return chapters, "\n".join(lines[:idx[0]])

# ---------- Markdown ----------
def md_paras(paras):
    out = []
    for p in paras:
        if isinstance(p, tuple):
            kind, val = p
            out.append("> " + "  \n> ".join(val) if kind == "verse" else val)
        else:
            out.append(p)
    return "\n\n".join(out)

def write(book, lang, title, meta, chapters):
    d = os.path.join(OUT, book); os.makedirs(d, exist_ok=True)
    parts = [f"# {title}", "\n".join(f"<!-- {k}: {v} -->" for k, v in meta.items())]
    for head, paras in chapters:
        parts.append(f"## {head}\n\n{md_paras(paras)}")
    text = "\n\n".join(parts).strip() + "\n"
    text = text.replace("\u2028", " ")
    open(os.path.join(d, f"{lang}.md"), "w", encoding="utf-8", newline="\n").write(text)
    print(book, lang, len(chapters), "chapters", len(text), "chars")

H = lambda name: os.path.join(SRC, "html", name + ".html")

# Oz, English
body = gutenberg_body(os.path.join(SRC, "pg55.txt"))
ch, front = split_gutenberg(body, r"Chapter [IVXL]+", True)
intro = front[front.rindex("\nIntroduction\n") + 1:]
intro = intro[intro.index("\n"):]
ch.insert(0, ("Introduction", gutenberg_paras(intro)))
write("oz", "en", "The Wonderful Wizard of Oz", {
    "author": "L. Frank Baum", "published": "1900", "language": "en", "translator": "—",
    "source": "Project Gutenberg #55, https://www.gutenberg.org/ebooks/55", "license": "Public domain"}, ch)

# Alice, English
body = gutenberg_body(os.path.join(SRC, "pg11.txt"))
ch, _ = split_gutenberg(body, r"CHAPTER [IVXL]+\.", True)
ch = [(re.sub(r"^CHAPTER", "Chapter", h), p) for h, p in ch]
write("alice", "en", "Alice's Adventures in Wonderland", {
    "author": "Lewis Carroll", "published": "1865", "language": "en", "translator": "—",
    "source": "Project Gutenberg #11, https://www.gutenberg.org/ebooks/11", "license": "Public domain"}, ch)

# Jungle Book, English: chapter titles are the contents entries
body = gutenberg_body(os.path.join(SRC, "pg236.txt"))
toc_start = body.index("Contents"); first = body.index("\nMowgli’s Brothers\n", toc_start + 30)
toc = [l.strip() for l in body[toc_start:first].split("\n")[1:] if l.strip()]
lines = body[first:].split("\n"); idx = []
want = list(toc)
for i, l in enumerate(lines):
    if want and l.strip() == want[0] and not l.startswith(" "):
        idx.append(i); want.pop(0)
assert not want, want
ch = []
for k, i in enumerate(idx):
    end = idx[k + 1] if k + 1 < len(idx) else len(lines)
    ch.append((lines[i].strip(), gutenberg_paras("\n".join(lines[i + 1:end]))))
write("jungle-book", "en", "The Jungle Book", {
    "author": "Rudyard Kipling", "published": "1894", "language": "en", "translator": "—",
    "source": "Project Gutenberg #236, https://www.gutenberg.org/ebooks/236", "license": "Public domain"}, ch)

# Alice, Swedish (Nino Runeberg 1921), one Wikisource page per chapter; OCR lines are soft-wrapped
sv_alice = ["Ner i kaninhålet", "Tårefloden", "Kapplöpning och sagosoppa", "Kaninen och Ville och vad kaninen ville",
            "Larvens råd", "Gris med peppar", "En galen tebjudning", "Drottningens krocketspel",
            "Den falska sköldpaddskalvens historia", "Hummerkadriljen", "Stulna tårtor", "Alices vittnesmål"]
roman = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII", "XIII", "XIV"]
ch = []
for n, t in enumerate(sv_alice, 1):
    paras = drop_headings(blocks(html_to_text(H(f"alice-sv-{n:02}")), True), n_after=1)
    ch.append((f"Kapitel {roman[n-1]}. {t}", paras))
ch.append(("Efterskrift", drop_headings(blocks(html_to_text(H("alice-sv-13")), True))))
write("alice", "sv", "Alices äventyr i underlandet", {
    "author": "Lewis Carroll", "published": "1921 (Holger Schildts förlag)", "language": "sv",
    "translator": "Nino Runeberg (1874–1934)",
    "source": "Svenska Wikisource, https://sv.wikisource.org/wiki/Alices_äventyr_i_underlandet",
    "license": "Public domain"}, ch)

# Jungle Book, Swedish (Tom Wilson 1915)
sv_jungle = ["Mowglis bröder", "Seeoneeflockens jaktsång", "Kaas jakt", "Bandarlogs vandringslåt", "Tiger-tiger",
             "Mowglis sång", "Den vita sälen", "Lukannon", "Rikki-tikki-tavi", "Darzees lovsång",
             "Toomai vid elefanterna", "Shiv och gräshoppan", "I drottningens tjänst", "Stridsdjurens paradsång"]
ch = [(t, drop_headings(blocks(html_to_text(H(f"jungle-sv-{n:02}")), True))) for n, t in enumerate(sv_jungle, 1)]
write("jungle-book", "sv", "Djungelboken", {
    "author": "Rudyard Kipling", "published": "1915 (Björck & Börjesson)", "language": "sv",
    "translator": "Tom Wilson (1849–1923)",
    "source": "Svenska Wikisource, https://sv.wikisource.org/wiki/Djungelboken", "license": "Public domain"}, ch)

# Jungle Book, Russian (E. M. Chistyakova-Ver 1916); several songs are missing on Wikisource
ru_jungle = [("00", "Предисловие автора"), ("01", "Братья Маугли"), ("02", "Охота питона Каа"),
             ("02b", "Дорожная песня Бандар-логов"), ("03", "Тигр! Тигр!"), ("04", "Белый котик"),
             ("05", "Рикки-Тикки-Тави"), ("06", "Маленький Тумаи"), ("07", "Слуги её величества")]
ch = [(t, drop_headings(blocks(html_to_text(H(f"jungle-ru-{k}")), False))) for k, t in ru_jungle]
write("jungle-book", "ru", "Книга джунглей", {
    "author": "Редьярд Киплинг", "published": "1916", "language": "ru",
    "translator": "Е. М. Чистякова-Вэр; «Дорожная песня Бандар-логов» — М. А. Фроман",
    "source": "Русская Викитека, https://ru.wikisource.org/wiki/Книга_джунглей",
    "note": "Most songs between the stories are not on Wikisource and are missing here",
    "license": "Public domain"}, ch)

# Alice, Russian (A. D'Aktil 1923, an adaptation "for Russian children"); one page, chapters marked "ГЛАВА N."
paras = blocks(html_to_text(H("alice-ru")), False)
ch, cur, i = [], None, 0
while i < len(paras):
    p = paras[i]
    if p.startswith("\u0001ГЛАВА"):
        n = len(ch) + 1
        cur = (f"Глава {roman[n-1]}. {paras[i+1].rstrip('.')}", []); ch.append(cur); i += 2; continue
    if cur is not None and not p.startswith("\u0001"): cur[1].append(p)
    i += 1
write("alice", "ru", "Алиса в стране чудес", {
    "author": "Льюис Кэрролл", "published": "1923 (Изд-во Л. Д. Френкель)", "language": "ru",
    "translator": "А. Д’Актиль (1890–1942), «переработал для русских детей» — a free adaptation, not a close translation",
    "source": "Русская Викитека, https://ru.wikisource.org/wiki/Алиса_в_стране_чудес_(Кэрролл;_Д’Актиль)",
    "license": "Public domain"}, ch)
