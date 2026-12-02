$ErrorActionPreference = 'Stop'

$code = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class MurimM4OrgAssetPipeline
{
    public struct Pose
    {
        public float PelvisY, PelvisX;
        public float TorsoDeg, HeadDeg, ArmLDeg, ArmRDeg, WpnDeg, LegLDeg, LegRDeg, SashDeg;
        public bool DrawSlash;
        public Color SlashCol;
        public float SlashDeg;
        public bool HeavyRing;
    }

    public class OrgSpec
    {
        public string Id;
        public string DisplayName;
        public bool IsCult;
        public float RMul, GMul, BMul;
        public Color Accent;
        public float AccentAmt;
        public Color VfxPrimary;
        public Color VfxSecondary;
        public Color CapeCol;
        public string WeaponKind; // azure_jian, plum_sword, taiji_sword, shaolin_staff, needle_fan, bagua_fan, bamboo_staff, blood_saber, twin_daggers, asura_glaive, nether_talisman
        public string HeadKind;   // crown_gold, plum_ribbon, taiji_bun, monk_beads, tang_mask, zhuge_guan, beggar_band, blood_band, shadow_hood, asura_helm, nether_hood
    }

    static Bitmap TintPart(Bitmap src, float rMul, float gMul, float bMul, Color accent, float accentAmt)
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
                byte a = sBuf[i + 3];
                if (a < 8) continue;
                float b = sBuf[i] * bMul, g = sBuf[i + 1] * gMul, r = sBuf[i + 2] * rMul;
                if (accentAmt > 0f && (r > b + 6 || (r + g + b) > 140))
                {
                    r = r * (1f - accentAmt) + accent.R * accentAmt;
                    g = g * (1f - accentAmt) + accent.G * accentAmt;
                    b = b * (1f - accentAmt) + accent.B * accentAmt;
                }
                dBuf[i]     = (byte)Math.Max(0, Math.Min(255, (int)b));
                dBuf[i + 1] = (byte)Math.Max(0, Math.Min(255, (int)g));
                dBuf[i + 2] = (byte)Math.Max(0, Math.Min(255, (int)r));
                dBuf[i + 3] = a;
            }
        }
        Marshal.Copy(dBuf, 0, dData.Scan0, bytes);
        dst.UnlockBits(dData);
        return dst;
    }

    static Bitmap GenNormal(Bitmap src, float strength)
    {
        int w = src.Width, h = src.Height;
        BitmapData sData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] sBuf = new byte[Math.Abs(sData.Stride) * h];
        Marshal.Copy(sData.Scan0, sBuf, 0, sBuf.Length);
        src.UnlockBits(sData);

        float[] ht = new float[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * sData.Stride;
            for (int x = 0; x < w; x++)
            {
                int i = row + x * 4;
                float a = sBuf[i + 3] / 255f;
                float lum = (sBuf[i + 2] * 0.299f + sBuf[i + 1] * 0.587f + sBuf[i] * 0.114f) / 255f;
                ht[y * w + x] = a * (0.45f + 0.55f * lum);
            }
        }

        Bitmap nBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData nData = nBmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] nBuf = new byte[Math.Abs(nData.Stride) * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * nData.Stride;
            int ym = Math.Max(0, y - 1), yp = Math.Min(h - 1, y + 1);
            for (int x = 0; x < w; x++)
            {
                int xm = Math.Max(0, x - 1), xp = Math.Min(w - 1, x + 1);
                float dx = (ht[ym * w + xp] + 2f * ht[y * w + xp] + ht[yp * w + xp]) - (ht[ym * w + xm] + 2f * ht[y * w + xm] + ht[yp * w + xm]);
                float dy = (ht[yp * w + xm] + 2f * ht[yp * w + x] + ht[yp * w + xp]) - (ht[ym * w + xm] + 2f * ht[ym * w + x] + ht[ym * w + xp]);
                float nx = -dx * strength, ny = dy * strength, nz = 1f;
                float inv = 1f / (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                int i = row + x * 4;
                nBuf[i]     = (byte)Math.Max(0, Math.Min(255, (int)((nz * inv * 0.5f + 0.5f) * 255f)));
                nBuf[i + 1] = (byte)Math.Max(0, Math.Min(255, (int)((ny * inv * 0.5f + 0.5f) * 255f)));
                nBuf[i + 2] = (byte)Math.Max(0, Math.Min(255, (int)((nx * inv * 0.5f + 0.5f) * 255f)));
                nBuf[i + 3] = 255;
            }
        }
        Marshal.Copy(nBuf, 0, nData.Scan0, nBuf.Length);
        nBmp.UnlockBits(nData);
        return nBmp;
    }

    static Bitmap PaintOrgWeapon(string kind, Color pCol, Color sCol, Bitmap heroSword)
    {
        if (kind == "azure_jian") return TintPart(heroSword, 0.85f, 1.05f, 1.35f, pCol, 0.35f);
        if (kind == "plum_sword") return TintPart(heroSword, 1.25f, 0.88f, 0.96f, pCol, 0.35f);
        if (kind == "taiji_sword") return TintPart(heroSword, 0.96f, 1.15f, 1.25f, pCol, 0.30f);

        Bitmap w = new Bitmap(160, 360, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(w))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var ink = new Pen(Color.FromArgb(255, 16, 15, 15), 4.5f) { LineJoin = LineJoin.Round };

            if (kind == "shaolin_staff" || kind == "bamboo_staff")
            {
                Color c1 = kind == "bamboo_staff" ? Color.FromArgb(255, 72, 168, 108) : Color.FromArgb(255, 184, 146, 78);
                Color c2 = kind == "bamboo_staff" ? Color.FromArgb(255, 34, 88, 56) : Color.FromArgb(255, 86, 62, 32);
                using (var br = new LinearGradientBrush(new Rectangle(68, 16, 24, 330), c1, c2, 0f))
                {
                    g.FillRectangle(br, 71, 18, 18, 326); g.DrawRectangle(ink, 71, 18, 18, 326);
                }
                for (int y = 60; y <= 300; y += 60)
                    g.FillRectangle(new SolidBrush(sCol), 68, y, 24, 10);
            }
            else if (kind == "needle_fan" || kind == "bagua_fan")
            {
                // Folding Iron/Feather Martial Fan!
                Point[] fan = { new Point(80, 224), new Point(14, 114), new Point(44, 68), new Point(80, 54), new Point(116, 68), new Point(146, 114) };
                using (var br = new LinearGradientBrush(new Rectangle(14, 54, 132, 170), pCol, sCol, 90f))
                    g.FillPolygon(br, fan);
                g.DrawPolygon(ink, fan);
                for (int r = -3; r <= 3; r++) g.DrawLine(new Pen(Color.FromArgb(180, 20, 20, 22), 3f), 80, 220, 80 + r * 20, 84 + Math.Abs(r) * 10);
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 48, 36, 26)), 72, 222, 16, 48);
            }
            else if (kind == "blood_saber")
            {
                using (var br = new LinearGradientBrush(new Rectangle(50, 14, 72, 250), Color.FromArgb(255, 226, 36, 48), Color.FromArgb(255, 26, 10, 14), 40f))
                {
                    Point[] dao = { new Point(72, 256), new Point(66, 116), new Point(90, 16), new Point(120, 68), new Point(108, 174), new Point(92, 256) };
                    g.FillPolygon(br, dao); g.DrawPolygon(ink, dao);
                }
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 188, 136, 62)), 54, 254, 52, 16);
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 42, 14, 18)), 72, 270, 16, 64);
            }
            else if (kind == "twin_daggers")
            {
                using (var br = new LinearGradientBrush(new Rectangle(46, 70, 68, 175), Color.FromArgb(255, 198, 92, 245), Color.FromArgb(255, 32, 18, 46), 45f))
                {
                    Point[] dag = { new Point(78, 64), new Point(102, 132), new Point(88, 240), new Point(68, 240), new Point(58, 136) };
                    g.FillPolygon(br, dag); g.DrawPolygon(ink, dag);
                }
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 28, 18, 36)), 72, 240, 16, 62);
            }
            else if (kind == "asura_glaive")
            {
                // Massive Heavy Asura War Glaive!
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 62, 34, 24)), 72, 152, 16, 196); g.DrawRectangle(ink, 72, 152, 16, 196);
                using (var br = new LinearGradientBrush(new Rectangle(40, 12, 104, 152), Color.FromArgb(255, 255, 136, 36), Color.FromArgb(255, 86, 36, 22), 30f))
                {
                    Point[] glv = { new Point(70, 156), new Point(60, 64), new Point(94, 12), new Point(138, 52), new Point(128, 126), new Point(94, 156) };
                    g.FillPolygon(br, glv); g.DrawPolygon(ink, glv);
                }
            }
            else // nether_talisman
            {
                using (var br = new LinearGradientBrush(new Rectangle(44, 34, 72, 186), Color.FromArgb(255, 68, 212, 82), Color.FromArgb(255, 58, 18, 102), 90f))
                {
                    g.FillRectangle(br, 48, 38, 64, 180); g.DrawRectangle(ink, 48, 38, 64, 180);
                    g.DrawEllipse(new Pen(Color.FromArgb(240, 182, 255, 174), 5f), 62, 78, 36, 36);
                    g.DrawLine(new Pen(Color.FromArgb(240, 182, 255, 174), 5f), 80, 118, 80, 194);
                }
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 26, 18, 34)), 74, 218, 12, 114);
            }
        }
        return w;
    }

    static Bitmap BuildOrgHead(Bitmap baseHead, OrgSpec o)
    {
        Bitmap head = new Bitmap(320, 320, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(head))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);
            g.DrawImage(baseHead, 60, 84, 198, 206);
            var ink = new Pen(Color.FromArgb(255, 16, 15, 15), 4f) { LineJoin = LineJoin.Round };

            if (o.HeadKind == "crown_gold" || o.HeadKind == "zhuge_guan" || o.HeadKind == "taiji_bun")
            {
                using (var br = new SolidBrush(o.VfxPrimary))
                {
                    Point[] gCap = { new Point(112, 126), new Point(120, 88), new Point(164, 88), new Point(170, 126) };
                    g.FillPolygon(br, gCap); g.DrawPolygon(ink, gCap);
                    g.DrawLine(new Pen(o.VfxSecondary, 4.5f), 94, 104, 190, 98);
                }
            }
            else if (o.HeadKind == "tang_mask" || o.HeadKind == "shadow_hood" || o.HeadKind == "nether_hood")
            {
                // Sleek assassin lower face mask + faction trim!
                using (var mBr = new SolidBrush(Color.FromArgb(255, 24, 20, 30)))
                {
                    Point[] mask = { new Point(136, 204), new Point(236, 198), new Point(228, 256), new Point(192, 276), new Point(148, 252) };
                    g.FillPolygon(mBr, mask); g.DrawPolygon(ink, mask);
                    g.DrawLine(new Pen(o.VfxPrimary, 4f), 138, 206, 234, 200);
                }
                if (o.HeadKind == "shadow_hood" || o.HeadKind == "nether_hood")
                {
                    g.FillEllipse(new SolidBrush(o.VfxPrimary), 173, 188, 10, 6);
                    g.FillEllipse(new SolidBrush(o.VfxPrimary), 217, 185, 9, 6);
                }
            }
            else if (o.HeadKind == "plum_ribbon" || o.HeadKind == "blood_band" || o.HeadKind == "beggar_band")
            {
                using (var hBr = new SolidBrush(o.VfxPrimary))
                {
                    g.FillPolygon(hBr, new[] { new Point(98, 134), new Point(240, 128), new Point(242, 146), new Point(96, 150) });
                    g.DrawPolygon(ink, new[] { new Point(98, 134), new Point(240, 128), new Point(242, 146), new Point(96, 150) });
                }
            }
            else if (o.HeadKind == "asura_helm")
            {
                // Iron-ember brow plate
                using (var br = new SolidBrush(Color.FromArgb(255, 76, 46, 36)))
                {
                    g.FillRectangle(br, 104, 122, 136, 26); g.DrawRectangle(ink, 104, 122, 136, 26);
                    g.FillPolygon(new SolidBrush(o.VfxPrimary), new[] { new Point(176, 104), new Point(196, 126), new Point(156, 126) });
                }
            }
            else if (o.HeadKind == "monk_beads")
            {
                // Shaolin golden bead necklace below chin
                for (int k = 0; k < 6; k++)
                {
                    g.FillEllipse(new SolidBrush(o.VfxPrimary), 146 + k * 14, 264 + (k % 2) * 4, 14, 14);
                    g.DrawEllipse(ink, 146 + k * 14, 264 + (k % 2) * 4, 14, 14);
                }
            }
        }
        return head;
    }

    static void DrawPartAt(Graphics g, Bitmap bmp, float px, float py, float deg, float ox, float oy, float dw, float dh, bool flipX = false)
    {
        var st = g.Save();
        g.TranslateTransform(px, py);
        g.RotateTransform(deg);
        if (flipX) g.ScaleTransform(-1f, 1f);
        g.DrawImage(bmp, ox, oy, dw, dh);
        g.Restore(st);
    }

    static Bitmap RenderFrame(Dictionary<string, Bitmap> parts, OrgSpec o, Pose p)
    {
        Bitmap bmp = new Bitmap(360, 360, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);

            float cx = 166f + p.PelvisX;
            float gy = 342f;
            float sc = 0.62f;
            float py = gy - 122f * sc + p.PelvisY;

            if (p.HeavyRing)
            {
                using (var pen = new Pen(Color.FromArgb(200, o.VfxPrimary), 6f))
                using (var fill = new SolidBrush(Color.FromArgb(55, o.VfxSecondary)))
                {
                    g.FillEllipse(fill, cx - 126, gy - 44, 252, 56);
                    g.DrawEllipse(pen, cx - 126, gy - 44, 252, 56);
                }
            }

            if (!o.CapeCol.IsEmpty)
            {
                var stC = g.Save();
                g.TranslateTransform(cx - 8 * sc, py - 78 * sc);
                g.RotateTransform(p.TorsoDeg * 0.7f + p.SashDeg * 0.4f);
                using (var cBr = new LinearGradientBrush(new Rectangle(-130, 0, 150, 210), o.CapeCol, Color.FromArgb(255, o.CapeCol.R / 3, o.CapeCol.G / 3, o.CapeCol.B / 3), 80f))
                    g.FillPolygon(cBr, new[] { new PointF(-12 * sc, -6 * sc), new PointF(28 * sc, 0), new PointF(-22 * sc, 215 * sc), new PointF(-115 * sc, 165 * sc) });
                g.Restore(stC);
            }

            DrawPartAt(g, parts["sash"], cx - 18 * sc, py - 12 * sc, p.SashDeg, -92 * sc, -18 * sc, 145 * sc, 118 * sc, true);
            DrawPartAt(g, parts["leg_dark"], cx - 18 * sc, py + 4 * sc, p.LegLDeg, -36 * sc, -8 * sc, 112 * sc, 156 * sc);
            DrawPartAt(g, parts["leg"], cx + 16 * sc, py + 4 * sc, p.LegRDeg, -36 * sc, -8 * sc, 112 * sc, 156 * sc);
            DrawPartAt(g, parts["skirt"], cx, py - 6 * sc, p.TorsoDeg * 0.35f, -72 * sc, -10 * sc, 144 * sc, 128 * sc);

            var stT = g.Save();
            g.TranslateTransform(cx, py - 8 * sc);
            g.RotateTransform(p.TorsoDeg);
            DrawPartAt(g, parts["arm_l"], 30 * sc, -86 * sc, p.ArmLDeg, -24 * sc, -10 * sc, 84 * sc, 140 * sc, true);
            g.DrawImage(parts["torso"], -64 * sc, -112 * sc, 128 * sc, 124 * sc);
            DrawPartAt(g, parts["head"], 2 * sc, -116 * sc, p.HeadDeg, -78 * sc, -124 * sc, 154 * sc, 154 * sc);

            var stA = g.Save();
            g.TranslateTransform(-30 * sc, -84 * sc);
            g.RotateTransform(p.ArmRDeg);
            DrawPartAt(g, parts["weapon"], 76 * sc, 46 * sc, p.WpnDeg, -42 * sc, -184 * sc, 88 * sc, 224 * sc);
            g.DrawImage(parts["arm_r"], -26 * sc, -12 * sc, 126 * sc, 108 * sc);
            g.Restore(stA);
            g.Restore(stT);

            if (p.DrawSlash)
            {
                var stS = g.Save();
                g.TranslateTransform(cx + 28 * sc, py - 56 * sc);
                g.RotateTransform(p.SlashDeg);
                for (int k = 0; k < 7; k++)
                {
                    float r = 92f + k * 6f;
                    Color col = (k >= 2 && k <= 4) ? Color.FromArgb(235, p.SlashCol) : Color.FromArgb(145, 22, 20, 22);
                    using (var sp = new Pen(col, k == 3 ? 12f : 4.5f) { StartCap = LineCap.Triangle, EndCap = LineCap.Round })
                        g.DrawArc(sp, -r, -r, r * 2, r * 2, -105f, 155f);
                }
                g.Restore(stS);
            }
        }
        return bmp;
    }

    static void PaintCrestAndSkillIcons(string uiDir, OrgSpec o)
    {
        Directory.CreateDirectory(uiDir);
        // 1. Organization Crest Emblem (256x256)
        using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg1 = o.IsCult ? Color.FromArgb(255, 36, 12, 18) : Color.FromArgb(255, 18, 44, 38);
            Color bg2 = Color.FromArgb(255, 14, 14, 16);
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, 256, 256), bg1, bg2, 135f))
                g.FillEllipse(br, 14, 14, 228, 228);
            g.DrawEllipse(new Pen(o.VfxPrimary, 9f), 16, 16, 224, 224);
            g.DrawEllipse(new Pen(o.VfxSecondary, 3.5f), 32, 32, 192, 192);
            // Stylized geometric martial seal inside emblem
            for (int i = 0; i < (o.IsCult ? 6 : 8); i++)
            {
                var st = g.Save(); g.TranslateTransform(128, 128); g.RotateTransform(i * (o.IsCult ? 60f : 45f));
                g.FillPolygon(new SolidBrush(Color.FromArgb(215, o.VfxPrimary)), new[] { new Point(0, -24), new Point(14, -58), new Point(0, -86), new Point(-14, -58) });
                g.Restore(st);
            }
            g.FillEllipse(new SolidBrush(o.VfxSecondary), 106, 106, 44, 44);
            b.Save(Path.Combine(uiDir, "crest_" + o.Id + ".png"), ImageFormat.Png);
        }

        // 2. Skill 1 & Skill 2 Icons (256x256 each)
        for (int s = 1; s <= 2; s++)
        {
            using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color cTop = s == 1 ? Color.FromArgb(255, 32, 30, 34) : Color.FromArgb(255, 42, 24, 36);
                using (var br = new LinearGradientBrush(new Rectangle(8, 8, 240, 240), cTop, Color.FromArgb(255, 14, 14, 16), 135f))
                    g.FillRectangle(br, 8, 8, 240, 240);
                if (s == 1)
                {
                    using (var p = new Pen(o.VfxPrimary, 18f) { StartCap = LineCap.Triangle, EndCap = LineCap.Round })
                        g.DrawArc(p, 34, 34, 188, 188, -145, 165);
                    using (var p2 = new Pen(o.VfxSecondary, 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawLine(p2, 52, 198, 204, 52);
                }
                else
                {
                    // Signature Skill 2: Dynamic concentric burst + cross-slash!
                    using (var p = new Pen(o.VfxPrimary, 14f)) g.DrawEllipse(p, 42, 42, 172, 172);
                    using (var p2 = new Pen(o.VfxSecondary, 14f) { StartCap = LineCap.Triangle, EndCap = LineCap.Round })
                    {
                        g.DrawLine(p2, 44, 204, 212, 48);
                        g.DrawLine(p2, 48, 56, 204, 204);
                    }
                    g.FillEllipse(new SolidBrush(Color.White), 108, 108, 40, 40);
                }
                g.DrawRectangle(new Pen(o.VfxPrimary, 8f), 10, 10, 236, 236);
                g.DrawRectangle(new Pen(Color.FromArgb(160, o.VfxSecondary), 2.5f), 20, 20, 216, 216);
                b.Save(Path.Combine(uiDir, string.Format("icon_s{0}_{1}.png", s, o.Id)), ImageFormat.Png);
            }
        }
    }

    public static void BuildAll11Orgs(string heroDir, string charsRoot, string uiOrgDir, string vfxDir, string audDir)
    {
        var orgs = new[] {
            new OrgSpec { Id="namgung",  DisplayName="Namgung Clan",       IsCult=false, RMul=0.80f, GMul=0.96f, BMul=1.24f, Accent=Color.FromArgb(58,134,255),  AccentAmt=0.38f, VfxPrimary=Color.FromArgb(58,134,255),  VfxSecondary=Color.FromArgb(255,209,102), CapeCol=Color.FromArgb(255,24,54,108),  WeaponKind="azure_jian",     HeadKind="crown_gold" },
            new OrgSpec { Id="mounthua", DisplayName="Mount Hua Sect",     IsCult=false, RMul=1.24f, GMul=1.18f, BMul=1.22f, Accent=Color.FromArgb(232,93,117),  AccentAmt=0.34f, VfxPrimary=Color.FromArgb(232,93,117),  VfxSecondary=Color.FromArgb(255,227,232), CapeCol=Color.Empty,                     WeaponKind="plum_sword",     HeadKind="plum_ribbon" },
            new OrgSpec { Id="wudang",   DisplayName="Wudang Sect",        IsCult=false, RMul=0.86f, GMul=1.06f, BMul=1.22f, Accent=Color.FromArgb(126,200,227), AccentAmt=0.34f, VfxPrimary=Color.FromArgb(126,200,227), VfxSecondary=Color.FromArgb(245,247,250), CapeCol=Color.FromArgb(255,34,62,92),    WeaponKind="taiji_sword",    HeadKind="taiji_bun" },
            new OrgSpec { Id="shaolin",  DisplayName="Shaolin Sect",       IsCult=false, RMul=1.26f, GMul=0.98f, BMul=0.62f, Accent=Color.FromArgb(224,159,62),  AccentAmt=0.45f, VfxPrimary=Color.FromArgb(224,159,62),  VfxSecondary=Color.FromArgb(255,243,176), CapeCol=Color.Empty,                     WeaponKind="shaolin_staff",  HeadKind="monk_beads" },
            new OrgSpec { Id="tang",     DisplayName="Tang Clan",          IsCult=false, RMul=0.72f, GMul=1.10f, BMul=1.08f, Accent=Color.FromArgb(46,196,182),  AccentAmt=0.42f, VfxPrimary=Color.FromArgb(46,196,182),  VfxSecondary=Color.FromArgb(155,93,229),  CapeCol=Color.FromArgb(255,28,74,68),    WeaponKind="needle_fan",     HeadKind="tang_mask" },
            new OrgSpec { Id="zhuge",    DisplayName="Zhuge Clan",         IsCult=false, RMul=1.06f, GMul=1.18f, BMul=1.14f, Accent=Color.FromArgb(100,223,223), AccentAmt=0.36f, VfxPrimary=Color.FromArgb(100,223,223), VfxSecondary=Color.FromArgb(244,211,94),  CapeCol=Color.FromArgb(255,44,88,92),    WeaponKind="bagua_fan",      HeadKind="zhuge_guan" },
            new OrgSpec { Id="beggars",  DisplayName="Beggars' Sect",      IsCult=false, RMul=1.08f, GMul=0.98f, BMul=0.78f, Accent=Color.FromArgb(82,183,136),  AccentAmt=0.34f, VfxPrimary=Color.FromArgb(82,183,136),  VfxSecondary=Color.FromArgb(212,163,115), CapeCol=Color.Empty,                     WeaponKind="bamboo_staff",   HeadKind="beggar_band" },
            new OrgSpec { Id="blood",    DisplayName="Blood Demon Hall",   IsCult=true,  RMul=0.92f, GMul=0.52f, BMul=0.56f, Accent=Color.FromArgb(193,18,31),   AccentAmt=0.50f, VfxPrimary=Color.FromArgb(193,18,31),   VfxSecondary=Color.FromArgb(255,77,109),  CapeCol=Color.FromArgb(255,112,14,22),   WeaponKind="blood_saber",    HeadKind="blood_band" },
            new OrgSpec { Id="shadow",   DisplayName="Shadow Demon Hall",  IsCult=true,  RMul=0.66f, GMul=0.54f, BMul=0.84f, Accent=Color.FromArgb(114,9,183),   AccentAmt=0.48f, VfxPrimary=Color.FromArgb(156,52,235),  VfxSecondary=Color.FromArgb(218,88,204),  CapeCol=Color.FromArgb(255,34,14,54),    WeaponKind="twin_daggers",   HeadKind="shadow_hood" },
            new OrgSpec { Id="asura",    DisplayName="Asura Demon Hall",   IsCult=true,  RMul=1.02f, GMul=0.68f, BMul=0.52f, Accent=Color.FromArgb(255,84,0),    AccentAmt=0.45f, VfxPrimary=Color.FromArgb(255,84,0),    VfxSecondary=Color.FromArgb(255,189,0),   CapeCol=Color.FromArgb(255,96,32,14),    WeaponKind="asura_glaive",   HeadKind="asura_helm" },
            new OrgSpec { Id="nether",   DisplayName="Nether Demon Hall",  IsCult=true,  RMul=0.56f, GMul=0.82f, BMul=0.66f, Accent=Color.FromArgb(56,176,0),    AccentAmt=0.46f, VfxPrimary=Color.FromArgb(56,216,42),   VfxSecondary=Color.FromArgb(128,44,202),  CapeCol=Color.FromArgb(255,18,46,24),    WeaponKind="nether_talisman",HeadKind="nether_hood" }
        };

        using (Bitmap hHead  = new Bitmap(Path.Combine(heroDir, "hero_head.png")))
        using (Bitmap hTorso = new Bitmap(Path.Combine(heroDir, "hero_torso.png")))
        using (Bitmap hSkirt = new Bitmap(Path.Combine(heroDir, "hero_skirt.png")))
        using (Bitmap hSash  = new Bitmap(Path.Combine(heroDir, "hero_sash.png")))
        using (Bitmap hArmL  = new Bitmap(Path.Combine(heroDir, "hero_arm_l.png")))
        using (Bitmap hArmR  = new Bitmap(Path.Combine(heroDir, "hero_arm_r.png")))
        using (Bitmap hLeg   = new Bitmap(Path.Combine(heroDir, "hero_leg.png")))
        using (Bitmap hSword = new Bitmap(Path.Combine(heroDir, "hero_sword.png")))
        {
            foreach (var o in orgs)
            {
                var parts = new Dictionary<string, Bitmap> {
                    { "head",     BuildOrgHead(hHead, o) },
                    { "torso",    TintPart(hTorso, o.RMul, o.GMul, o.BMul, o.Accent, o.AccentAmt) },
                    { "skirt",    TintPart(hSkirt, o.RMul, o.GMul, o.BMul, o.Accent, o.AccentAmt) },
                    { "sash",     TintPart(hSash,  o.RMul, o.GMul, o.BMul, o.VfxPrimary, 0.55f) },
                    { "arm_l",    TintPart(hArmL,  o.RMul * 0.88f, o.GMul * 0.88f, o.BMul * 0.88f, o.Accent, o.AccentAmt * 0.6f) },
                    { "arm_r",    TintPart(hArmR,  o.RMul, o.GMul, o.BMul, o.Accent, o.AccentAmt * 0.6f) },
                    { "leg",      TintPart(hLeg,   o.RMul, o.GMul, o.BMul, o.Accent, o.AccentAmt * 0.4f) },
                    { "leg_dark", TintPart(hLeg,   o.RMul * 0.78f, o.GMul * 0.78f, o.BMul * 0.82f, o.Accent, o.AccentAmt * 0.3f) },
                    { "weapon",   PaintOrgWeapon(o.WeaponKind, o.VfxPrimary, o.VfxSecondary, hSword) }
                };

                string outDir = Path.Combine(charsRoot, "Org_" + o.Id);
                Directory.CreateDirectory(outDir);

                var states = new Dictionary<string, Pose[]> {
                    { "idle", new[] {
                        new Pose { PelvisY=0,  TorsoDeg=-2, HeadDeg=1,  ArmLDeg=10, ArmRDeg=-10, WpnDeg=-22, LegLDeg=-10, LegRDeg=10, SashDeg=-4 },
                        new Pose { PelvisY=-4, TorsoDeg=1,  HeadDeg=-1, ArmLDeg=14, ArmRDeg=-4,  WpnDeg=-16, LegLDeg=-10, LegRDeg=10, SashDeg=6  },
                        new Pose { PelvisY=-6, TorsoDeg=2,  HeadDeg=-2, ArmLDeg=16, ArmRDeg=-2,  WpnDeg=-14, LegLDeg=-10, LegRDeg=10, SashDeg=12 },
                        new Pose { PelvisY=-3, TorsoDeg=0,  HeadDeg=0,  ArmLDeg=12, ArmRDeg=-7,  WpnDeg=-19, LegLDeg=-10, LegRDeg=10, SashDeg=2  }
                    }},
                    { "run", new[] {
                        new Pose { PelvisY=-2,  TorsoDeg=14, HeadDeg=-10, ArmLDeg=-26, ArmRDeg=28, WpnDeg=42, LegLDeg=-32, LegRDeg=34, SashDeg=28 },
                        new Pose { PelvisY=-10, TorsoDeg=12, HeadDeg=-8,  ArmLDeg=-4,  ArmRDeg=14, WpnDeg=34, LegLDeg=-8,  LegRDeg=8,  SashDeg=38 },
                        new Pose { PelvisY=-2,  TorsoDeg=15, HeadDeg=-10, ArmLDeg=28,  ArmRDeg=34, WpnDeg=46, LegLDeg=34,  LegRDeg=-32,SashDeg=30 },
                        new Pose { PelvisY=-10, TorsoDeg=12, HeadDeg=-8,  ArmLDeg=6,   ArmRDeg=18, WpnDeg=36, LegLDeg=8,   LegRDeg=-8, SashDeg=42 }
                    }},
                    { "s1", new[] {
                        new Pose { PelvisY=-6, PelvisX=-14, TorsoDeg=-16, HeadDeg=8,  ArmLDeg=20,  ArmRDeg=-108, WpnDeg=-26, LegLDeg=-22, LegRDeg=20, SashDeg=-14 },
                        new Pose { PelvisY=2,  PelvisX=20,  TorsoDeg=18,  HeadDeg=-10,ArmLDeg=-34, ArmRDeg=-32,  WpnDeg=42,  LegLDeg=-28, LegRDeg=32, SashDeg=42, DrawSlash=true, SlashCol=o.VfxPrimary, SlashDeg=-4f },
                        new Pose { PelvisY=5,  PelvisX=24,  TorsoDeg=22,  HeadDeg=-12,ArmLDeg=-40, ArmRDeg=-8,   WpnDeg=74,  LegLDeg=-24, LegRDeg=36, SashDeg=50, DrawSlash=true, SlashCol=o.VfxPrimary, SlashDeg=12f },
                        new Pose { PelvisY=-1, PelvisX=6,   TorsoDeg=5,   HeadDeg=-3, ArmLDeg=8,   ArmRDeg=-16,  WpnDeg=-10, LegLDeg=-14, LegRDeg=16, SashDeg=12 }
                    }},
                    { "s2", new[] {
                        new Pose { PelvisY=-12,PelvisX=-16, TorsoDeg=-22, HeadDeg=10, ArmLDeg=28,  ArmRDeg=-126, WpnDeg=-38, LegLDeg=-26, LegRDeg=24, SashDeg=-20, HeavyRing=true },
                        new Pose { PelvisY=4,  PelvisX=24,  TorsoDeg=24,  HeadDeg=-14,ArmLDeg=-42, ArmRDeg=-28,  WpnDeg=54,  LegLDeg=-30, LegRDeg=36, SashDeg=54,  HeavyRing=true, DrawSlash=true, SlashCol=o.VfxSecondary, SlashDeg=-16f },
                        new Pose { PelvisY=8,  PelvisX=28,  TorsoDeg=28,  HeadDeg=-16,ArmLDeg=-46, ArmRDeg=4,    WpnDeg=86,  LegLDeg=-26, LegRDeg=40, SashDeg=62,  HeavyRing=true, DrawSlash=true, SlashCol=o.VfxPrimary,   SlashDeg=20f },
                        new Pose { PelvisY=0,  PelvisX=8,   TorsoDeg=6,   HeadDeg=-4, ArmLDeg=10,  ArmRDeg=-14,  WpnDeg=-8,  LegLDeg=-14, LegRDeg=16, SashDeg=16 }
                    }}
                };

                foreach (var kv in states)
                {
                    for (int i = 0; i < kv.Value.Length; i++)
                    {
                        string fPath = Path.Combine(outDir, string.Format("org_{0}_{1}_{2}.png", o.Id, kv.Key, i));
                        using (Bitmap f = RenderFrame(parts, o, kv.Value[i]))
                        {
                            f.Save(fPath, ImageFormat.Png);
                            using (Bitmap n = GenNormal(f, 2.2f)) n.Save(fPath.Replace(".png", "_normal.png"), ImageFormat.Png);
                        }
                    }
                }
                PaintCrestAndSkillIcons(uiOrgDir, o);
                foreach (var kv in parts) kv.Value.Dispose();
            }
        }

        // 3 Persistent 2.5D Ground Zone VFX (Tang Venom Mist, Zhuge Eight Trigrams Array, Nether Corruption!)
        Directory.CreateDirectory(vfxDir);
        PaintZone(Path.Combine(vfxDir, "vfx_zone_venom_mist.png"), Color.FromArgb(255, 46, 196, 182), Color.FromArgb(255, 155, 93, 229), false);
        PaintZone(Path.Combine(vfxDir, "vfx_zone_bagua_array.png"), Color.FromArgb(255, 100, 223, 223), Color.FromArgb(255, 244, 211, 94), true);
        PaintZone(Path.Combine(vfxDir, "vfx_zone_nether_curse.png"), Color.FromArgb(255, 56, 216, 42), Color.FromArgb(255, 118, 28, 192), true);

        // 4 New M4 Audio SFX
        BuildM4Audio(audDir);
    }

    static void PaintZone(string path, Color c1, Color c2, bool bagua)
    {
        using (Bitmap b = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(24, 24, 464, 464);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(95, c1);
                    pgb.SurroundColors = new[] { Color.FromArgb(140, c2) };
                    g.FillPath(pgb, gp);
                }
            }
            g.DrawEllipse(new Pen(Color.FromArgb(235, c1), 10f), 32, 32, 448, 448);
            g.DrawEllipse(new Pen(Color.FromArgb(190, c2), 4f), 64, 64, 384, 384);
            if (bagua)
            {
                for (int i = 0; i < 8; i++)
                {
                    var st = g.Save(); g.TranslateTransform(256, 256); g.RotateTransform(i * 45f);
                    g.DrawLine(new Pen(Color.FromArgb(235, c2), 6f), -26, -206, 26, -206);
                    g.DrawLine(new Pen(Color.FromArgb(235, c1), 4f), -22, -190, 22, -190);
                    g.Restore(st);
                }
            }
            b.Save(path, ImageFormat.Png);
        }
    }

    static void WriteWav(string path, short[] samples, int sr)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var fs = new FileStream(path, FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            int bytes = samples.Length * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + bytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); bw.Write(16);
            bw.Write((short)1); bw.Write((short)1); bw.Write(sr); bw.Write(sr * 2);
            bw.Write((short)2); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(bytes);
            for (int i = 0; i < samples.Length; i++) bw.Write(samples[i]);
        }
    }

    static void BuildM4Audio(string outDir)
    {
        int sr = 44100; var rnd = new Random(404);
        // 1. Heavenly Thunder Slash
        {
            int n = (int)(sr * 0.55); short[] s = new short[n];
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr;
                double v = (Math.Sin(2 * Math.PI * (260 * Math.Exp(-t * 5) + 80) * t) * 0.5 + (rnd.NextDouble() * 2 - 1) * Math.Exp(-t * 14) * 0.65) * Math.Exp(-t * 4.5);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(v * 27000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_thunder_slash.wav"), s, sr);
        }
        // 2. Venom Mist Hiss
        {
            int n = (int)(sr * 0.60); short[] s = new short[n]; double lp = 0;
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr;
                double noise = rnd.NextDouble() * 2 - 1;
                lp = lp + 0.32 * (noise - lp);
                double env = Math.Sin(Math.Min(1.0, t / 0.12) * Math.PI * 0.5) * Math.Exp(-t * 5.0);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)((noise - lp) * env * 22000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_venom_mist.wav"), s, sr);
        }
        // 3. Bagua Formation Array Resonance
        {
            int n = (int)(sr * 0.75); short[] s = new short[n];
            double[] f = { 392.0, 587.33, 783.99 };
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr; double sig = 0;
                for (int k = 0; k < f.Length; k++) sig += Math.Sin(2 * Math.PI * f[k] * t) * Math.Exp(-t * 3.8) * 0.30;
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 24000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_bagua_array.wav"), s, sr);
        }
        // 4. Betrayal Escape Gauntlet War Horn / Alarm
        {
            int n = (int)(sr * 1.15); short[] s = new short[n];
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr;
                double sig = (Math.Sin(2 * Math.PI * 146.8 * t) * 0.5 + Math.Sin(2 * Math.PI * 220.0 * t) * 0.35 + Math.Sin(2 * Math.PI * 293.6 * t) * 0.20) * Math.Sin(Math.Min(1.0, t / 0.18) * Math.PI * 0.5) * Math.Exp(-t * 1.8);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 26000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_betrayal_alarm.wav"), s, sr);
        }
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies @("System.Drawing")
$root = 'd:\Murim-RIse-Repository\Murim-Rise\MurimRise\MurimRiseClient\Assets'
[MurimM4OrgAssetPipeline]::BuildAll11Orgs("$root\Art\Characters\Hero", "$root\Art\Characters", "$root\Art\UI\Organizations", "$root\Art\VFX", "$root\Audio\SFX")
$pngCount = (Get-ChildItem "$root\Art" -Recurse -Filter "*.png").Count
$wavCount = (Get-ChildItem "$root\Audio" -Recurse -Filter "*.wav").Count
Write-Host "=== M4 ALL 11 ORGANIZATIONS ART & AUDIO COMPLETE! Project Total: $pngCount PNGs + $wavCount WAVs ==="
