using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AnimationHub
{
    internal class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly List<Skin> skins;
        private readonly List<Emote> emotes;
        private readonly List<StageTheme> themes;
        private readonly RenderSettings cfg = new RenderSettings();
        private readonly StageRenderer renderer = new StageRenderer();
        private readonly NativeAudioEngine audio = new NativeAudioEngine();
        private readonly Random rng = new Random();

        private Skin activeSkin;
        private Emote activeEmote;
        private StageTheme activeTheme;

        private bool animPlaying = true;
        private bool autoChaos = false;
        private bool queueRunning = false;
        private readonly List<Emote> queue = new List<Emote>();
        private int queueIndex = 0;
        private int queueBeatsPerMove = 4;
        private string activeCategory = "All";

        // Timing
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private double lastSeconds = 0;
        private double totalBeats = 0;
        private int lastWholeBeat = -1;
        private readonly List<long> tapTimes = new List<long>();
        private float beatPulse = 0f;

        // UI controls
        private DoubleBufferedPanel stagePanel;
        private Timer frameTimer;
        private Label bpmValueLabel;
        private ModernSlider bpmSlider;
        private Panel beatDot;
        private PillButton autoChaosBtn;
        private PillButton playPauseBtn;
        private Label hudLabel;

        private PillButton tabSkinsBtn, tabCustomBtn, tabBgBtn, tabSettingsBtn;
        private DarkScrollPanel skinsScroll, customScroll, bgScroll, settingsScroll, emotesScroll;
        private FlowLayoutPanel queuePanel;
        private ModernTextBox emoteSearchBox;
        private PillButton demoBtn, songPlayBtn;
        private Label trackLabel;

        // Customizer & BG controls
        private ModernTextBox customNameBox;
        private PillButton customShapeBtn, customAccBtn;
        private PillButton colPrimaryBtn, colSecondaryBtn, colLimbBtn, colAccentBtn;
        private Label bgStatusLabel;

        public MainForm()
        {
            skins = SkinCatalog.CreateDefaultSkins();
            emotes = EmoteCatalog.CreateEmotes();
            themes = SkinCatalog.CreateThemes();
            activeSkin = skins[0];
            activeEmote = emotes[0]; // The Griddy
            activeTheme = themes[0];

            Text = "Animation Hub";
            Size = new Size(1440, 890);
            MinimumSize = new Size(1120, 720);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.BgDeep;
            ForeColor = UiTheme.TextMain;
            Font = new Font("Segoe UI", 9.5f);
            Padding = new Padding(10);
            KeyPreview = true;

            HandleCreated += (s, e) => EnableDarkTitleBar();

            BuildLayout();
            SwitchLeftTab(0);
            RebuildSkinList();
            RebuildBgList();
            RebuildEmoteList();
            SyncCustomizerFromActiveSkin();
            UpdateHud();

            KeyDown += OnHotKey;
            FormClosing += (s, e) =>
            {
                audio.Dispose();
                renderer.ClearCustomBg();
            };

            frameTimer = new Timer { Interval = 16 };
            frameTimer.Tick += OnFrame;
            frameTimer.Start();
        }

        private void EnableDarkTitleBar()
        {
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
                }
            }
            catch { }
        }

        private void BuildLayout()
        {
            // === FLOATING TOP BAR ===
            var topWrap = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = UiTheme.BgDeep, Padding = new Padding(0, 0, 0, 8) };
            var topBar = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                CornerRadius = 18,
                Padding = new Padding(16, 10, 14, 10)
            };

            var title = new Label
            {
                Text = "ANIMATION HUB",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = UiTheme.AccentCyan,
                BackColor = UiTheme.BgPanel,
                AutoSize = true,
                Location = new Point(18, 16)
            };
            topBar.Controls.Add(title);

            var topFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 0),
                BackColor = UiTheme.BgPanel
            };

            beatDot = new Panel
            {
                Size = new Size(12, 12),
                BackColor = UiTheme.AccentCyan,
                Margin = new Padding(4, 12, 6, 0)
            };
            beatDot.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(UiTheme.BgPanel);
                using (var br = new SolidBrush(beatDot.BackColor))
                    e.Graphics.FillEllipse(br, 0, 0, 11, 11);
            };
            topFlow.Controls.Add(beatDot);

            var bpmMinus = MakePill("-", 30, 34, (s, e) => SetBpm(cfg.Bpm - 2));
            bpmValueLabel = new Label
            {
                Text = cfg.Bpm + " BPM",
                AutoSize = false,
                Width = 72,
                Height = 34,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                BackColor = UiTheme.BgPanel,
                Margin = new Padding(1, 0, 1, 0)
            };
            var bpmPlus = MakePill("+", 30, 34, (s, e) => SetBpm(cfg.Bpm + 2));

            var tapBtn = MakePill("Tap (T)", 72, 34, (s, e) => HandleTapTempo());
            var syncBtn = MakePill("Sync (B)", 74, 34, (s, e) => SyncBeat());
            var bgQuickBtn = MakePill("Next BG", 78, 34, (s, e) => CycleBackground());
            autoChaosBtn = MakePill("Chaos", 78, 34, (s, e) => ToggleAutoChaos());
            var randomBtn = MakePill("Surprise (R)", 102, 34, (s, e) => RandomizeCombo());
            randomBtn.UseGradient = true;
            randomBtn.FillColor = UiTheme.AccentPurple;
            randomBtn.FillColor2 = UiTheme.AccentPink;

            var burstBtn = MakePill("Burst (F)", 78, 34, (s, e) => renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.45f, activeSkin, 36));
            playPauseBtn = MakePill("Pause", 70, 34, (s, e) => ToggleAnimPlay());

            topFlow.Controls.AddRange(new Control[] { bpmMinus, bpmValueLabel, bpmPlus, tapBtn, syncBtn, bgQuickBtn, autoChaosBtn, randomBtn, burstBtn, playPauseBtn });
            topBar.Controls.Add(topFlow);
            topWrap.Controls.Add(topBar);

            // === LEFT FLOATING PANEL (Skins / Custom / BG / Settings) ===
            var leftWrap = new Panel { Dock = DockStyle.Left, Width = 318, BackColor = UiTheme.BgDeep, Padding = new Padding(0, 0, 10, 0) };
            var leftPanel = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                CornerRadius = 18,
                Padding = new Padding(11, 10, 11, 10)
            };

            var tabRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                WrapContents = false,
                BackColor = UiTheme.BgPanel
            };

            tabSkinsBtn = MakePill("Skins", 66, 30, (s, e) => SwitchLeftTab(0));
            tabCustomBtn = MakePill("Custom", 72, 30, (s, e) => SwitchLeftTab(1));
            tabBgBtn = MakePill("BG", 52, 30, (s, e) => SwitchLeftTab(2));
            tabSettingsBtn = MakePill("Settings", 76, 30, (s, e) => SwitchLeftTab(3));
            foreach (var tb in new[] { tabSkinsBtn, tabCustomBtn, tabBgBtn, tabSettingsBtn })
            {
                tb.Font = new Font("Segoe UI", 8.3f, FontStyle.Bold);
                tb.Margin = new Padding(2, 2, 2, 2);
            }
            tabRow.Controls.AddRange(new Control[] { tabSkinsBtn, tabCustomBtn, tabBgBtn, tabSettingsBtn });

            var leftBody = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.BgPanel };
            skinsScroll = new DarkScrollPanel { Dock = DockStyle.Fill };
            customScroll = new DarkScrollPanel { Dock = DockStyle.Fill };
            bgScroll = new DarkScrollPanel { Dock = DockStyle.Fill };
            settingsScroll = new DarkScrollPanel { Dock = DockStyle.Fill };

            BuildCustomizerContent();
            BuildSettingsContent();

            leftBody.Controls.AddRange(new Control[] { skinsScroll, customScroll, bgScroll, settingsScroll });
            leftPanel.Controls.Add(leftBody);
            leftPanel.Controls.Add(tabRow);
            leftWrap.Controls.Add(leftPanel);

            // === RIGHT FLOATING PANEL (50 Dances & Emotes) ===
            var rightWrap = new Panel { Dock = DockStyle.Right, Width = 328, BackColor = UiTheme.BgDeep, Padding = new Padding(10, 0, 0, 0) };
            var rightPanel = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                CornerRadius = 18,
                Padding = new Padding(11, 10, 11, 10)
            };
            BuildEmotesPanel(rightPanel);
            rightWrap.Controls.Add(rightPanel);

            // === CENTER STAGE + FLOATING BOTTOM BARS ===
            var centerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.BgDeep
            };

            var audioWrap = new Panel { Dock = DockStyle.Bottom, Height = 60, BackColor = UiTheme.BgDeep, Padding = new Padding(0, 8, 0, 0) };
            audioWrap.Controls.Add(BuildAudioBar());

            var choreoWrap = new Panel { Dock = DockStyle.Bottom, Height = 72, BackColor = UiTheme.BgDeep, Padding = new Padding(0, 8, 0, 0) };
            choreoWrap.Controls.Add(BuildChoreoBar());

            var stageFrame = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                CornerRadius = 18,
                FillColor = Color.FromArgb(14, 18, 36),
                Padding = new Padding(3)
            };

            stagePanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 36)
            };
            stagePanel.Paint += OnStagePaint;

            hudLabel = new Label
            {
                AutoSize = true,
                BackColor = Color.FromArgb(190, 14, 18, 38),
                ForeColor = UiTheme.TextMain,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Padding = new Padding(12, 6, 12, 6),
                Location = new Point(14, 14)
            };
            stagePanel.Controls.Add(hudLabel);

            stageFrame.Controls.Add(stagePanel);

            centerPanel.Controls.Add(stageFrame);
            centerPanel.Controls.Add(choreoWrap);
            centerPanel.Controls.Add(audioWrap);

            Controls.Add(centerPanel);
            Controls.Add(rightWrap);
            Controls.Add(leftWrap);
            Controls.Add(topWrap);
        }

        private void SwitchLeftTab(int idx)
        {
            tabSkinsBtn.Active = idx == 0; tabSkinsBtn.Invalidate();
            tabCustomBtn.Active = idx == 1; tabCustomBtn.Invalidate();
            tabBgBtn.Active = idx == 2; tabBgBtn.Invalidate();
            tabSettingsBtn.Active = idx == 3; tabSettingsBtn.Invalidate();

            skinsScroll.Visible = idx == 0;
            customScroll.Visible = idx == 1;
            bgScroll.Visible = idx == 2;
            settingsScroll.Visible = idx == 3;
        }

        private void BuildCustomizerContent()
        {
            var host = customScroll.Content;
            int y = 6;

            host.Controls.Add(new Label { Text = "SKIN CUSTOMIZER", ForeColor = UiTheme.AccentCyan, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), Location = new Point(4, y), AutoSize = true });
            y += 26;

            customNameBox = new ModernTextBox
            {
                Location = new Point(4, y),
                Size = new Size(262, 34),
                Placeholder = "Custom skin name..."
            };
            host.Controls.Add(customNameBox);
            y += 42;

            customShapeBtn = MakePill("Shape: Pill", 262, 34, (s, e) =>
            {
                var vals = (BodyShape[])Enum.GetValues(typeof(BodyShape));
                int next = (Array.IndexOf(vals, activeSkin.Shape) + 1) % vals.Length;
                activeSkin.Shape = vals[next];
                SyncCustomizerFromActiveSkin();
            });
            customShapeBtn.Location = new Point(4, y);
            host.Controls.Add(customShapeBtn);
            y += 40;

            customAccBtn = MakePill("Accessory: None", 262, 34, (s, e) =>
            {
                var vals = (AccessoryType[])Enum.GetValues(typeof(AccessoryType));
                int next = (Array.IndexOf(vals, activeSkin.Accessory) + 1) % vals.Length;
                activeSkin.Accessory = vals[next];
                SyncCustomizerFromActiveSkin();
            });
            customAccBtn.Location = new Point(4, y);
            host.Controls.Add(customAccBtn);
            y += 46;

            host.Controls.Add(new Label { Text = "Colors (click to pick)", ForeColor = UiTheme.TextMuted, Location = new Point(4, y), AutoSize = true });
            y += 22;

            colPrimaryBtn = MakeColorPill("Primary Color", 4, y, () => activeSkin.Primary, c => { activeSkin.Primary = c; RebuildSkinList(); });
            y += 38;
            colSecondaryBtn = MakeColorPill("Secondary Color", 4, y, () => activeSkin.Secondary, c => { activeSkin.Secondary = c; RebuildSkinList(); });
            y += 38;
            colLimbBtn = MakeColorPill("Limbs Color", 4, y, () => activeSkin.LimbColor, c => { activeSkin.LimbColor = c; });
            y += 38;
            colAccentBtn = MakeColorPill("Accent / Glow", 4, y, () => activeSkin.Accent, c => { activeSkin.Accent = c; activeSkin.Glow = c; });
            y += 46;

            var saveBtn = MakePill("Save as New Skin", 262, 38, (s, e) =>
            {
                string name = string.IsNullOrWhiteSpace(customNameBox.InputText) ? "Custom #" + (skins.Count + 1) : customNameBox.InputText.Trim();
                var copy = activeSkin.Clone("custom-" + DateTime.Now.Ticks, name);
                skins.Insert(0, copy);
                SelectSkin(copy);
                RebuildSkinList();
                SwitchLeftTab(0);
            });
            saveBtn.UseGradient = true;
            saveBtn.FillColor = UiTheme.AccentPink;
            saveBtn.FillColor2 = UiTheme.AccentPurple;
            saveBtn.Location = new Point(4, y);
            host.Controls.Add(saveBtn);
            y += 48;

            host.Controls.AddRange(new Control[] { colPrimaryBtn, colSecondaryBtn, colLimbBtn, colAccentBtn });
            customScroll.RefreshScrollBounds(y);
        }

        private void RebuildBgList()
        {
            var host = bgScroll.Content;
            host.SuspendLayout();
            host.Controls.Clear();

            int y = 6;
            host.Controls.Add(new Label { Text = "STAGE BACKGROUNDS", ForeColor = UiTheme.AccentCyan, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), Location = new Point(4, y), AutoSize = true });
            y += 26;

            var loadImgBtn = MakePill("Load Custom Image (PNG/JPG)", 262, 36, (s, e) => LoadCustomBgDialog());
            loadImgBtn.UseGradient = true;
            loadImgBtn.FillColor = UiTheme.AccentPurple;
            loadImgBtn.FillColor2 = UiTheme.AccentPink;
            loadImgBtn.Location = new Point(4, y);
            host.Controls.Add(loadImgBtn);
            y += 42;

            if (renderer.HasCustomBg)
            {
                var clearImgBtn = MakePill("Remove Custom Image", 262, 30, (s, e) =>
                {
                    renderer.ClearCustomBg();
                    RebuildBgList();
                    UpdateHud();
                });
                clearImgBtn.Location = new Point(4, y);
                host.Controls.Add(clearImgBtn);
                y += 36;
            }

            bgStatusLabel = new Label
            {
                Text = renderer.HasCustomBg ? "Active: Custom Image" : "Active: " + activeTheme.Name,
                ForeColor = UiTheme.TextMuted,
                Location = new Point(4, y),
                AutoSize = true
            };
            host.Controls.Add(bgStatusLabel);
            y += 24;

            int col = 0, row = 0;
            int cardW = 128, cardH = 54, gap = 8;

            foreach (var th in themes)
            {
                StageTheme theme = th;
                var card = new BgThemeCard(theme)
                {
                    Selected = !renderer.HasCustomBg && theme.Id == activeTheme.Id,
                    Size = new Size(cardW, cardH),
                    Location = new Point(4 + col * (cardW + gap), y + row * (cardH + gap))
                };
                card.Click += (s, e) =>
                {
                    renderer.ClearCustomBg();
                    activeTheme = theme;
                    RebuildBgList();
                    UpdateHud();
                };
                host.Controls.Add(card);
                col++;
                if (col >= 2) { col = 0; row++; }
            }

            int totalH = y + (row + (col > 0 ? 1 : 0)) * (cardH + gap) + 16;
            host.ResumeLayout();
            bgScroll.RefreshScrollBounds(totalH);
        }

        private void LoadCustomBgDialog()
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "Choose Background Image",
                Filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|All Files (*.*)|*.*"
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        renderer.SetCustomBg(dlg.FileName);
                        RebuildBgList();
                        UpdateHud();
                    }
                    catch
                    {
                        MessageBox.Show(this, "Could not load that image file.", "Background Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void CycleBackground()
        {
            renderer.ClearCustomBg();
            int idx = (themes.IndexOf(activeTheme) + 1) % themes.Count;
            activeTheme = themes[idx];
            RebuildBgList();
            UpdateHud();
        }

        private PillButton MakeColorPill(string text, int x, int y, Func<Color> getter, Action<Color> setter)
        {
            var btn = new PillButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(262, 32),
                CornerRadius = 12
            };
            btn.Click += (s, e) =>
            {
                using (var dlg = new ColorDialog { Color = getter(), FullOpen = true })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        setter(dlg.Color);
                        btn.FillColor = dlg.Color;
                        btn.Invalidate();
                    }
                }
            };
            return btn;
        }

        private void SyncCustomizerFromActiveSkin()
        {
            if (customNameBox == null) return;
            customNameBox.InputText = activeSkin.Name;
            customShapeBtn.Text = "Shape: " + activeSkin.Shape;
            customAccBtn.Text = "Accessory: " + activeSkin.Accessory;
            colPrimaryBtn.FillColor = activeSkin.Primary; colPrimaryBtn.Invalidate();
            colSecondaryBtn.FillColor = activeSkin.Secondary; colSecondaryBtn.Invalidate();
            colLimbBtn.FillColor = activeSkin.LimbColor; colLimbBtn.Invalidate();
            colAccentBtn.FillColor = activeSkin.Accent; colAccentBtn.Invalidate();
        }

        private void BuildSettingsContent()
        {
            var host = settingsScroll.Content;
            int y = 6;

            bpmSlider = AddModernSlider(host, "BPM", 40, 240, cfg.Bpm, ref y, v => { SetBpm(v); return v + " BPM"; });
            AddModernSlider(host, "Speed", 25, 300, 100, ref y, v => { cfg.Speed = v / 100f; return (v / 100f).ToString("0.00") + "x"; });
            AddModernSlider(host, "Chaos Level", 0, 100, cfg.Chaos, ref y, v => { cfg.Chaos = v; return v + "%"; });
            AddModernSlider(host, "Bounce / Squash", 0, 100, cfg.Bounce, ref y, v => { cfg.Bounce = v; return v + "%"; });
            AddModernSlider(host, "Smooth Blend", 10, 94, cfg.Smooth, ref y, v => { cfg.Smooth = v; return v + "%"; });
            AddModernSlider(host, "Character Scale", 55, 155, 100, ref y, v => { cfg.Scale = v / 100f; return (v / 100f).ToString("0.00") + "x"; });
            AddModernSlider(host, "Squad Clones", 1, 5, cfg.Squad, ref y, v => { cfg.Squad = v; return v + " dancer(s)"; });

            y += 6;
            AddModernToggle(host, "Particles & Confetti", cfg.FxParticles, ref y, v => cfg.FxParticles = v);
            AddModernToggle(host, "Beat Visualizer Ring", cfg.FxBeatRing, ref y, v => cfg.FxBeatRing = v);
            AddModernToggle(host, "Motion Trails", cfg.FxTrails, ref y, v => cfg.FxTrails = v);
            AddModernToggle(host, "Stage Spotlights", cfg.FxLights, ref y, v => cfg.FxLights = v);
            AddModernToggle(host, "Beat Camera Zoom", cfg.FxBeatZoom, ref y, v => cfg.FxBeatZoom = v);
            AddModernToggle(host, "Mirror Mode", cfg.FxMirror, ref y, v => cfg.FxMirror = v);

            settingsScroll.RefreshScrollBounds(y + 16);
        }

        private ModernSlider AddModernSlider(Panel host, string label, int min, int max, int initial, ref int y, Func<int, string> onChange)
        {
            var sl = new ModernSlider
            {
                Label = label,
                Minimum = min,
                Maximum = max,
                Value = initial,
                ValueFormatter = onChange,
                Location = new Point(4, y),
                Width = 262
            };
            sl.ValueChanged += (s, e) => onChange(sl.Value);
            host.Controls.Add(sl);
            y += 46;
            return sl;
        }

        private void AddModernToggle(Panel host, string text, bool initial, ref int y, Action<bool> onChange)
        {
            var tg = new ModernToggle
            {
                Text = text,
                Checked = initial,
                Location = new Point(4, y),
                Width = 262
            };
            tg.CheckedChanged += (s, e) => onChange(tg.Checked);
            host.Controls.Add(tg);
            y += 33;
        }

        private void BuildEmotesPanel(Panel panel)
        {
            var header = new Label
            {
                Text = "DANCES & EMOTES (" + emotes.Count + ")",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = UiTheme.AccentPink,
                BackColor = UiTheme.BgPanel,
                Dock = DockStyle.Top,
                Height = 26
            };

            var searchWrap = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = UiTheme.BgPanel, Padding = new Padding(0, 2, 0, 4) };
            emoteSearchBox = new ModernTextBox
            {
                Dock = DockStyle.Fill,
                Placeholder = "Search 50 dances..."
            };
            emoteSearchBox.InputChanged += (s, e) => RebuildEmoteList();
            searchWrap.Controls.Add(emoteSearchBox);

            var catFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 64,
                WrapContents = true,
                Padding = new Padding(0, 2, 0, 4),
                BackColor = UiTheme.BgPanel
            };

            var catBtns = new List<PillButton>();
            foreach (var cat in EmoteCatalog.Categories)
            {
                string c = cat;
                var btn = MakePill(c, 86, 26, (s, e) =>
                {
                    activeCategory = c;
                    foreach (var b in catBtns) { b.Active = b.Text == activeCategory; b.Invalidate(); }
                    RebuildEmoteList();
                });
                btn.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
                btn.CornerRadius = 11;
                btn.Active = c == activeCategory;
                catBtns.Add(btn);
                catFlow.Controls.Add(btn);
            }

            emotesScroll = new DarkScrollPanel { Dock = DockStyle.Fill };

            panel.Controls.Add(emotesScroll);
            panel.Controls.Add(catFlow);
            panel.Controls.Add(searchWrap);
            panel.Controls.Add(header);
        }

        private Control BuildAudioBar()
        {
            var bar = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                CornerRadius = 16,
                Padding = new Padding(10, 8, 10, 8)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                BackColor = UiTheme.BgPanel
            };

            var loadBtn = MakePill("Load Song", 102, 34, (s, e) => LoadSongDialog());
            loadBtn.UseGradient = true;
            loadBtn.FillColor = UiTheme.AccentPurple;
            loadBtn.FillColor2 = UiTheme.AccentPink;

            songPlayBtn = MakePill("Play Song", 92, 34, (s, e) =>
            {
                bool playing = audio.ToggleSong();
                songPlayBtn.Text = playing ? "Pause Song" : "Play Song";
                demoBtn.Active = false; demoBtn.Text = "Demo Beat"; demoBtn.Invalidate();
            });
            songPlayBtn.Enabled = false;

            demoBtn = MakePill("Demo Beat", 98, 34, (s, e) =>
            {
                bool on = audio.ToggleDemo(cfg.Bpm);
                demoBtn.Active = on;
                demoBtn.Text = on ? "Demo: ON" : "Demo Beat";
                demoBtn.Invalidate();
            });

            trackLabel = new Label
            {
                Text = "Load MP3/WAV or hit Demo Beat",
                AutoSize = true,
                ForeColor = UiTheme.TextMuted,
                BackColor = UiTheme.BgPanel,
                Margin = new Padding(10, 9, 8, 0)
            };

            flow.Controls.AddRange(new Control[] { loadBtn, songPlayBtn, demoBtn, trackLabel });
            bar.Controls.Add(flow);
            return bar;
        }

        private Control BuildChoreoBar()
        {
            var bar = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                CornerRadius = 16,
                FillColor = Color.FromArgb(15, 19, 36),
                Padding = new Padding(10, 6, 10, 6)
            };

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 26, WrapContents = false, BackColor = Color.FromArgb(15, 19, 36) };
            top.Controls.Add(new Label { Text = "Choreography Queue", ForeColor = UiTheme.AccentCyan, BackColor = Color.FromArgb(15, 19, 36), Font = new Font("Segoe UI", 8.6f, FontStyle.Bold), AutoSize = true, Margin = new Padding(2, 4, 8, 0) });

            PillButton runBtn = null;
            runBtn = MakePill("Run Queue", 88, 22, (s, e) =>
            {
                if (queue.Count == 0) return;
                queueRunning = !queueRunning;
                if (queueRunning)
                {
                    autoChaos = false;
                    autoChaosBtn.Active = false; autoChaosBtn.Invalidate();
                    SelectEmote(queue[queueIndex % queue.Count]);
                }
                runBtn.Active = queueRunning;
                runBtn.Text = queueRunning ? "Pause Q" : "Run Queue";
                runBtn.Invalidate();
                RebuildQueueChips();
            });
            runBtn.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);

            var clearBtn = MakePill("Clear", 60, 22, (s, e) =>
            {
                queue.Clear();
                queueRunning = false;
                runBtn.Active = false; runBtn.Text = "Run Queue"; runBtn.Invalidate();
                RebuildQueueChips();
            });
            clearBtn.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);

            top.Controls.AddRange(new Control[] { runBtn, clearBtn });

            queuePanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                BackColor = Color.FromArgb(15, 19, 36)
            };

            bar.Controls.Add(queuePanel);
            bar.Controls.Add(top);
            RebuildQueueChips();
            return bar;
        }

        private void RebuildSkinList()
        {
            var host = skinsScroll.Content;
            host.SuspendLayout();
            host.Controls.Clear();

            int col = 0, row = 0;
            int cardW = 132, cardH = 62, gap = 8;

            foreach (var sk in skins)
            {
                Skin skin = sk;
                var card = new SkinCardButton(skin)
                {
                    Selected = skin.Id == activeSkin.Id,
                    Size = new Size(cardW, cardH),
                    Location = new Point(2 + col * (cardW + gap), 4 + row * (cardH + gap))
                };
                card.Click += (s, e) => SelectSkin(skin);
                host.Controls.Add(card);

                col++;
                if (col >= 2) { col = 0; row++; }
            }

            int totalH = (row + (col > 0 ? 1 : 0)) * (cardH + gap) + 12;
            host.ResumeLayout();
            skinsScroll.RefreshScrollBounds(totalH);
        }

        private void RebuildEmoteList()
        {
            string q = emoteSearchBox != null ? emoteSearchBox.InputText.Trim().ToLowerInvariant() : "";
            var host = emotesScroll.Content;
            host.SuspendLayout();
            host.Controls.Clear();

            int col = 0, row = 0;
            int cardW = 138, cardH = 58, gap = 7;

            foreach (var em in emotes)
            {
                if (activeCategory != "All" && em.Category != activeCategory) continue;
                if (!string.IsNullOrEmpty(q) && !em.Name.ToLowerInvariant().Contains(q) && !em.Category.ToLowerInvariant().Contains(q)) continue;

                Emote emote = em;
                var card = new EmoteCardControl(emote)
                {
                    Selected = emote.Id == activeEmote.Id,
                    Size = new Size(cardW, cardH),
                    Location = new Point(2 + col * (cardW + gap), 4 + row * (cardH + gap))
                };
                card.Picked += (s, e) => SelectEmote(emote);
                card.QueueAdded += (s, e) => { queue.Add(emote); RebuildQueueChips(); };
                host.Controls.Add(card);

                col++;
                if (col >= 2) { col = 0; row++; }
            }

            int totalH = (row + (col > 0 ? 1 : 0)) * (cardH + gap) + 12;
            host.ResumeLayout();
            emotesScroll.RefreshScrollBounds(totalH);
        }

        private void RebuildQueueChips()
        {
            queuePanel.Controls.Clear();
            if (queue.Count == 0)
            {
                queuePanel.Controls.Add(new Label { Text = "Click +Q on any dance to chain moves on the beat", ForeColor = UiTheme.TextMuted, BackColor = Color.FromArgb(15, 19, 36), AutoSize = true, Margin = new Padding(2, 5, 0, 0) });
                return;
            }
            for (int i = 0; i < queue.Count; i++)
            {
                int idx = i;
                var chip = MakePill(queue[i].Name + " x", 112, 24, (s, e) =>
                {
                    queue.RemoveAt(idx);
                    if (queueIndex >= queue.Count) queueIndex = 0;
                    RebuildQueueChips();
                });
                chip.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
                chip.Active = queueRunning && idx == queueIndex;
                queuePanel.Controls.Add(chip);
            }
        }

        private void SetBpm(int value)
        {
            int clamped = Math.Max(40, Math.Min(240, value));
            cfg.Bpm = clamped;
            if (bpmValueLabel != null) bpmValueLabel.Text = clamped + " BPM";
            if (bpmSlider != null && bpmSlider.Value != clamped) bpmSlider.Value = clamped;
            audio.UpdateDemoBpm(clamped);
            UpdateHud();
        }

        private void SelectSkin(Skin skin)
        {
            activeSkin = skin;
            SyncCustomizerFromActiveSkin();
            RebuildSkinList();
            UpdateHud();
            renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.5f, activeSkin, 20);
        }

        private void SelectEmote(Emote emote)
        {
            activeEmote = emote;
            RebuildEmoteList();
            UpdateHud();
            if (cfg.FxParticles)
            {
                renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.5f, activeSkin, 14);
            }
        }

        private void UpdateHud()
        {
            string bgName = renderer.HasCustomBg ? "Custom BG" : activeTheme.Name;
            hudLabel.Text = activeSkin.Name + "  •  " + activeEmote.Name + "  •  " + cfg.Bpm + " BPM  •  " + bgName;
        }

        private void LoadSongDialog()
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "Select a Song",
                Filter = "Audio Files (*.mp3;*.wav;*.wma)|*.mp3;*.wav;*.wma|All Files (*.*)|*.*"
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (audio.LoadSong(dlg.FileName))
                    {
                        trackLabel.Text = "Playing: " + audio.CurrentTrackName;
                        songPlayBtn.Enabled = true;
                        songPlayBtn.Text = "Pause Song";
                        demoBtn.Active = false; demoBtn.Text = "Demo Beat"; demoBtn.Invalidate();
                    }
                    else
                    {
                        MessageBox.Show(this, "Could not play that audio file. Try an MP3 or WAV file.", "Audio Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void HandleTapTempo()
        {
            long now = clock.ElapsedMilliseconds;
            if (tapTimes.Count > 0 && now - tapTimes[tapTimes.Count - 1] > 2200) tapTimes.Clear();
            tapTimes.Add(now);
            if (tapTimes.Count > 6) tapTimes.RemoveAt(0);
            if (tapTimes.Count >= 2)
            {
                double sum = 0;
                for (int i = 1; i < tapTimes.Count; i++) sum += tapTimes[i] - tapTimes[i - 1];
                int bpm = (int)Math.Round(60000.0 / (sum / (tapTimes.Count - 1)));
                SetBpm(bpm);
            }
        }

        private void SyncBeat()
        {
            totalBeats = Math.Round(totalBeats);
            lastWholeBeat = (int)Math.Floor(totalBeats) - 1;
        }

        private void ToggleAutoChaos()
        {
            autoChaos = !autoChaos;
            autoChaosBtn.Active = autoChaos;
            autoChaosBtn.Text = autoChaos ? "Chaos: ON" : "Chaos";
            autoChaosBtn.Invalidate();
        }

        private void ToggleAnimPlay()
        {
            animPlaying = !animPlaying;
            playPauseBtn.Text = animPlaying ? "Pause" : "Play";
        }

        private void RandomizeCombo()
        {
            SelectSkin(skins[rng.Next(skins.Count)]);
            SelectEmote(emotes[rng.Next(emotes.Count)]);
            renderer.ClearCustomBg();
            activeTheme = themes[rng.Next(themes.Count)];
            RebuildBgList();
            UpdateHud();
        }

        private void OnHotKey(object sender, KeyEventArgs e)
        {
            if (ActiveControl is TextBox) return;
            if (e.KeyCode == Keys.Space) { e.SuppressKeyPress = true; ToggleAnimPlay(); }
            else if (e.KeyCode == Keys.T) HandleTapTempo();
            else if (e.KeyCode == Keys.B) SyncBeat();
            else if (e.KeyCode == Keys.R) RandomizeCombo();
            else if (e.KeyCode == Keys.F) renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.45f, activeSkin, 36);
            else if (e.KeyCode == Keys.Right)
            {
                int idx = emotes.IndexOf(activeEmote);
                SelectEmote(emotes[(idx + 1) % emotes.Count]);
            }
            else if (e.KeyCode == Keys.Left)
            {
                int idx = emotes.IndexOf(activeEmote);
                SelectEmote(emotes[(idx - 1 + emotes.Count) % emotes.Count]);
            }
        }

        private void OnFrame(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, Math.Max(0.001, now - lastSeconds));
            lastSeconds = now;

            if (animPlaying)
            {
                totalBeats += dt * (cfg.Bpm / 60.0) * cfg.Speed;
            }

            int whole = (int)Math.Floor(totalBeats);
            if (whole != lastWholeBeat && animPlaying)
            {
                lastWholeBeat = whole;
                beatDot.BackColor = UiTheme.AccentPink;
                beatDot.Invalidate();
                if (queueRunning && queue.Count > 0 && whole % queueBeatsPerMove == 0)
                {
                    queueIndex = (queueIndex + 1) % queue.Count;
                    SelectEmote(queue[queueIndex]);
                    RebuildQueueChips();
                }
                else if (autoChaos && whole % 4 == 0)
                {
                    SelectEmote(emotes[rng.Next(emotes.Count)]);
                }
            }
            else if ((totalBeats - whole) > 0.25 && beatDot.BackColor != UiTheme.AccentCyan)
            {
                beatDot.BackColor = UiTheme.AccentCyan;
                beatDot.Invalidate();
            }

            double frac = totalBeats - Math.Floor(totalBeats);
            beatPulse = (float)Math.Pow(1.0 - frac, 3.0);
            stagePanel.Invalidate();
        }

        private void OnStagePaint(object sender, PaintEventArgs e)
        {
            float beatPhase = (float)(totalBeats * Math.PI * 2.0);
            renderer.Render(e.Graphics, stagePanel.Width, stagePanel.Height, activeSkin, activeEmote, activeTheme, cfg, beatPhase, beatPulse, 0.016f);
        }

        private static PillButton MakePill(string text, int w, int h, EventHandler onClick)
        {
            var btn = new PillButton
            {
                Text = text,
                Size = new Size(w, h),
                CornerRadius = h / 2,
                Margin = new Padding(3, 2, 3, 2)
            };
            if (onClick != null) btn.Click += onClick;
            return btn;
        }
    }
}
