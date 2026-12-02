$ErrorActionPreference = 'Stop'

$code = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class MurimAssetPipeline
{
    // --- Fast Chroma Key + Green Spill Removal ---
    public static Bitmap ChromaKeyGreen(Bitmap src)
    {
        int w = src.Width, h = src.Height;
        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData sData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData dData = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        int bytes = Math.Abs(sData.Stride) * h;
        byte[] sBuf = new byte[bytes];
        byte[] dBuf = new byte[bytes];
        Marshal.Copy(sData.Scan0, sBuf, 0, bytes);
        src.UnlockBits(sData);

        for (int y = 0; y < h; y++)
        {
            int row = y * sData.Stride;
            for (int x = 0; x < w; x++)
            {
                int i = row + x * 4;
                byte b = sBuf[i], g = sBuf[i + 1], r = sBuf[i + 2];
                int maxRB = Math.Max(r, b);
                int gDiff = g - maxRB;

                byte alpha = 255;
                if (g > 100 && gDiff > 42)
                {
                    alpha = 0;
                }
                else if (g > 60 && gDiff > 10)
                {
                    // Smooth anti-aliased edge feathering + aggressive green spill kill
                    float t = (gDiff - 10f) / 32f;
                    t = Math.Max(0f, Math.Min(1f, t));
                    alpha = (byte)(255f * (1f - t));
                    g = (byte)Math.Min(g, maxRB);
                }
                else if (gDiff > 3)
                {
                    // Completely strip residual dark-green chroma fringe on ink outlines
                    g = (byte)Math.Min(g, maxRB);
                }

                dBuf[i]     = b;
                dBuf[i + 1] = g;
                dBuf[i + 2] = r;
                dBuf[i + 3] = alpha;
            }
        }
        Marshal.Copy(dBuf, 0, dData.Scan0, bytes);
        dst.UnlockBits(dData);
        return dst;
    }

    // --- Connected Components Bounding Box Finder ---
    public struct ComponentBox
    {
        public int MinX, MinY, MaxX, MaxY, Area;
        public int Width { get { return MaxX - MinX + 1; } }
        public int Height { get { return MaxY - MinY + 1; } }
        public float CenterX { get { return (MinX + MaxX) * 0.5f; } }
        public float CenterY { get { return (MinY + MaxY) * 0.5f; } }
    }

    public static List<ComponentBox> FindComponents(Bitmap argb, int minArea)
    {
        int w = argb.Width, h = argb.Height;
        BitmapData data = argb.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int bytes = Math.Abs(data.Stride) * h;
        byte[] buf = new byte[bytes];
        Marshal.Copy(data.Scan0, buf, 0, bytes);
        argb.UnlockBits(data);

        bool[] visited = new bool[w * h];
        var boxes = new List<ComponentBox>();
        var q = new Queue<int>();

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int idx = y * w + x;
                if (visited[idx]) continue;
                byte a = buf[y * data.Stride + x * 4 + 3];
                if (a < 32) continue;

                visited[idx] = true;
                q.Enqueue(idx);
                int minX = x, maxX = x, minY = y, maxY = y, area = 0;

                while (q.Count > 0)
                {
                    int cur = q.Dequeue();
                    int cx = cur % w, cy = cur / w;
                    area++;
                    if (cx < minX) minX = cx;
                    if (cx > maxX) maxX = cx;
                    if (cy < minY) minY = cy;
                    if (cy > maxY) maxY = cy;

                    // 4-neighbors
                    int[] nx = { cx - 1, cx + 1, cx, cx };
                    int[] ny = { cy, cy, cy - 1, cy + 1 };
                    for (int k = 0; k < 4; k++)
                    {
                        int tx = nx[k], ty = ny[k];
                        if (tx < 0 || tx >= w || ty < 0 || ty >= h) continue;
                        int tidx = ty * w + tx;
                        if (visited[tidx]) continue;
                        if (buf[ty * data.Stride + tx * 4 + 3] >= 32)
                        {
                            visited[tidx] = true;
                            q.Enqueue(tidx);
                        }
                    }
                }
                if (area >= minArea)
                {
                    boxes.Add(new ComponentBox { MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY, Area = area });
                }
            }
        }
        return boxes;
    }

    public static Bitmap CropPadded(Bitmap src, ComponentBox box, int pad)
    {
        int x0 = Math.Max(0, box.MinX - pad);
        int y0 = Math.Max(0, box.MinY - pad);
        int x1 = Math.Min(src.Width - 1, box.MaxX + pad);
        int y1 = Math.Min(src.Height - 1, box.MaxY + pad);
        int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
        Bitmap outBmp = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(outBmp))
        {
            g.Clear(Color.Transparent);
            g.DrawImage(src, new Rectangle(0, 0, cw, ch), new Rectangle(x0, y0, cw, ch), GraphicsUnit.Pixel);
        }
        return outBmp;
    }

    // --- Tangent-Space Normal Map Generator (Luminance + Silhouette Distance Bevel) ---
    public static Bitmap GenerateNormalMap(Bitmap src, float strength, bool useAlphaBevel)
    {
        int w = src.Width, h = src.Height;
        BitmapData sData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int bytes = Math.Abs(sData.Stride) * h;
        byte[] sBuf = new byte[bytes];
        Marshal.Copy(sData.Scan0, sBuf, 0, bytes);
        src.UnlockBits(sData);

        float[] height = new float[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * sData.Stride;
            for (int x = 0; x < w; x++)
            {
                int i = row + x * 4;
                float a = sBuf[i + 3] / 255f;
                float lum = (sBuf[i + 2] * 0.299f + sBuf[i + 1] * 0.587f + sBuf[i] * 0.114f) / 255f;
                height[y * w + x] = useAlphaBevel ? (a * (0.45f + 0.55f * lum)) : lum;
            }
        }

        // 2-pass box blur on heightfield for smooth rounded sprite lighting
        float[] tmp = new float[w * h];
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sum = 0; int cnt = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int yy = Math.Max(0, Math.Min(h - 1, y + dy));
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = Math.Max(0, Math.Min(w - 1, x + dx));
                            sum += height[yy * w + xx];
                            cnt++;
                        }
                    }
                    tmp[y * w + x] = sum / cnt;
                }
            }
            Array.Copy(tmp, height, height.Length);
        }

        Bitmap nBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData nData = nBmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] nBuf = new byte[Math.Abs(nData.Stride) * h];

        for (int y = 0; y < h; y++)
        {
            int row = y * nData.Stride;
            for (int x = 0; x < w; x++)
            {
                int xm = Math.Max(0, x - 1), xp = Math.Min(w - 1, x + 1);
                int ym = Math.Max(0, y - 1), yp = Math.Min(h - 1, y + 1);

                float tl = height[ym * w + xm], t = height[ym * w + x], tr = height[ym * w + xp];
                float l  = height[y * w + xm],                         r  = height[y * w + xp];
                float bl = height[yp * w + xm], b = height[yp * w + x], br = height[yp * w + xp];

                float dx = (tr + 2f * r + br) - (tl + 2f * l + bl);
                float dy = (bl + 2f * b + br) - (tl + 2f * t + tr);

                float nx = -dx * strength;
                float ny =  dy * strength; // Unity OpenGL-style Y-up normal map
                float nz = 1.0f;
                float invLen = 1.0f / (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                nx *= invLen; ny *= invLen; nz *= invLen;

                int i = row + x * 4;
                nBuf[i]     = (byte)Math.Max(0, Math.Min(255, (int)((nz * 0.5f + 0.5f) * 255f))); // B
                nBuf[i + 1] = (byte)Math.Max(0, Math.Min(255, (int)((ny * 0.5f + 0.5f) * 255f))); // G
                nBuf[i + 2] = (byte)Math.Max(0, Math.Min(255, (int)((nx * 0.5f + 0.5f) * 255f))); // R
                nBuf[i + 3] = 255;
            }
        }
        Marshal.Copy(nBuf, 0, nData.Scan0, nBuf.Length);
        nBmp.UnlockBits(nData);
        return nBmp;
    }

    public static void SaveWithNormal(Bitmap bmp, string outPath, float normalStrength, bool alphaBevel)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        bmp.Save(outPath, ImageFormat.Png);
        string normalPath = Path.Combine(Path.GetDirectoryName(outPath), Path.GetFileNameWithoutExtension(outPath) + "_normal.png");
        using (Bitmap n = GenerateNormalMap(bmp, normalStrength, alphaBevel))
        {
            n.Save(normalPath, ImageFormat.Png);
        }
    }

    // --- Process AI Hero Modular Parts ---
    public static void ProcessHeroModularParts(string rawPath, string outDir)
    {
        Directory.CreateDirectory(outDir);
        using (Bitmap raw = new Bitmap(rawPath))
        using (Bitmap keyed = ChromaKeyGreen(raw))
        {
            var boxes = FindComponents(keyed, 2500);
            int midY = raw.Height / 2;
            var topRow = new List<ComponentBox>();
            var botRow = new List<ComponentBox>();
            foreach (var b in boxes)
            {
                if (b.CenterY < midY) topRow.Add(b);
                else botRow.Add(b);
            }
            topRow.Sort((a, b) => a.CenterX.CompareTo(b.CenterX));
            botRow.Sort((a, b) => a.CenterX.CompareTo(b.CenterX));

            Console.WriteLine("Hero modular parts detected: Top=" + topRow.Count + ", Bot=" + botRow.Count);
            string[] topNames = { "hero_head", "hero_torso", "hero_skirt", "hero_sash" };
            for (int i = 0; i < Math.Min(topNames.Length, topRow.Count); i++)
            {
                using (Bitmap part = CropPadded(keyed, topRow[i], 6))
                {
                    SaveWithNormal(part, Path.Combine(outDir, topNames[i] + ".png"), 2.4f, true);
                }
            }
            // Bottom row: [0]=arm_l, [1]=arm_r, [2]=joined legs (skip), [3]=single clean leg, [4]=sword
            if (botRow.Count >= 5)
            {
                int[] pickIdx = { 0, 1, 3, 4 };
                string[] botNames = { "hero_arm_l", "hero_arm_r", "hero_leg", "hero_sword" };
                for (int i = 0; i < pickIdx.Length; i++)
                {
                    using (Bitmap part = CropPadded(keyed, botRow[pickIdx[i]], 6))
                    {
                        SaveWithNormal(part, Path.Combine(outDir, botNames[i] + ".png"), 2.4f, true);
                    }
                }
            }
            else
            {
                string[] botNames = { "hero_arm_l", "hero_arm_r", "hero_leg", "hero_sword" };
                for (int i = 0; i < Math.Min(botNames.Length, botRow.Count); i++)
                {
                    using (Bitmap part = CropPadded(keyed, botRow[i], 6))
                    {
                        SaveWithNormal(part, Path.Combine(outDir, botNames[i] + ".png"), 2.4f, true);
                    }
                }
            }
        }
    }

    // --- Process AI Bandit 3x4 Frame Sheet ---
    public static void ProcessBanditFrames(string rawPath, string outDir)
    {
        Directory.CreateDirectory(outDir);
        using (Bitmap raw = new Bitmap(rawPath))
        {
            int cols = 4, rows = 3;
            int cellW = raw.Width / cols;
            int cellH = raw.Height / rows;
            int inset = 8; // cleanly eliminates thin grid borders

            var mapping = new object[][] {
                new object[]{0,0,"bandit_idle_0"}, new object[]{0,1,"bandit_idle_1"}, new object[]{0,2,"bandit_idle_2"}, new object[]{0,3,"bandit_idle_3"},
                new object[]{1,0,"bandit_run_0"},  new object[]{1,1,"bandit_run_1"},  new object[]{1,2,"bandit_run_2"},  new object[]{1,3,"bandit_run_3"},
                new object[]{2,0,"bandit_atk_0"},  new object[]{2,2,"bandit_atk_1"},  new object[]{2,3,"bandit_hit_0"}
            };

            foreach (var m in mapping)
            {
                int mr = (int)m[0], mc = (int)m[1]; string mname = (string)m[2];
                Rectangle srcRect = new Rectangle(mc * cellW + inset, mr * cellH + inset, cellW - inset * 2, cellH - inset * 2);
                using (Bitmap cell = new Bitmap(srcRect.Width, srcRect.Height, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(cell))
                        g.DrawImage(raw, new Rectangle(0, 0, cell.Width, cell.Height), srcRect, GraphicsUnit.Pixel);
                    using (Bitmap keyed = ChromaKeyGreen(cell))
                    {
                        // Normalize onto 320x320 bottom-centered frame so foot baseline never jitters!
                        var comps = FindComponents(keyed, 200);
                        Bitmap norm = new Bitmap(320, 320, PixelFormat.Format32bppArgb);
                        using (Graphics g = Graphics.FromImage(norm))
                        {
                            g.Clear(Color.Transparent);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            if (comps.Count > 0)
                            {
                                int minX = int.MaxValue, minY = int.MaxValue, maxX = 0, maxY = 0;
                                foreach (var b in comps)
                                {
                                    if (b.MinX < minX) minX = b.MinX;
                                    if (b.MinY < minY) minY = b.MinY;
                                    if (b.MaxX > maxX) maxX = b.MaxX;
                                    if (b.MaxY > maxY) maxY = b.MaxY;
                                }
                                int bw = maxX - minX + 1, bh = maxY - minY + 1;
                                float scale = Math.Min(280f / bw, 280f / bh);
                                int dw = (int)(bw * scale), dh = (int)(bh * scale);
                                int dx = (320 - dw) / 2;
                                int dy = 304 - dh; // consistent ground foot baseline at y=304
                                g.DrawImage(keyed, new Rectangle(dx, dy, dw, dh), new Rectangle(minX, minY, bw, bh), GraphicsUnit.Pixel);
                            }
                        }
                        SaveWithNormal(norm, Path.Combine(outDir, mname + ".png"), 2.2f, true);
                        norm.Dispose();
                    }
                }
            }
        }
    }

    // --- Recolor/Armor-Grade Modular Body Parts for Gatekeeper Elder Boss + Paint Elder Head & Guandao ---
    static Bitmap ArmorGradePart(Bitmap src, float rMul, float gMul, float bMul, float bronzeBoost)
    {
        int w = src.Width, h = src.Height;
        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = src.GetPixel(x, y);
                if (c.A < 10) { dst.SetPixel(x, y, Color.Transparent); continue; }
                float nr = c.R * rMul;
                float ng = c.G * gMul;
                float nb = c.B * bMul;
                // Enhance warm metallic bronze trim highlights
                if (c.R > c.B + 12)
                {
                    nr += bronzeBoost;
                    ng += bronzeBoost * 0.72f;
                }
                dst.SetPixel(x, y, Color.FromArgb(c.A,
                    Math.Max(0, Math.Min(255, (int)nr)),
                    Math.Max(0, Math.Min(255, (int)ng)),
                    Math.Max(0, Math.Min(255, (int)nb))));
            }
        }
        return dst;
    }

    public static void BuildGatekeeperBossParts(string heroDir, string bossDir, string portraitOutPath)
    {
        Directory.CreateDirectory(bossDir);
        string[] sharedParts = { "torso", "skirt", "sash", "arm_l", "arm_r", "leg" };
        foreach (string p in sharedParts)
        {
            using (Bitmap hp = new Bitmap(Path.Combine(heroDir, "hero_" + p + ".png")))
            using (Bitmap bp = ArmorGradePart(hp, 0.88f, 0.78f, 0.72f, 38f))
            {
                SaveWithNormal(bp, Path.Combine(bossDir, "boss_" + p + ".png"), 2.5f, true);
            }
        }

        // Build Cohesive Manhwa Gatekeeper Master Head:
        // Uses our AAA AI manhwa hero head (aged/shaded slightly + shadowed brow), topped with a weathered ink-bronze Murim Satgat (conical bamboo-iron hat) & dark cloth martial half-mask!
        using (Bitmap srcHead = new Bitmap(Path.Combine(heroDir, "hero_head.png")))
        using (Bitmap head = new Bitmap(360, 320, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(head))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);

            // Draw aged/cooler-toned manhwa head centered beneath hat
            using (Bitmap agedHead = ArmorGradePart(srcHead, 0.90f, 0.84f, 0.80f, 0f))
            {
                g.DrawImage(agedHead, 74, 88, 210, 218);
            }

            // Dark martial cloth lower face-wrap / iron-trimmed half-mask (keeps intense manhwa eyes visible!)
            var inkPen = new Pen(Color.FromArgb(255, 16, 14, 14), 4f) { LineJoin = LineJoin.Round };
            using (var maskBr = new LinearGradientBrush(new Rectangle(150, 198, 120, 88),
                Color.FromArgb(255, 44, 42, 46), Color.FromArgb(255, 20, 18, 22), 70f))
            {
                Point[] mask = {
                    new Point(156, 208), new Point(216, 200), new Point(268, 206),
                    new Point(256, 266), new Point(218, 286), new Point(168, 262)
                };
                g.FillPolygon(maskBr, mask);
                g.DrawPolygon(inkPen, mask);
                // Antique bronze mask rim & chin fold lines
                using (var trimPen = new Pen(Color.FromArgb(230, 184, 138, 68), 3.5f))
                {
                    g.DrawLines(trimPen, new[] { new Point(158, 211), new Point(216, 203), new Point(265, 209) });
                }
                using (var foldPen = new Pen(Color.FromArgb(140, 10, 10, 12), 2.5f))
                {
                    g.DrawLine(foldPen, 174, 234, 254, 232);
                    g.DrawLine(foldPen, 182, 254, 246, 252);
                }
            }

            // Iconic Weathered Bamboo-Iron Murim Gatekeeper Satgat Conical Hat
            using (var hatBr = new LinearGradientBrush(new Rectangle(18, 16, 324, 142),
                Color.FromArgb(255, 106, 92, 68), Color.FromArgb(255, 36, 32, 28), 75f))
            {
                Point[] cone = {
                    new Point(18, 138), new Point(126, 62), new Point(180, 26),
                    new Point(234, 62), new Point(342, 138),
                    new Point(260, 152), new Point(180, 156), new Point(100, 152)
                };
                g.FillPolygon(hatBr, cone);
                // Woven bamboo radial ribs
                using (var ribPen = new Pen(Color.FromArgb(120, 22, 18, 14), 2.5f))
                {
                    for (int r = -5; r <= 5; r++)
                        g.DrawLine(ribPen, 180, 28, 180 + r * 30, 146 - Math.Abs(r) * 2);
                }
                // Cast shadow under brim over brow
                using (var brSh = new SolidBrush(Color.FromArgb(145, 12, 10, 12)))
                    g.FillEllipse(brSh, 88, 136, 184, 26);
                // Antique bronze brim reinforcement + crown finial
                using (var bronzePen = new Pen(Color.FromArgb(235, 192, 146, 72), 5f))
                    g.DrawCurve(bronzePen, new[] { new Point(22, 138), new Point(180, 154), new Point(338, 138) });
                g.DrawPolygon(inkPen, cone);
                g.FillEllipse(new SolidBrush(Color.FromArgb(255, 188, 142, 68)), 168, 16, 24, 18);
                g.DrawEllipse(inkPen, 168, 16, 24, 18);
            }
            // Crimson chin cord tassel
            using (var cordPen = new Pen(Color.FromArgb(235, 168, 36, 38), 3.5f))
                g.DrawBezier(cordPen, 148, 152, 156, 224, 178, 272, 194, 306);

            SaveWithNormal(head, Path.Combine(bossDir, "boss_head.png"), 2.4f, true);
        }

        // Paint Heavy Ringed Iron-Bronze Guandao Polearm
        using (Bitmap wpn = new Bitmap(160, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(wpn))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var inkPen = new Pen(Color.FromArgb(255, 16, 15, 15), 4.5f) { LineJoin = LineJoin.Round };

            // Long dark ironwood shaft
            using (var shaftBr = new LinearGradientBrush(new Rectangle(68, 160, 22, 336), Color.FromArgb(255, 76, 56, 42), Color.FromArgb(255, 36, 26, 20), 0f))
            {
                g.FillRectangle(shaftBr, 70, 170, 18, 326);
                g.DrawRectangle(inkPen, 70, 170, 18, 326);
            }
            // Crimson tassel below guard
            using (var tasBr = new SolidBrush(Color.FromArgb(255, 165, 36, 38)))
            {
                Point[] tas = { new Point(79, 178), new Point(44, 232), new Point(62, 240), new Point(79, 212), new Point(92, 236) };
                g.FillPolygon(tasBr, tas);
                g.DrawPolygon(inkPen, tas);
            }
            // Heavy curved Guandao crescent blade
            using (var bladeBr = new LinearGradientBrush(new Rectangle(50, 14, 96, 170), Color.FromArgb(255, 215, 222, 230), Color.FromArgb(255, 82, 90, 102), 30f))
            {
                Point[] blade = {
                    new Point(70, 172), new Point(66, 76), new Point(88, 18),
                    new Point(128, 44), new Point(124, 118), new Point(96, 172)
                };
                g.FillPolygon(bladeBr, blade);
                g.DrawPolygon(inkPen, blade);
                // Bright honed cutting edge
                using (var edgePen = new Pen(Color.FromArgb(230, 245, 248, 255), 3f))
                    g.DrawLines(edgePen, new[] { new Point(88, 22), new Point(125, 46), new Point(121, 116), new Point(95, 168) });
            }
            // Dragon-bronze collar & butt cap + iron rings
            using (var bronzeBr = new SolidBrush(Color.FromArgb(255, 188, 142, 68)))
            {
                g.FillRectangle(bronzeBr, 58, 164, 42, 16); g.DrawRectangle(inkPen, 58, 164, 42, 16);
                g.FillPolygon(bronzeBr, new[] { new Point(66, 488), new Point(92, 488), new Point(79, 508) });
                g.DrawPolygon(inkPen, new[] { new Point(66, 488), new Point(92, 488), new Point(79, 508) });
                // 2 bronze rings along spine of blade
                g.DrawEllipse(new Pen(Color.FromArgb(255, 210, 165, 86), 4f), 48, 72, 22, 22);
                g.DrawEllipse(new Pen(Color.FromArgb(255, 210, 165, 86), 4f), 46, 106, 22, 22);
            }
            SaveWithNormal(wpn, Path.Combine(bossDir, "boss_polearm.png"), 2.6f, true);
        }

        // Gatekeeper Bust Portrait (512x512 stylized ink-wash manhwa bust)
        Directory.CreateDirectory(Path.GetDirectoryName(portraitOutPath));
        using (Bitmap port = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(port))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 512, 512), Color.FromArgb(255, 42, 48, 56), Color.FromArgb(255, 18, 18, 22), 120f))
                g.FillRectangle(bg, 0, 0, 512, 512);
            // Warm lantern glow from left, cool mist right
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(-80, 140, 360, 360);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(110, 232, 152, 68);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 232, 152, 68) };
                    g.FillPath(pgb, gp);
                }
            }
            // Ink mist swirls
            using (var mistPen = new Pen(Color.FromArgb(45, 12, 14, 18), 34f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(mistPen, -20, 340, 140, 250, 320, 390, 530, 290);
                g.DrawBezier(mistPen, 40, 180, 200, 120, 340, 230, 520, 150);
            }
            // Draw scaled polearm behind shoulder + torso + elder head
            using (Bitmap wpn = new Bitmap(Path.Combine(bossDir, "boss_polearm.png")))
            using (Bitmap torso = new Bitmap(Path.Combine(bossDir, "boss_torso.png")))
            using (Bitmap head = new Bitmap(Path.Combine(bossDir, "boss_head.png")))
            {
                var st = g.Save();
                g.TranslateTransform(360, 240);
                g.RotateTransform(28f);
                g.DrawImage(wpn, -75, -240, 150, 480);
                g.Restore(st);
                g.DrawImage(torso, 92, 272, 328, 286);
                g.DrawImage(head, 68, 24, 376, 334);
            }
            port.Save(portraitOutPath, ImageFormat.Png);
        }
    }

    // --- Procedural Hash / Value Noise ---
    static float Hash(int x, int y, int seed)
    {
        int n = x * 374761393 + y * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
    }

    static float SmoothNoise(float x, float y, int period, int seed)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        float xf = x - xi, yf = y - yi;
        float u = xf * xf * (3f - 2f * xf);
        float v = yf * yf * (3f - 2f * yf);
        int x0 = ((xi % period) + period) % period;
        int x1 = (x0 + 1) % period;
        int y0 = ((yi % period) + period) % period;
        int y1 = (y0 + 1) % period;
        float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed);
        float c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
        return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v;
    }

    static float FbmTileable(float u, float v, int baseFreq, int octaves, int seed)
    {
        float val = 0, amp = 0.5f, freq = baseFreq, norm = 0;
        for (int o = 0; o < octaves; o++)
        {
            val += amp * SmoothNoise(u * freq, v * freq, (int)freq, seed + o * 31);
            norm += amp;
            amp *= 0.5f;
            freq *= 2f;
        }
        return val / norm;
    }

    // --- Seamless Stylized Courtyard Stone Albedo + Normal (Muted Slate & Ink) ---
    public static void BuildArenaStoneTextures(string outDir)
    {
        Directory.CreateDirectory(outDir);
        int sz = 512; // clean crisp tileable courtyard stone repeated across the 3D arena
        Bitmap bmp = new Bitmap(sz, sz, PixelFormat.Format32bppArgb);
        BitmapData data = bmp.LockBits(new Rectangle(0, 0, sz, sz), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[Math.Abs(data.Stride) * sz];

        // Ashlar / staggered flagstone courtyard pattern with organic ink cracks & subtle moss
        int rows = 6, cols = 4;
        for (int y = 0; y < sz; y++)
        {
            float v = y / (float)sz;
            int rowIdx = (int)(v * rows);
            float rowFrac = (v * rows) - rowIdx;
            float xOffset = (rowIdx % 2 == 1) ? 0.5f : 0f;

            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz;
                float n1 = FbmTileable(u, v, 8, 4, 101);
                float n2 = FbmTileable(u, v, 24, 3, 202);
                // Organic warp on mortar seams
                float wu = (u * cols + xOffset + (n1 - 0.5f) * 0.08f);
                int colIdx = ((int)Math.Floor(wu) % cols + cols) % cols;
                float colFrac = wu - (float)Math.Floor(wu);
                float wRowFrac = rowFrac + (n2 - 0.5f) * 0.06f;

                float edgeX = Math.Min(colFrac, 1f - colFrac);
                float edgeY = Math.Min(Math.Max(0f, wRowFrac), Math.Max(0f, 1f - wRowFrac));
                float mortarDist = Math.Min(edgeX * 1.3f, edgeY);

                float stoneSeed = Hash(colIdx, rowIdx, 77);
                float baseTone = 0.24f + stoneSeed * 0.11f + (n1 - 0.5f) * 0.09f + (n2 - 0.5f) * 0.06f;

                float r = baseTone * 0.94f;
                float g = baseTone * 0.98f;
                float b = baseTone * 1.06f; // cool slate ink tint

                // Bevel & dark ink mortar seams with sparse muted moss
                if (mortarDist < 0.055f)
                {
                    float m = mortarDist / 0.055f;
                    float moss = FbmTileable(u, v, 12, 2, 303);
                    float mr = 0.09f, mg = 0.10f + (moss > 0.58f ? 0.08f : 0f), mb = 0.10f;
                    r = mr * (1 - m) + r * m;
                    g = mg * (1 - m) + g * m;
                    b = mb * (1 - m) + b * m;
                }
                else if (mortarDist < 0.09f)
                {
                    // Subtle weathered highlight bevel
                    r += 0.03f; g += 0.032f; b += 0.035f;
                }

                // Ink hairline cracks
                float crack = Math.Abs(FbmTileable(u, v, 16, 3, 404) - 0.5f);
                if (crack < 0.012f)
                {
                    r *= 0.65f; g *= 0.65f; b *= 0.68f;
                }

                int i = y * data.Stride + x * 4;
                buf[i]     = (byte)Math.Max(0, Math.Min(255, (int)(b * 255)));
                buf[i + 1] = (byte)Math.Max(0, Math.Min(255, (int)(g * 255)));
                buf[i + 2] = (byte)Math.Max(0, Math.Min(255, (int)(r * 255)));
                buf[i + 3] = 255;
            }
        }
        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        bmp.UnlockBits(data);
        SaveWithNormal(bmp, Path.Combine(outDir, "tex_arena_stone_albedo.png"), 3.2f, false);
        bmp.Dispose();

        // Weathered Cedar Wood Albedo + Normal for courtyard pillars & trim
        Bitmap wood = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        BitmapData wd = wood.LockBits(new Rectangle(0, 0, 256, 256), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] wbuf = new byte[Math.Abs(wd.Stride) * 256];
        for (int y = 0; y < 256; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                float u = x / 256f, v = y / 256f;
                float grain = FbmTileable(u * 3f, v * 0.5f, 8, 4, 515);
                float ring = (float)(0.5 + 0.5 * Math.Sin((u * 22f + grain * 4f) * Math.PI * 2));
                float t = 0.16f + ring * 0.09f + grain * 0.08f;
                int i = y * wd.Stride + x * 4;
                wbuf[i]     = (byte)(t * 0.72f * 255);
                wbuf[i + 1] = (byte)(t * 0.85f * 255);
                wbuf[i + 2] = (byte)(t * 1.12f * 255);
                wbuf[i + 3] = 255;
            }
        }
        Marshal.Copy(wbuf, 0, wd.Scan0, wbuf.Length);
        wood.UnlockBits(wd);
        SaveWithNormal(wood, Path.Combine(outDir, "tex_wood_weathered_albedo.png"), 2.4f, false);
        wood.Dispose();
    }

    // --- Sumi-e Misty Mountain Panorama Backdrop ---
    public static void BuildMistyMountainBackdrop(string outPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        int w = 1536, h = 768;
        using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Atmospheric twilight slate-ink sky gradient
            using (var sky = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                Color.FromArgb(255, 22, 28, 38), Color.FromArgb(255, 76, 88, 98), 90f))
            {
                var cb = new ColorBlend();
                cb.Colors = new[] {
                    Color.FromArgb(255, 18, 22, 30),
                    Color.FromArgb(255, 42, 52, 64),
                    Color.FromArgb(255, 92, 104, 110),
                    Color.FromArgb(255, 58, 66, 72)
                };
                cb.Positions = new[] { 0f, 0.35f, 0.72f, 1f };
                sky.InterpolationColors = cb;
                g.FillRectangle(sky, 0, 0, w, h);
            }

            // Pale veiled twilight moon behind ink mist
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(w * 0.68f - 140, 60, 280, 280);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(145, 228, 224, 210);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 228, 224, 210) };
                    g.FillPath(pgb, gp);
                }
            }
            g.FillEllipse(new SolidBrush(Color.FromArgb(190, 236, 232, 218)), w * 0.68f - 36, 164, 72, 72);

            // 4 receding sumi-e mountain layers with valley fog between each!
            int[] seeds = { 11, 23, 37, 53 };
            float[] baseY = { 0.44f, 0.56f, 0.68f, 0.80f };
            float[] ampY  = { 0.24f, 0.21f, 0.16f, 0.11f };
            Color[] layerCols = {
                Color.FromArgb(255, 68, 78, 88),
                Color.FromArgb(255, 46, 56, 65),
                Color.FromArgb(255, 30, 38, 44),
                Color.FromArgb(255, 20, 25, 28)
            };

            for (int L = 0; L < 4; L++)
            {
                var pts = new List<PointF>();
                pts.Add(new PointF(-10, h + 10));
                for (int x = 0; x <= w; x += 12)
                {
                    float t = x / (float)w;
                    float ridge = (float)(
                        Math.Sin(t * 7.2 + seeds[L]) * 0.45 +
                        Math.Sin(t * 16.5 + seeds[L] * 2) * 0.30 +
                        Math.Cos(t * 31.0 + seeds[L] * 3) * 0.15 +
                        (Hash(x / 12, L, 99) - 0.5f) * 0.10
                    );
                    float y = h * (baseY[L] - Math.Abs(ridge) * ampY[L]);
                    pts.Add(new PointF(x, y));
                }
                pts.Add(new PointF(w + 10, h + 10));

                using (var br = new LinearGradientBrush(new Rectangle(0, (int)(h * 0.2f), w, (int)(h * 0.8f)),
                    layerCols[L], Color.FromArgb(255, 92, 104, 110), 90f))
                {
                    g.FillPolygon(br, pts.ToArray());
                }

                // Distant pagoda watchtower silhouette on layer 1
                if (L == 1)
                {
                    int px = (int)(w * 0.28f), py = (int)(h * 0.43f);
                    using (var towerBr = new SolidBrush(Color.FromArgb(220, 38, 46, 54)))
                    {
                        g.FillRectangle(towerBr, px - 14, py, 28, 60);
                        g.FillPolygon(towerBr, new[] { new Point(px - 28, py + 8), new Point(px + 28, py + 8), new Point(px, py - 12) });
                        g.FillPolygon(towerBr, new[] { new Point(px - 22, py + 28), new Point(px + 22, py + 28), new Point(px, py + 12) });
                    }
                    // Tiny warm watchtower beacon glow
                    g.FillEllipse(new SolidBrush(Color.FromArgb(200, 245, 178, 86)), px - 3, py + 12, 6, 6);
                }

                // Soft mist band at base of each mountain range
                using (var mist = new LinearGradientBrush(new Rectangle(0, (int)(h * (baseY[L] - 0.04f)), w, (int)(h * 0.18f)),
                    Color.FromArgb(0, 148, 160, 166), Color.FromArgb(L < 3 ? 115 : 80, 138, 150, 156), 90f))
                {
                    g.FillRectangle(mist, 0, h * (baseY[L] - 0.04f), w, h * 0.18f);
                }
            }
            bmp.Save(outPath, ImageFormat.Png);
        }
    }

    // --- Stylized 2.5D Arena Props (Pine Tree, Stone Lantern, Courtyard Banner) ---
    public static void BuildArenaProps(string outDir)
    {
        Directory.CreateDirectory(outDir);
        // 1. Gnarled Misty Pine Tree
        using (Bitmap pine = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(pine))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var inkPen = new Pen(Color.FromArgb(255, 14, 18, 16), 5f) { LineJoin = LineJoin.Round };
            // Gnarled trunk
            using (var trunkBr = new LinearGradientBrush(new Rectangle(180, 160, 120, 340), Color.FromArgb(255, 58, 48, 42), Color.FromArgb(255, 24, 22, 20), 0f))
            {
                Point[] trunk = {
                    new Point(225, 496), new Point(282, 496), new Point(268, 360),
                    new Point(292, 240), new Point(256, 170), new Point(236, 175),
                    new Point(248, 260), new Point(220, 365)
                };
                g.FillPolygon(trunkBr, trunk); g.DrawPolygon(inkPen, trunk);
                // Side branches
                using (var bPen = new Pen(Color.FromArgb(255, 36, 30, 26), 16f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(bPen, 250, 290, 128, 256);
                    g.DrawLine(bPen, 268, 245, 392, 212);
                    g.DrawLine(bPen, 256, 188, 170, 145);
                }
            }
            // Layered organic sumi-e pine needle clusters (scalloped pine tufts instead of flat ovals)
            var rand = new Random(99);
            Point[] centers = {
                new Point(142, 246), new Point(362, 204), new Point(206, 146),
                new Point(296, 102), new Point(236, 62)
            };
            int[] rads = { 84, 90, 96, 88, 76 };
            for (int c = 0; c < centers.Length; c++)
            {
                int cx = centers[c].X, cy = centers[c].Y, rx = rads[c], ry = (int)(rx * 0.44f);
                // Base dark pine mass
                for (int t = 0; t < 16; t++)
                {
                    double a = (t / 16.0) * Math.PI * 2.0;
                    int tx = cx + (int)(Math.Cos(a) * rx * (0.45 + rand.NextDouble() * 0.42));
                    int ty = cy + (int)(Math.Sin(a) * ry * (0.35 + rand.NextDouble() * 0.45));
                    int tr = 24 + rand.Next(20);
                    Color col = (ty < cy) ? Color.FromArgb(255, 58, 92, 78) : Color.FromArgb(255, 24, 42, 36);
                    using (var br = new SolidBrush(col))
                        g.FillEllipse(br, tx - tr, ty - tr * 0.65f, tr * 2, tr * 1.3f);
                }
                // Crisp sumi-e needle strokes along upper crown
                using (var nPen = new Pen(Color.FromArgb(215, 18, 28, 24), 3.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    for (int k = -7; k <= 7; k++)
                    {
                        float nx = cx + k * (rx * 0.12f);
                        float ny = cy - ry * 0.2f + (float)(Math.Abs(k) * 2.5);
                        g.DrawLine(nPen, nx, ny + 18, nx + k * 2.2f, ny - 16);
                    }
                }
            }
            SaveWithNormal(pine, Path.Combine(outDir, "prop_pine_tree.png"), 2.4f, true);
        }

        // 2. Weathered Stone Courtyard Lantern Pillar (warm amber glow!)
        using (Bitmap lan = new Bitmap(256, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(lan))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var inkPen = new Pen(Color.FromArgb(255, 18, 18, 18), 4.5f) { LineJoin = LineJoin.Round };
            using (var stoneBr = new LinearGradientBrush(new Rectangle(60, 100, 136, 400), Color.FromArgb(255, 104, 110, 114), Color.FromArgb(255, 52, 56, 62), 0f))
            {
                // Base pedestal + pillar + upper dish
                g.FillRectangle(stoneBr, 72, 444, 112, 52); g.DrawRectangle(inkPen, 72, 444, 112, 52);
                g.FillRectangle(stoneBr, 104, 240, 48, 206); g.DrawRectangle(inkPen, 104, 240, 48, 206);
                g.FillRectangle(stoneBr, 68, 218, 120, 26); g.DrawRectangle(inkPen, 68, 218, 120, 26);
                // Glowing amber paper lantern chamber
                using (var glow = new LinearGradientBrush(new Rectangle(84, 132, 88, 86), Color.FromArgb(255, 255, 224, 138), Color.FromArgb(255, 232, 138, 42), 90f))
                {
                    g.FillRectangle(glow, 86, 134, 84, 84);
                    g.DrawRectangle(inkPen, 86, 134, 84, 84);
                    // Wooden lattice muntins
                    g.DrawLine(inkPen, 114, 134, 114, 218);
                    g.DrawLine(inkPen, 142, 134, 142, 218);
                    g.DrawLine(inkPen, 86, 176, 170, 176);
                }
                // Curved pagoda stone cap
                Point[] roof = {
                    new Point(32, 138), new Point(80, 96), new Point(128, 72),
                    new Point(176, 96), new Point(224, 138), new Point(188, 138), new Point(68, 138)
                };
                g.FillPolygon(stoneBr, roof); g.DrawPolygon(inkPen, roof);
                g.FillEllipse(stoneBr, 114, 52, 28, 26); g.DrawEllipse(inkPen, 114, 52, 28, 26);
            }
            SaveWithNormal(lan, Path.Combine(outDir, "prop_stone_lantern.png"), 2.5f, true);
        }

        // 3. Quiet Village Weathered Martial Courtyard Banner Stand
        using (Bitmap ban = new Bitmap(256, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(ban))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var inkPen = new Pen(Color.FromArgb(255, 16, 15, 15), 4.5f);
            // Wooden vertical pole & crossbar
            using (var poleBr = new SolidBrush(Color.FromArgb(255, 68, 48, 34)))
            {
                g.FillRectangle(poleBr, 54, 42, 18, 456); g.DrawRectangle(inkPen, 54, 42, 18, 456);
                g.FillRectangle(poleBr, 48, 68, 164, 16); g.DrawRectangle(inkPen, 48, 68, 164, 16);
            }
            // Bronze finial spear tip
            using (var bronzeBr = new SolidBrush(Color.FromArgb(255, 188, 142, 68)))
            {
                Point[] tip = { new Point(63, 10), new Point(76, 44), new Point(50, 44) };
                g.FillPolygon(bronzeBr, tip); g.DrawPolygon(inkPen, tip);
            }
            // Tattered weathered ink & bronze cloth banner
            using (var clothBr = new LinearGradientBrush(new Rectangle(82, 84, 116, 260), Color.FromArgb(255, 52, 48, 44), Color.FromArgb(255, 28, 26, 24), 90f))
            {
                Point[] cloth = {
                    new Point(82, 84), new Point(196, 84), new Point(194, 336),
                    new Point(164, 310), new Point(138, 352), new Point(110, 314), new Point(84, 342)
                };
                g.FillPolygon(clothBr, cloth); g.DrawPolygon(inkPen, cloth);
                // Antique bronze border & emblem circle
                using (var trimPen = new Pen(Color.FromArgb(220, 192, 146, 74), 5f))
                {
                    g.DrawLine(trimPen, 94, 96, 94, 314);
                    g.DrawLine(trimPen, 184, 96, 184, 314);
                    g.DrawEllipse(trimPen, 112, 144, 54, 54);
                    g.DrawLine(trimPen, 139, 132, 139, 212);
                }
            }
            SaveWithNormal(ban, Path.Combine(outDir, "prop_courtyard_banner.png"), 2.2f, true);
        }
    }

    // --- Ink-Wash VFX Pack & Grounding Contact Shadow ---
    public static void BuildVfxTextures(string outDir)
    {
        Directory.CreateDirectory(outDir);

        // 1. Soft Grounding Contact Shadow beneath feet
        using (Bitmap sh = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(sh))
        {
            g.Clear(Color.Transparent);
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(16, 64, 224, 128);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(195, 10, 12, 14);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 10, 12, 14) };
                    pgb.FocusScales = new PointF(0.35f, 0.35f);
                    g.FillPath(pgb, gp);
                }
            }
            sh.Save(Path.Combine(outDir, "vfx_contact_shadow.png"), ImageFormat.Png);
        }

        // 2. Calligraphic Dry-Brush Ink Slash Arc (white+alpha so shader tints dynamically by Realm/Faction!)
        using (Bitmap sl = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(sl))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var rand = new Random(42);
            // Layered dry-brush crescent strokes
            for (int k = 0; k < 22; k++)
            {
                float rad = 148f + k * 4.2f;
                float startA = -128f + (float)(rand.NextDouble() * 14 - 7);
                float sweepA = 192f + (float)(rand.NextDouble() * 24 - 12);
                float thick = (k > 7 && k < 16) ? 14f : 5.5f;
                int alpha = (k > 8 && k < 15) ? 245 : 135;
                using (var p = new Pen(Color.FromArgb(alpha, 255, 252, 245), thick) { StartCap = LineCap.Triangle, EndCap = LineCap.Round })
                {
                    g.DrawArc(p, 256 - rad, 256 - rad, rad * 2, rad * 2, startA, sweepA);
                }
            }
            // Ink splatter droplets trailing off the arc
            for (int d = 0; d < 45; d++)
            {
                double ang = (-120 + rand.NextDouble() * 200) * Math.PI / 180.0;
                double dist = 135 + rand.NextDouble() * 115;
                float dx = (float)(256 + Math.Cos(ang) * dist);
                float dy = (float)(256 + Math.Sin(ang) * dist);
                float sz = (float)(3 + rand.NextDouble() * 11);
                g.FillEllipse(new SolidBrush(Color.FromArgb(200, 255, 255, 255)), dx - sz / 2, dy - sz / 2, sz, sz * 0.7f);
            }
            sl.Save(Path.Combine(outDir, "vfx_ink_slash.png"), ImageFormat.Png);
        }

        // 3. Qi Cultivation Lotus Formation Ring
        using (Bitmap lt = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(lt))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var ringPen = new Pen(Color.FromArgb(235, 255, 248, 224), 7f))
            using (var thinPen = new Pen(Color.FromArgb(180, 255, 248, 224), 3f))
            {
                g.DrawEllipse(ringPen, 44, 44, 424, 424);
                g.DrawEllipse(thinPen, 66, 66, 380, 380);
                g.DrawEllipse(ringPen, 148, 148, 216, 216);
                // 8 Bagua Lotus Petals + Trigram bars
                for (int i = 0; i < 8; i++)
                {
                    var st = g.Save();
                    g.TranslateTransform(256, 256);
                    g.RotateTransform(i * 45f);
                    PointF[] petal = {
                        new PointF(0, -105), new PointF(28, -148),
                        new PointF(0, -206), new PointF(-28, -148)
                    };
                    using (var pBr = new SolidBrush(Color.FromArgb(85, 255, 245, 210)))
                        g.FillPolygon(pBr, petal);
                    g.DrawPolygon(thinPen, petal);
                    // Trigram bar accent
                    g.DrawLine(ringPen, -18, -224, 18, -224);
                    g.Restore(st);
                }
            }
            lt.Save(Path.Combine(outDir, "vfx_qi_lotus.png"), ImageFormat.Png);
        }

        // 4. Parry Spark / Qi Impact Burst
        using (Bitmap sp = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(sp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(24, 24, 208, 208);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(255, 255, 250, 232);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 255, 210, 120) };
                    g.FillPath(pgb, gp);
                }
            }
            for (int i = 0; i < 8; i++)
            {
                var st = g.Save();
                g.TranslateTransform(128, 128);
                g.RotateTransform(i * 45f);
                float len = (i % 2 == 0) ? 118f : 76f;
                PointF[] ray = { new PointF(0, -len), new PointF(10, 0), new PointF(0, len), new PointF(-10, 0) };
                g.FillPolygon(new SolidBrush(Color.FromArgb(230, 255, 255, 255)), ray);
                g.Restore(st);
            }
            sp.Save(Path.Combine(outDir, "vfx_parry_spark.png"), ImageFormat.Png);
        }

        // 5. Boss Telegraph Crimson Ink Warning Circle
        using (Bitmap tc = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(tc))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(28, 28, 456, 456);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(35, 230, 42, 48);
                    pgb.SurroundColors = new[] { Color.FromArgb(145, 220, 28, 36) };
                    g.FillPath(pgb, gp);
                }
            }
            using (var outer = new Pen(Color.FromArgb(245, 255, 58, 62), 14f))
            using (var inner = new Pen(Color.FromArgb(190, 255, 130, 110), 4f) { DashStyle = DashStyle.Dash })
            {
                g.DrawEllipse(outer, 30, 30, 452, 452);
                g.DrawEllipse(inner, 64, 64, 384, 384);
            }
            tc.Save(Path.Combine(outDir, "vfx_telegraph_circle.png"), ImageFormat.Png);
        }

        // 6. Soft Valley Mist Wisp + Ink Ember Particle
        using (Bitmap mw = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(mw))
        {
            g.Clear(Color.Transparent);
            var rand = new Random(7);
            for (int i = 0; i < 6; i++)
            {
                int cx = 80 + rand.Next(96), cy = 88 + rand.Next(80), rx = 68 + rand.Next(44), ry = 44 + rand.Next(32);
                using (var gp = new GraphicsPath())
                {
                    gp.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
                    using (var pgb = new PathGradientBrush(gp))
                    {
                        pgb.CenterColor = Color.FromArgb(75, 210, 222, 228);
                        pgb.SurroundColors = new[] { Color.FromArgb(0, 210, 222, 228) };
                        g.FillPath(pgb, gp);
                    }
                }
            }
            mw.Save(Path.Combine(outDir, "vfx_mist_wisp.png"), ImageFormat.Png);
        }

        using (Bitmap pt = new Bitmap(64, 64, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(pt))
        {
            g.Clear(Color.Transparent);
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(4, 4, 56, 56);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(255, 255, 255, 255);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) };
                    g.FillPath(pgb, gp);
                }
            }
            pt.Save(Path.Combine(outDir, "vfx_ink_particle.png"), ImageFormat.Png);
        }
    }

    // --- Crisp Portrait Mobile UI Icons & Joystick ---
    static void DrawIconFrame(Graphics g, Color bgTop, Color bgBot, Color rim)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 256, 256), bgTop, bgBot, 135f))
            g.FillRectangle(bg, 8, 8, 240, 240);
        using (var p1 = new Pen(rim, 8f))
            g.DrawRectangle(p1, 10, 10, 236, 236);
        using (var p2 = new Pen(Color.FromArgb(140, 245, 220, 168), 2.5f))
            g.DrawRectangle(p2, 20, 20, 216, 216);
    }

    public static void BuildUiIcons(string outDir)
    {
        Directory.CreateDirectory(outDir);

        // 1. Rough-Hewn Slash Icon
        using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            DrawIconFrame(g, Color.FromArgb(255, 42, 40, 38), Color.FromArgb(255, 18, 17, 16), Color.FromArgb(255, 178, 138, 78));
            using (var arcPen = new Pen(Color.FromArgb(235, 235, 194, 118), 18f) { StartCap = LineCap.Triangle, EndCap = LineCap.Round })
                g.DrawArc(arcPen, 34, 42, 188, 188, -145, 165);
            // Diagonal Jian blade
            using (var bladeBr = new LinearGradientBrush(new Rectangle(50, 50, 160, 160), Color.White, Color.FromArgb(255, 130, 140, 152), 45f))
            {
                Point[] blade = { new Point(196, 56), new Point(92, 178), new Point(74, 162), new Point(178, 42) };
                g.FillPolygon(bladeBr, blade);
                g.DrawPolygon(new Pen(Color.Black, 3f), blade);
            }
            g.DrawLine(new Pen(Color.FromArgb(255, 198, 154, 82), 14f), 62, 146, 108, 192);
            g.DrawLine(new Pen(Color.FromArgb(255, 108, 78, 46), 12f), 82, 172, 50, 206);
            b.Save(Path.Combine(outDir, "icon_skill_slash.png"), ImageFormat.Png);
        }

        // 2. Desperate Step (Dash/Dodge) Icon
        using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            DrawIconFrame(g, Color.FromArgb(255, 30, 44, 48), Color.FromArgb(255, 14, 20, 24), Color.FromArgb(255, 142, 176, 162));
            // Wind streaks
            using (var wPen = new Pen(Color.FromArgb(200, 142, 224, 206), 9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(wPen, 36, 92, 160, 92);
                g.DrawLine(wPen, 54, 132, 198, 132);
                g.DrawLine(wPen, 40, 172, 150, 172);
            }
            // Forward leaning arrow-dash chevron
            Point[] chev = { new Point(136, 62), new Point(214, 128), new Point(136, 194), new Point(158, 128) };
            g.FillPolygon(new SolidBrush(Color.FromArgb(245, 228, 248, 240)), chev);
            b.Save(Path.Combine(outDir, "icon_skill_dash.png"), ImageFormat.Png);
        }

        // 3. Timed Parry / Deflect Icon
        using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            DrawIconFrame(g, Color.FromArgb(255, 52, 42, 28), Color.FromArgb(255, 22, 16, 12), Color.FromArgb(255, 228, 178, 84));
            // Crossed blades
            g.DrawLine(new Pen(Color.FromArgb(240, 220, 226, 234), 14f) { StartCap = LineCap.Round, EndCap = LineCap.Round }, 58, 196, 198, 58);
            g.DrawLine(new Pen(Color.FromArgb(220, 225, 72, 68), 14f) { StartCap = LineCap.Round, EndCap = LineCap.Round }, 58, 58, 198, 196);
            // Bright central golden parry spark ring
            g.DrawEllipse(new Pen(Color.FromArgb(255, 255, 224, 122), 8f), 84, 84, 88, 88);
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 255, 250, 225)), 112, 112, 32, 32);
            b.Save(Path.Combine(outDir, "icon_skill_parry.png"), ImageFormat.Png);
        }

        // 4. Refine / Breakthrough Dantian Lotus Seal
        using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            DrawIconFrame(g, Color.FromArgb(255, 48, 38, 22), Color.FromArgb(255, 20, 16, 12), Color.FromArgb(255, 236, 188, 92));
            g.DrawEllipse(new Pen(Color.FromArgb(230, 245, 202, 108), 6f), 44, 44, 168, 168);
            for (int i = 0; i < 8; i++)
            {
                var st = g.Save();
                g.TranslateTransform(128, 128);
                g.RotateTransform(i * 45f);
                PointF[] p = { new PointF(0, -18), new PointF(18, -50), new PointF(0, -82), new PointF(-18, -50) };
                g.FillPolygon(new SolidBrush(Color.FromArgb(220, 242, 198, 98)), p);
                g.Restore(st);
            }
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 112, 236, 198)), 104, 104, 48, 48);
            b.Save(Path.Combine(outDir, "icon_refine_seal.png"), ImageFormat.Png);
        }

        // 5. Floating Joystick Base & Knob
        using (Bitmap jb = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(jb))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            g.FillEllipse(new SolidBrush(Color.FromArgb(72, 26, 24, 22)), 16, 16, 224, 224);
            g.DrawEllipse(new Pen(Color.FromArgb(195, 196, 158, 96), 7f), 18, 18, 220, 220);
            g.DrawEllipse(new Pen(Color.FromArgb(110, 230, 206, 160), 2.5f), 34, 34, 188, 188);
            jb.Save(Path.Combine(outDir, "ui_joystick_base.png"), ImageFormat.Png);
        }

        using (Bitmap jk = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(jk))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var br = new LinearGradientBrush(new Rectangle(12, 12, 104, 104), Color.FromArgb(235, 224, 182, 110), Color.FromArgb(235, 134, 96, 48), 135f))
                g.FillEllipse(br, 14, 14, 100, 100);
            g.DrawEllipse(new Pen(Color.FromArgb(245, 42, 32, 20), 5f), 14, 14, 100, 100);
            g.DrawEllipse(new Pen(Color.FromArgb(200, 255, 240, 202), 3f), 32, 32, 64, 64);
            jk.Save(Path.Combine(outDir, "ui_joystick_knob.png"), ImageFormat.Png);
        }
    }

    // --- Synthesized Martial Arts WAV SFX Generator (16-bit 44.1kHz Mono PCM) ---
    static void WriteWav(string path, short[] samples, int sampleRate)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var fs = new FileStream(path, FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            int dataBytes = samples.Length * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);
            for (int i = 0; i < samples.Length; i++) bw.Write(samples[i]);
        }
    }

    public static void BuildAudioSfx(string outDir)
    {
        int sr = 44100;
        var rand = new Random(1337);

        // 1. Sword Slash (whoosh + crisp steel shimmer)
        {
            int n = (int)(sr * 0.28);
            short[] s = new short[n];
            double lp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double env = Math.Sin(Math.Min(1.0, t / 0.04) * Math.PI * 0.5) * Math.Exp(-t * 14.0);
                double noise = rand.NextDouble() * 2.0 - 1.0;
                double alpha = 0.08 + 0.35 * Math.Exp(-t * 10.0);
                lp = lp + alpha * (noise - lp);
                double steel = Math.Sin(2 * Math.PI * (2400 - t * 3200) * t) * 0.22 * Math.Exp(-t * 22.0);
                double v = (lp * 0.95 + steel) * env;
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(v * 26000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_sword_slash.wav"), s, sr);
        }

        // 2. Hit Impact (low punch + dry transient)
        {
            int n = (int)(sr * 0.22);
            short[] s = new short[n];
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double freq = 150 * Math.Exp(-t * 22.0) + 48;
                double thud = Math.Sin(2 * Math.PI * freq * t) * Math.Exp(-t * 20.0);
                double snap = (rand.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 65.0) * 0.55;
                double v = (thud * 0.85 + snap);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(v * 28000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_hit_impact.wav"), s, sr);
        }

        // 3. Perfect Parry (resonant steel-on-steel bell clang!)
        {
            int n = (int)(sr * 0.55);
            short[] s = new short[n];
            double[] freqs = { 1320, 2110, 3190, 4480 };
            double[] amps  = { 0.45, 0.35, 0.22, 0.14 };
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double sig = 0;
                for (int k = 0; k < freqs.Length; k++)
                    sig += Math.Sin(2 * Math.PI * freqs[k] * t) * amps[k] * Math.Exp(-t * (6.5 + k * 2.8));
                sig += (rand.NextDouble() * 2 - 1) * Math.Exp(-t * 80.0) * 0.45;
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 26000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_perfect_parry.wav"), s, sr);
        }

        // 4. Dash Whoosh
        {
            int n = (int)(sr * 0.22);
            short[] s = new short[n];
            double lp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double env = Math.Sin((t / 0.22) * Math.PI);
                double noise = rand.NextDouble() * 2.0 - 1.0;
                lp = lp + 0.16 * (noise - lp);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(lp * env * 22000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_dash_whoosh.wav"), s, sr);
        }

        // 5. Qi Refine (pentatonic jade chime)
        {
            int n = (int)(sr * 0.70);
            short[] s = new short[n];
            double[] notes = { 523.25, 659.25, 783.99, 1046.50 };
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double sig = 0;
                for (int k = 0; k < notes.Length; k++)
                {
                    double dt = t - k * 0.08;
                    if (dt > 0)
                        sig += (Math.Sin(2 * Math.PI * notes[k] * dt) + 0.3 * Math.Sin(4 * Math.PI * notes[k] * dt)) * Math.Exp(-dt * 6.5) * 0.32;
                }
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 25000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_qi_refine.wav"), s, sr);
        }

        // 6. Breakthrough Temple Gong + Qi Shimmer
        {
            int n = (int)(sr * 1.45);
            short[] s = new short[n];
            double[] partials = { 110, 165, 224, 338, 492, 740 };
            double[] weights  = { 0.48, 0.32, 0.24, 0.16, 0.10, 0.06 };
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double sig = 0;
                for (int k = 0; k < partials.Length; k++)
                    sig += Math.Sin(2 * Math.PI * partials[k] * t + 0.4 * Math.Sin(4.5 * t)) * weights[k] * Math.Exp(-t * (1.8 + k * 0.55));
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 26000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_breakthrough_gong.wav"), s, sr);
        }

        // 7. Boss Telegraph Warning Pulse
        {
            int n = (int)(sr * 0.35);
            short[] s = new short[n];
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double sig = (Math.Sin(2 * Math.PI * 310 * t) * 0.55 + Math.Sin(2 * Math.PI * 465 * t) * 0.35) * Math.Exp(-t * 9.0);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 22000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_telegraph_warn.wav"), s, sr);
        }
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies @("System.Drawing")

$artRoot = 'd:\MurimRise\MurimRiseClient\Assets\Art'
$audRoot = 'd:\MurimRise\MurimRiseClient\Assets\Audio\SFX'

# 1. Convert AI Hero Portrait to PNG in Assets/Art/Portraits
New-Item -ItemType Directory -Force -Path "$artRoot\Portraits" | Out-Null
$heroPort = [System.Drawing.Image]::FromFile('d:\MurimRise\ArtRaw\portrait_hero_quiet_village.jpg')
$heroPort.Save("$artRoot\Portraits\portrait_hero_quiet_village.png", [System.Drawing.Imaging.ImageFormat]::Png)
$heroPort.Dispose()
Write-Host "Saved Hero Bust Portrait PNG."

# 2. Extract AI Hero Modular Parts + Normal Maps
[MurimAssetPipeline]::ProcessHeroModularParts('d:\MurimRise\ArtRaw\hero_modular_parts.jpg', "$artRoot\Characters\Hero")
Write-Host "Extracted Hero Modular Skeletal Parts + Normal Maps."

# 3. Extract AI Bandit Scout 3x4 Frame Sheet + Normal Maps
[MurimAssetPipeline]::ProcessBanditFrames('d:\MurimRise\ArtRaw\mob_bandit_anim_sheet.jpg', "$artRoot\Characters\Bandit")
Write-Host "Extracted Bandit Scout Animation Frames + Normal Maps."

# 4. Build Village Gatekeeper Boss Modular Parts + Portrait + Normal Maps
[MurimAssetPipeline]::BuildGatekeeperBossParts("$artRoot\Characters\Hero", "$artRoot\Characters\GatekeeperBoss", "$artRoot\Portraits\portrait_boss_gatekeeper.png")
Write-Host "Built Gatekeeper Boss Modular Parts, Normal Maps, and Bust Portrait."

# 5. Build Quiet Village Arena Stone/Wood Textures, Misty Mountain Backdrop, and 2.5D Props
[MurimAssetPipeline]::BuildArenaStoneTextures("$artRoot\Arena")
[MurimAssetPipeline]::BuildMistyMountainBackdrop("$artRoot\Arena\bg_quiet_village_mountains.png")
[MurimAssetPipeline]::BuildArenaProps("$artRoot\Arena")
Write-Host "Built Quiet Village 3D Arena Textures, Backdrop, and Props."

# 6. Build Ink-Wash VFX Pack & UI Icons
[MurimAssetPipeline]::BuildVfxTextures("$artRoot\VFX")
[MurimAssetPipeline]::BuildUiIcons("$artRoot\UI")
Write-Host "Built Ink-Wash VFX Pack and Portrait UI Icons."

# 7. Synthesize Procedural Martial Arts Audio SFX
[MurimAssetPipeline]::BuildAudioSfx($audRoot)
Write-Host "Synthesized 7 Martial Arts Audio WAV SFX."

# Summary count
$pngCount = (Get-ChildItem "$artRoot" -Recurse -Filter "*.png").Count
$wavCount = (Get-ChildItem "$audRoot" -Recurse -Filter "*.wav").Count
Write-Host "=== ASSET PIPELINE COMPLETE: $pngCount PNG assets + $wavCount WAV audio SFX ==="
