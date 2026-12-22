using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ghost.EditorTools
{
    /// <summary>Draws the menu backdrop, icons and panel borders used by the UI builder.</summary>
    public static class GhostSpriteGenerator
    {
        const string BgDir = "Assets/Sprites/Backgrounds";
        const string UiDir = "Assets/Sprites/UI";
        const string IconDir = "Assets/Sprites/Icons";

        [MenuItem("Ghost/Regenerate C# UI Sprites")]
        public static void GenerateAllSprites()
        {
            Directory.CreateDirectory(BgDir);
            Directory.CreateDirectory(UiDir);
            Directory.CreateDirectory(IconDir);

            GenerateMenuBackdrop();
            GenerateCorridorStandin();

            // Clean rounded/chamfered 9-slice UI panels (white interior so Image.color tints cleanly)
            SaveNineSliceRounded(Path.Combine(UiDir, "panel_frame.png"), 128, 128, 12f, 2f,
                new Color(1f, 1f, 1f, 0.96f), new Color(0.369f, 0.918f, 0.831f, 0.72f), cornerTicks: true);
            SaveNineSliceRounded(Path.Combine(UiDir, "card_frame.png"), 128, 128, 10f, 2f,
                new Color(1f, 1f, 1f, 0.97f), new Color(0.45f, 0.68f, 0.74f, 0.78f), cornerTicks: false);
            SaveNineSliceRounded(Path.Combine(UiDir, "button_frame.png"), 128, 64, 8f, 2f,
                new Color(1f, 1f, 1f, 0.98f), new Color(0.48f, 0.76f, 0.78f, 0.85f), cornerTicks: false);

            GenerateVignette();
            GenerateScanlines();
            GenerateMeterSprites();
            GenerateAllIcons();

            AssetDatabase.Refresh();
            Debug.Log("[Ghost] Pure C# UI sprites generated in Assets/Sprites/.");
        }

        // BACKDROPS
        static void GenerateMenuBackdrop()
        {
            const int w = 960;
            const int h = 540;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            var random = new System.Random(42);
            // Precompute skyline buildings
            int bCount = 22;
            int[] bx = new int[bCount];
            int[] bw = new int[bCount];
            int[] bh = new int[bCount];
            byte[] bShade = new byte[bCount];
            for (int i = 0; i < bCount; i++)
            {
                bx[i] = i * 46 - 10 + random.Next(-6, 7);
                bw[i] = random.Next(36, 74);
                bh[i] = random.Next(120, 320);
                bShade[i] = (byte)random.Next(10, 20);
            }

            // Base atmospheric gradient + subtle horizon glow
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float horizon = Mathf.Exp(-Mathf.Pow((ny - 0.34f) / 0.28f, 2f));
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float towerGlow = Mathf.Exp(-Mathf.Pow((nx - 0.72f) / 0.24f, 2f) - Mathf.Pow((ny - 0.42f) / 0.32f, 2f));

                    float r = 0.031f + 0.035f * horizon + 0.055f * towerGlow;
                    float g = 0.059f + 0.075f * horizon + 0.165f * towerGlow;
                    float b = 0.078f + 0.095f * horizon + 0.185f * towerGlow;

                    // Subtle grid lines
                    if (x % 48 == 0 || y % 48 == 0)
                    {
                        r += 0.015f;
                        g += 0.035f;
                        b += 0.040f;
                    }

                    // Edge vignette
                    float dx = (nx - 0.5f) * 2f;
                    float dy = (ny - 0.5f) * 2f;
                    float vig = Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy) - 0.62f) * 0.85f);

                    pixels[y * w + x] = ToColor32(r * vig, g * vig, b * vig, 1f);
                }
            }

            // Draw skyline silhouettes + sparse lit office windows
            for (int i = 0; i < bCount; i++)
            {
                int x0 = Mathf.Max(0, bx[i]);
                int x1 = Mathf.Min(w - 1, bx[i] + bw[i]);
                int y1 = Mathf.Min(h - 1, bh[i]);
                byte s = bShade[i];
                var col = new Color32(s, (byte)(s + 10), (byte)(s + 16), 255);
                FillRect(pixels, w, h, x0, 0, x1, y1, col);

                for (int wy = 14; wy < y1 - 12; wy += 12)
                {
                    for (int wx = x0 + 6; wx < x1 - 8; wx += 10)
                    {
                        if (random.NextDouble() < 0.22)
                        {
                            bool gold = random.NextDouble() < 0.22;
                            var win = gold ? new Color32(235, 180, 75, 140) : new Color32(80, 215, 200, 115);
                            BlendRect(pixels, w, h, wx, wy, wx + 5, wy + 3, win);
                        }
                    }
                }
            }

            // Hero Corporate Tower on right (Origin Restricted Office)
            int tx0 = 590, tx1 = 795, ty1 = 465;
            FillRect(pixels, w, h, tx0, 0, tx1, ty1, new Color32(11, 22, 28, 255));
            FillRect(pixels, w, h, tx0 + 14, ty1, tx1 - 14, ty1 + 24, new Color32(15, 29, 36, 255));
            for (int wx = tx0 + 12; wx < tx1 - 12; wx += 16)
                FillRect(pixels, w, h, wx, 0, wx + 1, ty1 - 6, new Color32(28, 56, 66, 160));
            for (int wy = 16; wy < ty1 - 10; wy += 14)
            {
                FillRect(pixels, w, h, tx0 + 6, wy, tx1 - 6, wy + 1, new Color32(24, 48, 58, 150));
                bool restrictedBand = wy >= 285 && wy <= 345;
                for (int wx = tx0 + 15; wx < tx1 - 15; wx += 16)
                {
                    double p = restrictedBand ? 0.65 : 0.16;
                    if (random.NextDouble() < p)
                    {
                        bool gold = random.NextDouble() < 0.20;
                        var win = gold ? new Color32(246, 196, 83, 190) : new Color32(94, 234, 212, 165);
                        BlendRect(pixels, w, h, wx, wy + 3, wx + 10, wy + 10, win);
                    }
                }
            }

            // Rooftop red security beacon
            DrawDisk(pixels, w, h, 692, ty1 + 32, 4.5f, new Color32(248, 113, 113, 255));

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(BgDir, "menu_backdrop.png"), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static void GenerateCorridorStandin()
        {
            const int w = 960;
            const int h = 540;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            int cx = w / 2;
            int cy = h / 2 + 16;
            int ix0 = cx - 135, ix1 = cx + 135;
            int iy0 = cy - 88, iy1 = cy + 88;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Determine region relative to perspective corridor box
                    bool inInner = x >= ix0 && x <= ix1 && y >= iy0 && y <= iy1;
                    float r, g, b;
                    if (inInner)
                    {
                        r = 0.035f; g = 0.065f; b = 0.082f;
                    }
                    else
                    {
                        float d = Mathf.Min(
                            Mathf.Abs(x - cx) / (float)cx,
                            Mathf.Abs(y - cy) / (float)cy);
                        float shade = 0.045f + 0.045f * (1f - d);
                        r = shade * 0.7f;
                        g = shade * 1.15f;
                        b = shade * 1.35f;
                    }
                    pixels[y * w + x] = ToColor32(r, g, b, 1f);
                }
            }

            // Perspective ribs & overhead ceiling strips
            float[] scales = { 0.20f, 0.42f, 0.65f, 0.85f, 1.0f };
            foreach (float s in scales)
            {
                int lx = Mathf.RoundToInt(Mathf.Lerp(0, ix0, s));
                int rx = Mathf.RoundToInt(Mathf.Lerp(w - 1, ix1, s));
                int by = Mathf.RoundToInt(Mathf.Lerp(0, iy0, s));
                int ty = Mathf.RoundToInt(Mathf.Lerp(h - 1, iy1, s));
                DrawBoxOutline(pixels, w, h, lx, by, rx, ty, 2, new Color32(45, 92, 108, 170));
                int barHalf = Mathf.Max(22, (rx - lx) / 6);
                FillRect(pixels, w, h, cx - barHalf, ty - 8, cx + barHalf, ty - 2, new Color32(94, 234, 212, 190));
            }

            // Distant green Exit sign
            FillRect(pixels, w, h, cx - 26, iy1 - 24, cx + 26, iy1 - 10, new Color32(110, 231, 183, 230));

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(BgDir, "corridor_standin.png"), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        // 9-SLICE FRAMES, VIGNETTE, SCANLINES, METER
        static void SaveNineSliceRounded(string filePath, int w, int h, float radius, float border,
            Color fillCol, Color borderCol, bool cornerTicks)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float pxX = Mathf.Abs(x + 0.5f - halfW) - (halfW - radius);
                    float pxY = Mathf.Abs(y + 0.5f - halfH) - (halfH - radius);
                    float qx = Mathf.Max(pxX, 0f);
                    float qy = Mathf.Max(pxY, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(pxX, pxY), 0f) - radius;

                    float outerAlpha = Mathf.Clamp01(0.5f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float borderMix = Mathf.Clamp01((dist + border) / 1.2f);
                    Color c = Color.Lerp(fillCol, borderCol, borderMix);
                    c.a *= outerAlpha;
                    pixels[y * w + x] = c;
                }
            }

            if (cornerTicks)
            {
                Color32 tick = new Color32(94, 234, 212, 240);
                int r = Mathf.RoundToInt(radius);
                FillRect(pixels, w, h, r, h - 4, r + 18, h - 1, tick);
                FillRect(pixels, w, h, w - 1 - r - 18, h - 4, w - 1 - r, h - 1, tick);
                FillRect(pixels, w, h, r, 1, r + 18, 4, tick);
                FillRect(pixels, w, h, w - 1 - r - 18, 1, w - 1 - r, 4, tick);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(filePath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static void GenerateVignette()
        {
            const int s = 256;
            var texture = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color32[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01((d - 0.52f) / 0.65f), 1.7f);
                    pixels[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(UiDir, "vignette_alarm.png"), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static void GenerateScanlines()
        {
            const int s = 64;
            var texture = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                byte a = (y % 4 == 0) ? (byte)18 : (byte)0;
                for (int x = 0; x < s; x++)
                    pixels[y * s + x] = new Color32(255, 255, 255, a);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(UiDir, "scanlines.png"), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static void GenerateMeterSprites()
        {
            const int w = 256, h = 32;
            var bg = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var bgPx = new Color32[w * h];
            FillRect(bgPx, w, h, 0, 0, w - 1, h - 1, new Color32(255, 255, 255, 42));
            DrawBoxOutline(bgPx, w, h, 0, 0, w - 1, h - 1, 2, new Color32(255, 255, 255, 165));
            bg.SetPixels32(bgPx);
            bg.Apply();
            File.WriteAllBytes(Path.Combine(UiDir, "meter_bg.png"), bg.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(bg);

            var fill = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var fillPx = new Color32[w * h];
            for (int x = 0; x < w; x += 16)
                FillRect(fillPx, w, h, x + 1, 3, x + 13, h - 4, new Color32(255, 255, 255, 255));
            fill.SetPixels32(fillPx);
            fill.Apply();
            File.WriteAllBytes(Path.Combine(UiDir, "meter_fill.png"), fill.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(fill);
        }

        // ANTI-ALIASED VECTOR-LIKE C# SDF ICONS (128x128 monochrome white)
        static void GenerateAllIcons()
        {
            SaveIcon("icon_eye.png", (px, s) =>
            {
                DrawArcBand(px, s, 64, 24, 58, 42, 138, 4f);
                DrawArcBand(px, s, 64, 104, 58, 222, 318, 4f);
                DrawRing(px, s, 64, 64, 16f, 4f);
                DrawDisk(px, s, s, 64, 64, 7f, new Color32(255, 255, 255, 255));
            });

            SaveIcon("icon_chance.png", (px, s) =>
            {
                Vector2[] pts = { new(64, 114), new(106, 92), new(98, 42), new(64, 14), new(30, 42), new(22, 92) };
                DrawPolygon(px, s, pts);
            });

            SaveIcon("icon_clock.png", (px, s) =>
            {
                DrawRing(px, s, 64, 64, 44f, 4.5f);
                DrawSegment(px, s, new Vector2(64, 64), new Vector2(64, 94), 4.5f);
                DrawSegment(px, s, new Vector2(64, 64), new Vector2(88, 52), 4.5f);
            });

            SaveIcon("icon_keycard.png", (px, s) =>
            {
                DrawRoundedBoxOutline(px, s, 14, 30, 114, 98, 10f, 4f);
                FillRect(px, s, s, 18, 72, 110, 82, new Color32(255, 255, 255, 255));
                FillRect(px, s, s, 26, 44, 52, 56, new Color32(255, 255, 255, 255));
            });

            SaveIcon("icon_clue.png", (px, s) =>
            {
                DrawBoxOutline(px, s, s, 24, 30, 84, 110, 6, new Color32(255, 255, 255, 255));
                DrawSegment(px, s, new Vector2(38, 86), new Vector2(70, 86), 3.5f);
                DrawSegment(px, s, new Vector2(38, 70), new Vector2(62, 70), 3.5f);
                DrawRing(px, s, 84, 46, 17f, 4f);
                DrawSegment(px, s, new Vector2(96, 34), new Vector2(114, 16), 5f);
            });

            SaveIcon("icon_safe.png", (px, s) =>
            {
                DrawRoundedBoxOutline(px, s, 18, 18, 110, 110, 10f, 4f);
                DrawRing(px, s, 64, 64, 20f, 4f);
                DrawSegment(px, s, new Vector2(64, 38), new Vector2(64, 90), 3f);
                DrawSegment(px, s, new Vector2(38, 64), new Vector2(90, 64), 3f);
            });

            SaveIcon("icon_camera.png", (px, s) =>
            {
                Vector2[] body = { new(22, 62), new(86, 78), new(96, 52), new(32, 36) };
                DrawPolygon(px, s, body);
                DrawSegment(px, s, new Vector2(46, 44), new Vector2(28, 22), 4.5f);
                DrawSegment(px, s, new Vector2(18, 22), new Vector2(42, 22), 4.5f);
            });

            SaveIcon("icon_file.png", (px, s) =>
            {
                DrawSegment(px, s, new Vector2(26, 16), new Vector2(26, 112), 4f);
                DrawSegment(px, s, new Vector2(26, 112), new Vector2(82, 112), 4f);
                DrawSegment(px, s, new Vector2(82, 112), new Vector2(102, 92), 4f);
                DrawSegment(px, s, new Vector2(102, 92), new Vector2(102, 16), 4f);
                DrawSegment(px, s, new Vector2(26, 16), new Vector2(102, 16), 4f);
                FillRect(px, s, s, 38, 56, 90, 74, new Color32(255, 255, 255, 255));
                DrawSegment(px, s, new Vector2(38, 38), new Vector2(88, 38), 3.5f);
            });

            SaveIcon("icon_distraction.png", (px, s) =>
            {
                DrawDisk(px, s, s, 64, 64, 20f, new Color32(255, 255, 255, 255));
                DrawArcBand(px, s, 64, 64, 38f, 35f, 145f, 3.5f);
                DrawArcBand(px, s, 64, 64, 38f, 215f, 325f, 3.5f);
            });

            SaveIcon("icon_ability.png", (px, s) =>
            {
                Vector2[] bolt1 = { new(70, 114), new(30, 56), new(64, 56) };
                Vector2[] bolt2 = { new(56, 14), new(98, 72), new(62, 72) };
                DrawPolygon(px, s, bolt1);
                DrawPolygon(px, s, bolt2);
            });

            SaveIcon("icon_support.png", (px, s) =>
            {
                Vector2[] hex = { new(64, 110), new(104, 87), new(104, 41), new(64, 18), new(24, 41), new(24, 87) };
                for (int i = 0; i < hex.Length; i++)
                    DrawSegment(px, s, hex[i], hex[(i + 1) % hex.Length], 4f);
                DrawSegment(px, s, new Vector2(64, 40), new Vector2(64, 88), 4.5f);
                DrawSegment(px, s, new Vector2(40, 64), new Vector2(88, 64), 4.5f);
            });

            SaveIcon("icon_weapon.png", (px, s) =>
            {
                DrawRing(px, s, 64, 64, 36f, 4f);
                DrawSegment(px, s, new Vector2(64, 14), new Vector2(64, 40), 4f);
                DrawSegment(px, s, new Vector2(64, 88), new Vector2(64, 114), 4f);
                DrawSegment(px, s, new Vector2(14, 64), new Vector2(40, 64), 4f);
                DrawSegment(px, s, new Vector2(88, 64), new Vector2(114, 64), 4f);
                DrawDisk(px, s, s, 64, 64, 6f, new Color32(255, 255, 255, 255));
            });

            SaveIcon("icon_check.png", (px, s) =>
            {
                DrawSegment(px, s, new Vector2(24, 60), new Vector2(52, 32), 6f);
                DrawSegment(px, s, new Vector2(52, 32), new Vector2(104, 94), 6f);
            });

            SaveIcon("icon_exit.png", (px, s) =>
            {
                DrawBoxOutline(px, s, s, 24, 18, 86, 110, 6, new Color32(255, 255, 255, 255));
                DrawSegment(px, s, new Vector2(62, 64), new Vector2(108, 64), 4.5f);
                Vector2[] arrow = { new(96, 80), new(116, 64), new(96, 48) };
                DrawPolygon(px, s, arrow);
            });
        }

        static void SaveIcon(string fileName, Action<Color32[], int> drawer)
        {
            const int s = 128;
            var texture = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color32[s * s];
            drawer(pixels, s);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(IconDir, fileName), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        // C# SDF / RASTER PRIMITIVES
        static Color32 ToColor32(float r, float g, float b, float a)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(b) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
        }

        static void FillRect(Color32[] px, int w, int h, int x0, int y0, int x1, int y1, Color32 col)
        {
            x0 = Mathf.Clamp(x0, 0, w - 1);
            x1 = Mathf.Clamp(x1, 0, w - 1);
            y0 = Mathf.Clamp(y0, 0, h - 1);
            y1 = Mathf.Clamp(y1, 0, h - 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    px[y * w + x] = col;
        }

        static void BlendRect(Color32[] px, int w, int h, int x0, int y0, int x1, int y1, Color32 src)
        {
            x0 = Mathf.Clamp(x0, 0, w - 1);
            x1 = Mathf.Clamp(x1, 0, w - 1);
            y0 = Mathf.Clamp(y0, 0, h - 1);
            y1 = Mathf.Clamp(y1, 0, h - 1);
            float a = src.a / 255f;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Color32 dst = px[y * w + x];
                    px[y * w + x] = new Color32(
                        (byte)(dst.r + (src.r - dst.r) * a),
                        (byte)(dst.g + (src.g - dst.g) * a),
                        (byte)(dst.b + (src.b - dst.b) * a),
                        255);
                }
            }
        }

        static void DrawBoxOutline(Color32[] px, int w, int h, int x0, int y0, int x1, int y1, int t, Color32 col)
        {
            FillRect(px, w, h, x0, y1 - t + 1, x1, y1, col);
            FillRect(px, w, h, x0, y0, x1, y0 + t - 1, col);
            FillRect(px, w, h, x0, y0, x0 + t - 1, y1, col);
            FillRect(px, w, h, x1 - t + 1, y0, x1, y1, col);
        }

        static void DrawRoundedBoxOutline(Color32[] px, int s, int x0, int y0, int x1, int y1, float r, float halfThickness)
        {
            float cx = (x0 + x1) * 0.5f;
            float cy = (y0 + y1) * 0.5f;
            float hw = (x1 - x0) * 0.5f;
            float hh = (y1 - y0) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float pxX = Mathf.Abs(x + 0.5f - cx) - (hw - r);
                    float pxY = Mathf.Abs(y + 0.5f - cy) - (hh - r);
                    float qx = Mathf.Max(pxX, 0f);
                    float qy = Mathf.Max(pxY, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(pxX, pxY), 0f) - r;
                    float a = Mathf.Clamp01(halfThickness - Mathf.Abs(dist));
                    if (a > 0f) PlotMaxAlpha(px, s, x, y, a);
                }
            }
        }

        static void DrawDisk(Color32[] px, int w, int h, float cx, float cy, float radius, Color32 col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 2));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 2));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f) * (col.a / 255f);
                    if (a > 0f)
                    {
                        byte alpha = (byte)Mathf.Max(px[y * w + x].a, Mathf.RoundToInt(a * 255f));
                        px[y * w + x] = new Color32(col.r, col.g, col.b, alpha);
                    }
                }
            }
        }

        static void DrawRing(Color32[] px, int s, float cx, float cy, float radius, float halfThickness)
        {
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(halfThickness - Mathf.Abs(d - radius) + 0.5f);
                    if (a > 0f) PlotMaxAlpha(px, s, x, y, a);
                }
            }
        }

        static void DrawArcBand(Color32[] px, int s, float cx, float cy, float radius, float degStart, float degEnd, float halfThickness)
        {
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float radial = halfThickness - Mathf.Abs(d - radius) + 0.5f;
                    if (radial <= 0f) continue;
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    if (ang >= degStart && ang <= degEnd)
                        PlotMaxAlpha(px, s, x, y, Mathf.Clamp01(radial));
                }
            }
        }

        static void DrawSegment(Color32[] px, int s, Vector2 a, Vector2 b, float halfThickness)
        {
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.0001f, Vector2.Dot(ab, ab));
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                    float d = Vector2.Distance(p, a + ab * t);
                    float alpha = Mathf.Clamp01(halfThickness - d + 0.5f);
                    if (alpha > 0f) PlotMaxAlpha(px, s, x, y, alpha);
                }
            }
        }

        static void DrawPolygon(Color32[] px, int s, Vector2[] pts)
        {
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    if (PointInPolygon(p, pts))
                        PlotMaxAlpha(px, s, x, y, 1f);
                }
            }
            // Anti-aliased edge smoothing
            for (int i = 0; i < pts.Length; i++)
                DrawSegment(px, s, pts[i], pts[(i + 1) % pts.Length], 1.1f);
        }

        static bool PointInPolygon(Vector2 p, Vector2[] pts)
        {
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                if (((pts[i].y > p.y) != (pts[j].y > p.y)) &&
                    (p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y + 0.00001f) + pts[i].x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        static void PlotMaxAlpha(Color32[] px, int s, int x, int y, float alpha)
        {
            byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
            int idx = y * s + x;
            if (a > px[idx].a) px[idx] = new Color32(255, 255, 255, a);
        }
    }
}
