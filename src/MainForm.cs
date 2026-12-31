using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MemoryManager
{
    public class MainForm : Form
    {
        private readonly ProcessMonitor _monitor = new ProcessMonitor();
        private readonly AppSettings _settings;
        private readonly RamHardwareInfo _ramHw;
        private List<AppGroupEntry> _latestEntries = new List<AppGroupEntry>();

        private Timer _refreshTimer;
        private Timer _animTimer;
        private bool _paused;
        private bool _reallyExit;

        private Panel _body;
        private SlidingTabBar _tabBar;
        private Panel _pageApps, _pageLog, _pageSettings;

        private Label _lblRamValue, _lblRamHw, _lblRamFree, _lblVirtValue, _lblVirtFree, _lblCpuValue, _lblOpenCount, _lblBgCount, _lblAutoState;
        private AnimatedBar _ramBar, _virtBar, _cpuBar;
        private SparklineControl _ramSpark;
        private ToggleSwitch _tglAutoClose;
        private StepperControl _stpIdle, _stpMinRam;
        private ActionButton _btnPause;

        private TextBox _txtSearch;
        private ThemedListView _lvOpen, _lvBg;
        private ListBox _lstLog;
        private NotifyIcon _trayIcon;

        private readonly List<ActionButton> _buttons = new List<ActionButton>();

        public MainForm()
        {
            _settings = AppSettings.Load();
            Theme.Apply(_settings.ThemeName, _settings.TextSize);
            _ramHw = RamHardwareInfo.Read();
            DoubleBuffered = true;

            Text = "Memory Manager";
            ShowIcon = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            Size = new Size(1120, 700);
            MinimumSize = new Size(920, 560);
            StartPosition = FormStartPosition.CenterScreen;

            BuildUi();
            InitTray();
            Log("Memory Manager started · " + _ramHw.Summary);

            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();

            _refreshTimer = new Timer { Interval = _settings.RefreshSeconds * 1000 };
            _refreshTimer.Tick += delegate { if (!_paused) RefreshNow(); };
            _refreshTimer.Start();

            RefreshNow();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBarTheme(Handle);
            MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
        }

        private void RebuildTheme()
        {
            int activeTab = _tabBar != null ? _tabBar.SelectedIndex : 0;
            Theme.Apply(_settings.ThemeName, _settings.TextSize);
            Theme.ApplyTitleBarTheme(Handle);
            if (_body != null)
            {
                Controls.Remove(_body);
                _body.Dispose();
            }
            _buttons.Clear();
            BuildUi();
            _tabBar.SelectedIndex = activeTab;
            SwitchPage(activeTab);
            RefreshNow();
        }

        private void BuildUi()
        {
            BackColor = Theme.BgWindow;
            ForeColor = Theme.TextPrimary;
            Font = Theme.UiFont(9f, FontStyle.Regular);

            _body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow, Padding = new Padding(16, 14, 16, 14) };

            // Top KPI Grid (responsive 5-column layout)
            var kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 108,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Theme.BgWindow,
                Margin = new Padding(0)
            };
            kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29f));
            kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 13f));
            kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12f));
            kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));

            // Card 1: Physical RAM + DDR/MHz/Slots + sparkline
            var cardRam = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0), Padding = new Padding(12, 10, 12, 10) };
            var ramCap = MakeLabel("PHYSICAL RAM", 7.2f, FontStyle.Bold, Theme.TextDim, new Point(12, 10));
            _lblRamValue = MakeLabel("...", 12.5f, FontStyle.Bold, Theme.Accent, new Point(12, 26));
            _lblRamHw = MakeLabel(_ramHw.Summary, 7.3f, FontStyle.Bold, Theme.TextSecondary, new Point(12, 52));
            _lblRamFree = MakeLabel("", 7.3f, FontStyle.Regular, Theme.TextDim, new Point(12, 68));
            _ramBar = new AnimatedBar { Location = new Point(12, 88), Size = new Size(160, 7), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _ramSpark = new SparklineControl { Size = new Size(90, 64), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(cardRam.Width - 102, 20) };
            cardRam.Resize += delegate
            {
                int sparkW = Math.Max(58, Math.Min(98, cardRam.Width / 3));
                _ramSpark.Size = new Size(sparkW, 66);
                _ramSpark.Location = new Point(cardRam.Width - sparkW - 12, 20);
                _ramBar.Width = Math.Max(60, cardRam.Width - sparkW - 36);
            };
            cardRam.Controls.AddRange(new Control[] { ramCap, _lblRamValue, _lblRamHw, _lblRamFree, _ramBar, _ramSpark });
            kpiGrid.Controls.Add(cardRam, 0, 0);

            // Card 2: Virtual Memory (Commit / Pagefile)
            var cardVirt = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
            var virtCap = MakeLabel("VIRTUAL MEMORY", 7.2f, FontStyle.Bold, Theme.TextDim, new Point(12, 10));
            _lblVirtValue = MakeLabel("...", 12.5f, FontStyle.Bold, Theme.Accent2, new Point(12, 26));
            _lblVirtFree = MakeLabel("Committed / Pagefile", 7.3f, FontStyle.Regular, Theme.TextDim, new Point(12, 54));
            _virtBar = new AnimatedBar { Location = new Point(12, 88), Size = new Size(120, 7), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            cardVirt.Resize += delegate { _virtBar.Width = Math.Max(60, cardVirt.Width - 24); };
            cardVirt.Controls.AddRange(new Control[] { virtCap, _lblVirtValue, _lblVirtFree, _virtBar });
            kpiGrid.Controls.Add(cardVirt, 1, 0);

            // Card 3: CPU
            var cardCpu = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
            var cpuCap = MakeLabel("CPU", 7.2f, FontStyle.Bold, Theme.TextDim, new Point(12, 10));
            _lblCpuValue = MakeLabel("0.0%", 14f, FontStyle.Bold, Theme.TextPrimary, new Point(12, 30));
            _cpuBar = new AnimatedBar { Location = new Point(12, 88), Size = new Size(90, 7), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            cardCpu.Resize += delegate { _cpuBar.Width = Math.Max(48, cardCpu.Width - 24); };
            cardCpu.Controls.AddRange(new Control[] { cpuCap, _lblCpuValue, _cpuBar });
            kpiGrid.Controls.Add(cardCpu, 2, 0);

            // Card 4: Open / Background counts
            var cardCounts = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
            var openCap = MakeLabel("OPEN", 7.2f, FontStyle.Bold, Theme.TextDim, new Point(12, 10));
            _lblOpenCount = MakeLabel("0", 14f, FontStyle.Bold, Theme.Good, new Point(12, 26));
            var bgCap = MakeLabel("BG", 7.2f, FontStyle.Bold, Theme.TextDim, new Point(12, 58));
            _lblBgCount = MakeLabel("0", 11.5f, FontStyle.Bold, Theme.TextSecondary, new Point(12, 74));
            cardCounts.Controls.AddRange(new Control[] { openCap, _lblOpenCount, bgCap, _lblBgCount });
            kpiGrid.Controls.Add(cardCounts, 3, 0);

            // Card 5: Auto-Close Engine with stylish < 60 > steppers
            var cardAuto = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var autoCap = MakeLabel("AUTO-CLOSE TIMER", 7.2f, FontStyle.Bold, Theme.TextDim, new Point(12, 10));
            _tglAutoClose = new ToggleSwitch { Location = new Point(12, 29) };
            _tglAutoClose.SetCheckedImmediate(_settings.AutoCloseEnabled);
            _tglAutoClose.CheckedChanged += delegate
            {
                _settings.AutoCloseEnabled = _tglAutoClose.Checked;
                _settings.Save();
                _lblAutoState.Text = _settings.AutoCloseEnabled ? "ON" : "OFF";
                _lblAutoState.ForeColor = _settings.AutoCloseEnabled ? Theme.Good : Theme.TextDim;
                Log("Auto-Close turned " + (_settings.AutoCloseEnabled ? "ON" : "OFF") + ".");
            };
            _lblAutoState = MakeLabel(_settings.AutoCloseEnabled ? "ON" : "OFF", 8.5f, FontStyle.Bold, _settings.AutoCloseEnabled ? Theme.Good : Theme.TextDim, new Point(58, 32));
            _btnPause = MakeButton(cardAuto, _paused ? "Resume" : "Pause", 72, false);
            _btnPause.Location = new Point(cardAuto.Width - 84, 24);
            _btnPause.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnPause.Click += delegate
            {
                _paused = !_paused;
                _btnPause.Text = _paused ? "Resume" : "Pause";
                Log(_paused ? "Monitoring paused." : "Monitoring resumed.");
            };

            _stpIdle = new StepperControl { Location = new Point(12, 65), Size = new Size(102, 28), Minimum = 1, Maximum = 1440, StepAmount = 5, Suffix = " m", Value = _settings.IdleMinutes };
            _stpIdle.ValueChanged += delegate { _settings.IdleMinutes = _stpIdle.Value; _settings.Save(); };

            _stpMinRam = new StepperControl { Location = new Point(120, 65), Size = new Size(112, 28), Minimum = 0, Maximum = 16384, StepAmount = 50, Suffix = " MB", Value = _settings.MinRamMb };
            _stpMinRam.ValueChanged += delegate { _settings.MinRamMb = _stpMinRam.Value; _settings.Save(); };

            cardAuto.Controls.AddRange(new Control[] { autoCap, _tglAutoClose, _lblAutoState, _stpIdle, _stpMinRam });
            kpiGrid.Controls.Add(cardAuto, 4, 0);

            // Navigation Tabs (no Recommendations tab)
            var navRow = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Theme.BgWindow, Padding = new Padding(0, 8, 0, 2) };
            _tabBar = new SlidingTabBar { Dock = DockStyle.Fill };
            _tabBar.SetTabs("Apps", "Activity Log", "Settings");
            _tabBar.SelectedIndexChanged += delegate { SwitchPage(_tabBar.SelectedIndex); };
            navRow.Controls.Add(_tabBar);

            // Page Host
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow, Padding = new Padding(0, 4, 0, 0) };
            _pageApps = BuildAppsPage();
            _pageLog = BuildLogPage();
            _pageSettings = BuildSettingsPage();
            _pageLog.Visible = false;
            _pageSettings.Visible = false;

            host.Controls.Add(_pageApps);
            host.Controls.Add(_pageLog);
            host.Controls.Add(_pageSettings);

            _body.Controls.Add(host);
            _body.Controls.Add(navRow);
            _body.Controls.Add(kpiGrid);
            Controls.Add(_body);
        }

        private Panel BuildAppsPage()
        {
            var page = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow };

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Theme.BgWindow };
            _txtSearch = new TextBox
            {
                Location = new Point(0, 7),
                Width = 240,
                BackColor = Theme.BgCard,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.UiFont(9f, FontStyle.Regular)
            };
            _txtSearch.TextChanged += delegate { RenderTables(); };
            toolbar.Controls.Add(_txtSearch);

            var lblFilter = MakeLabel("Search apps", 7.8f, FontStyle.Regular, Theme.TextDim, new Point(248, 11));
            toolbar.Controls.Add(lblFilter);

            var btnClose = MakeButton(toolbar, "Close Selected", 116, true);
            btnClose.Location = new Point(332, 4);
            btnClose.Click += OnCloseSelected;

            var btnWhitelist = MakeButton(toolbar, "Whitelist", 92, false);
            btnWhitelist.Location = new Point(456, 4);
            btnWhitelist.Click += OnToggleWhitelist;

            var btnRefresh = MakeButton(toolbar, "Refresh", 86, false);
            btnRefresh.Location = new Point(556, 4);
            btnRefresh.Click += delegate { RefreshNow(); };

            // TWO-COLUMN SPLIT: Left = Open Apps, Right = Background Apps
            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.BgWindow };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            var leftCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(8) };
            var leftTitle = new Label { Text = "OPEN APPS  (Visible Windows)", Dock = DockStyle.Top, Height = 26, ForeColor = Theme.TextSecondary, Font = Theme.UiFont(7.6f, FontStyle.Bold), BackColor = Theme.BgCard, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0) };
            _lvOpen = CreateAppsListView();
            _lvOpen.SelectedIndexChanged += delegate { if (_lvOpen.SelectedItems.Count > 0) _lvBg.SelectedItems.Clear(); };
            leftCard.Controls.Add(_lvOpen);
            leftCard.Controls.Add(leftTitle);

            var rightCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Padding = new Padding(8) };
            var rightTitle = new Label { Text = "BACKGROUND APPS  (No Visible Window)", Dock = DockStyle.Top, Height = 26, ForeColor = Theme.TextSecondary, Font = Theme.UiFont(7.6f, FontStyle.Bold), BackColor = Theme.BgCard, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0) };
            _lvBg = CreateAppsListView();
            _lvBg.SelectedIndexChanged += delegate { if (_lvBg.SelectedItems.Count > 0) _lvOpen.SelectedItems.Clear(); };
            rightCard.Controls.Add(_lvBg);
            rightCard.Controls.Add(rightTitle);

            split.Controls.Add(leftCard, 0, 0);
            split.Controls.Add(rightCard, 1, 0);

            page.Controls.Add(split);
            page.Controls.Add(toolbar);
            return page;
        }

        private ThemedListView CreateAppsListView()
        {
            var lv = new ThemedListView { Dock = DockStyle.Fill, BackColor = Theme.BgCard, ForeColor = Theme.TextPrimary };
            lv.Columns.Add("Application", 175);
            lv.Columns.Add("RAM", 82);
            lv.Columns.Add("Idle", 68);
            lv.Columns.Add("Status", 104);
            return lv;
        }

        private Panel BuildLogPage()
        {
            var page = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            _lstLog = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgCard,
                ForeColor = Theme.TextSecondary,
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 9f * Theme.FontScale),
                ItemHeight = (int)(20 * Theme.FontScale)
            };
            page.Controls.Add(_lstLog);
            return page;
        }

        private Panel BuildSettingsPage()
        {
            var page = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(22) };
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.BgCard };
            int y = 8;

            scroll.Controls.Add(MakeLabel("APPEARANCE", 7.6f, FontStyle.Bold, Theme.TextDim, new Point(4, y))); y += 24;

            // Theme buttons
            scroll.Controls.Add(MakeLabel("Theme", 9.2f, FontStyle.Bold, Theme.TextPrimary, new Point(4, y + 6)));
            string[] themes = { "white", "black", "blue" };
            string[] tLabels = { "White", "Black", "Blue" };
            for (int i = 0; i < 3; i++)
            {
                string tKey = themes[i];
                var btn = MakeButton(scroll, tLabels[i], 88, _settings.ThemeName == tKey);
                btn.Location = new Point(220 + i * 96, y);
                btn.Click += delegate { _settings.ThemeName = tKey; _settings.Save(); RebuildTheme(); };
            }
            y += 44;

            // Text size
            scroll.Controls.Add(MakeLabel("Text Size", 9.2f, FontStyle.Bold, Theme.TextPrimary, new Point(4, y + 6)));
            string[] sizes = { "small", "normal", "large" };
            string[] sLabels = { "Small", "Normal", "Large" };
            for (int i = 0; i < 3; i++)
            {
                string sKey = sizes[i];
                var btn = MakeButton(scroll, sLabels[i], 88, _settings.TextSize == sKey);
                btn.Location = new Point(220 + i * 96, y);
                btn.Click += delegate { _settings.TextSize = sKey; _settings.Save(); RebuildTheme(); };
            }
            y += 50;

            scroll.Controls.Add(MakeLabel("BEHAVIOR & MONITORING", 7.6f, FontStyle.Bold, Theme.TextDim, new Point(4, y))); y += 26;

            y = AddToggleRow(scroll, y, "Start on Windows startup", _settings.StartOnStartup, delegate(bool v) { _settings.StartOnStartup = v; _settings.Save(); });
            y = AddToggleRow(scroll, y, "Quit app when closed (instead of tray)", _settings.QuitOnClose, delegate(bool v) { _settings.QuitOnClose = v; _settings.Save(); });
            y = AddToggleRow(scroll, y, "Show notifications on auto-close", _settings.EnableNotifications, delegate(bool v) { _settings.EnableNotifications = v; _settings.Save(); });

            // Refresh interval stepper
            scroll.Controls.Add(MakeLabel("Refresh Interval", 9.2f, FontStyle.Bold, Theme.TextPrimary, new Point(4, y + 5)));
            var stpRef = new StepperControl { Location = new Point(220, y), Size = new Size(112, 28), Minimum = 1, Maximum = 30, StepAmount = 1, Suffix = " s", Value = _settings.RefreshSeconds };
            stpRef.ValueChanged += delegate { _settings.RefreshSeconds = stpRef.Value; _refreshTimer.Interval = _settings.RefreshSeconds * 1000; _settings.Save(); };
            scroll.Controls.Add(stpRef);
            y += 46;

            // Reset button
            var btnReset = MakeButton(scroll, "Reset Defaults", 132, false);
            btnReset.Location = new Point(4, y + 6);
            btnReset.Click += delegate { _settings.Reset(); RebuildTheme(); Log("Settings reset to defaults."); };

            // Hardware info summary
            var hwLabel = MakeLabel("Memory Hardware: " + _ramHw.Summary, 8.2f, FontStyle.Regular, Theme.TextDim, new Point(4, y + 52));
            scroll.Controls.Add(hwLabel);

            page.Controls.Add(scroll);
            return page;
        }

        private int AddToggleRow(Control parent, int y, string caption, bool initial, Action<bool> onChanged)
        {
            parent.Controls.Add(MakeLabel(caption, 9.2f, FontStyle.Bold, Theme.TextPrimary, new Point(4, y + 3)));
            var tgl = new ToggleSwitch { Location = new Point(320, y) };
            tgl.SetCheckedImmediate(initial);
            tgl.CheckedChanged += delegate { onChanged(tgl.Checked); };
            parent.Controls.Add(tgl);
            return y + 40;
        }

        private Label MakeLabel(string text, float size, FontStyle style, Color color, Point loc)
        {
            return new Label
            {
                Text = text,
                Font = Theme.UiFont(size, style),
                ForeColor = color,
                AutoSize = true,
                Location = loc,
                BackColor = Color.Transparent
            };
        }

        private ActionButton MakeButton(Control parent, string text, int width, bool primary)
        {
            var btn = new ActionButton { Text = text, Width = width, Height = 30, Primary = primary };
            parent.Controls.Add(btn);
            _buttons.Add(btn);
            return btn;
        }

        private void SwitchPage(int index)
        {
            _pageApps.Visible = index == 0;
            _pageLog.Visible = index == 1;
            _pageSettings.Visible = index == 2;
            if (index == 0)
            {
                _lvOpen.StretchLastColumn();
                _lvBg.StretchLastColumn();
            }
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            _ramBar.Step();
            _virtBar.Step();
            _cpuBar.Step();
            _tglAutoClose.Step();
            _tabBar.Step();
            for (int i = 0; i < _buttons.Count; i++) _buttons[i].Step();
        }

        private void InitTray()
        {
            _trayIcon = new NotifyIcon { Icon = SystemIcons.Application, Text = "Memory Manager", Visible = true };
            var menu = new ContextMenu();
            menu.MenuItems.Add("Open", delegate { Show(); WindowState = FormWindowState.Normal; Activate(); });
            menu.MenuItems.Add("Exit", delegate { _reallyExit = true; _trayIcon.Visible = false; Close(); });
            _trayIcon.ContextMenu = menu;
            _trayIcon.DoubleClick += delegate { Show(); WindowState = FormWindowState.Normal; Activate(); };
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_reallyExit && !_settings.QuitOnClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            if (_animTimer != null) _animTimer.Stop();
            if (_refreshTimer != null) _refreshTimer.Stop();
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            base.OnFormClosing(e);
        }

        private void RefreshNow()
        {
            try
            {
                var m = _monitor.ReadSystemMetrics();
                double usedGb = m.UsedRamBytes / (1024.0 * 1024.0 * 1024.0);
                double totalGb = m.TotalRamBytes / (1024.0 * 1024.0 * 1024.0);
                double availGb = m.AvailableRamBytes / (1024.0 * 1024.0 * 1024.0);

                _lblRamValue.Text = string.Format("{0:F1} / {1:F1} GB ({2}%)", usedGb, totalGb, m.RamLoadPct);
                _lblRamFree.Text = string.Format("{0:F1} GB available", availGb);
                _ramBar.Target = m.RamLoadPct;
                _ramSpark.Push(m.RamLoadPct);

                double vUsedGb = m.UsedVirtualBytes / (1024.0 * 1024.0 * 1024.0);
                double vTotalGb = m.TotalVirtualBytes / (1024.0 * 1024.0 * 1024.0);
                double vAvailGb = m.AvailableVirtualBytes / (1024.0 * 1024.0 * 1024.0);
                _lblVirtValue.Text = string.Format("{0:F1} / {1:F1} GB", vUsedGb, vTotalGb);
                _lblVirtFree.Text = string.Format("{0}% · {1:F1} GB free", m.VirtualLoadPct, vAvailGb);
                _virtBar.Target = m.VirtualLoadPct;

                _lblCpuValue.Text = string.Format("{0:F1}%", m.CpuPct);
                _cpuBar.Target = (float)m.CpuPct;

                _latestEntries = _monitor.Refresh(_settings);
                foreach (var entry in _latestEntries)
                {
                    if (entry.AutoCloseEligible && _monitor.CanAttemptAutoClose(entry.AppName))
                    {
                        int sent = _monitor.RequestGracefulClose(entry);
                        if (sent > 0)
                        {
                            string msg = string.Format("AUTO-CLOSE: Closed idle {0} ({1:F0} MB, idle {2:F0} min).", entry.AppName, entry.PrivateBytes / (1024.0 * 1024.0), entry.IdleDuration.TotalMinutes);
                            Log(msg);
                            if (_settings.EnableNotifications && _trayIcon != null)
                                _trayIcon.ShowBalloonTip(2500, "Memory Manager", msg, ToolTipIcon.Info);
                        }
                    }
                }
                RenderTables();
            }
            catch (Exception ex) { Log("Error: " + ex.Message); }
        }

        private void RenderTables()
        {
            string filter = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            string selOpen = _lvOpen.SelectedItems.Count > 0 ? _lvOpen.SelectedItems[0].Text : null;
            string selBg = _lvBg.SelectedItems.Count > 0 ? _lvBg.SelectedItems[0].Text : null;
            int openCount = 0, bgCount = 0;

            _lvOpen.BeginUpdate(); _lvOpen.Items.Clear();
            _lvBg.BeginUpdate(); _lvBg.Items.Clear();

            foreach (var entry in _latestEntries)
            {
                if (entry.HasVisibleWindow) openCount++; else bgCount++;
                if (filter.Length > 0 && !entry.AppName.ToLowerInvariant().Contains(filter)) continue;

                string ram = string.Format("{0:F0} MB", entry.PrivateBytes / (1024.0 * 1024.0));
                string idle = entry.IdleDuration.TotalMinutes >= 60
                    ? string.Format("{0:F1} h", entry.IdleDuration.TotalHours)
                    : string.Format("{0:F0} m", entry.IdleDuration.TotalMinutes);

                var item = new ListViewItem(entry.AppName) { Tag = entry };
                item.SubItems.Add(ram);
                item.SubItems.Add(idle);
                item.SubItems.Add(entry.Status);

                if (entry.HasVisibleWindow)
                {
                    _lvOpen.Items.Add(item);
                    if (selOpen != null && entry.AppName == selOpen) item.Selected = true;
                }
                else
                {
                    _lvBg.Items.Add(item);
                    if (selBg != null && entry.AppName == selBg) item.Selected = true;
                }
            }

            _lblOpenCount.Text = openCount.ToString();
            _lblBgCount.Text = bgCount.ToString();
            _lvOpen.EndUpdate(); _lvOpen.StretchLastColumn();
            _lvBg.EndUpdate(); _lvBg.StretchLastColumn();
        }

        private AppGroupEntry SelectedEntry()
        {
            if (_lvOpen.SelectedItems.Count > 0) return _lvOpen.SelectedItems[0].Tag as AppGroupEntry;
            if (_lvBg.SelectedItems.Count > 0) return _lvBg.SelectedItems[0].Tag as AppGroupEntry;
            return null;
        }

        private void OnCloseSelected(object sender, EventArgs e)
        {
            var entry = SelectedEntry();
            if (entry == null) return;
            if (entry.IsProtected) { MessageBox.Show(entry.AppName + " is protected and cannot be closed.", "Memory Manager", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            if (entry.HasVisibleWindow)
            {
                _monitor.RequestGracefulClose(entry);
                Log(string.Format("CLOSE: Sent WM_CLOSE to {0} ({1:F0} MB).", entry.AppName, entry.PrivateBytes / (1024.0 * 1024.0)));
                return;
            }

            DialogResult ans = MessageBox.Show(
                entry.AppName + " is a background app with no window.\nForce close it now?",
                "Close Background App",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (ans == DialogResult.Yes)
            {
                int killed = _monitor.ForceCloseBackgroundApp(entry);
                Log(string.Format("BG CLOSE: Terminated {0} ({1} process(es), {2:F0} MB).", entry.AppName, killed, entry.PrivateBytes / (1024.0 * 1024.0)));
                RefreshNow();
            }
        }

        private void OnToggleWhitelist(object sender, EventArgs e)
        {
            var entry = SelectedEntry();
            if (entry == null) return;
            if (_settings.Whitelist.Contains(entry.AppName))
            {
                _settings.Whitelist.Remove(entry.AppName);
                Log("Removed " + entry.AppName + " from whitelist.");
            }
            else
            {
                _settings.Whitelist.Add(entry.AppName);
                Log("Whitelisted " + entry.AppName + " (never auto-closed).");
            }
            _settings.Save();
            RefreshNow();
        }

        private void Log(string msg)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg;
            if (_lstLog == null) return;
            _lstLog.Items.Insert(0, line);
            while (_lstLog.Items.Count > 400) _lstLog.Items.RemoveAt(_lstLog.Items.Count - 1);
        }
    }
}
