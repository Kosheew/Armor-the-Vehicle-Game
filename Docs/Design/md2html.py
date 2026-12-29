"""Convert a simple Markdown design doc to a standalone dark-theme HTML page.

Usage: python md2html.py <input.md> <output.html>
"""
import html
import base64
import os
import re
import sys

src, dst = sys.argv[1], sys.argv[2]
lines = open(src, encoding="utf-8").read().split("\n")


def inline(t):
    t = html.escape(t, quote=False)
    t = re.sub(r"`([^`]+)`", r"<code>\1</code>", t)
    t = re.sub(r"\*\*([^*]+)\*\*", r"<b>\1</b>", t)
    return re.sub(r"!\[([^\]]*)\]\(([^)]+)\)", img, t)


def img(m):  # embed the picture so the page stays one file
    path = os.path.join(os.path.dirname(src), m.group(2))
    data = base64.b64encode(open(path, "rb").read()).decode()
    return '<figure><img src="data:image/jpeg;base64,%s" alt="%s"><figcaption>%s</figcaption></figure>' % (data, m.group(1), m.group(1))


out, i, title = [], 0, "Doc"
while i < len(lines):
    l = lines[i]
    if l.startswith("# "):
        title = l[2:]
        out.append("<h1>%s</h1>" % inline(l[2:]))
        i += 1
    elif l.startswith("## "):
        out.append("<h2>%s</h2>" % inline(l[3:]))
        i += 1
    elif l.startswith("### "):
        out.append("<h3>%s</h3>" % inline(l[4:]))
        i += 1
    elif l.startswith("|"):
        rows = []
        while i < len(lines) and lines[i].startswith("|"):
            rows.append([c.strip() for c in lines[i].strip().strip("|").split("|")])
            i += 1
        out.append("<table>")
        out.append("<tr>" + "".join("<th>%s</th>" % inline(c) for c in rows[0]) + "</tr>")
        for r in rows[2:]:
            out.append("<tr>" + "".join("<td>%s</td>" % inline(c) for c in r) + "</tr>")
        out.append("</table>")
    elif re.match(r"^- ", l):
        out.append("<ul>")
        while i < len(lines) and re.match(r"^- ", lines[i]):
            out.append("<li>%s</li>" % inline(lines[i][2:]))
            i += 1
        out.append("</ul>")
    elif re.match(r"^\d+\. ", l):
        out.append("<ol>")
        while i < len(lines) and re.match(r"^\d+\. ", lines[i]):
            out.append("<li>%s</li>" % inline(re.sub(r"^\d+\. ", "", lines[i])))
            i += 1
        out.append("</ol>")
    elif l.strip() == "":
        i += 1
    else:
        out.append("<p>%s</p>" % inline(l))
        i += 1

css = """
:root{--bg:#10131f;--panel:#1a1f33;--line:#2c3350;--text:#e8ecf8;--orange:#ff9f1c;--teal:#2ec4b6}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--text);font:16px/1.55 "Segoe UI",system-ui,sans-serif}
main{max-width:1000px;margin:0 auto;padding:32px 20px 80px}
h1{font-size:30px;color:var(--orange);margin:0 0 12px}
h2{font-size:22px;margin:40px 0 12px;padding-bottom:6px;border-bottom:3px solid var(--orange)}
h3{font-size:18px;color:var(--teal)}
table{width:100%;border-collapse:collapse;margin:12px 0 16px;background:var(--panel);border-radius:8px;overflow:hidden;font-size:15px}
th,td{text-align:left;padding:9px 12px;border-bottom:1px solid var(--line);vertical-align:top}
th{background:#232a45;color:var(--orange)}tr:last-child td{border-bottom:0}
code{background:#232a45;padding:1px 6px;border-radius:4px;font-size:14px;color:var(--teal)}
li{margin:4px 0}
figure{display:inline-block;margin:6px 8px 6px 0;vertical-align:top;width:230px}img{width:100%;border-radius:8px;border:1px solid var(--line)}figcaption{font-size:13px;color:#9aa3c7}
@media print{body{background:#fff;color:#000}table,th{background:#fff;color:#000}tr,figure{break-inside:avoid}}
"""
open(dst, "w", encoding="utf-8").write(
    '<!DOCTYPE html><html lang="uk"><head><meta charset="utf-8">'
    '<meta name="viewport" content="width=device-width, initial-scale=1">'
    "<title>%s</title><style>%s</style></head><body><main>%s</main></body></html>"
    % (html.escape(title), css, "\n".join(out))
)
