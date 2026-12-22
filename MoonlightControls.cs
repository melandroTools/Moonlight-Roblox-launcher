// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - list, tile and row controls used by the pages.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal abstract class PageBase : Panel
    {
        protected readonly MainForm Shell;

        protected PageBase(MainForm shell)
        {
            Shell = shell;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Visible = false;
        }

        public virtual void OnShown() { }
    }

    // A vertically scrolling stack of variable-height rows (no native scrollbars, so it stays on-theme).
    internal sealed class RowHost : Panel
    {
        private readonly List<Control> rows = new List<Control>();
        private int offset;
        public int Gap = 4;

        public RowHost()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        public int Count { get { return rows.Count; } }

        public void SetRows(IList<Control> items, bool disposeOld)
        {
            SuspendLayout();
            foreach (Control c in rows)
            {
                Controls.Remove(c);
                if (disposeOld) c.Dispose();
            }
            rows.Clear();
            rows.AddRange(items);
            foreach (Control c in rows)
            {
                Controls.Add(c);
                Control captured = c;
                captured.MouseEnter -= FocusHost;
                captured.MouseEnter += FocusHost;
            }
            offset = 0;
            ResumeLayout(false);
            LayoutRows();
            Invalidate(true);
        }

        private void FocusHost(object sender, EventArgs e)
        {
            if (!ContainsFocus && !(FindForm() == null)) Focus();
        }

        private int TotalHeight()
        {
            int total = 0;
            foreach (Control c in rows) total += c.Height + Gap;
            return Math.Max(0, total - Gap);
        }

        private bool NeedsScroll { get { return TotalHeight() > Height; } }

        private void ClampOffset()
        {
            int max = Math.Max(0, TotalHeight() - Height);
            offset = Math.Max(0, Math.Min(max, offset));
        }

        private void LayoutRows()
        {
            ClampOffset();
            int width = Math.Max(10, Width - (NeedsScroll ? 12 : 0));
            int y = -offset;
            foreach (Control c in rows)
            {
                c.SetBounds(0, y, width, c.Height);
                y += c.Height + Gap;
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            LayoutRows();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!NeedsScroll) return;
            offset -= e.Delta / 2;
            LayoutRows();
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!NeedsScroll) return;
            int total = TotalHeight();
            float ratio = Height / (float)total;
            int barHeight = Math.Max(30, (int)(Height * ratio));
            int travel = Height - barHeight;
            int max = Math.Max(1, total - Height);
            int top = (int)(travel * (offset / (float)max));
            Glass.Quality(e.Graphics);
            using (GraphicsPath bar = Glass.RoundRect(new Rectangle(Width - 6, top, 4, barHeight), 2))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(110, 255, 255, 255)))
                e.Graphics.FillPath(brush, bar);
        }
    }

    internal sealed class SectionRow : Control
    {
        public SectionRow(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Text = text;
            Height = 30;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Glass.Quality(e.Graphics);
            using (Font font = Theme.Ui(8F, FontStyle.Bold))
            using (SolidBrush brush = new SolidBrush(Theme.Accent))
            using (StringFormat format = new StringFormat())
            {
                format.LineAlignment = StringAlignment.Far;
                e.Graphics.DrawString(Text.ToUpperInvariant(), font, brush, new RectangleF(6, 0, Width - 6, Height - 4), format);
            }
        }
    }

    internal sealed class PlaceRow : Control
    {
        public readonly GameEntry Entry;
        public bool CanRename;
        public bool CanRemove;
        public bool CanFavorite;
        public bool IsFavorite;

        public event EventHandler Chosen;
        public event EventHandler PlayClicked;
        public event EventHandler RenameClicked;
        public event EventHandler RemoveClicked;
        public event EventHandler FavoriteClicked;

        private bool hover;
        private int hoverZone = -1;
        private const int ZoneWidth = 34;

        public PlaceRow(GameEntry entry)
        {
            Entry = entry;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 54;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = entry.Name + ", place " + entry.Id;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; hoverZone = -1; Invalidate(); };
            MouseMove += delegate(object sender, MouseEventArgs e)
            {
                int zone = ZoneAt(e.Location);
                if (zone != hoverZone) { hoverZone = zone; Invalidate(); }
            };
        }

        // Zones from the right edge: 0 = play, then rename / remove / favorite in order of presence.
        private List<string> ZoneNames()
        {
            List<string> zones = new List<string>();
            zones.Add("play");
            if (CanRename) zones.Add("rename");
            if (CanFavorite) zones.Add("favorite");
            if (CanRemove) zones.Add("remove");
            return zones;
        }

        private Rectangle ZoneRect(int index, int count)
        {
            int right = Width - 8;
            int left = right - (count - index) * ZoneWidth;
            return new Rectangle(left, (Height - 30) / 2, ZoneWidth - 2, 30);
        }

        private int ZoneAt(Point p)
        {
            List<string> zones = ZoneNames();
            for (int i = 0; i < zones.Count; i++) if (ZoneRect(i, zones.Count).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            List<string> zones = ZoneNames();
            int zone = ZoneAt(e.Location);
            EventHandler handler = Chosen;
            if (zone >= 0)
            {
                string name = zones[zone];
                handler = name == "play" ? PlayClicked : (name == "rename" ? RenameClicked : (name == "remove" ? RemoveClicked : FavoriteClicked));
            }
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 1, Width - 1, Height - 3);
            if (hover)
            {
                using (GraphicsPath path = Glass.RoundRect(bounds, 14))
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(24, 255, 255, 255))) g.FillPath(fill, path);
                    using (Pen rim = new Pen(Color.FromArgb(46, 255, 255, 255))) g.DrawPath(rim, path);
                }
            }
            Rectangle badge = new Rectangle(10, (Height - 34) / 2, 34, 34);
            using (GraphicsPath circle = new GraphicsPath())
            {
                circle.AddEllipse(badge);
                using (LinearGradientBrush fill = new LinearGradientBrush(badge, Color.FromArgb(150, Theme.A1), Color.FromArgb(150, Theme.A2), 45F)) g.FillPath(fill, circle);
                using (Pen rim = new Pen(Color.FromArgb(90, 255, 255, 255))) g.DrawPath(rim, circle);
            }
            string initial = String.IsNullOrEmpty(Entry.Name) ? "#" : Entry.Name.Substring(0, 1).ToUpperInvariant();
            using (Font initialFont = Theme.Ui(11F, FontStyle.Bold))
            using (StringFormat center = new StringFormat())
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Center;
                g.DrawString(initial, initialFont, white, badge, center);
            }
            List<string> zones = ZoneNames();
            int textRight = ZoneRect(0, zones.Count).Left - 6;
            using (Font nameFont = Theme.Ui(10F, FontStyle.Bold))
            using (Font idFont = Theme.Ui(8F, FontStyle.Regular))
            using (SolidBrush nameBrush = new SolidBrush(Theme.Text))
            using (SolidBrush idBrush = new SolidBrush(Theme.Soft))
            using (StringFormat trim = new StringFormat())
            {
                trim.Trimming = StringTrimming.EllipsisCharacter;
                trim.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Entry.Name, nameFont, nameBrush, new RectangleF(54, 8, Math.Max(20, textRight - 54), 20), trim);
                g.DrawString("Place " + Entry.Id, idFont, idBrush, new RectangleF(54, 29, Math.Max(20, textRight - 54), 16), trim);
            }
            for (int i = 0; i < zones.Count; i++)
            {
                Rectangle r = ZoneRect(i, zones.Count);
                bool zoneHover = hoverZone == i;
                string name = zones[i];
                if (zoneHover)
                {
                    using (GraphicsPath p = Glass.RoundRect(r, 10))
                    using (SolidBrush fill = new SolidBrush(name == "remove" ? Color.FromArgb(70, 255, 100, 130) : Color.FromArgb(46, 255, 255, 255))) g.FillPath(fill, p);
                }
                DrawZoneIcon(g, name, r, zoneHover);
            }
        }

        private void DrawZoneIcon(Graphics g, string name, Rectangle r, bool active)
        {
            float cx = r.X + r.Width / 2F, cy = r.Y + r.Height / 2F;
            Color color = active ? Color.White : Theme.Muted;
            using (Pen pen = new Pen(color, 1.6F))
            using (SolidBrush brush = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (name == "play")
                {
                    using (SolidBrush accent = new SolidBrush(active ? Theme.A2 : Theme.A1)) g.FillEllipse(accent, cx - 11, cy - 11, 22, 22);
                    using (SolidBrush dark = new SolidBrush(Color.FromArgb(10, 12, 24)))
                        g.FillPolygon(dark, new PointF[] { new PointF(cx - 3, cy - 5), new PointF(cx + 5, cy), new PointF(cx - 3, cy + 5) });
                }
                else if (name == "rename")
                {
                    g.DrawLine(pen, cx - 5, cy + 5, cx + 4, cy - 4);
                    g.DrawLine(pen, cx - 6, cy + 6, cx - 3, cy + 5.5F);
                    g.DrawLine(pen, cx + 4, cy - 4, cx + 6, cy - 6);
                }
                else if (name == "remove")
                {
                    g.DrawLine(pen, cx - 4.5F, cy - 4.5F, cx + 4.5F, cy + 4.5F);
                    g.DrawLine(pen, cx + 4.5F, cy - 4.5F, cx - 4.5F, cy + 4.5F);
                }
                else
                {
                    PointF[] star = new PointF[10];
                    for (int i = 0; i < 10; i++)
                    {
                        double ang = -Math.PI / 2 + i * Math.PI / 5;
                        float rad = (i % 2 == 0 ? 7.5F : 3.3F);
                        star[i] = new PointF(cx + (float)Math.Cos(ang) * rad, cy + (float)Math.Sin(ang) * rad + 0.5F);
                    }
                    if (IsFavorite) g.FillPolygon(brush, star);
                    else g.DrawPolygon(pen, star);
                }
            }
        }
    }

    internal sealed class PresetTile : GlassCard
    {
        public readonly string Title;
        public readonly string Tagline;
        public bool Selected;
        public bool Interactive = true;
        private bool hover;

        public PresetTile(string title, string tagline)
        {
            Title = title;
            Tagline = tagline;
            Radius = 18;
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(ControlStyles.Selectable, true);
            MouseEnter += delegate { hover = true; Invalidate(true); };
            MouseLeave += delegate { hover = false; Invalidate(true); };
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); };
            GotFocus += delegate { Invalidate(true); };
            LostFocus += delegate { Invalidate(true); };
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = title + " preset. " + tagline;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Lift = Selected ? 1F : (hover ? 0.8F : 0.4F);
            TintAccent = Selected;
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Glass.Quality(g);
            if (Selected || Focused)
            {
                using (GraphicsPath ring = Glass.RoundRect(new Rectangle(1, 1, Width - 3, Height - 3), Radius))
                using (Pen pen = new Pen(Selected ? Color.FromArgb(230, Theme.A1) : Color.FromArgb(150, Theme.Accent), Selected ? 2F : 1.4F))
                    g.DrawPath(pen, ring);
            }
            using (Font titleFont = Theme.Ui(11.5F, FontStyle.Bold))
            using (Font tagFont = Theme.Ui(8.5F, FontStyle.Regular))
            using (SolidBrush titleBrush = new SolidBrush(Theme.Text))
            using (SolidBrush tagBrush = new SolidBrush(Selected ? Theme.Accent : Theme.Muted))
            using (StringFormat trim = new StringFormat())
            {
                trim.Trimming = StringTrimming.EllipsisCharacter;
                trim.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Title, titleFont, titleBrush, new RectangleF(16, 16, Width - 32, 24), trim);
                g.DrawString(Tagline, tagFont, tagBrush, new RectangleF(16, 42, Width - 32, 20), trim);
            }
            if (Selected)
            {
                using (SolidBrush dot = new SolidBrush(Theme.Mint)) g.FillEllipse(dot, Width - 28, 20, 10, 10);
            }
        }
    }

    internal sealed class StatTile : GlassCard
    {
        public string Caption = "";
        public string Value = "";
        public string Detail = "";
        public Color ValueColor = Theme.Text;

        public StatTile()
        {
            Radius = 18;
            Lift = 0.35F;
        }

        public void Set(string value, string detail, Color color)
        {
            Value = value;
            Detail = detail;
            ValueColor = color;
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Glass.Quality(g);
            using (Font capFont = Theme.Ui(7.5F, FontStyle.Bold))
            using (Font valueFont = Theme.Ui(15F, FontStyle.Bold))
            using (Font detailFont = Theme.Ui(8.5F, FontStyle.Regular))
            using (SolidBrush capBrush = new SolidBrush(Theme.Accent))
            using (SolidBrush valueBrush = new SolidBrush(ValueColor))
            using (SolidBrush detailBrush = new SolidBrush(Theme.Muted))
            using (StringFormat trim = new StringFormat())
            {
                trim.Trimming = StringTrimming.EllipsisCharacter;
                trim.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Caption.ToUpperInvariant(), capFont, capBrush, new RectangleF(16, 12, Width - 32, 16), trim);
                g.DrawString(Value, valueFont, valueBrush, new RectangleF(16, 28, Width - 32, 28), trim);
                g.DrawString(Detail, detailFont, detailBrush, new RectangleF(16, Height - 26, Width - 32, 18), trim);
            }
        }
    }

    internal sealed class FlagRow : Control
    {
        public readonly FlagDefinition Definition;
        private readonly SegmentPicker picker;
        private readonly GlassField field;
        private bool silent;

        public event EventHandler ValueChanged;

        public FlagRow(FlagDefinition definition)
        {
            Definition = definition;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 68;
            AccessibleName = definition.Key;
            if (definition.IsBool)
            {
                picker = new SegmentPicker();
                picker.Items = new string[] { "Auto", "On", "Off" };
                picker.Size = new Size(190, 32);
                picker.AccessibleName = definition.Key + " override";
                picker.SelectedIndexChanged += delegate { if (!silent) Raise(); };
                Controls.Add(picker);
            }
            else
            {
                field = new GlassField();
                field.Size = new Size(130, 36);
                field.Input.Font = Theme.Ui(10F, FontStyle.Regular);
                field.Input.AccessibleName = definition.Key + " value";
                field.Cue = "Auto";
                field.Input.TextChanged += delegate
                {
                    if (silent) return;
                    bool valid = Value != "invalid";
                    field.Input.ForeColor = valid ? Theme.Text : Theme.Danger;
                    if (valid) Raise();
                };
                Controls.Add(field);
            }
            LayoutChildren();
        }

        private void Raise() { if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }

        // null = Auto (no override); "invalid" = unparsable integer text.
        public string Value
        {
            get
            {
                if (picker != null) return picker.SelectedIndex == 1 ? "True" : (picker.SelectedIndex == 2 ? "False" : null);
                string text = field.Input.Text.Trim();
                if (text.Length == 0) return null;
                int parsed;
                if (!Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) return "invalid";
                return parsed.ToString(CultureInfo.InvariantCulture);
            }
        }

        public void SetValue(string value)
        {
            silent = true;
            if (picker != null) picker.SetSelectedSilently(value == "True" ? 1 : (value == "False" ? 2 : 0));
            else
            {
                if (field.Input.Text != (value ?? "")) field.Input.Text = value ?? "";
                field.Input.ForeColor = Theme.Text;
            }
            silent = false;
        }

        private void LayoutChildren()
        {
            Control c = picker != null ? (Control)picker : field;
            if (c == null) return;
            c.Location = new Point(Math.Max(0, Width - c.Width - 12), (Height - c.Height) / 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Control c = picker != null ? (Control)picker : field;
            float textWidth = Math.Max(40, c.Left - 24);
            using (Font keyFont = new Font("Consolas", 9.5F, FontStyle.Bold, GraphicsUnit.Point))
            using (Font descFont = Theme.Ui(8.5F, FontStyle.Regular))
            using (SolidBrush keyBrush = new SolidBrush(Theme.Text))
            using (SolidBrush descBrush = new SolidBrush(Theme.Muted))
            using (StringFormat trim = new StringFormat())
            {
                trim.Trimming = StringTrimming.EllipsisCharacter;
                trim.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Definition.Key, keyFont, keyBrush, new RectangleF(12, 12, textWidth, 20), trim);
                g.DrawString(Definition.Description, descFont, descBrush, new RectangleF(12, 36, textWidth, 20), trim);
            }
            using (Pen line = new Pen(Color.FromArgb(28, 255, 255, 255))) g.DrawLine(line, 8, Height - 1, Width - 8, Height - 1);
        }
    }

    internal sealed class Swatch : Control
    {
        public readonly int Index;
        public bool Selected;
        private bool hover;

        public Swatch(int index)
        {
            Index = index;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(46, 46);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleName = Theme.AccentNames[index] + " accent";
            AccessibleRole = AccessibleRole.RadioButton;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); };
            GotFocus += delegate { Invalidate(); };
            LostFocus += delegate { Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle disc = new Rectangle(7, 7, Width - 15, Height - 15);
            if (hover) disc.Inflate(1, 1);
            using (LinearGradientBrush fill = new LinearGradientBrush(disc, Theme.AccentAt(Index, 0), Theme.AccentAt(Index, 1), 45F)) g.FillEllipse(fill, disc);
            using (Pen rim = new Pen(Color.FromArgb(120, 255, 255, 255))) g.DrawEllipse(rim, disc);
            if (Selected || Focused)
            {
                Rectangle ring = new Rectangle(1, 1, Width - 3, Height - 3);
                using (Pen pen = new Pen(Selected ? Color.White : Color.FromArgb(150, 255, 255, 255), 2F)) g.DrawEllipse(pen, ring);
            }
        }
    }
}
