using System;
using UnityEngine;

namespace TatVerticalLogistics
{
    /// <summary>
    /// Deterministic Factorio-inspired industrial pixel/vector art. No game or third-party art.
    /// The same drawing primitives are used by the offline PNG exporter.
    /// </summary>
    public static class PixelArt
    {
        private struct Canvas
        {
            public readonly int Size;
            public readonly Color32[] Pixels;
            public Canvas(int size) { Size = size; Pixels = new Color32[size * size]; }
            public void Put(int x, int y, Color32 c)
            {
                if ((uint)x >= Size || (uint)y >= Size || c.a == 0) return;
                int i = y * Size + x;
                if (c.a == 255 || Pixels[i].a == 0) Pixels[i] = c;
                else
                {
                    float a = c.a / 255f;
                    var b = Pixels[i];
                    Pixels[i] = new Color32(
                        (byte)(c.r * a + b.r * (1 - a)),
                        (byte)(c.g * a + b.g * (1 - a)),
                        (byte)(c.b * a + b.b * (1 - a)),
                        (byte)Math.Max(b.a, c.a));
                }
            }
            public void Rect(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = Math.Max(0, y0); y <= Math.Min(Size - 1, y1); y++)
                    for (int x = Math.Max(0, x0); x <= Math.Min(Size - 1, x1); x++) Put(x, y, c);
            }
            public void Outline(int x0, int y0, int x1, int y1, int w, Color32 c)
            {
                Rect(x0, y0, x1, y0 + w - 1, c); Rect(x0, y1 - w + 1, x1, y1, c);
                Rect(x0, y0, x0 + w - 1, y1, c); Rect(x1 - w + 1, y0, x1, y1, c);
            }
            public void Line(int x0, int y0, int x1, int y1, int width, Color32 c)
            {
                int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
                int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
                int err = dx + dy;
                while (true)
                {
                    Disc(x0, y0, width, c);
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }
            public void Disc(int cx, int cy, int r, Color32 c)
            {
                for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r) Put(cx + x, cy + y, c);
            }
            public void Poly(System.Collections.Generic.IList<Vector2Int> points, Color32 c)
            {
                int minY = int.MaxValue, maxY = int.MinValue;
                foreach (var p in points) { minY = Math.Min(minY, p.y); maxY = Math.Max(maxY, p.y); }
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        bool inside = false;
                        for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
                        {
                            var a = points[i]; var b = points[j];
                            if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (float)(b.y - a.y) + a.x) inside = !inside;
                        }
                        if (inside) Put(x, y, c);
                    }
                }
            }
        }

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 OutlineDark = new Color32(18, 23, 26, 255);
        private static readonly Color32 SteelDark = new Color32(48, 57, 62, 255);
        private static readonly Color32 Steel = new Color32(91, 105, 111, 255);
        private static readonly Color32 SteelLight = new Color32(157, 174, 178, 255);
        private static readonly Color32 Cyan = new Color32(55, 218, 245, 255);
        private static readonly Color32 CyanWhite = new Color32(202, 252, 255, 255);
        private static readonly Color32 Amber = new Color32(245, 178, 55, 255);

        public static Sprite CreateLoadIcon(int size, bool recipe)
        {
            var c = new Canvas(size);
            float s = size / 128f;
            // Isometric shadow and cabinet silhouette.
            c.Poly(Scaled(s, (18, 92), (65, 111), (112, 88), (66, 70)), new Color32(0, 0, 0, 80));
            c.Poly(Scaled(s, (26, 37), (66, 18), (103, 36), (63, 56)), SteelLight);
            c.Poly(Scaled(s, (26, 37), (63, 56), (63, 105), (26, 85)), SteelDark);
            c.Poly(Scaled(s, (63, 56), (103, 36), (103, 85), (63, 105)), Steel);
            c.Line(Scaled(63 * s), Scaled(56 * s), Scaled(63 * s), Scaled(105 * s), Math.Max(1, Scaled(2)), OutlineDark);
            c.Line(Scaled(26 * s), Scaled(37 * s), Scaled(66 * s), Scaled(18 * s), Math.Max(1, Scaled(3)), OutlineDark);
            c.Line(Scaled(66 * s), Scaled(18 * s), Scaled(103 * s), Scaled(36 * s), Math.Max(1, Scaled(3)), OutlineDark);

            // Recessed front panel and cooling ribs.
            c.Poly(Scaled(s, (33, 48), (57, 60), (57, 94), (33, 82)), OutlineDark);
            for (int i = 0; i < 6; i++)
            {
                int y = 55 + i * 5;
                c.Line(Scaled(37 * s), Scaled(y * s), Scaled(53 * s), Scaled((y + 8) * s), Math.Max(1, Scaled(2)), SteelLight);
            }
            c.Poly(Scaled(s, (69, 60), (96, 46), (96, 80), (69, 95)), OutlineDark);
            for (int i = 0; i < 5; i++)
            {
                int y = 63 + i * 6;
                c.Line(Scaled(73 * s), Scaled(y * s), Scaled(92 * s), Scaled((y - 10) * s), Math.Max(1, Scaled(2)), i % 2 == 0 ? Cyan : CyanWhite);
            }

            // Warning stripe, power bolt and terminal.
            for (int i = 0; i < 4; i++)
                c.Line(Scaled((35 + i * 7) * s), Scaled((88 + i * 3) * s), Scaled((39 + i * 7) * s), Scaled((90 + i * 3) * s), Math.Max(1, Scaled(2)), Amber);
            c.Poly(Scaled(s, (70, 29), (79, 25), (75, 36), (84, 32), (72, 48), (75, 37), (67, 40)), Cyan);
            c.Disc(Scaled(94 * s), Scaled(29 * s), Math.Max(1, Scaled(3)), CyanWhite);
            c.Outline(Scaled(23), Scaled(34), Scaled(105), Scaled(107), Math.Max(1, Scaled(2)), OutlineDark);
            if (recipe)
            {
                // Small recipe badge distinguishes the manufacturing recipe icon.
                c.Disc(Scaled(105 * s), Scaled(105 * s), Scaled(17), OutlineDark);
                c.Disc(Scaled(105 * s), Scaled(105 * s), Scaled(14), new Color32(38, 116, 133, 255));
                c.Line(Scaled(98 * s), Scaled(105 * s), Scaled(112 * s), Scaled(105 * s), Math.Max(1, Scaled(2)), CyanWhite);
                c.Line(Scaled(105 * s), Scaled(98 * s), Scaled(105 * s), Scaled(112 * s), Math.Max(1, Scaled(2)), CyanWhite);
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = recipe ? "TVL_RecipeIcon" : "TVL_ItemIcon" };
            tex.SetPixels32(c.Pixels); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Texture2D CreatePanelTexture(int size, bool emission)
        {
            var c = new Canvas(size);
            c.Rect(0, 0, size - 1, size - 1, emission ? new Color32(0, 0, 0, 255) : new Color32(70, 82, 87, 255));
            int step = Math.Max(4, size / 8);
            for (int y = 0; y < size; y += step)
            {
                for (int x = 0; x < size; x += step)
                {
                    if (emission)
                    {
                        bool bar = ((x / step + y / step) % 4 == 0) || (y > size * 3 / 5 && y < size * 3 / 5 + step / 2);
                        if (bar) c.Rect(x + 1, y + 1, x + step - 2, y + step / 2, Cyan);
                    }
                    else
                    {
                        var baseColor = ((x / step + y / step) & 1) == 0 ? Steel : SteelDark;
                        c.Rect(x, y, x + step - 1, y + step - 1, baseColor);
                        c.Rect(x + 1, y + 1, x + step - 2, y + 1, SteelLight);
                        c.Rect(x + step - 2, y + 2, x + step - 2, y + step - 2, OutlineDark);
                        c.Disc(x + step / 2, y + step / 2, Math.Max(1, step / 8), OutlineDark);
                    }
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = emission ? "TVL_EmissivePanels" : "TVL_SteelPanels", wrapMode = TextureWrapMode.Repeat };
            tex.SetPixels32(c.Pixels); tex.Apply(true, true);
            return tex;
        }

        private static Vector2Int[] Scaled(float scale, params (int x, int y)[] points)
        {
            var result = new Vector2Int[points.Length];
            for (int i = 0; i < points.Length; i++) result[i] = new Vector2Int(Scaled(points[i].x * scale), Scaled(points[i].y * scale));
            return result;
        }
        private static int Scaled(int v) => v;
        private static int Scaled(float v) => Mathf.RoundToInt(v);
    }
}
