#!/usr/bin/env python3
"""Generate the original vertical-first belt icon using only the Python stdlib."""
from __future__ import annotations

import argparse
import math
import struct
import zlib
from pathlib import Path

CLEAR = (0, 0, 0, 0)
OUTLINE = (17, 24, 28, 255)
DARK = (43, 54, 60, 255)
STEEL = (83, 101, 109, 255)
LIGHT = (151, 172, 178, 255)
CYAN = (42, 205, 235, 255)
WHITE = (218, 251, 255, 255)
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

    def rect(self, x0, y0, x1, y1, c):
        for y in range(max(0, round(y0)), min(self.size - 1, round(y1)) + 1):
            for x in range(max(0, round(x0)), min(self.size - 1, round(x1)) + 1):
                self.put(x, y, c)

    def disc(self, cx, cy, r, c):
        cx, cy, r = round(cx), round(cy), max(0, round(r))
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
        raw = b"".join(
            b"\x00" + b"".join(bytes(c) for c in self.p[y * self.size:(y + 1) * self.size])
            for y in range(self.size)
        )

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

        png = b"\x89PNG\r\n\x1a\n"
        png += chunk(b"IHDR", struct.pack(">IIBBBBB", self.size, self.size, 8, 6, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(raw, 9))
        png += chunk(b"IEND", b"")
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(png)


def icon(size: int) -> Canvas:
    c = Canvas(size)
    s = size / 256
    w = lambda v: max(1, round(v * s))

    # Rounded-looking dark badge and subtle isometric grid.
    c.disc(128 * s, 128 * s, 116 * s, OUTLINE)
    c.disc(128 * s, 128 * s, 108 * s, DARK)
    for offset in (-36, 0, 36):
        c.line((35 + offset) * s, 180 * s, (112 + offset) * s, 218 * s, w(1), STEEL)
        c.line((210 - offset) * s, 174 * s, (135 - offset) * s, 214 * s, w(1), STEEL)

    # The old long ramp, deliberately faint behind the highlighted vertical-first route.
    c.line(52 * s, 178 * s, 202 * s, 83 * s, w(8), STEEL)
    c.line(52 * s, 178 * s, 202 * s, 83 * s, w(2), LIGHT)

    # Vertical tower: steel spine and cyan belt treads.
    c.poly([(62 * s, 187 * s), (94 * s, 202 * s), (94 * s, 75 * s), (62 * s, 60 * s)], STEEL)
    c.poly([(94 * s, 202 * s), (119 * s, 189 * s), (119 * s, 62 * s), (94 * s, 75 * s)], DARK)
    c.poly([(62 * s, 60 * s), (94 * s, 75 * s), (119 * s, 62 * s), (87 * s, 47 * s)], LIGHT)
    c.line(64 * s, 185 * s, 64 * s, 63 * s, w(3), OUTLINE)
    c.line(94 * s, 199 * s, 94 * s, 76 * s, w(3), OUTLINE)
    for i in range(7):
        y = 174 - i * 17
        c.line(69 * s, y * s, 90 * s, (y + 10) * s, w(5), OUTLINE)
        c.line(70 * s, (y - 1) * s, 89 * s, (y + 8) * s, w(2), CYAN if i % 2 == 0 else WHITE)

    # Horizontal target-height run and its support.
    c.poly([(92 * s, 75 * s), (190 * s, 75 * s), (211 * s, 63 * s), (113 * s, 63 * s)], LIGHT)
    c.poly([(92 * s, 75 * s), (190 * s, 75 * s), (190 * s, 98 * s), (92 * s, 98 * s)], STEEL)
    c.poly([(190 * s, 75 * s), (211 * s, 63 * s), (211 * s, 86 * s), (190 * s, 98 * s)], DARK)
    c.line(96 * s, 86 * s, 187 * s, 86 * s, w(7), OUTLINE)
    for x in (107, 128, 149, 170, 191):
        c.line(x * s, 77 * s, (x + 10) * s, 96 * s, w(3), CYAN)
    c.line(198 * s, 100 * s, 198 * s, 153 * s, w(6), STEEL)
    c.line(183 * s, 155 * s, 213 * s, 155 * s, w(6), OUTLINE)

    # Up arrow at the start and right arrow on the level tail communicate the order.
    c.line(49 * s, 164 * s, 49 * s, 91 * s, w(7), AMBER)
    c.line(49 * s, 91 * s, 35 * s, 107 * s, w(6), AMBER)
    c.line(49 * s, 91 * s, 63 * s, 107 * s, w(6), AMBER)
    c.line(133 * s, 43 * s, 184 * s, 43 * s, w(5), WHITE)
    c.line(184 * s, 43 * s, 172 * s, 33 * s, w(5), WHITE)
    c.line(184 * s, 43 * s, 172 * s, 53 * s, w(5), WHITE)

    return c


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", default="assets")
    args = parser.parse_args()
    out = Path(args.output)
    icon(256).save(out / "icon.png")
    icon(512).save(out / "icon-512.png")
    print(f"Generated original belt icons in {out.resolve()}")


if __name__ == "__main__":
    main()
