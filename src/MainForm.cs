using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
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
        private NumericUpDown bpmInput;
        private Panel beatDot;
        private Button autoChaosBtn;
        private Button playPauseBtn;
        private Label hudLabel;
        private FlowLayoutPanel skinListPanel;
        private FlowLayoutPanel emoteListPanel;
        private FlowLayoutPanel queuePanel;
        private TextBox emoteSearchBox;
        private Button demoBtn;
        private Button songPlayBtn;
        private Label trackLabel;

        // Customizer controls
        private TextBox customNameBox;
        private ComboBox customShapeBox;
        private ComboBox customAccBox;
        private Button colPrimaryBtn, colSecondaryBtn, colLimbBtn, colAccentBtn;

        // Palette
        private static readonly Color BgDeep = Color.FromArgb(11, 14, 28);
        private static readonly Color BgPanel = Color.FromArgb(20, 25, 48);
        private static readonly Color BgCard = Color.FromArgb(31, 39, 72);
        private static readonly Color AccentPink = Color.FromArgb(255, 92, 168);
        private static readonly Color AccentCyan = Color.FromArgb(92, 225, 230);
        private static readonly Color AccentPurple = Color.FromArgb(155, 107, 255);
        private static readonly Color TextMain = Color.FromArgb(245, 247, 255);
        private static readonly Color TextMuted = Color.FromArgb(154, 167, 204);

        public MainForm()
        {
            skins = SkinCatalog.CreateDefaultSkins();
            emotes = EmoteCatalog.CreateEmotes();
            themes = SkinCatalog.CreateThemes();
            activeSkin = skins[0];
            activeEmote = emotes[0]; // Starts on The Griddy!
            activeTheme = themes[0];

            Text = "Animation Hub — Standalone Game";
            Size = new Size(1380, 860);
            MinimumSize = new Size(1060, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDeep;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;

            BuildLayout();
            RebuildSkinList();
            RebuildEmoteList();
            SyncCustomizerFromActiveSkin();
            UpdateHud();

            KeyDown += OnHotKey;
            FormClosing += (s, e) => audio.Dispose();

            frameTimer = new Timer { Interval = 16 }; // ~60 FPS
            frameTimer.Tick += OnFrame;
            frameTimer.Start();
        }

        private void BuildLayout()
        {
            // Top bar
            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = BgPanel,
                Padding = new Padding(14, 10, 14, 10)
            };

            var title = new Label
            {
                Text = "ANIMATION HUB",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = AccentCyan,
                AutoSize = true,
                Location = new Point(16, 15)
            };
            topBar.Controls.Add(title);

            var topFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 0),
                BackColor = Color.Transparent
            };

            beatDot = new Panel
            {
                Size = new Size(14, 14),
                BackColor = AccentCyan,
                Margin = new Padding(4, 10, 6, 0)
            };
            topFlow.Controls.Add(beatDot);

            topFlow.Controls.Add(new Label { Text = "BPM:", AutoSize = true, ForeColor = TextMuted, Margin = new Padding(2, 9, 4, 0) });

            bpmInput = new NumericUpDown
            {
                Minimum = 40,
                Maximum = 240,
                Value = cfg.Bpm,
                Width = 58,
                BackColor = BgCard,
                ForeColor = TextMain,
                Margin = new Padding(0, 5, 6, 0)
            };
            bpmInput.ValueChanged += (s, e) =>
            {
                cfg.Bpm = (int)bpmInput.Value;
                audio.UpdateDemoBpm(cfg.Bpm);
            };
            topFlow.Controls.Add(bpmInput);

            var tapBtn = MakeButton("Tap (T)", BgCard, (s, e) => HandleTapTempo());
            var syncBtn = MakeButton("Sync (B)", BgCard, (s, e) => SyncBeat());
            autoChaosBtn = MakeButton("Auto-Chaos: Off", Color.FromArgb(62, 46, 110), (s, e) => ToggleAutoChaos());
            var randomBtn = MakeButton("Surprise Me (R)", AccentPurple, (s, e) => RandomizeCombo());
            var burstBtn = MakeButton("Burst (F)", AccentPink, (s, e) => renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.45f, activeSkin, 32));
            playPauseBtn = MakeButton("Pause", BgCard, (s, e) => ToggleAnimPlay());

            topFlow.Controls.AddRange(new Control[] { tapBtn, syncBtn, autoChaosBtn, randomBtn, burstBtn, playPauseBtn });
            topBar.Controls.Add(topFlow);

            // Left panel (Skins / Customize / Settings)
            var leftTabs = new TabControl
            {
                Dock = DockStyle.Left,
                Width = 290,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };

            var skinsTab = new TabPage("Skins (20)") { BackColor = BgPanel, Padding = new Padding(8) };
            skinListPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = BgPanel
            };
            skinsTab.Controls.Add(skinListPanel);

            var customTab = new TabPage("Customize") { BackColor = BgPanel, Padding = new Padding(10), AutoScroll = true };
            BuildCustomizerTab(customTab);

            var settingsTab = new TabPage("Settings") { BackColor = BgPanel, Padding = new Padding(10), AutoScroll = true };
            BuildSettingsTab(settingsTab);

            leftTabs.TabPages.AddRange(new[] { skinsTab, customTab, settingsTab });

            // Right panel (50 Emotes + Queue)
            var rightPanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 320,
                BackColor = BgPanel,
                Padding = new Padding(10)
            };
            BuildEmotesPanel(rightPanel);

            // Center column (Stage + Audio bar + Choreography queue)
            var centerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgDeep,
                Padding = new Padding(10)
            };

            var audioBar = BuildAudioBar();
            audioBar.Dock = DockStyle.Bottom;

            var choreoBar = BuildChoreoBar();
            choreoBar.Dock = DockStyle.Bottom;

            stagePanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 18, 36)
            };
            stagePanel.Paint += OnStagePaint;

            hudLabel = new Label
            {
                AutoSize = true,
                BackColor = Color.FromArgb(160, 12, 16, 34),
                ForeColor = TextMain,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Padding = new Padding(10, 6, 10, 6),
                Location = new Point(14, 14)
            };
            stagePanel.Controls.Add(hudLabel);

            centerPanel.Controls.Add(stagePanel);
            centerPanel.Controls.Add(choreoBar);
            centerPanel.Controls.Add(audioBar);

            // Dock order matters in WinForms
            Controls.Add(centerPanel);
            Controls.Add(rightPanel);
            Controls.Add(leftTabs);
            Controls.Add(topBar);
        }

        private void BuildCustomizerTab(TabPage tab)
        {
            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };

            flow.Controls.Add(new Label { Text = "CREATE OR EDIT SKIN", ForeColor = AccentCyan, AutoSize = true, Margin = new Padding(0, 2, 0, 8) });

            flow.Controls.Add(new Label { Text = "Skin Name:", ForeColor = TextMuted, AutoSize = true });
            customNameBox = new TextBox { Width = 240, BackColor = BgCard, ForeColor = TextMain, BorderStyle = BorderStyle.FixedSingle, Text = "My Custom Hero" };
            flow.Controls.Add(customNameBox);

            flow.Controls.Add(new Label { Text = "Body Shape:", ForeColor = TextMuted, AutoSize = true, Margin = new Padding(0, 8, 0, 2) });
            customShapeBox = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgCard, ForeColor = TextMain };
            customShapeBox.Items.AddRange(Enum.GetNames(typeof(BodyShape)));
            customShapeBox.SelectedIndexChanged += (s, e) =>
            {
                if (customShapeBox.SelectedItem == null) return;
                activeSkin.Shape = (BodyShape)Enum.Parse(typeof(BodyShape), customShapeBox.SelectedItem.ToString());
            };
            flow.Controls.Add(customShapeBox);

            flow.Controls.Add(new Label { Text = "Hat / Accessory:", ForeColor = TextMuted, AutoSize = true, Margin = new Padding(0, 8, 0, 2) });
            customAccBox = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgCard, ForeColor = TextMain };
            customAccBox.Items.AddRange(Enum.GetNames(typeof(AccessoryType)));
            customAccBox.SelectedIndexChanged += (s, e) =>
            {
                if (customAccBox.SelectedItem == null) return;
                activeSkin.Accessory = (AccessoryType)Enum.Parse(typeof(AccessoryType), customAccBox.SelectedItem.ToString());
            };
            flow.Controls.Add(customAccBox);

            flow.Controls.Add(new Label { Text = "Colors (click to pick):", ForeColor = TextMuted, AutoSize = true, Margin = new Padding(0, 10, 0, 4) });

            colPrimaryBtn = MakeColorPickerButton("Primary Color", () => activeSkin.Primary, c => { activeSkin.Primary = c; RebuildSkinList(); });
            colSecondaryBtn = MakeColorPickerButton("Secondary Color", () => activeSkin.Secondary, c => { activeSkin.Secondary = c; RebuildSkinList(); });
            colLimbBtn = MakeColorPickerButton("Limbs Color", () => activeSkin.LimbColor, c => { activeSkin.LimbColor = c; });
            colAccentBtn = MakeColorPickerButton("Accent / Glow", () => activeSkin.Accent, c => { activeSkin.Accent = c; activeSkin.Glow = c; });

            flow.Controls.AddRange(new Control[] { colPrimaryBtn, colSecondaryBtn, colLimbBtn, colAccentBtn });

            var saveBtn = MakeButton("Save as New Skin", AccentPink, (s, e) =>
            {
                string name = string.IsNullOrWhiteSpace(customNameBox.Text) ? "Custom #" + (skins.Count + 1) : customNameBox.Text.Trim();
                var copy = activeSkin.Clone("custom-" + DateTime.Now.Ticks, name);
                skins.Insert(0, copy);
                SelectSkin(copy);
                RebuildSkinList();
            });
            saveBtn.Width = 240;
            saveBtn.Height = 34;
            saveBtn.Margin = new Padding(0, 12, 0, 4);
            flow.Controls.Add(saveBtn);

            tab.Controls.Add(flow);
        }

        private Button MakeColorPickerButton(string label, Func<Color> getter, Action<Color> setter)
        {
            var btn = new Button
            {
                Text = label,
                Width = 240,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = BgCard,
                Margin = new Padding(0, 3, 0, 3),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(90, 255, 255, 255);
            btn.Click += (s, e) =>
            {
                using (var dlg = new ColorDialog { Color = getter(), FullOpen = true })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        setter(dlg.Color);
                        btn.BackColor = dlg.Color;
                    }
                }
            };
            return btn;
        }

        private void SyncCustomizerFromActiveSkin()
        {
            if (customNameBox == null) return;
            customNameBox.Text = activeSkin.Name;
            customShapeBox.SelectedItem = activeSkin.Shape.ToString();
            customAccBox.SelectedItem = activeSkin.Accessory.ToString();
            colPrimaryBtn.BackColor = activeSkin.Primary;
            colSecondaryBtn.BackColor = activeSkin.Secondary;
            colLimbBtn.BackColor = activeSkin.LimbColor;
            colAccentBtn.BackColor = activeSkin.Accent;
        }

        private void BuildSettingsTab(TabPage tab)
        {
            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };

            AddSlider(flow, "Speed", 25, 300, 100, v =>
            {
                cfg.Speed = v / 100f;
                return (v / 100f).ToString("0.00") + "x";
            });
            AddSlider(flow, "Chaos Level", 0, 100, cfg.Chaos, v => { cfg.Chaos = v; return v + "%"; });
            AddSlider(flow, "Bounce / Squash", 0, 100, cfg.Bounce, v => { cfg.Bounce = v; return v + "%"; });
            AddSlider(flow, "Smooth Blend", 10, 94, cfg.Smooth, v => { cfg.Smooth = v; return v + "%"; });
            AddSlider(flow, "Character Scale", 55, 155, 100, v => { cfg.Scale = v / 100f; return (v / 100f).ToString("0.00") + "x"; });
            AddSlider(flow, "Squad Clones", 1, 5, cfg.Squad, v => { cfg.Squad = v; return v + " dancer(s)"; });

            flow.Controls.Add(new Label { Text = "Stage Theme:", ForeColor = AccentCyan, AutoSize = true, Margin = new Padding(0, 10, 0, 4) });
            var themeBox = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgCard, ForeColor = TextMain };
            foreach (var th in themes) themeBox.Items.Add(th.Name);
            themeBox.SelectedIndex = 0;
            themeBox.SelectedIndexChanged += (s, e) => { activeTheme = themes[themeBox.SelectedIndex]; };
            flow.Controls.Add(themeBox);

            flow.Controls.Add(new Label { Text = "Visual FX:", ForeColor = AccentCyan, AutoSize = true, Margin = new Padding(0, 12, 0, 4) });
            AddCheck(flow, "Particles & Confetti", cfg.FxParticles, v => cfg.FxParticles = v);
            AddCheck(flow, "Beat Visualizer Ring", cfg.FxBeatRing, v => cfg.FxBeatRing = v);
            AddCheck(flow, "Motion Trails", cfg.FxTrails, v => cfg.FxTrails = v);
            AddCheck(flow, "Stage Spotlights", cfg.FxLights, v => cfg.FxLights = v);
            AddCheck(flow, "Beat Camera Zoom", cfg.FxBeatZoom, v => cfg.FxBeatZoom = v);
            AddCheck(flow, "Mirror Mode", cfg.FxMirror, v => cfg.FxMirror = v);

            tab.Controls.Add(flow);
        }

        private void AddSlider(FlowLayoutPanel parent, string label, int min, int max, int initial, Func<int, string> onChange)
        {
            var lbl = new Label { Text = label + ": " + onChange(initial), ForeColor = TextMain, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
            var bar = new TrackBar
            {
                Minimum = min,
                Maximum = max,
                Value = initial,
                TickStyle = TickStyle.None,
                Width = 240,
                Height = 28,
                BackColor = BgPanel
            };
            bar.ValueChanged += (s, e) => { lbl.Text = label + ": " + onChange(bar.Value); };
            parent.Controls.Add(lbl);
            parent.Controls.Add(bar);
        }

        private void AddCheck(FlowLayoutPanel parent, string text, bool initial, Action<bool> onChange)
        {
            var cb = new CheckBox { Text = text, Checked = initial, AutoSize = true, ForeColor = TextMain, Margin = new Padding(0, 3, 0, 3) };
            cb.CheckedChanged += (s, e) => onChange(cb.Checked);
            parent.Controls.Add(cb);
        }

        private void BuildEmotesPanel(Panel panel)
        {
            var header = new Label
            {
                Text = "DANCES & EMOTES (" + emotes.Count + ")",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = AccentPink,
                Dock = DockStyle.Top,
                Height = 26
            };

            emoteSearchBox = new TextBox
            {
                Dock = DockStyle.Top,
                BackColor = BgCard,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            emoteSearchBox.TextChanged += (s, e) => RebuildEmoteList();

            var catFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 62,
                WrapContents = true,
                Padding = new Padding(0, 6, 0, 4),
                BackColor = Color.Transparent
            };

            foreach (var cat in EmoteCatalog.Categories)
            {
                string c = cat;
                var btn = MakeButton(c, c == activeCategory ? AccentPink : BgCard, (s, e) =>
                {
                    activeCategory = c;
                    foreach (Control ctrl in catFlow.Controls)
                    {
                        ctrl.BackColor = ctrl.Text == activeCategory ? AccentPink : BgCard;
                    }
                    RebuildEmoteList();
                });
                btn.Height = 24;
                btn.Padding = new Padding(6, 0, 6, 0);
                btn.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
                catFlow.Controls.Add(btn);
            }

            emoteListPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = BgPanel
            };

            panel.Controls.Add(emoteListPanel);
            panel.Controls.Add(catFlow);
            panel.Controls.Add(emoteSearchBox);
            panel.Controls.Add(header);
        }

        private Panel BuildAudioBar()
        {
            var bar = new Panel
            {
                Height = 52,
                BackColor = BgPanel,
                Padding = new Padding(10, 8, 10, 8)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var loadBtn = MakeButton("Load Song (MP3/WAV)", AccentPurple, (s, e) => LoadSongDialog());
            songPlayBtn = MakeButton("Play/Pause", BgCard, (s, e) =>
            {
                bool playing = audio.ToggleSong();
                songPlayBtn.Text = playing ? "Pause Song" : "Play Song";
                demoBtn.Text = "Demo Beat: Off";
            });
            songPlayBtn.Enabled = false;

            demoBtn = MakeButton("Demo Beat: Off", BgCard, (s, e) =>
            {
                bool on = audio.ToggleDemo(cfg.Bpm);
                demoBtn.Text = on ? "Demo Beat: ON" : "Demo Beat: Off";
                demoBtn.BackColor = on ? AccentPink : BgCard;
            });

            trackLabel = new Label
            {
                Text = "No song loaded — load MP3/WAV or click Demo Beat",
                AutoSize = true,
                ForeColor = TextMuted,
                Margin = new Padding(10, 8, 8, 0)
            };

            flow.Controls.AddRange(new Control[] { loadBtn, songPlayBtn, demoBtn, trackLabel });
            bar.Controls.Add(flow);
            return bar;
        }

        private Panel BuildChoreoBar()
        {
            var bar = new Panel
            {
                Height = 64,
                BackColor = Color.FromArgb(16, 20, 40),
                Padding = new Padding(10, 6, 10, 6)
            };

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 26, WrapContents = false };
            top.Controls.Add(new Label { Text = "Choreography Queue:", ForeColor = AccentCyan, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 4, 8, 0) });

            var runBtn = MakeButton("Run Queue", BgCard, null);
            runBtn.Height = 24;
            runBtn.Click += (s, e) =>
            {
                if (queue.Count == 0) return;
                queueRunning = !queueRunning;
                if (queueRunning)
                {
                    autoChaos = false;
                    autoChaosBtn.Text = "Auto-Chaos: Off";
                    SelectEmote(queue[queueIndex % queue.Count]);
                }
                runBtn.Text = queueRunning ? "Pause Queue" : "Run Queue";
                runBtn.BackColor = queueRunning ? AccentPink : BgCard;
                RebuildQueueChips();
            };

            var clearBtn = MakeButton("Clear", BgCard, (s, e) =>
            {
                queue.Clear();
                queueRunning = false;
                runBtn.Text = "Run Queue";
                runBtn.BackColor = BgCard;
                RebuildQueueChips();
            });
            clearBtn.Height = 24;

            top.Controls.AddRange(new Control[] { runBtn, clearBtn });

            queuePanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            bar.Controls.Add(queuePanel);
            bar.Controls.Add(top);
            RebuildQueueChips();
            return bar;
        }

        private void RebuildSkinList()
        {
            skinListPanel.SuspendLayout();
            skinListPanel.Controls.Clear();
            foreach (var sk in skins)
            {
                Skin skin = sk;
                bool isSelected = skin.Id == activeSkin.Id;
                var btn = new Button
                {
                    Width = 122,
                    Height = 56,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = isSelected ? Color.FromArgb(55, 68, 120) : BgCard,
                    ForeColor = TextMain,
                    Text = skin.Name + "\n[" + skin.Tag + "]",
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Margin = new Padding(3),
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = isSelected ? 2 : 1;
                btn.FlatAppearance.BorderColor = isSelected ? AccentCyan : skin.Primary;
                btn.Click += (s, e) => SelectSkin(skin);
                skinListPanel.Controls.Add(btn);
            }
            skinListPanel.ResumeLayout();
        }

        private void RebuildEmoteList()
        {
            string q = emoteSearchBox != null ? emoteSearchBox.Text.Trim().ToLowerInvariant() : "";
            emoteListPanel.SuspendLayout();
            emoteListPanel.Controls.Clear();

            foreach (var em in emotes)
            {
                if (activeCategory != "All" && em.Category != activeCategory) continue;
                if (!string.IsNullOrEmpty(q) && !em.Name.ToLowerInvariant().Contains(q) && !em.Category.ToLowerInvariant().Contains(q)) continue;

                Emote emote = em;
                bool isSel = emote.Id == activeEmote.Id;

                var card = new Panel
                {
                    Width = 136,
                    Height = 54,
                    BackColor = isSel ? Color.FromArgb(95, 35, 76) : BgCard,
                    Margin = new Padding(3),
                    Cursor = Cursors.Hand
                };

                var nameLbl = new Label
                {
                    Text = emote.Name,
                    ForeColor = TextMain,
                    Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                    Location = new Point(7, 6),
                    Width = 122,
                    Height = 18
                };

                var catLbl = new Label
                {
                    Text = emote.Category,
                    ForeColor = TextMuted,
                    Font = new Font("Segoe UI", 7.3f),
                    Location = new Point(7, 29),
                    AutoSize = true
                };

                var addQ = new Button
                {
                    Text = "+Q",
                    Width = 34,
                    Height = 20,
                    Location = new Point(96, 28),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(46, 56, 98),
                    ForeColor = AccentCyan,
                    Font = new Font("Segoe UI", 7f, FontStyle.Bold)
                };
                addQ.FlatAppearance.BorderSize = 0;
                addQ.Click += (s, e) =>
                {
                    queue.Add(emote);
                    RebuildQueueChips();
                };

                EventHandler pick = (s, e) => SelectEmote(emote);
                card.Click += pick;
                nameLbl.Click += pick;
                catLbl.Click += pick;

                card.Controls.AddRange(new Control[] { nameLbl, catLbl, addQ });
                emoteListPanel.Controls.Add(card);
            }
            emoteListPanel.ResumeLayout();
        }

        private void RebuildQueueChips()
        {
            queuePanel.Controls.Clear();
            if (queue.Count == 0)
            {
                queuePanel.Controls.Add(new Label { Text = "Click +Q on dances to build a combo routine", ForeColor = TextMuted, AutoSize = true, Margin = new Padding(2, 5, 0, 0) });
                return;
            }
            for (int i = 0; i < queue.Count; i++)
            {
                int idx = i;
                bool curr = queueRunning && idx == queueIndex;
                var chip = MakeButton(queue[i].Name + " x", curr ? AccentPink : AccentPurple, (s, e) =>
                {
                    queue.RemoveAt(idx);
                    if (queueIndex >= queue.Count) queueIndex = 0;
                    RebuildQueueChips();
                });
                chip.Height = 22;
                chip.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
                queuePanel.Controls.Add(chip);
            }
        }

        private void SelectSkin(Skin skin)
        {
            activeSkin = skin;
            SyncCustomizerFromActiveSkin();
            RebuildSkinList();
            UpdateHud();
            renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.5f, activeSkin, 18);
        }

        private void SelectEmote(Emote emote)
        {
            activeEmote = emote;
            RebuildEmoteList();
            UpdateHud();
            if (cfg.FxParticles)
            {
                renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.5f, activeSkin, 12);
            }
        }

        private void UpdateHud()
        {
            hudLabel.Text = activeSkin.Name + "  |  " + activeEmote.Name + "  |  " + cfg.Bpm + " BPM";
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
                        demoBtn.Text = "Demo Beat: Off";
                        demoBtn.BackColor = BgCard;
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
                int bpm = Math.Max(40, Math.Min(240, (int)Math.Round(60000.0 / (sum / (tapTimes.Count - 1)))));
                bpmInput.Value = bpm;
                UpdateHud();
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
            autoChaosBtn.Text = autoChaos ? "Auto-Chaos: ON" : "Auto-Chaos: Off";
            autoChaosBtn.BackColor = autoChaos ? AccentPink : Color.FromArgb(62, 46, 110);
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
            activeTheme = themes[rng.Next(themes.Count)];
        }

        private void OnHotKey(object sender, KeyEventArgs e)
        {
            if (ActiveControl is TextBox || ActiveControl is NumericUpDown) return;
            if (e.KeyCode == Keys.Space) { e.SuppressKeyPress = true; ToggleAnimPlay(); }
            else if (e.KeyCode == Keys.T) HandleTapTempo();
            else if (e.KeyCode == Keys.B) SyncBeat();
            else if (e.KeyCode == Keys.R) RandomizeCombo();
            else if (e.KeyCode == Keys.F) renderer.SpawnBurst(stagePanel.Width / 2f, stagePanel.Height * 0.45f, activeSkin, 32);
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
                beatDot.BackColor = AccentPink;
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
            else if ((totalBeats - whole) > 0.25)
            {
                beatDot.BackColor = AccentCyan;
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

        private static Button MakeButton(string text, Color bg, EventHandler onClick)
        {
            var btn = new Button
            {
                Text = text,
                AutoSize = true,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Padding = new Padding(8, 0, 8, 0),
                Margin = new Padding(3),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            if (onClick != null) btn.Click += onClick;
            return btn;
        }
    }
}
