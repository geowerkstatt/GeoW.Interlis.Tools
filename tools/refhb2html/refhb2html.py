#!/usr/bin/env python3
"""Convert the INTERLIS 2.3 reference manual (eCH-0031 V1.00) from PDF to anchored HTML.

The output follows docs/interlis2-referenzhandbuch.html (the INTERLIS 2.4 manual): a sidebar with the table of
contents, headings anchored as #s<number> and #anhang-<letter>, paragraphs anchored relative to their section
(#s2.5.1-4, #anhang-A-3; #p<page>-<n> before chapter 1), page markers #page-<n> (PDF page numbers), code in
monospace blocks, and the figures embedded as images above their captions. Text is kept as printed, including
hyphenation at line ends.

The PDF is read through `pdftohtml -xml`, which gives every text run with its position and font. That is enough to
  - drop the running headers and footers and the printed table of contents (pages 4-6, and the eCH contents on page 2),
  - recognise headings by matching the printed table of contents,
  - recognise code by its font (Courier New) and keep its column alignment,
  - split paragraphs at vertical gaps, blank lines, bullets and font changes,
  - find each figure as the region between its caption and the body text above it; the text runs inside that region
    are labels of the drawing and are dropped, the region is rendered with pdftoppm and embedded as a PNG.

Afterwards, prose paragraphs that a page break split mid-sentence are merged again, and so are EBNF productions
(`Name = ... .`) that a blank line or page break split into several code blocks.

Usage:
    refhb2html.py <source.pdf> <out.html>

Requires poppler-utils (pdftohtml, pdftoppm). No Python packages beyond the standard library.
"""
import html
import os
import re
import struct
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
import zlib
from collections import Counter, defaultdict

TITLE = "eCH-0031 INTERLIS 2-Referenzhandbuch V1.00 (INTERLIS 2.3)"
SIDEBAR_TITLE = "eCH-0031 INTERLIS 2-Referenzhandbuch (2.3)"
TOC_PAGES = (4, 5, 6)                 # the printed table of contents, dropped
ECH_TOC_PAGE = 2                      # eCH cover page 2: its "Inhalt" block is dropped, its status note kept
HEADER_MAX_TOP = 45                   # running headers of the manual's pages (at 33)
ECH_PAGES = {1: 72, 2: 72, 3: 0, 196: 72}  # the eCH pages have their header lower (58/69), the title page none
FOOTER_MIN_TOP = 790                  # running footers at 797/801
MARGIN = 71                           # left edge of the text column in points
INDEX_FIRST_PAGE = 192                # Anhang L (Index) is set in two columns
COLUMN_SPLIT = 318                    # x position between the two index columns
FIGURE_DPI = 150
FIGURE_JPEG_QUALITY = 80
FIGURE_X0, FIGURE_X1 = 60, 548        # horizontal extent of a figure crop (the text column plus a little)

FIGURE_LIST_PAGE = 7                  # the printed list of figures: its entries look like captions

# Unnumbered headings before chapter 1, matched by their text on the given page.
FRONT_HEADINGS = {7: ("figurenverzeichnis", "Figurenverzeichnis"), 8: ("vorwort", "Vorwort")}

# Symbol font glyphs (private use area U+F0xx) mapped to Unicode, after the Adobe Symbol encoding.
SYMBOL = {
    0xAE: "→", 0xAC: "←", 0xB7: "•", 0xD7: "⋅", 0x3D: "=", 0x2D: "−", 0x2B: "+", 0x28: "(", 0x29: ")",
    0x3E: ">", 0x3C: "<", 0x44: "Δ", 0xB3: "≥", 0xA3: "≤", 0xB9: "≠", 0xB4: "×",
}
# Bracket pieces of typeset formulas (U+F0E6-F0FE); they only make sense in the rendered figure.
SYMBOL_DROP = set(range(0xE6, 0xFF))


def symbol_char(ch):
    code = ord(ch)
    if 0xF000 <= code <= 0xF0FF:
        low = code - 0xF000
        if low in SYMBOL:
            return SYMBOL[low]
        if low in SYMBOL_DROP:
            return ""
        return chr(low) if 0x20 <= low < 0x7F else ""
    return ch


class Run:
    """One text run of pdftohtml: a piece of text in one font at one position (points, origin top left)."""

    def __init__(self, top, left, width, height, font, text):
        self.top, self.left, self.width, self.height = top, left, width, height
        self.font = font
        self.text = "".join(symbol_char(c) for c in text)

    @property
    def right(self):
        return self.left + self.width

    @property
    def mono(self):
        return "Courier" in self.font["family"]

    @property
    def size(self):
        return self.font["size"]

    @property
    def bold(self):
        return "Bold" in self.font["family"]


class Line:
    """The runs that share a baseline, left to right."""

    def __init__(self, page, runs):
        self.page = page
        self.runs = sorted(runs, key=lambda r: r.left)
        self.top = min(r.top for r in runs)
        self.bottom = max(r.top + r.height for r in runs)
        visible = [r for r in self.runs if r.text.strip()] or self.runs
        chars = Counter()
        for r in visible:
            chars[(r.mono, r.bold, r.size)] += max(1, len(r.text.strip()))
        (self.mono, self.bold, self.size), _ = chars.most_common(1)[0]
        self.italic = all("Italic" in r.font["family"] for r in visible)
        self.left = min(r.left for r in visible)
        self.right = max(r.right for r in visible)
        self.tabular = False
        self.text = self._compose()

    def _compose(self):
        """The line as text: monospace runs at their exact columns, prose runs joined with single spaces."""
        out = ""
        prev = None
        for r in self.runs:
            text = r.text
            if not r.mono:
                text = re.sub(r"\s+", " ", text)          # justified prose carries double spaces
            if self.mono or r.mono:
                column = round((r.left - MARGIN) / (0.6 * r.size))
            else:
                column = round((r.left - MARGIN) / 5.0)
            if prev is None:
                out = " " * max(0, column)
                if not self.mono:
                    text = text.lstrip()
            else:
                gap = r.left - prev.right
                if gap > 12:
                    self.tabular = self.tabular or not self.mono
                    out = out.rstrip() + " " * max(1, column - len(out.rstrip()))
                    text = text.lstrip()
                elif self.mono and r.mono and gap > 1:
                    out += " " * max(0, column - len(out))
                elif gap > 1.5 and out and not out.endswith(" ") and not text.startswith(" "):
                    out += " "
            out += text
            prev = r
        return out.rstrip()

    @property
    def width(self):
        return self.right - self.left


def read_pages(pdf, workdir):
    base = os.path.join(workdir, "doc")
    subprocess.run(["pdftohtml", "-xml", "-i", "-q", "-zoom", "1", "-fontfullname", pdf, base], check=True)
    root = ET.parse(base + ".xml").getroot()
    fonts = {}
    pages = {}
    for page in root.iter("page"):
        for spec in page.iter("fontspec"):
            fonts[spec.get("id")] = {"size": int(spec.get("size")), "family": spec.get("family")}
        runs = []
        for t in page.iter("text"):
            runs.append(Run(int(t.get("top")), int(t.get("left")), int(t.get("width")), int(t.get("height")),
                            fonts[t.get("font")], "".join(t.itertext())))
        pages[int(page.get("number"))] = runs
    return pages


def group_lines(page, runs):
    """Cluster runs into lines: a run joins a line whose top is within 3 points (bullets, sub- and superscripts)."""
    lines = []
    for r in sorted(runs, key=lambda r: (r.top, r.left)):
        for line in reversed(lines[-3:]):
            if abs(r.top - line[0].top) <= 3 or (r.size <= 6 and line[0].top - 4 <= r.top <= line[0].top + 6):
                line.append(r)
                break
        else:
            lines.append([r])
    return [Line(page, l) for l in lines]


def page_lines(page, runs):
    """The content lines of a page in reading order, without running header and footer."""
    runs = [r for r in runs if ECH_PAGES.get(page, HEADER_MAX_TOP) < r.top < FOOTER_MIN_TOP]
    if page >= INDEX_FIRST_PAGE and page <= INDEX_FIRST_PAGE + 3:
        left = [r for r in runs if r.left < COLUMN_SPLIT]
        right = [r for r in runs if r.left >= COLUMN_SPLIT]
        return group_lines(page, left) + group_lines(page, right)
    return group_lines(page, runs)


def read_toc(pages):
    """[(number or 'Anhang X', title, page)] from the printed table of contents."""
    lines = []
    for p in TOC_PAGES:
        lines += [l.text.strip() for l in page_lines(p, pages[p]) if l.text.strip()]
    entries = []
    pending = ""
    for text in lines:
        text = re.sub(r"\s+", " ", text)
        if pending:
            text = pending + " " + text
            pending = ""
        m = re.match(r"^(.*?)\s*\.{3,}\s*(\d+)$", text) or re.match(r"^(.*?)\s*…\s*(\d+)$", text)
        if not m:
            pending = text
            continue
        head, page = m.group(1).strip(), int(m.group(2))
        if (num := re.match(r"^(\d+(?:\.\d+)*)\s+(.+)$", head)):
            entries.append((num.group(1), num.group(2).strip(), page))
        elif (app := re.match(r"^Anhang ([A-Z])\s+(.+)$", head)):
            entries.append(("Anhang " + app.group(1), app.group(2).strip(), page))
    return entries


def norm(s):
    return re.sub(r"[^0-9A-Za-zÄÖÜäöüß]", "", s).lower()


def is_body(line):
    """A line of running text or code, as opposed to a label or formula piece inside a drawing: code, a heading, or
    at least 20 characters of body text (Arial 10) that make up most of the line and are not spread like a table."""
    if line.mono or line.heading:
        return True
    visible = [r for r in line.runs if r.text.strip()]
    body = sum(len(r.text.strip()) for r in visible if r.size == 10 and r.font["family"].startswith("Arial"))
    total = sum(len(r.text.strip()) for r in visible)
    return body >= 20 and body >= 0.7 * total and not line.tabular


def ends_paragraph(lines, j):
    """A short last line of a paragraph: body text at the left margin directly below a body line."""
    line, above = lines[j], lines[j - 1] if j > 0 else None
    return above is not None and above.page == line.page and is_body(above) and not above.mono \
        and abs(line.left - MARGIN) <= 2 and line.size == 10 and line.top - above.top <= 16


def find_figures(lines):
    """Mark figure regions: for each caption, the lines between it and the body text above are drawing labels."""
    figures = []
    for i, line in enumerate(lines):
        if not line.caption or not line.caption.startswith("Figur"):
            continue
        j = i - 1
        while j >= 0 and lines[j].page == line.page and not is_body(lines[j]) and not lines[j].caption \
                and not lines[j].caption_continued and not ends_paragraph(lines, j):
            j -= 1
        top = lines[j].bottom + 2 if j >= 0 and lines[j].page == line.page else HEADER_MAX_TOP + 4
        for k in range(j + 1, i):
            lines[k].in_figure = True
        figures.append((line, top, line.top - 2))
    return figures


CAPTION = re.compile(r"^(Figur [A-Z]?\.?\d+|Tabelle \d+):")


def classify(pages, toc):
    """All content lines of the document with heading, caption and figure marks."""
    lines = []
    for p in sorted(pages):
        if p in TOC_PAGES:
            continue
        page = page_lines(p, pages[p])
        if p == ECH_TOC_PAGE:
            texts = [l.text.strip() for l in page]
            start = texts.index("Inhalt") if "Inhalt" in texts else None
            end = texts.index("Status") if "Status" in texts else None
            if start is not None and end is not None:
                page = page[:start] + page[end:]
        lines += page
    caption = None
    for line in lines:
        line.heading = None
        line.caption = None
        line.caption_continued = False
        line.in_figure = False
        stripped = line.text.strip()
        if not line.mono and line.size == 9 and CAPTION.match(stripped) and line.page != FIGURE_LIST_PAGE:
            line.caption = stripped
            caption = line
        elif caption and not line.mono and line.size == 9 and line.page == caption.page and stripped \
                and 0 < line.top - previous.top < 14:
            # A caption wraps onto further lines in the same font; they belong to it.
            line.caption_continued = True
            caption.caption += " " + stripped
        else:
            caption = None
        previous = line

    # Headings from the printed table of contents, in order; the title may wrap onto following lines. Headings are
    # bold, except the fourth level (2.2.8.1), which is italic.
    remaining = list(toc)
    missing = []
    for idx, line in enumerate(lines):
        if line.mono or not remaining or not (line.bold or line.italic):
            continue
        text = re.sub(r"\s+", " ", line.text.strip())
        for position, entry in enumerate(remaining[:8]):
            number, title, _ = entry
            if text.startswith(number + " ") or text == number:
                rest = text[len(number):].strip()
                k = idx
                while len(norm(rest)) < len(norm(title)) and k + 1 < len(lines) \
                        and (lines[k + 1].bold or lines[k + 1].italic) and lines[k + 1].page == line.page \
                        and lines[k + 1].top - lines[k].top < 30:
                    k += 1
                    rest = (rest[:-1] if rest.endswith("-") else rest + " ") + lines[k].text.strip()
                    lines[k].absorbed = True
                if norm(title).startswith(norm(rest)[:12]) or norm(rest).startswith(norm(title)[:12]):
                    line.heading = (number, title)
                    missing += remaining[:position]
                    remaining = remaining[position + 1:]
                    break
    for line in lines:
        text = line.text.strip()
        if line.page in FRONT_HEADINGS and line.size >= 14 and text == FRONT_HEADINGS[line.page][1]:
            line.heading = ("front", FRONT_HEADINGS[line.page])
        elif line.size >= 14 and line.bold and (m := re.match(r"^Anhang ([M-O]) – (.+)$", text)):
            line.heading = ("Anhang " + m.group(1), "– " + m.group(2))
    missing += remaining
    lines = [l for l in lines if not getattr(l, "absorbed", False)]
    return lines, missing


def blocks_of(lines):
    """Turn lines into blocks: page breaks, headings, figures, paragraphs (lists of lines)."""
    blocks = []
    current = None
    page = None
    prev = None

    def flush():
        nonlocal current
        if current:
            blocks.append({"t": "par", "lines": current})
        current = None

    for line in lines:
        if line.in_figure:
            continue
        if line.page != page:
            flush()
            page = line.page
            blocks.append({"t": "pb", "page": page})
            prev = None
        if line.heading:
            flush()
            blocks.append({"t": "sec", "heading": line.heading, "page": page})
            prev = None
            continue
        if line.caption and line.caption.startswith("Figur") and getattr(line, "figure", None):
            flush()
            blocks.append({"t": "fig", "figure": line.figure, "caption": line.caption})
        text = line.text
        if not text.strip():
            flush()
            prev = None
            continue
        new = (
            current is None or prev is None
            or line.mono != prev.mono
            or line.top - prev.top > 1.55 * max(line.size, prev.size)
            or text.lstrip().startswith("•")
            or bool(line.caption)
            or (bool(prev.caption or prev.caption_continued) and not line.caption_continued)
            or (line.tabular != prev.tabular and not line.mono)
        )
        if new:
            flush()
            current = []
        current.append(line)
        prev = line
    flush()
    return blocks


def render_par(lines):
    code = all(l.mono for l in lines) or any(l.tabular for l in lines)
    texts = [l.text for l in lines]
    if not code:
        indent = min(len(t) - len(t.lstrip()) for t in texts)
        texts = [t[indent:] for t in texts]
    return code, "\n".join(texts)


TERM = re.compile(r"[.!?:;][\"»'”)\]]?\s*$")
PROD_START = re.compile(r"^\s*[A-Za-z][\w-]*(?:\s+[A-Za-z][\w-]*)*\s*=(\s|$)")
MODEL_DEF_KEYWORDS = {"MODEL", "CONTEXT", "CLASS", "GRAPHIC", "TOPIC", "STRUCTURE", "SIGN", "REFSYSTEM", "VIEW",
                      "FUNCTION", "UNIT", "LINE", "ASSOCIATION", "DOMAIN"}


def bare_semicolon(text):
    return ";" in re.sub(r"'[^']*'", "", text)


def continues(text, following):
    """True if `following` visibly continues the sentence `text` ends with: a hyphenated or comma-ended line, or a
    continuation that starts in lower case."""
    end, start = text.rstrip(), following.lstrip()
    return bool(end) and bool(start) and (end[-1] in "-," or start[0].islower())


def merge_prose(blocks):
    """Merge a prose paragraph that a page break split mid-sentence; the page marker moves behind it."""
    out = []
    i = 0
    while i < len(blocks):
        b = blocks[i]
        if b["t"] == "par" and not b["code"] and not TERM.search(b["text"]) and i + 2 < len(blocks) \
                and blocks[i + 1]["t"] == "pb" and blocks[i + 2]["t"] == "par" and not blocks[i + 2]["code"] \
                and not CAPTION.match(blocks[i + 2]["text"]) and not CAPTION.match(b["text"]) \
                and continues(b["text"], blocks[i + 2]["text"]):
            out.append(dict(b, text=b["text"] + "\n" + blocks[i + 2]["text"]))
            out.append(blocks[i + 1])
            i += 3
            continue
        out.append(b)
        i += 1
    return out


def merge_grammar(blocks):
    """Merge code blocks that together form one EBNF production (opened by `Name =`, closed by a final `.`)."""
    out = []
    i = 0
    while i < len(blocks):
        b = blocks[i]
        first = b.get("text", "").split("\n")[0]
        word = re.match(r"\s*([A-Za-z][\w-]*)", first)
        if b["t"] == "par" and b["code"] and PROD_START.match(first) and not bare_semicolon(b["text"]) \
                and not b["text"].rstrip().endswith(".") and not (word and word.group(1) in MODEL_DEF_KEYWORDS):
            parts, breaks, j = [b["text"]], [], i + 1
            closed = False
            while j < len(blocks):
                n = blocks[j]
                if n["t"] == "pb":
                    breaks.append(n)
                    j += 1
                    continue
                if n["t"] != "par" or not n["code"] or bare_semicolon(n["text"]) \
                        or PROD_START.match(n["text"].split("\n")[0]):
                    break
                parts.append(n["text"])
                j += 1
                if n["text"].rstrip().endswith("."):
                    closed = True
                    break
            if closed:
                out.append(dict(b, text="\n".join(parts)))
                out.extend(breaks)
                i = j
                continue
        out.append(b)
        i += 1
    return out


def png_bytes(width, height, rows, gray):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)
    raw = b"".join(b"\x00" + row for row in rows)
    header = struct.pack(">IIBBBBB", width, height, 8, 0 if gray else 2, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")


def render_figure(pdf, page, top, bottom, workdir):
    """Render the band [top, bottom] of a page, trim the white border, encode as PNG (gray unless coloured)."""
    scale = FIGURE_DPI / 72
    x, y = int(FIGURE_X0 * scale), int(top * scale)
    w, h = int((FIGURE_X1 - FIGURE_X0) * scale), max(1, int((bottom - top) * scale))
    base = os.path.join(workdir, f"fig{page}_{top}")
    subprocess.run(["pdftoppm", "-r", str(FIGURE_DPI), "-f", str(page), "-l", str(page), "-x", str(x), "-y", str(y),
                    "-W", str(w), "-H", str(h), "-singlefile", pdf, base], check=True)
    data = open(base + ".ppm", "rb").read()
    m = re.match(rb"P6\s+(\d+)\s+(\d+)\s+(\d+)\s", data)
    width, height = int(m.group(1)), int(m.group(2))
    pixels = data[m.end():]
    stride = width * 3
    rows = [pixels[r * stride:(r + 1) * stride] for r in range(height)]
    ink = re.compile(rb"[\x00-\xf0]")
    used = [r for r in range(height) if ink.search(rows[r])]
    if not used:
        return None
    r0, r1 = max(0, used[0] - 6), min(height, used[-1] + 7)
    c0, c1 = stride, 0
    for r in used:
        first = ink.search(rows[r]).start()
        last = stride - ink.search(rows[r][::-1]).start()
        c0, c1 = min(c0, first), max(c1, last)
    c0, c1 = max(0, c0 // 3 - 6), min(width, c1 // 3 + 7)
    rows = [row[c0 * 3:c1 * 3] for row in rows[r0:r1]]
    coloured = any(abs(row[i] - row[i + 1]) > 24 or abs(row[i + 1] - row[i + 2]) > 24
                   for row in rows[::3] for i in range(0, len(row) - 2, 9))
    if coloured:
        # Photos and maps compress far better as JPEG; render the trimmed box again directly in that format.
        subprocess.run(["pdftoppm", "-r", str(FIGURE_DPI), "-f", str(page), "-l", str(page), "-x", str(x + c0),
                        "-y", str(y + r0), "-W", str(c1 - c0), "-H", str(r1 - r0), "-jpeg", "-jpegopt",
                        f"quality={FIGURE_JPEG_QUALITY},optimize=y", "-singlefile", pdf, base + "-c"], check=True)
        return open(base + "-c.jpg", "rb").read(), "image/jpeg"
    rows = [row[1::3] for row in rows]
    return png_bytes(c1 - c0, r1 - r0, rows, True), "image/png"


def assign_ids(blocks):
    section = None
    counters = defaultdict(int)
    page = None
    for b in blocks:
        if b["t"] == "pb":
            page = b["page"]
        elif b["t"] == "sec":
            number, title = b["heading"]
            if number == "front":
                b["id"], b["txt"], b["tag"] = title[0], title[1], "h2"
            elif number.startswith("Anhang"):
                letter = number.split()[1]
                b["id"], b["txt"], b["tag"] = f"anhang-{letter}", f"{number} {title}", "h2"
                section = b["id"]
            else:
                depth = number.count(".")
                b["id"], b["txt"], b["tag"] = f"s{number}", f"{number} {title}", f"h{min(5, depth + 2)}"
                section = b["id"]
        elif b["t"] == "par":
            key = section or f"p{page}"
            counters[key] += 1
            b["id"] = f"{key}-{counters[key]}"


def esc(s):
    return html.escape(s, quote=True)


def render(blocks, source_name):
    toc = []
    body = []
    for b in blocks:
        if b["t"] == "pb":
            body.append(f'<div class="pagebreak" id="page-{b["page"]}"><a href="#page-{b["page"]}">Seite {b["page"]}</a></div>')
        elif b["t"] == "sec":
            level = int(b["tag"][1])
            toc.append(f'<a class="t{level}" href="#{b["id"]}">{esc(b["txt"])}</a>')
            body.append(f'<{b["tag"]} class="sec" id="{b["id"]}"><a class="sl" href="#{b["id"]}">{esc(b["txt"])}</a></{b["tag"]}>')
        elif b["t"] == "fig":
            body.append(f'<div class="figure"><img alt="{esc(b["alt"])}" src="data:{b["mime"]};base64,{b["data"]}"></div>')
        elif b["t"] == "par":
            cls = "par code" if b["code"] else "par"
            body.append(f'<div class="{cls}" id="{b["id"]}"><a class="pl" href="#{b["id"]}">{b["id"]}</a><pre>{esc(b["text"])}</pre></div>')
    intro = (
        "<p>HTML-Konversion des offiziellen PDF (Ausgabedatum 2016-09-09, Ausgabe des Referenzhandbuchs vom "
        "2006-04-13) zu Referenzzwecken. Anker: Kapitel <code>#s&lt;Nummer&gt;</code> (z.B. <code>#s2.1</code>), "
        "Absätze kapitelrelativ <code>#s&lt;Nummer&gt;-&lt;Absatz&gt;</code> (z.B. <code>#s1.2-3</code> für den "
        "dritten Absatz von Kapitel 1.2), Anhänge <code>#anhang-&lt;Buchstabe&gt;</code> und "
        "<code>#anhang-&lt;Buchstabe&gt;-&lt;Absatz&gt;</code>, Seiten <code>#page-&lt;N&gt;</code>. Absätze vor "
        "Kapitel 1 verwenden <code>#p&lt;Seite&gt;-&lt;Absatz&gt;</code>.</p>\n"
        f"<p>Quelle: {esc(source_name)}, extrahiert mit pdftohtml -xml (tools/refhb2html/refhb2html.py).</p>"
    )
    return TEMPLATE.format(title=esc(TITLE), sidebar_title=esc(SIDEBAR_TITLE), toc="\n".join(toc), intro=intro,
                           body="\n".join(body))


TEMPLATE = """<!DOCTYPE html>
<html lang="de">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title}</title>
<style>
  :root {{ color-scheme: light; }}
  body {{ margin: 0; background: #fafafa; color: #1c2733; font-family: "Segoe UI", system-ui, sans-serif; }}
  aside#sidebar {{ position: fixed; top: 0; left: 0; bottom: 0; width: 320px; box-sizing: border-box; overflow-y: auto; background: #fff; border-right: 1px solid #d7dde4; padding: 10px 10px 30px 14px; }}
  .sbtitle {{ font-size: 13px; font-weight: 700; padding: 6px 4px 10px; border-bottom: 1px solid #e3e8ee; margin-bottom: 8px; }}
  .sbtitle a {{ color: #1c2733; text-decoration: none; }}
  nav#toc {{ font-size: 12.5px; }}
  nav#toc a {{ display: block; color: #1a5fa8; text-decoration: none; padding: 2px 6px; border-radius: 4px; line-height: 1.35; }}
  nav#toc a:hover {{ background: #f0f4f9; }}
  nav#toc a.t2 {{ font-weight: 600; margin-top: 6px; }}
  nav#toc a.t3 {{ margin-left: 14px; }}
  nav#toc a.t4 {{ margin-left: 28px; }}
  nav#toc a.t5 {{ margin-left: 42px; }}
  nav#toc a.active {{ background: #dbe9f8; color: #0d4d8c; font-weight: 600; }}
  main {{ margin-left: 320px; max-width: 980px; padding: 24px 32px 80px; }}
  @media (max-width: 1100px) {{ aside#sidebar {{ display: none; }} main {{ margin-left: 0; }} }}
  header.doc {{ border-bottom: 2px solid #d7dde4; padding-bottom: 12px; margin-bottom: 16px; }}
  header.doc h1 {{ font-size: 22px; margin: 0 0 4px; }}
  header.doc p {{ margin: 2px 0; color: #5a6b7c; font-size: 13px; }}
  h2.sec, h3.sec, h4.sec, h5.sec {{ margin: 28px 0 8px; }}
  h2.sec {{ font-size: 20px; }} h3.sec {{ font-size: 17px; }} h4.sec {{ font-size: 15px; }} h5.sec {{ font-size: 14px; }}
  .sec, .par {{ scroll-margin-top: 12px; }}
  .sec a.sl {{ color: inherit; text-decoration: none; }}
  .sec a.sl:hover {{ text-decoration: underline; }}
  .par {{ position: relative; padding: 3px 8px; margin: 2px -8px; border-radius: 4px; }}
  .par:hover {{ background: #eef3f8; }}
  .par pre {{ margin: 0; white-space: pre-wrap; word-wrap: break-word; font: 14px/1.55 "Segoe UI", system-ui, sans-serif; }}
  .par.code {{ margin: 6px -8px; }}
  .par.code pre {{ font: 12.5px/1.5 Consolas, "Cascadia Mono", monospace; background: #f4f6f9; border: 1px solid #e3e8ee; border-left: 3px solid #b9c8d8; border-radius: 4px; padding: 8px 12px; }}
  .par.code:hover pre {{ background: #eef3f8; }}
  a.pl {{ float: right; font: 11px Consolas, monospace; color: #93a1b1; text-decoration: none; opacity: 0; margin-left: 12px; }}
  .par:hover a.pl {{ opacity: 1; }}
  :target {{ background: #fff3bf !important; outline: 2px solid #f3c614; }}
  .pagebreak {{ border-top: 1px dashed #c4ccd4; margin: 28px 0 10px; text-align: right; font-size: 11px; }}
  .pagebreak a {{ color: #9aa7b4; text-decoration: none; }}
  .pagebreak a:hover {{ text-decoration: underline; }}
  .figure {{ margin: 12px 0 4px; text-align: center; }}
  .figure img {{ max-width: 100%; height: auto; border: 1px solid #e3e8ee; background: #fff; border-radius: 4px; }}
</style>
</head>
<body>
<aside id="sidebar">
<div class="sbtitle"><a href="#">{sidebar_title}</a></div>
<nav id="toc">
{toc}
</nav>
</aside>
<main>
<header class="doc">
<h1>{title}</h1>
{intro}
</header>
{body}
</main>
<script>
(function () {{
  var sidebar = document.getElementById("sidebar");
  var links = Array.prototype.slice.call(document.querySelectorAll("#toc a"));
  var targets = [];
  links.forEach(function (link) {{
    var el = document.getElementById(link.getAttribute("href").slice(1));
    if (el) targets.push({{ link: link, el: el, top: 0 }});
  }});
  var active = null;
  function recalc() {{
    targets.forEach(function (t) {{ t.top = t.el.getBoundingClientRect().top + window.pageYOffset; }});
  }}
  function setActive(link) {{
    if (link === active) return;
    if (active) active.classList.remove("active");
    active = link;
    if (!link) return;
    link.classList.add("active");
    var linkTop = link.offsetTop - sidebar.scrollTop;
    if (linkTop < 50 || linkTop > sidebar.clientHeight - 50) {{
      sidebar.scrollTop = link.offsetTop - sidebar.clientHeight / 2;
    }}
  }}
  function update() {{
    var y = window.pageYOffset + 90;
    var current = null;
    for (var i = 0; i < targets.length; i++) {{
      if (targets[i].top <= y) current = targets[i]; else break;
    }}
    setActive(current ? current.link : null);
  }}
  var ticking = false;
  window.addEventListener("scroll", function () {{
    if (ticking) return;
    ticking = true;
    window.requestAnimationFrame(function () {{ update(); ticking = false; }});
  }}, {{ passive: true }});
  window.addEventListener("resize", function () {{ recalc(); update(); }});
  window.addEventListener("load", function () {{ recalc(); update(); }});
  recalc();
  update();
}})();
</script>
</body>
</html>
"""


def main():
    pdf, out_path = sys.argv[1], sys.argv[2]
    import base64
    with tempfile.TemporaryDirectory() as workdir:
        pages = read_pages(pdf, workdir)
        toc = read_toc(pages)
        lines, missing = classify(pages, toc)
        for line, top, bottom in find_figures(lines):
            rendered = render_figure(pdf, line.page, top, bottom, workdir) if bottom - top > 12 else None
            if rendered:
                line.figure = rendered
        blocks = blocks_of(lines)
        for b in blocks:
            if b["t"] == "par":
                b["code"], b["text"] = render_par(b["lines"])
            elif b["t"] == "fig":
                data, b["mime"] = b["figure"]
                b["data"] = base64.b64encode(data).decode("ascii")
                b["alt"] = re.sub(r"\s+", " ", b["caption"])
        blocks = merge_grammar(merge_prose(blocks))
        assign_ids(blocks)
        page_html = render(blocks, os.path.basename(pdf))
    with open(out_path, "w", encoding="utf-8", newline="\r\n") as f:
        f.write(page_html)
    figures = [b for b in blocks if b["t"] == "fig"]
    pars = [b for b in blocks if b["t"] == "par"]
    print(f"toc entries: {len(toc)}, headings missing: {missing}", file=sys.stderr)
    print(f"paragraphs: {len(pars)} ({sum(b['code'] for b in pars)} code), figures: {len(figures)}, "
          f"size: {len(page_html) // 1024} KB", file=sys.stderr)


if __name__ == "__main__":
    main()
