#!/usr/bin/env python3
"""Draw media/icon-400.png: a calendar page with a clock and a map pin, hand-placed on a 32x32 grid.

The grid sits in a 40x40 canvas and is scaled 10x with nearest-neighbour to 400x400, so every pixel stays square.
"""
from pathlib import Path
from PIL import Image

PALETTE = {
    ".": (118, 176, 196),  # flat sky background
    "O": (59, 31, 18),  # dark outline
    "w": (255, 246, 212),  # paper
    "s": (226, 190, 128),  # paper shade
    "r": (211, 66, 46),  # red
    "R": (150, 34, 28),  # dark red
    "h": (240, 128, 96),  # red highlight
    "g": (96, 160, 64),  # green
    "G": (58, 108, 44),  # dark green
    "D": (59, 31, 18),  # clock hands
    "b": (150, 150, 160),  # ring metal
}

CALENDAR = ["O" * 20]
CALENDAR += ["O" + "h" * 18 + "O"]
CALENDAR += ["O" + "r" * 18 + "O"] * 3
CALENDAR += ["O" + "R" * 18 + "O"]
cells = [
    "  ssss ssss ssss  ",
    "  ssss ssss ssss  ",
    "  ssss ssss ssss  ",
]
body = ["O" + "w" * 18 + "O"] * 2
for i, row in enumerate(cells):
    paint = row.replace(" ", "w")
    if i == 1:
        paint = "ww" + "ssss" + "w" + "gggg" + "w" + "ssss" + "ww"
    for _ in range(3):
        body.append("O" + paint + "O")
    body.append("O" + "w" * 18 + "O")
body[-1] = "O" + "s" * 18 + "O"
CALENDAR += body
CALENDAR += ["O" * 20]

RING = [
    ".OO.",
    "ObbO",
    "ObbO",
    "ObbO",
    ".OO.",
]

CLOCK = [
    "..OOOOO..",
    ".OwwwwwO.",
    "OwwwDwwwO",
    "OwwwDwwwO",
    "OwwwDDDwO",
    "OwwwwwwwO",
    "OwwwwwssO",
    ".OwwwwsO.",
    "..OOOOO..",
]

PIN = [
    "..OOOOO..",
    ".OhhrrrO.",
    "OhhrrrrrO",
    "OhrrwwrrO",
    "OrrrwwrrO",
    "OrrrrrrRO",
    ".OrrrrRO.",
    ".ORrrrRO.",
    "..ORrRO..",
    "..ORrRO..",
    "...ORO...",
    "...ORO...",
    "....O....",
]

grid = [list("." * 32) for _ in range(32)]


def stamp(sprite, x0, y0):
    for dy, row in enumerate(sprite):
        for dx, ch in enumerate(row):
            if ch not in ". ":
                grid[y0 + dy][x0 + dx] = ch


stamp(CALENDAR, 2, 4)
stamp(RING, 7, 2)
stamp(RING, 13, 2)
stamp(CLOCK, 22, 3)
stamp(PIN, 20, 16)

root = Path(__file__).resolve().parent.parent
small = Image.new("RGB", (40, 40), PALETTE["."])
for y, row in enumerate(grid):
    for x, ch in enumerate(row):
        small.putpixel((x + 4, y + 4), PALETTE[ch])
out = root / "media/icon-400.png"
small.resize((400, 400), Image.NEAREST).save(out)
print(f"Wrote {out}")
