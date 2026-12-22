// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - Ctrl+K command palette and the sidebar account chip.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal sealed class PaletteCommand
    {
        public string Title;
        public string Hint;
        public string Group;
        public MethodInvoker Run;

        public PaletteCommand(string group, string title, string hint, MethodInvoker run)
        {
            Group = group;
            Title = title;
            Hint = hint;
            Run = run;
        }
    }

    // Owner-drawn result list for the palette.
    internal sealed class PaletteList : Control
    {
        private const int RowHeight = 46;
        public readonly List<PaletteCommand> Items = new List<PaletteCommand>();
        private int selected;
        private int top;

        public event EventHandler Chosen;

        public PaletteList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(10, 13, 26);
            TabStop = false;
        }

        public int Selected { get { return selected; } }
        public PaletteCommand Current { get { return selected >= 0 && selected < Items.Count ? Items[selected] : null; } }

        public void SetItems(List<PaletteCommand> items)
        {
            Items.Clear();
            Items.AddRange(items);
            selected = 0;
            top = 0;
            Invalidate();
        }

        private int Visible { get { return Math.Max(1, Height / RowHeight); } }

        public void Move(int delta)
        {
            if (Items.Count == 0) return;
            selected = Math.Max(0, Math.Min(Items.Count - 1, selected + delta));
            if (selected < top) top = selected;
            if (selected >= top + Visible) top = selected - Visible + 1;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = top + e.Y / RowHeight;
            if (index < Items.Count && index != selected) { selected = index; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int index = top + e.Y / RowHeight;
            if (index < Items.Count) { selected = index; if (Chosen != null) Chosen(this, EventArgs.Empty); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Move(e.Delta > 0 ? -1 : 1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            g.Clear(BackColor);
            if (Items.Count == 0)
            {
                using (Font f = Theme.Ui(10F, FontStyle.Regular))
                using (SolidBrush b = new SolidBrush(Theme.Soft))
                    g.DrawString("Nothing matches. Try another word.", f, b, 18, 18);
                return;
            }
            using (Font titleFont = Theme.Ui(10.5F, FontStyle.Bold))
            using (Font hintFont = Theme.Ui(8.5F, FontStyle.Regular))
            using (Font tagFont = Theme.Ui(7.5F, FontStyle.Bold))
            {
                for (int i = top; i < Items.Count && (i - top) * RowHeight < Height; i++)
                {
                    PaletteCommand c = Items[i];
                    Rectangle row = new Rectangle(6, (i - top) * RowHeight + 2, Width - 12, RowHeight - 4);
                    if (i == selected)
                    {
                        using (GraphicsPath path = Glass.RoundRect(row, 12))
                        {
                            using (LinearGradientBrush fill = new LinearGradientBrush(row, Color.FromArgb(70, Theme.A1), Color.FromArgb(40, Theme.A2), 0F)) g.FillPath(fill, path);
                            using (Pen rim = new Pen(Color.FromArgb(90, 255, 255, 255))) g.DrawPath(rim, path);
                        }
                    }
                    using (SolidBrush tb = new SolidBrush(i == selected ? Color.White : Theme.Text))
                    using (SolidBrush hb = new SolidBrush(Theme.Soft))
                    using (SolidBrush gb = new SolidBrush(Theme.Accent))
                    using (StringFormat trim = new StringFormat())
                    {
                        trim.Trimming = StringTrimming.EllipsisCharacter;
                        trim.FormatFlags = StringFormatFlags.NoWrap;
                        g.DrawString(c.Title, titleFont, tb, new RectangleF(row.X + 16, row.Y + 5, row.Width - 150, 20), trim);
                        g.DrawString(c.Hint ?? "", hintFont, hb, new RectangleF(row.X + 16, row.Y + 23, row.Width - 150, 16), trim);
                        StringFormat right = new StringFormat();
                        right.Alignment = StringAlignment.Far;
                        g.DrawString(c.Group.ToUpperInvariant(), tagFont, gb, new RectangleF(row.Right - 130, row.Y + 14, 118, 16), right);
                        right.Dispose();
                    }
                }
            }
        }
    }

    internal sealed class CommandPalette : GlassDialog
    {
        private readonly List<PaletteCommand> all;
        private readonly GlassField field = new GlassField();
        private readonly PaletteList list = new PaletteList();
        private readonly Label footer;
        private PaletteCommand chosen;

        public CommandPalette(List<PaletteCommand> commands) : base("Command palette", new Size(640, 470))
        {
            all = commands;
            TitleLabel.Text = "Go anywhere";
            field.SetBounds(24, 58, 592, 46);
            field.Cue = "Type a command, page or saved place...";
            Controls.Add(field);
            list.SetBounds(24, 116, 592, 290);
            Controls.Add(list);
            footer = Ui.Label("Up / Down to move   ·   Enter to run   ·   Esc to close", 8F, FontStyle.Regular, Theme.Soft);
            footer.SetBounds(24, 424, 592, 22);
            Controls.Add(footer);
            field.Input.TextChanged += delegate { Refilter(); };
            field.Input.KeyDown += OnInputKey;
            list.Chosen += delegate { Accept(); };
            Shown += delegate { field.Input.Focus(); };
            Refilter();
        }

        private void OnInputKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down) { list.Move(1); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Up) { list.Move(-1); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Enter) { Accept(); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); e.Handled = true; e.SuppressKeyPress = true; }
        }

        private void Accept()
        {
            chosen = list.Current;
            if (chosen == null) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        // The command to run once the dialog has closed (so actions can open their own dialogs).
        public PaletteCommand Chosen { get { return chosen; } }

        private void Refilter()
        {
            string[] words = field.Input.Text.Trim().ToLowerInvariant().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<PaletteCommand> hits = new List<PaletteCommand>();
            foreach (PaletteCommand c in all)
            {
                string hay = (c.Title + " " + c.Hint + " " + c.Group).ToLowerInvariant();
                bool ok = true;
                foreach (string w in words) if (hay.IndexOf(w, StringComparison.Ordinal) < 0) { ok = false; break; }
                if (ok) hits.Add(c);
                if (hits.Count >= 60) break;
            }
            list.SetItems(hits);
        }
    }

    // Small sidebar card: avatar + name when connected, a sign-in nudge otherwise.
    internal sealed class AccountChip : Control
    {
        private Bitmap avatar;
        private bool hover;

        public AccountChip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Height = 54;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = "Roblox account";
        }

        public string Name = "";
        public bool SignedIn;

        public Bitmap Avatar
        {
            get { return avatar; }
            set { avatar = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Glass.RoundRect(bounds, 16))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(hover ? 40 : 22, 255, 255, 255))) g.FillPath(fill, path);
                using (Pen rim = new Pen(Color.FromArgb(hover ? 110 : 70, 255, 255, 255))) g.DrawPath(rim, path);
            }
            Rectangle disc = new Rectangle(9, (Height - 34) / 2, 34, 34);
            using (GraphicsPath circle = new GraphicsPath())
            {
                circle.AddEllipse(disc);
                if (avatar != null && SignedIn)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(circle, CombineMode.Intersect);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(avatar, disc);
                    g.Restore(state);
                }
                else
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(disc, Color.FromArgb(90, Theme.A1), Color.FromArgb(90, Theme.A2), 45F)) g.FillPath(fill, circle);
                    using (Font f = Theme.Ui(12F, FontStyle.Bold))
                    using (SolidBrush b = new SolidBrush(Color.White))
                    using (StringFormat center = new StringFormat())
                    {
                        center.Alignment = StringAlignment.Center;
                        center.LineAlignment = StringAlignment.Center;
                        string letter = SignedIn && Name.Length > 0 ? Name.Substring(0, 1).ToUpperInvariant() : "+";
                        g.DrawString(letter, f, b, new RectangleF(disc.X, disc.Y, disc.Width, disc.Height), center);
                    }
                }
                using (LinearGradientBrush ring = new LinearGradientBrush(disc, Theme.A1, Theme.A2, 45F))
                using (Pen p = new Pen(ring, 1.6F)) g.DrawEllipse(p, disc);
            }
            using (Font titleFont = Theme.Ui(9F, FontStyle.Bold))
            using (Font subFont = Theme.Ui(7.5F, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(Theme.Text))
            using (SolidBrush sb = new SolidBrush(SignedIn ? Theme.Mint : Theme.Soft))
            using (StringFormat trim = new StringFormat())
            {
                trim.Trimming = StringTrimming.EllipsisCharacter;
                trim.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(SignedIn ? Name : "Connect Roblox", titleFont, tb, new RectangleF(52, 10, Width - 60, 18), trim);
                g.DrawString(SignedIn ? "CONNECTED" : "SIGN IN WITH OAUTH", subFont, sb, new RectangleF(52, 29, Width - 60, 14), trim);
            }
        }
    }
}
