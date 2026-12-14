#!/usr/bin/env python3
"""Generate original PNG previews for TatVerticalLogistics using only stdlib.

This mirrors the C# PixelArt geometry. The game generates its sprites at runtime;
these PNGs are for the repository, Thunderstore and release documentation.
"""
from __future__ import annotations

import argparse
import math
import struct
import zlib
from pathlib import Path

CLEAR = (0, 0, 0, 0)
OUTLINE = (18, 23, 26, 255)
DARK = (48, 57, 62, 255)
STEEL = (91, 105, 111, 255)
LIGHT = (157, 174, 178, 255)
CYAN = (55, 218, 245, 255)
WHITE = (202, 252, 255, 255)
AMBER = (245, 178, 55, 255)


class Canvas:
    def __init__(self, size: int):
        self.size = size
        self.p = [CLEAR] * (size * size)

    def put(self, x, y, color):
        x, y = round(x), round(y)
        if 0 <= x < self.size and 0 <= y < self.size:
            i = y * self.size + x
            if color[3] == 255 or self.p[i][3] == 0:
                self.p[i] = color
            else:
                a = color[3] / 255
                b = self.p[i]
                self.p[i] = tuple(round(color[c] * a + b[c] * (1 - a)) for c in range(3)) + (max(a, b[3]),)

    def rect(self, x0, y0, x1, y1, c):
        for y in range(max(0, round(y0)), min(self.size - 1, round(y1)) + 1):
            for x in range(max(0, round(x0)), min(self.size - 1, round(x1)) + 1):
                self.put(x, y, c)

    def outline(self, x0, y0, x1, y1, w, c):
        self.rect(x0, y0, x1, y0 + w - 1, c)
        self.rect(x0, y1 - w + 1, x1, y1, c)
        self.rect(x0, y0, x0 + w - 1, y1, c)
        self.rect(x1 - w + 1, y0, x1, y1, c)

    def disc(self, cx, cy, r, c):
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                if x * x + y * y <= r * r:
                    self.put(cx + x, cy + y, c)

    def line(self, x0, y0, x1, y1, w, c):
        dx, sx = abs(x1 - x0), 1 if x0 < x1 else -1
        dy, sy = -abs(y1 - y0), 1 if y0 < y1 else -1
        err = dx + dy
        while True:
            self.disc(x0, y0, w, c)
            if (x0, y0) == (x1, y1):
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy

    def poly(self, points, c):
        ys = [p[1] for p in points]
        for y in range(max(0, math.floor(min(ys))), min(self.size - 1, math.ceil(max(ys))) + 1):
            for x in range(self.size):
                inside = False
                j = len(points) - 1
                for i, (ax, ay) in enumerate(points):
                    bx, by = points[j]
                    if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
                        inside = not inside
                    j = i
                if inside:
                    self.put(x, y, c)

    def save(self, path: Path):
        raw = b"".join(b"\x00" + b"".join(bytes(c) for c in self.p[y * self.size:(y + 1) * self.size])
                       for y in range(self.size - 1, -1, -1))

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)

        png = b"\x89PNG\r\n\x1a\n"
        png += chunk(b"IHDR", struct.pack(">IIBBBBB", self.size, self.size, 8, 6, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(raw, 9))
        png += chunk(b"IEND", b"")
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(png)


def icon(size: int, recipe: bool = False) -> Canvas:
    c = Canvas(size)
    s = size / 128

    def pts(*p):
        return [(x * s, y * s) for x, y in p]

    c.poly(pts((18, 92), (65, 111), (112, 88), (66, 70)), (0, 0, 0, 80))
    c.poly(pts((26, 37), (66, 18), (103, 36), (63, 56)), LIGHT)
    c.poly(pts((26, 37), (63, 56), (63, 105), (26, 85)), DARK)
    c.poly(pts((63, 56), (103, 36), (103, 85), (63, 105)), STEEL)
    c.line(63 * s, 56 * s, 63 * s, 105 * s, max(1, round(2 * s)), OUTLINE)
    c.line(26 * s, 37 * s, 66 * s, 18 * s, max(1, round(3 * s)), OUTLINE)
    c.line(66 * s, 18 * s, 103 * s, 36 * s, max(1, round(3 * s)), OUTLINE)
    c.poly(pts((33, 48), (57, 60), (57, 94), (33, 82)), OUTLINE)
    for i in range(6):
        y = 55 + i * 5
        c.line(37 * s, y * s, 53 * s, (y + 8) * s, max(1, round(2 * s)), LIGHT)
    c.poly(pts((69, 60), (96, 46), (96, 80), (69, 95)), OUTLINE)
    for i in range(5):
        y = 63 + i * 6
        c.line(73 * s, y * s, 92 * s, (y - 10) * s, max(1, round(2 * s)), CYAN if i % 2 == 0 else WHITE)
    for i in range(4):
        c.line((35 + i * 7) * s, (88 + i * 3) * s, (39 + i * 7) * s, (90 + i * 3) * s,
               max(1, round(2 * s)), AMBER)
    c.poly(pts((70, 29), (79, 25), (75, 36), (84, 32), (72, 48), (75, 37), (67, 40)), CYAN)
    c.disc(94 * s, 29 * s, max(1, round(3 * s)), WHITE)
    c.outline(23 * s, 34 * s, 105 * s, 107 * s, max(1, round(2 * s)), OUTLINE)
    if recipe:
        c.disc(105 * s, 105 * s, round(17 * s), OUTLINE)
        c.disc(105 * s, 105 * s, round(14 * s), (38, 116, 133, 255))
        c.line(98 * s, 105 * s, 112 * s, 105 * s, max(1, round(2 * s)), WHITE)
        c.line(105 * s, 98 * s, 105 * s, 112 * s, max(1, round(2 * s)), WHITE)
    return c


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", default="assets")
    args = parser.parse_args()
    out = Path(args.output)
    icon(256).save(out / "load-bank.png")
    icon(128, True).save(out / "load-bank-recipe.png")
    icon(256).save(out / "icon.png")
    icon(512).save(out / "load-bank-512.png")
    print(f"Generated original icons in {out.resolve()}")


if __name__ == "__main__":
    main()
