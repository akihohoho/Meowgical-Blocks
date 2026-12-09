# Dựng báo cáo phần âm thanh của Meowgical Blocks thành file .docx (sau đó tải lên Google Docs).
# Chạy từ thư mục gốc project: python BaoCao_AmThanh/build_report.py
from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_LINE_SPACING, WD_TAB_ALIGNMENT, WD_TAB_LEADER
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

IMG = "BaoCao_AmThanh/images/"
OUT = "BaoCao_AmThanh/BaoCao_AmThanh_MeowgicalBlocks.docx"
FONT = "Times New Roman"

doc = Document()
figs, tabs = [], []          # (số, tên) để làm danh mục
chap = [0]                   # chương hiện tại
fig_n, tab_n = {}, {}


# ---------------- Thiết lập chung ----------------
def set_font(style, size, bold=None, italic=None, color=None):
    style.font.name = FONT
    style.font.size = Pt(size)
    style.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
    style.element.rPr.rFonts.set(qn("w:ascii"), FONT)
    style.element.rPr.rFonts.set(qn("w:hAnsi"), FONT)
    if bold is not None: style.font.bold = bold
    if italic is not None: style.font.italic = italic
    style.font.color.rgb = color or RGBColor(0, 0, 0)


st = doc.styles
normal = st["Normal"]
set_font(normal, 13)
pf = normal.paragraph_format
pf.line_spacing = 1.5
pf.space_after = Pt(6)
pf.space_before = Pt(0)
pf.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
pf.first_line_indent = Cm(1)

for lvl, size, align in [(1, 14, WD_ALIGN_PARAGRAPH.CENTER), (2, 13, WD_ALIGN_PARAGRAPH.LEFT), (3, 13, WD_ALIGN_PARAGRAPH.LEFT)]:
    h = st[f"Heading {lvl}"]
    set_font(h, size, bold=True, italic=(lvl == 3))
    h.paragraph_format.alignment = align
    h.paragraph_format.first_line_indent = Cm(0)
    h.paragraph_format.space_before = Pt(12 if lvl > 1 else 0)
    h.paragraph_format.space_after = Pt(12 if lvl == 1 else 6)
    h.paragraph_format.line_spacing = 1.5
    h.paragraph_format.keep_with_next = True

sec = doc.sections[0]
sec.page_height, sec.page_width = Cm(29.7), Cm(21)
sec.top_margin, sec.bottom_margin = Cm(2), Cm(2)
sec.left_margin, sec.right_margin = Cm(3), Cm(2)


def add_field(par, instr):
    r = par.add_run()
    b = OxmlElement("w:fldChar"); b.set(qn("w:fldCharType"), "begin"); r._r.append(b)
    t = OxmlElement("w:instrText"); t.set(qn("xml:space"), "preserve"); t.text = instr; r._r.append(t)
    s = OxmlElement("w:fldChar"); s.set(qn("w:fldCharType"), "separate"); r._r.append(s)
    r2 = par.add_run("1")
    e = OxmlElement("w:fldChar"); e.set(qn("w:fldCharType"), "end"); r2._r.append(e)


def page_numbering(section, fmt, start=1):
    p = OxmlElement("w:pgNumType"); p.set(qn("w:fmt"), fmt); p.set(qn("w:start"), str(start))
    section._sectPr.append(p)
    section.footer.is_linked_to_previous = False
    fp = section.footer.paragraphs[0]
    fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
    fp.paragraph_format.first_line_indent = Cm(0)
    add_field(fp, "PAGE")


# phần đầu: không in số trang ở chân trang (Google Docs không có kiểu số La Mã); mục lục ghi i, ii, ...


# ---------------- Khối nội dung ----------------
def P(text, indent=True, align=None, italic=False, bold=False, after=None):
    p = doc.add_paragraph()
    if not indent: p.paragraph_format.first_line_indent = Cm(0)
    if align: p.alignment = align
    if after is not None: p.paragraph_format.space_after = Pt(after)
    rich(p, text, italic, bold)
    return p


def rich(p, text, italic=False, bold=False):
    # **đậm** và `code` trong một đoạn
    import re
    for part in re.split(r"(\*\*[^*]+\*\*|`[^`]+`)", text):
        if not part: continue
        if part.startswith("**"):
            r = p.add_run(part[2:-2]); r.bold = True
        elif part.startswith("`"):
            r = p.add_run(part[1:-1]); r.font.name = "Consolas"; r.font.size = Pt(11.5)
        else:
            r = p.add_run(part)
        if italic: r.italic = True
        if bold: r.bold = True


def B(items, numbered=False):
    for it in items:
        p = doc.add_paragraph(style="List Number" if numbered else "List Bullet")
        p.paragraph_format.first_line_indent = Cm(0)
        p.paragraph_format.space_after = Pt(3)
        rich(p, it)


heads = []   # (cấp, chữ, bookmark)


def heading(level, text, brk=False):
    p = doc.add_paragraph(style=f"Heading {level}")
    if brk: p.paragraph_format.page_break_before = True
    name = f"_Toc{len(heads) + 1:04d}"
    bs = OxmlElement("w:bookmarkStart"); bs.set(qn("w:id"), str(len(heads) + 1)); bs.set(qn("w:name"), name)
    p._p.append(bs)
    p.add_run(text)
    be = OxmlElement("w:bookmarkEnd"); be.set(qn("w:id"), str(len(heads) + 1)); p._p.append(be)
    heads.append((level, text, name))
    return p


def H1(text, brk=True):
    return heading(1, text.upper(), brk)


def chapter(roman, title):
    chap[0] += 1
    fig_n[chap[0]] = 0; tab_n[chap[0]] = 0
    H1(f"CHƯƠNG {roman}. {title}")


def H2(text): heading(2, text)
def H3(text): heading(3, text)


def col_widths(t, widths):
    t.autofit = False
    grid = t._tbl.tblGrid
    for gc, w in zip(grid.findall(qn("w:gridCol")), widths):
        gc.set(qn("w:w"), str(int(Cm(w).twips)))
    for row in t.rows:
        for c, w in zip(row.cells, widths):
            c.width = Cm(w)


def caption(text):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_after = Pt(10)
    p.paragraph_format.line_spacing = 1.15
    r = p.add_run(text); r.italic = True; r.font.size = Pt(12)
    return p


def FIG(file, title, width=15.5):
    c = chap[0]; fig_n[c] += 1; num = f"{c}.{fig_n[c]}"
    p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0); p.paragraph_format.keep_with_next = True
    p.paragraph_format.space_after = Pt(2); p.paragraph_format.line_spacing = 1.0
    p.add_run().add_picture(IMG + file, width=Cm(width))
    caption(f"Hình {num}. {title}")
    figs.append((num, title))
    return f"Hình {num}"


def shade(cell, hexcolor):
    tcPr = cell._tc.get_or_add_tcPr()
    s = OxmlElement("w:shd"); s.set(qn("w:val"), "clear"); s.set(qn("w:color"), "auto"); s.set(qn("w:fill"), hexcolor)
    tcPr.append(s)


def TAB(title, rows, widths=None, size=11.5, center_cols=()):
    c = chap[0]; tab_n[c] += 1; num = f"{c}.{tab_n[c]}"
    cp = caption(f"Bảng {num}. {title}")
    cp.paragraph_format.keep_with_next = True; cp.paragraph_format.space_after = Pt(4)
    t = doc.add_table(rows=len(rows), cols=len(rows[0]))
    t.style = "Table Grid"; t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, row in enumerate(rows):
        tr = t.rows[i]._tr
        trPr = tr.get_or_add_trPr(); cs = OxmlElement("w:cantSplit"); trPr.append(cs)
        if i == 0:
            h = OxmlElement("w:tblHeader"); trPr.append(h)
        for j, val in enumerate(row):
            cell = t.cell(i, j)
            cell.text = ""
            p = cell.paragraphs[0]
            p.paragraph_format.first_line_indent = Cm(0)
            p.paragraph_format.line_spacing = 1.15
            p.paragraph_format.space_after = Pt(0)
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if (i == 0 or j in center_cols) else WD_ALIGN_PARAGRAPH.LEFT
            rich(p, str(val), bold=(i == 0))
            for r in p.runs: r.font.size = Pt(size)
            if i == 0: shade(cell, "D9E2F3")
    if widths: col_widths(t, widths)
    sp = doc.add_paragraph(); sp.paragraph_format.space_after = Pt(0); sp.paragraph_format.line_spacing = 1.0
    tabs.append((num, title))
    return f"Bảng {num}"


def CODE(title, code):
    if title:
        p = P(title, indent=False, italic=True, after=2)
        p.paragraph_format.keep_with_next = True
    lines = code.strip("\n").split("\n")
    for k, ln in enumerate(lines):
        p = doc.add_paragraph()
        p.paragraph_format.first_line_indent = Cm(0)
        p.paragraph_format.left_indent = Cm(0.3)
        p.paragraph_format.line_spacing = 1.0
        p.paragraph_format.space_after = Pt(0) if k < len(lines) - 1 else Pt(8)
        p.paragraph_format.keep_together = True
        if k < len(lines) - 1: p.paragraph_format.keep_with_next = len(lines) <= 30
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        ppr = p._p.get_or_add_pPr()
        s = OxmlElement("w:shd"); s.set(qn("w:val"), "clear"); s.set(qn("w:color"), "auto"); s.set(qn("w:fill"), "F2F2F2")
        ppr.append(s)
        r = p.add_run(ln if ln else " "); r.font.name = "Consolas"; r.font.size = Pt(10)
        r._r.get_or_add_rPr().get_or_add_rFonts().set(qn("w:hAnsi"), "Consolas")


def front_title(text):
    H1(text)


# =====================================================================
# PHẦN ĐẦU
# =====================================================================
H1("LỜI CẢM ƠN", brk=False)
P("Em xin gửi lời cảm ơn chân thành tới [Tên giảng viên], giảng viên học phần [Tên học phần]. Những buổi học và bài thực hành "
  "về âm thanh số, Unity Audio và FMOD Studio đã cho em nền tảng để tự thiết kế và lập trình phần âm thanh cho trò chơi "
  "Meowgical Blocks.")
P("Em cũng xin cảm ơn các thầy cô Học viện Công nghệ Bưu chính Viễn thông đã trang bị cho em kiến thức nền về lập trình "
  "và đa phương tiện để hoàn thành học phần này.")
P("Báo cáo được thực hiện trong thời gian có hạn nên khó tránh khỏi thiếu sót. Em rất mong nhận được ý kiến đóng góp của "
  "thầy cô để hoàn thiện sản phẩm và bản thân.")
P("Em xin chân thành cảm ơn!")
P("Hà Nội, tháng 12 năm 2026", indent=False, align=WD_ALIGN_PARAGRAPH.RIGHT, italic=True, after=0)
P("Sinh viên thực hiện", indent=False, align=WD_ALIGN_PARAGRAPH.RIGHT, bold=True, after=36)
P("[Họ và tên sinh viên]", indent=False, align=WD_ALIGN_PARAGRAPH.RIGHT, bold=True)

front_title("MỤC LỤC")
TOC_MARK = "<<MUC_LUC>>"
P(TOC_MARK, indent=False)

LOF_MARK = "<<DANH_MUC_HINH>>"
LOT_MARK = "<<DANH_MUC_BANG>>"
front_title("DANH MỤC HÌNH ẢNH")
P(LOF_MARK, indent=False)
front_title("DANH MỤC BẢNG BIỂU")
P(LOT_MARK, indent=False)

front_title("DANH MỤC CÁC THUẬT NGỮ VÀ TỪ VIẾT TẮT")
terms = [("Thuật ngữ / Từ viết tắt", "Định nghĩa"),
         ("AudioClip", "Dữ liệu âm thanh đã nhập vào Unity"),
         ("AudioSource", "Thành phần phát âm thanh gắn trên GameObject của Unity"),
         ("AudioListener", "Thành phần thu âm (tai nghe) của scene, thường gắn trên camera"),
         ("Automation", "Đường giá trị trong FMOD Studio điều khiển một thuộc tính theo tham số hoặc thời gian"),
         ("Bank", "Tệp đóng gói event, dữ liệu âm thanh và metadata của FMOD Studio"),
         ("Bus", "Kênh trộn trong mixer của FMOD; bus:/ là Master bus"),
         ("dB, dBFS", "Đơn vị mức âm theo thang logarit; dBFS lấy biên độ lớn nhất của tín hiệu số làm mốc 0"),
         ("Ducking", "Giảm âm lượng một nhóm âm thanh để nhường chỗ cho âm khác"),
         ("Event", "Một âm thanh logic trong FMOD Studio mà game gọi theo đường dẫn, ví dụ event:/Music/Game"),
         ("EventInstance", "Một lần phát cụ thể của event, có vòng đời create, start, stop, release"),
         ("FMOD", "Middleware âm thanh của Firelight Technologies, gồm FMOD Studio và FMOD Engine"),
         ("Loop region", "Vùng trên timeline của event FMOD được phát lặp"),
         ("Pan", "Cân bằng trái phải của âm thanh, trong Unity là thuộc tính panStereo từ −1 đến 1"),
         ("Parameter", "Tham số game gửi vào FMOD để điều khiển event, ví dụ Tension"),
         ("Peak", "Biên độ tuyệt đối lớn nhất của tín hiệu"),
         ("PlayerPrefs", "Kho lưu cặp khóa và giá trị của Unity trên thiết bị người chơi"),
         ("Pool", "Tập đối tượng tạo sẵn và dùng lại, ở đây là tập AudioSource"),
         ("RMS", "Căn bậc hai của trung bình bình phương, đo độ to trung bình"),
         ("SFX", "Hiệu ứng âm thanh (Sound effects)"),
         ("Snapshot", "Bộ giá trị mixer của FMOD được bật hoặc tắt theo tình huống"),
         ("Vorbis", "Định dạng nén âm thanh mất dữ liệu")]
TAB_SAVE = tabs[:]  # bảng thuật ngữ không đánh số vào danh mục
# bảng thuật ngữ: dùng TAB rồi bỏ khỏi danh mục, bỏ chú thích
chap[0] = 0; tab_n[0] = 0
t = doc.add_table(rows=len(terms), cols=2); t.style = "Table Grid"; t.alignment = WD_TABLE_ALIGNMENT.CENTER
for i, (a, b) in enumerate(terms):
    for j, v in enumerate((a, b)):
        c = t.cell(i, j); c.text = ""
        p = c.paragraphs[0]; p.paragraph_format.first_line_indent = Cm(0); p.paragraph_format.line_spacing = 1.15
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(v); r.font.size = Pt(12); r.bold = (i == 0)
        if i == 0: shade(c, "D9E2F3"); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
col_widths(t, [5, 11])

front_title("LỜI MỞ ĐẦU")
H2("Lý do chọn đề tài")
P("Meowgical Blocks là trò chơi giải đố kéo khối trên điện thoại do em tự phát triển bằng Unity. Người chơi kéo các khối màu "
  "trên lưới tới cánh cửa cùng màu; khi khối lọt qua cửa, chú mèo giữ cửa \"ăn\" khối đó. Một màn chơi kéo dài khoảng một "
  "đến hai phút với hàng chục lần chạm và kéo. Mỗi thao tác cần một phản hồi âm thanh rõ ràng để người chơi biết thao tác đã "
  "được nhận, khối đã đi bao xa và màn chơi sắp hết giờ hay chưa.")
P("Học phần Lập trình âm thanh giới thiệu cả âm thanh có sẵn của Unity lẫn middleware FMOD Studio. Đề tài đặt ra câu hỏi: "
  "trong một game giải đố do một người làm, phần nào nên dùng Unity Audio, phần nào nên dùng FMOD, và mã nguồn cần tổ chức "
  "thế nào để âm thanh phản ứng đúng với trạng thái của game mà không làm rối mã gameplay.")
H2("Mục tiêu")
B(["Hệ thống hóa kiến thức âm thanh số cần cho lập trình game: lấy mẫu, mức âm, cao độ, pan, cách Unity và FMOD tổ chức âm thanh.",
   "Thiết kế kiến trúc âm thanh hướng sự kiện cho Meowgical Blocks, tách âm thanh khỏi mã gameplay.",
   "Lập trình hiệu ứng âm thanh bằng Unity Audio: pool nguồn phát, pan theo vị trí, cao độ theo chuỗi bước, giới hạn nhịp phát.",
   "Xây dựng nhạc nền thích ứng bằng FMOD Studio: tham số Tension, snapshot Pause và Duck, event tiếng mèo có biến thể.",
   "Quản lý tài nguyên âm thanh: thống kê, đo mức âm, ghi nguồn và giấy phép của từng tệp."])
H2("Đối tượng và phạm vi")
P("Đối tượng là phần âm thanh của Meowgical Blocks trên Unity 6 (6000.3.18f1) với FMOD Studio 2.03.14 và plugin FMOD for Unity, "
  "nhắm tới điện thoại Android. Báo cáo chỉ trình bày phần âm thanh: tài nguyên, mã nguồn, cấu hình FMOD, giấy phép và công cụ "
  "Editor liên quan. Gameplay, giao diện và kinh tế trong game chỉ được nhắc tới ở mức cần để giải thích khi nào âm thanh được phát.")
H2("Phương pháp thực hiện")
B(["Nghiên cứu tài liệu chính thức của Unity và FMOD về thành phần âm thanh, API và giấy phép.",
   "Thiết kế theo sự kiện: mỗi lớp gameplay chỉ phát sự kiện, lớp âm thanh lắng nghe và quyết định cách phát.",
   "Đo đạc trên chính tệp âm thanh của dự án (thời lượng, tần số lấy mẫu, mức đỉnh, mức RMS) để chọn âm lượng.",
   "Đọc trực tiếp metadata của project FMOD và file .meta của Unity để lấy số liệu cấu hình đưa vào báo cáo."])
H2("Bố cục báo cáo")
P("Ngoài phần mở đầu và tài liệu tham khảo, báo cáo gồm sáu chương:")
B(["Chương I – Cơ sở lý thuyết âm thanh trong game: âm thanh số, mức âm, cao độ, pan, Unity Audio và FMOD Studio.",
   "Chương II – Phân tích và thiết kế hệ thống âm thanh: yêu cầu, lựa chọn công nghệ, kiến trúc và tổ chức thư mục.",
   "Chương III – Tài nguyên âm thanh và giấy phép: thống kê, số đo, nguồn gốc và nghĩa vụ ghi công.",
   "Chương IV – Lập trình hiệu ứng âm thanh bằng Unity Audio: AudioManager, kênh sự kiện Sfx và các logic phát.",
   "Chương V – Nhạc nền thích ứng với FMOD Studio: event, tham số, snapshot và mã điều khiển.",
   "Chương VI – Cài đặt người chơi, công cụ Editor và đánh giá: thanh trượt âm lượng, công cụ hỗ trợ, tối ưu, kết luận."])

# phần thân: section mới, trang 1
body = doc.add_section(WD_SECTION.NEW_PAGE)
page_numbering(body, "decimal", 1)
chap[0] = 0

# =====================================================================
# CHƯƠNG I
# =====================================================================
chap[0] = 1; fig_n[1] = 0; tab_n[1] = 0
H1("CHƯƠNG I. CƠ SỞ LÝ THUYẾT ÂM THANH TRONG GAME", brk=False)
P("Chương này trình bày các khái niệm được dùng ở các chương sau: cách máy tính biểu diễn và đo âm thanh, cao độ và cân bằng "
  "trái phải, cách Unity lưu và phát âm thanh, và các khái niệm chính của FMOD Studio.")
H2("1.1. Âm thanh số và dung lượng")
P("Âm thanh là sóng áp suất liên tục. Máy tính lưu âm thanh bằng cách đo biên độ của sóng tại các thời điểm cách đều nhau, gọi "
  "là lấy mẫu. Ba thông số quyết định chất lượng và dung lượng của tệp âm thanh chưa nén:")
B(["**Tần số lấy mẫu** (sample rate): số mẫu mỗi giây. Toàn bộ nhạc nền và gần như toàn bộ hiệu ứng của Meowgical Blocks dùng 44.100 Hz.",
   "**Độ sâu bit** (bit depth): số bit cho mỗi mẫu. Mức 16 bit cho 65.536 mức biên độ và dải động khoảng 96 dB.",
   "**Số kênh**: đơn kênh (mono) hoặc hai kênh (stereo)."])
P("Theo định lý lấy mẫu, tần số lấy mẫu phải lớn hơn hai lần tần số cao nhất cần giữ. Tai người nghe tới khoảng 20.000 Hz nên "
  "44.100 Hz là đủ. Dung lượng chưa nén được tính theo công thức:")
P("dung lượng = tần số lấy mẫu × số kênh × số byte mỗi mẫu × thời lượng", indent=False, align=WD_ALIGN_PARAGRAPH.CENTER, italic=True)
P("Ví dụ với bản nhạc màn chơi music_game_01_startroom.wav dài 55,70 giây, stereo, 44.100 Hz, 16 bit: 44.100 × 2 × 2 × 55,70 ≈ "
  "9,83 triệu byte. Kích thước tệp thực tế trên đĩa là 9.826.348 byte, khớp với phép tính. Con số này lớn đối với điện thoại, "
  "nên game cần nén âm thanh khi đóng gói (xem mục 1.5 và 6.3).")
H2("1.2. Mức âm: dBFS, đỉnh và RMS")
P("Tai người cảm nhận độ to theo tỉ lệ, nên mức âm được đo bằng thang logarit. Với tín hiệu số, mẫu nằm trong khoảng −1 đến 1 "
  "và mốc 0 dB đặt tại biên độ 1. Đơn vị đo theo mốc này là dBFS (decibel full scale):")
P("mức (dBFS) = 20 × log10(biên độ)", indent=False, align=WD_ALIGN_PARAGRAPH.CENTER, italic=True)
TAB("Một số mốc mức âm", [
    ("Biên độ", "Mức", "Ý nghĩa"),
    ("1", "0 dBFS", "Mức lớn nhất; vượt qua sẽ bị cắt đỉnh"),
    ("0,891", "−1 dBFS", "Mức đỉnh an toàn thường dùng khi chuẩn hóa"),
    ("0,5", "−6 dBFS", "Một nửa biên độ, tương đương snapshot Pause giảm nhạc 6 dB"),
    ("0,158", "−16 dBFS", "Khoảng 1/6 biên độ, mức giảm của snapshot Duck"),
    ("0,1", "−20 dBFS", "Một phần mười biên độ")], widths=[3, 3, 10], center_cols=(0, 1))
P("Có hai cách đo mức của một đoạn âm. **Mức đỉnh** (peak) là biên độ tuyệt đối lớn nhất, cho biết tệp có sắp bị cắt đỉnh hay "
  "không. **Mức RMS** là căn bậc hai của trung bình bình phương các mẫu, gần với cảm nhận độ to hơn. Hai tiếng có cùng mức đỉnh "
  "có thể nghe to nhỏ rất khác nhau: tiếng gõ ngắn có đỉnh cao nhưng RMS thấp. Chương III dùng cả hai số đo để so sánh các âm "
  "của game, còn mục 5.5 dùng RMS để cân bằng ba tiếng mèo.")
H2("1.3. Cao độ và nửa cung")
P("Cao độ phụ thuộc tần số cơ bản của âm. Trong âm nhạc phương Tây, một quãng tám (tần số gấp đôi) chia thành 12 nửa cung đều "
  "nhau theo tỉ lệ. Muốn nâng một âm lên n nửa cung thì nhân tốc độ phát với hệ số:")
P("hệ số pitch = 2^(n / 12)", indent=False, align=WD_ALIGN_PARAGRAPH.CENTER, italic=True)
P("Ví dụ: +1 nửa cung tương ứng hệ số 1,059; +4 nửa cung tương ứng 1,260; +12 nửa cung tương ứng 2. Trong Unity, thuộc tính "
  "`AudioSource.pitch` đổi tốc độ phát nên đổi cả cao độ lẫn độ dài của âm. Với tiếng ngắn dưới nửa giây, thay đổi độ dài vài "
  "phần trăm khó nhận ra. FMOD cũng biểu diễn pitch theo nửa cung, nên một đường automation từ 0 lên 2 nghĩa là nâng nhạc tối đa "
  "hai nửa cung.")
H2("1.4. Âm thanh stereo và cân bằng trái phải")
P("Âm thanh hai kênh cho phép đặt âm ở vị trí khác nhau giữa hai tai. Unity có hai cách: âm 3D lấy vị trí theo khoảng cách tới "
  "AudioListener, còn âm 2D có thể lệch trái phải bằng thuộc tính `panStereo` nhận giá trị từ −1 (hẳn bên trái) tới 1 (hẳn bên "
  "phải) [2]. Meowgical Blocks là game 2D nhìn từ trên xuống, camera cố định, nên dùng âm 2D và tự tính `panStereo` theo vị trí "
  "ngang của khối trên màn hình (mục 4.4).")
H2("1.5. Thành phần âm thanh trong Unity")
P("Unity có ba thành phần chính [1]:")
B(["**AudioClip**: dữ liệu âm thanh đã nhập, kèm thiết lập nhập (định dạng nén, cách nạp, ép mono).",
   "**AudioSource**: nguồn phát gắn trên GameObject. Một AudioSource phát một clip tại một thời điểm qua hàm Play, hoặc chồng nhiều "
   "clip qua PlayOneShot nhưng khi đó các lần phát dùng chung pitch và pan của nguồn [2].",
   "**AudioListener**: tai nghe của scene. Thuộc tính tĩnh `AudioListener.volume` là âm lượng tổng của mọi âm Unity phát."])
P("Thiết lập nhập của AudioClip quyết định bộ nhớ và CPU khi chạy [3]:")
TAB("Định dạng nén và cách nạp trong Unity", [
    ("Thiết lập", "Giá trị", "Đặc điểm"),
    ("Compression Format", "PCM", "Không nén, giải mã gần như không tốn CPU, tốn bộ nhớ nhất"),
    ("", "ADPCM", "Nén cố định khoảng 3,5 lần, hợp với tiếng ngắn có nhiều nhiễu"),
    ("", "Vorbis", "Nén mất dữ liệu, chỉnh được chất lượng, tệp nhỏ nhất, giải mã tốn CPU hơn"),
    ("Load Type", "Decompress On Load", "Giải nén toàn bộ vào RAM khi nạp; phát không tốn CPU"),
    ("", "Compressed In Memory", "Giữ dạng nén trong RAM, giải nén khi phát"),
    ("", "Streaming", "Đọc dần từ đĩa khi phát, hợp với nhạc dài"),
    ("Preload Audio Data", "Bật / tắt", "Tắt thì dữ liệu chỉ được nạp khi cần, lần phát đầu có thể bị trễ")], widths=[4, 4.2, 7.8])
H2("1.6. Middleware âm thanh FMOD Studio")
P("FMOD gồm hai phần: FMOD Studio là ứng dụng để nhà thiết kế âm thanh dựng event, mixer và xuất bank; FMOD Engine là thư viện "
  "chạy trong game để phát các bank đó [5]. Plugin FMOD for Unity cung cấp lớp `RuntimeManager`, kiểu `EventReference` để chọn "
  "event trong Inspector và tự nạp bank khi game khởi động [6].")
TAB("Các khái niệm chính trong FMOD Studio", [
    ("Khái niệm", "Ý nghĩa", "Dùng trong Meowgical Blocks"),
    ("Event", "Âm thanh logic gọi theo đường dẫn", "event:/Music/Menu, event:/Music/Game, event:/SFX/Meow"),
    ("Timeline, Loop region", "Trục thời gian của event và vùng phát lặp", "Nhạc menu lặp 0 → 53,24 s"),
    ("Multi Instrument", "Chứa nhiều âm, mỗi lần phát chọn một", "Ba biến thể tiếng mèo"),
    ("Parameter", "Giá trị game gửi vào để điều khiển event", "Tension từ 0 đến 1"),
    ("Automation, Modulator", "Thuộc tính thay đổi theo tham số hoặc ngẫu nhiên", "Pitch nhạc theo Tension; pitch mèo ngẫu nhiên"),
    ("Bus, Return", "Kênh trộn và kênh hiệu ứng gửi", "Bus Music có Multiband EQ; Return Reverb"),
    ("Snapshot", "Bộ giá trị mixer bật theo tình huống", "Pause, Duck"),
    ("Bank", "Tệp đóng gói nạp vào game", "Master.bank, Master.strings.bank")], widths=[3.6, 5.6, 6.8])
P("Trong mã, mỗi lần phát là một `EventInstance` có vòng đời: tạo bằng `RuntimeManager.CreateInstance`, chạy bằng `start`, dừng "
  "bằng `stop` (ngay lập tức hoặc cho phép fade-out) và trả bộ nhớ bằng `release` [7]. Nếu chỉ `stop` mà không `release`, "
  "instance vẫn chiếm bộ nhớ; nếu `release` ngay sau `start`, FMOD sẽ tự hủy instance khi phát xong.")
H2("Tiểu kết chương I")
P("Chương I đã nêu các đại lượng dùng để mô tả và đo âm thanh (tần số lấy mẫu, dBFS, đỉnh, RMS, nửa cung, pan) cùng hai hệ thống "
  "phát âm thanh mà game sử dụng. Unity Audio đơn giản, gắn trực tiếp với GameObject; FMOD Studio cho phép thiết kế nhạc phản ứng "
  "theo tham số mà không phải sửa mã. Chương II dựa trên các khái niệm này để chọn công nghệ cho từng loại âm của Meowgical Blocks.")

# =====================================================================
# CHƯƠNG II
# =====================================================================
chapter("II", "PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG ÂM THANH")
H2("2.1. Giới thiệu trò chơi Meowgical Blocks")
P("Meowgical Blocks là game giải đố trên lưới ô vuông. Mỗi màn có các khối nhiều hình dạng và màu sắc, cùng các cánh cửa có mèo "
  "canh giữ ở viền bảng. Người chơi nhấc một khối, kéo qua từng ô tới cửa cùng màu; khối vừa khít cửa thì lọt qua và bị mèo \"ăn\". "
  "Dọn hết khối trước khi hết giờ thì thắng. Các màn sau thêm cơ chế: khối và cửa bị băng, khóa và chìa, khối nhiều lớp, khối mũi "
  "tên chỉ đi một hướng, khối phép thuật. Người chơi có bốn booster là Hourglass (thêm 30 giây), Magnet (hút một khối vào cửa), "
  "Shuffle (xáo vị trí) và Wand (gỡ cơ chế), được mua bằng xu kiếm được sau mỗi màn thắng.")
P("Vì vậy âm thanh của game chia thành bốn nhóm: tiếng thao tác (chạm, nhấc, kéo, va tường), tiếng cơ chế và booster, tiếng giao "
  "diện và kinh tế (nút bấm, popup, xu, mua), và nhạc nền cùng âm kết quả (thắng, thua, đếm giờ).")
H2("2.2. Yêu cầu đối với hệ thống âm thanh")
TAB("Các yêu cầu âm thanh", [
    ("Mã", "Yêu cầu", "Cách đáp ứng"),
    ("YC1", "Mỗi thao tác kéo, nhấc, chạm có phản hồi âm thanh tức thì", "AudioManager nghe sự kiện của BlockInstance, DragController"),
    ("YC2", "Nhiều tiếng chồng nhau không cắt lẫn nhau", "Pool 8 AudioSource phát xoay vòng"),
    ("YC3", "Kéo nhanh qua nhiều ô không tạo tiếng dồn dập", "Giới hạn nhịp 0,09 s giữa hai tiếng kéo"),
    ("YC4", "Âm thanh cho biết vị trí trên bàn chơi", "panStereo theo vị trí ngang, hệ số 0,8"),
    ("YC5", "Nhạc phản ánh áp lực thời gian", "Tham số Tension của FMOD nâng pitch nhạc tới +2 nửa cung"),
    ("YC6", "Tạm dừng và kết thúc màn đổi không khí âm thanh", "Snapshot Pause (lọc, −6 dB) và Duck (−16 dB)"),
    ("YC7", "Người chơi tắt hoặc chỉnh riêng tiếng, nhạc, tổng", "GameSettings với 2 công tắc và 3 thanh trượt, lưu PlayerPrefs"),
    ("YC8", "Mã gameplay không phụ thuộc vào lớp âm thanh", "Kênh sự kiện tĩnh Sfx.Play và các event C#"),
    ("YC9", "Mọi tệp âm thanh có nguồn và giấy phép rõ ràng", "CREDITS.md và thư mục _Licenses")], widths=[1.4, 7, 7.6], center_cols=(0,))
H2("2.3. Lựa chọn công nghệ")
P("Dự án dùng song song hai hệ thống. Bảng 2.2 so sánh hai lựa chọn theo những tiêu chí quan trọng với game này.")
TAB("So sánh Unity Audio và FMOD Studio cho Meowgical Blocks", [
    ("Tiêu chí", "Unity Audio", "FMOD Studio"),
    ("Cài đặt", "Có sẵn trong engine", "Cần cài FMOD Studio, plugin, build bank"),
    ("Đổi pan, pitch theo từng lần phát", "Đặt trực tiếp trên AudioSource", "Qua parameter hoặc thuộc tính instance"),
    ("Nhạc thay đổi theo trạng thái game", "Phải tự viết crossfade, tự đổi pitch", "Automation theo parameter, không sửa mã"),
    ("Mixer theo tình huống", "AudioMixer snapshot", "Snapshot, chỉnh được trực tiếp khi game chạy (Live Update)"),
    ("Biến thể ngẫu nhiên", "Tự viết", "Multi Instrument, Randomizer modulator"),
    ("Giấy phép", "Đi kèm Unity", "Miễn phí cho dự án phi thương mại hoặc doanh thu nhỏ, cần ghi công [8]")], widths=[4.6, 5.4, 6])
P("Kết luận lựa chọn: **hiệu ứng ngắn dùng Unity Audio**, vì cần đặt pan và pitch riêng cho từng lần phát dựa trên vị trí khối và "
  "số ô đã đi, việc này làm trực tiếp trên AudioSource đơn giản hơn. **Nhạc nền, snapshot và tiếng mèo dùng FMOD Studio**, vì đây "
  "là phần cần thay đổi theo trạng thái màn chơi và cần nghe thử, chỉnh liên tục; FMOD cho phép chỉnh trong Studio mà không phải "
  "biên dịch lại game.")
H2("2.4. Kiến trúc tổng thể")
P("Hệ thống âm thanh theo mô hình hướng sự kiện. Các lớp gameplay và giao diện không giữ tham chiếu tới lớp âm thanh mà chỉ phát "
  "sự kiện C# (`OnMoved`, `OnLifted`, `OnGameEnd`...) hoặc gọi hàm tĩnh `Sfx.Play`. Hai lớp điều phối lắng nghe các sự kiện đó: "
  "`AudioManager` cho hiệu ứng Unity và tiếng mèo FMOD, `MusicFMOD` cho nhạc nền và snapshot. Lớp tĩnh `GameSettings` giữ cài "
  "đặt của người chơi và báo `OnChanged` khi có thay đổi.")
FIG("h2_1_kien_truc.png", "Sơ đồ thành phần của hệ thống âm thanh")
P("Cách tổ chức này có ba lợi ích. Thứ nhất, thêm một tiếng mới cho cơ chế chỉ cần một dòng `Sfx.Play(SfxType.X, viTri)` ở nơi xảy "
  "ra sự kiện và một dòng trong bảng SfxClip. Thứ hai, tắt hoặc thay lớp âm thanh không làm hỏng gameplay vì sự kiện không có ai "
  "nghe thì không làm gì. Thứ ba, các quy tắc chung như âm lượng SFX, công tắc Sound, pool và pan nằm ở một chỗ.")
H2("2.5. Tổ chức thư mục và quy ước đặt tên")
P("Toàn bộ tệp âm thanh nằm trong `Assets/_Projects/Audio`, chia theo chức năng. Tên tệp theo mẫu `nhóm_hànhđộng_số`, ví dụ "
  "`block_move_01.wav`, `booster_magnet_01.ogg`, để tìm nhanh trong Unity và để công cụ gán tự động (mục 6.2) dùng đường dẫn cố định. "
  "Tên gốc lúc tải về được ghi lại trong CREDITS.md để tra nguồn.")
TAB("Cấu trúc thư mục âm thanh", [
    ("Thư mục", "Nội dung"),
    ("Music/Menu, Music/Gameplay", "Nhạc nền đang dùng và bản thay thế cho menu và màn chơi"),
    ("Music/Tense, Music/Spare", "Nhạc dự phòng chưa gán vào game"),
    ("Ambience", "Âm nền môi trường (chưa dùng)"),
    ("SFX/UI", "Nút bấm, popup, công tắc, whoosh"),
    ("SFX/Block", "Nhấc, kéo, va tường, rơi, khối vào cửa"),
    ("SFX/Mechanic, SFX/Booster", "Băng vỡ, mở khóa; bốn booster và tiếng chọn, từ chối"),
    ("SFX/Economy, SFX/Timer, SFX/Result", "Xu, mua, phần thưởng; tiếng đếm giờ; thắng, thua"),
    ("SFX/Cat", "Tiếng mèo, đồng thời được nhập vào project FMOD"),
    ("_Licenses, CREDITS.md", "Văn bản giấy phép của từng gói và bảng nguồn từng tệp")], widths=[6, 10])
H2("Tiểu kết chương II")
P("Chương II đã xác định chín yêu cầu âm thanh, chọn cách kết hợp Unity Audio cho hiệu ứng ngắn và FMOD Studio cho nhạc nền thích "
  "ứng, và đưa ra kiến trúc hướng sự kiện với hai lớp điều phối AudioManager và MusicFMOD. Chương III trình bày tài nguyên âm thanh "
  "mà kiến trúc này sử dụng.")

# =====================================================================
# CHƯƠNG III
# =====================================================================
chapter("III", "TÀI NGUYÊN ÂM THANH VÀ GIẤY PHÉP")
H2("3.1. Thống kê tài nguyên")
P("Thư mục Audio có 127 tệp âm thanh với tổng dung lượng nguồn 123,94 MB và tổng thời lượng khoảng 1.255 giây. Số liệu ở Bảng 3.1 "
  "và Hình 3.1 được đo bằng thư viện soundfile của Python trên tệp gốc trong project.")
TAB("Thống kê tệp âm thanh theo nhóm", [
    ("Nhóm", "Số tệp", "Dung lượng (MB)", "Tổng thời lượng (s)"),
    ("Music", "18", "102,68", "1.092,0"),
    ("Ambience", "1", "5,13", "28,0"),
    ("SFX/Result", "29", "12,20", "76,3"),
    ("SFX/Economy", "11", "1,01", "11,6"),
    ("SFX/Booster", "9", "0,94", "15,0"),
    ("SFX/Cat", "5", "0,74", "7,1"),
    ("SFX/Timer", "6", "0,72", "5,1"),
    ("SFX/Block", "20", "0,25", "8,0"),
    ("SFX/UI", "26", "0,25", "10,1"),
    ("SFX/Mechanic", "2", "0,03", "2,4"),
    ("Tổng", "127", "123,94", "1.255,5")], widths=[4.5, 2.5, 4, 4.5], center_cols=(1, 2, 3))
FIG("h3_1_thong_ke_nhom.png", "Dung lượng và số tệp âm thanh theo nhóm", 16)
P("Nhạc chiếm 83% dung lượng nhưng chỉ hai bản đang được dùng. Các bản ở Music/Spare và Music/Tense là ứng viên đã nghe thử; chúng "
  "không có tham chiếu trong scene hay project FMOD nên Unity không đưa vào bản build. Hiệu ứng ngắn đa số là OGG mono dưới 10 KB, "
  "riêng nhóm Result là WAV stereo dài 1 đến 3 giây nên lớn hơn.")
H2("3.2. Âm thanh đang dùng và số đo")
P("Bảng 3.2 liệt kê các tệp được gán vào AudioManager và project FMOD cùng số đo thực tế. Mức RMS tính trên trung bình hai kênh của "
  "toàn tệp.")
TAB("Các âm thanh đang dùng trong game", [
    ("Tệp", "Dùng cho", "Thời lượng (s)", "Hz / kênh", "Đỉnh (dBFS)", "RMS (dBFS)"),
    ("music_menu_01_school.wav", "FMOD Music/Menu", "53,24", "44100 / 2", "−2,9", "−22,5"),
    ("music_game_01_startroom.wav", "FMOD Music/Game", "55,70", "44100 / 2", "−1,1", "−19,7"),
    ("ui_click_01.ogg", "click, Click", "0,28", "44100 / 1", "−5,0", "−24,4"),
    ("ui_click_02.ogg", "tap (chạm ô trống)", "0,25", "44100 / 1", "−5,1", "−24,6"),
    ("block_pick_01.ogg", "pick (nhấc khối)", "0,35", "44100 / 1", "−3,1", "−20,9"),
    ("block_move_01.wav", "move (mỗi ô)", "0,29", "44100 / 2", "−6,2", "−27,0"),
    ("block_eat_01.ogg", "eat (chạm cửa)", "1,27", "44100 / 1", "−2,4", "−16,6"),
    ("timer_tick_01.ogg", "tick 10 s cuối", "0,02", "44100 / 1", "−0,8", "−18,6"),
    ("result_win_01.wav", "win", "1,44", "44100 / 2", "−0,3", "−22,3"),
    ("result_lose_01_meowpoof.wav", "lose", "2,02", "44100 / 2", "−1,2", "−19,3"),
    ("mechanic_icebreak_01.ogg", "IceCrack, IceBreak", "1,08", "44100 / 1", "−1,7", "−21,4"),
    ("mechanic_unlock_01.ogg", "Unlock", "1,27", "44100 / 1", "−0,9", "−20,6"),
    ("booster_hourglass_01.ogg", "BoosterHourglass", "1,78", "44100 / 1", "−1,9", "−16,4"),
    ("booster_magnet_01.ogg", "BoosterMagnet", "1,89", "44100 / 1", "−1,3", "−16,3"),
    ("booster_wand_01.ogg", "BoosterWand", "1,07", "44100 / 1", "−1,3", "−20,0"),
    ("coin_get_01.ogg", "CoinArrive", "0,55", "44100 / 1", "−2,6", "−15,2"),
    ("shop_buy_01.wav", "Buy", "0,97", "44100 / 1", "−1,0", "−17,6"),
    ("ui_popup_01.ogg", "Popup", "0,50", "44100 / 1", "−4,2", "−20,6"),
    ("cat_meow_02.mp3", "FMOD SFX/Meow", "0,86", "44100 / 2", "−11,0", "−26,1"),
    ("cat_meow_03.mp3", "FMOD SFX/Meow", "1,08", "24000 / 2", "−24,8", "−37,4"),
    ("cat_meow_04.wav", "FMOD SFX/Meow", "2,63", "44100 / 2", "−2,6", "−15,8")],
    widths=[4.9, 3.4, 1.9, 2.2, 1.8, 1.8], size=10.5, center_cols=(2, 3, 4, 5))
FIG("h3_2_muc_am_sfx.png", "Mức đỉnh và mức RMS của các hiệu ứng đang dùng", 14.5)
P("Hình 3.2 cho thấy hai điều dùng để chọn âm lượng ở chương IV. Tiếng kéo `move` có RMS thấp nhất (−27,0 dBFS) nhưng phát nhiều "
  "nhất, nên được đặt âm lượng 0,35 để không lấn nhạc. Tiếng xu, booster và tiếng khối vào cửa có RMS cao (−15 đến −17 dBFS), nên "
  "được đặt 0,5 đến 0,7 tùy tần suất. Ba tệp tiếng mèo chênh nhau hơn 20 dB về RMS; mục 5.5 trình bày cách cân bằng chúng trong FMOD.")
H2("3.3. Nguồn gốc và giấy phép")
P("Mỗi tệp được ghi tên gốc, nguồn và giấy phép trong CREDITS.md; văn bản giấy phép đầy đủ của từng gói nằm trong thư mục "
  "`_Licenses`. Bảng 3.3 tóm tắt điều kiện của các gói đang có trong dự án.")
TAB("Giấy phép của các gói âm thanh", [
    ("Gói / Tác giả", "Giấy phép", "Ghi công", "Hạn chế chính", "Tệp đang dùng"),
    ("Magic Box – ognomo", "Miễn phí cho mọi dự án", "Không bắt buộc", "–", "Hai bản nhạc nền"),
    ("Softpop UI Sounds – Khurdbeen", "CC0 1.0 [10]", "Không bắt buộc", "Không có", "click, tap, pick, eat, xu, popup..."),
    ("Interface Sounds – Kenney", "CC0 1.0 [10]", "Không bắt buộc", "Không có", "tick"),
    ("Mixkit", "Mixkit SFX Free License [12]", "Không bắt buộc", "Không bán lại tệp âm thanh rời", "move, win, cat_meow_04"),
    ("Magic Spells SFX Lite – Willosuna", "Giấy phép riêng", "Không bắt buộc", "Không phân phối lại, không đăng ký Content ID",
     "Booster, băng, mở khóa"),
    ("Cozy SFX Lite – Spaceyyy", "Giấy phép riêng", "Không bắt buộc", "Không bán lại tệp", "shop_buy_01"),
    ("Cozy Game UI SFX – lolurio", "CC BY 4.0 [11]", "Bắt buộc", "Không phân phối riêng, không huấn luyện AI", "Chưa dùng"),
    ("TOYMAKER – silent swimmer", "Miễn phí", "Bắt buộc", "–", "Chưa dùng"),
    ("Cozy RPG Jam Pack – paduaalisson", "Miễn phí", "Không bắt buộc", "Không bán lại thành gói nhạc", "Chưa dùng")],
    widths=[3.8, 2.8, 2.1, 3.8, 3.5], size=10.5)
P("Thiết lập hiện tại của game chỉ dùng các gói không bắt buộc ghi công. Dù vậy, màn hình giới thiệu của game vẫn nên có dòng ghi "
  "nhận các tác giả trên. Nếu sau này dùng gói của lolurio hoặc TOYMAKER thì bắt buộc thêm dòng \"UI Sound Effects by lolurio\" và "
  "ghi công silent swimmer.")
P("Tệp `result_lose_01_meowpoof.wav` do em tự ghép từ âm của Mixkit, Willosuna và tiếng mèo. Giấy phép Mixkit và Willosuna đều cho "
  "phép chỉnh sửa và ghép trong sản phẩm, chỉ cấm phân phối lại tệp như một gói âm thanh, nên tệp ghép dùng được trong game.")
H2("3.4. Giấy phép FMOD")
P("FMOD Studio được dùng miễn phí để tạo nội dung. FMOD Engine, phần chạy trong game, miễn phí cho dự án cá nhân, giáo dục và phi "
  "thương mại, và cho dự án thương mại có ngân sách dưới 600 nghìn USD và doanh thu năm dưới 200 nghìn USD, với điều kiện đăng ký "
  "dự án trên trang fmod.com và ghi công trong sản phẩm [8]. Meowgical Blocks là bài tập học phần nên thuộc trường hợp giáo dục; "
  "điều kiện còn lại là thêm dòng \"Made with FMOD Studio by Firelight Technologies Pty Ltd.\" vào màn hình giới thiệu.")
H2("3.5. Những điểm giấy phép còn tồn tại")
B(["Ba tệp `cat_meow_01..03.mp3` có tên kiểu Pixabay nhưng chưa ghi được trang nguồn. Hai trong số đó (02 và 03) đang nằm trong "
   "event Meow của FMOD. Cần tìm lại trang tải để xác nhận giấy phép, hoặc thay bằng `cat_meow_05.wav` của Mixkit đã có sẵn.",
   "Bảy tệp từ phiên bản cũ của dự án (bgm_upbeat, bgm_loop, block_*_03/06, ui_click_04, result_win_10, result_lose_19) không rõ "
   "nguồn. Các tệp này không được gán vào game và được giữ lại chỉ để đối chiếu."])
H2("Tiểu kết chương III")
P("Dự án có 127 tệp âm thanh, trong đó khoảng 30 tệp thực sự được game sử dụng. Số đo mức đỉnh và RMS cho thấy độ to giữa các tệp "
  "chênh lệch lớn, là cơ sở để đặt âm lượng ở chương IV và V. Phần lớn tệp đang dùng có giấy phép CC0 hoặc giấy phép miễn phí không "
  "bắt buộc ghi công; ba tệp tiếng mèo chưa rõ nguồn cần được xử lý trước khi phát hành.")

# =====================================================================
# CHƯƠNG IV
# =====================================================================
chapter("IV", "LẬP TRÌNH HIỆU ỨNG ÂM THANH BẰNG UNITY AUDIO")
P("Chương này trình bày lớp `AudioManager` (220 dòng) và lớp tĩnh `Sfx`, hai thành phần phát mọi hiệu ứng âm thanh của game. Mã "
  "nguồn được trích nguyên văn từ project, chỉ lược bớt các dòng không liên quan.")
H2("4.1. AudioManager và pool nguồn phát")
P("Một AudioSource chỉ phát một clip tại một thời điểm qua `Play`. Nếu dùng chung một nguồn, tiếng sau sẽ cắt tiếng trước; còn "
  "`PlayOneShot` cho phép chồng tiếng nhưng mọi lần phát phải dùng chung `pitch` và `panStereo` của nguồn. Game cần mỗi tiếng có pan "
  "và pitch riêng, nên AudioManager tạo sẵn 8 AudioSource khi khởi động và phát xoay vòng.")
CODE("Đoạn mã 4.1. Tạo pool 8 AudioSource trong AudioManager.Awake", '''
pool = new AudioSource[poolSize];
for (int i = 0; i < poolSize; i++)
{
    var go = new GameObject("SFX " + i);
    go.transform.SetParent(transform);
    var s = go.AddComponent<AudioSource>();
    s.playOnAwake = false;
    s.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
    pool[i] = s;
}''')
P("Hàm `Play` là điểm phát duy nhất của mọi hiệu ứng Unity. Hàm kiểm tra công tắc Sound, lấy nguồn kế tiếp trong pool, nhân âm "
  "lượng của từng tiếng với thanh trượt SFX rồi đặt pan và pitch:")
CODE("Đoạn mã 4.2. Hàm Play phát một tiếng trên nguồn kế tiếp của pool", '''
private void Play(AudioClip clip, float volume, float pan = 0f, float pitch = 1f)
{
    if (clip == null || !GameSettings.SoundOn) return;   // Tắt "Sound" trong Settings
    AudioSource s = pool[next];
    next = (next + 1) % pool.Length;
    s.clip = clip;
    s.volume = volume * GameSettings.SfxVolume;          // Thanh trượt SFX
    s.panStereo = pan;
    s.pitch = pitch;
    s.Play();
}''')
P("Với 8 nguồn, tiếng thứ chín mới cắt tiếng đầu tiên. Hiệu ứng dài nhất đang dùng là tiếng thua 2,02 giây, còn tiếng kéo bị giới "
  "hạn tối đa khoảng 11 lần mỗi giây (mục 4.3), nên trong thực tế chơi gần như không có tiếng nào bị cắt giữa chừng.")
FIG("ph_unity_audiomanager.png", "Component AudioManager trong Unity Inspector", 14)
H2("4.2. Kênh sự kiện Sfx và bảng tiếng sự kiện")
P("Các cơ chế, booster và giao diện phát tiếng qua lớp tĩnh `Sfx`. Lớp này chỉ có một sự kiện và một hàm, không biết gì về Unity "
  "Audio:")
CODE("Đoạn mã 4.3. Lớp Sfx (Core/Sfx.cs)", '''
public static class Sfx
{
    public static event Action<SfxType, Vector2> OnPlay;

    // pos: vị trí trên thế giới (để lệch trái/phải). Bỏ trống = giữa màn hình
    public static void Play(SfxType type, Vector2 pos = default) => OnPlay?.Invoke(type, pos);
}''')
P("AudioManager đăng ký `Sfx.OnPlay` trong `OnEnable` và hủy trong `OnDisable`. Khi nhận sự kiện, nó tìm dòng có cùng loại trong "
  "bảng `eventClips`; mỗi dòng là một đối tượng `SfxClip` gồm loại tiếng, tệp và âm lượng riêng, chỉnh được trong Inspector:")
CODE("Đoạn mã 4.4. Xử lý tiếng sự kiện trong AudioManager", '''
private void HandleSfx(SfxType type, Vector2 pos)
{
    if (eventClips == null) return;
    foreach (SfxClip e in eventClips)
    {
        if (e.type != type) continue;
        Play(e.clip, e.volume, pos == Vector2.zero ? 0f : PanOf(pos));
        return;
    }
}''')
TAB("Bảng tiếng sự kiện SfxType", [
    ("SfxType", "Khi nào phát", "Tệp", "Âm lượng"),
    ("IceCrack", "Băng giảm một lớp", "mechanic_icebreak_01", "0,35"),
    ("IceBreak", "Băng vỡ hẳn", "mechanic_icebreak_01", "0,9"),
    ("LockTick", "Ổ khóa nhận thêm chìa nhưng chưa đủ", "reward_star_01", "0,6"),
    ("Unlock", "Ổ khóa bật ra", "mechanic_unlock_01", "0,9"),
    ("KeyCollect", "Khối chìa vào cửa, chìa bay đi", "reward_unlock_01", "0,7"),
    ("LayerPeel", "Lớp ngoài của khối nhiều lớp bị ăn", "block_drop_01", "0,8"),
    ("BoosterHourglass / Magnet / Wand", "Dùng booster tương ứng", "booster_*_01", "0,9"),
    ("BoosterShuffle", "Xáo vị trí khối", "ui_whoosh_01", "0,9"),
    ("BoosterSelect", "Bấm Magnet hoặc Wand, bàn tối lại chờ chọn", "magic_spellready_01", "0,7"),
    ("BoosterDeny", "Bấm booster không dùng được", "magic_fizzle_01", "0,6"),
    ("Buy / NewBooster", "Mua thành công / mở khóa booster mới", "shop_buy_01 / reward_unlock_02", "0,8 / 0,9"),
    ("Popup / Click / Toggle", "Popup hiện, nút dựng bằng code, gạt công tắc", "ui_popup_01 / ui_click_01 / ui_toggle_01", "0,5 / 1 / 0,9"),
    ("LockedTap", "Chạm khối đang khóa hoặc đóng băng", "ui_cancel_01", "0,6"),
    ("CoinArrive", "Một đồng xu bay tới ô xu", "coin_get_01", "0,5"),
    ("LifeLost", "Mất một tim", "ui_cancel_02", "0,7")], widths=[4.4, 5.2, 4.6, 1.8], size=10.5, center_cols=(3,))
P("Ví dụ, khi băng trên cửa tan hết, `DoorMechanic` chỉ cần gọi `Sfx.Play(SfxType.IceBreak, transform.position)`. Hình 4.2 là "
  "trình tự xử lý của lời gọi đó.")
FIG("h4_1_tuan_tu_sfx.png", "Biểu đồ tuần tự: phát một tiếng sự kiện qua Sfx")
P("Enum `SfxType` chỉ được thêm giá trị mới ở cuối (chú thích trong mã ghi rõ điều này), vì Unity lưu giá trị enum trong Inspector "
  "dưới dạng số. Chèn giá trị vào giữa sẽ làm mọi dòng phía sau trong bảng `eventClips` trỏ sai loại tiếng.")
H2("4.3. Tiếng kéo khối: cao độ theo chuỗi bước")
P("Mỗi lần khối đi sang một ô, `BlockInstance` phát sự kiện `OnMoved` kèm vị trí ô mới. Tiếng kéo lặp lại rất nhiều nên mã xử lý "
  "ba việc: nâng cao độ dần khi khối đi liền nhiều ô, giới hạn số tiếng mỗi giây, và thêm dao động ngẫu nhiên nhỏ để các tiếng "
  "giống hệt nhau không nghe như máy.")
CODE("Đoạn mã 4.5. Xử lý tiếng kéo khối", '''
private static readonly int[] Scale = { 0, 1, 2, 3, 4 };   // tối đa 4 nửa cung

private void HandleMove(Vector2 pos)
{
    int semis = Scale[Mathf.Min(chain, Scale.Length - 1)];
    chain++;
    if (moveVariants == null || moveVariants.Length == 0) return;
    if (Time.unscaledTime - lastMoveTime < moveMinGap) return;   // giới hạn số tiếng move
    lastMoveTime = Time.unscaledTime;

    float pitch = Mathf.Pow(2f, semis / 12f) * Random.Range(0.98f, 1.02f);
    AudioClip clip = moveVariants[Random.Range(0, moveVariants.Length)];
    Play(clip, moveVolume, PanOf(pos), pitch);
}''')
P("Biến `chain` đếm số ô đã đi trong lần kéo hiện tại và về 0 khi người chơi nhấc khối mới (`HandleLifted`). Ô thứ nhất phát ở cao "
  "độ gốc, mỗi ô sau cao hơn một nửa cung, tới ô thứ năm trở đi giữ ở +4 nửa cung (hệ số 1,260). Giới hạn 4 nửa cung được chọn sau "
  "khi nghe thử: lên cao hơn thì tiếng gõ trở nên chói. Hình 4.3 thể hiện hệ số pitch theo số ô.")
FIG("h4_2_cao_do_chuoi_buoc.png", "Hệ số pitch của tiếng kéo theo số ô đã đi", 14)
P("Khi người chơi kéo nhanh, khối có thể đi hai ba ô trong cùng một khung hình. Không có giới hạn thì các tiếng chồng lên nhau thành "
  "một tiếng to, rè. `moveMinGap` = 0,09 giây giới hạn tối đa khoảng 11 tiếng mỗi giây; ô bị bỏ qua tiếng vẫn tăng `chain`, nên cao "
  "độ của tiếng kế tiếp vẫn đúng với quãng đường đã đi. Mã dùng `Time.unscaledTime` để giới hạn vẫn đúng khi game đổi `timeScale`.")
TAB("Thông số của tiếng kéo khối", [
    ("Thông số", "Giá trị", "Lý do"),
    ("moveVolume", "0,35", "Tiếng lặp nhiều nhất, RMS tệp −27 dBFS, không được lấn nhạc"),
    ("moveMinGap", "0,09 s", "Tối đa khoảng 11 tiếng mỗi giây khi kéo nhanh"),
    ("Scale", "0, 1, 2, 3, 4 nửa cung", "Nghe tiến dần như bậc thang, không chói"),
    ("Dao động ngẫu nhiên", "±2% (khoảng ±0,35 nửa cung)", "Tránh lặp lại y hệt"),
    ("moveVariants", "1 tệp: block_move_01.wav", "Trộn nhiều loại tiếng gõ nghe rối, nên chỉ giữ một")], widths=[3.4, 4.6, 8])
H2("4.4. Cân bằng trái phải theo vị trí")
P("Hàm `PanOf` đổi vị trí của khối sang tọa độ viewport của camera (0 ở mép trái, 1 ở mép phải), rồi đưa về khoảng −1 đến 1 và nhân "
  "với `panAmount` = 0,8:")
CODE("Đoạn mã 4.6. Tính pan từ vị trí trên màn hình", '''
private float PanOf(Vector2 worldPos)
{
    float x = Camera.main.WorldToViewportPoint(worldPos).x;
    return Mathf.Clamp(x * 2f - 1f, -1f, 1f) * panAmount;
}''')
P("Hệ số 0,8 giữ một phần tiếng ở tai còn lại. Với pan = ±1, người nghe bằng tai nghe sẽ thấy tiếng mất hẳn ở một bên, gây khó chịu "
  "khi khối ở sát mép bàn. Tiếng sự kiện không truyền vị trí (ví dụ Hourglass, Popup) được phát giữa với pan = 0.")
FIG("h4_3_pan.png", "Hàm pan theo vị trí ngang và mức hai kênh tương ứng", 16)
H2("4.5. Phân biệt chạm ô trống, nhấc khối và bấm nút")
P("Một lần chạm màn hình có thể là nhấc khối, bấm nút giao diện, hoặc chạm vào chỗ trống. Mỗi trường hợp cần một tiếng khác nhau và "
  "không được kêu hai tiếng cùng lúc. Vấn đề là thứ tự chạy `Update` giữa các script không cố định, nên lúc xử lý cú chạm AudioManager "
  "chưa biết khối đã được nhấc hay chưa.")
P("Giải pháp là kiểm tra trong `LateUpdate`, hàm chạy sau mọi `Update` của khung hình. Khi `BlockInstance` báo `OnLifted`, AudioManager "
  "đánh dấu `liftedThisFrame`. Trong `LateUpdate`, nếu có cú chạm mà khung hình đó không có khối nào được nhấc và vị trí chạm không nằm "
  "trên một nút (kiểm tra bằng `EventSystem.RaycastAll` và `Selectable`), thì phát tiếng `tap`. Nút giao diện tự phát tiếng `click` "
  "qua On Click của nó.")
CODE("Đoạn mã 4.7. Phát tiếng chạm ô trống trong LateUpdate", '''
private void LateUpdate()
{
    bool pressed = Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
    if (pressed && !liftedThisFrame && !IsOverButton(Pointer.current.position.ReadValue()))
        Play(tap, 0.5f);
    liftedThisFrame = false;
}''')
H2("4.6. Va tường, cửa, đồng hồ và kết quả")
P("Các sự kiện còn lại được xử lý bằng các quy tắc ngắn:")
B(["**Va tường** (`DragController.OnBlocked`): có thời gian chờ 0,25 giây để kéo dọc tường không kêu liên tục. Tiếng này hiện đang "
   "tắt (clip để trống) vì khi chơi thử nó kêu quá thường xuyên; tệp block_blocked_01 vẫn được giữ để bật lại.",
   "**Khối chạm cửa** (`OnEnterDoor`): phát `eat` âm lượng 0,7, pan theo vị trí cửa. Khi khối đã bị ăn xong (`OnBlockEaten`), "
   "AudioManager phát event Meow của FMOD (mục 5.5).",
   "**Đồng hồ**: `OnTimeChanged` gửi số giây còn lại mỗi khung hình. Mã làm tròn lên thành giây nguyên và chỉ phát `tick` khi số giây "
   "đổi và nằm trong khoảng 1 đến 10, nên 10 giây cuối có đúng 10 tiếng tích tắc. `lastTickSec` được đặt lại khi bắt đầu màn mới.",
   "**Kết quả**: thua thì phát `lose` ngay. Thắng thì đợi 0,35 giây (`Invoke(nameof(PlayWin), 0.35f)`) vì khối cuối cùng vừa bị ăn "
   "và tiếng mèo đang kêu; phát ngay thì nhạc thắng lấp mất tiếng mèo."])
H2("4.7. Nạp trước dữ liệu âm thanh")
P("Các tệp trong dự án đang để Preload Audio Data tắt (Bảng 6.3), nên dữ liệu chỉ được nạp lần đầu khi `Play` được gọi. Với tiếng "
  "dài như win, lose, lần phát đầu có thể bị im hoặc trễ. AudioManager vì vậy chủ động nạp bốn clip quan trọng ngay trong `Awake`:")
CODE("Đoạn mã 4.8. Nạp trước các clip kết quả", '''
foreach (AudioClip c in new[] { win, lose, tick, eat })
{
    if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
}''')
H2("Tiểu kết chương IV")
P("AudioManager gom mọi hiệu ứng Unity về một hàm Play với pool 8 nguồn, nhờ đó mỗi tiếng có pan và pitch riêng mà không cắt nhau. "
  "Lớp tĩnh Sfx giúp 20 loại tiếng sự kiện được phát từ bất kỳ đâu chỉ bằng một dòng lệnh. Các logic nhỏ như cao độ theo chuỗi bước, "
  "giới hạn nhịp, pan theo vị trí và kiểm tra trong LateUpdate đáp ứng các yêu cầu YC1 đến YC4 và YC8.")

# =====================================================================
# CHƯƠNG V
# =====================================================================
chapter("V", "NHẠC NỀN THÍCH ỨNG VỚI FMOD STUDIO")
H2("5.1. Cấu trúc project FMOD")
P("Project FMOD nằm ở `FMOD/MeowgicalBlocksSFX/MeowgicalBlocksSFX.fspro`, làm bằng FMOD Studio 2.03.14. Bảng 5.1 được lấy trực tiếp "
  "từ các tệp metadata XML của project.")
TAB("Thành phần của project FMOD", [
    ("Loại", "Tên", "Cấu hình"),
    ("Event", "event:/Music/Menu", "Một Single Instrument music_menu_01_school.wav, loop region 0 → 53,24 s"),
    ("Event", "event:/Music/Game", "Single Instrument music_game_01_startroom.wav (55,70 s), bật Loop và Async; Pitch tự động hóa theo Tension"),
    ("Event", "event:/SFX/Meow", "Multi Instrument ba tiếng mèo, Randomizer pitch ±2"),
    ("Parameter", "Tension", "Tham số toàn cục dạng preset, giá trị đầu 0, khoảng 0 đến 1"),
    ("Group bus", "Music", "Có hiệu ứng Multiband EQ dùng cho snapshot Pause"),
    ("Return bus", "Reverb", "Hiệu ứng SFX Reverb"),
    ("Snapshot", "snapshot:/Pause", "Bus Music: âm lượng −6 dB, EQ băng A cắt ở 800 Hz"),
    ("Snapshot", "snapshot:/Duck", "Bus Music: âm lượng −16 dB"),
    ("Bank", "Master.bank, Master.strings.bank", "Bản build Desktop: 1.223.616 byte và 1.036 byte")], widths=[2.6, 4.4, 9])
FIG("ph_fmod_mixer.png", "Mixer của project FMOD với bus Music, Reverb và hai snapshot", 14)
H2("5.2. Event nhạc menu và màn chơi")
P("Hai bản nhạc của Magic Box đã được tác giả làm sẵn để lặp liền (\"Tracks loop seamlessly\" trong giấy phép), nên vùng lặp phủ "
  "toàn bộ bản nhạc. Event Menu dùng loop region trên timeline; event Game bật thuộc tính Loop của instrument. Hình 5.2 là dạng sóng "
  "của hai bản nhạc: mức đỉnh lần lượt là −2,9 và −1,1 dBFS, mức RMS −22,5 và −19,7 dBFS, nên nhạc màn chơi to hơn nhạc menu khoảng "
  "2,8 dB, hợp với không khí nhanh hơn khi chơi.")
FIG("h5_1_dang_song_nhac.png", "Dạng sóng hai bản nhạc nền và vùng lặp")
P("Lớp `MusicFMOD` có thêm một lớp bảo vệ: trong `Update`, nếu instance nhạc đã chuyển sang trạng thái STOPPED (ví dụ do event chưa "
  "đặt loop) thì gọi `start` lại. Nhờ vậy nhạc không bao giờ im giữa màn vì lỗi cấu hình trong Studio.")
H2("5.3. Tham số Tension")
P("Khi màn chơi còn ít thời gian, nhạc cần gấp gáp hơn mà không đổi sang bản khác. Event Game có một đường automation trên thuộc tính "
  "Pitch của instrument theo tham số Tension: điểm đầu (Tension ≈ 0) có pitch 0, điểm cuối (Tension = 1) có pitch +2 nửa cung. Phía "
  "mã chỉ cần tính Tension từ thời gian còn lại:")
CODE("Đoạn mã 5.1. Cập nhật Tension theo thời gian còn lại", '''
[SerializeField] private float lowTime = 30f;   // còn bao nhiêu giây thì nhạc bắt đầu nhanh lên

private void HandleTime(float timeLeft)
{
    float tension = 1f - Mathf.Clamp01(timeLeft / lowTime);
    music.setParameterByName("Tension", tension);
}''')
P("Khi còn nhiều hơn 30 giây, Tension = 0 và nhạc giữ nguyên. Từ 30 giây trở xuống, Tension tăng tuyến tính tới 1 khi hết giờ, nhạc "
  "lên dần tới +2 nửa cung (tốc độ phát nhanh hơn khoảng 12%). Mỗi lần bắt đầu màn, `HandleLevelStart` đặt Tension về 0. Mức +2 nửa "
  "cung được chọn sau khi thử nhiều cách khác: hiệu ứng tremolo làm nhạc rung nhưng không tạo cảm giác gấp, còn đổi hẳn sang bản nhạc "
  "căng thẳng thì cắt ngang mạch chơi.")
FIG("h5_2_tension.png", "Giá trị Tension và pitch nhạc theo thời gian còn lại", 15)
FIG("ph_fmod_event_game.png", "Event Music/Game trong FMOD Studio với automation Pitch theo Tension", 14)
H2("5.4. Snapshot Pause và Duck")
P("Snapshot là một event đặc biệt: bật bằng `start`, tắt bằng `stop`. Khi bật, các thuộc tính mixer mà snapshot ghi đè sẽ chuyển dần "
  "sang giá trị của snapshot; khi tắt với `ALLOWFADEOUT`, chúng trở về dần.")
B(["**Pause**: bật khi `PauseController.OnPaused`, tắt khi `OnResumed`. Bus Music giảm 6 dB và qua bộ lọc của Multiband EQ ở 800 Hz, "
   "nhạc nghe như vọng từ phòng bên, báo hiệu game đang dừng mà không tắt hẳn.",
   "**Duck**: bật khi `OnGameEnd` (cả thắng lẫn thua), giảm bus Music 16 dB để tiếng kết quả nổi rõ. Duck được tắt khi bắt đầu màn mới "
   "hoặc về menu."])
CODE("Đoạn mã 5.2. Bật và tắt snapshot", '''
private void StartSnapshot(ref EventInstance snap, EventReference reference)
{
    if (snap.isValid()) return;              // đang bật rồi thì thôi
    snap = RuntimeManager.CreateInstance(reference);
    snap.start();
}

private void StopSnapshot(ref EventInstance snap)
{
    if (!snap.isValid()) return;
    snap.stop(STOP_MODE.ALLOWFADEOUT);
    snap.release();
    snap.clearHandle();
}''')
P("Tham số `ref` cho phép một cặp hàm dùng chung cho cả hai snapshot. Kiểm tra `isValid()` ở đầu `StartSnapshot` ngăn tạo hai instance "
  "Pause chồng nhau, vì khi đó tắt một instance thì nhạc vẫn bị giảm mãi. Lỗi này từng xảy ra khi người chơi bấm Restart hoặc Home "
  "từ popup Pause; `PauseController.ClosePopup` vì vậy luôn phát `OnResumed` dù đóng popup bằng nút nào, và `HandleLevelStart`, "
  "`HandleLevelStop` cũng gỡ snapshot Pause cho chắc.")
FIG("h5_3_tuan_tu_thang.png", "Biểu đồ tuần tự: âm thanh khi người chơi thắng màn")
H2("5.5. Event tiếng mèo")
P("Tiếng mèo kêu khi khối bị ăn là âm đặc trưng của game và được phát rất nhiều lần, nên cần biến thể để không nhàm. Event SFX/Meow "
  "dùng Multi Instrument chứa ba tệp; mỗi lần phát FMOD chọn một tệp và Randomizer đổi pitch ngẫu nhiên trong khoảng ±2.")
P("Ba tệp có độ to rất khác nhau. Công cụ `Measure Meow Loudness` (mục 6.2) đo RMS của phần có tiếng (bỏ khung 20 ms nhỏ hơn 1/5 "
  "khung to nhất) để cân bằng. Từ kết quả đo, Volume của từng instrument trong FMOD được đặt: cat_meow_03 +8 dB, cat_meow_04 −7,5 dB, "
  "cat_meow_02 giữ 0 dB. Khoảng chênh giữa tiếng to nhất và nhỏ nhất giảm từ 21,8 dB xuống 6,3 dB (Hình 5.6). cat_meow_03 vẫn nhỏ hơn "
  "hai tiếng còn lại vì tăng thêm sẽ làm rõ tiếng ồn nền của tệp gốc có tần số lấy mẫu 24 kHz.")
FIG("h5_4_can_bang_meo.png", "Độ to phần có tiếng của ba tệp mèo trước và sau khi chỉnh Volume", 13)
CODE("Đoạn mã 5.3. Phát tiếng mèo theo thanh trượt SFX", '''
private void HandleEaten()
{
    if (!GameSettings.SoundOn || meow.IsNull) return;
    // Tạo instance thay cho PlayOneShot để đặt được âm lượng; release để FMOD tự dọn khi kêu xong
    FMOD.Studio.EventInstance e = FMODUnity.RuntimeManager.CreateInstance(meow);
    e.setVolume(GameSettings.SfxVolume);
    e.start();
    e.release();
}''')
P("`RuntimeManager.PlayOneShot` gọn hơn nhưng không cho đặt âm lượng của lần phát. Tạo instance, đặt volume, `start` rồi `release` "
  "ngay là cách chuẩn để phát một lần với thuộc tính riêng: instance vẫn kêu hết rồi FMOD tự giải phóng.")
H2("5.6. Vòng đời instance nhạc trong MusicFMOD")
P("`MusicFMOD` giữ một instance nhạc tại một thời điểm. Hàm `PlayMusic` so sánh GUID của event cần phát với event đang phát; nếu trùng "
  "thì giữ nguyên, để bấm Restart không làm nhạc phát lại từ đầu. Nếu khác thì dừng bài cũ có fade-out rồi tạo bài mới.")
CODE("Đoạn mã 5.4. Đổi bài và dừng bài cũ", '''
private void PlayMusic(EventReference next)
{
    if (music.isValid() && playing.Guid.Equals(next.Guid)) return;
    StopMusic();
    music = RuntimeManager.CreateInstance(next);
    music.setVolume(GameSettings.MusicGain);
    music.start();
    playing = next;
}

private void StopMusic()
{
    if (!music.isValid()) return;
    EventInstance old = music;
    music.clearHandle();   // bỏ tham chiếu trước để Update không phát lại bài đang tắt dần
    old.stop(STOP_MODE.ALLOWFADEOUT);
    old.release();         // FMOD giải phóng khi dừng xong, không rò bộ nhớ
}''')
P("Thứ tự trong `StopMusic` có lý do: biến `music` được xóa handle trước khi dừng. Nếu không, trong lúc bài cũ đang fade-out và chuyển "
  "sang STOPPED, vòng kiểm tra trong `Update` (mục 5.2) sẽ thấy trạng thái STOPPED và gọi `start` lại bài vừa tắt. Cuối cùng, "
  "`OnDestroy` dừng nhạc và cả hai snapshot để không còn instance nào sống sót khi đổi scene.")
TAB("Sự kiện game và phản ứng của MusicFMOD", [
    ("Sự kiện", "Phản ứng"),
    ("Start (mở game)", "Phát event:/Music/Menu, áp âm lượng đã lưu"),
    ("OnLevelStart", "Tắt Duck và Pause, phát event:/Music/Game, đặt Tension = 0"),
    ("OnTimeChanged", "Cập nhật Tension theo thời gian còn lại"),
    ("OnGameEnd", "Bật snapshot Duck"),
    ("OnPaused / OnResumed", "Bật / tắt snapshot Pause"),
    ("OnLevelStop (về menu)", "Tắt Duck và Pause, phát lại event:/Music/Menu"),
    ("GameSettings.OnChanged", "Áp âm lượng nhạc và âm lượng tổng"),
    ("OnDestroy", "Dừng và giải phóng nhạc, hai snapshot")], widths=[5, 11])
H2("Tiểu kết chương V")
P("FMOD Studio đảm nhận phần âm thanh cần thay đổi theo trạng thái màn chơi: nhạc menu và màn chơi lặp liền, nhạc lên cao độ khi sắp "
  "hết giờ, nhạc nhỏ và mờ đi khi tạm dừng, nhường chỗ cho tiếng kết quả, và tiếng mèo có biến thể đã được cân độ to. Mã C# chỉ gửi "
  "trạng thái và quản lý vòng đời instance; mọi giá trị nghe thấy được (độ giảm dB, tần số cắt, mức pitch) nằm trong project FMOD và "
  "chỉnh được mà không cần sửa mã. Phần này đáp ứng YC5 và YC6.")

# =====================================================================
# CHƯƠNG VI
# =====================================================================
chapter("VI", "CÀI ĐẶT NGƯỜI CHƠI, CÔNG CỤ EDITOR VÀ ĐÁNH GIÁ")
H2("6.1. Cài đặt âm thanh của người chơi")
P("Popup Settings có hai công tắc Sound, Music và ba thanh trượt âm lượng SFX, Nhạc, Tổng. Lớp tĩnh `GameSettings` lưu các giá trị này "
  "trong PlayerPrefs [9] và phát sự kiện `OnChanged` mỗi khi có thay đổi.")
TAB("Các khóa PlayerPrefs của cài đặt âm thanh", [
    ("Thuộc tính", "Khóa", "Kiểu, mặc định", "Nơi sử dụng"),
    ("SoundOn", "Meowgical.Settings.Sound", "int, 1", "AudioManager.Play, HandleEaten"),
    ("MusicOn", "Meowgical.Settings.Music", "int, 1", "MusicGain"),
    ("SfxVolume", "Meowgical.Settings.SfxVolume", "float, 1", "Volume từng tiếng Unity và tiếng mèo"),
    ("MusicVolume", "Meowgical.Settings.MusicVolume", "float, 1", "Volume instance nhạc FMOD"),
    ("MasterVolume", "Meowgical.Settings.MasterVolume", "float, 1", "AudioListener.volume và bus:/ của FMOD")],
    widths=[2.8, 5.6, 2.6, 5], size=10.5)
CODE("Đoạn mã 6.1. Gộp công tắc và thanh trượt thành mức phát thật", '''
public static float MusicGain => MusicOn ? MusicVolume : 0f;
public static float SfxGain => SoundOn ? SfxVolume : 0f;

// Kéo thanh trượt gọi rất nhiều lần mỗi giây => chỉ ghi vào bộ nhớ, không ghi đĩa ngay
private static void SaveVolume(string key, float value)
{
    PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
    OnChanged?.Invoke();
}''')
P("Công tắc gọi `PlayerPrefs.Save()` ngay vì chỉ đổi một lần mỗi lần bấm. Thanh trượt thì không: kéo thanh trượt gọi setter hàng chục "
  "lần mỗi giây, ghi đĩa mỗi lần sẽ gây giật trên điện thoại. Giá trị thanh trượt được Unity ghi xuống đĩa khi thoát game hoặc khi có "
  "lệnh Save khác (gạt công tắc, cộng xu, qua màn).")
P("Âm lượng tổng cần tác động lên cả hai hệ thống, vì hiệu ứng phát bằng Unity còn nhạc và tiếng mèo phát bằng FMOD. `MusicFMOD` áp "
  "cùng một giá trị cho `AudioListener.volume` và cho Master bus `bus:/` của FMOD. Lời gọi `GetBus` được bọc trong `try` để nếu bank "
  "chưa nạp được (FMOD lỗi khởi động) thì game vẫn chạy, chỉ mất nhạc.")
CODE("Đoạn mã 6.2. Áp âm lượng nhạc và âm lượng tổng", '''
private void ApplyMusicSetting()
{
    if (music.isValid()) music.setVolume(GameSettings.MusicGain);
    float master = GameSettings.MasterVolume;
    AudioListener.volume = master;
    try { RuntimeManager.GetBus("bus:/").setVolume(master); }
    catch (System.Exception) { }
}''')
FIG("h6_1_tuan_tu_am_luong.png", "Biểu đồ tuần tự: người chơi đổi âm lượng nhạc")
FIG("ph_settings_popup.png", "Popup Settings với công tắc và ba thanh trượt âm lượng", 12)
P("Một chi tiết nhỏ trong `SettingsPopup`: tiếng gạt công tắc được phát trước khi đổi giá trị. Nhờ vậy khi người chơi tắt Sound, họ "
  "vẫn nghe được tiếng gạt cuối cùng xác nhận thao tác.")
H2("6.2. Công cụ hỗ trợ trong Unity Editor")
TAB("Các công cụ Editor phục vụ âm thanh", [
    ("Menu", "Tệp", "Chức năng"),
    ("Tools > Meowgical > Assign Audio Clips", "AudioClipsAssign.cs (91 dòng)",
     "Gán toàn bộ clip, bảng 20 tiếng sự kiện và các thông số move vào AudioManager theo đường dẫn cố định, rồi lưu scene"),
    ("Tools > Meowgical > Mute FMOD (Ctrl+Shift+M)", "FmodMuteToggle.cs (50 dòng)",
     "Tắt tiếng cả Unity (EditorUtility.audioMasterMute) và FMOD (setMute trên bus:/) khi test; nhớ trạng thái qua EditorPrefs"),
    ("Tools > Meowgical > Measure Meow Loudness", "MeowLoudness.cs (42 dòng)",
     "Đọc mẫu của các tệp trong SFX/Cat, tính RMS phần có tiếng theo khung 20 ms, in kết quả ra Console")], widths=[4.8, 3.6, 7.6], size=11)
P("Công cụ gán clip giải quyết một vấn đề thực tế: khi sắp xếp lại thư mục Audio, các tham chiếu trong Inspector bị mất và gán lại "
  "bằng tay 30 ô rất dễ sai. Với script, việc gán lại chỉ cần một lần bấm menu và chạy lại bao nhiêu lần cũng cho cùng kết quả. "
  "Script cũng là nơi ghi lại các quyết định âm thanh, ví dụ dòng đặt `blocked` = null kèm chú thích lý do tạm tắt.")
CODE("Đoạn mã 6.3. Thuật toán đo độ to phần có tiếng trong MeowLoudness", '''
int frame = Mathf.Max(1, clip.frequency / 50) * clip.channels;   // khung 20 ms
int n = data.Length / frame;
var rms = new float[n];
float peak = 0f;
for (int f = 0; f < n; f++)
{
    double s = 0;
    for (int i = f * frame; i < (f + 1) * frame; i++) s += data[i] * data[i];
    rms[f] = Mathf.Sqrt((float)(s / frame));
    peak = Mathf.Max(peak, rms[f]);
}
// Chỉ tính các khung to hơn 1/5 khung to nhất (bỏ khoảng lặng)
double e = 0; int c = 0;
foreach (float v in rms) if (v > peak * 0.2f) { e += v * v; c++; }
float loud = 20f * Mathf.Log10(Mathf.Sqrt((float)(e / Mathf.Max(1, c))) + 1e-9f);''')
P("Bỏ các khung yên lặng là cần thiết vì tiếng mèo có độ dài và khoảng lặng hai đầu khác nhau. RMS của toàn tệp sẽ phạt tệp có "
  "khoảng lặng dài, dù phần tiếng kêu của nó không nhỏ hơn.")
H2("6.3. Tối ưu cho điện thoại")
P("Bảng 6.3 tổng hợp thiết lập nhập hiện tại, đọc từ các tệp .meta của 127 tệp âm thanh.")
TAB("Thiết lập nhập hiện tại của các tệp âm thanh", [
    ("Thuộc tính", "Giá trị hiện tại (mọi nhóm)", "Ghi chú"),
    ("Load Type", "Decompress On Load", "Giá trị mặc định của Unity"),
    ("Compression Format", "Vorbis, Quality 100", "Giá trị mặc định"),
    ("Force To Mono", "Tắt", "–"),
    ("Preload Audio Data", "Tắt", "AudioManager nạp trước win, lose, tick, eat"),
    ("Load In Background", "Tắt", "–")], widths=[4, 5.5, 6.5])
P("Thiết lập này chấp nhận được vì hai bản nhạc dài nhất không đi qua Unity mà được FMOD đóng vào Master.bank (khoảng 1,2 MB sau khi "
  "mã hóa, so với 18,8 MB WAV gốc), còn các hiệu ứng đang dùng đều ngắn. Khi giải nén, toàn bộ khoảng 30 hiệu ứng đang dùng chiếm cỡ "
  "vài MB RAM. Các bước tối ưu tiếp theo nên làm trước khi phát hành:")
B(["Bật Force To Mono cho hiệu ứng: game đã tự pan bằng panStereo nên tệp stereo không thêm thông tin, ép mono giảm một nửa bộ nhớ.",
   "Hạ Quality của Vorbis xuống khoảng 50 đến 70 cho hiệu ứng; với tiếng dưới 1 giây khó nghe ra khác biệt.",
   "Với các tiếng rất ngắn phát liên tục (move, tick, click), cân nhắc ADPCM để giải mã nhẹ hơn.",
   "Đặt Override cho Android trong Import Settings thay vì sửa thiết lập mặc định, để bản Editor vẫn giữ chất lượng gốc."])
H2("6.4. Đánh giá theo yêu cầu")
TAB("Đánh giá hệ thống âm thanh theo các yêu cầu ở mục 2.2", [
    ("Mã", "Mức độ", "Nhận xét"),
    ("YC1", "Đạt", "Chạm, nhấc, kéo, cửa đều có tiếng; tiếng va tường đang tạm tắt theo lựa chọn thiết kế"),
    ("YC2", "Đạt", "Pool 8 nguồn, hiệu ứng dài nhất 2,02 s"),
    ("YC3", "Đạt", "Tối đa khoảng 11 tiếng kéo mỗi giây"),
    ("YC4", "Đạt", "Pan theo viewport x, hệ số 0,8"),
    ("YC5", "Đạt", "Tension 0 → 1 trong 30 s cuối, nhạc lên +2 nửa cung"),
    ("YC6", "Đạt", "Snapshot Pause và Duck, có chống chồng instance"),
    ("YC7", "Đạt một phần", "Đủ chức năng; giá trị thanh trượt chưa được ghi đĩa ngay khi đóng popup"),
    ("YC8", "Đạt", "Gameplay chỉ phát sự kiện, không tham chiếu lớp âm thanh"),
    ("YC9", "Đạt một phần", "Có CREDITS.md và _Licenses; ba tệp tiếng mèo chưa xác minh nguồn")], widths=[1.5, 3, 11.5], center_cols=(0, 1))
P("Các đánh giá trên dựa trên việc đọc mã nguồn, cấu hình FMOD và chơi thử trong Editor. Dự án chưa có kiểm thử tự động cho phần âm "
  "thanh và chưa đo CPU, bộ nhớ âm thanh trên điện thoại thật bằng Unity Profiler hoặc FMOD Profiler.")
H2("6.5. Kết luận")
H3("Kết quả đạt được")
P("Báo cáo đã trình bày toàn bộ phần âm thanh của Meowgical Blocks: cơ sở lý thuyết, kiến trúc hướng sự kiện kết hợp Unity Audio và "
  "FMOD Studio, 127 tệp tài nguyên cùng số đo và giấy phép, mã nguồn phát hiệu ứng với pool, pan, cao độ theo chuỗi bước, nhạc nền "
  "thích ứng với tham số Tension, hai snapshot, event tiếng mèo đã cân độ to, cài đặt âm lượng của người chơi và ba công cụ Editor.")
H3("Bài học kinh nghiệm")
B(["Tách âm thanh khỏi gameplay bằng sự kiện giúp thêm và chỉnh âm rất nhanh, nhưng cần quy ước rõ, ví dụ chỉ thêm giá trị enum ở cuối.",
   "Đo mức âm trước khi đặt âm lượng tiết kiệm nhiều lần nghe thử; chênh lệch 20 dB giữa các tệp không thể đoán bằng tai lúc tải về.",
   "Với FMOD, vòng đời instance (start, stop, release, clearHandle) là nguồn lỗi chính: nhạc phát lại sau khi tắt, snapshot không tắt."])
H3("Hạn chế")
B(["Ba tệp tiếng mèo chưa xác minh được nguồn và giấy phép.",
   "Thiết lập nhập Unity đang để mặc định, chưa tối ưu cho Android.",
   "Mới có một bản nhạc màn chơi; chưa có kiểm thử tự động và đo hiệu năng trên thiết bị thật."])
H3("Hướng phát triển")
B(["Thay hoặc xác minh nguồn ba tệp tiếng mèo; thêm màn hình ghi công gồm FMOD và các tác giả âm thanh.",
   "Áp dụng các bước tối ưu ở mục 6.3 và đo lại bằng Unity Profiler trên điện thoại.",
   "Thêm kiểm thử Edit Mode cho các hàm thuần như PanOf, công thức Tension, quy tắc giới hạn nhịp.",
   "Gọi PlayerPrefs.Save khi đóng popup Settings để giá trị thanh trượt không mất khi game bị tắt đột ngột."])

# =====================================================================
# TÀI LIỆU THAM KHẢO
# =====================================================================
H1("TÀI LIỆU THAM KHẢO")
refs = [
    'Unity Technologies, "Audio overview," Unity 6 Manual. [Online]. Available: https://docs.unity3d.com/Manual/AudioOverview.html',
    'Unity Technologies, "AudioSource," Unity Scripting API. [Online]. Available: https://docs.unity3d.com/ScriptReference/AudioSource.html',
    'Unity Technologies, "Audio Clip import settings," Unity 6 Manual. [Online]. Available: https://docs.unity3d.com/Manual/class-AudioClip.html',
    'Unity Technologies, "AudioSource.panStereo," Unity Scripting API. [Online]. Available: https://docs.unity3d.com/ScriptReference/AudioSource-panStereo.html',
    'Firelight Technologies, "FMOD Studio User Manual 2.03." [Online]. Available: https://www.fmod.com/docs/2.03/studio/welcome-to-fmod-studio.html',
    'Firelight Technologies, "FMOD for Unity 2.03." [Online]. Available: https://www.fmod.com/docs/2.03/unity/welcome.html',
    'Firelight Technologies, "Studio API Reference: EventInstance." [Online]. Available: https://www.fmod.com/docs/2.03/api/studio-api-eventinstance.html',
    'Firelight Technologies, "FMOD Licensing" và FMOD End User Licence Agreement. [Online]. Available: https://www.fmod.com/licensing',
    'Unity Technologies, "PlayerPrefs," Unity Scripting API. [Online]. Available: https://docs.unity3d.com/ScriptReference/PlayerPrefs.html',
    'Creative Commons, "CC0 1.0 Universal." [Online]. Available: https://creativecommons.org/publicdomain/zero/1.0/',
    'Creative Commons, "Attribution 4.0 International (CC BY 4.0)." [Online]. Available: https://creativecommons.org/licenses/by/4.0/',
    'Mixkit, "Mixkit Sound Effects Free License." [Online]. Available: https://mixkit.co/license/#sfxFree',
    'ognomo, "Magic Box: Cute Royalty Free Music," itch.io. [Online]. Available: https://ognomo.itch.io/magic-box-cute-royalty-free-music',
    'Kenney, "Interface Sounds," kenney.nl. [Online]. Available: https://kenney.nl/assets/interface-sounds',
    'K. Collins, Game Sound: An Introduction to the History, Theory, and Practice of Video Game Music and Sound Design. MIT Press, 2008.',
    'K. C. Pohlmann, Principles of Digital Audio, 6th ed. McGraw-Hill, 2011.',
]
for i, r in enumerate(refs, 1):
    p = doc.add_paragraph()
    p.paragraph_format.first_line_indent = Cm(-1); p.paragraph_format.left_indent = Cm(1)
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.add_run(f"[{i}]\t{r}")

# ---------------- Danh mục hình, bảng ----------------
def fill_list(mark, items, prefix):
    for p in doc.paragraphs:
        if p.text == mark:
            p.text = ""
            first = True
            anchor = p
            for num, title in items:
                if first:
                    q = anchor; first = False
                else:
                    new = OxmlElement("w:p"); anchor._p.addnext(new)
                    from docx.text.paragraph import Paragraph
                    q = Paragraph(new, anchor._parent); anchor = q
                q.paragraph_format.first_line_indent = Cm(0)
                q.paragraph_format.space_after = Pt(2)
                q.alignment = WD_ALIGN_PARAGRAPH.LEFT
                q.paragraph_format.tab_stops.add_tab_stop(Cm(16), WD_TAB_ALIGNMENT.RIGHT, WD_TAB_LEADER.DOTS)
                q.add_run(f"{prefix} {num}. {title}\t{{{{P:{prefix}{num}}}}}")
            return


def fill_toc():
    from docx.text.paragraph import Paragraph
    for p in doc.paragraphs:
        if p.text != TOC_MARK: continue
        p.text = ""
        anchor = None
        for k, (lvl, text, name) in enumerate(heads):
            if k == 0: q = p
            else:
                new = OxmlElement("w:p"); anchor._p.addnext(new); q = Paragraph(new, anchor._parent)
            anchor = q
            pf = q.paragraph_format
            pf.first_line_indent = Cm(0); pf.left_indent = Cm([0, 0, 0.6, 1.2][lvl])
            pf.space_after = Pt(2); pf.line_spacing = 1.3
            q.alignment = WD_ALIGN_PARAGRAPH.LEFT
            pf.tab_stops.add_tab_stop(Cm(16), WD_TAB_ALIGNMENT.RIGHT, WD_TAB_LEADER.DOTS)
            h = OxmlElement("w:hyperlink"); h.set(qn("w:anchor"), name); h.set(qn("w:history"), "1")
            r = OxmlElement("w:r"); rpr = OxmlElement("w:rPr")
            if lvl == 1: b = OxmlElement("w:b"); rpr.append(b)
            if lvl == 3: it = OxmlElement("w:i"); rpr.append(it)
            r.append(rpr); t = OxmlElement("w:t"); t.text = text; t.set(qn("xml:space"), "preserve"); r.append(t)
            h.append(r); q._p.append(h)
            q.add_run("	{{T:" + name[4:] + "}}")
        return


fill_toc()
fill_list(LOF_MARK, figs, "Hình")
fill_list(LOT_MARK, tabs, "Bảng")
doc.save(OUT)
print("saved", OUT, "figs", len(figs), "tabs", len(tabs))

import json
json.dump({"heads": heads, "figs": figs, "tabs": tabs}, open("BaoCao_AmThanh/outline.json", "w", encoding="utf-8"), ensure_ascii=False)
