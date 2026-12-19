#!/usr/bin/env python3
"""Composes the Glint Motion Asset Store screenshots (1920 x 1080 PNG) from rendered scene frames.

  tools/store_screenshots.sh   renders the frames, then runs this

Each screenshot is one frame of a scene rendered by the package on a manual clock (Assets/StoreMedia/Editor, at 3x for
the recipe scenes and 2x for the Gallery sample, so every frame is 1920 x 1080), set in a frame over the Glint Motion
backdrop with a title, one line of description and the line of recipe code that drives it, above the frame. The scene pixels are the
package's own output, scaled down only.

The backdrop and the fonts (Exo 2 and JetBrains Mono, both OFL) come from the Glint FX store-media project, which renders
the brand art; pass --brand <its folder> if it isn't at ~/Documents/glint-pro-trailer.
Needs Pillow: uv run --with pillow python tools/store_screenshots.py
"""
from __future__ import annotations

import argparse
import os
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
FRAMES = ROOT / "Recordings" / "StoreShots"
OUT = ROOT / "docs" / "media" / "store"

# (file, scene, frame, title, description, code)
SHOTS = [
    ("01-gallery.png", "gallery", 165, "The Gallery sample",
     "Tweens, keyframes, stagger and transitions on one steppable clock.",
     "card.Animate(0.45f).Opacity(0f, 1f).TranslateY(24f, 0f);"),
    ("02-hp-bar-trail.png", "hp-bar-trail", 108, "HP bar with a lagging trail",
     "Two Transitions: the fill drops at once, the trail waits 0.35 s, then drains.",
     "new Transition(0.5f, Ease.InOut, …) { Delay = 0.35f };"),
    ("03-staggered-list.png", "staggered-list", 26, "Staggered lists in one call",
     "CSS-style keyframes with fill modes and easing, offset row by row.",
     "list.Children().Stagger(0.04f, (row, i) => row.Play(RowIn, 0.3f));"),
    ("04-number-counter.png", "number-counter", 85, "Counters that tick up",
     "A Transition with OutQuart easing drives the label, mid-count here.",
     "_value = new Transition(0.6f, Ease.OutQuart, Show, start);"),
    ("05-toast.png", "toast", 34, "Awaitable toasts",
     "Enter, wait, exit: every motion handle can be awaited.",
     "await toast.Animate(0.24f).Opacity(0f, 1f).TranslateY(12f, 0f);"),
]

W, H = 1920, 1080
FRAME_W, FRAME_H = 1344, 756
FRAME_X, FRAME_Y = (W - FRAME_W) // 2, 284
MINT = (92, 242, 192)


def font(folder: Path, name: str, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(str(folder / name), size)


def rounded(size: tuple[int, int], radius: int) -> Image.Image:
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), radius, fill=255)
    return mask


def compose(brand: Path, shot: tuple[str, str, int, str, str, str]) -> Image.Image:
    name, scene, frame, title, description, code = shot
    exo = brand / "Packages/dev.bruno-fernandes.glint.pro/Samples~/Prismfall/Fonts"
    mono = brand / "Packages/dev.bruno-fernandes.glint.pro/Samples~/VectorNull/Fonts"
    canvas = Image.open(brand / "Recordings/StoreMedia/motion-backdrop.png").convert("RGBA").resize((W, H))
    draw = ImageDraw.Draw(canvas)

    draw.text((FRAME_X, 44), title, font=font(exo, "Exo2-Bold.ttf", 64), fill=(255, 255, 255))
    draw.text((FRAME_X + 2, 134), description, font=font(exo, "Exo2-Medium.ttf", 31), fill=(190, 245, 230))

    # "FREE · MIT" pill, top right of the header.
    pill_font = font(exo, "Exo2-Bold.ttf", 26)
    label = "FREE · MIT"
    tw = draw.textlength(label, font=pill_font)
    px1 = FRAME_X + FRAME_W
    px0 = px1 - int(tw) - 52
    draw.rounded_rectangle((px0, 62, px1, 112), 25, fill=(12, 34, 30), outline=MINT, width=2)
    draw.text((px0 + 26, 70), label, font=pill_font, fill=MINT)

    # The scene frame: soft shadow, the frame scaled into rounded corners, a thin mint rim.
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle((FRAME_X, FRAME_Y + 24, FRAME_X + FRAME_W, FRAME_Y + FRAME_H + 24), 22, fill=(0, 0, 0, 170))
    canvas = Image.alpha_composite(canvas, shadow.filter(ImageFilter.GaussianBlur(36)))
    pixels = Image.open(FRAMES / scene / f"frame_{frame:04d}.png").convert("RGBA").resize((FRAME_W, FRAME_H), Image.LANCZOS)
    canvas.paste(pixels, (FRAME_X, FRAME_Y), rounded((FRAME_W, FRAME_H), 22))
    draw = ImageDraw.Draw(canvas)
    draw.rounded_rectangle((FRAME_X, FRAME_Y, FRAME_X + FRAME_W - 1, FRAME_Y + FRAME_H - 1), 22, outline=(*MINT, 110), width=2)

    # The code line, in a chip between the description and the frame.
    code_font = font(mono, "JetBrainsMono-Medium.ttf", 24)
    cw = draw.textlength(code, font=code_font)
    cx0, cy0 = FRAME_X, 192
    chip = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(chip).rounded_rectangle((cx0, cy0, cx0 + int(cw) + 44, cy0 + 56), 12, fill=(6, 12, 14, 230), outline=(*MINT, 120), width=2)
    canvas = Image.alpha_composite(canvas, chip)
    ImageDraw.Draw(canvas).text((cx0 + 22, cy0 + 13), code, font=code_font, fill=(214, 255, 242))
    return canvas.convert("RGB")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--brand", type=Path, default=Path(os.path.expanduser("~/Documents/glint-pro-trailer")))
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    for shot in SHOTS:
        path = OUT / shot[0]
        compose(args.brand, shot).save(path, optimize=True)
        size = path.stat().st_size
        print(f"{path.relative_to(ROOT)}  {size / 1024:.0f} KB")
        if size > 4 * 1024 * 1024:
            raise SystemExit(f"{path} is over 4 MB")


if __name__ == "__main__":
    main()
