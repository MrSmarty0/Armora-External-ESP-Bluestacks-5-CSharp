using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AotForms;
using BluestacksRpmWpm;

namespace Armora
{
    public sealed class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WmNclButtonDown = 0xA1;
        private const int HtCaption = 0x2;

        private readonly OverlayForm _overlay;
        private readonly ComboBox _gameCombo;
        private readonly Button _connectBtn;
        private readonly Button _disconnectBtn;
        private readonly Label _statusLbl;
        private readonly Panel _statusDot;
        private readonly Panel _tabContent;
        private readonly Button[] _tabBtns = new Button[3];
        private readonly Panel[] _tabPanels = new Panel[3];
        private readonly System.Windows.Forms.Timer _uiTimer;
        private bool _running = true;
        private bool _connected = false;
        private Thread _dataThread;

        private static readonly Color BgDark = Color.FromArgb(13, 16, 23);
        private static readonly Color CardBg = Color.FromArgb(20, 25, 36);
        private static readonly Color BorderCol = Color.FromArgb(38, 46, 66);
        private static readonly Color Accent = Color.FromArgb(56, 189, 248);
        private static readonly Color TextPrimary = Color.FromArgb(236, 242, 248);
        private static readonly Color TextMuted = Color.FromArgb(148, 163, 184);

        public MainForm()
        {
            Text = "Armora ESP";
            Size = new Size(480, 620);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            _overlay = new OverlayForm();
            _overlay.Show();

            BuildTitleBar();
            BuildConnectionCard(out _gameCombo, out _connectBtn, out _disconnectBtn, out _statusLbl, out _statusDot);
            BuildTabs(out _tabContent);

            _tabPanels[0] = BuildVisualsTab();
            _tabPanels[1] = BuildTuningTab();
            _tabPanels[2] = BuildColorsTab();
            foreach (var p in _tabPanels) _tabContent.Controls.Add(p);
            SelectTab(0);

            new Thread(OverlayLoop)
            {
                IsBackground = true,
                Priority = ThreadPriority.AboveNormal
            }.Start();

            _uiTimer = new System.Windows.Forms.Timer { Interval = 350 };
            _uiTimer.Tick += (_, _) =>
            {
                if (!_connected) return;
                _statusLbl.Text =
                    $"Pkg: {BluestacksMemory.DetectedPackage}  |  InitBase: 0x{Offsets.InitBase:X}\n" +
                    $"Match: {(Core.MatchStatus == 1 ? "IN" : "LOBBY")}  |  Matrix: {(Core.HaveMatrix ? "OK" : "NO")}  |  Entities: {Core.Entities.Count}  |  {_overlay.CurrentFps} FPS";
            };
            _uiTimer.Start();

            FormClosing += (_, _) =>
            {
                _running = false;
                _uiTimer.Stop();
                Data.Stop();
                _overlay.Close();
                BluestacksMemory.Shutdown();
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(BorderCol, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WmNclButtonDown, HtCaption, 0);
            }
        }

        private void BuildTitleBar()
        {
            var bar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.FromArgb(17, 21, 31)
            };
            bar.MouseDown += DragWindow;

            var title = new Label
            {
                Text = "ARMORA",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = Accent,
                Location = new Point(16, 11),
                AutoSize = true
            };
            title.MouseDown += DragWindow;

            var tag = new Label
            {
                Text = "EXTERNAL ESP  •  BS5",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(98, 15),
                AutoSize = true
            };
            tag.MouseDown += DragWindow;

            var topMostBtn = new Button
            {
                Text = "PIN",
                Size = new Size(44, 26),
                Location = new Point(Width - 118, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = CardBg,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            topMostBtn.FlatAppearance.BorderColor = BorderCol;
            topMostBtn.Click += (_, _) =>
            {
                TopMost = !TopMost;
                topMostBtn.ForeColor = TopMost ? Accent : TextMuted;
            };

            var minBtn = new Button
            {
                Text = "—",
                Size = new Size(32, 26),
                Location = new Point(Width - 70, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = CardBg,
                ForeColor = TextPrimary,
                Cursor = Cursors.Hand
            };
            minBtn.FlatAppearance.BorderSize = 0;
            minBtn.Click += (_, _) => WindowState = FormWindowState.Minimized;

            var closeBtn = new Button
            {
                Text = "✕",
                Size = new Size(32, 26),
                Location = new Point(Width - 36, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(153, 27, 27),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.Click += (_, _) => Close();

            bar.Controls.AddRange(new Control[] { title, tag, topMostBtn, minBtn, closeBtn });
            Controls.Add(bar);
        }

        private void BuildConnectionCard(
            out ComboBox gameCombo,
            out Button connectBtn,
            out Button disconnectBtn,
            out Label statusLbl,
            out Panel statusDot)
        {
            var card = new Panel
            {
                Location = new Point(14, 56),
                Size = new Size(Width - 28, 102),
                BackColor = CardBg
            };
            card.Paint += (_, e) =>
            {
                using var p = new Pen(BorderCol);
                e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };

            gameCombo = new ComboBox
            {
                Location = new Point(12, 12),
                Width = 175,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 34, 48),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            gameCombo.Items.AddRange(new object[]
            {
                "Auto Detect",
                "Free Fire MAX",
                "Free Fire (Normal)",
                "Free Fire (India)"
            });
            gameCombo.SelectedIndex = 0;
            var comboRef = gameCombo;
            gameCombo.SelectedIndexChanged += (_, _) =>
            {
                Config.SelectedGamePackage = comboRef.SelectedIndex switch
                {
                    1 => "com.dts.freefiremax",
                    2 => "com.dts.freefireth",
                    3 => "com.garena.game.ffi",
                    _ => "auto"
                };
            };

            connectBtn = new Button
            {
                Text = "Connect",
                Location = new Point(196, 11),
                Size = new Size(116, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            connectBtn.FlatAppearance.BorderSize = 0;
            connectBtn.Click += async (_, _) => await ConnectAsync();

            disconnectBtn = new Button
            {
                Text = "Disconnect",
                Location = new Point(320, 11),
                Size = new Size(118, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(185, 28, 28),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Enabled = false
            };
            disconnectBtn.FlatAppearance.BorderSize = 0;
            disconnectBtn.Click += (_, _) => Disconnect();

            statusDot = new Panel
            {
                Location = new Point(14, 54),
                Size = new Size(10, 10),
                BackColor = TextMuted
            };

            statusLbl = new Label
            {
                Text = "Disconnected — launch BlueStacks & game, then click Connect.",
                Location = new Point(32, 50),
                Size = new Size(406, 42),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = TextMuted
            };

            card.Controls.AddRange(new Control[] { gameCombo, connectBtn, disconnectBtn, statusDot, statusLbl });
            Controls.Add(card);
        }

        private void BuildTabs(out Panel tabContent)
        {
            string[] names = { "VISUALS", "TUNING & FILTERS", "COLORS" };
            int w = (Width - 28) / 3;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btn = new Button
                {
                    Text = names[i],
                    Location = new Point(14 + i * w, 168),
                    Size = new Size(w, 32),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = CardBg,
                    ForeColor = TextMuted,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderColor = BorderCol;
                btn.Click += (_, _) => SelectTab(idx);
                _tabBtns[i] = btn;
                Controls.Add(btn);
            }

            tabContent = new Panel
            {
                Location = new Point(14, 206),
                Size = new Size(Width - 28, Height - 220),
                BackColor = CardBg
            };
            var contentRef = tabContent;
            contentRef.Paint += (_, e) =>
            {
                using var p = new Pen(BorderCol);
                e.Graphics.DrawRectangle(p, 0, 0, contentRef.Width - 1, contentRef.Height - 1);
            };
            Controls.Add(tabContent);
        }

        private void SelectTab(int index)
        {
            for (int i = 0; i < 3; i++)
            {
                bool active = i == index;
                _tabPanels[i].Visible = active;
                _tabBtns[i].BackColor = active ? Color.FromArgb(30, 41, 59) : CardBg;
                _tabBtns[i].ForeColor = active ? Accent : TextMuted;
            }
        }

        private Panel CreateTabPanel() => new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            AutoScroll = true,
            Visible = false
        };

        private Panel BuildVisualsTab()
        {
            var p = CreateTabPanel();
            int y = 14;

            AddToggle(p, "Master ESP", Config.EnableESP, v => Config.EnableESP = v, 16, ref y);
            AddToggle(p, "ESP Boxes", Config.ESPBox, v => Config.ESPBox = v, 16, ref y);
            AddCombo(p, "Box Style", new[] { "Corner", "Full", "Filled" }, (int)Config.BoxStyle,
                idx => Config.BoxStyle = (EspBoxStyle)idx, 16, ref y);

            AddToggle(p, "Snaplines", Config.ESPLine, v => Config.ESPLine = v, 16, ref y);
            AddCombo(p, "Line Origin", new[] { "Top", "Center", "Bottom" }, (int)Config.LineOrigin,
                idx => Config.LineOrigin = (EspLineOrigin)idx, 16, ref y);

            int y2 = 14;
            AddToggle(p, "Skeleton", Config.ESPSkeleton, v => Config.ESPSkeleton = v, 235, ref y2);
            AddToggle(p, "Health Bar", Config.ESPHealth, v => Config.ESPHealth = v, 235, ref y2);
            AddToggle(p, "Player Name", Config.ESPName, v => Config.ESPName = v, 235, ref y2);
            AddToggle(p, "Distance (m)", Config.ESPDistance, v => Config.ESPDistance = v, 235, ref y2);
            AddToggle(p, "Weapon Name", Config.ESPWeapon, v => Config.ESPWeapon = v, 235, ref y2);
            AddToggle(p, "Head Dot", Config.ESPHeadDot, v => Config.ESPHeadDot = v, 235, ref y2);
            AddToggle(p, "HUD Counter", Config.ShowHudBadge, v => Config.ShowHudBadge = v, 235, ref y2);

            return p;
        }

        private Panel BuildTuningTab()
        {
            var p = CreateTabPanel();
            int y = 14;

            AddToggle(p, "Ignore Knocked", Config.IgnoreKnocked, v => Config.IgnoreKnocked = v, 16, ref y);
            y -= 28;
            AddToggle(p, "Ignore Bots", Config.IgnoreBots, v => Config.IgnoreBots = v, 235, ref y);
            y += 6;

            AddSlider(p, "Max Distance", 50, 500, (int)Config.ESPMaxDistance, v => $"{v}m",
                v => Config.ESPMaxDistance = v, ref y);
            AddSlider(p, "Box Thickness", 10, 35, (int)(Config.BoxThickness * 10), v => $"{v / 10f:F1}px",
                v => Config.BoxThickness = v / 10f, ref y);
            AddSlider(p, "Skeleton Thickness", 10, 30, (int)(Config.SkeletonThickness * 10), v => $"{v / 10f:F1}px",
                v => Config.SkeletonThickness = v / 10f, ref y);
            AddSlider(p, "Line Thickness", 10, 30, (int)(Config.LineThickness * 10), v => $"{v / 10f:F1}px",
                v => Config.LineThickness = v / 10f, ref y);
            AddSlider(p, "Text Font Size", 7, 14, (int)Math.Round(Config.FontSize), v => $"{v}pt",
                v => Config.FontSize = v, ref y);
            AddSlider(p, "Box Fill Alpha", 0, 150, Config.BoxFillAlpha, v => $"{v}",
                v => Config.BoxFillAlpha = v, ref y);
            AddSlider(p, "Overlay Delay", 4, 30, Config.OverlaySleepMs, v => $"{v}ms",
                v => Config.OverlaySleepMs = v, ref y);

            return p;
        }

        private Panel BuildColorsTab()
        {
            var p = CreateTabPanel();
            int y = 16;

            AddColorPicker(p, "Enemy Box Color", () => Config.BoxColor, c => Config.BoxColor = c, ref y);
            AddColorPicker(p, "Bot Color", () => Config.BotColor, c => Config.BotColor = c, ref y);
            AddColorPicker(p, "Knocked Color", () => Config.KnockedColor, c => Config.KnockedColor = c, ref y);
            AddColorPicker(p, "Skeleton Color", () => Config.SkeletonColor, c => Config.SkeletonColor = c, ref y);
            AddColorPicker(p, "Snapline Color", () => Config.LineColor, c => Config.LineColor = c, ref y);
            AddColorPicker(p, "Text Color", () => Config.TextColor, c => Config.TextColor = c, ref y);

            var resetBtn = new Button
            {
                Text = "Reset All Defaults",
                Location = new Point(16, y + 12),
                Size = new Size(160, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            resetBtn.FlatAppearance.BorderSize = 0;
            resetBtn.Click += (_, _) =>
            {
                Config.ResetDefaults();
                _tabPanels[0].Controls.Clear();
                _tabPanels[1].Controls.Clear();
                _tabPanels[2].Controls.Clear();
                _tabContent.Controls.Clear();
                _tabPanels[0] = BuildVisualsTab();
                _tabPanels[1] = BuildTuningTab();
                _tabPanels[2] = BuildColorsTab();
                foreach (var tp in _tabPanels) _tabContent.Controls.Add(tp);
                SelectTab(2);
            };
            p.Controls.Add(resetBtn);

            return p;
        }

        private static void AddToggle(Panel parent, string label, bool initial, Action<bool> onChanged, int x, ref int y)
        {
            var cb = new CheckBox
            {
                Text = label,
                Checked = initial,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = TextPrimary,
                Cursor = Cursors.Hand
            };
            cb.CheckedChanged += (_, _) => onChanged(cb.Checked);
            parent.Controls.Add(cb);
            y += 28;
        }

        private static void AddCombo(Panel parent, string label, string[] items, int initialIndex, Action<int> onChanged, int x, ref int y)
        {
            var lbl = new Label
            {
                Text = label,
                Location = new Point(x, y + 3),
                AutoSize = true,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f)
            };
            var cb = new ComboBox
            {
                Location = new Point(x + 76, y),
                Width = 112,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 34, 48),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            cb.Items.AddRange(items);
            cb.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, initialIndex));
            cb.SelectedIndexChanged += (_, _) => onChanged(cb.SelectedIndex);
            parent.Controls.Add(lbl);
            parent.Controls.Add(cb);
            y += 32;
        }

        private static void AddSlider(Panel parent, string label, int min, int max, int initial, Func<int, string> fmt, Action<int> onChanged, ref int y)
        {
            var lbl = new Label
            {
                Text = $"{label}: {fmt(initial)}",
                Location = new Point(16, y),
                AutoSize = true,
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 8.5f)
            };
            var bar = new TrackBar
            {
                Location = new Point(195, y - 4),
                Width = 225,
                Minimum = min,
                Maximum = max,
                Value = Math.Max(min, Math.Min(max, initial)),
                TickStyle = TickStyle.None
            };
            bar.Scroll += (_, _) =>
            {
                onChanged(bar.Value);
                lbl.Text = $"{label}: {fmt(bar.Value)}";
            };
            parent.Controls.Add(lbl);
            parent.Controls.Add(bar);
            y += 38;
        }

        private void AddColorPicker(Panel parent, string label, Func<Color> getter, Action<Color> setter, ref int y)
        {
            var lbl = new Label
            {
                Text = label,
                Location = new Point(16, y + 4),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            var swatch = new Button
            {
                Location = new Point(210, y),
                Size = new Size(72, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = getter(),
                Cursor = Cursors.Hand
            };
            swatch.FlatAppearance.BorderColor = BorderCol;
            swatch.Click += (_, _) =>
            {
                using var dlg = new ColorDialog { Color = getter(), FullOpen = true };
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    setter(dlg.Color);
                    swatch.BackColor = dlg.Color;
                }
            };
            parent.Controls.Add(lbl);
            parent.Controls.Add(swatch);
            y += 34;
        }

        private async Task ConnectAsync()
        {
            _connectBtn.Enabled = false;
            _disconnectBtn.Enabled = false;
            _gameCombo.Enabled = false;
            _statusDot.BackColor = Color.FromArgb(250, 204, 21);
            _statusLbl.ForeColor = Color.FromArgb(250, 204, 21);
            _statusLbl.Text = "Attaching to HD-Player.exe (PVM -> CR3)...";

            string pkg = Config.SelectedGamePackage;
            bool ok = await Task.Run(() =>
                InternalMemory.InitializeExternal(pkg) ||
                InternalMemory.InitializeExternal("auto"));

            if (!ok)
            {
                _statusDot.BackColor = Color.FromArgb(248, 113, 113);
                _statusLbl.ForeColor = Color.FromArgb(248, 113, 113);
                _statusLbl.Text = "Failed to attach HD-Player.exe. Run as Admin with game open.";
                _connectBtn.Enabled = true;
                _gameCombo.Enabled = true;
                return;
            }

            ulong il2cpp = await Task.Run(() => BluestacksMemory.GetModuleBase("libil2cpp.so"));
            if (il2cpp == 0)
            {
                il2cpp = await AdbHelper.ModuleAddrAsync(pkg == "auto" ? "com.dts.freefiremax" : pkg, "libil2cpp.so");
            }

            if (il2cpp == 0)
            {
                BluestacksMemory.Shutdown();
                _statusDot.BackColor = Color.FromArgb(248, 113, 113);
                _statusLbl.ForeColor = Color.FromArgb(248, 113, 113);
                _statusLbl.Text = "Attached to HD-Player.exe, but libil2cpp.so not found.";
                _connectBtn.Enabled = true;
                _gameCombo.Enabled = true;
                return;
            }

            Offsets.Il2Cpp = (uint)il2cpp;
            Offsets.ApplyPackagePreset(BluestacksMemory.DetectedPackage);
            Offsets.DetectInitBase();

            _connected = true;
            Data.IsRunning = true;
            _dataThread = new Thread(Data.Work) { IsBackground = true };
            _dataThread.Start();

            _statusDot.BackColor = Color.FromArgb(74, 222, 128);
            _statusLbl.ForeColor = Color.FromArgb(74, 222, 128);
            _statusLbl.Text = $"Connected: {BluestacksMemory.DetectedPackage} | InitBase: 0x{Offsets.InitBase:X}";
            _disconnectBtn.Enabled = true;
        }

        private void Disconnect()
        {
            _connected = false;
            _disconnectBtn.Enabled = false;
            Data.Stop();
            BluestacksMemory.Shutdown();

            _statusDot.BackColor = TextMuted;
            _statusLbl.ForeColor = TextMuted;
            _statusLbl.Text = "Disconnected";
            _connectBtn.Enabled = true;
            _gameCombo.Enabled = true;
        }

        private void OverlayLoop()
        {
            while (_running)
            {
                if (_overlay.IsHandleCreated && !_overlay.IsDisposed)
                {
                    try { _overlay.SyncToEmulator(); }
                    catch { }
                }
                Thread.Sleep(Core.HaveMatrix ? Math.Max(4, Config.OverlaySleepMs) : 40);
            }
        }
    }
}
