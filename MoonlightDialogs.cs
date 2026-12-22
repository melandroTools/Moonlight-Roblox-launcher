// Copyright (c) 2026 Melandro. All rights reserved.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal static class Ui
    {
        public static Label Label(string text, float size, FontStyle style, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.Ui(size, style);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoEllipsis = true;
            label.AutoSize = false;
            return label;
        }

        public static MoonButton Button(string text, ButtonKind kind, int width, int height)
        {
            MoonButton button = new MoonButton(text, kind);
            button.Size = new Size(width, height);
            return button;
        }
    }

    internal class GlassDialog : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

        protected readonly Label TitleLabel;

        public GlassDialog(string title, Size size)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = size;
            BackColor = Color.FromArgb(14, 19, 34);
            ForeColor = Theme.Text;
            Font = Theme.Ui(9F, FontStyle.Regular);
            DoubleBuffered = true;
            KeyPreview = true;
            Text = title;
            TitleLabel = Ui.Label(title, 13F, FontStyle.Bold, Theme.Text);
            TitleLabel.SetBounds(24, 18, size.Width - 48, 28);
            Controls.Add(TitleLabel);
            MouseDown += DragWindow;
            TitleLabel.MouseDown += DragWindow;
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); } };
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (LinearGradientBrush fill = new LinearGradientBrush(bounds, Color.FromArgb(24, 30, 54), Color.FromArgb(10, 13, 26), 70F)) g.FillRectangle(fill, bounds);
            using (LinearGradientBrush glow = new LinearGradientBrush(new Rectangle(0, 0, Width, 3), Theme.A1, Theme.A2, 0F)) g.FillRectangle(glow, 0, 0, Width, 3);
            using (Pen border = new Pen(Color.FromArgb(90, 255, 255, 255))) g.DrawRectangle(border, bounds);
        }
    }

    internal static class Dialogs
    {
        // Shows a monospace preview/info body with OK and optional Cancel. Returns true on OK.
        public static bool Confirm(IWin32Window owner, string title, string body, string okText, bool allowCancel)
        {
            using (GlassDialog dialog = new GlassDialog(title, new Size(560, 420)))
            {
                TextBox box = new TextBox();
                box.Multiline = true;
                box.ReadOnly = true;
                box.ScrollBars = ScrollBars.Vertical;
                box.BorderStyle = BorderStyle.None;
                box.BackColor = Color.FromArgb(9, 12, 24);
                box.ForeColor = Theme.Muted;
                box.Font = new Font("Consolas", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
                box.Text = body;
                box.SetBounds(24, 62, 512, 288);
                box.TabStop = false;
                dialog.Controls.Add(box);
                MoonButton ok = Ui.Button(okText, ButtonKind.Primary, 150, 40);
                ok.Location = new Point(560 - 24 - 150, 420 - 24 - 40);
                ok.DialogResult = DialogResult.OK;
                dialog.Controls.Add(ok);
                dialog.AcceptButton = ok;
                if (allowCancel)
                {
                    MoonButton cancel = Ui.Button("Cancel", ButtonKind.Secondary, 110, 40);
                    cancel.Location = new Point(ok.Left - 12 - 110, ok.Top);
                    cancel.DialogResult = DialogResult.Cancel;
                    dialog.Controls.Add(cancel);
                    dialog.CancelButton = cancel;
                }
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        public static string Prompt(IWin32Window owner, string title, string label, string initial)
        {
            using (GlassDialog dialog = new GlassDialog(title, new Size(480, 220)))
            {
                Label caption = Ui.Label(label, 9.5F, FontStyle.Regular, Theme.Muted);
                caption.SetBounds(24, 58, 432, 22);
                dialog.Controls.Add(caption);
                GlassField field = new GlassField();
                field.SetBounds(24, 88, 432, 44);
                field.Input.Text = initial ?? "";
                field.Input.MaxLength = 60;
                dialog.Controls.Add(field);
                MoonButton ok = Ui.Button("Save", ButtonKind.Primary, 120, 40);
                ok.Location = new Point(480 - 24 - 120, 220 - 24 - 40);
                ok.DialogResult = DialogResult.OK;
                dialog.Controls.Add(ok);
                MoonButton cancel = Ui.Button("Cancel", ButtonKind.Secondary, 110, 40);
                cancel.Location = new Point(ok.Left - 12 - 110, ok.Top);
                cancel.DialogResult = DialogResult.Cancel;
                dialog.Controls.Add(cancel);
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;
                dialog.Shown += delegate { field.Input.Focus(); field.Input.SelectAll(); };
                if (dialog.ShowDialog(owner) != DialogResult.OK) return null;
                string value = field.Input.Text.Trim();
                return value.Length == 0 ? null : value;
            }
        }
    }
}
