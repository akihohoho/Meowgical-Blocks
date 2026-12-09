# Tìm số trang của từng đề mục, hình, bảng trong bản PDF xuất từ Google Docs.
import json, re, sys, unicodedata
import pypdf

def norm(s):
    s = unicodedata.normalize("NFC", s)
    return re.sub(r"\s+", "", s).lower()

def roman(n):
    vals = [(10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i")]
    out = ""
    for v, r in vals:
        while n >= v: out += r; n -= v
    return out

pdf, outline = sys.argv[1], json.load(open("BaoCao_AmThanh/outline.json", encoding="utf-8"))
pages = [norm(p.extract_text() or "") for p in pypdf.PdfReader(pdf).pages]
body_start = next(i for i, p in enumerate(pages) if p.startswith(norm("CHƯƠNG I.")))
toc_pages = [i for i, p in enumerate(pages) if p.startswith(norm("MỤC LỤC"))]
skip = set(range(1, body_start))  # bỏ trang mục lục, danh mục khi tìm đề mục thân bài

def find(text, start=0, front=False):
    key = norm(text)
    for i in range(start, len(pages)):
        if not front and i < body_start: continue
        if key in pages[i]: return i
    return None

res = {}
last = 0
in_front = True
flast = 0
for lvl, text, name in outline["heads"]:
    if text.startswith("CHƯƠNG I."): in_front = False
    if in_front:
        i = next(k for k in range(flast, body_start) if norm(text) in pages[k] and k not in toc_pages[:1] or (k in toc_pages and pages[k].startswith(norm(text))))
        flast = i
        res["T:" + name[4:]] = roman(i + 1)
    else:
        i = find(text, max(last, body_start)); last = i
        res["T:" + name[4:]] = str(i - body_start + 1)
last = body_start
for kind, items in (("Hình", outline["figs"]), ("Bảng", outline["tabs"])):
    last = body_start
    for num, title in items:
        i = find(f"{kind} {num}. {title[:25]}", last); last = i
        res[f"P:{kind}{num}"] = str(i - body_start + 1)
json.dump(res, open("BaoCao_AmThanh/pages.json", "w", encoding="utf-8"), ensure_ascii=False, indent=0)
print("body starts at pdf page", body_start + 1, "of", len(pages)); print(res)
