// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 "Liquid" - theme, glass renderer and custom controls.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal enum ButtonKind { Primary, Secondary, Quiet }

    internal interface IBackdropHost
    {
        Backdrop Backdrop { get; }
        Point CursorClient { get; }
        float Time { get; }
    }

    internal static class Theme
    {
        private static readonly Color[][] Accents = new Color[][]
        {
            new Color[] { Color.FromArgb(139, 124, 255), Color.FromArgb(86, 214, 255) },   // Aurora
            new Color[] { Color.FromArgb(56, 160, 255), Color.FromArgb(108, 99, 255) },    // Ocean
            new Color[] { Color.FromArgb(255, 150, 70), Color.FromArgb(255, 70, 120) },    // Sunset
            new Color[] { Color.FromArgb(40, 214, 170), Color.FromArgb(60, 160, 255) },    // Lagoon
            new Color[] { Color.FromArgb(255, 110, 190), Color.FromArgb(160, 130, 255) },  // Rose
            new Color[] { Color.FromArgb(214, 224, 244), Color.FromArgb(120, 134, 170) }   // Mono
        };

        public static readonly string[] AccentNames = new string[] { "Aurora", "Ocean", "Sunset", "Lagoon", "Rose", "Mono" };

        private static Color[] Pair
        {
            get
            {
                int index = AppPreferences.AccentIndex;
                if (index < 0 || index >= Accents.Length) index = 0;
                return Accents[index];
            }
        }

        public static int AccentCount { get { return Accents.Length; } }
        public static Color AccentAt(int index, int which) { return Accents[Math.Max(0, Math.Min(Accents.Length - 1, index))][which]; }

        public static Color A1 { get { return Pair[0]; } }
        public static Color A2 { get { return Pair[1]; } }

        public static Color Background { get { return Color.FromArgb(5, 7, 15); } }
        public static Color Card { get { return Color.FromArgb(15, 19, 33); } }
        public static Color CardAlt { get { return Color.FromArgb(24, 31, 52); } }
        public static Color Text { get { return Color.FromArgb(246, 248, 255); } }
        public static Color Muted { get { return Color.FromArgb(189, 199, 222); } }
        public static Color Soft { get { return Color.FromArgb(134, 148, 178); } }
        public static Color Accent { get { return Mix(Pair[0], Color.White, 0.55F); } }
        public static Color AccentDeep { get { return Pair[0]; } }
        public static Color Border { get { return Color.FromArgb(48, 62, 92); } }
        public static Color MoonBlue { get { return Pair[0]; } }
        public static Color Mint { get { return Color.FromArgb(128, 238, 178); } }
        public static Color Input { get { return Color.FromArgb(10, 13, 26); } }
        public static Color Danger { get { return Color.FromArgb(255, 128, 146); } }
        public static Color Warn { get { return Color.FromArgb(255, 204, 120); } }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0F, Math.Min(1F, t));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Font Ui(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }
    }

    internal static class Glass
    {
        private static ImageAttributes tileFlip;

        public static ImageAttributes TileFlip
        {
            get
            {
                if (tileFlip == null)
                {
                    tileFlip = new ImageAttributes();
                    tileFlip.SetWrapMode(WrapMode.TileFlipXY);
                }
                return tileFlip;
            }
        }

        public static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));
            if (bounds.Width < 2 || bounds.Height < 2)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Quality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        public static int Strength
        {
            get { return Math.Max(0, Math.Min(2, AppPreferences.GlassLevel)); }
        }

        // Draws the shared blurred backdrop behind a control (a cheap frosted-glass blur).
        public static void DrawBackdropCrop(Graphics g, Control control)
        {
            Form form = control.FindForm();
            IBackdropHost host = form as IBackdropHost;
            if (host == null || host.Backdrop == null || host.Backdrop.Frame == null || form.ClientSize.Width < 1 || form.ClientSize.Height < 1) return;
            Bitmap frame = host.Backdrop.Frame;
            Point origin = form.PointToClient(control.PointToScreen(Point.Empty));
            float sx = frame.Width / (float)form.ClientSize.Width;
            float sy = frame.Height / (float)form.ClientSize.Height;
            InterpolationMode previous = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.Bilinear;
            try
            {
                g.DrawImage(frame, new Rectangle(0, 0, control.Width, control.Height),
                    origin.X * sx, origin.Y * sy, control.Width * sx, control.Height * sy, GraphicsUnit.Pixel, TileFlip);
            }
            catch { }
            g.InterpolationMode = previous;
        }

        // Paints one pane of liquid glass: blurred backdrop, tint, top sheen, cursor spotlight, specular rim.
        public static void PaintPane(Graphics g, Control owner, Rectangle bounds, int radius, float lift, bool tintAccent, bool animatedRim)
        {
            Quality(g);
            int level = Strength;
            int whiteAlpha = (int)((10 + level * 5) * (0.6F + lift));
            radius = Math.Min(radius, 14);
            IBackdropHost host = owner.FindForm() as IBackdropHost;
            using (GraphicsPath path = RoundRect(bounds, radius))
            {
                GraphicsState state = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                DrawBackdropCrop(g, owner);
                using (SolidBrush shade = new SolidBrush(Color.FromArgb(188 - level * 24, 13, 17, 31))) g.FillPath(shade, path);
                using (SolidBrush frost = new SolidBrush(Color.FromArgb(Math.Min(20, whiteAlpha / 2), 255, 255, 255))) g.FillPath(frost, path);
                if (tintAccent)
                {
                    using (LinearGradientBrush tint = new LinearGradientBrush(bounds, Color.FromArgb(46, Theme.A1), Color.FromArgb(8, Theme.A2), 35F))
                        g.FillPath(tint, path);
                }
                Rectangle sheen = new Rectangle(bounds.X, bounds.Y, bounds.Width, Math.Max(2, (int)(bounds.Height * 0.5F)));
                if (sheen.Height > 2 && sheen.Width > 2)
                {
                    using (LinearGradientBrush top = new LinearGradientBrush(new Rectangle(sheen.X, sheen.Y - 1, sheen.Width, sheen.Height + 2), Color.FromArgb(10 + level * 4, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90F))
                        g.FillRectangle(top, sheen);
                }
                if (host != null && AppPreferences.CursorGlow && !AppPreferences.ReducedMotion)
                {
                    Point cursor = owner.PointToClient(((Form)host).PointToScreen(host.CursorClient));
                    if (cursor.X > -170 && cursor.Y > -170 && cursor.X < owner.Width + 170 && cursor.Y < owner.Height + 170)
                    {
                        int r = 170;
                        using (GraphicsPath spot = new GraphicsPath())
                        {
                            spot.AddEllipse(cursor.X - r, cursor.Y - r, r * 2, r * 2);
                            using (PathGradientBrush glow = new PathGradientBrush(spot))
                            {
                                glow.CenterColor = Color.FromArgb(44 + level * 10, Theme.Mix(Color.White, Theme.A2, 0.35F));
                                glow.SurroundColors = new Color[] { Color.FromArgb(0, Theme.A2) };
                                g.FillPath(glow, spot);
                            }
                        }
                    }
                }
                g.Restore(state);
                float angle = 55F;
                if (animatedRim && AppPreferences.RimLight && !AppPreferences.ReducedMotion && host != null) angle = (host.Time * 38F) % 360F;
                using (LinearGradientBrush rim = new LinearGradientBrush(bounds, Color.FromArgb(62 + level * 10, 196, 208, 255), Color.FromArgb(22, 255, 255, 255), angle))
                {
                    if (animatedRim && AppPreferences.RimLight)
                    {
                        ColorBlend blend = new ColorBlend(3);
                        blend.Colors = new Color[] { Color.FromArgb(34, 255, 255, 255), Color.FromArgb(235, Theme.Mix(Color.White, Theme.A2, 0.45F)), Color.FromArgb(34, 255, 255, 255) };
                        blend.Positions = new float[] { 0F, 0.5F, 1F };
                        rim.InterpolationColors = blend;
                    }
                    using (Pen pen = new Pen(rim, 1F))
                        g.DrawPath(pen, path);
                }
            }
        }

        public static Image LoadOwnerPhoto()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MoonlightLauncher.FounderAvatar.jpg"))
                {
                    if (stream == null) return null;
                    using (Bitmap source = new Bitmap(stream)) return new Bitmap(source);
                }
            }
            catch { return null; }
        }

        public static void DrawCrescent(Graphics g, RectangleF area, Color color)
        {
            Quality(g);
            float size = Math.Min(area.Width, area.Height);
            float x = area.X + (area.Width - size) / 2F;
            float y = area.Y + (area.Height - size) / 2F;
            using (GraphicsPath moon = new GraphicsPath())
            using (GraphicsPath bite = new GraphicsPath())
            {
                moon.AddEllipse(x, y, size, size);
                bite.AddEllipse(x + size * 0.28F, y - size * 0.06F, size * 0.86F, size * 0.86F);
                using (Region region = new Region(moon))
                {
                    region.Exclude(bite);
                    using (LinearGradientBrush fill = new LinearGradientBrush(new RectangleF(x, y, size, size), Color.White, color, 45F))
                        g.FillRegion(fill, region);
                }
            }
        }
    }

    // Animated, blurred "aurora" drawn at low resolution and stretched up; it is the glass blur source.
    internal sealed class Backdrop : IDisposable
    {
        public const int Scale = 4;
        private Bitmap frame;
        private float time;

        public Bitmap Frame { get { return frame; } }

        public void Resize(Size size)
        {
            int w = Math.Max(24, size.Width / Scale);
            int h = Math.Max(18, size.Height / Scale);
            if (frame != null && frame.Width == w && frame.Height == h) return;
            if (frame != null) frame.Dispose();
            frame = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            Render();
        }

        public void Advance(float seconds)
        {
            time += seconds;
            Render();
        }

        public void Render()
        {
            if (frame == null) return;
            int w = frame.Width;
            int h = frame.Height;
            int level = Glass.Strength;
            using (Graphics g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush baseBrush = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(7, 9, 20), Color.FromArgb(12, 9, 28), 60F))
                    g.FillRectangle(baseBrush, 0, 0, w, h);

                Color c1 = Theme.A1;
                Color c2 = Theme.A2;
                Color c3 = Theme.Mix(Theme.A1, Theme.A2, 0.5F);
                float[] speed = new float[] { 0.21F, 0.17F, 0.13F, 0.25F, 0.11F };
                float[] phase = new float[] { 0F, 1.9F, 3.4F, 4.8F, 2.6F };
                float[] size = new float[] { 0.62F, 0.5F, 0.58F, 0.38F, 0.46F };
                Color[] colors = new Color[] { c1, c2, c3, c1, c2 };
                int[] alphas = new int[] { 78, 64, 52, 44, 36 };
                float boost = 0.8F + level * 0.22F;
                int span = Math.Max(w, h);
                for (int i = 0; i < 5; i++)
                {
                    float px = (0.5F + 0.42F * (float)Math.Sin(time * speed[i] + phase[i])) * w;
                    float py = (0.5F + 0.40F * (float)Math.Cos(time * speed[i] * 0.83F + phase[i] * 1.7F)) * h;
                    float r = span * size[i];
                    using (GraphicsPath blob = new GraphicsPath())
                    {
                        blob.AddEllipse(px - r, py - r, r * 2F, r * 2F);
                        using (PathGradientBrush brush = new PathGradientBrush(blob))
                        {
                            brush.CenterColor = Color.FromArgb(Math.Min(255, (int)(alphas[i] * boost)), colors[i]);
                            brush.SurroundColors = new Color[] { Color.FromArgb(0, colors[i]) };
                            g.FillPath(brush, blob);
                        }
                    }
                }
                if (AppPreferences.AuroraRibbons) DrawRibbons(g, w, h, c1, c2);
                using (LinearGradientBrush vignette = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(90, 2, 3, 10), 90F))
                    g.FillRectangle(vignette, 0, 0, w, h);
            }
        }

        private void DrawRibbons(Graphics g, int w, int h, Color c1, Color c2)
        {
            for (int k = 0; k < 2; k++)
            {
                Color color = k == 0 ? c2 : c1;
                float baseline = h * (k == 0 ? 0.30F : 0.62F);
                float band = h * 0.20F;
                int steps = Math.Max(8, w / 3);
                PointF[] points = new PointF[steps * 2 + 2];
                for (int i = 0; i <= steps; i++)
                {
                    float x = w * i / (float)steps;
                    float wave = (float)(Math.Sin(x * 0.045F + time * (0.35F + k * 0.12F) + k * 2F) * h * 0.07F + Math.Sin(x * 0.11F - time * 0.5F) * h * 0.025F);
                    points[i] = new PointF(x, baseline + wave);
                    points[points.Length - 1 - i] = new PointF(x, baseline + wave + band);
                }
                using (GraphicsPath ribbon = new GraphicsPath())
                {
                    ribbon.AddPolygon(points);
                    RectangleF bounds = ribbon.GetBounds();
                    if (bounds.Height < 2 || bounds.Width < 2) continue;
                    using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(bounds.X, bounds.Y - 1, bounds.Width, bounds.Height + 2), Color.Transparent, Color.Transparent, 90F))
                    {
                        ColorBlend blend = new ColorBlend(3);
                        blend.Colors = new Color[] { Color.FromArgb(0, color), Color.FromArgb(34 + Glass.Strength * 10, color), Color.FromArgb(0, color) };
                        blend.Positions = new float[] { 0F, 0.45F, 1F };
                        brush.InterpolationColors = blend;
                        g.FillPath(brush, ribbon);
                    }
                }
            }
        }

        public void Dispose()
        {
            if (frame != null) frame.Dispose();
            frame = null;
        }
    }

    internal sealed class Meteor
    {
        public float X, Y, Vx, Vy, Life, Length;

        public static Meteor Spawn(Random random, Size area)
        {
            Meteor m = new Meteor();
            m.X = (float)(random.NextDouble() * area.Width * 0.9F);
            m.Y = (float)(random.NextDouble() * area.Height * 0.35F);
            float speed = 520F + (float)random.NextDouble() * 380F;
            double angle = (22 + random.NextDouble() * 18) * Math.PI / 180.0;
            m.Vx = (float)Math.Cos(angle) * speed;
            m.Vy = (float)Math.Sin(angle) * speed;
            m.Length = 110F + (float)random.NextDouble() * 90F;
            m.Life = 1F;
            return m;
        }

        public bool Step(float dt, Size area)
        {
            X += Vx * dt;
            Y += Vy * dt;
            Life -= dt * 0.9F;
            return Life > 0F && X < area.Width + 60 && Y < area.Height + 60;
        }

        public void Paint(Graphics g)
        {
            float mag = (float)Math.Sqrt(Vx * Vx + Vy * Vy);
            float tx = X - Vx / mag * Length;
            float ty = Y - Vy / mag * Length;
            int alpha = (int)(230 * Math.Max(0F, Math.Min(1F, Life * 1.4F)));
            using (LinearGradientBrush tail = new LinearGradientBrush(new PointF(tx, ty), new PointF(X, Y), Color.FromArgb(0, 255, 255, 255), Color.FromArgb(alpha, 235, 245, 255)))
            using (Pen pen = new Pen(tail, 1.6F))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, tx, ty, X, Y);
            }
            using (SolidBrush head = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255))) g.FillEllipse(head, X - 1.6F, Y - 1.6F, 3.2F, 3.2F);
        }
    }

    internal sealed class MoonPhaseDisc : Control
    {
        private double phase;
        private string label = "";
        private int percent;

        public MoonPhaseDisc()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 112;
            Compute(DateTime.UtcNow);
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = "Current moon phase: " + label;
        }

        private void Compute(DateTime utc)
        {
            const double synodic = 29.530588853;
            DateTime reference = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
            double days = (utc - reference).TotalDays;
            phase = ((days % synodic) + synodic) % synodic / synodic;
            percent = (int)Math.Round((1 - Math.Cos(2 * Math.PI * phase)) / 2 * 100);
            if (phase < 0.03 || phase > 0.97) label = "New moon";
            else if (phase < 0.22) label = "Waxing crescent";
            else if (phase < 0.28) label = "First quarter";
            else if (phase < 0.47) label = "Waxing gibbous";
            else if (phase < 0.53) label = "Full moon";
            else if (phase < 0.72) label = "Waning gibbous";
            else if (phase < 0.78) label = "Last quarter";
            else label = "Waning crescent";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            int r = 28;
            float cx = Width / 2F, cy = 36F;
            using (GraphicsPath halo = new GraphicsPath())
            {
                halo.AddEllipse(cx - r * 2, cy - r * 2, r * 4, r * 4);
                using (PathGradientBrush glow = new PathGradientBrush(halo))
                {
                    glow.CenterColor = Color.FromArgb(percent / 3 + 10, Theme.A2);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, Theme.A2) };
                    g.FillPath(glow, halo);
                }
            }
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(150, 14, 18, 36))) g.FillEllipse(dark, cx - r, cy - r, r * 2, r * 2);
            double k = Math.Cos(2 * Math.PI * phase);
            bool waxing = phase < 0.5;
            List<PointF> points = new List<PointF>();
            for (int i = 0; i <= 40; i++)
            {
                double t = -Math.PI / 2 + Math.PI * i / 40.0;
                points.Add(new PointF((float)(cx + r * Math.Cos(t)), (float)(cy + r * Math.Sin(t))));
            }
            for (int i = 40; i >= 0; i--)
            {
                double t = -Math.PI / 2 + Math.PI * i / 40.0;
                points.Add(new PointF((float)(cx + k * r * Math.Cos(t)), (float)(cy + r * Math.Sin(t))));
            }
            if (!waxing)
                for (int i = 0; i < points.Count; i++) points[i] = new PointF(2 * cx - points[i].X, points[i].Y);
            if (percent > 1)
            {
                using (LinearGradientBrush lit = new LinearGradientBrush(new RectangleF(cx - r, cy - r, r * 2, r * 2), Color.FromArgb(255, 252, 255), Theme.Mix(Color.White, Theme.A1, 0.35F), 45F))
                    g.FillPolygon(lit, points.ToArray());
            }
            using (Pen rim = new Pen(Color.FromArgb(110, 255, 255, 255))) g.DrawEllipse(rim, cx - r, cy - r, r * 2, r * 2);
            using (Font a = Theme.Ui(8.5F, FontStyle.Bold))
            using (Font b = Theme.Ui(7.5F, FontStyle.Regular))
            using (SolidBrush ba = new SolidBrush(Theme.Text))
            using (SolidBrush bb = new SolidBrush(Theme.Soft))
            using (StringFormat center = new StringFormat())
            {
                center.Alignment = StringAlignment.Center;
                g.DrawString(label, a, ba, new RectangleF(0, 74, Width, 18), center);
                g.DrawString(percent + "% illuminated", b, bb, new RectangleF(0, 91, Width, 16), center);
            }
        }
    }

    internal sealed class StarField
    {
        private readonly float[] xs;
        private readonly float[] ys;
        private readonly int[] alpha;
        private readonly float[] sizes;

        public StarField(int count)
        {
            Random random = new Random(2026);
            xs = new float[count];
            ys = new float[count];
            alpha = new int[count];
            sizes = new float[count];
            for (int i = 0; i < count; i++)
            {
                xs[i] = (float)random.NextDouble();
                ys[i] = (float)random.NextDouble();
                alpha[i] = 40 + random.Next(150);
                sizes[i] = random.Next(10) == 0 ? 2.2F : 1.2F;
            }
        }

        public void Paint(Graphics g, Rectangle area, float twinkle)
        {
            for (int i = 0; i < xs.Length; i++)
            {
                int a = (int)(alpha[i] * (0.75F + 0.25F * (float)Math.Sin(twinkle * 1.3F + i)));
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, a)), 235, 242, 255)))
                    g.FillEllipse(brush, area.X + xs[i] * area.Width, area.Y + ys[i] * area.Height, sizes[i], sizes[i]);
            }
        }
    }

    internal class GlassCard : Panel
    {
        public int Radius = 20;
        public float Lift = 0.5F;
        public bool TintAccent;
        public bool AnimatedRim;

        public GlassCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Deliberately no Clear() here: the card paints its own glass in OnPaint and
            // child controls render above it. A solid fill would cover earlier siblings.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Glass.PaintPane(e.Graphics, this, new Rectangle(0, 0, Math.Max(2, Width - 1), Math.Max(2, Height - 1)), Radius, Lift, TintAccent, AnimatedRim);
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            Invalidate();
        }
    }

    internal sealed class MoonLogo : Control
    {
        public MoonLogo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(40, 40);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            float size = Math.Min(Width, Height);
            RectangleF area = new RectangleF((Width - size) / 2F, (Height - size) / 2F, size, size);
            using (GraphicsPath glow = new GraphicsPath())
            {
                RectangleF big = RectangleF.Inflate(area, size * 0.45F, size * 0.45F);
                glow.AddEllipse(big);
                using (PathGradientBrush brush = new PathGradientBrush(glow))
                {
                    brush.CenterColor = Color.FromArgb(90, Theme.A1);
                    brush.SurroundColors = new Color[] { Color.FromArgb(0, Theme.A1) };
                    g.FillPath(brush, glow);
                }
            }
            Glass.DrawCrescent(g, RectangleF.Inflate(area, -size * 0.1F, -size * 0.1F), Theme.Accent);
        }
    }

    internal sealed class MoonButton : Button
    {
        private readonly ButtonKind kind;
        private readonly Timer hoverTimer;
        private float hoverAmount;
        private bool hovering;
        private bool pressed;
        private float ripple = -1F;
        private Point ripplePoint;
        public int Radius = 12;

        public MoonButton(string text, ButtonKind buttonKind)
        {
            Text = text;
            kind = buttonKind;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Theme.Ui(9F, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            hoverTimer = new Timer();
            hoverTimer.Interval = 15;
            hoverTimer.Tick += delegate
            {
                hoverAmount += hovering ? 0.16F : -0.16F;
                bool hoverSettled = hovering ? hoverAmount >= 1F : hoverAmount <= 0F;
                hoverAmount = Math.Max(0F, Math.Min(1F, hoverAmount));
                if (ripple >= 0F)
                {
                    ripple += 0.06F;
                    if (ripple >= 1F) ripple = -1F;
                }
                if (hoverSettled && ripple < 0F) hoverTimer.Stop();
                Invalidate();
            };
            MouseEnter += delegate
            {
                hovering = true;
                if (AppPreferences.ReducedMotion) { hoverAmount = 1F; Invalidate(); }
                else hoverTimer.Start();
            };
            MouseLeave += delegate
            {
                hovering = false;
                pressed = false;
                if (AppPreferences.ReducedMotion) { hoverAmount = 0F; Invalidate(); }
                else hoverTimer.Start();
            };
            MouseDown += delegate(object sender, MouseEventArgs e)
            {
                pressed = true;
                if (!AppPreferences.ReducedMotion) { ripple = 0F; ripplePoint = e.Location; hoverTimer.Start(); }
                Invalidate();
            };
            MouseUp += delegate { pressed = false; Invalidate(); };
            EnabledChanged += delegate { Invalidate(); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) hoverTimer.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 0, Math.Max(2, Width - 1), Math.Max(2, Height - 1));
            float h = pressed ? 0.6F : hoverAmount;
            bool on = Enabled;
            using (GraphicsPath path = Glass.RoundRect(bounds, Radius))
            {
                if (kind == ButtonKind.Primary)
                {
                    Color a = Theme.A1;
                    Color b = Theme.A2;
                    if (!on) { a = Theme.Mix(a, Theme.Card, 0.75F); b = Theme.Mix(b, Theme.Card, 0.75F); }
                    else if (h > 0) { a = Theme.Mix(a, Color.White, 0.18F * h); b = Theme.Mix(b, Color.White, 0.18F * h); }
                    using (LinearGradientBrush fill = new LinearGradientBrush(bounds, a, b, 20F)) g.FillPath(fill, path);
                    Rectangle gloss = new Rectangle(0, 0, bounds.Width, bounds.Height / 2);
                    if (gloss.Height > 2)
                    {
                        GraphicsState state = g.Save();
                        g.SetClip(path, CombineMode.Intersect);
                        using (LinearGradientBrush shine = new LinearGradientBrush(new Rectangle(0, -1, gloss.Width, gloss.Height + 2), Color.FromArgb(on ? 40 : 12, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90F))
                            g.FillRectangle(shine, gloss);
                        g.Restore(state);
                    }
                    using (Pen rim = new Pen(Color.FromArgb(on ? 120 : 40, 255, 255, 255))) g.DrawPath(rim, path);
                }
                else if (kind == ButtonKind.Secondary)
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)((on ? 20 : 8) + 26 * h), 255, 255, 255))) g.FillPath(fill, path);
                    using (Pen rim = new Pen(Color.FromArgb((int)(60 + 70 * h), 255, 255, 255))) g.DrawPath(rim, path);
                }
                else if (h > 0.01F)
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(24 * h), 255, 255, 255))) g.FillPath(fill, path);
                }
            }
            if (ripple >= 0F)
            {
                using (GraphicsPath clip = Glass.RoundRect(bounds, Radius))
                {
                    GraphicsState rs = g.Save();
                    g.SetClip(clip, CombineMode.Intersect);
                    float rr = (Math.Max(Width, Height) * 1.1F) * ripple;
                    using (SolidBrush wave = new SolidBrush(Color.FromArgb((int)(70 * (1F - ripple)), 255, 255, 255)))
                        g.FillEllipse(wave, ripplePoint.X - rr, ripplePoint.Y - rr, rr * 2, rr * 2);
                    g.Restore(rs);
                }
            }
            Color textColor = kind == ButtonKind.Primary ? Color.FromArgb(8, 10, 22) : (kind == ButtonKind.Quiet ? Theme.Mix(Theme.Muted, Theme.Text, hoverAmount) : Theme.Text);
            if (!on) textColor = kind == ButtonKind.Primary ? Color.FromArgb(170, 225, 230, 245) : Color.FromArgb(120, textColor);
            using (StringFormat format = new StringFormat())
            using (SolidBrush brush = new SolidBrush(textColor))
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Text, Font, brush, new RectangleF(6, 0, Width - 12, Height), format);
            }
            if (Focused && ShowFocusCues)
            {
                using (GraphicsPath ring = Glass.RoundRect(new Rectangle(2, 2, Math.Max(2, Width - 5), Math.Max(2, Height - 5)), Math.Max(2, Radius - 2)))
                using (Pen pen = new Pen(Color.FromArgb(160, Theme.Accent), 1.5F)) g.DrawPath(pen, ring);
            }
        }
    }

    internal sealed class MoonToggle : Control
    {
        private bool isChecked;
        private float position;
        private readonly Timer slide;

        public event EventHandler CheckedChanged;

        public MoonToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(48, 26);
            Cursor = Cursors.Hand;
            TabStop = true;
            slide = new Timer();
            slide.Interval = 14;
            slide.Tick += delegate
            {
                float target = isChecked ? 1F : 0F;
                position += (target - position) * 0.34F;
                if (Math.Abs(target - position) < 0.02F) { position = target; slide.Stop(); }
                Invalidate();
            };
            Click += delegate { Checked = !Checked; };
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Checked = !Checked; e.Handled = true; }
            };
            GotFocus += delegate { Invalidate(); };
            LostFocus += delegate { Invalidate(); };
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                if (AppPreferences.ReducedMotion || !IsHandleCreated) { position = isChecked ? 1F : 0F; Invalidate(); }
                else slide.Start();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public void SetCheckedSilently(bool value)
        {
            isChecked = value;
            position = value ? 1F : 0F;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) slide.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle track = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Glass.RoundRect(track, track.Height / 2))
            {
                Color off = Color.FromArgb(70, 255, 255, 255);
                if (position > 0.01F)
                {
                    using (LinearGradientBrush on = new LinearGradientBrush(track, Color.FromArgb((int)(255 * position), Theme.A1), Color.FromArgb((int)(255 * position), Theme.A2), 0F))
                    {
                        using (SolidBrush baseFill = new SolidBrush(off)) g.FillPath(baseFill, path);
                        g.FillPath(on, path);
                    }
                }
                else using (SolidBrush fill = new SolidBrush(off)) g.FillPath(fill, path);
                using (Pen rim = new Pen(Color.FromArgb(Focused ? 220 : 90, 255, 255, 255), Focused ? 1.6F : 1F)) g.DrawPath(rim, path);
            }
            int knob = track.Height - 6;
            float x = track.X + 3 + (track.Width - knob - 6) * position;
            RectangleF knobRect = new RectangleF(x, track.Y + 3, knob, knob);
            using (LinearGradientBrush fill = new LinearGradientBrush(knobRect, Color.White, Color.FromArgb(214, 222, 240), 90F)) g.FillEllipse(fill, knobRect);
        }
    }

    // Segmented control used for Auto / On / Off and similar choices.
    internal sealed class SegmentPicker : Control
    {
        private string[] items = new string[0];
        private int selected;
        private int hover = -1;

        public event EventHandler SelectedIndexChanged;

        public SegmentPicker()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Font = Theme.Ui(8.5F, FontStyle.Bold);
            Height = 32;
            Cursor = Cursors.Hand;
            TabStop = true;
            MouseMove += delegate(object sender, MouseEventArgs e) { int h = IndexAt(e.Location); if (h != hover) { hover = h; Invalidate(); } };
            MouseLeave += delegate { hover = -1; Invalidate(); };
            MouseDown += delegate(object sender, MouseEventArgs e) { int i = IndexAt(e.Location); if (i >= 0) SelectedIndex = i; Focus(); };
            GotFocus += delegate { Invalidate(); };
            LostFocus += delegate { Invalidate(); };
        }

        public string[] Items
        {
            get { return items; }
            set { items = value ?? new string[0]; if (selected >= items.Length) selected = 0; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value < 0 || value >= items.Length || value == selected) return;
                selected = value;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public void SetSelectedSilently(int value)
        {
            if (value < 0 || value >= items.Length) return;
            selected = value;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { SelectedIndex = Math.Max(0, selected - 1); e.Handled = true; }
            else if (e.KeyCode == Keys.Right) { SelectedIndex = Math.Min(items.Length - 1, selected + 1); e.Handled = true; }
            base.OnKeyDown(e);
        }

        private int IndexAt(Point p)
        {
            if (items.Length == 0 || Width < 4) return -1;
            int i = (int)((p.X - 2) / ((Width - 4) / (float)items.Length));
            return i < 0 || i >= items.Length ? -1 : i;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            if (items.Length == 0) return;
            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Glass.RoundRect(track, Height / 2))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(120, 6, 9, 20))) g.FillPath(fill, path);
                using (Pen rim = new Pen(Color.FromArgb(Focused ? 170 : 70, 255, 255, 255))) g.DrawPath(rim, path);
            }
            float seg = (Width - 4) / (float)items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF r = new RectangleF(2 + seg * i, 2, seg, Height - 5);
                Rectangle pill = Rectangle.Round(new RectangleF(r.X + 1, r.Y, r.Width - 2, r.Height));
                if (i == selected)
                {
                    using (GraphicsPath p = Glass.RoundRect(pill, pill.Height / 2))
                    using (LinearGradientBrush fill = new LinearGradientBrush(pill, Theme.A1, Theme.A2, 0F))
                    {
                        g.FillPath(fill, p);
                        using (Pen rim = new Pen(Color.FromArgb(110, 255, 255, 255))) g.DrawPath(rim, p);
                    }
                }
                else if (i == hover)
                {
                    using (GraphicsPath p = Glass.RoundRect(pill, pill.Height / 2))
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(26, 255, 255, 255))) g.FillPath(fill, p);
                }
                using (StringFormat format = new StringFormat())
                using (SolidBrush brush = new SolidBrush(i == selected ? Color.FromArgb(8, 10, 22) : Theme.Muted))
                {
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    format.Trimming = StringTrimming.EllipsisCharacter;
                    format.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(items[i], Font, brush, r, format);
                }
            }
        }
    }

    // A rounded, glass-styled text field wrapping a native TextBox.
    internal sealed class GlassField : Panel
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, string lParam);

        public readonly TextBox Input;
        private bool focused;

        public GlassField()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 44;
            Input = new TextBox();
            Input.BorderStyle = BorderStyle.None;
            Input.BackColor = Color.FromArgb(13, 17, 32);
            Input.ForeColor = Theme.Text;
            Input.Font = Theme.Ui(11F, FontStyle.Regular);
            Input.GotFocus += delegate { focused = true; Invalidate(); };
            Input.LostFocus += delegate { focused = false; Invalidate(); };
            Controls.Add(Input);
            Resize += delegate { LayoutInput(); };
            LayoutInput();
        }

        public string Cue
        {
            set
            {
                if (Input.IsHandleCreated) SetCue(value);
                else Input.HandleCreated += delegate { SetCue(value); };
            }
        }

        private void SetCue(string value)
        {
            try { SendMessage(Input.Handle, EM_SETCUEBANNER, (IntPtr)1, value); }
            catch (Exception ex) { Diagnostics.Write("Cue banner unavailable: " + ex.Message); }
        }

        private void LayoutInput()
        {
            int h = Input.PreferredHeight;
            Input.SetBounds(16, Math.Max(2, (Height - h) / 2), Math.Max(10, Width - 32), h);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            LayoutInput();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Glass.RoundRect(bounds, Math.Min(16, Height / 2)))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(13, 17, 32))) g.FillPath(fill, path);
                if (focused)
                {
                    // soft outer glow under the rim so the active field reads at a glance
                    GraphicsState state = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    using (Pen halo = new Pen(Color.FromArgb(60, Theme.A1), 6F)) g.DrawPath(halo, path);
                    g.Restore(state);
                }
                using (Pen rim = new Pen(focused ? Color.FromArgb(230, Theme.A1) : Color.FromArgb(80, 255, 255, 255), focused ? 1.6F : 1F)) g.DrawPath(rim, path);
            }
        }
    }

    internal enum NavIcon { Home, Library, Graphics, Flags, Account, Settings, Pulse }

    internal sealed class NavButton : Control
    {
        private readonly NavIcon icon;
        private bool selected;
        private bool hover;

        public NavButton(string text, NavIcon navIcon)
        {
            icon = navIcon;
            Text = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Font = Theme.Ui(10F, FontStyle.Bold);
            Height = 46;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); };
            GotFocus += delegate { Invalidate(); };
            LostFocus += delegate { Invalidate(); };
        }

        public bool Selected
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 2, Width - 1, Height - 5);
            if (selected || hover || Focused)
            {
                using (GraphicsPath path = Glass.RoundRect(bounds, 15))
                {
                    if (selected)
                    {
                        using (LinearGradientBrush fill = new LinearGradientBrush(bounds, Color.FromArgb(96, Theme.A1), Color.FromArgb(54, Theme.A1), 0F)) g.FillPath(fill, path);
                        using (Pen rim = new Pen(Color.FromArgb(120, 255, 255, 255))) g.DrawPath(rim, path);
                        using (GraphicsPath bar = Glass.RoundRect(new Rectangle(3, bounds.Y + 11, 4, bounds.Height - 22), 2))
                        using (LinearGradientBrush barFill = new LinearGradientBrush(new Rectangle(3, bounds.Y + 11, 4, bounds.Height - 22), Theme.Accent, Theme.A2, 90F)) g.FillPath(barFill, bar);
                    }
                    else
                    {
                        using (SolidBrush fill = new SolidBrush(Color.FromArgb(hover ? 22 : 10, 255, 255, 255))) g.FillPath(fill, path);
                        if (Focused) using (Pen rim = new Pen(Color.FromArgb(140, Theme.Accent))) g.DrawPath(rim, path);
                    }
                }
            }
            Color color = selected ? Theme.Text : (hover ? Theme.Text : Theme.Muted);
            NavIcons.Draw(g, icon, new RectangleF(20, (Height - 20) / 2F, 20, 20), selected ? Theme.Accent : color);
            using (StringFormat format = new StringFormat())
            using (SolidBrush brush = new SolidBrush(color))
            {
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Text, Font, brush, new RectangleF(52, 0, Width - 56, Height), format);
            }
        }
    }

    internal static class NavIcons
    {
        public static void Draw(Graphics g, NavIcon icon, RectangleF r, Color color)
        {
            using (Pen pen = new Pen(color, 1.8F))
            using (SolidBrush brush = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                switch (icon)
                {
                    case NavIcon.Home:
                        g.DrawLines(pen, new PointF[] { new PointF(x + 1, y + h * 0.48F), new PointF(x + w / 2, y + 1), new PointF(x + w - 1, y + h * 0.48F) });
                        g.DrawLines(pen, new PointF[] { new PointF(x + 3.5F, y + h * 0.4F), new PointF(x + 3.5F, y + h - 2), new PointF(x + w - 3.5F, y + h - 2), new PointF(x + w - 3.5F, y + h * 0.4F) });
                        g.DrawLine(pen, x + w / 2 - 2.5F, y + h - 2, x + w / 2 - 2.5F, y + h * 0.62F);
                        g.DrawLine(pen, x + w / 2 + 2.5F, y + h - 2, x + w / 2 + 2.5F, y + h * 0.62F);
                        g.DrawLine(pen, x + w / 2 - 2.5F, y + h * 0.62F, x + w / 2 + 2.5F, y + h * 0.62F);
                        break;
                    case NavIcon.Library:
                        {
                            PointF[] star = new PointF[10];
                            float cx = x + w / 2, cy = y + h / 2 + 0.5F;
                            for (int i = 0; i < 10; i++)
                            {
                                double ang = -Math.PI / 2 + i * Math.PI / 5;
                                float rad = (i % 2 == 0 ? w * 0.5F : w * 0.22F);
                                star[i] = new PointF(cx + (float)Math.Cos(ang) * rad, cy + (float)Math.Sin(ang) * rad);
                            }
                            g.DrawPolygon(pen, star);
                        }
                        break;
                    case NavIcon.Graphics:
                        g.DrawLine(pen, x + 2, y + 4, x + w - 2, y + 4);
                        g.DrawLine(pen, x + 2, y + h / 2, x + w - 2, y + h / 2);
                        g.DrawLine(pen, x + 2, y + h - 4, x + w - 2, y + h - 4);
                        g.FillEllipse(brush, x + w * 0.62F, y + 1.2F, 5.5F, 5.5F);
                        g.FillEllipse(brush, x + w * 0.2F, y + h / 2 - 2.8F, 5.5F, 5.5F);
                        g.FillEllipse(brush, x + w * 0.5F, y + h - 6.8F, 5.5F, 5.5F);
                        break;
                    case NavIcon.Flags:
                        g.DrawLine(pen, x + 3, y + 1, x + 3, y + h - 1);
                        g.DrawLines(pen, new PointF[] { new PointF(x + 3, y + 2), new PointF(x + w - 2, y + 2), new PointF(x + w - 6, y + h * 0.33F), new PointF(x + w - 2, y + h * 0.58F), new PointF(x + 3, y + h * 0.58F) });
                        break;
                    case NavIcon.Account:
                        g.DrawEllipse(pen, x + w * 0.3F, y + 1.5F, w * 0.4F, h * 0.38F);
                        g.DrawArc(pen, x + 2.5F, y + h * 0.52F, w - 5F, h * 0.9F, 200, 140);
                        break;
                    case NavIcon.Pulse:
                        g.DrawLines(pen, new PointF[] {
                            new PointF(x + 1, y + h * 0.55F),
                            new PointF(x + w * 0.30F, y + h * 0.55F),
                            new PointF(x + w * 0.44F, y + h * 0.18F),
                            new PointF(x + w * 0.58F, y + h * 0.82F),
                            new PointF(x + w * 0.72F, y + h * 0.55F),
                            new PointF(x + w - 1, y + h * 0.55F) });
                        break;
                    default:
                        g.DrawEllipse(pen, x + w * 0.3F, y + h * 0.3F, w * 0.4F, h * 0.4F);
                        for (int i = 0; i < 8; i++)
                        {
                            double ang = i * Math.PI / 4;
                            float cx = x + w / 2, cy = y + h / 2;
                            g.DrawLine(pen, cx + (float)Math.Cos(ang) * w * 0.34F, cy + (float)Math.Sin(ang) * h * 0.34F, cx + (float)Math.Cos(ang) * w * 0.5F, cy + (float)Math.Sin(ang) * h * 0.5F);
                        }
                        break;
                }
            }
        }
    }

    internal sealed class CaptionButton : Control
    {
        public enum Kind { Minimize, Maximize, Close }
        private readonly Kind kind;
        private bool hover;
        public bool IsMaximized;

        public CaptionButton(Kind captionKind)
        {
            kind = captionKind;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(40, 30);
            Cursor = Cursors.Hand;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = kind == Kind.Close ? "Close" : (kind == Kind.Minimize ? "Minimize" : "Maximize or restore");
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(2, 2, Width - 5, Height - 5);
            if (hover)
            {
                using (GraphicsPath path = Glass.RoundRect(bounds, 10))
                using (SolidBrush fill = new SolidBrush(kind == Kind.Close ? Color.FromArgb(210, 232, 72, 98) : Color.FromArgb(34, 255, 255, 255))) g.FillPath(fill, path);
            }
            using (Pen pen = new Pen(hover ? Color.White : Theme.Muted, 1.5F))
            {
                float cx = Width / 2F, cy = Height / 2F;
                if (kind == Kind.Minimize) g.DrawLine(pen, cx - 5, cy + 2, cx + 5, cy + 2);
                else if (kind == Kind.Maximize)
                {
                    if (IsMaximized)
                    {
                        g.DrawRectangle(pen, cx - 5, cy - 2, 7, 7);
                        g.DrawLines(pen, new PointF[] { new PointF(cx - 2, cy - 5), new PointF(cx + 5, cy - 5), new PointF(cx + 5, cy + 2) });
                    }
                    else g.DrawRectangle(pen, cx - 5, cy - 5, 10, 10);
                }
                else
                {
                    g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                    g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
                }
            }
        }
    }

    internal sealed class OwnerBadge : Control
    {
        private readonly Image portrait;

        public OwnerBadge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 54;
            AccessibleRole = AccessibleRole.Grouping;
            AccessibleName = "Moonlight project owner: Melandro";
            portrait = Glass.LoadOwnerPhoto();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && portrait != null) portrait.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Glass.RoundRect(bounds, 16))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(22, 255, 255, 255))) g.FillPath(fill, path);
                using (Pen rim = new Pen(Color.FromArgb(70, 255, 255, 255))) g.DrawPath(rim, path);
            }
            Rectangle avatar = new Rectangle(9, (Height - 34) / 2, 34, 34);
            using (GraphicsPath circle = new GraphicsPath())
            {
                circle.AddEllipse(avatar);
                if (portrait != null)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(circle, CombineMode.Intersect);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(portrait, avatar);
                    g.Restore(state);
                }
                else
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(avatar, Color.FromArgb(40, Theme.A1), Color.FromArgb(40, Theme.A2), 45F)) g.FillPath(fill, circle);
                    Glass.DrawCrescent(g, new RectangleF(avatar.X + 6, avatar.Y + 6, 22, 22), Theme.Accent);
                }
                using (Pen ring = new Pen(Color.FromArgb(150, Theme.Accent), 1.4F)) g.DrawPath(ring, circle);
            }
            using (Font owner = Theme.Ui(9.5F, FontStyle.Bold))
            using (Font label = Theme.Ui(6.5F, FontStyle.Bold))
            using (SolidBrush ownerBrush = new SolidBrush(Theme.Text))
            using (SolidBrush labelBrush = new SolidBrush(Theme.Accent))
            {
                g.DrawString("FOUNDER", label, labelBrush, 52, 10);
                g.DrawString("Melandro", owner, ownerBrush, 51, 22);
            }
        }
    }
}
