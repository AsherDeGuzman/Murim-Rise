$ErrorActionPreference = 'Stop'

$code = @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class MurimM3AssetPipeline
{
    static void SaveIcon(string path, Color bgTop, Color bgBot, Color rim, Action<Graphics> draw)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (Bitmap b = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new LinearGradientBrush(new Rectangle(8, 8, 240, 240), bgTop, bgBot, 135f))
                g.FillRectangle(bg, 8, 8, 240, 240);
            draw(g);
            g.DrawRectangle(new Pen(rim, 8f), 10, 10, 236, 236);
            g.DrawRectangle(new Pen(Color.FromArgb(145, 255, 240, 198), 2.5f), 20, 20, 216, 216);
            b.Save(path, ImageFormat.Png);
        }
    }

    public static void BuildM3UiAssets(string uiDir, string heroDir)
    {
        Directory.CreateDirectory(uiDir);
        var ink = new Pen(Color.FromArgb(255, 18, 16, 16), 4.5f) { LineJoin = LineJoin.Round };

        // 1. First Top-Up Signature Weapon Icon ($0.99+)
        SaveIcon(Path.Combine(uiDir, "icon_first_topup_blade.png"), Color.FromArgb(255, 48, 32, 18), Color.FromArgb(255, 16, 12, 12), Color.FromArgb(255, 244, 196, 88), g => {
            using (var aura = new Pen(Color.FromArgb(215, 244, 196, 88), 12f))
                g.DrawArc(aura, 34, 34, 188, 188, -160, 240);
            using (Bitmap sw = new Bitmap(Path.Combine(heroDir, "hero_sword.png")))
            {
                var st = g.Save(); g.TranslateTransform(128, 128); g.RotateTransform(38f);
                g.DrawImage(sw, -36, -104, 72, 208); g.Restore(st);
            }
        });

        // 2. VIP Patronage Crest
        SaveIcon(Path.Combine(uiDir, "icon_vip_crest.png"), Color.FromArgb(255, 62, 42, 14), Color.FromArgb(255, 22, 16, 10), Color.FromArgb(255, 248, 204, 96), g => {
            Point[] crown = { new Point(44, 174), new Point(56, 86), new Point(98, 128), new Point(128, 62), new Point(158, 128), new Point(200, 86), new Point(212, 174) };
            using (var br = new LinearGradientBrush(new Rectangle(44, 62, 168, 118), Color.FromArgb(255, 255, 224, 128), Color.FromArgb(255, 184, 126, 36), 90f))
                g.FillPolygon(br, crown);
            g.DrawPolygon(ink, crown);
            g.FillRectangle(new SolidBrush(Color.FromArgb(255, 212, 162, 62)), 48, 176, 160, 22);
            g.DrawRectangle(ink, 48, 176, 160, 22);
        });

        // 3. Faction Red Envelope (Crimson & Gold!)
        SaveIcon(Path.Combine(uiDir, "icon_red_envelope.png"), Color.FromArgb(255, 58, 14, 18), Color.FromArgb(255, 20, 8, 10), Color.FromArgb(255, 244, 196, 82), g => {
            g.FillRectangle(new SolidBrush(Color.FromArgb(255, 186, 26, 34)), 54, 38, 148, 180);
            g.DrawRectangle(ink, 54, 38, 148, 180);
            g.DrawPolygon(new Pen(Color.FromArgb(255, 242, 196, 88), 5f), new[] { new Point(54, 42), new Point(128, 118), new Point(202, 42) });
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 244, 198, 86)), 100, 96, 56, 56);
            g.DrawEllipse(ink, 100, 96, 56, 56);
            g.DrawRectangle(new Pen(Color.FromArgb(255, 142, 20, 26), 4f), 118, 114, 20, 20);
        });

        // 4. Monthly Jade Card ($4.99)
        SaveIcon(Path.Combine(uiDir, "icon_monthly_jade_card.png"), Color.FromArgb(255, 18, 52, 44), Color.FromArgb(255, 10, 24, 22), Color.FromArgb(255, 92, 222, 186), g => {
            Point[] jade = { new Point(128, 36), new Point(194, 98), new Point(172, 204), new Point(84, 204), new Point(62, 98) };
            using (var jb = new LinearGradientBrush(new Rectangle(62, 36, 132, 168), Color.FromArgb(255, 116, 242, 204), Color.FromArgb(255, 28, 128, 98), 120f))
                g.FillPolygon(jb, jade);
            g.DrawPolygon(ink, jade);
            g.DrawEllipse(new Pen(Color.FromArgb(230, 245, 212, 118), 6f), 98, 96, 60, 60);
        });

        // 5. Supreme Cultivation Card ($14.99)
        SaveIcon(Path.Combine(uiDir, "icon_supreme_cult_card.png"), Color.FromArgb(255, 42, 24, 58), Color.FromArgb(255, 16, 10, 24), Color.FromArgb(255, 242, 196, 94), g => {
            for (int i = 0; i < 8; i++)
            {
                var st = g.Save(); g.TranslateTransform(128, 128); g.RotateTransform(i * 45f);
                g.FillPolygon(new SolidBrush(Color.FromArgb(220, 236, 188, 86)), new[] { new Point(0, -24), new Point(18, -56), new Point(0, -92), new Point(-18, -56) });
                g.Restore(st);
            }
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 168, 112, 242)), 92, 92, 72, 72);
            g.DrawEllipse(new Pen(Color.White, 5f), 92, 92, 72, 72);
        });

        // 6. 30-Day Seasonal War Pass Seal
        SaveIcon(Path.Combine(uiDir, "icon_war_pass_seal.png"), Color.FromArgb(255, 44, 18, 22), Color.FromArgb(255, 16, 12, 16), Color.FromArgb(255, 224, 168, 72), g => {
            Point[] shield = { new Point(56, 48), new Point(200, 48), new Point(194, 148), new Point(128, 214), new Point(62, 148) };
            using (var sb = new LinearGradientBrush(new Rectangle(56, 48, 144, 166), Color.FromArgb(255, 174, 34, 42), Color.FromArgb(255, 64, 14, 20), 90f))
                g.FillPolygon(sb, shield);
            g.DrawPolygon(new Pen(Color.FromArgb(255, 238, 192, 86), 7f), shield);
            g.DrawLine(new Pen(Color.FromArgb(255, 245, 230, 188), 10f), 88, 84, 168, 164);
            g.DrawLine(new Pen(Color.FromArgb(255, 245, 230, 188), 10f), 168, 84, 88, 164);
        });

        // 7. 2-Hour Trigger Offer Pack Icon
        SaveIcon(Path.Combine(uiDir, "icon_trigger_pack.png"), Color.FromArgb(255, 64, 32, 16), Color.FromArgb(255, 24, 12, 10), Color.FromArgb(255, 255, 174, 62), g => {
            // Hourglass + treasure scroll silhouette
            Point[] top = { new Point(68, 44), new Point(188, 44), new Point(128, 126) };
            Point[] bot = { new Point(128, 126), new Point(188, 210), new Point(68, 210) };
            g.FillPolygon(new SolidBrush(Color.FromArgb(230, 244, 198, 92)), top);
            g.FillPolygon(new SolidBrush(Color.FromArgb(230, 236, 134, 52)), bot);
            g.DrawPolygon(ink, top); g.DrawPolygon(ink, bot);
            g.FillRectangle(new SolidBrush(Color.FromArgb(255, 198, 148, 72)), 58, 36, 140, 16);
            g.FillRectangle(new SolidBrush(Color.FromArgb(255, 198, 148, 72)), 58, 204, 140, 16);
        });

        // 8. Featured Limited Gacha Banner Art (900x320 — Echoes of the Vacant Throne!)
        PaintBanner(Path.Combine(uiDir, "ui_gacha_banner_featured.png"), heroDir,
            Color.FromArgb(255, 24, 14, 34), Color.FromArgb(255, 12, 22, 28),
            Color.FromArgb(255, 242, 196, 88), Color.FromArgb(255, 198, 46, 72), true);

        // 9. Core Lost Arts Banner Art (900x320 — Pavilion of Lost Arts!)
        PaintBanner(Path.Combine(uiDir, "ui_gacha_banner_core.png"), heroDir,
            Color.FromArgb(255, 22, 34, 32), Color.FromArgb(255, 16, 16, 18),
            Color.FromArgb(255, 96, 224, 188), Color.FromArgb(255, 218, 176, 86), false);
    }

    static void PaintBanner(string outPath, string heroDir, Color c1, Color c2, Color accent1, Color accent2, bool featured)
    {
        using (Bitmap b = new Bitmap(900, 320, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 900, 320), c1, c2, 20f))
                g.FillRectangle(bg, 0, 0, 900, 320);

            // Radiant Qi burst behind emblem
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(520, -40, 380, 380);
                using (var pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(145, accent1);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, accent1) };
                    g.FillPath(pgb, gp);
                }
            }

            // Sweeping calligraphic ink-wash brush strokes
            using (var brush = new Pen(Color.FromArgb(170, accent2), 18f) { StartCap = LineCap.Triangle, EndCap = LineCap.Round })
                g.DrawArc(brush, 420, -20, 420, 360, -140, 210);
            using (var inkArc = new Pen(Color.FromArgb(140, 10, 10, 12), 24f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawBezier(inkArc, -20, 280, 260, 190, 560, 310, 920, 180);

            // Bagua lotus array seal on right side
            using (var ringPen = new Pen(Color.FromArgb(180, accent1), 4f))
            {
                g.DrawEllipse(ringPen, 590, 38, 240, 240);
                g.DrawEllipse(ringPen, 626, 74, 168, 168);
            }

            // Heroic Jian sword crossing through the lotus array
            using (Bitmap sw = new Bitmap(Path.Combine(heroDir, "hero_sword.png")))
            {
                var st = g.Save(); g.TranslateTransform(710, 158); g.RotateTransform(featured ? 32f : -28f);
                g.DrawImage(sw, -44, -148, 88, 296); g.Restore(st);
            }

            // Antique bronze/gold double frame
            g.DrawRectangle(new Pen(accent1, 6f), 4, 4, 892, 312);
            g.DrawRectangle(new Pen(Color.FromArgb(120, 255, 245, 220), 2f), 14, 14, 872, 292);
            b.Save(outPath, ImageFormat.Png);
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

    public static void BuildM3AudioSfx(string outDir)
    {
        int sr = 44100;
        // 1. Mythic / Legendary Gacha Pull Cascade
        {
            int n = (int)(sr * 1.40); short[] s = new short[n];
            double[] notes = { 293.66, 440.00, 587.33, 739.99, 880.00, 1174.66, 1479.98 };
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr; double sig = 0;
                for (int k = 0; k < notes.Length; k++) {
                    double dt = t - k * 0.075;
                    if (dt > 0) sig += (Math.Sin(2 * Math.PI * notes[k] * dt) + 0.25 * Math.Sin(4 * Math.PI * notes[k] * dt)) * Math.Exp(-dt * 2.8) * 0.24;
                }
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 25000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_gacha_pull_mythic.wav"), s, sr);
        }
        // 2. Standard Gacha Scroll Flip
        {
            int n = (int)(sr * 0.45); short[] s = new short[n];
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr;
                double v = (Math.Sin(2 * Math.PI * 660 * t) * 0.4 + Math.Sin(2 * Math.PI * 990 * t) * 0.3) * Math.Exp(-t * 8.5);
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(v * 23000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_gacha_pull_common.wav"), s, sr);
        }
        // 3. VIP Patronage Level-Up Fanfare
        {
            int n = (int)(sr * 0.95); short[] s = new short[n];
            double[] notes = { 523.25, 659.25, 783.99, 1046.50, 1318.51 };
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr; double sig = 0;
                for (int k = 0; k < notes.Length; k++) {
                    double dt = t - k * 0.08;
                    if (dt > 0) sig += Math.Sin(2 * Math.PI * notes[k] * dt) * Math.Exp(-dt * 4.0) * 0.28;
                }
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 24000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_vip_levelup.wav"), s, sr);
        }
        // 4. Faction Red Envelope Coin Cascade
        {
            int n = (int)(sr * 0.72); short[] s = new short[n];
            double[] pings = { 1318.5, 1568.0, 1760.0, 2093.0, 2349.3, 2637.0 };
            for (int i = 0; i < n; i++) {
                double t = i / (double)sr; double sig = 0;
                for (int k = 0; k < pings.Length; k++) {
                    double dt = t - k * 0.065;
                    if (dt > 0) sig += Math.Sin(2 * Math.PI * pings[k] * dt) * Math.Exp(-dt * 12.0) * 0.30;
                }
                s[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(sig * 24000)));
            }
            WriteWav(Path.Combine(outDir, "sfx_red_envelope.wav"), s, sr);
        }
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies @("System.Drawing")
[MurimM3AssetPipeline]::BuildM3UiAssets('d:\Murim-RIse-Repository\Murim-Rise\MurimRise\MurimRiseClient\Assets\Art\UI\M3', 'd:\Murim-RIse-Repository\Murim-Rise\MurimRise\MurimRiseClient\Assets\Art\Characters\Hero')
[MurimM3AssetPipeline]::BuildM3AudioSfx('d:\Murim-RIse-Repository\Murim-Rise\MurimRise\MurimRiseClient\Assets\Audio\SFX')
Write-Host "M3 Banners, Icons & Audio SFX built cleanly!"

