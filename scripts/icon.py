#!/usr/bin/env python3
"""Draw media/icon-400.png: one calendar page with a day marked green, hand-placed on a 40x40 grid.

The grid is scaled 10x with nearest-neighbour to 400x400, so every pixel stays square.
"""
from pathlib import Path
from PIL import Image

PALETTE = {
    ".": (118, 176, 196),  # flat sky background
    "O": (59, 31, 18),  # dark outline
    "w": (255, 246, 212),  # paper
    "s": (226, 190, 128),  # day cell
    "t": (196, 156, 96),  # day cell shade
    "r": (211, 66, 46),  # red header
    "R": (150, 34, 28),  # dark red
    "h": (240, 128, 96),  # red highlight
    "g": (96, 160, 64),  # marked day
    "G": (58, 108, 44),  # marked day shade
    "l": (150, 210, 110),  # marked day light
    "b": (150, 150, 160),  # ring metal
    "p": (214, 176, 112),  # paper shade
}

SIZE, SCALE = 40, 10
LEFT, RIGHT, TOP, BOTTOM = 4, 35, 5, 36

grid = [["."] * SIZE for _ in range(SIZE)]


def fill(x0, y0, x1, y1, ch):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            grid[y][x] = ch


# Page: outline, paper, red header with a highlight row and a dark row.
fill(LEFT, TOP, RIGHT, BOTTOM, "O")
fill(LEFT + 1, TOP + 1, RIGHT - 1, BOTTOM - 1, "w")
fill(LEFT + 1, BOTTOM - 1, RIGHT - 1, BOTTOM - 1, "p")
fill(LEFT + 1, TOP + 1, RIGHT - 1, TOP + 1, "h")
fill(LEFT + 1, TOP + 2, RIGHT - 1, TOP + 5, "r")
fill(LEFT + 1, TOP + 6, RIGHT - 1, TOP + 7, "R")

# Binder rings poking above the page.
for x0 in (12, 25):
    fill(x0, 2, x0 + 2, 8, "O")
    fill(x0 + 1, 3, x0 + 1, 7, "b")

# Three columns by three rows of day cells; the middle one is the marked day.
for row, y0 in enumerate((16, 23, 30)):
    for col, x0 in enumerate((8, 17, 26)):
        marked = row == 1 and col == 1
        fill(x0, y0, x0 + 5, y0 + 3, "g" if marked else "s")
        fill(x0, y0 + 3, x0 + 5, y0 + 3, "G" if marked else "t")
        if marked:
            fill(x0, y0, x0 + 5, y0, "l")

root = Path(__file__).resolve().parent.parent
image = Image.new("RGB", (SIZE, SIZE))
image.putdata([PALETTE[ch] for row in grid for ch in row])
out = root / "media/icon-400.png"
image.resize((SIZE * SCALE, SIZE * SCALE), Image.NEAREST).save(out)
print(f"Wrote {out}")
