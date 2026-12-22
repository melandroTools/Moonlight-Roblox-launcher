// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.3 - Pulse page: a live look at the Roblox session on this PC.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    // A tiny sparkline drawn from the values a tile keeps around.
    internal sealed class Sparkline : Control
    {
        private readonly List<float> values = new List<float>();

        public Color Tint = Theme.Accent;
        public bool Empty = true;

        public Sparkline()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        public void Push(float value)
        {
            values.Add(value);
            while (values.Count > 48) values.RemoveAt(0);
            Empty = values.Count < 2;
            Invalidate();
        }

        public void Clear()
        {
            values.Clear();
            Empty = true;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle bounds = new Rectangle(0, 0, Math.Max(2, Width - 1), Math.Max(2, Height - 1));
            using (GraphicsPath path = Glass.RoundRect(bounds, 10))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(18, 255, 255, 255))) g.FillPath(fill, path);
                if (Empty)
                {
                    using (Pen dotted = new Pen(Color.FromArgb(70, Theme.Muted), 1F))
                    {
                        dotted.DashStyle = DashStyle.Dot;
                        g.DrawLine(dotted, bounds.X + 10, bounds.Bottom - 10, bounds.Right - 10, bounds.Bottom - 10);
                    }
                    return;
                }
                float min = values[0], max = values[0];
                for (int i = 1; i < values.Count; i++)
                {
                    if (values[i] < min) min = values[i];
                    if (values[i] > max) max = values[i];
                }
                float span = max - min;
                if (span < 0.0001F) span = 1F;
                PointF[] points = new PointF[values.Count];
                float stepX = (bounds.Width - 14F) / Math.Max(1, values.Count - 1);
                for (int i = 0; i < values.Count; i++)
                {
                    float x = bounds.X + 7 + i * stepX;
                    float y = bounds.Bottom - 8 - ((values[i] - min) / span) * (bounds.Height - 16);
                    points[i] = new PointF(x, y);
                }
                g.SetClip(path);
                using (GraphicsPath line = new GraphicsPath())
                {
                    line.AddLines(points);
                    using (Pen glow = new Pen(Color.FromArgb(70, Tint), 4F)) { glow.LineJoin = LineJoin.Round; g.DrawPath(glow, line); }
                    using (Pen pen = new Pen(Tint, 1.8F)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, line); }
                }
                g.ResetClip();
                PointF last = points[points.Length - 1];
                using (SolidBrush dot = new SolidBrush(Tint)) g.FillEllipse(dot, last.X - 2.5F, last.Y - 2.5F, 5F, 5F);
            }
        }
    }

    internal sealed class PulsePage : PageBase
    {
        private readonly GlassCard statusCard;
        private readonly GlassCard cpuCard;
        private readonly GlassCard memoryCard;
        private readonly GlassCard uptimeCard;
        private readonly GlassCard graphCard;
        private readonly GlassCard logCard;
        private readonly Label eyebrow;
        private readonly Label title;
        private readonly Label subtitleLabel;
        private readonly Label statusValue;
        private readonly Label statusDetail;
        private readonly Label cpuValue;
        private readonly Label cpuDetail;
        private readonly Label memoryValue;
        private readonly Label memoryDetail;
        private readonly Label uptimeValue;
        private readonly Label uptimeDetail;
        private readonly Label graphTitle;
        private readonly Label graphHint;
        private readonly Label logTitle;
        private readonly Label logEmpty;
        private readonly Sparkline cpuSpark;
        private readonly Sparkline memorySpark;
        private readonly MoonButton refreshButton;
        private readonly MoonButton logsButton;
        private readonly MoonButton copyButton;
        private readonly RowHost logHost;
        private readonly Timer ticker = new Timer();
        private readonly List<Control> logRows = new List<Control>();

        private Process tracked;
        private DateTime trackedStart = DateTime.MinValue;
        private int lastCpuSample;
        private int lastMemorySample;
        private float lastCpuPercent;
        private float lastMemoryMb;
        private bool running;
        private bool refreshing;

        public PulsePage(MainForm shell) : base(shell)
        {
            eyebrow = Ui.Label("PULSE", 8.5F, FontStyle.Bold, Theme.Accent);
            Controls.Add(eyebrow);
            title = Ui.Label("Session pulse", 22F, FontStyle.Bold, Theme.Text);
            Controls.Add(title);
            subtitleLabel = Ui.Label("A live read on the Roblox session running on this PC. Nothing leaves your machine.", 9.5F, FontStyle.Regular, Theme.Muted);
            Controls.Add(subtitleLabel);

            statusCard = NewCard(true);
            statusValue = Ui.Label("Idle", 18F, FontStyle.Bold, Theme.Text);
            statusCard.Controls.Add(statusValue);
            statusDetail = Ui.Label("Roblox is not running", 9F, FontStyle.Regular, Theme.Muted);
            statusCard.Controls.Add(statusDetail);

            cpuCard = NewCard(false);
            cpuValue = Ui.Label("—", 16F, FontStyle.Bold, Theme.Text);
            cpuCard.Controls.Add(cpuValue);
            cpuDetail = Ui.Label("CPU across all cores", 8.5F, FontStyle.Regular, Theme.Muted);
            cpuCard.Controls.Add(cpuDetail);
            cpuSpark = new Sparkline();
            cpuCard.Controls.Add(cpuSpark);

            memoryCard = NewCard(false);
            memoryValue = Ui.Label("—", 16F, FontStyle.Bold, Theme.Text);
            memoryCard.Controls.Add(memoryValue);
            memoryDetail = Ui.Label("Working set", 8.5F, FontStyle.Regular, Theme.Muted);
            memoryCard.Controls.Add(memoryDetail);
            memorySpark = new Sparkline();
            memoryCard.Controls.Add(memorySpark);

            uptimeCard = NewCard(false);
            uptimeValue = Ui.Label("—", 16F, FontStyle.Bold, Theme.Text);
            uptimeCard.Controls.Add(uptimeValue);
            uptimeDetail = Ui.Label("Session length", 8.5F, FontStyle.Regular, Theme.Muted);
            uptimeCard.Controls.Add(uptimeDetail);

            graphCard = NewCard(false);
            graphTitle = Ui.Label("Session graph", 10F, FontStyle.Bold, Theme.Text);
            graphCard.Controls.Add(graphTitle);
            graphHint = Ui.Label("CPU and memory sampled every 2 seconds while Roblox runs.", 8.5F, FontStyle.Regular, Theme.Muted);
            graphCard.Controls.Add(graphHint);

            logCard = NewCard(false);
            logTitle = Ui.Label("Recent Roblox log lines", 10F, FontStyle.Bold, Theme.Text);
            logCard.Controls.Add(logTitle);
            logHost = new RowHost();
            logHost.Gap = 2;
            logCard.Controls.Add(logHost);
            logEmpty = Ui.Label("No Roblox log found yet. Launch an experience and come back.", 9F, FontStyle.Regular, Theme.Soft);
            logCard.Controls.Add(logEmpty);

            refreshButton = Ui.Button("Refresh", ButtonKind.Secondary, 108, 34);
            refreshButton.Click += delegate { RefreshPulse(true); };
            Controls.Add(refreshButton);
            logsButton = Ui.Button("Open logs", ButtonKind.Quiet, 108, 34);
            logsButton.Click += delegate { OpenLogsFolder(); };
            Controls.Add(logsButton);
            copyButton = Ui.Button("Copy summary", ButtonKind.Quiet, 132, 34);
            copyButton.Click += delegate { CopySummary(); };
            Controls.Add(copyButton);

            Resize += delegate { LayoutPage(); };
            ticker.Interval = 2000;
            ticker.Tick += delegate { RefreshPulse(false); };
            VisibleChanged += delegate
            {
                if (Visible) { RefreshPulse(true); ticker.Start(); }
                else ticker.Stop();
            };
            Disposed += delegate { ticker.Dispose(); if (tracked != null) tracked.Dispose(); };
            LayoutPage();
        }

        private static GlassCard NewCard(bool accent)
        {
            GlassCard card = new GlassCard();
            card.Radius = 22;
            card.Lift = accent ? 0.7F : 0.35F;
            card.TintAccent = accent;
            card.AnimatedRim = accent;
            return card;
        }

        private void LayoutPage()
        {
            int w = Width;
            int h = Height;
            eyebrow.SetBounds(4, 0, 400, 16);
            title.SetBounds(3, 16, 700, 38);
            subtitleLabel.SetBounds(4, 54, 900, 20);
            refreshButton.Location = new Point(w - 360, 44);
            logsButton.Location = new Point(w - 242, 44);
            copyButton.Location = new Point(w - 132, 44);

            int top = 84;
            int gap = 12;
            int statusWidth = Math.Max(220, (w - gap * 3) / 4);
            statusCard.SetBounds(0, top, statusWidth, 110);
            int small = (w - statusWidth - gap * 3) / 3;
            int x = statusWidth + gap;
            cpuCard.SetBounds(x, top, small, 110);
            memoryCard.SetBounds(x + small + gap, top, small, 110);
            uptimeCard.SetBounds(x + (small + gap) * 2, top, small, 110);

            statusValue.SetBounds(20, 24, statusWidth - 40, 34);
            statusDetail.SetBounds(20, 62, statusWidth - 40, 20);
            cpuValue.SetBounds(18, 14, small - 36, 28);
            cpuDetail.SetBounds(18, 42, small - 36, 18);
            cpuSpark.SetBounds(12, 66, small - 24, 38);
            memoryValue.SetBounds(18, 14, small - 36, 28);
            memoryDetail.SetBounds(18, 42, small - 36, 18);
            memorySpark.SetBounds(12, 66, small - 24, 38);
            uptimeValue.SetBounds(18, 14, small - 36, 28);
            uptimeDetail.SetBounds(18, 42, small - 36, 18);

            int graphTop = top + 110 + gap;
            int graphHeight = Math.Max(120, Math.Min(180, (h - graphTop - gap - 40) / 3));
            graphCard.SetBounds(0, graphTop, w, graphHeight);
            graphTitle.SetBounds(20, 14, 300, 20);
            graphHint.SetBounds(20, 36, w - 40, 18);            int logTop = graphTop + graphHeight + gap;
            int logHeight = Math.Max(150, h - logTop);
            logCard.SetBounds(0, logTop, w, logHeight);
            logTitle.SetBounds(20, 14, 400, 20);
            logEmpty.SetBounds(20, 44, w - 40, 20);
            logHost.SetBounds(12, 44, w - 24, logHeight - 56);
        }

        public override void OnShown()
        {
            LayoutPage();
            RefreshPulse(true);
            ticker.Start();
        }

        private static Process FindRoblox()
        {
            Process[] list = Process.GetProcessesByName("RobloxPlayerBeta");
            if (list.Length == 0) return null;
            Process newest = list[0];
            for (int i = 1; i < list.Length; i++)
            {
                try { if (list[i].StartTime > newest.StartTime) newest = list[i]; }
                catch { }
            }
            for (int i = 0; i < list.Length; i++) if (list[i] != newest) list[i].Dispose();
            return newest;
        }

        private void RefreshPulse(bool readLog)
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                Process found = FindRoblox();
                if (found == null)
                {
                    if (tracked != null) { tracked.Dispose(); tracked = null; }
                    running = false;
                    statusValue.Text = "Idle";
                    statusValue.ForeColor = Theme.Muted;
                    statusDetail.Text = "Roblox is not running on this PC";
                    cpuValue.Text = "—";
                    memoryValue.Text = "—";
                    uptimeValue.Text = "—";
                    cpuSpark.Clear();
                    memorySpark.Clear();
                    if (readLog) LoadLogTail();
                    return;
                }

                if (tracked == null || tracked.Id != found.Id)
                {
                    if (tracked != null) tracked.Dispose();
                    tracked = found;
                    try { trackedStart = tracked.StartTime; } catch { trackedStart = DateTime.Now; }
                    lastCpuSample = 0;
                    lastMemorySample = 0;
                    cpuSpark.Clear();
                    memorySpark.Clear();
                }
                else found.Dispose();

                try { tracked.Refresh(); } catch { }
                running = true;
                statusValue.Text = "Roblox is running";
                statusValue.ForeColor = Theme.Mint;
                statusDetail.Text = "PID " + tracked.Id + "  ·  " + Environment.ProcessorCount + " CPU threads";

                float cpu = SampleCpu();
                float memory = SampleMemory();
                cpuValue.Text = cpu.ToString("0.0") + "%";
                cpuValue.ForeColor = cpu > 70F ? Theme.Warn : Theme.Text;
                memoryValue.Text = memory.ToString("0") + " MB";
                cpuSpark.Tint = Theme.Accent;
                memorySpark.Tint = Theme.A2;
                if (cpu >= 0F) cpuSpark.Push(cpu);
                if (memory >= 0F) memorySpark.Push(memory);

                TimeSpan span = DateTime.Now - trackedStart;
                if (span.TotalSeconds < 0) span = TimeSpan.Zero;
                uptimeValue.Text = span.TotalHours >= 1 ? span.ToString("hh\\:mm\\:ss") : span.ToString("mm\\:ss");
                uptimeDetail.Text = "Session length";
                if (readLog) LoadLogTail();
            }
            catch (Exception ex)
            {
                Diagnostics.Write("Pulse refresh failed: " + ex.Message);
                statusDetail.Text = "Could not read the session: " + ex.Message;
            }
            finally { refreshing = false; }
        }

        private float SampleCpu()
        {
            try
            {
                int total = (int)tracked.TotalProcessorTime.TotalMilliseconds;
                if (lastCpuSample == 0) { lastCpuSample = total; return -1F; }
                int delta = total - lastCpuSample;
                lastCpuSample = total;
                float percent = delta / (float)(Environment.ProcessorCount * 2000) * 100F;
                if (percent < 0F) percent = 0F;
                if (percent > 100F) percent = 100F;
                lastCpuPercent = percent;
                return percent;
            }
            catch { return -1F; }
        }

        private float SampleMemory()
        {
            try
            {
                int bytes = (int)tracked.WorkingSet64;
                if (bytes == lastMemorySample && lastMemorySample != 0) return lastMemoryMb;
                lastMemorySample = bytes;
                lastMemoryMb = bytes / 1048576F;
                return lastMemoryMb;
            }
            catch { return -1F; }
        }

        private string LogPath()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string folder = Path.Combine(local, "Roblox", "logs");
            if (!Directory.Exists(folder)) return "";
            string newest = "";
            DateTime stamp = DateTime.MinValue;
            try
            {
                foreach (string file in Directory.GetFiles(folder, "*.log"))
                {
                    DateTime written = File.GetLastWriteTimeUtc(file);
                    if (written > stamp) { stamp = written; newest = file; }
                }
            }
            catch { }
            return newest;
        }

        private void LoadLogTail()
        {
            string path = LogPath();
            List<Control> rows = new List<Control>();
            if (path.Length == 0)
            {
                logHost.SetRows(rows, true);
                logEmpty.Visible = true;
                logTitle.Text = "Recent Roblox log lines";
                return;
            }
            try
            {
                string[] lines = TailLines(path, 80);
                for (int i = lines.Length - 1; i >= 0 && rows.Count < 9; i--)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0) continue;
                    rows.Add(LogRow(line));
                }
                logTitle.Text = "Recent Roblox log lines  ·  " + Path.GetFileName(path);
            }
            catch (Exception ex)
            {
                Diagnostics.Write("Log read failed: " + ex.Message);
            }
            logHost.SetRows(rows, true);
            logEmpty.Visible = rows.Count == 0;
        }

        private static Control LogRow(string text)
        {
            Label label = Ui.Label(text, 8.5F, FontStyle.Regular, Theme.Muted);
            label.AutoEllipsis = true;
            label.Height = 22;
            label.Padding = new Padding(8, 0, 8, 0);
            label.MouseEnter += delegate { label.ForeColor = Theme.Text; };
            label.MouseLeave += delegate { label.ForeColor = Theme.Muted; };
            return label;
        }

        // Reads the last few lines without pulling a huge log into memory.
        private static string[] TailLines(string path, int count)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long length = stream.Length;
                int window = (int)Math.Min(length, 64 * 1024);
                stream.Seek(-window, SeekOrigin.End);
                byte[] buffer = new byte[window];
                int read = stream.Read(buffer, 0, window);
                string text = System.Text.Encoding.UTF8.GetString(buffer, 0, read);
                string[] split = text.Replace("\r\n", "\n").Split('\n');
                if (split.Length <= count) return split;
                string[] tail = new string[count];
                Array.Copy(split, split.Length - count, tail, 0, count);
                return tail;
            }
        }

        private void OpenLogsFolder()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string folder = Path.Combine(local, "Roblox", "logs");
            if (!Directory.Exists(folder)) { Shell.SetStatus("No Roblox logs folder yet.", StatusKind.Warn); return; }
            try { Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true }); }
            catch (Exception ex) { Shell.SetStatus("Couldn't open the folder: " + ex.Message, StatusKind.Error); }
        }

        private void CopySummary()
        {
            try
            {
                string summary = "Moonlight Pulse" + Environment.NewLine
                    + "Roblox: " + (running ? "running" : "not running") + Environment.NewLine
                    + (running ? "CPU: " + lastCpuPercent.ToString("0.0") + "%  Memory: " + lastMemoryMb.ToString("0") + " MB" + Environment.NewLine : "")
                    + "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                Clipboard.SetText(summary);
                Shell.SetStatus("Pulse summary copied.", StatusKind.Ok);
            }
            catch (Exception ex) { Shell.SetStatus("Couldn't use the clipboard: " + ex.Message, StatusKind.Error); }
        }
    }
}
