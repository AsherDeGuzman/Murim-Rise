$ErrorActionPreference = 'Stop'

$code = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class MurimM2AssetPipeline
{
    public struct Pose
    {
        public float PelvisY, PelvisX;
        public float TorsoDeg, HeadDeg, ArmLDeg, ArmRDeg, WpnDeg, LegLDeg, LegRDeg, SashDeg;
        public float ScaleX, ScaleY;
        public bool DrawSlashArc;
        public Color SlashColor;
        public float SlashAngle;
        public bool DrawQiLotus;
        public Color QiColor;
    }

    public class CharacterTheme
    {
        public string FolderName;
        public string Prefix;
        public float RMul = 1f, GMul = 1f, BMul = 1f;
        public Color AccentTint = Color.Empty;
        public float AccentStrength = 0f;
        public float BodyScale = 1.0f;
        public float WidthScale = 1.0f;
        public string HeadAccessory; // "none", "satgat", "hood_cult", "bandana_poison", "chief_crown", "elder_beard", "orthodox_cap"
        public string WeaponType;    // "jian", "knives", "iron_club", "chief_saber", "blood_saber", "elder_staff", "jade_sword", "cult_talisman"
        public Color CapeColor = Color.Empty;
        public Color EyeGlow = Color.Empty;
    }

    // --- Fast Regrade & Tint Helper ---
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
                float b = sBuf[i] * bMul;
                float g = sBuf[i + 1] * gMul;
                float r = sBuf[i + 2] * rMul;
                if (accentAmt > 0f && (r > b + 8 || (r + g + b) > 150))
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

    // --- Fast Sobel Tangent-Space Normal Map ---
    public static Bitmap GenerateNormalMap(Bitmap src, float strength)
    {
        int w = src.Width, h = src.Height;
        BitmapData sData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int bytes = Math.Abs(sData.Stride) * h;
        byte[] sBuf = new byte[bytes];
        Marshal.Copy(sData.Scan0, sBuf, 0, bytes);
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

    static void SaveFrameWithNormal(Bitmap bmp, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        bmp.Save(path, ImageFormat.Png);
        string nPath = path.Replace(".png", "_normal.png");
        using (Bitmap n = GenerateNormalMap(bmp, 2.2f)) n.Save(nPath, ImageFormat.Png);
    }

    // --- Paint Distinct Martial Weapons (120x320 crisp ink-lined weapons) ---
    static Bitmap PaintWeapon(string weaponType, Bitmap heroSword)
    {
        if (weaponType == "jian") return (Bitmap)heroSword.Clone();

        Bitmap w = new Bitmap(160, 360, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(w))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var ink = new Pen(Color.FromArgb(255, 16, 15, 15), 4.5f) { LineJoin = LineJoin.Round };

            if (weaponType == "knives")
            {
                // Twin curved Tang/Bandit poison throwing daggers
                using (var bBr = new LinearGradientBrush(new Rectangle(50, 70, 60, 170), Color.FromArgb(255, 130, 232, 198), Color.FromArgb(255, 52, 64, 68), 60f))
                {
                    Point[] blade = { new Point(78, 72), new Point(98, 128), new Point(90, 236), new Point(68, 236), new Point(62, 138) };
                    g.FillPolygon(bBr, blade); g.DrawPolygon(ink, blade);
                }
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 122, 46, 138)), 64, 236, 30, 14);
                g.DrawRectangle(ink, 64, 236, 30, 14);
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 38, 34, 40)), 72, 250, 14, 52);
                g.DrawRectangle(ink, 72, 250, 14, 52);
            }
            else if (weaponType == "iron_club")
            {
                // Heavy Iron-Studded Highway Bruiser War Club
                using (var cBr = new LinearGradientBrush(new Rectangle(46, 34, 68, 240), Color.FromArgb(255, 92, 96, 104), Color.FromArgb(255, 34, 36, 40), 0f))
                {
                    Point[] club = { new Point(56, 42), new Point(104, 42), new Point(92, 246), new Point(68, 246) };
                    g.FillPolygon(cBr, club); g.DrawPolygon(ink, club);
                }
                // Iron bands & studs
                using (var bBr = new SolidBrush(Color.FromArgb(255, 165, 130, 72)))
                {
                    for (int y = 64; y <= 184; y += 38)
                    {
                        g.FillRectangle(bBr, 54, y, 52, 12); g.DrawRectangle(ink, 54, y, 52, 12);
                        g.FillEllipse(Brushes.Silver, 46, y + 1, 12, 10);
                        g.FillEllipse(Brushes.Silver, 102, y + 1, 12, 10);
                    }
                }
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 72, 48, 32)), 71, 246, 18, 74);
                g.DrawRectangle(ink, 71, 246, 18, 74);
            }
            else if (weaponType == "chief_saber")
            {
                // Heavy Twin-Notched Executioner Broad-Dao Saber (Bandit Chief!)
                using (var bBr = new LinearGradientBrush(new Rectangle(46, 18, 86, 250), Color.FromArgb(255, 224, 228, 234), Color.FromArgb(255, 78, 82, 92), 25f))
                {
                    Point[] dao = {
                        new Point(74, 254), new Point(64, 148), new Point(56, 76), new Point(84, 18),
                        new Point(122, 54), new Point(108, 82), new Point(124, 106), new Point(106, 134),
                        new Point(112, 206), new Point(94, 254)
                    };
                    g.FillPolygon(bBr, dao); g.DrawPolygon(ink, dao);
                }
                // Crimson cloth grip & bronze ring pommel
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 186, 136, 62)), 54, 250, 52, 18); g.DrawRectangle(ink, 54, 250, 52, 18);
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 148, 28, 32)), 71, 268, 18, 60); g.DrawRectangle(ink, 71, 268, 18, 60);
                g.DrawEllipse(new Pen(Color.FromArgb(255, 204, 156, 74), 6f), 64, 326, 32, 26);
            }
            else if (weaponType == "blood_saber")
            {
                // Heavenly Demon Cult Obsidian-Crimson Blood-Ink Saber!
                using (var bBr = new LinearGradientBrush(new Rectangle(50, 14, 72, 246), Color.FromArgb(255, 232, 46, 56), Color.FromArgb(255, 28, 18, 24), 45f))
                {
                    Point[] blade = {
                        new Point(74, 256), new Point(68, 118), new Point(88, 16),
                        new Point(116, 66), new Point(104, 168), new Point(92, 256)
                    };
                    g.FillPolygon(bBr, blade); g.DrawPolygon(ink, blade);
                    using (var glow = new Pen(Color.FromArgb(230, 255, 96, 108), 4f))
                        g.DrawLines(glow, new[] { new Point(88, 22), new Point(112, 68), new Point(101, 168) });
                }
                g.FillPolygon(new SolidBrush(Color.FromArgb(255, 52, 20, 26)), new[] { new Point(46, 256), new Point(114, 256), new Point(98, 272), new Point(62, 272) });
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 24, 18, 22)), 73, 272, 14, 62);
            }
            else if (weaponType == "elder_staff")
            {
                // Gnarled Walking Staff with Hanging Herb Gourd (Village Elder)
                using (var sBr = new SolidBrush(Color.FromArgb(255, 112, 82, 54)))
                {
                    g.FillRectangle(sBr, 74, 24, 14, 324); g.DrawRectangle(ink, 74, 24, 14, 324);
                }
                // Warm antique herb gourd tied near top
                using (var gBr = new LinearGradientBrush(new Rectangle(86, 56, 42, 68), Color.FromArgb(255, 212, 164, 88), Color.FromArgb(255, 134, 90, 42), 60f))
                {
                    g.FillEllipse(gBr, 92, 58, 24, 26); g.DrawEllipse(ink, 92, 58, 24, 26);
                    g.FillEllipse(gBr, 86, 80, 36, 40); g.DrawEllipse(ink, 86, 80, 36, 40);
                }
            }
            else if (weaponType == "jade_sword")
            {
                // Orthodox Alliance Jade & Gold Ceremonial Jian
                using (Bitmap js = TintPart(heroSword, 0.92f, 1.18f, 1.12f, Color.FromArgb(94, 209, 178), 0.35f))
                {
                    g.DrawImage(js, 24, 10, 112, 340);
                }
            }
            else // cult_talisman
            {
                // Glowing Obsidian & Crimson Cult Banner / Talisman Fan
                using (var fBr = new LinearGradientBrush(new Rectangle(40, 40, 80, 210), Color.FromArgb(255, 162, 24, 34), Color.FromArgb(255, 22, 16, 22), 90f))
                {
                    g.FillRectangle(fBr, 50, 46, 60, 180); g.DrawRectangle(ink, 50, 46, 60, 180);
                    g.DrawEllipse(new Pen(Color.FromArgb(235, 240, 72, 78), 4f), 62, 86, 36, 36);
                }
                g.FillRectangle(new SolidBrush(Color.FromArgb(255, 36, 24, 28)), 74, 226, 12, 110);
            }
        }
        return w;
    }

    // --- Paint Head Accessory Over Real Manhwa Head ---
    static Bitmap BuildThemedHead(Bitmap baseHeroHead, CharacterTheme th)
    {
        Bitmap head = new Bitmap(320, 320, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(head))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);

            using (Bitmap tinted = TintPart(baseHeroHead, th.RMul, th.GMul, th.BMul, Color.Empty, 0f))
                g.DrawImage(tinted, 60, 84, 198, 206);

            var ink = new Pen(Color.FromArgb(255, 16, 15, 15), 4f) { LineJoin = LineJoin.Round };

            if (th.HeadAccessory == "bandana_poison")
            {
                // Dark plum-jade assassin bandana & lower face cloth
                using (var mBr = new SolidBrush(Color.FromArgb(255, 42, 34, 56)))
                {
                    Point[] mask = { new Point(132, 198), new Point(236, 192), new Point(226, 252), new Point(192, 272), new Point(144, 248) };
                    g.FillPolygon(mBr, mask); g.DrawPolygon(ink, mask);
                    g.DrawLine(new Pen(Color.FromArgb(220, 62, 212, 182), 4f), 134, 200, 234, 194);
                }
                // Trailing plum headband
                using (var hBr = new SolidBrush(Color.FromArgb(255, 134, 42, 92)))
                {
                    g.FillRectangle(hBr, 98, 128, 146, 20); g.DrawRectangle(ink, 98, 128, 146, 20);
                }
            }
            else if (th.HeadAccessory == "chief_crown")
            {
                // Crimson warlord headband + rugged iron cheek scar + beard trim
                using (var hBr = new SolidBrush(Color.FromArgb(255, 178, 28, 32)))
                {
                    g.FillPolygon(hBr, new[] { new Point(94, 134), new Point(242, 126), new Point(244, 150), new Point(92, 154) });
                    g.DrawPolygon(ink, new[] { new Point(94, 134), new Point(242, 126), new Point(244, 150), new Point(92, 154) });
                }
                // Iron forehead plate
                using (var pBr = new SolidBrush(Color.FromArgb(255, 188, 142, 68)))
                {
                    g.FillRectangle(pBr, 174, 122, 46, 28); g.DrawRectangle(ink, 174, 122, 46, 28);
                }
                // Rugged dark jaw stubble/beard accent
                using (var bBr = new SolidBrush(Color.FromArgb(235, 34, 30, 32)))
                {
                    Point[] jaw = { new Point(146, 224), new Point(172, 250), new Point(214, 258), new Point(236, 226), new Point(226, 274), new Point(182, 286), new Point(144, 258) };
                    g.FillPolygon(bBr, jaw); g.DrawPolygon(ink, jaw);
                }
            }
            else if (th.HeadAccessory == "hood_cult")
            {
                // Sleek curved Obsidian & Crimson Heavenly Demon Cult hooded cowl hugging the hair crown
                using (var hBr = new LinearGradientBrush(new Rectangle(64, 72, 198, 130), Color.FromArgb(255, 36, 26, 40), Color.FromArgb(255, 14, 10, 16), 90f))
                {
                    Point[] cowl = {
                        new Point(64, 178), new Point(78, 108), new Point(142, 82),
                        new Point(220, 88), new Point(256, 138), new Point(216, 128),
                        new Point(148, 128), new Point(108, 184)
                    };
                    g.FillClosedCurve(hBr, cowl, FillMode.Winding, 0.35f);
                    g.DrawClosedCurve(ink, cowl, 0.35f, FillMode.Winding);
                    using (var crPen = new Pen(Color.FromArgb(235, 214, 38, 48), 4.5f))
                        g.DrawCurve(crPen, new[] { new Point(250, 136), new Point(218, 92), new Point(142, 86), new Point(82, 114) });
                }
                // Lower crimson-trimmed obsidian mask
                using (var mBr = new SolidBrush(Color.FromArgb(255, 22, 16, 22)))
                {
                    Point[] mask = { new Point(136, 206), new Point(236, 200), new Point(228, 258), new Point(192, 278), new Point(148, 254) };
                    g.FillPolygon(mBr, mask); g.DrawPolygon(ink, mask);
                    g.DrawLine(new Pen(Color.FromArgb(240, 224, 42, 52), 3.5f), 138, 208, 234, 202);
                }
                // Piercing crimson Qi iris gleam aligned directly on the eyes!
                g.FillEllipse(new SolidBrush(Color.FromArgb(225, 255, 58, 66)), 173, 188, 11, 7);
                g.FillEllipse(new SolidBrush(Color.FromArgb(225, 255, 58, 66)), 217, 185, 10, 7);
            }
            else if (th.HeadAccessory == "orthodox_cap")
            {
                // Orthodox Alliance Jade & Gold Topknot Crown (Guan) seated cleanly on his tied bun!
                using (var jBr = new LinearGradientBrush(new Rectangle(106, 86, 68, 44), Color.FromArgb(255, 86, 204, 174), Color.FromArgb(255, 28, 92, 76), 90f))
                {
                    Point[] cap = { new Point(112, 126), new Point(120, 88), new Point(164, 88), new Point(170, 126) };
                    g.FillPolygon(jBr, cap); g.DrawPolygon(ink, cap);
                    g.DrawRectangle(new Pen(Color.FromArgb(255, 222, 182, 86), 4.5f), 116, 114, 50, 11);
                    g.DrawLine(new Pen(Color.FromArgb(255, 236, 194, 92), 4.5f), 94, 106, 188, 98);
                }
            }
            else if (th.HeadAccessory == "elder_beard")
            {
                // Subtle feathered silver-grey scholar goatee/beard + dark ink-bronze conical sage hat
                using (var bBr = new LinearGradientBrush(new Rectangle(154, 218, 80, 74), Color.FromArgb(240, 218, 222, 226), Color.FromArgb(240, 126, 132, 140), 90f))
                {
                    Point[] beard = { new Point(158, 226), new Point(196, 232), new Point(232, 222), new Point(216, 276), new Point(194, 294), new Point(168, 268) };
                    g.FillClosedCurve(bBr, beard, FillMode.Winding, 0.35f);
                    g.DrawClosedCurve(ink, beard, 0.35f, FillMode.Winding);
                }
                // Conical bamboo-cloth sage hat (Satgat silhouette matching Gatekeeper aesthetic)
                using (var hatBr = new LinearGradientBrush(new Rectangle(30, 32, 260, 118), Color.FromArgb(255, 118, 98, 72), Color.FromArgb(255, 44, 38, 32), 80f))
                {
                    Point[] cone = { new Point(26, 126), new Point(160, 44), new Point(294, 126), new Point(160, 140) };
                    g.FillPolygon(hatBr, cone); g.DrawPolygon(ink, cone);
                    g.DrawCurve(new Pen(Color.FromArgb(230, 198, 152, 78), 4.5f), new[] { new Point(30, 126), new Point(160, 138), new Point(290, 126) });
                }
            }
        }
        return head;
    }

    // --- Kinematic 2D Sprite Renderer: Renders ONE Crisp 360x360 Frame from Real Manhwa Parts ---
    static void DrawPartAt(Graphics g, Bitmap bmp, float pivotX, float pivotY, float deg, float drawOffX, float drawOffY, float drawW, float drawH, bool flipX = false)
    {
        var st = g.Save();
        g.TranslateTransform(pivotX, pivotY);
        g.RotateTransform(deg);
        if (flipX) g.ScaleTransform(-1f, 1f);
        g.DrawImage(bmp, drawOffX, drawOffY, drawW, drawH);
        g.Restore(st);
    }

    static Bitmap RenderArticulatedFrame(Dictionary<string, Bitmap> parts, CharacterTheme th, Pose p)
    {
        int sz = 360;
        Bitmap frame = new Bitmap(sz, sz, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(frame))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);

            float cx = 166f + p.PelvisX;
            float baseGroundY = 342f; // Consistent foot baseline filling 360x360 cleanly!
            float sc = 0.62f * th.BodyScale;
            float sx = sc * th.WidthScale * (p.ScaleX > 0 ? p.ScaleX : 1f);
            float sy = sc * (p.ScaleY > 0 ? p.ScaleY : 1f);
            float pelvisY = baseGroundY - 122f * sy + p.PelvisY;

            // Optional Meditation Qi Lotus beneath character
            if (p.DrawQiLotus)
            {
                using (var pen = new Pen(Color.FromArgb(215, p.QiColor), 5f))
                using (var fill = new SolidBrush(Color.FromArgb(65, p.QiColor)))
                {
                    g.FillEllipse(fill, cx - 108, baseGroundY - 36, 216, 48);
                    g.DrawEllipse(pen, cx - 108, baseGroundY - 36, 216, 48);
                    g.DrawEllipse(pen, cx - 72, baseGroundY - 26, 144, 30);
                }
            }

            // Optional Flowing Back Mantle / Warlord Cape
            if (!th.CapeColor.IsEmpty)
            {
                var stC = g.Save();
                g.TranslateTransform(cx - 8 * sx, pelvisY - 78 * sy);
                g.RotateTransform(p.TorsoDeg * 0.8f + p.SashDeg * 0.5f);
                using (var cBr = new LinearGradientBrush(new Rectangle(-130, 0, 150, 210), th.CapeColor, Color.FromArgb(255, th.CapeColor.R / 3, th.CapeColor.G / 3, th.CapeColor.B / 3), 80f))
                using (var ink = new Pen(Color.FromArgb(255, 16, 14, 14), 3.5f))
                {
                    PointF[] cape = {
                        new PointF(-12 * sx, -6 * sy), new PointF(28 * sx, 0),
                        new PointF(-22 * sx, 225 * sy), new PointF(-96 * sx, 208 * sy),
                        new PointF(-128 * sx, 160 * sy)
                    };
                    g.FillPolygon(cBr, cape); g.DrawPolygon(ink, cape);
                }
                g.Restore(stC);
            }

            // 1. Back Sash
            DrawPartAt(g, parts["sash"], cx - 18 * sx, pelvisY - 12 * sy, p.SashDeg, -92 * sx, -18 * sy, 145 * sx, 118 * sy, true);

            // 2. Back Leg (LegL)
            DrawPartAt(g, parts["leg_dark"], cx - 18 * sx, pelvisY + 4 * sy, p.LegLDeg, -36 * sx, -8 * sy, 112 * sx, 156 * sy, false);

            // 3. Front Leg (LegR)
            DrawPartAt(g, parts["leg"], cx + 16 * sx, pelvisY + 4 * sy, p.LegRDeg, -36 * sx, -8 * sy, 112 * sx, 156 * sy, false);

            // 4. Split Skirt
            DrawPartAt(g, parts["skirt"], cx, pelvisY - 6 * sy, p.TorsoDeg * 0.35f, -72 * sx, -10 * sy, 144 * sx, 128 * sy, false);

            // Torso local transform
            var stT = g.Save();
            g.TranslateTransform(cx, pelvisY - 8 * sy);
            g.RotateTransform(p.TorsoDeg);

            // 5. Back Arm (ArmL)
            DrawPartAt(g, parts["arm_l"], 30 * sx, -86 * sy, p.ArmLDeg, -24 * sx, -10 * sy, 84 * sx, 140 * sy, true);

            // 6. Torso Tunic
            g.DrawImage(parts["torso"], -64 * sx, -112 * sy, 128 * sx, 124 * sy);

            // 7. Head (4.5-head stylized heroic manhwa proportion!)
            DrawPartAt(g, parts["head"], 2 * sx, -116 * sy, p.HeadDeg, -78 * sx, -124 * sy, 154 * sx, 154 * sy, false);

            // 8. Front Weapon Arm (ArmR) + Articulated Weapon!
            var stA = g.Save();
            g.TranslateTransform(-30 * sx, -84 * sy);
            g.RotateTransform(p.ArmRDeg);
            // Weapon held at hand offset
            DrawPartAt(g, parts["weapon"], 76 * sx, 46 * sy, p.WpnDeg, -42 * sx, -184 * sy, 88 * sx, 224 * sy, false);
            g.DrawImage(parts["arm_r"], -26 * sx, -12 * sy, 126 * sx, 108 * sy);
            g.Restore(stA);

            g.Restore(stT);

            // 9. Optional Dry-Brush Motion Slash Smear baked right into Attack/Skill frames!
            if (p.DrawSlashArc)
            {
                var stS = g.Save();
                g.TranslateTransform(cx + 28 * sx, pelvisY - 56 * sy);
                g.RotateTransform(p.SlashAngle);
                for (int k = 0; k < 7; k++)
                {
                    float r = 92f + k * 6f;
                    Color col = (k >= 2 && k <= 4) ? Color.FromArgb(235, p.SlashColor) : Color.FromArgb(145, 22, 20, 22);
                    using (var sp = new Pen(col, k == 3 ? 11f : 4.5f) { StartCap = LineCap.Triangle, EndCap = LineCap.Round })
                        g.DrawArc(sp, -r, -r, r * 2, r * 2, -105f, 155f);
                }
                g.Restore(stS);
            }
        }
        return frame;
    }

    // --- Standard Martial Arts Frame Sequences ---
    static Pose[] MakeIdleFrames(bool calmNpc)
    {
        float amp = calmNpc ? 0.55f : 1.0f;
        return new[] {
            new Pose { PelvisY = 0,       TorsoDeg = -2 * amp, HeadDeg = 1,  ArmLDeg = 10, ArmRDeg = -10, WpnDeg = -22, LegLDeg = -10, LegRDeg = 10, SashDeg = -4 },
            new Pose { PelvisY = -4 * amp,TorsoDeg = 1 * amp,  HeadDeg = -1, ArmLDeg = 14, ArmRDeg = -4,  WpnDeg = -16, LegLDeg = -10, LegRDeg = 10, SashDeg = 6  },
            new Pose { PelvisY = -6 * amp,TorsoDeg = 2 * amp,  HeadDeg = -2, ArmLDeg = 16, ArmRDeg = -2,  WpnDeg = -14, LegLDeg = -10, LegRDeg = 10, SashDeg = 12 },
            new Pose { PelvisY = -3 * amp,TorsoDeg = 0,        HeadDeg = 0,  ArmLDeg = 12, ArmRDeg = -7,  WpnDeg = -19, LegLDeg = -10, LegRDeg = 10, SashDeg = 2  }
        };
    }

    static Pose[] MakeRunFrames()
    {
        return new[] {
            new Pose { PelvisY = -2, TorsoDeg = 14, HeadDeg = -10, ArmLDeg = -26, ArmRDeg = 28, WpnDeg = 42, LegLDeg = -32, LegRDeg = 34, SashDeg = 28 },
            new Pose { PelvisY = -10,TorsoDeg = 12, HeadDeg = -8,  ArmLDeg = -4,  ArmRDeg = 14, WpnDeg = 34, LegLDeg = -8,  LegRDeg = 8,  SashDeg = 38 },
            new Pose { PelvisY = -2, TorsoDeg = 15, HeadDeg = -10, ArmLDeg = 28,  ArmRDeg = 34, WpnDeg = 46, LegLDeg = 34,  LegRDeg = -32,SashDeg = 30 },
            new Pose { PelvisY = -10,TorsoDeg = 12, HeadDeg = -8,  ArmLDeg = 6,   ArmRDeg = 18, WpnDeg = 36, LegLDeg = 8,   LegRDeg = -8, SashDeg = 42 }
        };
    }

    static Pose[] MakeAttackFrames(Color slashColor, bool heavySlam)
    {
        float slam = heavySlam ? 1.25f : 1.0f;
        return new[] {
            // Frame 0: High overhead martial windup coil (negative deg = raised forward/up in GDI+)
            new Pose { PelvisY = -8 * slam, PelvisX = -16, TorsoDeg = -16 * slam, HeadDeg = 8, ArmLDeg = 22, ArmRDeg = -112, WpnDeg = -28, LegLDeg = -22, LegRDeg = 20, SashDeg = -14 },
            // Frame 1: Explosive forward horizontal/diagonal slash right into the dry-brush ink arc!
            new Pose { PelvisY = 2, PelvisX = 20, TorsoDeg = 18 * slam, HeadDeg = -10, ArmLDeg = -34, ArmRDeg = -32, WpnDeg = 42, LegLDeg = -28, LegRDeg = 32, SashDeg = 42, DrawSlashArc = true, SlashColor = slashColor, SlashAngle = heavySlam ? 22f : -4f },
            // Frame 2: Full extended follow-through cleave
            new Pose { PelvisY = 6, PelvisX = 24, TorsoDeg = 22 * slam, HeadDeg = -12, ArmLDeg = -40, ArmRDeg = -8, WpnDeg = 74, LegLDeg = -24, LegRDeg = 36, SashDeg = 50, DrawSlashArc = true, SlashColor = slashColor, SlashAngle = heavySlam ? 34f : 12f },
            // Frame 3: Crisp stance recovery
            new Pose { PelvisY = -1, PelvisX = 6, TorsoDeg = 5, HeadDeg = -3, ArmLDeg = 8, ArmRDeg = -16, WpnDeg = -10, LegLDeg = -14, LegRDeg = 16, SashDeg = 12 }
        };
    }

    static Pose[] MakeHitFrames()
    {
        return new[] {
            new Pose { PelvisY = -4, PelvisX = -18, TorsoDeg = -24, HeadDeg = -18, ArmLDeg = -34, ArmRDeg = 42, WpnDeg = 32, LegLDeg = -18, LegRDeg = 26, SashDeg = -28 },
            new Pose { PelvisY = 14, PelvisX = -26, TorsoDeg = -42, HeadDeg = -24, ArmLDeg = -48, ArmRDeg = 58, WpnDeg = 46, LegLDeg = -28, LegRDeg = 44, SashDeg = -42 }
        };
    }

    static Dictionary<string, Bitmap> LoadThemedParts(string heroDir, CharacterTheme th)
    {
        var d = new Dictionary<string, Bitmap>();
        using (Bitmap hHead  = new Bitmap(Path.Combine(heroDir, "hero_head.png")))
        using (Bitmap hTorso = new Bitmap(Path.Combine(heroDir, "hero_torso.png")))
        using (Bitmap hSkirt = new Bitmap(Path.Combine(heroDir, "hero_skirt.png")))
        using (Bitmap hSash  = new Bitmap(Path.Combine(heroDir, "hero_sash.png")))
        using (Bitmap hArmL  = new Bitmap(Path.Combine(heroDir, "hero_arm_l.png")))
        using (Bitmap hArmR  = new Bitmap(Path.Combine(heroDir, "hero_arm_r.png")))
        using (Bitmap hLeg   = new Bitmap(Path.Combine(heroDir, "hero_leg.png")))
        using (Bitmap hSword = new Bitmap(Path.Combine(heroDir, "hero_sword.png")))
        {
            d["head"]     = BuildThemedHead(hHead, th);
            d["torso"]    = TintPart(hTorso, th.RMul, th.GMul, th.BMul, th.AccentTint, th.AccentStrength);
            d["skirt"]    = TintPart(hSkirt, th.RMul, th.GMul, th.BMul, th.AccentTint, th.AccentStrength);
            d["sash"]     = TintPart(hSash,  th.RMul, th.GMul, th.BMul, th.AccentTint, th.AccentStrength * 1.4f);
            d["arm_l"]    = TintPart(hArmL,  th.RMul * 0.88f, th.GMul * 0.88f, th.BMul * 0.88f, th.AccentTint, th.AccentStrength * 0.6f);
            d["arm_r"]    = TintPart(hArmR,  th.RMul, th.GMul, th.BMul, th.AccentTint, th.AccentStrength * 0.6f);
            d["leg"]      = TintPart(hLeg,   th.RMul, th.GMul, th.BMul, th.AccentTint, th.AccentStrength * 0.4f);
            d["leg_dark"] = TintPart(hLeg,   th.RMul * 0.78f, th.GMul * 0.78f, th.BMul * 0.82f, th.AccentTint, th.AccentStrength * 0.3f);
            d["weapon"]   = PaintWeapon(th.WeaponType, hSword);
        }
        return d;
    }

    static void DisposeParts(Dictionary<string, Bitmap> d)
    {
        foreach (var kv in d) kv.Value.Dispose();
    }

    static void PaintBustPortrait(Dictionary<string, Bitmap> parts, CharacterTheme th, Color bgTop, Color bgBot, Color rimGlow, string outPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        using (Bitmap port = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(port))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 512, 512), bgTop, bgBot, 130f))
                g.FillRectangle(bg, 0, 0, 512, 512);
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(-60, 120, 380, 380);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(125, rimGlow);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, rimGlow) };
                    g.FillPath(pgb, gp);
                }
            }
            // Ink mist ribbons
            using (var mPen = new Pen(Color.FromArgb(48, 10, 10, 14), 38f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(mPen, -20, 350, 160, 260, 320, 400, 530, 300);
                g.DrawBezier(mPen, 30, 170, 200, 110, 350, 220, 520, 140);
            }
            var stW = g.Save();
            g.TranslateTransform(366, 250);
            g.RotateTransform(26f);
            g.DrawImage(parts["weapon"], -72, -230, 148, 440);
            g.Restore(stW);

            // Draw sleeves cleanly (back sleeve behind torso, front sleeve overlapping armhole!)
            g.DrawImage(parts["arm_r"], 300, 308, 190, 240);
            g.DrawImage(parts["torso"], 88, 268, 336, 294);
            g.DrawImage(parts["arm_l"], 54, 300, 168, 258);
            g.DrawImage(parts["head"], 74, 24, 364, 364);
            port.Save(outPath, ImageFormat.Png);
        }
    }

    public static void BuildAllM2CharactersAndFrames(string heroDir, string charsRoot, string portraitsRoot)
    {
        // 1. HERO COMPLETE 28-FRAME SHEET (4 Idle, 4 Run, 4 Attack, 4 Skill, 4 Dash, 4 Parry, 4 Meditate)
        {
            var heroTheme = new CharacterTheme { FolderName = "HeroFrames", Prefix = "hero_f", WeaponType = "jian", HeadAccessory = "none" };
            var parts = LoadThemedParts(heroDir, heroTheme);
            string outDir = Path.Combine(charsRoot, heroTheme.FolderName);
            Action<string, Pose[]> emit = (state, poses) => {
                for (int i = 0; i < poses.Length; i++)
                    using (Bitmap f = RenderArticulatedFrame(parts, heroTheme, poses[i]))
                        SaveFrameWithNormal(f, Path.Combine(outDir, string.Format("{0}_{1}_{2}.png", heroTheme.Prefix, state, i)));
            };
            emit("idle", MakeIdleFrames(false));
            emit("run", MakeRunFrames());
            emit("atk", MakeAttackFrames(Color.FromArgb(236, 198, 120), false));
            emit("skill", MakeAttackFrames(Color.FromArgb(108, 236, 204), true));
            emit("dash", new[] {
                new Pose { PelvisY = 12, PelvisX = -10, TorsoDeg = 32, HeadDeg = -20, ArmLDeg = -38, ArmRDeg = 56, WpnDeg = 64, LegLDeg = -44, LegRDeg = 42, SashDeg = 54 },
                new Pose { PelvisY = 16, PelvisX = 14,  TorsoDeg = 38, HeadDeg = -24, ArmLDeg = -42, ArmRDeg = 64, WpnDeg = 72, LegLDeg = -48, LegRDeg = 46, SashDeg = 62, DrawSlashArc = true, SlashColor = Color.FromArgb(148, 224, 210), SlashAngle = 8f },
                new Pose { PelvisY = 10, PelvisX = 24,  TorsoDeg = 26, HeadDeg = -16, ArmLDeg = -26, ArmRDeg = 40, WpnDeg = 46, LegLDeg = -32, LegRDeg = 34, SashDeg = 46 },
                new Pose { PelvisY = 2,  PelvisX = 8,   TorsoDeg = 8,  HeadDeg = -4,  ArmLDeg = 8,   ArmRDeg = 4,  WpnDeg = -8, LegLDeg = -14, LegRDeg = 16, SashDeg = 14 }
            });
            emit("parry", new[] {
                new Pose { PelvisY = 6,  TorsoDeg = -10, HeadDeg = 6, ArmLDeg = -38, ArmRDeg = -54, WpnDeg = 48, LegLDeg = -20, LegRDeg = 22, SashDeg = -10 },
                new Pose { PelvisY = 10, TorsoDeg = -14, HeadDeg = 8, ArmLDeg = -44, ArmRDeg = -62, WpnDeg = 54, LegLDeg = -24, LegRDeg = 26, SashDeg = -14, DrawSlashArc = true, SlashColor = Color.FromArgb(255, 226, 128), SlashAngle = -42f },
                new Pose { PelvisY = 8,  TorsoDeg = -12, HeadDeg = 6, ArmLDeg = -42, ArmRDeg = -58, WpnDeg = 52, LegLDeg = -22, LegRDeg = 24, SashDeg = -12 },
                new Pose { PelvisY = 2,  TorsoDeg = -4,  HeadDeg = 2, ArmLDeg = 0,   ArmRDeg = -22, WpnDeg = 8,  LegLDeg = -12, LegRDeg = 14, SashDeg = -4 }
            });
            emit("meditate", new[] {
                new Pose { PelvisY = 28, TorsoDeg = 0, HeadDeg = 4, ArmLDeg = -24, ArmRDeg = 24, WpnDeg = 90, LegLDeg = -58, LegRDeg = 58, SashDeg = -6, DrawQiLotus = true, QiColor = Color.FromArgb(98, 228, 194) },
                new Pose { PelvisY = 22, TorsoDeg = 0, HeadDeg = 2, ArmLDeg = -22, ArmRDeg = 22, WpnDeg = 90, LegLDeg = -58, LegRDeg = 58, SashDeg = 4,  DrawQiLotus = true, QiColor = Color.FromArgb(242, 198, 98) },
                new Pose { PelvisY = 18, TorsoDeg = 0, HeadDeg = 0, ArmLDeg = -20, ArmRDeg = 20, WpnDeg = 90, LegLDeg = -58, LegRDeg = 58, SashDeg = 8,  DrawQiLotus = true, QiColor = Color.FromArgb(98, 228, 194) },
                new Pose { PelvisY = 24, TorsoDeg = 0, HeadDeg = 2, ArmLDeg = -22, ArmRDeg = 22, WpnDeg = 90, LegLDeg = -58, LegRDeg = 58, SashDeg = 0,  DrawQiLotus = true, QiColor = Color.FromArgb(242, 198, 98) }
            });
            DisposeParts(parts);
        }

        // 2. ENEMY #2: BANDIT KNIFE-THROWER (Ranged Shadow-Poison Brigand — 14 frames)
        {
            var th = new CharacterTheme {
                FolderName = "BanditKnife", Prefix = "knife",
                RMul = 0.82f, GMul = 0.92f, BMul = 1.02f, AccentTint = Color.FromArgb(72, 198, 168), AccentStrength = 0.35f,
                BodyScale = 0.96f, HeadAccessory = "bandana_poison", WeaponType = "knives"
            };
            var parts = LoadThemedParts(heroDir, th);
            string outDir = Path.Combine(charsRoot, th.FolderName);
            EmitFullCombatSet(parts, th, outDir, Color.FromArgb(78, 228, 186), false);
            DisposeParts(parts);
        }

        // 3. ENEMY #3: IRON-FIST HIGHWAY BRUISER (Heavy Tanky Brigand — 14 frames)
        {
            var th = new CharacterTheme {
                FolderName = "BanditBruiser", Prefix = "bruiser",
                RMul = 1.05f, GMul = 0.84f, BMul = 0.72f, AccentTint = Color.FromArgb(164, 96, 54), AccentStrength = 0.38f,
                BodyScale = 1.12f, WidthScale = 1.18f, HeadAccessory = "none", WeaponType = "iron_club"
            };
            var parts = LoadThemedParts(heroDir, th);
            string outDir = Path.Combine(charsRoot, th.FolderName);
            EmitFullCombatSet(parts, th, outDir, Color.FromArgb(238, 152, 72), true);
            DisposeParts(parts);
        }

        // 4. STORY BOSS: QUIET VILLAGE BANDIT CHIEF (Orthodox Trial Boss — 18 frames + Bust Portrait)
        {
            var th = new CharacterTheme {
                FolderName = "BossBanditChief", Prefix = "chief",
                RMul = 1.04f, GMul = 0.78f, BMul = 0.74f, AccentTint = Color.FromArgb(186, 44, 48), AccentStrength = 0.42f,
                BodyScale = 1.18f, WidthScale = 1.12f, HeadAccessory = "chief_crown", WeaponType = "chief_saber",
                CapeColor = Color.FromArgb(255, 134, 24, 30)
            };
            var parts = LoadThemedParts(heroDir, th);
            string outDir = Path.Combine(charsRoot, th.FolderName);
            EmitFullCombatSet(parts, th, outDir, Color.FromArgb(245, 76, 66), true);
            PaintBustPortrait(parts, th, Color.FromArgb(255, 58, 22, 24), Color.FromArgb(255, 18, 12, 14), Color.FromArgb(245, 108, 62), Path.Combine(portraitsRoot, "portrait_boss_bandit_chief.png"));
            DisposeParts(parts);
        }

        // 5. CULT TRIAL BOSS: HEAVENLY DEMON CULT ENFORCER (Blood Crucible — 18 frames + Bust Portrait)
        {
            var th = new CharacterTheme {
                FolderName = "BossCultEnforcer", Prefix = "enforcer",
                RMul = 0.62f, GMul = 0.56f, BMul = 0.66f, AccentTint = Color.FromArgb(214, 32, 46), AccentStrength = 0.50f,
                BodyScale = 1.15f, WidthScale = 1.05f, HeadAccessory = "hood_cult", WeaponType = "blood_saber",
                CapeColor = Color.FromArgb(255, 28, 14, 22)
            };
            var parts = LoadThemedParts(heroDir, th);
            string outDir = Path.Combine(charsRoot, th.FolderName);
            EmitFullCombatSet(parts, th, outDir, Color.FromArgb(236, 36, 52), true);
            PaintBustPortrait(parts, th, Color.FromArgb(255, 36, 12, 22), Color.FromArgb(255, 10, 6, 10), Color.FromArgb(236, 38, 52), Path.Combine(portraitsRoot, "portrait_boss_cult_enforcer.png"));
            DisposeParts(parts);
        }

        // 6. THREE QUIET VILLAGE INTERACTIVE NPCs (4-Frame Idle Animations + Bust Portraits!)
        var npcs = new[] {
            new {
                Theme = new CharacterTheme { FolderName = "NpcVillageElder", Prefix = "npc_elder", RMul = 0.96f, GMul = 0.90f, BMul = 0.80f, AccentTint = Color.FromArgb(182, 146, 86), AccentStrength = 0.30f, HeadAccessory = "elder_beard", WeaponType = "elder_staff" },
                BgTop = Color.FromArgb(255, 48, 44, 38), BgBot = Color.FromArgb(255, 20, 18, 16), Rim = Color.FromArgb(230, 182, 98), Portrait = "portrait_npc_village_elder.png"
            },
            new {
                Theme = new CharacterTheme { FolderName = "NpcOrthodoxEnvoy", Prefix = "npc_orthodox", RMul = 0.82f, GMul = 1.08f, BMul = 1.02f, AccentTint = Color.FromArgb(52, 166, 134), AccentStrength = 0.45f, HeadAccessory = "orthodox_cap", WeaponType = "jade_sword", CapeColor = Color.FromArgb(255, 32, 94, 78) },
                BgTop = Color.FromArgb(255, 24, 68, 58), BgBot = Color.FromArgb(255, 14, 28, 24), Rim = Color.FromArgb(94, 224, 188), Portrait = "portrait_npc_orthodox_envoy.png"
            },
            new {
                Theme = new CharacterTheme { FolderName = "NpcCultEmissary", Prefix = "npc_cult", RMul = 0.65f, GMul = 0.58f, BMul = 0.68f, AccentTint = Color.FromArgb(188, 28, 42), AccentStrength = 0.48f, HeadAccessory = "hood_cult", WeaponType = "cult_talisman", CapeColor = Color.FromArgb(255, 92, 16, 26) },
                BgTop = Color.FromArgb(255, 42, 14, 22), BgBot = Color.FromArgb(255, 12, 8, 12), Rim = Color.FromArgb(236, 52, 64), Portrait = "portrait_npc_cult_emissary.png"
            }
        };

        foreach (var npc in npcs)
        {
            var parts = LoadThemedParts(heroDir, npc.Theme);
            string outDir = Path.Combine(charsRoot, npc.Theme.FolderName);
            var idlePoses = MakeIdleFrames(true);
            for (int i = 0; i < idlePoses.Length; i++)
                using (Bitmap f = RenderArticulatedFrame(parts, npc.Theme, idlePoses[i]))
                    SaveFrameWithNormal(f, Path.Combine(outDir, string.Format("{0}_idle_{1}.png", npc.Theme.Prefix, i)));

            PaintBustPortrait(parts, npc.Theme, npc.BgTop, npc.BgBot, npc.Rim, Path.Combine(portraitsRoot, npc.Portrait));
            DisposeParts(parts);
        }
    }

    static void EmitFullCombatSet(Dictionary<string, Bitmap> parts, CharacterTheme th, string outDir, Color slashCol, bool heavy)
    {
        Action<string, Pose[]> emit = (state, poses) => {
            for (int i = 0; i < poses.Length; i++)
                using (Bitmap f = RenderArticulatedFrame(parts, th, poses[i]))
                    SaveFrameWithNormal(f, Path.Combine(outDir, string.Format("{0}_{1}_{2}.png", th.Prefix, state, i)));
        };
        emit("idle", MakeIdleFrames(false));
        emit("run", MakeRunFrames());
        emit("atk", MakeAttackFrames(slashCol, heavy));
        emit("hit", MakeHitFrames());
    }

    // --- M2 Resource Icons, Throwing Knife VFX, Offline Claim Scroll & Murim Map ---
    public static void BuildM2UiAndVfxAssets(string uiDir, string vfxDir)
    {
        Directory.CreateDirectory(uiDir);
        Directory.CreateDirectory(vfxDir);

        // 1. Throwing Knife Projectile Sprite (VFX)
        using (Bitmap kn = new Bitmap(192, 64, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(kn))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            // Venom trail
            using (var tr = new LinearGradientBrush(new Rectangle(0, 18, 110, 28), Color.FromArgb(0, 62, 224, 178), Color.FromArgb(200, 62, 224, 178), 0f))
                g.FillPolygon(tr, new[] { new Point(6, 32), new Point(108, 18), new Point(108, 46) });
            // Steel dagger tip
            Point[] tip = { new Point(98, 22), new Point(184, 32), new Point(98, 42), new Point(112, 32) };
            g.FillPolygon(new SolidBrush(Color.FromArgb(255, 224, 242, 238)), tip);
            g.DrawPolygon(new Pen(Color.FromArgb(255, 16, 20, 20), 3f), tip);
            kn.Save(Path.Combine(vfxDir, "vfx_throwing_knife.png"), ImageFormat.Png);
        }

        // 2. Ink-Wash Offline Claim Scroll Backdrop (880x1024 transparent weathered parchment scroll!)
        using (Bitmap sc = new Bitmap(880, 1024, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(sc))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            var ink = new Pen(Color.FromArgb(255, 28, 22, 18), 5f);
            // Main parchment sheet
            using (var pBr = new LinearGradientBrush(new Rectangle(50, 70, 780, 884), Color.FromArgb(245, 232, 220, 194), Color.FromArgb(245, 202, 184, 152), 90f))
            {
                g.FillRectangle(pBr, 60, 72, 760, 880);
                g.DrawRectangle(ink, 60, 72, 760, 880);
            }
            // Inner ink border & bamboo watermark silhouettes
            using (var innerPen = new Pen(Color.FromArgb(145, 92, 70, 44), 3f))
                g.DrawRectangle(innerPen, 86, 100, 708, 824);
            using (var wInk = new Pen(Color.FromArgb(28, 24, 22, 20), 26f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(wInk, 120, 760, 320, 620, 560, 820, 760, 680);
                g.DrawBezier(wInk, 100, 240, 280, 180, 520, 290, 760, 200);
            }
            // Top & Bottom Wooden/Bronze Scroll Rollers
            int[] rollerY = { 34, 938 };
            foreach (int ry in rollerY)
            {
                using (var wBr = new LinearGradientBrush(new Rectangle(20, ry, 840, 52), Color.FromArgb(255, 86, 58, 36), Color.FromArgb(255, 38, 26, 18), 90f))
                {
                    g.FillRectangle(wBr, 36, ry, 808, 52); g.DrawRectangle(ink, 36, ry, 808, 52);
                }
                using (var bBr = new SolidBrush(Color.FromArgb(255, 192, 148, 74)))
                {
                    g.FillRectangle(bBr, 12, ry - 4, 34, 60); g.DrawRectangle(ink, 12, ry - 4, 34, 60);
                    g.FillRectangle(bBr, 834, ry - 4, 34, 60); g.DrawRectangle(ink, 834, ry - 4, 34, 60);
                }
            }
            sc.Save(Path.Combine(uiDir, "ui_offline_scroll_bg.png"), ImageFormat.Png);
        }

        // 3. Central Plains & Quiet Village Ink-Wash World Map (900x600)
        using (Bitmap mp = new Bitmap(900, 600, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(mp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 900, 600), Color.FromArgb(255, 218, 206, 178), Color.FromArgb(255, 178, 162, 134), 120f))
                g.FillRectangle(bg, 0, 0, 900, 600);
            // Winding river in pale slate ink
            using (var riv = new Pen(Color.FromArgb(145, 72, 98, 108), 26f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawBezier(riv, -20, 420, 260, 320, 540, 460, 920, 240);
            // Ink mountain peaks (Central Plains Orthodox north-west vs Demon Mountain east!)
            using (var mBr = new SolidBrush(Color.FromArgb(115, 42, 48, 54)))
            {
                g.FillPolygon(mBr, new[] { new Point(60, 220), new Point(150, 95), new Point(250, 220) });
                g.FillPolygon(mBr, new[] { new Point(180, 240), new Point(280, 125), new Point(370, 240) });
            }
            using (var dmBr = new SolidBrush(Color.FromArgb(135, 58, 24, 30)))
            {
                g.FillPolygon(dmBr, new[] { new Point(620, 240), new Point(740, 80), new Point(860, 240) });
                g.FillPolygon(dmBr, new[] { new Point(540, 260), new Point(650, 140), new Point(740, 260) });
            }
            // Roads connecting Quiet Village -> Orthodox Alliance & Demon Mountain
            using (var rd = new Pen(Color.FromArgb(180, 96, 68, 42), 5f) { DashStyle = DashStyle.Dash })
            {
                g.DrawLine(rd, 440, 440, 220, 200); // Quiet Village -> Orthodox Alliance
                g.DrawLine(rd, 440, 440, 720, 200); // Quiet Village -> Demon Mountain
                g.DrawLine(rd, 220, 200, 450, 130); // -> Duel Valley (Vacant Thrones!)
                g.DrawLine(rd, 720, 200, 450, 130);
            }
            // Location Seal Markers
            g.FillEllipse(new SolidBrush(Color.FromArgb(240, 198, 152, 74)), 418, 418, 44, 44);
            g.FillEllipse(new SolidBrush(Color.FromArgb(240, 48, 158, 128)), 198, 178, 44, 44);
            g.FillEllipse(new SolidBrush(Color.FromArgb(240, 188, 34, 44)), 698, 178, 44, 44);
            g.FillEllipse(new SolidBrush(Color.FromArgb(240, 118, 66, 168)), 428, 108, 44, 44);
            mp.Save(Path.Combine(uiDir, "ui_murim_map.png"), ImageFormat.Png);
        }

        // 4. Crisp M2 Resource & Relic Icons (256x256 each)
        BuildIcon(Path.Combine(uiDir, "icon_herb_dew_lotus.png"), Color.FromArgb(255, 22, 42, 38), Color.FromArgb(255, 92, 208, 174), (g) => {
            for (int i = -2; i <= 2; i++)
            {
                var st = g.Save(); g.TranslateTransform(128, 178); g.RotateTransform(i * 22f);
                g.FillEllipse(new SolidBrush(Color.FromArgb(225, 98, 224, 186)), -22, -110, 44, 105);
                g.DrawEllipse(new Pen(Color.FromArgb(255, 18, 36, 30), 4f), -22, -110, 44, 105);
                g.Restore(st);
            }
        });
        BuildIcon(Path.Combine(uiDir, "icon_pill_breakthrough.png"), Color.FromArgb(255, 48, 34, 18), Color.FromArgb(255, 236, 188, 86), (g) => {
            using (var pBr = new LinearGradientBrush(new Rectangle(64, 64, 128, 128), Color.FromArgb(255, 255, 226, 138), Color.FromArgb(255, 176, 102, 28), 135f))
                g.FillEllipse(pBr, 64, 64, 128, 128);
            g.DrawEllipse(new Pen(Color.FromArgb(255, 255, 248, 210), 6f), 64, 64, 128, 128);
            g.DrawArc(new Pen(Color.FromArgb(220, 255, 255, 255), 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round }, 84, 84, 88, 88, -145, 70);
        });
        BuildIcon(Path.Combine(uiDir, "icon_pill_calming.png"), Color.FromArgb(255, 22, 38, 48), Color.FromArgb(255, 112, 204, 236), (g) => {
            using (var pBr = new LinearGradientBrush(new Rectangle(68, 68, 120, 120), Color.FromArgb(255, 168, 242, 255), Color.FromArgb(255, 38, 124, 162), 135f))
                g.FillEllipse(pBr, 68, 68, 120, 120);
            g.DrawEllipse(new Pen(Color.White, 5f), 68, 68, 120, 120);
        });
        BuildIcon(Path.Combine(uiDir, "icon_letter_of_merit.png"), Color.FromArgb(255, 22, 48, 42), Color.FromArgb(255, 212, 176, 86), (g) => {
            g.FillRectangle(new SolidBrush(Color.FromArgb(255, 238, 226, 196)), 54, 44, 148, 168);
            g.DrawRectangle(new Pen(Color.FromArgb(255, 42, 34, 24), 5f), 54, 44, 148, 168);
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 188, 36, 38)), 100, 134, 56, 56);
            g.DrawLine(new Pen(Color.FromArgb(255, 52, 48, 44), 6f), 78, 78, 178, 78);
            g.DrawLine(new Pen(Color.FromArgb(255, 52, 48, 44), 6f), 78, 104, 160, 104);
        });
        BuildIcon(Path.Combine(uiDir, "icon_blood_crucible_seal.png"), Color.FromArgb(255, 38, 12, 18), Color.FromArgb(255, 224, 44, 56), (g) => {
            Point[] hex = { new Point(128, 36), new Point(208, 82), new Point(208, 174), new Point(128, 220), new Point(48, 174), new Point(48, 82) };
            g.FillPolygon(new SolidBrush(Color.FromArgb(255, 132, 18, 28)), hex);
            g.DrawPolygon(new Pen(Color.FromArgb(255, 242, 74, 82), 7f), hex);
            g.DrawEllipse(new Pen(Color.FromArgb(255, 255, 168, 152), 6f), 88, 88, 80, 80);
        });
        BuildIcon(Path.Combine(uiDir, "icon_hu_clue_fragment.png"), Color.FromArgb(255, 34, 24, 44), Color.FromArgb(255, 178, 118, 224), (g) => {
            Point[] shard = { new Point(128, 38), new Point(176, 98), new Point(156, 206), new Point(92, 188), new Point(78, 106) };
            g.FillPolygon(new SolidBrush(Color.FromArgb(255, 76, 68, 88)), shard);
            g.DrawPolygon(new Pen(Color.FromArgb(255, 212, 172, 248), 6f), shard);
            g.DrawLine(new Pen(Color.FromArgb(255, 245, 92, 122), 5f), 112, 86, 144, 154);
        });
        BuildIcon(Path.Combine(uiDir, "icon_offline_chest.png"), Color.FromArgb(255, 44, 34, 20), Color.FromArgb(255, 228, 178, 82), (g) => {
            g.FillRectangle(new SolidBrush(Color.FromArgb(255, 118, 76, 38)), 42, 92, 172, 112);
            g.DrawRectangle(new Pen(Color.Black, 5f), 42, 92, 172, 112);
            g.FillPolygon(new SolidBrush(Color.FromArgb(255, 152, 98, 48)), new[] { new Point(36, 92), new Point(62, 54), new Point(194, 54), new Point(220, 92) });
            g.FillRectangle(new SolidBrush(Color.FromArgb(255, 236, 188, 84)), 108, 86, 40, 48);
        });
    }

    static void BuildIcon(string path, Color bg, Color rim, Action<Graphics> drawContent)
    {
        using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillRectangle(new SolidBrush(bg), 8, 8, 240, 240);
            drawContent(g);
            g.DrawRectangle(new Pen(rim, 8f), 10, 10, 236, 236);
            b.Save(path, ImageFormat.Png);
        }
    }

    // --- 5 New M2 Synthesized Audio SFX ---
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

    public static void BuildM2AudioSfx(string outDir)
    {
        int sr = 44100;
        var rnd = new Random(2026);
        // 1. Throwing knife whiz
        {
            int n = (int)(sr * 0.20); short[] s = new short[n];
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr;
                double v = (Math.Sin(2 * Math.PI * (3400 - t * 9000) * t) * 0.45 + (rnd.NextDouble() * 2 - 1) * 0.25) * Math.Exp(-t * 18);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(v * 24000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_knife_throw.wav"), s, sr);
        }
        // 2. Parchment Scroll Unfurl
        {
            int n = (int)(sr * 0.36); short[] s = new short[n]; double lp = 0;
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr;
                double noise = rnd.NextDouble() * 2 - 1;
                lp = lp + 0.22 * (noise - lp);
                double env = Math.Sin((t / 0.36) * Math.PI) * (0.6 + 0.4 * Math.Sin(t * 48));
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(lp * env * 19000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_scroll_open.wav"), s, sr);
        }
        // 3. Bounty Complete Fanfare
        {
            int n = (int)(sr * 0.85); short[] s = new short[n];
            double[] notes = { 587.33, 739.99, 880.00, 1174.66 };
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr; double sig = 0;
                for (int k = 0; k < notes.Length; k++) {
                    double dt = t - k * 0.09;
                    if (dt > 0) sig += Math.Sin(2 * Math.PI * notes[k] * dt) * Math.Exp(-dt * 5.2) * 0.32;
                }
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 25000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_bounty_complete.wav"), s, sr);
        }
        // 4. Faction Allegiance Sworn Epic Chord
        {
            int n = (int)(sr * 1.50); short[] s = new short[n];
            double[] notes = { 146.83, 220.00, 293.66, 440.00, 587.33, 659.25 };
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr; double sig = 0;
                for (int k = 0; k < notes.Length; k++)
                    sig += Math.Sin(2 * Math.PI * notes[k] * t) * Math.Exp(-t * (1.4 + k * 0.35)) * 0.24;
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 24000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_faction_sworn.wav"), s, sr);
        }
        // 5. Heal Pill Sip
        {
            int n = (int)(sr * 0.42); short[] s = new short[n];
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr;
                double v = Math.Sin(2 * Math.PI * (420 + t * 880) * t) * Math.Exp(-t * 8.5) * 0.65;
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(v * 24000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_heal_pill.wav"), s, sr);
        }
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies @("System.Drawing")

$artRoot = 'd:\MurimRise\MurimRiseClient\Assets\Art'
$audRoot = 'd:\MurimRise\MurimRiseClient\Assets\Audio\SFX'

[MurimM2AssetPipeline]::BuildAllM2CharactersAndFrames("$artRoot\Characters\Hero", "$artRoot\Characters", "$artRoot\Portraits")
Write-Host "Built all M2 frame-by-frame character sheets (Hero 28f, BanditKnife 14f, BanditBruiser 14f, BanditChief 14f, CultEnforcer 14f, 3 NPCs 4f each) + Normal Maps + 5 Bust Portraits!"

[MurimM2AssetPipeline]::BuildM2UiAndVfxAssets("$artRoot\UI", "$artRoot\VFX")
Write-Host "Built M2 Throwing Knife VFX, Ink-Wash Offline Claim Scroll, Murim Map, and 7 Resource/Relic Icons!"

[MurimM2AssetPipeline]::BuildM2AudioSfx($audRoot)
Write-Host "Synthesized 5 M2 Martial Arts WAV SFX!"

$pngTotal = (Get-ChildItem "$artRoot" -Recurse -Filter "*.png").Count
$wavTotal = (Get-ChildItem "$audRoot" -Recurse -Filter "*.wav").Count
Write-Host "=== M2 ASSET PIPELINE COMPLETE: Total Project Assets = $pngTotal PNGs + $wavTotal WAVs ==="
