using System;
using System.Collections.Generic;
using FrogBox.AudioVolume;
using FrogBox.GraphicsPresets;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashClash
{
    /// <summary>Owns the UI document and switches between screens. Screens only read game state and call back into <see cref="GameApp"/>.</summary>
    public sealed class GameUi : MonoBehaviour
    {
        public enum Screen { None, Main, Settings, Controls, Setup, Classes, Hud, Pause, Results }
        public Screen Current { get; private set; }
        GameApp _app; VisualElement _root; UIDocument _doc;
        readonly Dictionary<Screen, VisualElement> _screens = new Dictionary<Screen, VisualElement>();
        Screen _back = Screen.Main;
        public HudView Hud { get; private set; }
        ClassId _picked = ClassId.Bomber; GunId _gun = GunId.RapidBlaster;
        readonly List<VisualElement> _cards = new List<VisualElement>(), _gunCards = new List<VisualElement>();
        Label _difficulty;
        float _resultT = -1f; readonly List<Action<float>> _resultAnim = new List<Action<float>>();

        public void Init(GameApp app)
        {
            _app = app;
            _doc = gameObject.AddComponent<UIDocument>();
            _doc.panelSettings = Resources.Load<PanelSettings>("UI/SplashPanel");
            _root = _doc.rootVisualElement;
            _root.styleSheets.Add(Resources.Load<StyleSheet>("UI/SplashClash"));
            _root.AddToClassList("root"); _root.pickingMode = PickingMode.Ignore;
            _picked = _app.Setup.cls; _gun = _app.Setup.gun;
            Hud = new HudView(app);
            Add(Screen.Hud, Hud.Root); Add(Screen.Main, BuildMain()); Add(Screen.Settings, BuildSettings()); Add(Screen.Controls, BuildControls()); Add(Screen.Setup, BuildSetup()); Add(Screen.Classes, BuildClasses()); Add(Screen.Pause, BuildPause());
            Show(Screen.Main);
        }

        void Add(Screen s, VisualElement e) { e.AddToClassList("fill"); e.style.display = DisplayStyle.None; _screens[s] = e; _root.Add(e); }

        public void Show(Screen s)
        {
            if (s == Screen.Results) { VisualElement old; if (_screens.TryGetValue(s, out old)) old.RemoveFromHierarchy(); Add(s, BuildResults()); }
            Current = s;
            foreach (var kv in _screens) kv.Value.style.display = kv.Key == s || (kv.Key == Screen.Hud && s == Screen.Pause) ? DisplayStyle.Flex : DisplayStyle.None;
            if (s == Screen.Settings) { var e = BuildSettings(); _screens[s].RemoveFromHierarchy(); Add(s, e); e.style.display = DisplayStyle.Flex; }
            if (s == Screen.Setup) { var e = BuildSetup(); _screens[s].RemoveFromHierarchy(); Add(s, e); e.style.display = DisplayStyle.Flex; }
            _app.PreviewVisible(s == Screen.Classes);
        }

        public void SetVisible(bool on) { _root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; }

        // ------------------------------------------------------------ small builders

        public static T El<T>(T e, params string[] cls) where T : VisualElement { foreach (var c in cls) e.AddToClassList(c); return e; }
        public static Label Text(string s, params string[] cls) { var l = new Label(s) { pickingMode = PickingMode.Ignore }; return El(l, cls); }
        static VisualElement Box(params string[] cls) { return El(new VisualElement(), cls); }

        static Button Btn(string text, Action a, params string[] cls)
        {
            var b = new Button { text = text };
            b.ClearClassList(); El(b, "btn"); El(b, cls);
            b.clicked += () => { AudioManager.PlayUi(Sfx.Click); a(); };
            b.RegisterCallback<PointerEnterEvent>(_ => AudioManager.PlayUi(Sfx.Hover));
            return b;
        }

        // ------------------------------------------------------------ screens

        VisualElement BuildMain()
        {
            var e = Box(); e.pickingMode = PickingMode.Ignore;
            var col = Box("menu-column");
            col.Add(Text("SPLASH", "display", "logo-1")); col.Add(Text("CLASH", "display", "logo-2"));
            col.Add(Text("Three arenas. Four ways to play. Nobody stays dry.", "tagline"));
            var play = Btn("PLAY", () => Show(Screen.Setup), "btn-primary"); play.style.width = 380; play.style.alignSelf = Align.FlexStart; col.Add(play);
            var quick = Btn("Quick match", () => _app.StartMatch(_app.Setup)); quick.style.width = 300; quick.style.alignSelf = Align.FlexStart; col.Add(quick);
            foreach (var b in new[] { Btn("Settings", () => { _back = Screen.Main; Show(Screen.Settings); }), Btn("Controls", () => { _back = Screen.Main; Show(Screen.Controls); }), Btn("Quit", _app.Quit) }) { b.style.width = 300; b.style.alignSelf = Align.FlexStart; col.Add(b); }
            var lab = Btn("Impact Lab: just throw things", () => _app.StartLab(ClassId.Bomber), "btn-small", "btn-ghost"); lab.style.alignSelf = Align.FlexStart; lab.style.marginTop = 26; col.Add(lab);
            e.Add(col);
            var v = Text("Backyard Water War  -  v" + Application.version, "muted"); v.style.position = Position.Absolute; v.style.right = 28; v.style.bottom = 20; v.style.color = Color.white; v.style.fontSize = 18; e.Add(v);
            return e;
        }

        VisualElement BuildSettings()
        {
            var e = Box("center", "scrim"); var p = Box("panel"); e.Add(p);
            p.Add(Text("Settings", "display", "title"));
            Stepper(p, "Mouse sensitivity", () => _app.Sensitivity, v => _app.Sensitivity = v, 0.1f, 3f, 0.1f, v => v.ToString("0.0"));
            Stepper(p, "Field of view", () => _app.Fov, v => _app.Fov = v, 50f, 85f, 5f, v => v.ToString("0"));
            Stepper(p, "Camera shake", () => _app.ShakeScale, v => _app.ShakeScale = v, 0f, 1f, 0.25f, v => Mathf.RoundToInt(v * 100f) + "%");
            foreach (var ch in new[] { FrogBoxAudioChannel.Master, FrogBoxAudioChannel.Sfx, FrogBoxAudioChannel.Ui, FrogBoxAudioChannel.Ambience })
            {
                var c = ch; string n = ch == FrogBoxAudioChannel.Sfx ? "Splashes and effects" : ch == FrogBoxAudioChannel.Ui ? "Interface sounds" : ch == FrogBoxAudioChannel.Ambience ? "Arena ambience" : "Master volume";
                Stepper(p, n, () => FrogBoxAudio.GetVolume(c), v => FrogBoxAudio.SetVolume(c, v), 0f, 1f, 0.1f, v => Mathf.RoundToInt(v * 100f) + "%");
            }
            Choice(p, "Graphics", () => FrogBoxGraphics.CurrentPresetName, () => { FrogBoxGraphics.SetPreset((FrogBoxGraphics.CurrentPreset + 1) % FrogBoxGraphics.PresetNames.Length); _app.ApplyQuality(); });
            Choice(p, "Display", () => UnityEngine.Screen.fullScreen ? "Full screen" : "Window", _app.ToggleFullscreen);
            Choice(p, "V-Sync", () => FrogBoxGraphics.VSync ? "On" : "Off", () => FrogBoxGraphics.VSync = !FrogBoxGraphics.VSync);
            Choice(p, "Invert vertical look", () => _app.InvertY ? "On" : "Off", () => _app.InvertY = !_app.InvertY);
            var b = Btn("Done", () => { _app.SaveSettings(); Show(_back); }, "btn-primary"); b.style.fontSize = 34; b.style.alignSelf = Align.FlexEnd; b.style.marginTop = 16; p.Add(b);
            return e;
        }

        static void Stepper(VisualElement parent, string name, Func<float> get, Action<float> set, float min, float max, float step, Func<float, string> show)
        {
            var r = Box("setting"); r.Add(Text(name, "setting-name"));
            var fill = Box("track-fill"); var track = Box("track"); track.Add(fill); var val = Text("", "setting-value");
            Action refresh = () => { fill.style.width = Length.Percent(Mathf.InverseLerp(min, max, get()) * 100f); val.text = show(get()); };
            r.Add(Btn("-", () => { set(Mathf.Clamp(get() - step, min, max)); refresh(); }, "step")); r.Add(track); r.Add(Btn("+", () => { set(Mathf.Clamp(get() + step, min, max)); refresh(); }, "step")); r.Add(val);
            refresh(); parent.Add(r);
        }

        static void Choice(VisualElement parent, string name, Func<string> get, Action next)
        {
            var r = Box("setting"); r.Add(Text(name, "setting-name")); Button b = null;
            b = Btn(get(), () => { next(); b.schedule.Execute(() => b.text = get()).ExecuteLater(60); }, "btn-small"); b.style.flexGrow = 1; r.Add(b); parent.Add(r);
        }

        VisualElement BuildControls()
        {
            var e = Box("center", "scrim"); var p = Box("panel"); e.Add(p);
            p.Add(Text("Controls", "display", "title"));
            var cols = Box("row"); cols.style.alignItems = Align.FlexStart; p.Add(cols);
            var a = Box(); var b = Box(); b.style.marginLeft = 40; cols.Add(a); cols.Add(b);
            Key(a, "Move", "W", "A", "S", "D"); Key(a, "Look and aim", "Mouse"); Key(a, "Main equipment", "Left click"); Key(a, "Second action / charge", "Right click"); Key(a, "Jump", "Space"); Key(a, "Sprint", "Shift");
            Key(b, "Interact and refill", "E"); Key(b, "Special ability", "Q"); Key(b, "Balloon size", "1", "2", "3", "4"); Key(b, "Switch equipment", "Wheel"); Key(b, "Swap to water gun and back", "F"); Key(b, "Reload the water gun", "R"); Key(b, "Scoreboard", "Tab"); Key(b, "Pause", "Esc");
            var tip = Text("Everybody carries class equipment and one water gun. Guns reload from your tank; taps fill both.", "muted"); tip.style.marginTop = 18; p.Add(tip);
            var done = Btn("Got it", () => Show(_back), "btn-primary"); done.style.fontSize = 34; done.style.alignSelf = Align.FlexEnd; done.style.marginTop = 16; p.Add(done);
            return e;
        }

        static void Key(VisualElement parent, string what, params string[] keys)
        {
            var r = Box("key-row"); var s = Box("key-slot"); r.Add(s);
            foreach (var k in keys) { var l = Text(k, "key"); l.style.marginRight = 5; s.Add(l); }
            r.Add(Text(what)); parent.Add(r);
        }

        VisualElement BuildClasses()
        {
            var e = Box("center", "scrim");
            var t = Text("Pick your splasher", "display", "title"); t.style.color = Color.white; t.style.fontSize = 54; t.style.marginBottom = 14; e.Add(t);
            var row = Box("row"); row.style.alignItems = Align.Stretch; e.Add(row);
            _cards.Clear();
            for (int i = 0; i < 3; i++)
            {
                var c = GameConfig.Active.Class((ClassId)i); int idx = i;
                var card = Box("card"); card.focusable = true; _cards.Add(card); row.Add(card);
                var art = Box("card-art"); art.style.backgroundColor = new[] { Palette.TeamLight[0], Palette.TeamLight[1], Palette.TeamLight[2] }[i]; art.style.backgroundImage = Background.FromRenderTexture(_app.Preview(i)); art.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); card.Add(art);
                var head = Box("row"); head.style.marginTop = 10; head.Add(new VectorIcon(new[] { "sprayer", "bomber", "defender" }[i], 54, Color.white).Badge(Palette.Team[0]));
                var names = Box(); names.style.marginLeft = 14; names.Add(Text(c.displayName, "display", "card-name")); names.Add(Text(c.role, "card-role")); head.Add(names); card.Add(head);
                string[] icons = { new[] { "sprayer", "charge", "cannon" }[i], new[] { "burst", "area", "blast" }[i], new[] { "surge", "party", "barricade" }[i] };
                string[] lines = i == 0 ? new[] { "Steady spray that soaks up ground", "Wide burst for close quarters" } : i == 1 ? new[] { "Four balloon sizes, hold to charge", "Clears cover, flattens crowds" } : new[] { "Heavy slugs that shove", "Pressure blast clears your space" };
                for (int k = 0; k < 3; k++)
                {
                    var l = Box("card-line"); l.Add(new VectorIcon(icons[k], 34, k == 2 ? Palette.Team[1] : Palette.Ink)); l.Add(Text(k < 2 ? lines[k] : c.ability.displayName + ": " + c.ability.description, "card-line-text")); card.Add(l);
                }
                var ratings = Box(); ratings.style.marginTop = 8; card.Add(ratings);
                Rating(ratings, "Coverage", c.ratingCoverage, Palette.Team[0]); Rating(ratings, "Impact", c.ratingImpact, Palette.Team[2]); Rating(ratings, "Range", c.ratingRange, Palette.Team[1]); Rating(ratings, "Toughness", c.ratingToughness, Palette.Good);
                card.RegisterCallback<ClickEvent>(ev => { AudioManager.PlayUi(Sfx.Click); Pick(idx); if (ev.clickCount == 2) Go(); });
                card.RegisterCallback<PointerEnterEvent>(_ => AudioManager.PlayUi(Sfx.Hover));
            }
            var guns = Box("row"); guns.style.marginTop = 20; guns.style.alignItems = Align.Stretch; e.Add(guns); _gunCards.Clear();
            for (int i = 0; i < Guns.All.Length; i++)
            {
                var g = Guns.All[i]; int idx = i; var card = Box("gun-card"); _gunCards.Add(card); guns.Add(card);
                var art = Box("gun-art"); art.style.backgroundImage = Background.FromRenderTexture(_app.GunPreview(i)); art.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); card.Add(art);
                card.Add(Text(g.name, "display", "gun-name")); card.Add(Text(g.line, "gun-line"));
                Rating(card, "Reach", g.reach, Palette.Team[1]); Rating(card, "Soak", g.soak, Palette.Team[0]); Rating(card, "Pace", g.pace, Palette.Good); Rating(card, "Tank", g.tank, Palette.Team[2]);
                card.RegisterCallback<ClickEvent>(ev => { AudioManager.PlayUi(Sfx.Click); PickGun(idx); if (ev.clickCount == 2) Go(); }); card.RegisterCallback<PointerEnterEvent>(_ => AudioManager.PlayUi(Sfx.Hover));
            }
            var foot = Box("row"); foot.style.marginTop = 14; e.Add(foot);
            foot.Add(Btn("Back", () => Show(Screen.Setup)));
            var go = Btn("SPLASH!", Go, "btn-primary"); go.style.width = 320; go.style.marginLeft = 18; foot.Add(go);
            Pick((int)_picked); PickGun((int)_gun);
            return e;
        }

        void Pick(int i) { _picked = (ClassId)i; for (int k = 0; k < 3; k++) _cards[k].EnableInClassList("card-on", k == i); _app.PreviewPick(i); }
        void PickGun(int i) { _gun = (GunId)i; for (int k = 0; k < _gunCards.Count; k++) _gunCards[k].EnableInClassList("gun-on", k == i); _app.PreviewGun(i); }
        void Go() { var s = _app.Setup; s.cls = _picked; s.gun = _gun; s.Save(); _app.StartMatch(s); }

        /// <summary>Mode, place and party size on one page.</summary>
        VisualElement BuildSetup()
        {
            var s = _app.Setup; var e = Box("center", "scrim");
            var t = Text("Set up the splash", "display", "title"); t.style.color = Color.white; t.style.fontSize = 60; t.style.marginBottom = 16; e.Add(t);
            var modes = Box("row"); modes.style.alignItems = Align.Stretch; e.Add(modes); var modeCards = new List<VisualElement>();
            var arenas = Box("row"); arenas.style.alignItems = Align.Stretch; arenas.style.marginTop = 18; e.Add(arenas); var arenaCards = new List<VisualElement>();
            var opts = Box("panel", "options"); e.Add(opts); Action options = null;
            for (int i = 0; i < 4; i++)
            {
                int m = i; var c = Box("mode-card"); modeCards.Add(c); modes.Add(c); c.Add(new VectorIcon(MatchSetup.ModeIcons[i], 66, Color.white).Badge(new[] { Palette.Team[0], Palette.Sky, Palette.Team[2], Palette.Team[1] }[i]));
                var n = Box(); n.style.marginLeft = 14; n.style.flexShrink = 1; n.Add(Text(MatchSetup.ModeNames[i], "display", "mode-name")); n.Add(Text(MatchSetup.ModeLines[i], "card-line-text", "mode-text")); c.Add(n);
                c.RegisterCallback<ClickEvent>(_ => { AudioManager.PlayUi(Sfx.Click); s.mode = (GameMode)m; for (int k = 0; k < 4; k++) modeCards[k].EnableInClassList("card-on", k == m); options(); }); c.RegisterCallback<PointerEnterEvent>(_ => AudioManager.PlayUi(Sfx.Hover)); c.EnableInClassList("card-on", (int)s.mode == i);
            }
            for (int i = 0; i < 3; i++)
            {
                int a = i; var c = Box("arena-card"); arenaCards.Add(c); arenas.Add(c); var art = Box("arena-art"); var tex = Resources.Load<Texture2D>("UI/Arena_" + i); if (tex) art.style.backgroundImage = tex; art.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); art.style.backgroundColor = Palette.TeamLight[i]; c.Add(art);
                c.Add(Text(MatchSetup.ArenaNames[i], "display", "mode-name")); c.Add(Text(MatchSetup.ArenaLines[i], "card-line-text", "arena-text"));
                c.RegisterCallback<ClickEvent>(_ => { AudioManager.PlayUi(Sfx.Click); s.arena = (ArenaId)a; for (int k = 0; k < 3; k++) arenaCards[k].EnableInClassList("card-on", k == a); }); c.RegisterCallback<PointerEnterEvent>(_ => AudioManager.PlayUi(Sfx.Hover)); c.EnableInClassList("card-on", (int)s.arena == i);
            }
            options = () =>
            {
                opts.Clear();
                Option(opts, "Duration", () => (s.seconds / 60f).ToString("0.#") + " min", d => { int k = Mathf.Max(0, Array.IndexOf(MatchSetup.Lengths, s.seconds)); s.seconds = MatchSetup.Lengths[Mathf.Clamp(k + d, 0, MatchSetup.Lengths.Length - 1)]; });
                if (s.Solo) Option(opts, "Players", () => s.soloPlayers.ToString(), d => s.soloPlayers = Mathf.Clamp(s.soloPlayers + d, 2, Teams.Max));
                else { Option(opts, "Teams", () => s.teams.ToString(), d => s.teams = Mathf.Clamp(s.teams + d, 2, 3)); Option(opts, "Team size", () => s.perTeam.ToString(), d => s.perTeam = Mathf.Clamp(s.perTeam + d, 1, 5)); }
                Option(opts, "Bot classes", () => MatchSetup.LineupNames[(int)s.lineup], d => s.lineup = (LineupStyle)(((int)s.lineup + d + 5) % 5));
                Option(opts, "Bot skill", () => _app.Difficulty.displayName, d => _app.NextDifficulty(d));
            };
            options();
            var foot = Box("row"); foot.style.marginTop = 14; e.Add(foot); foot.Add(Btn("Back", () => { s.Save(); Show(Screen.Main); }));
            var next = Btn("NEXT", () => { s.Save(); Show(Screen.Classes); }, "btn-primary"); next.style.width = 320; next.style.marginLeft = 18; foot.Add(next);
            return e;
        }

        static void Option(VisualElement parent, string name, Func<string> get, Action<int> move)
        {
            var c = Box("option"); c.Add(Text(name, "option-name")); var r = Box("row"); c.Add(r); var v = Text(get(), "display", "option-value");
            r.Add(Btn("-", () => { move(-1); v.text = get(); }, "step")); r.Add(v); r.Add(Btn("+", () => { move(1); v.text = get(); }, "step")); parent.Add(c);
        }

        /// <summary>One line per player, best first inside each side. Used by the Tab board and the results.</summary>
        public static VisualElement Scoreboard(MatchManager m)
        {
            var e = Box(); bool ground = m.ByGround, king = m.Setup.mode == GameMode.KingOfTheSplash; float cell = World.Territory.Grid.CellArea;
            var head = Box("board-row"); head.Add(Text("", "board-name")); foreach (var h in new[] { ground ? "Ground" : king ? "Ring" : "Streak", "Soaks", "Soaked", "Drenched", ground ? "Knocked" : "Accuracy" }) head.Add(Text(h, "board-cell", "muted")); e.Add(head);
            var sides = new List<int>(); for (int i = 0; i < m.Sides; i++) sides.Add(i); sides.Sort((a, b) => m.Standing(b).CompareTo(m.Standing(a)));
            foreach (int t in sides)
            {
                var list = m.Participants.FindAll(p => p.Team == t); list.Sort((a, b) => ground ? b.Stats.cellsClaimed.CompareTo(a.Stats.cellsClaimed) : king ? b.Stats.zoneSeconds.CompareTo(a.Stats.zoneSeconds) : b.Stats.knockouts.CompareTo(a.Stats.knockouts));
                foreach (var p in list)
                {
                    var s = p.Stats; var r = Box("board-row"); r.style.backgroundColor = p.IsHuman ? Color.Lerp(Palette.TeamLight[t], Palette.Team[t], 0.35f) : Palette.TeamLight[t].Alpha(0.6f);
                    var n = Box("row", "board-name"); n.Add(new VectorIcon(Teams.Symbols[t], 22, Palette.TeamDark[t])); n.Add(new VectorIcon(new[] { "sprayer", "bomber", "defender" }[(int)p.Class.id], 22, Palette.Ink)); n.Add(Text(p.DisplayName, "board-text")); r.Add(n);
                    foreach (var v in new[] { ground ? Mathf.RoundToInt(s.cellsClaimed * cell) + " m\u00B2" : king ? Mathf.RoundToInt(s.zoneSeconds) + " s" : s.bestStreak.ToString(), s.knockouts.ToString(), s.timesSoaked.ToString(), Mathf.RoundToInt(s.soakDealt).ToString(), ground ? (s.knockdowns + s.ragdolls).ToString() : Mathf.RoundToInt(s.Accuracy * 100f) + "%" }) r.Add(Text(v, "board-cell", "board-text"));
                    e.Add(r);
                }
            }
            return e;
        }

        /// <summary>Small honours; each goes to whoever really leads that number.</summary>
        static void Awards(VisualElement parent, MatchManager m)
        {
            var list = new List<(string, string, Participant, string)>();
            Action<string, string, Func<Participant, float>, float, Func<float, string>> add = (icon, name, f, min, show) => { Participant best = null; float v = min; foreach (var p in m.Participants) if (f(p) > v) { v = f(p); best = p; } if (best != null) list.Add((icon, name, best, show(v))); };
            float cell = World.Territory.Grid.CellArea;
            if (m.ByGround) add("area", "Top painter", p => p.Stats.cellsClaimed * cell, 1f, v => v.ToString("0") + " m\u00B2");
            if (m.Setup.mode == GameMode.KingOfTheSplash) add("crown", "Ring royalty", p => p.Stats.zoneSeconds, 1f, v => v.ToString("0") + " s");
            add("drop", "Rainmaker", p => p.Stats.soakDealt, 1f, v => v.ToString("0") + " soak"); add("star", "Longest hit", p => p.Stats.longestHit, 5f, v => v.ToString("0.0") + " m"); add("balloon3", "Bowler", p => p.Stats.knockdowns + p.Stats.ragdolls, 0f, v => v.ToString("0") + " toppled"); add("face", "Wettest socks", p => p.Stats.soakTaken, 1f, v => v.ToString("0") + " taken");
            for (int i = 0; i < list.Count && i < 4; i++)
            {
                var a = list[i]; var r = Box("award"); r.Add(new VectorIcon(a.Item1, 40, Color.white).Badge(Palette.Team[a.Item3.Team])); var n = Box(); n.style.marginLeft = 10; n.Add(Text(a.Item2, "stat-name")); n.Add(Text(a.Item3.DisplayName, "display", "award-name")); r.Add(n); var v = Text(a.Item4, "muted"); v.style.marginLeft = Length.Auto(); r.Add(v); parent.Add(r);
            }
        }

        public void PickForCapture(int i) { Pick(i); }

        static void Rating(VisualElement parent, string name, int v, Color c)
        {
            var r = Box("rating"); r.Add(Text(name, "rating-name"));
            for (int i = 0; i < 5; i++) { var p = Box("pip"); if (i < v) p.style.backgroundColor = c; r.Add(p); }
            parent.Add(r);
        }

        VisualElement BuildPause()
        {
            var e = Box("center", "scrim"); var p = Box("panel"); p.style.width = 460; e.Add(p);
            p.Add(Text("Towel break", "display", "title"));
            p.Add(Btn("Resume", () => _app.SetPaused(false), "btn-primary")); p.Add(Btn("Settings", () => { _back = Screen.Pause; Show(Screen.Settings); })); p.Add(Btn("Controls", () => { _back = Screen.Pause; Show(Screen.Controls); }));
            p.Add(Btn("Restart match", _app.Restart)); p.Add(Btn("Main menu", _app.ToMenu));
            return e;
        }

        VisualElement BuildResults()
        {
            _resultAnim.Clear(); _resultT = 0f;
            var m = World.Match; var me = m.Human;
            var e = Box("center"); e.style.justifyContent = Justify.FlexStart; e.style.paddingTop = 46;
            bool won = me != null && m.Winner == me.Team;
            string head = m.Winner < 0 ? "PERFECT TIE!" : won ? "YOU WIN!" : m.SideName(m.Winner).ToUpperInvariant() + " WINS";
            var title = Text(head, "display", "result-title"); title.style.unityTextOutlineColor = m.Winner < 0 ? Palette.Ink : Palette.TeamDark[m.Winner]; title.style.color = m.Winner < 0 ? Color.white : Color.Lerp(Palette.TeamLight[m.Winner], Color.white, 0.55f); e.Add(title);
            _resultAnim.Add(t => { float k = Mathf.Clamp01(t / 0.4f), s = 1f + 2.7f * Mathf.Pow(k - 1f, 3f) + 1.7f * Mathf.Pow(k - 1f, 2f); title.style.scale = new Scale(Vector3.one * Mathf.Max(0.01f, s)); });
            var row = Box("row"); row.style.alignItems = Align.Stretch; row.style.marginTop = 14; row.style.flexGrow = 1; row.style.width = 1720; row.style.justifyContent = Justify.SpaceBetween; e.Add(row);
            var left = Box("panel"); left.style.alignSelf = Align.FlexEnd; left.style.marginBottom = 46; row.Add(left);
            left.Add(Text(m.Setup.ModeName + "  -  " + MatchSetup.ArenaNames[(int)m.Setup.arena], "display", "h2"));
            bool ground = m.ByGround; Func<int, float> final = i => ground ? m.FinalShare[i] : Mathf.Floor(m.Score[i]); var order = new List<int>(); for (int i = 0; i < m.Sides; i++) order.Add(i); order.Sort((a, b) => final(b).CompareTo(final(a)));
            float top = Mathf.Max(0.01f, final(order[0]));
            foreach (int t in order)
            {
                int team = t; var r = Box("result-row"); if (order.Count > 3) r.style.height = 56; r.Add(new VectorIcon(Teams.Symbols[t], order.Count > 3 ? 46 : 58, Color.white).Badge(Palette.Team[t]));
                var track = Box("result-track"); var fill = Box(); fill.style.height = Length.Percent(100f); fill.style.backgroundColor = Palette.Team[t]; fill.style.borderTopRightRadius = fill.style.borderBottomRightRadius = 22; track.Add(fill); r.Add(track);
                var pct = Text("", "display", "result-pct"); r.Add(pct); left.Add(r);
                _resultAnim.Add(x => { float k = 1f - Mathf.Pow(1f - Mathf.Clamp01((x - 0.35f) / 1.3f), 3f); fill.style.width = Length.Percent(final(team) / top * 100f * k); pct.text = ground ? (final(team) * 100f * k).ToString("0.0") + "%" : Mathf.RoundToInt(final(team) * k).ToString(); });
                if (m.Setup.Solo) { var who = Text(m.SideName(t), "display", "bar-name"); track.Add(who); }
            }
            left.Add(Text(ground ? "Dry ground: " + (m.FinalNeutral * 100f).ToString("0.0") + "%" : m.Setup.mode == GameMode.KingOfTheSplash ? "Seconds holding the ring" : "Opponents soaked", "muted"));
            var honours = Box("awards"); left.Add(honours); Awards(honours, m);
            if (me != null)
            {
                var right = Box("panel"); right.style.alignSelf = Align.FlexEnd; right.style.marginBottom = 46; row.Add(right);
                var s = me.Stats; var titleRow = Box("row"); titleRow.style.justifyContent = Justify.SpaceBetween; right.Add(titleRow); var tableTitle = Text("Your splash report", "display", "h2"); titleRow.Add(tableTitle);
                var mine = Box(); right.Add(mine); var board = Scoreboard(m); board.style.display = DisplayStyle.None; right.Add(board); Button flip = null;
                flip = Btn("All players", () => { bool all = board.style.display == DisplayStyle.None; board.style.display = all ? DisplayStyle.Flex : DisplayStyle.None; mine.style.display = all ? DisplayStyle.None : DisplayStyle.Flex; flip.text = all ? "My report" : "All players"; tableTitle.text = all ? "Everybody" : "Your splash report"; }, "btn-small"); titleRow.Add(flip);
                var grid = Box("row"); grid.style.flexWrap = Wrap.Wrap; grid.style.width = 690; mine.Add(grid);
                float area = s.cellsClaimed * World.Territory.Grid.CellArea; int rank = 1; foreach (var o in m.Participants) if (o.Stats.cellsClaimed > s.cellsClaimed) rank++;
                if (ground) Stat(grid, Mathf.RoundToInt(area), " m\u00B2", "ground claimed"); else if (m.Setup.mode == GameMode.KingOfTheSplash) Stat(grid, Mathf.RoundToInt(s.zoneSeconds), " s", "in the ring"); else Stat(grid, s.bestStreak, "", "best streak"); Stat(grid, s.knockouts, "", "opponents soaked"); Stat(grid, s.timesSoaked, "", "times soaked"); Stat(grid, s.headshots, "", "headshots"); Stat(grid, s.knockdowns, "", "knockdowns"); Stat(grid, s.ragdolls, "", "ragdolls caused");
                Stat(grid, Mathf.RoundToInt(s.soakDealt), "", "soak dealt"); if (!ground) Stat(grid, Mathf.RoundToInt(s.Accuracy * 100f), "%", "shots on target"); else Stat(grid, s.refills, "", "refills"); Stat(grid, s.abilities, "", "abilities used");
                string line = (ground ? "Painter rank " + rank + " of " + m.Participants.Count : m.Participants.Count + " players") + (s.longestHit > 1f ? "   -   longest hit " + s.longestHit.ToString("0.0") + " m" : "") + (s.barrels > 0 ? "   -   barrels burst " + s.barrels : "");
                var sum = Text(line, "muted"); sum.style.marginTop = 8; mine.Add(sum);
                var btns = Box("row"); btns.style.marginTop = 10; btns.style.justifyContent = Justify.FlexEnd; right.Add(btns);
                btns.Add(Btn("Main menu", _app.ToMenu)); var swap = Btn("Change setup", _app.ToSetup); swap.style.marginLeft = 12; btns.Add(swap);
                var again = Btn("AGAIN!", _app.Restart, "btn-primary"); again.style.fontSize = 34; again.style.marginLeft = 12; btns.Add(again);
            }
            foreach (var a in _resultAnim) a(0f);
            return e;
        }

        void Stat(VisualElement parent, int v, string unit, string name)
        {
            var b = Box("stat"); var n = Text("0", "display", "stat-value"); b.Add(n); b.Add(Text(name, "stat-name")); parent.Add(b);
            _resultAnim.Add(t => n.text = Mathf.RoundToInt(v * Mathf.Clamp01((t - 0.9f) / 0.9f)) + unit);
        }

        void Update()
        {
            if (_resultT >= 0f && Current == Screen.Results) { _resultT += Time.unscaledDeltaTime; if (_resultT < 3f) foreach (var a in _resultAnim) a(_resultT); }
            if (Current == Screen.Hud || Current == Screen.Pause) Hud.Tick(Time.unscaledDeltaTime);
        }
    }
}
