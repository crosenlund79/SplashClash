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
        public enum Screen { None, Main, Settings, Controls, Classes, Hud, Pause, Results }
        public Screen Current { get; private set; }
        GameApp _app; VisualElement _root; UIDocument _doc;
        readonly Dictionary<Screen, VisualElement> _screens = new Dictionary<Screen, VisualElement>();
        Screen _back = Screen.Main;
        public HudView Hud { get; private set; }
        ClassId _picked = ClassId.Bomber;
        readonly List<VisualElement> _cards = new List<VisualElement>();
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
            _picked = (ClassId)PlayerPrefs.GetInt("SC.Class", (int)ClassId.Bomber);
            Hud = new HudView(app);
            Add(Screen.Hud, Hud.Root); Add(Screen.Main, BuildMain()); Add(Screen.Settings, BuildSettings()); Add(Screen.Controls, BuildControls()); Add(Screen.Classes, BuildClasses()); Add(Screen.Pause, BuildPause());
            Show(Screen.Main);
        }

        void Add(Screen s, VisualElement e) { e.AddToClassList("fill"); e.style.display = DisplayStyle.None; _screens[s] = e; _root.Add(e); }

        public void Show(Screen s)
        {
            if (s == Screen.Results) { VisualElement old; if (_screens.TryGetValue(s, out old)) old.RemoveFromHierarchy(); Add(s, BuildResults()); }
            Current = s;
            foreach (var kv in _screens) kv.Value.style.display = kv.Key == s || (kv.Key == Screen.Hud && s == Screen.Pause) ? DisplayStyle.Flex : DisplayStyle.None;
            if (s == Screen.Settings) { var e = BuildSettings(); _screens[s].RemoveFromHierarchy(); Add(s, e); e.style.display = DisplayStyle.Flex; }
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
            col.Add(Text("Three teams. One backyard. Nobody stays dry.", "tagline"));
            var play = Btn("PLAY", () => Show(Screen.Classes), "btn-primary"); play.style.width = 380; play.style.alignSelf = Align.FlexStart; col.Add(play);
            foreach (var b in new[] { Btn("Settings", () => { _back = Screen.Main; Show(Screen.Settings); }), Btn("Controls", () => { _back = Screen.Main; Show(Screen.Controls); }), Btn("Quit", _app.Quit) }) { b.style.width = 300; b.style.alignSelf = Align.FlexStart; col.Add(b); }
            var lab = Btn("Impact Lab: just throw things", () => _app.StartLab(ClassId.Bomber), "btn-small", "btn-ghost"); lab.style.alignSelf = Align.FlexStart; lab.style.marginTop = 26; col.Add(lab);
            e.Add(col);
            var v = Text("M001 First Splash  -  v" + Application.version, "muted"); v.style.position = Position.Absolute; v.style.right = 28; v.style.bottom = 20; v.style.color = Color.white; v.style.fontSize = 18; e.Add(v);
            return e;
        }

        VisualElement BuildSettings()
        {
            var e = Box("center", "scrim"); var p = Box("panel"); e.Add(p);
            p.Add(Text("Settings", "display", "title"));
            Stepper(p, "Mouse sensitivity", () => _app.Sensitivity, v => _app.Sensitivity = v, 0.1f, 3f, 0.1f, v => v.ToString("0.0"));
            foreach (var ch in new[] { FrogBoxAudioChannel.Master, FrogBoxAudioChannel.Sfx, FrogBoxAudioChannel.Ui, FrogBoxAudioChannel.Ambience })
            {
                var c = ch; string n = ch == FrogBoxAudioChannel.Sfx ? "Splashes and effects" : ch == FrogBoxAudioChannel.Ui ? "Interface sounds" : ch == FrogBoxAudioChannel.Ambience ? "Garden ambience" : "Master volume";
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
            Key(b, "Interact and refill", "E"); Key(b, "Special ability", "Q"); Key(b, "Balloon size", "1", "2", "3", "4"); Key(b, "Next balloon size", "Wheel"); Key(b, "Cancel a charged throw", "Left click"); Key(b, "Pause", "Esc");
            var tip = Text("Cover the most ground to win. Knocking players out only buys you time to paint.", "muted"); tip.style.marginTop = 18; p.Add(tip);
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
            var t = Text("Pick your splasher", "display", "title"); t.style.color = Color.white; t.style.fontSize = 66; t.style.marginBottom = 26; e.Add(t);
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
                card.RegisterCallback<ClickEvent>(ev => { AudioManager.PlayUi(Sfx.Click); Pick(idx); if (ev.clickCount == 2) _app.StartMatch(_picked); });
                card.RegisterCallback<PointerEnterEvent>(_ => AudioManager.PlayUi(Sfx.Hover));
            }
            var foot = Box("row"); foot.style.marginTop = 26; e.Add(foot);
            foot.Add(Btn("Back", () => Show(Screen.Main)));
            var diff = Btn("", () => { }, ""); diff.style.width = 330; diff.style.marginLeft = 18; diff.style.marginRight = 18;
            Action name = () => diff.text = "Bots: " + _app.Difficulty.displayName; name(); diff.clicked += () => { _app.NextDifficulty(); name(); }; foot.Add(diff);
            var go = Btn("SPLASH!", () => _app.StartMatch(_picked), "btn-primary"); go.style.width = 320; foot.Add(go);
            Pick((int)_picked);
            return e;
        }

        void Pick(int i) { _picked = (ClassId)i; PlayerPrefs.SetInt("SC.Class", i); for (int k = 0; k < 3; k++) _cards[k].EnableInClassList("card-on", k == i); _app.PreviewPick(i); }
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
            string head = m.Winner < 0 ? "PERFECT TIE!" : won ? "YOU WIN!" : Teams.Names[m.Winner].ToUpperInvariant() + " WINS";
            var title = Text(head, "display", "result-title"); title.style.unityTextOutlineColor = m.Winner < 0 ? Palette.Ink : Palette.TeamDark[m.Winner]; title.style.color = m.Winner < 0 ? Color.white : Color.Lerp(Palette.TeamLight[m.Winner], Color.white, 0.55f); e.Add(title);
            _resultAnim.Add(t => { float k = Mathf.Clamp01(t / 0.4f), s = 1f + 2.7f * Mathf.Pow(k - 1f, 3f) + 1.7f * Mathf.Pow(k - 1f, 2f); title.style.scale = new Scale(Vector3.one * Mathf.Max(0.01f, s)); });
            var row = Box("row"); row.style.alignItems = Align.Stretch; row.style.marginTop = 14; row.style.flexGrow = 1; row.style.width = 1720; row.style.justifyContent = Justify.SpaceBetween; e.Add(row);
            var left = Box("panel"); left.style.alignSelf = Align.FlexEnd; left.style.marginBottom = 46; row.Add(left);
            left.Add(Text("Backyard coverage", "display", "h2"));
            var order = new List<int> { 0, 1, 2 }; order.Sort((a, b) => m.FinalShare[b].CompareTo(m.FinalShare[a]));
            float top = Mathf.Max(0.01f, m.FinalShare[order[0]]);
            foreach (int t in order)
            {
                int team = t; var r = Box("result-row"); r.Add(new VectorIcon(Teams.Symbols[t], 58, Color.white).Badge(Palette.Team[t]));
                var track = Box("result-track"); var fill = Box(); fill.style.height = Length.Percent(100f); fill.style.backgroundColor = Palette.Team[t]; fill.style.borderTopRightRadius = fill.style.borderBottomRightRadius = 22; track.Add(fill); r.Add(track);
                var pct = Text("", "display", "result-pct"); r.Add(pct); left.Add(r);
                _resultAnim.Add(x => { float k = 1f - Mathf.Pow(1f - Mathf.Clamp01((x - 0.35f) / 1.3f), 3f); fill.style.width = Length.Percent(m.FinalShare[team] / top * 100f * k); pct.text = (m.FinalShare[team] * 100f * k).ToString("0.0") + "%"; });
            }
            left.Add(Text("Dry ground: " + (m.FinalNeutral * 100f).ToString("0.0") + "%", "muted"));
            if (me != null)
            {
                var right = Box("panel"); right.style.alignSelf = Align.FlexEnd; right.style.marginBottom = 46; row.Add(right);
                var s = me.Stats; right.Add(Text("Your splash report", "display", "h2"));
                var grid = Box("row"); grid.style.flexWrap = Wrap.Wrap; grid.style.width = 690; right.Add(grid);
                float area = s.cellsClaimed * World.Territory.Grid.CellArea; int rank = 1; foreach (var o in m.Participants) if (o.Stats.cellsClaimed > s.cellsClaimed) rank++;
                Stat(grid, Mathf.RoundToInt(area), " m\u00B2", "ground claimed"); Stat(grid, s.knockouts, "", "opponents soaked"); Stat(grid, s.timesSoaked, "", "times soaked"); Stat(grid, s.headshots, "", "headshots"); Stat(grid, s.knockdowns, "", "knockdowns"); Stat(grid, s.ragdolls, "", "ragdolls caused");
                string line = "Painter rank " + rank + " of " + m.Participants.Count + (s.longestHit > 1f ? "   -   longest hit " + s.longestHit.ToString("0.0") + " m" : "") + (s.barrels > 0 ? "   -   barrels burst " + s.barrels : "");
                var sum = Text(line, "muted"); sum.style.marginTop = 8; right.Add(sum);
                var btns = Box("row"); btns.style.marginTop = 10; btns.style.justifyContent = Justify.FlexEnd; right.Add(btns);
                btns.Add(Btn("Main menu", _app.ToMenu)); var swap = Btn("Change class", () => _app.ToClassSelect()); swap.style.marginLeft = 12; btns.Add(swap);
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
