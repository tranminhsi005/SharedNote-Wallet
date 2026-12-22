"""Build the 22-slide thesis defense presentation for SharedNote - Wallet.

All outputs stay strictly inside d:\\Study\\DACN\\SharedNote\\ppt\\.
Run with:
    C:\\Users\\User\\AppData\\Local\\Python\\bin\\python3.exe d:\\Study\\DACN\\SharedNote\\ppt\\build_ppt.py
"""

from __future__ import annotations

import os
import re
import zipfile
from pathlib import Path

from lxml import etree
from PIL import Image
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_CONNECTOR, MSO_SHAPE
from pptx.enum.text import MSO_ANCHOR, PP_ALIGN
from pptx.oxml.xmlchemy import OxmlElement
from pptx.util import Inches, Pt

# ---------------------------------------------------------------------------
# Paths
# ---------------------------------------------------------------------------
ROOT_DIR = Path(r"d:\Study\DACN\SharedNote")
PPT_DIR = ROOT_DIR / "ppt"
ASSETS_DIR = PPT_DIR / "assets"
DOCX_PATH = ROOT_DIR / "TranMinhSi-023101039.docx"
DINO_SPRITE_PATH = ROOT_DIR / "frontend" / "public" / "mascots" / "dino-directions.webp"
OUTPUT_PPTX = PPT_DIR / "SharedNote-Wallet_ThuyetTrinh.pptx"

# ---------------------------------------------------------------------------
# Design tokens (Minimalist Academic Light)
# ---------------------------------------------------------------------------
FONT_NAME = "Times New Roman"

SLIDE_W = Inches(13.333)
SLIDE_H = Inches(7.5)

WHITE = RGBColor(0xFF, 0xFF, 0xFF)
PANEL_BG = RGBColor(0xF4, 0xF6, 0xF8)
PANEL_ALT = RGBColor(0xEC, 0xF1, 0xF6)
BORDER = RGBColor(0xD8, 0xE0, 0xE8)
DARK_BORDER = RGBColor(0x18, 0x18, 0x1B)
TEXT = RGBColor(0x1A, 0x1A, 0x1A)
MUTED = RGBColor(0x4B, 0x55, 0x63)
NAVY = RGBColor(0x1B, 0x36, 0x5D)
NAVY_SOFT = RGBColor(0xE8, 0xEE, 0xF5)
GREEN = RGBColor(0x3F, 0x62, 0x12)
GREEN_SOFT = RGBColor(0xEE, 0xF4, 0xE4)
RED_SOFT = RGBColor(0xFA, 0xEC, 0xEC)
RED_TEXT = RGBColor(0x8B, 0x1E, 0x1E)
TRACK_BG = RGBColor(0xE5, 0xE7, 0xEB)

# Safe margins (inches)
ML = 0.65
MR = 0.65
CONTENT_W = 13.333 - ML - MR  # 12.033"

# ---------------------------------------------------------------------------
# OOXML Morph transition namespaces
# ---------------------------------------------------------------------------
P_NS = "http://schemas.openxmlformats.org/presentationml/2006/main"
MC_NS = "http://schemas.openxmlformats.org/markup-compatibility/2006"
P159_NS = "http://schemas.microsoft.com/office/powerpoint/2015/09/main"

# ---------------------------------------------------------------------------
# Automated human-writing lint lists (Wikipedia:Signs of AI writing)
# ---------------------------------------------------------------------------
FORBIDDEN_PHRASES = [
    "toàn diện",
    "đột phá",
    "tối ưu hóa",
    "nâng tầm",
    "liền mạch",
    "vượt trội",
    "hệ sinh thái",
    "mạnh mẽ",
    "đa chiều",
    "then chốt",
    "bước ngoặt",
    "minh chứng cho",
    "tương lai đầy hứa hẹn",
    "nhằm nâng cao trải nghiệm",
    "qua đó góp phần",
    "trong bối cảnh công nghệ",
    "nhìn chung",
    "tóm lại",
    "cần lưu ý rằng",
    "điều quan trọng là",
    "dưới đây là",
    "không đơn thuần là",
    "đóng vai trò như một",
    "sở hữu khả năng",
]

FORBIDDEN_REGEXES = [
    re.compile(r"không\s+chỉ\b.*\bmà\s+còn\b", re.IGNORECASE | re.DOTALL),
]

EMOJI_RE = re.compile(
    "["
    "\U0001F300-\U0001F6FF"
    "\U0001F900-\U0001F9FF"
    "\U0001FA70-\U0001FAFF"
    "\U00002600-\U000027BF"
    "]",
    flags=re.UNICODE,
)

# ---------------------------------------------------------------------------
# Asset extraction
# ---------------------------------------------------------------------------
DOCX_IMAGE_MAP = {
    "word/media/image2.png": "tgu_logo.png",
    "word/media/image3.png": "usecase_overview.png",
    "word/media/image13.png": "erd_database.png",
    "word/media/image15.png": "ui_login.png",
    "word/media/image17.png": "ui_dashboard.png",
    "word/media/image19.png": "ui_notes.png",
    "word/media/image20.png": "ui_note_detail.png",
    "word/media/image21.png": "ui_trash.png",
    "word/media/image22.png": "ui_todos_calendar.png",
    "word/media/image23.png": "ui_wallets.png",
    "word/media/image24.png": "ui_wallet_detail.png",
    "word/media/image25.png": "ui_wallet_members.png",
    "word/media/image26.png": "ui_notifications.png",
    "word/media/image27.png": "ui_search.png",
}


def extract_assets() -> dict[str, Path]:
    ASSETS_DIR.mkdir(parents=True, exist_ok=True)
    paths: dict[str, Path] = {}

    with zipfile.ZipFile(DOCX_PATH, "r") as zf:
        for member, filename in DOCX_IMAGE_MAP.items():
            out_path = ASSETS_DIR / filename
            out_path.write_bytes(zf.read(member))
            paths[filename] = out_path

    # Crop center cell (index 4: row 1, col 1) of 3x3 Dino sprite sheet
    dino_out = ASSETS_DIR / "sh_dino.png"
    with Image.open(DINO_SPRITE_PATH) as im:
        im = im.convert("RGBA")
        w, h = im.size
        cell_w, cell_h = w // 3, h // 3
        crop = im.crop((cell_w, cell_h, cell_w * 2, cell_h * 2))
        # Trim empty transparent margins so mascot looks well-centered
        bbox = crop.getbbox()
        if bbox:
            pad = 6
            left = max(0, bbox[0] - pad)
            top = max(0, bbox[1] - pad)
            right = min(crop.width, bbox[2] + pad)
            bottom = min(crop.height, bbox[3] + pad)
            crop = crop.crop((left, top, right, bottom))
        crop.save(dino_out, "PNG")
    paths["sh_dino.png"] = dino_out

    return paths


# ---------------------------------------------------------------------------
# Low-level XML / layout helpers
# ---------------------------------------------------------------------------
def set_slide_bg(slide, color: RGBColor) -> None:
    fill = slide.background.fill
    fill.solid()
    fill.fore_color.rgb = color


def add_morph_transition(slide) -> None:
    """Insert valid OOXML <mc:AlternateContent> with p159:morph (byObject) and fade fallback.

    ECMA-376 CT_Slide order: cSld -> clrMapOvr? -> transition/AlternateContent -> timing? -> extLst?
    """
    sld = slide._element
    nsmap_mc = {"mc": MC_NS, "p": P_NS, "p159": P159_NS}

    alt = etree.Element(f"{{{MC_NS}}}AlternateContent", nsmap=nsmap_mc)
    choice = etree.SubElement(alt, f"{{{MC_NS}}}Choice", Requires="p159")
    trans_c = etree.SubElement(choice, f"{{{P_NS}}}transition", spd="med", advClick="1")
    etree.SubElement(trans_c, f"{{{P159_NS}}}morph", option="byObject")

    fallback = etree.SubElement(alt, f"{{{MC_NS}}}Fallback")
    trans_f = etree.SubElement(fallback, f"{{{P_NS}}}transition", spd="med", advClick="1")
    etree.SubElement(trans_f, f"{{{P_NS}}}fade")

    # Find insert index right after cSld / clrMapOvr
    insert_idx = 0
    for idx, child in enumerate(list(sld)):
        tag = etree.QName(child).localname
        if tag in ("cSld", "clrMapOvr"):
            insert_idx = idx + 1
    sld.insert(insert_idx, alt)


def set_run(
    run,
    text: str,
    size_pt: float,
    bold: bool = False,
    italic: bool = False,
    color: RGBColor = TEXT,
) -> None:
    run.text = text
    run.font.name = FONT_NAME
    run.font.size = Pt(size_pt)
    run.font.bold = bold
    run.font.italic = italic
    run.font.color.rgb = color


def add_textbox(
    slide,
    left: float,
    top: float,
    width: float,
    height: float,
    text: str = "",
    size_pt: float = 22,
    bold: bool = False,
    italic: bool = False,
    color: RGBColor = TEXT,
    align: PP_ALIGN = PP_ALIGN.LEFT,
    valign: MSO_ANCHOR = MSO_ANCHOR.TOP,
    line_spacing: float = 1.18,
    space_after_pt: float = 0,
    margin_lr: float = 0.04,
    margin_tb: float = 0.02,
    name: str | None = None,
    role: str = "body",
):
    tb = slide.shapes.add_textbox(Inches(left), Inches(top), Inches(width), Inches(height))
    if name:
        tb.name = name
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = valign
    tf.margin_left = Inches(margin_lr)
    tf.margin_right = Inches(margin_lr)
    tf.margin_top = Inches(margin_tb)
    tf.margin_bottom = Inches(margin_tb)
    if text:
        lines = text.split("\n")
        for i, line in enumerate(lines):
            p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
            p.alignment = align
            p.line_spacing = line_spacing
            p.space_after = Pt(space_after_pt)
            r = p.add_run()
            set_run(r, line, size_pt=size_pt, bold=bold, italic=italic, color=color)
    # Tag role in alt-text desc for automated font lint
    tb._element.xpath(".//p:cNvPr")[0].set("descr", role)
    return tb


def add_bullets(
    slide,
    left: float,
    top: float,
    width: float,
    height: float,
    items: list[str],
    size_pt: float = 22,
    color: RGBColor = TEXT,
    line_spacing: float = 1.16,
    space_after_pt: float = 10,
    bullet_char: str = "•  ",
    role: str = "body",
):
    tb = slide.shapes.add_textbox(Inches(left), Inches(top), Inches(width), Inches(height))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = MSO_ANCHOR.TOP
    tf.margin_left = Inches(0.05)
    tf.margin_right = Inches(0.05)
    tf.margin_top = Inches(0.03)
    tf.margin_bottom = Inches(0.03)
    for i, item in enumerate(items):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = PP_ALIGN.LEFT
        p.line_spacing = line_spacing
        p.space_after = Pt(space_after_pt)
        rb = p.add_run()
        set_run(rb, bullet_char, size_pt=size_pt, bold=True, color=NAVY)
        rt = p.add_run()
        set_run(rt, item, size_pt=size_pt, bold=False, color=color)
    tb._element.xpath(".//p:cNvPr")[0].set("descr", role)
    return tb


def add_rect(
    slide,
    left: float,
    top: float,
    width: float,
    height: float,
    fill_color: RGBColor | None = PANEL_BG,
    border_color: RGBColor | None = BORDER,
    border_pt: float = 1.0,
    rounded: bool = False,
    name: str | None = None,
    shadow: bool = False,
):
    stype = MSO_SHAPE.ROUNDED_RECTANGLE if rounded else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(stype, Inches(left), Inches(top), Inches(width), Inches(height))
    if name:
        sh.name = name
    if rounded and len(sh.adjustments) > 0:
        sh.adjustments[0] = 0.04
    if fill_color is None:
        sh.fill.background()
    else:
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill_color
    if border_color is None or border_pt <= 0:
        sh.line.fill.background()
    else:
        sh.line.color.rgb = border_color
        sh.line.width = Pt(border_pt)
    if not shadow:
        sh.shadow.inherit = False
    return sh


def add_line(
    slide,
    x1: float,
    y1: float,
    x2: float,
    y2: float,
    color: RGBColor = NAVY,
    width_pt: float = 1.5,
    arrow_end: bool = False,
    arrow_start: bool = False,
    name: str | None = None,
):
    conn = slide.shapes.add_connector(
        MSO_CONNECTOR.STRAIGHT, Inches(x1), Inches(y1), Inches(x2), Inches(y2)
    )
    if name:
        conn.name = name
    conn.line.color.rgb = color
    conn.line.width = Pt(width_pt)
    ln = conn.line._get_or_add_ln()
    if arrow_start:
        he = OxmlElement("a:headEnd")
        he.set("type", "triangle")
        he.set("w", "med")
        he.set("len", "med")
        ln.append(he)
    if arrow_end:
        te = OxmlElement("a:tailEnd")
        te.set("type", "triangle")
        te.set("w", "med")
        te.set("len", "med")
        ln.append(te)
    return conn


def fit_box(img_path: Path, box_l: float, box_t: float, box_w: float, box_h: float):
    """Return (left, top, width, height) preserving native aspect ratio inside box."""
    with Image.open(img_path) as im:
        iw, ih = im.size
    ratio = iw / ih
    box_ratio = box_w / box_h
    if ratio > box_ratio:
        w = box_w
        h = box_w / ratio
    else:
        h = box_h
        w = box_h * ratio
    left = box_l + (box_w - w) / 2
    top = box_t + (box_h - h) / 2
    return left, top, w, h


def add_framed_image(
    slide,
    img_path: Path,
    box_l: float,
    box_t: float,
    box_w: float,
    box_h: float,
    caption: str | None = None,
    border_color: RGBColor = DARK_BORDER,
    border_pt: float = 1.0,
    pad: float = 0.04,
    frame_name: str | None = None,
    bg_color: RGBColor = WHITE,
):
    """Place an image preserving aspect ratio inside a crisp thin frame + optional 14pt caption."""
    cap_h = 0.34 if caption else 0.0
    img_box_h = box_h - cap_h
    il, it, iw, ih = fit_box(
        img_path,
        box_l + pad,
        box_t + pad,
        box_w - 2 * pad,
        img_box_h - 2 * pad,
    )
    frame = add_rect(
        slide,
        il - pad,
        it - pad,
        iw + 2 * pad,
        ih + 2 * pad,
        fill_color=bg_color,
        border_color=border_color,
        border_pt=border_pt,
        name=frame_name,
    )
    pic = slide.shapes.add_picture(str(img_path), Inches(il), Inches(it), Inches(iw), Inches(ih))
    pic.name = f"pic_{img_path.stem}"
    if caption:
        add_textbox(
            slide,
            box_l,
            it + ih + pad + 0.04,
            box_w,
            0.30,
            text=caption,
            size_pt=14,
            italic=True,
            color=MUTED,
            align=PP_ALIGN.CENTER,
            valign=MSO_ANCHOR.TOP,
            margin_lr=0.0,
            margin_tb=0.0,
            role="caption",
        )
    return frame, pic


def set_cell_borders(cell, color_hex: str = "CBD5E1", width_emu: int = 9525) -> None:
    tcPr = cell._tc.get_or_add_tcPr()
    for tag in ("a:lnL", "a:lnR", "a:lnT", "a:lnB"):
        existing = tcPr.find(f"{{{tcPr.nsmap['a']}}}{tag.split(':')[1]}")
        if existing is not None:
            tcPr.remove(existing)
        ln = OxmlElement(tag)
        ln.set("w", str(width_emu))
        ln.set("cap", "flat")
        ln.set("cmpd", "sng")
        ln.set("algn", "ctr")
        sf = OxmlElement("a:solidFill")
        srgb = OxmlElement("a:srgbClr")
        srgb.set("val", color_hex)
        sf.append(srgb)
        ln.append(sf)
        tcPr.append(ln)


def style_table(
    slide,
    left: float,
    top: float,
    width: float,
    col_widths: list[float],
    row_heights: list[float],
    headers: list[str],
    rows: list[list[str]],
    font_size_pt: float = 22,
    header_bg: RGBColor = NAVY,
    zebra_bg: RGBColor = PANEL_BG,
    col_aligns: list[PP_ALIGN] | None = None,
    bold_first_col: bool = False,
):
    n_rows = 1 + len(rows)
    n_cols = len(headers)
    total_h = sum(row_heights)
    shape = slide.shapes.add_table(n_rows, n_cols, Inches(left), Inches(top), Inches(width), Inches(total_h))
    tbl = shape.table

    # Clear default PowerPoint banding styles so our colors render cleanly
    tblPr = tbl._tbl.tblPr
    tblPr.set("firstRow", "0")
    tblPr.set("bandRow", "0")

    for c_idx, cw in enumerate(col_widths):
        tbl.columns[c_idx].width = Inches(cw)
    for r_idx, rh in enumerate(row_heights):
        tbl.rows[r_idx].height = Inches(rh)

    # Header row
    for c_idx, h_text in enumerate(headers):
        cell = tbl.cell(0, c_idx)
        cell.fill.solid()
        cell.fill.fore_color.rgb = header_bg
        cell.vertical_anchor = MSO_ANCHOR.MIDDLE
        cell.margin_left = Inches(0.10)
        cell.margin_right = Inches(0.08)
        cell.margin_top = Inches(0.05)
        cell.margin_bottom = Inches(0.05)
        set_cell_borders(cell, "1B365D", 9525)
        p = cell.text_frame.paragraphs[0]
        p.alignment = col_aligns[c_idx] if col_aligns else PP_ALIGN.LEFT
        p.line_spacing = 1.08
        r = p.add_run()
        set_run(r, h_text, size_pt=font_size_pt, bold=True, color=WHITE)

    # Data rows
    for r_i, row_data in enumerate(rows, start=1):
        bg = WHITE if r_i % 2 == 1 else zebra_bg
        for c_idx, val in enumerate(row_data):
            cell = tbl.cell(r_i, c_idx)
            cell.fill.solid()
            cell.fill.fore_color.rgb = bg
            cell.vertical_anchor = MSO_ANCHOR.MIDDLE
            cell.margin_left = Inches(0.10)
            cell.margin_right = Inches(0.08)
            cell.margin_top = Inches(0.05)
            cell.margin_bottom = Inches(0.05)
            set_cell_borders(cell, "CBD5E1", 9525)
            p = cell.text_frame.paragraphs[0]
            p.alignment = col_aligns[c_idx] if col_aligns else PP_ALIGN.LEFT
            p.line_spacing = 1.12
            r = p.add_run()
            is_bold = bold_first_col and c_idx == 0
            set_run(r, val, size_pt=font_size_pt, bold=is_bold, color=NAVY if is_bold else TEXT)

    shape._element.xpath(".//p:cNvPr")[0].set("descr", "table_body")
    return shape


def apply_chrome(
    slide,
    slide_num: int,
    total_slides: int,
    title: str,
    section_label: str,
) -> None:
    """Apply consistent minimalist layout, Morph-persistent bars, 34pt title, and 14pt footer."""
    set_slide_bg(slide, WHITE)
    add_morph_transition(slide)

    # Persistent Morph section tag (top-right, 14pt)
    add_textbox(
        slide,
        9.40,
        0.30,
        3.28,
        0.34,
        text=section_label,
        size_pt=14,
        bold=False,
        color=MUTED,
        align=PP_ALIGN.RIGHT,
        valign=MSO_ANCHOR.MIDDLE,
        margin_lr=0.0,
        margin_tb=0.0,
        name="!!section_tag",
        role="meta",
    )

    # Title (34pt Bold, Sentence case)
    add_textbox(
        slide,
        ML,
        0.42,
        10.40,
        0.70,
        text=title,
        size_pt=34,
        bold=True,
        color=NAVY,
        align=PP_ALIGN.LEFT,
        valign=MSO_ANCHOR.BOTTOM,
        margin_lr=0.0,
        margin_tb=0.0,
        name=f"title_{slide_num}",
        role="title",
    )

    # Persistent Morph accent bar under title
    add_rect(
        slide,
        ML,
        1.18,
        CONTENT_W,
        0.04,
        fill_color=NAVY,
        border_color=None,
        name="!!accent_bar",
    )

    # Short green lead accent on left of bar for subtle identity
    add_rect(
        slide,
        ML,
        1.18,
        1.15,
        0.04,
        fill_color=GREEN,
        border_color=None,
        name="!!accent_lead",
    )

    # Bottom progress track & Morph fill
    add_rect(
        slide,
        0.0,
        7.43,
        13.333,
        0.07,
        fill_color=TRACK_BG,
        border_color=None,
        name="!!progress_track",
    )
    progress_w = max(0.4, 13.333 * (slide_num - 1) / (total_slides - 1))
    add_rect(
        slide,
        0.0,
        7.43,
        progress_w,
        0.07,
        fill_color=NAVY,
        border_color=None,
        name="!!progress_fill",
    )

    # Footer text (14pt)
    add_textbox(
        slide,
        ML,
        7.03,
        7.5,
        0.32,
        text="SharedNote - Wallet  |  Trần Minh Sĩ (023101039)",
        size_pt=14,
        color=MUTED,
        align=PP_ALIGN.LEFT,
        valign=MSO_ANCHOR.MIDDLE,
        margin_lr=0.0,
        margin_tb=0.0,
        role="footer",
    )
    add_textbox(
        slide,
        11.2,
        7.03,
        1.48,
        0.32,
        text=f"{slide_num} / {total_slides}",
        size_pt=14,
        bold=True,
        color=NAVY,
        align=PP_ALIGN.RIGHT,
        valign=MSO_ANCHOR.MIDDLE,
        margin_lr=0.0,
        margin_tb=0.0,
        role="footer",
    )


def add_card(
    slide,
    left: float,
    top: float,
    width: float,
    height: float,
    heading: str | None = None,
    heading_color: RGBColor = NAVY,
    bg_color: RGBColor = PANEL_BG,
    border_color: RGBColor = BORDER,
    accent_top_color: RGBColor | None = None,
    name: str | None = None,
):
    card = add_rect(
        slide,
        left,
        top,
        width,
        height,
        fill_color=bg_color,
        border_color=border_color,
        border_pt=1.0,
        name=name,
    )
    if accent_top_color is not None:
        add_rect(
            slide,
            left,
            top,
            width,
            0.06,
            fill_color=accent_top_color,
            border_color=None,
        )
    if heading:
        add_textbox(
            slide,
            left + 0.22,
            top + 0.16,
            width - 0.44,
            0.46,
            text=heading,
            size_pt=23,
            bold=True,
            color=heading_color,
            align=PP_ALIGN.LEFT,
            valign=MSO_ANCHOR.TOP,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
    return card


# ---------------------------------------------------------------------------
# Slide builders (22 slides total)
# ---------------------------------------------------------------------------
TOTAL = 22


def build_deck(assets: dict[str, Path]) -> Presentation:
    prs = Presentation()
    prs.slide_width = SLIDE_W
    prs.slide_height = SLIDE_H
    blank = prs.slide_layouts[6]

    # -----------------------------------------------------------------------
    # SLIDE 1: Trang bìa (44pt Bold title, 16pt metadata)
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    set_slide_bg(s, WHITE)

    # Persistent Morph accent bar starts as vertical left stripe on cover
    add_rect(s, 0.0, 0.0, 0.34, 7.5, fill_color=NAVY, border_color=None, name="!!accent_bar")
    add_rect(s, 0.34, 0.0, 0.08, 7.5, fill_color=GREEN, border_color=None, name="!!accent_lead")
    add_rect(s, 0.0, 7.43, 13.333, 0.07, fill_color=TRACK_BG, border_color=None, name="!!progress_track")
    add_rect(s, 0.0, 7.43, 0.08, 0.07, fill_color=NAVY, border_color=None, name="!!progress_fill")

    # University Logo
    add_framed_image(
        s,
        assets["tgu_logo.png"],
        1.10,
        0.55,
        2.55,
        1.25,
        border_color=WHITE,
        border_pt=0,
        pad=0.0,
        bg_color=WHITE,
    )

    add_textbox(
        s,
        3.85,
        0.72,
        8.60,
        0.86,
        text="TRƯỜNG ĐẠI HỌC TIỀN GIANG\nKHOA KỸ THUẬT CÔNG NGHỆ",
        size_pt=16,
        bold=True,
        color=NAVY,
        align=PP_ALIGN.LEFT,
        valign=MSO_ANCHOR.MIDDLE,
        line_spacing=1.35,
        role="meta",
    )

    # Thin divider
    add_line(s, 1.10, 1.98, 12.40, 1.98, color=BORDER, width_pt=1.0)

    add_textbox(
        s,
        1.10,
        2.22,
        11.30,
        0.42,
        text="BÁO CÁO ĐỒ ÁN CHUYÊN NGÀNH",
        size_pt=16,
        bold=True,
        color=GREEN,
        align=PP_ALIGN.LEFT,
        valign=MSO_ANCHOR.MIDDLE,
        role="meta",
    )

    # Main Title: 44pt Bold (inside 40pt - 50pt)
    add_textbox(
        s,
        1.10,
        2.74,
        11.40,
        2.10,
        text="THIẾT KẾ VÀ XÂY DỰNG PHẦN MỀM\nQUẢN LÝ GHI CHÚ VÀ VÍ CÁ NHÂN",
        size_pt=44,
        bold=True,
        color=NAVY,
        align=PP_ALIGN.LEFT,
        valign=MSO_ANCHOR.TOP,
        line_spacing=1.22,
        role="cover_title",
    )

    # Product subtitle (24pt)
    add_textbox(
        s,
        1.10,
        4.75,
        10.50,
        0.55,
        text="Ứng dụng web: SharedNote - Wallet",
        size_pt=24,
        bold=False,
        color=TEXT,
        align=PP_ALIGN.LEFT,
        valign=MSO_ANCHOR.MIDDLE,
        role="body",
    )

    # Metadata panel (16pt)
    add_rect(s, 1.10, 5.56, 11.30, 1.38, fill_color=PANEL_BG, border_color=BORDER, border_pt=1.0)
    add_textbox(
        s,
        1.42,
        5.74,
        5.30,
        1.00,
        text="Giảng viên hướng dẫn:\nThS. Nguyễn Minh Khoa",
        size_pt=16,
        color=TEXT,
        line_spacing=1.40,
        role="meta",
    )
    add_textbox(
        s,
        6.90,
        5.74,
        5.20,
        1.00,
        text="Sinh viên thực hiện: 023101039 - Trần Minh Sĩ\nLớp: ĐH CNTT 23A\nĐồng Tháp, tháng 12 năm 2026",
        size_pt=16,
        color=TEXT,
        line_spacing=1.35,
        role="meta",
    )
    add_textbox(
        s,
        12.40,
        0.02,
        0.2,
        0.2,
        text="",
        size_pt=14,
        name="!!section_tag",
        role="meta",
    )

    # -----------------------------------------------------------------------
    # SLIDE 2: Nội dung trình bày
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 2, TOTAL, "Nội dung trình bày", "Tổng quan")

    agenda = [
        ("01", "Đặt vấn đề và mục tiêu", "Lý do chọn đề tài, phạm vi thực hiện và giới hạn"),
        ("02", "Phân tích và thiết kế hệ thống", "Tác nhân, 49 Use Case, phân quyền và cơ sở dữ liệu"),
        ("03", "Kiến trúc và công nghệ", "Clean Architecture, .NET 9, React 18 và PostgreSQL"),
        ("04", "Chức năng chính và trợ lý AI SH", "Ghi chú, Todo, ví, báo cáo tổng quan và kiểm soát AI"),
        ("05", "Kiểm thử, triển khai và kết luận", "118 Unit Test, mô hình Docker, hạn chế và hướng mở rộng"),
    ]
    y = 1.62
    for num, heading, desc in agenda:
        add_rect(s, ML, y, CONTENT_W, 0.88, fill_color=PANEL_BG, border_color=BORDER, border_pt=1.0)
        add_rect(s, ML, y, 1.05, 0.88, fill_color=NAVY, border_color=None)
        add_textbox(
            s,
            ML,
            y,
            1.05,
            0.88,
            text=num,
            size_pt=24,
            bold=True,
            color=WHITE,
            align=PP_ALIGN.CENTER,
            valign=MSO_ANCHOR.MIDDLE,
            role="body",
        )
        add_textbox(
            s,
            ML + 1.32,
            y + 0.06,
            10.40,
            0.42,
            text=heading,
            size_pt=24,
            bold=True,
            color=NAVY,
            valign=MSO_ANCHOR.MIDDLE,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        add_textbox(
            s,
            ML + 1.32,
            y + 0.44,
            10.40,
            0.38,
            text=desc,
            size_pt=22,
            color=TEXT,
            valign=MSO_ANCHOR.MIDDLE,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        y += 1.04

    # -----------------------------------------------------------------------
    # SLIDE 3: Lý do chọn đề tài và bài toán thực tế
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 3, TOTAL, "Lý do chọn đề tài và bài toán thực tế", "1. Đặt vấn đề và mục tiêu")

    add_card(
        s,
        ML,
        1.56,
        5.80,
        4.60,
        heading="Thực trạng khi dùng riêng lẻ",
        heading_color=RED_TEXT,
        bg_color=RED_SOFT,
        border_color=RGBColor(0xE5, 0xC4, 0xC4),
        accent_top_color=RED_TEXT,
    )
    add_bullets(
        s,
        ML + 0.22,
        2.20,
        5.36,
        3.80,
        [
            "Ghi chú, việc cần làm và thu chi nằm ở nhiều ứng dụng khác nhau.",
            "Khó tra cứu chéo và theo dõi hạn khi làm việc nhóm.",
            "Chia sẻ tài liệu, quỹ chung dễ rối khi thiếu phân quyền rõ.",
            "Nhập liệu thủ công tốn nhiều thao tác lặp lại.",
        ],
        size_pt=22,
        line_spacing=1.10,
        space_after_pt=10,
    )

    # Arrow between columns
    add_line(s, 6.53, 3.86, 6.80, 3.86, color=NAVY, width_pt=2.5, arrow_end=True)

    add_card(
        s,
        6.88,
        1.56,
        5.80,
        4.60,
        heading="SharedNote - Wallet",
        heading_color=GREEN,
        bg_color=GREEN_SOFT,
        border_color=RGBColor(0xC5, 0xD6, 0xAE),
        accent_top_color=GREEN,
    )
    add_bullets(
        s,
        7.10,
        2.20,
        5.36,
        3.80,
        [
            "Gộp ghi chú, Todo và ví thu chi trong một web duy nhất.",
            "Chia sẻ ghi chú và ví theo vai trò từng thành viên.",
            "Tự động nhắc hạn email và tìm kiếm toàn bộ dữ liệu.",
            "Trợ lý AI SH hỗ trợ tra cứu, điều hướng và điền nháp.",
        ],
        size_pt=22,
        line_spacing=1.10,
        space_after_pt=10,
    )

    add_textbox(
        s,
        ML,
        6.36,
        CONTENT_W,
        0.44,
        text="Đối tượng: học sinh, sinh viên, người đi làm và nhóm dùng chung tài liệu hoặc quỹ.",
        size_pt=22,
        italic=False,
        color=MUTED,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        role="body",
    )

    # -----------------------------------------------------------------------
    # SLIDE 4: Mục tiêu và phạm vi hệ thống
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 4, TOTAL, "Mục tiêu và phạm vi hệ thống", "1. Đặt vấn đề và mục tiêu")

    add_card(
        s,
        ML,
        1.52,
        6.78,
        5.22,
        heading="Phạm vi chức năng đã xây dựng",
        heading_color=NAVY,
        bg_color=PANEL_BG,
        accent_top_color=NAVY,
    )
    add_bullets(
        s,
        ML + 0.22,
        2.14,
        6.34,
        4.45,
        [
            "Tài khoản: đăng ký, JWT, OTP email, quên mật khẩu.",
            "Ghi chú: tạo, sửa, ghim, đặt hạn, xóa mềm, chia sẻ.",
            "Todo: ưu tiên, trạng thái, lịch tháng, nhắc email.",
            "Ví: cá nhân, dùng chung, chuyển tiền, xuất CSV.",
            "Báo cáo tổng quan, thông báo và tìm kiếm toàn cục.",
            "Trợ lý AI SH: chat, giọng nói, tra cứu, điền nháp.",
        ],
        size_pt=22,
        line_spacing=1.08,
        space_after_pt=9,
    )

    add_card(
        s,
        7.72,
        1.52,
        4.96,
        5.22,
        heading="Giới hạn phiên bản hiện tại",
        heading_color=NAVY,
        bg_color=WHITE,
        border_color=NAVY,
        accent_top_color=GREEN,
    )
    add_bullets(
        s,
        7.94,
        2.14,
        4.52,
        4.45,
        [
            "Chưa kết nối ngân hàng tự động.",
            "Chưa hỗ trợ thanh toán trực tuyến.",
            "AI không tự xóa hoặc ghi đè dữ liệu.",
            "AI chỉ tích hoàn thành Todo theo quyền.",
            "Dữ liệu tạo/sửa đều chờ người dùng xác nhận lưu.",
        ],
        size_pt=22,
        line_spacing=1.08,
        space_after_pt=11,
    )

    # -----------------------------------------------------------------------
    # SLIDE 5: Tác nhân và biểu đồ Use Case tổng quát
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 5, TOTAL, "Tác nhân và biểu đồ Use Case tổng quát", "2. Phân tích và thiết kế")

    add_card(s, ML, 1.50, 4.65, 5.28, heading="7 tác nhân và 49 Use Case", accent_top_color=NAVY)
    add_bullets(
        s,
        ML + 0.20,
        2.14,
        4.25,
        4.45,
        [
            "ACT01: Khách truy cập",
            "ACT02: Người dùng",
            "ACT03: Chủ sở hữu tài nguyên",
            "ACT04: Thành viên chia sẻ",
            "ACT05: Dịch vụ email Brevo",
            "ACT06: Tác vụ nền nhắc hạn",
            "ACT07: Google Gemini API",
        ],
        size_pt=22,
        line_spacing=1.10,
        space_after_pt=13,
    )

    add_framed_image(
        s,
        assets["usecase_overview.png"],
        5.55,
        1.48,
        7.13,
        5.30,
        caption="Hình 1. Biểu đồ Use Case tổng quát (nguồn: báo cáo đồ án)",
        border_color=BORDER,
        border_pt=1.0,
        frame_name="!!visual_frame",
    )

    # -----------------------------------------------------------------------
    # SLIDE 6: Cơ chế phân quyền truy cập
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 6, TOTAL, "Cơ chế phân quyền truy cập", "2. Phân tích và thiết kế")

    add_textbox(
        s,
        ML,
        1.48,
        6.00,
        0.46,
        text="Ghi chú (NotePermission)",
        size_pt=23,
        bold=True,
        color=NAVY,
        role="body",
    )
    style_table(
        s,
        left=ML,
        top=2.02,
        width=6.00,
        col_widths=[1.85, 4.15],
        row_heights=[0.62, 0.84, 0.84, 0.84, 0.84],
        headers=["Vai trò", "Quyền thao tác"],
        rows=[
            ["Owner", "Quản lý toàn bộ, xóa mềm, chia sẻ và thu hồi quyền."],
            ["Editor", "Xem, chỉnh sửa nội dung, ghim và bình luận."],
            ["Commenter", "Xem nội dung và thêm bình luận trao đổi."],
            ["Viewer", "Chỉ xem nội dung ghi chú."],
        ],
        font_size_pt=22,
        bold_first_col=True,
    )

    add_textbox(
        s,
        6.98,
        1.48,
        5.70,
        0.46,
        text="Ví cá nhân / chia sẻ (WalletMemberRole)",
        size_pt=23,
        bold=True,
        color=NAVY,
        role="body",
    )
    style_table(
        s,
        left=6.98,
        top=2.02,
        width=5.70,
        col_widths=[1.70, 4.00],
        row_heights=[0.62, 1.12, 1.12, 1.12],
        headers=["Vai trò", "Quyền thao tác"],
        rows=[
            ["Owner", "Quản lý thông tin ví, thành viên và xóa ví."],
            ["Editor", "Xem và thêm, sửa giao dịch được phép trong ví."],
            ["Viewer", "Chỉ xem số dư và lịch sử giao dịch."],
        ],
        font_size_pt=22,
        bold_first_col=True,
    )

    add_rect(s, ML, 6.20, CONTENT_W, 0.64, fill_color=NAVY_SOFT, border_color=BORDER, border_pt=1.0)
    add_textbox(
        s,
        ML + 0.16,
        6.20,
        CONTENT_W - 0.32,
        0.64,
        text="Backend kiểm tra quyền qua NoteAccessService và WalletAccessService.",
        size_pt=22,
        bold=False,
        color=NAVY,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        role="body",
    )

    # -----------------------------------------------------------------------
    # SLIDE 7: Kiến trúc hệ thống và Clean Architecture
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 7, TOTAL, "Kiến trúc hệ thống và Clean Architecture", "3. Kiến trúc và công nghệ")

    # Left: React SPA box
    add_rect(s, ML, 2.15, 2.38, 3.00, fill_color=GREEN_SOFT, border_color=GREEN, border_pt=1.5, rounded=True)
    add_textbox(
        s,
        ML + 0.10,
        2.26,
        2.18,
        2.78,
        text="Frontend SPA\n\nReact 18, TS\nVite\n\nHTTPS\nREST API",
        size_pt=22,
        color=TEXT,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        line_spacing=1.08,
        role="body",
    )
    add_line(s, 3.05, 3.65, 3.44, 3.65, color=NAVY, width_pt=2.2, arrow_start=True, arrow_end=True)

    # Center: 4 Clean Architecture layers stacked
    add_rect(s, 3.48, 1.50, 5.56, 4.92, fill_color=PANEL_BG, border_color=NAVY, border_pt=1.5, name="!!visual_frame")
    add_textbox(
        s,
        3.48,
        1.58,
        5.56,
        0.42,
        text="Backend (.NET 9 - Clean Architecture)",
        size_pt=22,
        bold=True,
        color=NAVY,
        align=PP_ALIGN.CENTER,
        role="body",
    )
    layers = [
        ("SharedNote.API", "16 Controllers, Middleware, JWT"),
        ("SharedNote.Infrastructure", "EF Core, Repos, Gemini, Brevo"),
        ("SharedNote.Application", "DTO, Services, Validators"),
        ("SharedNote.Domain", "16 Entities, Enums, Exceptions"),
    ]
    ly = 2.10
    for idx, (lname, ldesc) in enumerate(layers):
        fill_c = NAVY if idx == 3 else (PANEL_ALT if idx % 2 == 0 else WHITE)
        text_c = WHITE if idx == 3 else NAVY
        sub_c = WHITE if idx == 3 else TEXT
        add_rect(s, 3.70, ly, 5.12, 0.88, fill_color=fill_c, border_color=NAVY, border_pt=1.0)
        add_textbox(
            s,
            3.78,
            ly + 0.04,
            4.96,
            0.39,
            text=lname,
            size_pt=22,
            bold=True,
            color=text_c,
            align=PP_ALIGN.CENTER,
            valign=MSO_ANCHOR.MIDDLE,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        add_textbox(
            s,
            3.78,
            ly + 0.43,
            4.96,
            0.39,
            text=ldesc,
            size_pt=22,
            color=sub_c,
            align=PP_ALIGN.CENTER,
            valign=MSO_ANCHOR.MIDDLE,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        if idx < 3:
            add_line(s, 6.26, ly + 0.89, 6.26, ly + 1.07, color=NAVY, width_pt=1.8, arrow_end=True)
        ly += 1.08

    # Right: External services
    ext_boxes = [
        ("PostgreSQL", "16 bảng, 8 migrations"),
        ("Brevo REST API", "OTP và email nhắc hạn"),
        ("Google Gemini API", "Gemini 2.5 Flash (SH)"),
    ]
    ey = 1.68
    for etitle, edesc in ext_boxes:
        add_line(s, 9.06, ey + 0.66, 9.44, ey + 0.66, color=NAVY, width_pt=2.0, arrow_end=True)
        add_rect(s, 9.48, ey, 3.20, 1.32, fill_color=WHITE, border_color=BORDER, border_pt=1.2)
        add_rect(s, 9.48, ey, 0.08, 1.32, fill_color=GREEN, border_color=None)
        add_textbox(
            s,
            9.66,
            ey + 0.14,
            2.92,
            0.42,
            text=etitle,
            size_pt=22,
            bold=True,
            color=NAVY,
            valign=MSO_ANCHOR.MIDDLE,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        add_textbox(
            s,
            9.66,
            ey + 0.56,
            2.92,
            0.62,
            text=edesc,
            size_pt=22,
            color=TEXT,
            valign=MSO_ANCHOR.MIDDLE,
            line_spacing=1.08,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        ey += 1.64

    add_textbox(
        s,
        ML,
        6.54,
        CONTENT_W,
        0.40,
        text="Phụ thuộc một chiều vào tầng Domain, không có vòng lặp giữa các project.",
        size_pt=22,
        color=MUTED,
        align=PP_ALIGN.CENTER,
        role="body",
    )

    # -----------------------------------------------------------------------
    # SLIDE 8: Công nghệ phát triển và hạ tầng
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 8, TOTAL, "Công nghệ phát triển và hạ tầng", "3. Kiến trúc và công nghệ")

    style_table(
        s,
        left=ML,
        top=1.58,
        width=CONTENT_W,
        col_widths=[2.65, 4.70, 4.68],
        row_heights=[0.64, 1.48, 1.48, 1.48],
        headers=["Thành phần", "Công nghệ chính", "Vai trò trong hệ thống"],
        rows=[
            [
                "Backend",
                "C#, .NET 9, ASP.NET Core Web API, EF Core 9, Npgsql, FluentValidation",
                "Xây dựng REST API, xác thực JWT, kiểm tra dữ liệu (HTTP 422) và xử lý nghiệp vụ.",
            ],
            [
                "Frontend",
                "React 18, TypeScript, Vite, React Router 7, TanStack Query, Axios",
                "Xây dựng SPA, đồng bộ dữ liệu, tự làm mới token và hiệu ứng với Framer Motion.",
            ],
            [
                "Dữ liệu và hạ tầng",
                "PostgreSQL, Brevo, Gemini 2.5 Flash, Web Speech API, Docker, Render, Cloudflare Pages",
                "Lưu trữ dữ liệu, gửi email, xử lý AI và giọng nói, đóng gói và vận hành độc lập.",
            ],
        ],
        font_size_pt=22,
        bold_first_col=True,
    )

    # -----------------------------------------------------------------------
    # SLIDE 9: Thiết kế cơ sở dữ liệu quan hệ
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 9, TOTAL, "Thiết kế cơ sở dữ liệu quan hệ", "2. Phân tích và thiết kế")

    add_card(s, ML, 1.50, 5.56, 5.32, heading="16 bảng PostgreSQL theo 4 cụm", accent_top_color=NAVY)
    add_bullets(
        s,
        ML + 0.22,
        2.06,
        5.12,
        3.10,
        [
            "Tài khoản (2): users, refresh_tokens.",
            "Ghi chú & Todo (7): notes, shares, tags, versions, comments, todos, note_tags.",
            "Ví (5): wallets, members, transactions, transfers, audit_logs.",
            "Hệ thống (2): notifications, audit_logs.",
        ],
        size_pt=22,
        line_spacing=1.06,
        space_after_pt=7,
    )
    add_rect(s, ML + 0.22, 5.34, 5.12, 1.24, fill_color=WHITE, border_color=BORDER, border_pt=1.0)
    add_textbox(
        s,
        ML + 0.34,
        5.42,
        4.88,
        1.08,
        text="Khóa chính UUID, giờ UTC.\nXóa mềm bằng cột DeletedAt.\nWallet.Version chống lệch số dư.",
        size_pt=22,
        color=NAVY,
        line_spacing=1.12,
        valign=MSO_ANCHOR.MIDDLE,
        role="body",
    )

    add_framed_image(
        s,
        assets["erd_database.png"],
        6.45,
        1.48,
        6.23,
        5.34,
        caption="Hình 2. Lược đồ cơ sở dữ liệu quan hệ (16 bảng)",
        border_color=BORDER,
        border_pt=1.0,
        frame_name="!!visual_frame",
    )

    # -----------------------------------------------------------------------
    # SLIDE 10: Xác thực, bảo mật và quản lý phiên
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 10, TOTAL, "Xác thực, bảo mật và quản lý phiên", "4. Chức năng chính và AI SH")

    add_bullets(
        s,
        ML,
        1.56,
        5.25,
        5.05,
        [
            "Mật khẩu được băm trước khi lưu vào users.",
            "JWT Access Token 15 phút; Refresh Token 7 ngày, lưu dạng băm và xoay vòng.",
            "Xác thực email và quên mật khẩu bằng OTP qua Brevo (10 phút).",
            "Axios dùng single-flight refresh tránh gửi trùng khi hết hạn token.",
            "Khóa Gemini, JWT và email giữ ở biến môi trường Backend.",
        ],
        size_pt=22,
        line_spacing=1.10,
        space_after_pt=12,
    )

    add_framed_image(
        s,
        assets["ui_login.png"],
        6.12,
        1.78,
        6.56,
        4.55,
        caption="Hình 3. Giao diện đăng nhập hệ thống",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )

    # -----------------------------------------------------------------------
    # SLIDE 11: Giao diện trang tổng quan (Dashboard)
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 11, TOTAL, "Giao diện trang tổng quan (Dashboard)", "4. Chức năng chính và AI SH")

    add_framed_image(
        s,
        assets["ui_dashboard.png"],
        ML,
        1.40,
        12.03,
        3.86,
        caption="Hình 4. Trang tổng quan của SharedNote - Wallet (/dashboard)",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )

    # 3 crisp horizontal takeaway cards below
    dash_cards = [
        ("Chỉ số tài chính nhanh", "Tổng số dư, thu và chi\ncủa tháng hiện tại."),
        ("Ghi chú gần đây", "Mở thẳng chi tiết ghi chú\nchỉ với một lần bấm."),
        ("Giao dịch gần nhất", "Liên kết trực tiếp tới\nđúng ví và giao dịch."),
    ]
    cw = 3.82
    gap = 0.285
    for idx, (ctitle, cbody) in enumerate(dash_cards):
        lx = ML + idx * (cw + gap)
        add_rect(s, lx, 5.42, cw, 1.42, fill_color=PANEL_BG, border_color=BORDER, border_pt=1.0)
        add_rect(s, lx, 5.42, cw, 0.05, fill_color=NAVY if idx != 1 else GREEN, border_color=None)
        add_textbox(
            s,
            lx + 0.16,
            5.54,
            cw - 0.32,
            0.38,
            text=ctitle,
            size_pt=22,
            bold=True,
            color=NAVY,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        add_textbox(
            s,
            lx + 0.16,
            5.94,
            cw - 0.32,
            0.78,
            text=cbody,
            size_pt=22,
            color=TEXT,
            line_spacing=1.08,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )

    # -----------------------------------------------------------------------
    # SLIDE 12: Quản lý ghi chú, thời hạn và thùng rác
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 12, TOTAL, "Quản lý ghi chú, thời hạn và thùng rác", "4. Chức năng chính và AI SH")

    add_textbox(
        s,
        ML,
        1.42,
        CONTENT_W,
        0.92,
        text="Người dùng tạo, chỉnh sửa, ghim, đặt hạn (ExpiresAt), tìm kiếm và lọc ghi chú đang hoạt động hoặc hết hạn. Khi xóa, ghi chú chuyển vào thùng rác (xóa mềm bằng DeletedAt) để khôi phục hoặc xóa vĩnh viễn.",
        size_pt=22,
        color=TEXT,
        line_spacing=1.18,
        role="body",
    )

    add_framed_image(
        s,
        assets["ui_notes.png"],
        ML,
        2.56,
        5.84,
        4.10,
        caption="Hình 5. Danh sách ghi chú",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )
    add_framed_image(
        s,
        assets["ui_trash.png"],
        6.84,
        2.56,
        5.84,
        4.10,
        caption="Hình 6. Thùng rác và khôi phục ghi chú",
        border_color=DARK_BORDER,
        border_pt=1.2,
    )

    # -----------------------------------------------------------------------
    # SLIDE 13: Chia sẻ ghi chú và cộng tác bình luận
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 13, TOTAL, "Chia sẻ ghi chú và cộng tác bình luận", "4. Chức năng chính và AI SH")

    add_bullets(
        s,
        ML,
        1.68,
        4.55,
        4.95,
        [
            "Chủ sở hữu chia sẻ ghi chú bằng username hoặc email.",
            "Cấp 3 mức quyền cộng tác: Editor, Commenter và Viewer.",
            "Hỗ trợ đổi quyền hoặc thu hồi quyền ngay khi cần.",
            "Bình luận trao đổi trực tiếp dưới mỗi ghi chú.",
            "Thành viên có thể ẩn ghi chú được chia sẻ mà không xóa bản gốc.",
        ],
        size_pt=22,
        space_after_pt=14,
    )

    add_framed_image(
        s,
        assets["ui_note_detail.png"],
        5.42,
        1.62,
        7.26,
        4.90,
        caption="Hình 7. Chi tiết ghi chú, công việc và bình luận",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )

    # -----------------------------------------------------------------------
    # SLIDE 14: Quản lý công việc (Todo), lịch và email nhắc hạn
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 14, TOTAL, "Quản lý công việc (Todo), lịch và email nhắc hạn", "4. Chức năng chính và AI SH")

    add_bullets(
        s,
        ML,
        1.66,
        4.60,
        5.00,
        [
            "Mỗi Todo gắn với một ghi chú và có 4 mức ưu tiên: Low, Medium, High, Urgent.",
            "Hệ thống chặn thời hạn Todo vượt quá hạn của ghi chú gốc.",
            "Hỗ trợ tìm kiếm, lọc quá hạn, sắp xếp và xem trên lịch tháng.",
            "TodoReminderHostedService quét mỗi phút và gửi email Brevo trước hạn 10 phút theo giờ Việt Nam.",
        ],
        size_pt=22,
        space_after_pt=14,
    )

    add_framed_image(
        s,
        assets["ui_todos_calendar.png"],
        5.45,
        1.62,
        7.23,
        4.90,
        caption="Hình 8. Giao diện lịch công việc (/todos)",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )

    # -----------------------------------------------------------------------
    # SLIDE 15: Quản lý ví cá nhân, ví chung và thành viên
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 15, TOTAL, "Quản lý ví cá nhân, ví chung và thành viên", "4. Chức năng chính và AI SH")

    add_textbox(
        s,
        ML,
        1.42,
        CONTENT_W,
        0.92,
        text="Người dùng quản lý song song nhiều ví, đặt số dư ban đầu và tùy chọn cho phép hoặc chặn số dư âm. Ví chia sẻ hỗ trợ mời thành viên, đổi vai trò (Owner, Editor, Viewer) và lưu nhật ký thay đổi trong wallet_audit_logs.",
        size_pt=22,
        color=TEXT,
        line_spacing=1.18,
        role="body",
    )

    add_framed_image(
        s,
        assets["ui_wallets.png"],
        ML,
        2.56,
        5.84,
        4.10,
        caption="Hình 9. Danh sách ví cá nhân và ví chia sẻ",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )
    add_framed_image(
        s,
        assets["ui_wallet_members.png"],
        6.84,
        2.56,
        5.84,
        4.10,
        caption="Hình 10. Quản lý thành viên và phân quyền ví",
        border_color=DARK_BORDER,
        border_pt=1.2,
    )

    # -----------------------------------------------------------------------
    # SLIDE 16: Quản lý giao dịch thu chi và chuyển tiền nội bộ
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 16, TOTAL, "Quản lý giao dịch thu chi và chuyển tiền nội bộ", "4. Chức năng chính và AI SH")

    add_bullets(
        s,
        ML,
        1.66,
        4.60,
        5.00,
        [
            "Ghi nhận khoản Thu (Income) và Chi (Expense) gắn người tạo.",
            "Tự tính lại số dư khi thêm, sửa hoặc xóa giao dịch.",
            "Lọc lịch sử theo thời gian, loại giao dịch và xuất tệp CSV.",
            "Chuyển tiền giữa hai ví qua wallet_transfers trong cùng giao dịch Unit of Work, dùng Wallet.Version chống xung đột.",
        ],
        size_pt=22,
        space_after_pt=14,
    )

    add_framed_image(
        s,
        assets["ui_wallet_detail.png"],
        5.45,
        1.62,
        7.23,
        4.90,
        caption="Hình 11. Chi tiết ví và lịch sử giao dịch",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )

    # -----------------------------------------------------------------------
    # SLIDE 17: Báo cáo tổng quan và xuất dữ liệu (SVG charts, client export)
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 17, TOTAL, "Báo cáo tổng quan và xuất dữ liệu", "4. Chức năng chính và AI SH")

    add_textbox(
        s,
        ML,
        1.42,
        CONTENT_W,
        0.52,
        text="Mục mở rộng mới tại /dashboard?tab=reports (API GET /api/reports/overview)",
        size_pt=22,
        bold=True,
        color=GREEN,
        role="body",
    )

    # 2x2 clean grid for the 4 report tabs
    report_tabs = [
        ("Tab Giao dịch", "Tổng hợp khoản thu, chi và chênh lệch theo từng mốc thời gian."),
        ("Tab Ví", "So sánh số dư, mức biến động và tỷ trọng giữa các ví được phép xem."),
        ("Tab Công việc (Todo)", "Thống kê số việc hoàn thành, chưa xong, quá hạn và theo mức ưu tiên."),
        ("Tab Ghi chú", "Theo dõi số ghi chú đang hoạt động, đã ghim, hết hạn hoặc trong thùng rác."),
    ]
    tw = 5.82
    th = 1.56
    coords = [
        (ML, 1.98),
        (ML + tw + 0.39, 1.98),
        (ML, 1.98 + th + 0.22),
        (ML + tw + 0.39, 1.98 + th + 0.22),
    ]
    for (tx, ty), (heading, desc) in zip(coords, report_tabs):
        add_card(
            s,
            tx,
            ty,
            tw,
            th,
            heading=heading,
            heading_color=NAVY,
            bg_color=PANEL_BG,
            accent_top_color=NAVY,
        )
        add_textbox(
            s,
            tx + 0.22,
            ty + 0.60,
            tw - 0.44,
            0.84,
            text=desc,
            size_pt=22,
            color=TEXT,
            line_spacing=1.12,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )

    # Bottom technical strip
    add_rect(s, ML, 5.62, CONTENT_W, 1.16, fill_color=NAVY_SOFT, border_color=NAVY, border_pt=1.0, name="!!visual_frame")
    add_textbox(
        s,
        ML + 0.24,
        5.70,
        CONTENT_W - 0.48,
        1.00,
        text="Lọc tuần, tháng, năm, tùy chọn (múi giờ tzOffsetMinutes) và theo từng ví.\nBiểu đồ cột/tròn vẽ bằng SVG thuần (ReportCharts.tsx), xuất CSV và PNG trên trình duyệt.",
        size_pt=22,
        color=NAVY,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        line_spacing=1.18,
        role="body",
    )

    # -----------------------------------------------------------------------
    # SLIDE 18: Trung tâm thông báo và tìm kiếm toàn cục
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 18, TOTAL, "Trung tâm thông báo và tìm kiếm toàn cục", "4. Chức năng chính và AI SH")

    add_textbox(
        s,
        ML,
        1.42,
        CONTENT_W,
        0.92,
        text="Hệ thống lưu 8 loại thông báo nghiệp vụ (chia sẻ, đổi/thu hồi quyền, bình luận, hạn Todo, cảnh báo ngân sách) và cho phép đánh dấu đã đọc. API /api/search tìm đồng thời trên ghi chú, Todo, ví, giao dịch và thông báo.",
        size_pt=22,
        color=TEXT,
        line_spacing=1.18,
        role="body",
    )

    add_framed_image(
        s,
        assets["ui_notifications.png"],
        ML,
        2.56,
        5.84,
        4.10,
        caption="Hình 12. Trung tâm thông báo (/notifications)",
        border_color=DARK_BORDER,
        border_pt=1.2,
        frame_name="!!visual_frame",
    )
    add_framed_image(
        s,
        assets["ui_search.png"],
        6.84,
        2.56,
        5.84,
        4.10,
        caption="Hình 13. Tìm kiếm toàn cục",
        border_color=DARK_BORDER,
        border_pt=1.2,
    )

    # -----------------------------------------------------------------------
    # SLIDE 19: Trợ lý AI SH: tương tác văn bản và giọng nói
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 19, TOTAL, "Trợ lý AI SH: tương tác văn bản và giọng nói", "4. Chức năng chính và AI SH")

    # Left mascot card
    add_rect(s, ML, 1.54, 3.28, 5.14, fill_color=PANEL_BG, border_color=BORDER, border_pt=1.0, name="!!visual_frame")
    add_framed_image(
        s,
        assets["sh_dino.png"],
        ML + 0.34,
        1.88,
        2.60,
        2.85,
        caption="Linh vật Dino của trợ lý SH",
        border_color=PANEL_BG,
        border_pt=0,
        bg_color=PANEL_BG,
    )
    add_textbox(
        s,
        ML + 0.16,
        5.04,
        2.96,
        1.42,
        text="Kéo thả tự do\ntrên giao diện,\ngửi kèm ngữ cảnh\ntrang đang mở.",
        size_pt=22,
        color=TEXT,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        line_spacing=1.10,
        role="body",
    )

    # Right 4-step vertical flow
    steps = [
        ("1. Nhập yêu cầu", "Chat hoặc giọng nói (Web Speech API) kèm pageContext."),
        ("2. Xử lý Gemini 2.5 Flash", "Gửi ngữ cảnh trang cùng danh sách công cụ hợp lệ."),
        ("3. Function Calling (18 công cụ)", "16 công cụ đọc DB, 1 tích Todo, 1 điền nháp UI."),
        ("4. Phản hồi và rà soát", "Điều hướng whitelist, hiện VoiceEvidenceBanner để tự lưu."),
    ]
    sy = 1.54
    for idx, (stitle, sdesc) in enumerate(steps):
        add_rect(s, 4.24, sy, 8.44, 1.08, fill_color=WHITE, border_color=NAVY, border_pt=1.2)
        add_rect(s, 4.24, sy, 0.10, 1.08, fill_color=GREEN if idx == 2 else NAVY, border_color=None)
        add_textbox(
            s,
            4.52,
            sy + 0.12,
            7.98,
            0.40,
            text=stitle,
            size_pt=22,
            bold=True,
            color=NAVY,
            valign=MSO_ANCHOR.MIDDLE,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        add_textbox(
            s,
            4.52,
            sy + 0.54,
            7.98,
            0.42,
            text=sdesc,
            size_pt=22,
            color=TEXT,
            valign=MSO_ANCHOR.MIDDLE,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )
        if idx < 3:
            add_line(s, 8.46, sy + 1.09, 8.46, sy + 1.33, color=NAVY, width_pt=2.0, arrow_end=True)
        sy += 1.35

    # -----------------------------------------------------------------------
    # SLIDE 20: Kiểm soát an toàn AI và cơ chế dự phòng
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 20, TOTAL, "Kiểm soát an toàn AI và cơ chế dự phòng", "4. Chức năng chính và AI SH")

    guards = [
        (
            "1. Bộ lọc chặn trước (guard)",
            "Từ chối ngay câu hỏi đòi xem dữ liệu người khác, PasswordHash, SQL thô, lệnh xóa và chủ đề ngoài SharedNote.",
            NAVY,
        ),
        (
            "2. Cô lập theo người dùng",
            "Mọi truy vấn công cụ đều lọc theo currentUserId lấy từ JWT; API Key Gemini giữ kín ở Backend.",
            GREEN,
        ),
        (
            "3. Không đoán ngầm và không lộ mã",
            "Trường người dùng chưa nói (ví dụ Thu/Chi) được giữ trống; tự lọc UUID và đường dẫn nội bộ khỏi câu trả lời.",
            NAVY,
        ),
        (
            "4. Dự phòng khi mất Gemini",
            "RunOfflineFallbackAsync và VoiceDraftFallbackParser vẫn tra cứu tiếng Việt và điền bản nháp cơ bản.",
            GREEN,
        ),
    ]
    gw = 5.82
    gh = 2.15
    gcoords = [
        (ML, 1.62),
        (ML + gw + 0.39, 1.62),
        (ML, 1.62 + gh + 0.34),
        (ML + gw + 0.39, 1.62 + gh + 0.34),
    ]
    for (gx, gy), (gtitle, gdesc, accent) in zip(gcoords, guards):
        add_card(
            s,
            gx,
            gy,
            gw,
            gh,
            heading=gtitle,
            heading_color=NAVY,
            bg_color=PANEL_BG,
            accent_top_color=accent,
        )
        add_textbox(
            s,
            gx + 0.22,
            gy + 0.68,
            gw - 0.44,
            1.30,
            text=gdesc,
            size_pt=22,
            color=TEXT,
            line_spacing=1.18,
            margin_lr=0.0,
            margin_tb=0.0,
            role="body",
        )

    add_textbox(
        s,
        ML,
        6.40,
        CONTENT_W,
        0.44,
        text="Nguyên tắc: AI chỉ đề xuất công cụ, Backend kiểm tra quyền và thực thi.",
        size_pt=22,
        bold=True,
        color=NAVY,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        role="body",
    )

    # -----------------------------------------------------------------------
    # SLIDE 21: Kiểm thử và mô hình triển khai
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 21, TOTAL, "Kiểm thử và mô hình triển khai", "5. Kiểm thử và kết luận")

    # Top testing banner with 3 clear metrics
    metrics = [
        ("118 / 118", "Unit Test đạt (xUnit)"),
        ("49 Use Case", "Kiểm thử nghiệp vụ và quyền"),
        ("2 bộ test AI", "ShAgentTests & FallbackParser"),
    ]
    mw = 3.82
    mgap = 0.285
    for idx, (mval, mlabel) in enumerate(metrics):
        mx = ML + idx * (mw + mgap)
        add_rect(s, mx, 1.56, mw, 1.46, fill_color=PANEL_BG, border_color=BORDER, border_pt=1.0)
        add_rect(s, mx, 1.56, mw, 0.06, fill_color=GREEN if idx == 0 else NAVY, border_color=None)
        add_textbox(
            s,
            mx + 0.14,
            1.72,
            mw - 0.28,
            0.58,
            text=mval,
            size_pt=28 if idx == 0 else 24,
            bold=True,
            color=GREEN if idx == 0 else NAVY,
            align=PP_ALIGN.CENTER,
            valign=MSO_ANCHOR.MIDDLE,
            role="metric",
        )
        add_textbox(
            s,
            mx + 0.14,
            2.32,
            mw - 0.28,
            0.58,
            text=mlabel,
            size_pt=22,
            color=TEXT,
            align=PP_ALIGN.CENTER,
            valign=MSO_ANCHOR.MIDDLE,
            role="body",
        )

    # Bottom deployment diagram
    add_textbox(
        s,
        ML,
        3.26,
        CONTENT_W,
        0.44,
        text="Mô hình triển khai tách biệt Frontend và Backend",
        size_pt=23,
        bold=True,
        color=NAVY,
        role="body",
    )

    add_rect(s, ML, 3.86, 2.30, 2.40, fill_color=WHITE, border_color=NAVY, border_pt=1.4, name="!!visual_frame")
    add_textbox(
        s,
        ML + 0.10,
        4.00,
        2.10,
        2.12,
        text="Trình duyệt\n\nNgười dùng\ntruy cập qua\nHTTPS",
        size_pt=22,
        color=TEXT,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        line_spacing=1.12,
        role="body",
    )
    add_line(s, 2.97, 5.06, 3.37, 5.06, color=NAVY, width_pt=2.0, arrow_start=True, arrow_end=True)

    add_rect(s, 3.41, 3.86, 2.75, 2.40, fill_color=GREEN_SOFT, border_color=GREEN, border_pt=1.4)
    add_textbox(
        s,
        3.53,
        4.00,
        2.51,
        2.12,
        text="Cloudflare Pages\n\nTệp tĩnh\nReact + Vite\n(thư mục dist)",
        size_pt=22,
        color=TEXT,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        line_spacing=1.12,
        role="body",
    )
    add_line(s, 6.18, 5.06, 6.58, 5.06, color=NAVY, width_pt=2.0, arrow_start=True, arrow_end=True)

    add_rect(s, 6.62, 3.86, 2.95, 2.40, fill_color=NAVY_SOFT, border_color=NAVY, border_pt=1.4)
    add_textbox(
        s,
        6.74,
        4.00,
        2.71,
        2.12,
        text="Render + Docker\n\nASP.NET Core\nWeb API (.NET 9)\nCổng 10000",
        size_pt=22,
        color=TEXT,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        line_spacing=1.12,
        role="body",
    )

    services_r = [("PostgreSQL", 3.86), ("Brevo Email", 4.71), ("Gemini API", 5.56)]
    for sname, sy_pos in services_r:
        add_line(s, 9.59, sy_pos + 0.35, 9.99, sy_pos + 0.35, color=NAVY, width_pt=1.8, arrow_end=True)
        add_rect(s, 10.03, sy_pos, 2.65, 0.70, fill_color=WHITE, border_color=BORDER, border_pt=1.2)
        add_textbox(
            s,
            10.12,
            sy_pos,
            2.47,
            0.70,
            text=sname,
            size_pt=22,
            bold=True,
            color=NAVY,
            align=PP_ALIGN.CENTER,
            valign=MSO_ANCHOR.MIDDLE,
            role="body",
        )

    add_textbox(
        s,
        ML,
        6.42,
        CONTENT_W,
        0.42,
        text="Frontend và Backend cập nhật độc lập qua biến môi trường Frontend:Origin.",
        size_pt=22,
        color=MUTED,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        role="body",
    )

    # -----------------------------------------------------------------------
    # SLIDE 22: Hạn chế, hướng phát triển và lời cảm ơn
    # -----------------------------------------------------------------------
    s = prs.slides.add_slide(blank)
    apply_chrome(s, 22, TOTAL, "Hạn chế, hướng phát triển và lời cảm ơn", "5. Kiểm thử và kết luận")

    add_card(
        s,
        ML,
        1.50,
        5.80,
        3.86,
        heading="Hạn chế hiện tại",
        heading_color=RED_TEXT,
        bg_color=RED_SOFT,
        border_color=RGBColor(0xE5, 0xC4, 0xC4),
        accent_top_color=RED_TEXT,
    )
    add_bullets(
        s,
        ML + 0.22,
        2.10,
        5.36,
        3.14,
        [
            "OTP lưu RAM (10 phút), mất khi restart.",
            "Chưa đẩy thông báo tức thời.",
            "Chưa sửa ghi chú đồng thời.",
            "AI phụ thuộc mạng và hạn mức Gemini.",
        ],
        size_pt=22,
        line_spacing=1.10,
        space_after_pt=12,
    )

    add_card(
        s,
        6.88,
        1.50,
        5.80,
        3.86,
        heading="Hướng phát triển",
        heading_color=GREEN,
        bg_color=GREEN_SOFT,
        border_color=RGBColor(0xC5, 0xD6, 0xAE),
        accent_top_color=GREEN,
    )
    add_bullets(
        s,
        7.10,
        2.10,
        5.36,
        3.14,
        [
            "Lưu OTP bền vững, chống spam.",
            "Thêm SignalR báo thời gian thực.",
            "Đồng bộ nội dung và phiên bản ghi chú.",
            "Phát triển PWA và kiểm thử tải tự động.",
        ],
        size_pt=22,
        line_spacing=1.10,
        space_after_pt=12,
    )

    # Closing thank-you band
    add_rect(s, ML, 5.60, CONTENT_W, 1.18, fill_color=NAVY, border_color=None, name="!!visual_frame")
    add_textbox(
        s,
        ML + 0.30,
        5.68,
        CONTENT_W - 0.60,
        0.54,
        text="Cảm ơn quý thầy cô đã lắng nghe",
        size_pt=28,
        bold=True,
        color=WHITE,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        role="closing",
    )
    add_textbox(
        s,
        ML + 0.30,
        6.22,
        CONTENT_W - 0.60,
        0.44,
        text="Em xin tiếp nhận góp ý và câu hỏi từ Hội đồng.",
        size_pt=22,
        color=WHITE,
        align=PP_ALIGN.CENTER,
        valign=MSO_ANCHOR.MIDDLE,
        role="body",
    )

    return prs


# ---------------------------------------------------------------------------
# Automated validation / lint
# ---------------------------------------------------------------------------
def validate_presentation(pptx_path: Path) -> None:
    prs = Presentation(str(pptx_path))
    errors: list[str] = []

    if len(prs.slides) != TOTAL:
        errors.append(f"Slide count mismatch: expected {TOTAL}, got {len(prs.slides)}")

    for s_idx, slide in enumerate(prs.slides, start=1):
        # 1. Check Morph transition and OOXML child ordering for slides 2..22
        if s_idx >= 2:
            sld = slide._element
            tags = [etree.QName(c).localname for c in sld]
            if "AlternateContent" not in tags:
                errors.append(f"Slide {s_idx}: missing mc:AlternateContent Morph transition")
            else:
                ac_idx = tags.index("AlternateContent")
                if "clrMapOvr" in tags and ac_idx < tags.index("clrMapOvr"):
                    errors.append(f"Slide {s_idx}: AlternateContent appears BEFORE clrMapOvr!")
                if "cSld" in tags and ac_idx < tags.index("cSld"):
                    errors.append(f"Slide {s_idx}: AlternateContent appears BEFORE cSld!")
                xml_str = etree.tostring(sld[ac_idx], encoding="unicode")
                if "morph" not in xml_str or 'option="byObject"' not in xml_str:
                    errors.append(f"Slide {s_idx}: Morph option='byObject' missing")

        # 2. Check fonts, sizes, AI clichés, em dashes, emojis
        for sh in slide.shapes:
            desc_nodes = sh._element.xpath(".//p:cNvPr/@descr")
            role = desc_nodes[0] if desc_nodes else ""

            def check_text_frame(tf):
                for p in tf.paragraphs:
                    full_p = p.text
                    if "—" in full_p or "–" in full_p:
                        errors.append(f"Slide {s_idx}: forbidden long dash in {full_p!r}")
                    if EMOJI_RE.search(full_p):
                        errors.append(f"Slide {s_idx}: emoji found in {full_p!r}")
                    low = full_p.lower()
                    for phrase in FORBIDDEN_PHRASES:
                        if phrase in low:
                            errors.append(f"Slide {s_idx}: AI cliché '{phrase}' in {full_p!r}")
                    for rx in FORBIDDEN_REGEXES:
                        if rx.search(full_p):
                            errors.append(f"Slide {s_idx}: forbidden pattern {rx.pattern} in {full_p!r}")

                    for r in p.runs:
                        if not r.text.strip():
                            continue
                        if r.font.name != FONT_NAME:
                            errors.append(
                                f"Slide {s_idx}: wrong font {r.font.name!r} (expected {FONT_NAME!r}) in {r.text!r}"
                            )
                        if r.font.size is None:
                            errors.append(f"Slide {s_idx}: missing font size in {r.text!r}")
                        else:
                            pt = r.font.size.pt
                            if role == "cover_title":
                                if not (40 <= pt <= 50 and r.font.bold):
                                    errors.append(f"Slide {s_idx}: cover_title must be 40-50pt bold, got {pt}pt")
                            elif role == "title":
                                if not (30 <= pt <= 36 and r.font.bold):
                                    errors.append(f"Slide {s_idx}: title must be 30-36pt bold, got {pt}pt")
                            elif role in ("meta", "caption", "footer"):
                                if not (14 <= pt <= 16):
                                    errors.append(f"Slide {s_idx}: {role} must be 14-16pt, got {pt}pt")
                            elif role in ("body", "table_body", "metric", "closing"):
                                if pt < 22:
                                    errors.append(f"Slide {s_idx}: {role} must be >=22pt, got {pt}pt in {r.text!r}")

            if sh.has_text_frame:
                check_text_frame(sh.text_frame)
            if sh.has_table:
                for row in sh.table.rows:
                    for cell in row.cells:
                        check_text_frame(cell.text_frame)

    if errors:
        print("VALIDATION FAILED:")
        for e in errors:
            print("  -", e)
        raise SystemExit(1)

    print(f"VALIDATION PASSED: {len(prs.slides)} slides, Times New Roman enforced, Morph verified, 0 AI clichés.")


def main() -> None:
    PPT_DIR.mkdir(parents=True, exist_ok=True)
    assets = extract_assets()
    print(f"Extracted {len(assets)} assets to {ASSETS_DIR}")

    prs = build_deck(assets)
    prs.save(str(OUTPUT_PPTX))
    print(f"Saved presentation: {OUTPUT_PPTX} ({OUTPUT_PPTX.stat().st_size:,} bytes)")

    validate_presentation(OUTPUT_PPTX)


if __name__ == "__main__":
    main()
