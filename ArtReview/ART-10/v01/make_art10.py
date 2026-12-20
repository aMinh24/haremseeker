"""Generate v02 Battle Result (UI-09) preview composites for ART-10 P0 rework.

Only writes preview_result_{victory,defeat,draw}_{9x16,9x20}_v02.png.
Never modifies or overwrites approved sprites in ArtReview/ART-10/v01/ or Assets/.
"""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(r"D:\RS\HaremSeeker")
OUT_DIR = ROOT / "ArtReview" / "ART-10" / "v01"

ASSETS_UI = ROOT / "Assets" / "Art" / "UI"
FONTS_DIR = Path(r"C:\Windows\Fonts")

FONT_SERIF_BOLD = str(FONTS_DIR / "georgiab.ttf")
FONT_SERIF_REG = str(FONTS_DIR / "georgia.ttf")


def load_rgba(path: Path) -> Image.Image:
    return Image.open(path).convert("RGBA")


def nine_slice(
    img: Image.Image,
    target_w: int,
    target_h: int,
    borders: tuple[int, int, int, int],
    edge_scale: float = 1.0,
) -> Image.Image:
    """Scale an RGBA sprite cleanly with 9-slice borders (left, right, top, bottom)."""
    l, r, t, b = borders
    if edge_scale != 1.0:
        sw = max(l + r + 4, int(round(img.width * edge_scale)))
        sh = max(t + b + 4, int(round(img.height * edge_scale)))
        img = img.resize((sw, sh), Image.Resampling.LANCZOS)
        l = max(1, int(round(l * edge_scale)))
        r = max(1, int(round(r * edge_scale)))
        t = max(1, int(round(t * edge_scale)))
        b = max(1, int(round(b * edge_scale)))

    w, h = img.size
    mid_src_w = max(1, w - l - r)
    mid_src_h = max(1, h - t - b)
    mid_dst_w = max(1, target_w - l - r)
    mid_dst_h = max(1, target_h - t - b)

    out = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))

    # Corners
    out.paste(img.crop((0, 0, l, t)), (0, 0))
    out.paste(img.crop((w - r, 0, w, t)), (target_w - r, 0))
    out.paste(img.crop((0, h - b, l, h)), (0, target_h - b))
    out.paste(img.crop((w - r, h - b, w, h)), (target_w - r, target_h - b))

    # Edges
    top_mid = img.crop((l, 0, l + mid_src_w, t)).resize(
        (mid_dst_w, t), Image.Resampling.LANCZOS
    )
    bot_mid = img.crop((l, h - b, l + mid_src_w, h)).resize(
        (mid_dst_w, b), Image.Resampling.LANCZOS
    )
    left_mid = img.crop((0, t, l, t + mid_src_h)).resize(
        (l, mid_dst_h), Image.Resampling.LANCZOS
    )
    right_mid = img.crop((w - r, t, w, t + mid_src_h)).resize(
        (r, mid_dst_h), Image.Resampling.LANCZOS
    )

    out.paste(top_mid, (l, 0))
    out.paste(bot_mid, (l, target_h - b))
    out.paste(left_mid, (0, t))
    out.paste(right_mid, (target_w - r, t))

    # Center
    center = img.crop((l, t, l + mid_src_w, t + mid_src_h)).resize(
        (mid_dst_w, mid_dst_h), Image.Resampling.LANCZOS
    )
    out.paste(center, (l, t))
    return out


def make_background(w: int, h: int) -> Image.Image:
    bg_raw = load_rgba(ASSETS_UI / "Backgrounds" / "bg_battle_sky_v01.png")
    bg = bg_raw.crop((0, 0, bg_raw.width, bg_raw.height - 4))
    scale = max(w / bg.width, h / bg.height)
    nw = int(round(bg.width * scale))
    nh = int(round(bg.height * scale))
    bg = bg.resize((nw, nh), Image.Resampling.LANCZOS)
    cx = (nw - w) // 2
    cy = (nh - h) // 2
    bg = bg.crop((cx, cy, cx + w, cy + h))
    scrim = Image.new("RGBA", (w, h), (8, 14, 28, 130))
    return Image.alpha_composite(bg, scrim)


def draw_light_modal_panel(
    canvas: Image.Image, x: int, y: int, w: int, h: int
) -> Image.Image:
    """Draw ONE sleek, lightweight semi-transparent navy modal with thin subtle border."""
    shadow_layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow_layer).rounded_rectangle(
        (x + 2, y + 6, x + w - 2, y + h + 8),
        radius=20,
        fill=(3, 6, 14, 150),
    )
    shadow_layer = shadow_layer.filter(ImageFilter.GaussianBlur(12))
    canvas = Image.alpha_composite(canvas, shadow_layer)

    panel_layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(panel_layer)
    # Single clean semi-transparent deep navy panel with thin gold/slate border
    draw.rounded_rectangle(
        (x, y, x + w - 1, y + h - 1),
        radius=18,
        fill=(12, 23, 44, 218),
        outline=(184, 160, 112, 165),
        width=2,
    )
    # Subtle 1px inner hairline for polish
    draw.rounded_rectangle(
        (x + 4, y + 4, x + w - 5, y + h - 5),
        radius=15,
        outline=(120, 160, 206, 48),
        width=1,
    )
    return Image.alpha_composite(canvas, panel_layer)


def build_circular_avatar(portrait_path: Path, out_size: int) -> Image.Image:
    """Extract clean circular bust portrait (no heavy gold square frame)."""
    src = load_rgba(portrait_path)  # 256x256
    r = 74
    inner = src.crop((128 - r, 128 - r, 128 + r, 128 + r))

    ss = out_size * 2
    inner_ss = inner.resize((ss, ss), Image.Resampling.LANCZOS)

    mask = Image.new("L", (ss, ss), 0)
    ImageDraw.Draw(mask).ellipse((2, 2, ss - 3, ss - 3), fill=255)

    out = Image.new("RGBA", (ss, ss), (0, 0, 0, 0))
    out.paste(inner_ss, (0, 0), mask)

    # Minimal 1.5px hairline ring (3px at 2x) for clean edge definition
    ImageDraw.Draw(out).ellipse(
        (1, 1, ss - 2, ss - 2), outline=(145, 174, 208, 170), width=3
    )
    return out.resize((out_size, out_size), Image.Resampling.LANCZOS)


def draw_stat_row_card(canvas: Image.Image, x: int, y: int, w: int, h: int) -> None:
    """Draw lightweight semi-transparent navy rounded card with 1px hairline border."""
    overlay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    draw.rounded_rectangle(
        (x, y, x + w - 1, y + h - 1),
        radius=12,
        fill=(15, 29, 54, 184),  # rgba(15, 29, 54, 0.72)
        outline=(92, 128, 168, 115),
        width=1,
    )
    canvas.alpha_composite(overlay)


def draw_sleek_hp_bar(
    canvas: Image.Image, x: int, y: int, bar_w: int, bar_h: int, ratio: float
) -> None:
    """Draw sleek minimal rounded HP progress bar."""
    overlay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    rad = bar_h // 2

    draw.rounded_rectangle(
        (x, y, x + bar_w - 1, y + bar_h - 1),
        radius=rad,
        fill=(9, 17, 32, 225),
        outline=(74, 108, 146, 120),
        width=1,
    )

    if ratio > 0:
        pad = 2
        inner_w = max(bar_h, int(round((bar_w - 2 * pad) * max(0.0, min(1.0, ratio)))))
        inner_h = bar_h - 2 * pad

        grad = Image.new("RGBA", (inner_w, inner_h), (0, 0, 0, 0))
        gdraw = ImageDraw.Draw(grad)
        for ix in range(inner_w):
            t = ix / max(1, inner_w - 1)
            r_c = int(52 + (142 - 52) * t)
            g_c = int(176 + (228 - 176) * t)
            b_c = int(166 + (166 - 166) * t)
            gdraw.line((ix, 0, ix, inner_h - 1), fill=(r_c, g_c, b_c, 255))
        gdraw.rectangle((0, 0, inner_w - 1, max(1, inner_h // 3)), fill=(255, 255, 255, 42))

        mask = Image.new("L", (inner_w, inner_h), 0)
        ImageDraw.Draw(mask).rounded_rectangle(
            (0, 0, inner_w - 1, inner_h - 1), radius=max(2, inner_h // 2), fill=255
        )
        overlay.paste(grad, (x + pad, y + pad), mask)

    canvas.alpha_composite(overlay)


def draw_text_shadow(
    draw: ImageDraw.ImageDraw,
    pos: tuple[float, float],
    text: str,
    font: ImageFont.FreeTypeFont,
    fill: tuple[int, int, int, int],
    anchor: str = "la",
    shadow_offset: tuple[int, int] = (0, 2),
    shadow_color: tuple[int, int, int, int] = (5, 9, 18, 225),
) -> None:
    x, y = pos
    sx, sy = shadow_offset
    draw.text((x + sx, y + sy), text, font=font, fill=shadow_color, anchor=anchor)
    draw.text((x, y), text, font=font, fill=fill, anchor=anchor)


def draw_button(
    canvas: Image.Image,
    btn_sprite: Image.Image,
    cx: int,
    y: int,
    w: int,
    h: int,
    label: str,
    font: ImageFont.FreeTypeFont,
    text_color: tuple[int, int, int, int],
    shadow_color: tuple[int, int, int, int],
    icon: Image.Image | None = None,
) -> None:
    scale = h / btn_sprite.height
    sliced = nine_slice(
        btn_sprite, w, h, borders=(130, 130, 44, 44), edge_scale=scale
    )
    bx = cx - w // 2
    canvas.alpha_composite(sliced, (bx, y))

    draw = ImageDraw.Draw(canvas)
    if icon is not None:
        ico_sz = int(round(h * 0.46))
        ico = icon.resize((ico_sz, ico_sz), Image.Resampling.LANCZOS)
        bbox = draw.textbbox((0, 0), label, font=font)
        tw = bbox[2] - bbox[0]
        gap = 8
        total_w = ico_sz + gap + tw
        start_x = cx - total_w // 2
        ico_y = y + (h - ico_sz) // 2
        canvas.alpha_composite(ico, (start_x, ico_y))
        draw_text_shadow(
            draw,
            (start_x + ico_sz + gap, y + h // 2),
            label,
            font,
            text_color,
            anchor="lm",
            shadow_offset=(0, 1),
            shadow_color=shadow_color,
        )
    else:
        draw_text_shadow(
            draw,
            (cx, y + h // 2),
            label,
            font,
            text_color,
            anchor="mm",
            shadow_offset=(0, 1),
            shadow_color=shadow_color,
        )


CONFIGS = {
    "victory": {
        "crest_path": ASSETS_UI / "Panels" / "crest_victory.png",
        "crest_target_w": 170,  # ~64% of previous size, clean & lightweight
        "title": "VICTORY",
        "title_color": (248, 218, 128, 255),
        "subtitle": "Turns: 6 • Cards Played: 14 • Node 2/5 Cleared",
        "primary_btn": "CONTINUE",
        "heroes": [
            ("Aurelia", "hero_01.png", 1420, 2200, "1248", "1185"),
            ("Ignis", "hero_03.png", 1140, 1950, "2486", "890"),
            ("Sylpha", "hero_05.png", 1290, 1640, "1694", "1060"),
        ],
    },
    "defeat": {
        "crest_path": OUT_DIR / "crest_defeat.png",
        "crest_target_w": 192,  # ~63% of previous size
        "title": "DEFEAT",
        "title_color": (244, 112, 112, 255),
        "subtitle": "Turns: 8 • Cards Played: 19 • Squad Fallen",
        "primary_btn": "REMATCH",
        "heroes": [
            ("Aurelia", "hero_01.png", 0, 2200, "1040", "1125"),
            ("Ignis", "hero_03.png", 0, 1950, "1892", "640"),
            ("Sylpha", "hero_05.png", 0, 1640, "1510", "1080"),
        ],
    },
    "draw": {
        "crest_path": OUT_DIR / "crest_draw.png",
        "crest_target_w": 192,  # ~63% of previous size
        "title": "DRAW",
        "title_color": (238, 244, 252, 255),
        "subtitle": "Turns: 20 (Limit) • Cards Played: 32 • Stalemate",
        "primary_btn": "REMATCH",
        "heroes": [
            ("Aurelia", "hero_01.png", 1180, 2200, "1985", "1120"),
            ("Ignis", "hero_03.png", 840, 1950, "3140", "1245"),
            ("Sylpha", "hero_05.png", 960, 1640, "2760", "890"),
        ],
    },
}


def render_preview(outcome: str, aspect_tag: str, canvas_w: int, canvas_h: int) -> None:
    cfg = CONFIGS[outcome]
    canvas = make_background(canvas_w, canvas_h)

    # Load shared sprites (read-only)
    ico_dmg = load_rgba(OUT_DIR / "ico_result_dmg.png")
    ico_heal = load_rgba(OUT_DIR / "ico_result_heal.png")
    ico_replay = load_rgba(OUT_DIR / "ico_replay.png")
    btn_gold = load_rgba(ASSETS_UI / "Buttons" / "btn_gold_cta_normal.png")
    btn_navy = load_rgba(ASSETS_UI / "Buttons" / "btn_navy_gold_normal.png")

    # Prominent, high-legibility P0 typography (~50px title, 17-20px stats)
    f_title = ImageFont.truetype(FONT_SERIF_BOLD, 50)
    f_sub = ImageFont.truetype(FONT_SERIF_REG, 16)
    f_hero = ImageFont.truetype(FONT_SERIF_BOLD, 20)
    f_stat = ImageFont.truetype(FONT_SERIF_BOLD, 19)
    f_hp = ImageFont.truetype(FONT_SERIF_REG, 17)
    f_btn_pri = ImageFont.truetype(FONT_SERIF_BOLD, 18)
    f_btn_sec = ImageFont.truetype(FONT_SERIF_BOLD, 16)

    # Single light semi-transparent navy modal with generous outer margin
    panel_w = 488
    panel_x = (canvas_w - panel_w) // 2
    panel_h = 710
    panel_y = 150 if canvas_h == 960 else 264

    canvas = draw_light_modal_panel(canvas, panel_x, panel_y, panel_w, panel_h)

    # Smaller crest (~63%) placed cleanly straddling top border, completely clear of title
    crest_raw = load_rgba(cfg["crest_path"])
    crest_trim = crest_raw.crop(crest_raw.getbbox())
    cw = cfg["crest_target_w"]
    ch = int(round(crest_trim.height * (cw / crest_trim.width)))
    crest = crest_trim.resize((cw, ch), Image.Resampling.LANCZOS)

    crest_bottom_y = panel_y + 22
    crest_x = (canvas_w - cw) // 2
    crest_y = crest_bottom_y - ch
    canvas.alpha_composite(crest, (crest_x, crest_y))

    draw = ImageDraw.Draw(canvas)

    # Prominent 50px result title with generous 28px air gap below crest
    title_top_y = crest_bottom_y + 28
    draw_text_shadow(
        draw,
        (canvas_w // 2, title_top_y),
        cfg["title"],
        f_title,
        cfg["title_color"],
        anchor="ma",
        shadow_offset=(0, 3),
    )
    title_bbox = draw.textbbox(
        (canvas_w // 2, title_top_y), cfg["title"], font=f_title, anchor="ma"
    )

    # Large crisp subtitle
    sub_y = title_bbox[3] + 12
    draw_text_shadow(
        draw,
        (canvas_w // 2, sub_y),
        cfg["subtitle"],
        f_sub,
        (220, 230, 244, 255),
        anchor="ma",
        shadow_offset=(0, 1),
    )
    sub_bbox = draw.textbbox(
        (canvas_w // 2, sub_y), cfg["subtitle"], font=f_sub, anchor="ma"
    )

    # 3 Sleek Hero Stat Rows with generous padding and 16px vertical spacing
    row_w = 436
    row_h = 104
    row_x = (canvas_w - row_w) // 2
    row_start_y = sub_bbox[3] + 24
    row_gap = 15

    dmg_ico_sm = ico_dmg.resize((20, 20), Image.Resampling.LANCZOS)
    heal_ico_sm = ico_heal.resize((20, 20), Image.Resampling.LANCZOS)

    for idx, (h_name, h_file, hp_cur, hp_max, dmg_str, heal_str) in enumerate(
        cfg["heroes"]
    ):
        ry = row_start_y + idx * (row_h + row_gap)
        draw_stat_row_card(canvas, row_x, ry, row_w, row_h)

        # Clean circular avatar with generous padding, zero gold frame
        av_sz = 64
        av_x = row_x + 16
        av_y = ry + (row_h - av_sz) // 2
        circ_av = build_circular_avatar(ASSETS_UI / "Portraits" / h_file, av_sz)
        canvas.alpha_composite(circ_av, (av_x, av_y))

        draw = ImageDraw.Draw(canvas)
        col_x = av_x + av_sz + 14
        col_right = row_x + row_w - 18

        # Line 1: Hero Name (20px) + DMG (19px) + HEAL (19px)
        name_y = ry + 14
        draw_text_shadow(
            draw, (col_x, name_y), h_name, f_hero, (246, 250, 255, 255), anchor="la"
        )

        dmg_x = row_x + 216
        heal_x = row_x + 322
        canvas.alpha_composite(dmg_ico_sm, (dmg_x, name_y + 2))
        draw_text_shadow(
            draw,
            (dmg_x + 24, name_y + 1),
            dmg_str,
            f_stat,
            (248, 160, 96, 255),
            anchor="la",
        )

        canvas.alpha_composite(heal_ico_sm, (heal_x, name_y + 2))
        draw_text_shadow(
            draw,
            (heal_x + 24, name_y + 1),
            heal_str,
            f_stat,
            (116, 232, 180, 255),
            anchor="la",
        )

        # Line 2: Large 17px HP text
        hp_text_y = ry + 43
        hp_color = (142, 228, 184, 255) if hp_cur > 0 else (238, 136, 140, 255)
        draw_text_shadow(
            draw,
            (col_x, hp_text_y),
            f"HP {hp_cur}/{hp_max}",
            f_hp,
            hp_color,
            anchor="la",
        )

        # Line 3: Sleek minimal rounded HP bar
        bar_y = ry + 72
        bar_w = col_right - col_x
        bar_h = 12
        draw_sleek_hp_bar(
            canvas,
            col_x,
            bar_y,
            bar_w,
            bar_h,
            hp_cur / hp_max if hp_max > 0 else 0.0,
        )

    # Clean CTA & secondary buttons with generous bottom padding (no dev note)
    sec_btn_h = 50
    pri_btn_h = 54
    sec_btn_y = panel_y + panel_h - 28 - sec_btn_h
    pri_btn_y = sec_btn_y - 14 - pri_btn_h

    draw_button(
        canvas,
        btn_gold,
        canvas_w // 2,
        pri_btn_y,
        248,
        pri_btn_h,
        cfg["primary_btn"],
        f_btn_pri,
        text_color=(24, 18, 12, 255),
        shadow_color=(255, 240, 195, 110),
    )

    sec_w = 200
    sec_gap = 18
    left_cx = canvas_w // 2 - (sec_w + sec_gap) // 2
    right_cx = canvas_w // 2 + (sec_w + sec_gap) // 2

    draw_button(
        canvas,
        btn_navy,
        left_cx,
        sec_btn_y,
        sec_w,
        sec_btn_h,
        "REPLAY",
        f_btn_sec,
        text_color=(240, 246, 254, 255),
        shadow_color=(6, 10, 18, 220),
        icon=ico_replay,
    )
    draw_button(
        canvas,
        btn_navy,
        right_cx,
        sec_btn_y,
        sec_w,
        sec_btn_h,
        "LOBBY",
        f_btn_sec,
        text_color=(240, 246, 254, 255),
        shadow_color=(6, 10, 18, 220),
    )

    out_path = OUT_DIR / f"preview_result_{outcome}_{aspect_tag}_v02.png"
    canvas.save(out_path, "PNG")
    print(
        f"Saved {out_path.name} ({canvas_w}x{canvas_h}) | "
        f"crest_bottom={crest_bottom_y}, title_top={title_top_y} (gap={title_top_y - crest_bottom_y}px)"
    )


def main() -> None:
    for outcome in ("victory", "defeat", "draw"):
        render_preview(outcome, "9x16", 540, 960)
        render_preview(outcome, "9x20", 540, 1200)


if __name__ == "__main__":
    main()
