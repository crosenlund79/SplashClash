using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashClash
{
    /// <summary>In-match HUD. Everything readable in peripheral vision: territory on top, soak left, water right, balloons centre.</summary>
    public sealed class HudView
    {
        public readonly VisualElement Root = new VisualElement { pickingMode = PickingMode.Ignore };
        readonly GameApp _app;
        readonly VisualElement[] _seg = new VisualElement[3], _chip = new VisualElement[3]; readonly Label[] _pct = new Label[3];
        readonly float[] _shown = new float[3];
        readonly Label _timer, _count, _promptText, _promptKey, _announce, _respawn;
        readonly VisualElement _prompt, _balloons, _pops, _tags;
        readonly VisualElement[] _slot = new VisualElement[4]; readonly VectorIcon[] _slotIcon = new VectorIcon[4];
        readonly LiquidGauge _soak, _water; readonly VectorIcon _ability, _second; readonly Crosshair _cross;
        sealed class Pop { public Label l; public float age; public string text; public int n = 1; }
        readonly List<Pop> _live = new List<Pop>();
        sealed class Tag { public VisualElement e, fill; public Label name; public VectorIcon icon; }
        readonly List<Tag> _tagPool = new List<Tag>();
        float _announceAge = 9f, _countAge = 9f; string _lastCount = "";

        public HudView(GameApp app)
        {
            _app = app;
            _tags = Full(); _cross = new Crosshair(); Root.Add(_cross);
            var top = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "hud-top"); Root.Add(top);
            _timer = GameUi.Text("4:00", "display", "timer"); top.Add(_timer);
            var bar = GameUi.El(new VisualElement(), "share-bar"); top.Add(bar);
            var chips = GameUi.El(new VisualElement(), "share-chips"); top.Add(chips);
            for (int i = 0; i < 3; i++)
            {
                _seg[i] = GameUi.El(new VisualElement(), "share-seg"); _seg[i].style.backgroundColor = Palette.Team[i]; bar.Add(_seg[i]);
                _chip[i] = GameUi.El(new VisualElement(), "chip"); _chip[i].style.backgroundColor = Palette.Team[i]; _chip[i].Add(new VectorIcon(Teams.Symbols[i], 32, Color.white));
                _pct[i] = GameUi.Text("0%", "display", "chip-text"); _chip[i].Add(_pct[i]); chips.Add(_chip[i]);
            }
            var left = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "corner-left"); Root.Add(left);
            _soak = new LiquidGauge(false, 132, 132, Palette.Danger, "face"); left.Add(_soak);
            var right = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "corner-right"); Root.Add(right);
            _second = new VectorIcon("burst", 84, Color.white).Badge(Palette.Ink.Alpha(0.78f)); right.Add(_second); Key(_second, "RMB");
            _ability = new VectorIcon("surge", 112, Color.white).Badge(Palette.Ink.Alpha(0.78f)); _ability.style.marginLeft = 12; _ability.style.marginRight = 16; right.Add(_ability); Key(_ability, "Q");
            _water = new LiquidGauge(true, 92, 214, Palette.Team[0], "drop"); right.Add(_water);
            _balloons = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "balloon-row"); Root.Add(_balloons);
            for (int i = 0; i < 4; i++)
            {
                _slot[i] = GameUi.El(new VisualElement(), "balloon-slot"); _slotIcon[i] = new VectorIcon("balloon" + i, 66, Color.white); _slot[i].Add(_slotIcon[i]);
                _slot[i].Add(GameUi.Text((i + 1).ToString(), "display", "balloon-key")); _balloons.Add(_slot[i]);
            }
            _prompt = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "prompt"); Root.Add(_prompt);
            var pill = GameUi.El(new VisualElement(), "prompt-pill"); _prompt.Add(pill); _promptKey = GameUi.Text("E", "key"); pill.Add(_promptKey); _promptText = GameUi.Text("", "prompt-text"); pill.Add(_promptText);
            _pops = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "pops"); Root.Add(_pops);
            var ann = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "announce"); Root.Add(ann); _announce = GameUi.Text("", "display", "pop"); _announce.style.fontSize = 64; ann.Add(_announce);
            var mid = Full(); GameUi.El(mid, "center"); _count = GameUi.Text("", "display", "big-count"); mid.Add(_count);
            var res = Full(); GameUi.El(res, "center"); _respawn = GameUi.Text("", "display", "pop"); _respawn.style.fontSize = 60; _respawn.style.marginTop = -160; res.Add(_respawn);
        }

        VisualElement Full() { var e = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "fill"); Root.Add(e); return e; }
        static void Key(VisualElement on, string k) { var l = GameUi.Text(k, "key"); l.style.position = Position.Absolute; l.style.bottom = -9; l.style.alignSelf = Align.Center; l.style.fontSize = 15; l.style.paddingTop = l.style.paddingBottom = 2; on.style.alignItems = Align.Center; on.Add(l); }

        public void Bind()
        {
            GameEvents.Impact += OnImpact; GameEvents.Soaked += OnSoaked; GameEvents.WaterHit += OnWater; GameEvents.Announce += OnAnnounce;
        }
        public void Unbind()
        {
            GameEvents.Impact -= OnImpact; GameEvents.Soaked -= OnSoaked; GameEvents.WaterHit -= OnWater; GameEvents.Announce -= OnAnnounce;
        }

        Participant Me { get { return World.Match != null ? World.Match.Human : null; } }

        void OnImpact(Participant by, Participant victim, ImpactResult r, bool direct)
        {
            var me = Me; if (me == null) return;
            if (by == me)
            {
                bool head = direct && r.input.region == HitRegion.Head;
                if (r.level >= ReactionLevel.Stagger || head) { _cross.Hit = 1f; _cross.Heavy = r.level >= ReactionLevel.Knockdown || head; }
                if (head)
                {
                    AddPop(r.level >= ReactionLevel.Ragdoll ? "BONK! HEADSHOT!" : "HEADSHOT!", Palette.Sunny, 56); AudioManager.PlayUi(Sfx.Headshot, 0.8f); FxManager.Headshot(victim.Head);
                    _app.Camera.Punch(0.3f);
                    if (r.level >= ReactionLevel.Ragdoll) _app.HitStop(0.07f);
                }
                else if (r.level == ReactionLevel.Ragdoll) { AddPop("WIPEOUT!", Palette.Sunny, 50); AudioManager.PlayUi(Sfx.Ragdoll, 0.8f); _app.HitStop(0.05f); }
                else if (r.level == ReactionLevel.Knockdown) { AddPop(r.tripped ? "TRIPPED!" : "KNOCKDOWN!", Color.white, 42); AudioManager.PlayUi(Sfx.Ragdoll, 0.5f, 0.85f); }
            }
            else if (victim == me && r.level >= ReactionLevel.Stagger) _app.Camera.Punch(0.25f + 0.12f * (int)r.level);
        }

        void OnWater(Participant by, Participant victim)
        {
            var me = Me; if (me == null || by == null) return;
            if (by == me) { _cross.Hit = Mathf.Max(_cross.Hit, 0.7f); if (_cross.Hit <= 0.71f) _cross.Heavy = false; AudioManager.PlayUi(Sfx.HitMarker, 0.35f); }
            else if (victim == me)
            {
                Vector3 d = by.Position - me.Position; float a = Mathf.DeltaAngle(_app.Camera.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); int slot = by.Id & 3;
                _cross.From[slot] = a; _cross.FromLife[slot] = 1f; _cross.FromColor[slot] = Palette.Team[by.Team];
            }
        }

        void OnSoaked(Participant by, Participant victim)
        {
            var me = Me; if (me == null) return;
            if (by == me) AddPop("SOAKED " + victim.DisplayName.ToUpperInvariant(), Palette.TeamLight[victim.Team], 44);
        }

        void OnAnnounce(string s, int team) { if (Me == null) return; _announce.text = s; _announce.style.color = team >= 0 ? Palette.TeamLight[team] : Color.white; _announceAge = 0f; }

        void AddPop(string s, Color c, float size)
        {
            if (_live.Count > 0) { var last = _live[_live.Count - 1]; if (last.text == s && last.age < 1f) { last.n++; last.age = 0.1f; last.l.text = s + " x" + last.n; return; } }
            if (_live.Count > 3) { _live[0].l.RemoveFromHierarchy(); _live.RemoveAt(0); }
            var l = GameUi.Text(s, "display", "pop"); l.style.color = c; l.style.fontSize = size; _pops.Add(l); _live.Add(new Pop { l = l, text = s });
        }

        public void Tick(float dt)
        {
            var m = World.Match; var me = Me; if (m == null || World.Territory == null) return;
            bool lab = m.Phase == MatchPhase.Sandbox;
            int sec = Mathf.CeilToInt(Mathf.Max(0f, m.TimeLeft)); _timer.text = lab ? "LAB" : sec / 60 + ":" + (sec % 60).ToString("00");
            bool hot = m.Phase == MatchPhase.Playing && sec <= 10; _timer.EnableInClassList("timer-hot", hot); _timer.style.scale = new Scale(Vector3.one * (hot ? 1f + 0.12f * Mathf.Max(0f, 1f - (sec - m.TimeLeft) * 3f) : 1f));
            int lead = 0; for (int i = 1; i < 3; i++) if (World.Territory.Grid.ShareOfTeam(i) > World.Territory.Grid.ShareOfTeam(lead)) lead = i;
            for (int i = 0; i < 3; i++)
            {
                float s = World.Territory.Grid.ShareOfTeam(i); _shown[i] = Mathf.Lerp(_shown[i], s, 1f - Mathf.Exp(-6f * dt));
                _seg[i].style.width = Length.Percent(s * 100f); _pct[i].text = (_shown[i] * 100f).ToString("0") + "%";
                _chip[i].EnableInClassList("chip-lead", i == lead && s > 0.01f); _chip[i].EnableInClassList("chip-mine", me != null && me.Team == i);
            }
            string cnt = m.Phase == MatchPhase.Countdown ? (m.Countdown <= 3f ? Mathf.CeilToInt(m.Countdown).ToString() : "") : m.Phase == MatchPhase.Playing && m.TimeLeft > GameConfig.Active.match.matchSeconds - 0.9f ? "SPLASH!" : m.Phase == MatchPhase.Playing && m.TimeLeft < 5f ? sec.ToString() : m.Phase == MatchPhase.Finished ? "TIME!" : "";
            if (cnt != _lastCount) { _lastCount = cnt; _count.text = cnt; _countAge = 0f; }
            _countAge += dt; { float k = Mathf.Clamp01(_countAge / 0.25f); _count.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.7f, 1f, k * (2f - k))); _count.style.opacity = m.Phase == MatchPhase.Playing && m.TimeLeft < 5f ? 0.45f : Mathf.Clamp01(1.6f - _countAge * 1.2f) + (m.Phase == MatchPhase.Finished ? 1f : 0f); }
            _announceAge += dt; _announce.style.opacity = Mathf.Clamp01(2.2f - _announceAge); _announce.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(_announceAge * 6f)));
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i]; p.age += dt; float k = Mathf.Clamp01(p.age / 0.22f), s = 1f + 2.7f * Mathf.Pow(k - 1f, 3f) + 1.7f * Mathf.Pow(k - 1f, 2f);
                p.l.style.scale = new Scale(Vector3.one * Mathf.Max(0.01f, s)); p.l.style.opacity = Mathf.Clamp01((1.5f - p.age) * 3f);
                if (p.age > 1.5f) { p.l.RemoveFromHierarchy(); _live.RemoveAt(i); }
            }
            Tags(m, me);
            if (me == null) return;

            Color team = Palette.Team[me.Team]; var eq = me.Equipment; var b = eq as BomberEquipment;
            _soak.Set(me.SoakShare, me.LastAttacker != null ? Palette.Team[me.LastAttacker.Team] : Palette.Sky, dt, me.SoakShare > 0.7f && me.InPlay);
            _water.Set(me.WaterShare, team, dt, me.WaterShare < 0.18f);
            int ci = (int)me.Class.id; _ability.Icon = new[] { "surge", "party", "barricade" }[ci]; _second.Icon = new[] { "burst", "charge", "blast" }[ci];
            bool ready = eq.AbilityCooldown <= 0f; _ability.SetRing(eq.AbilityActive > 0f ? eq.AbilityActive / Mathf.Max(0.1f, me.Class.ability.duration) : 1f - eq.AbilityCooldownShare, eq.AbilityActive > 0f ? Color.white : ready ? Palette.Sunny : team); _ability.Dim = !ready && eq.AbilityActive <= 0f;
            _ability.style.scale = new Scale(Vector3.one * (ready ? 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 5f) : 0.94f));
            float sc = b != null ? b.Charge : 1f - eq.SecondaryCooldownShare; _second.SetRing(sc, b != null ? Palette.Sunny : team); _second.Dim = b == null && sc < 1f;
            _balloons.style.display = b != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (b != null) for (int i = 0; i < 4; i++) { _slot[i].EnableInClassList("balloon-on", (int)b.Size == i); _slotIcon[i].Color = team; _slotIcon[i].Dim = !b.CanAfford((BalloonSize)i); }

            _cross.style.display = me.InPlay && me.State != Participant.LifeState.Down ? DisplayStyle.Flex : DisplayStyle.None;
            _cross.Hit = Mathf.Max(0f, _cross.Hit - dt * 3.2f); if (_cross.Hit <= 0f) _cross.Heavy = false;
            _cross.Charge = b != null && b.Charging ? Mathf.Max(0.01f, b.Charge) : 0f; _cross.Team = team; _cross.Reload = b != null ? b.ThrowCooldownShare : 0f;
            _cross.OnEnemy = _app.Camera.AimedAt != null && _app.Camera.AimedAt.Team != me.Team && _app.Camera.AimedAt.InPlay;
            { Vector3 v; var w = me.Class.primary; float sp = b != null ? Mathf.Lerp(b.Balloon.minLaunchSpeed, b.Balloon.maxLaunchSpeed, b.Charging ? b.Charge : b.Balloon.quickThrowCharge) : w.speed; _cross.InRange = Ballistics.Solve(me.Chest, me.AimPoint, sp, b != null ? b.Balloon.gravityScale : w.gravityScale, out v); }
            for (int i = 0; i < 4; i++) _cross.FromLife[i] = Mathf.Max(0f, _cross.FromLife[i] - dt * 1.4f);
            _cross.MarkDirtyRepaint();

            Prompt(me, m);
            bool gone = me.State == Participant.LifeState.Out || me.State == Participant.LifeState.Soaked;
            _respawn.text = !gone || m.Phase == MatchPhase.Finished ? "" : "SOAKED!  Back in " + Mathf.Max(1, Mathf.CeilToInt(me.RespawnTimer));
        }

        void Prompt(Participant me, MatchManager m)
        {
            string key = null, text = null; var sp = World.Arena.Sprinkler;
            if (m.AllowInput && me.CanAct)
            {
                if (sp.CanUse(me)) { key = "E"; float h = sp.HoldShare(me); text = h > 0f ? "Turning... " + Mathf.RoundToInt(h * 100f) + "%" : sp.Running ? "Hold to steal the sprinkler" : "Hold to start the sprinkler"; }
                else if (me.Refilling) { key = "+"; text = "Refilling"; foreach (var s in World.Arena.Stations) if (s.Contested && (s.transform.position - me.Position).sqrMagnitude < s.Range * s.Range) text = "Contested tap, slow refill"; }
                else if (me.WaterShare < 0.15f) { key = "!"; text = "Low on water: find a tap, the pool or your base"; }
                else if (_app.Camera.AimedAt == null && sp.Cooldown > 0f && (sp.transform.position - me.Position).sqrMagnitude < 7f) { key = "..."; text = "Sprinkler ready in " + Mathf.CeilToInt(sp.Cooldown); }
            }
            _prompt.style.display = key != null ? DisplayStyle.Flex : DisplayStyle.None; if (key == null) return;
            _promptKey.text = key; _promptText.text = text;
        }

        void Tags(MatchManager m, Participant me)
        {
            int n = 0; var cam = _app.Camera.Cam; float w = _tags.contentRect.width, h = _tags.contentRect.height;
            if (me != null && w > 1f)
                foreach (var p in m.Participants)
                {
                    if (p == me || !p.InPlay) continue;
                    bool ally = p.Team == me.Team; float d = Vector3.Distance(p.Position, cam.transform.position);
                    if (!ally && !(_app.Camera.AimedAt == p || (d < 13f && p.LastAttacker == me)) ) continue;
                    if (!ally && !World.Clear(cam.transform.position, p.Chest)) continue;
                    Vector3 v = cam.WorldToViewportPoint(p.Head + Vector3.up * 0.55f); if (v.z < 0.5f || v.x < -0.05f || v.x > 1.05f || v.y < 0f || v.y > 1f) continue;
                    if (n == _tagPool.Count)
                    {
                        var t = new Tag { e = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "tag"), name = GameUi.Text("", "tag-name"), icon = new VectorIcon("drop", 22, Color.white), fill = new VisualElement() };
                        var bar = GameUi.El(new VisualElement(), "tag-bar"); t.fill.style.height = Length.Percent(100f); bar.Add(t.fill); t.e.Add(t.name); t.e.Add(t.icon); t.e.Add(bar); _tags.Add(t.e); _tagPool.Add(t);
                    }
                    var g = _tagPool[n++]; g.e.style.display = DisplayStyle.Flex; g.e.style.left = v.x * w; g.e.style.top = (1f - v.y) * h; g.name.text = d < 16f ? p.DisplayName : ""; g.icon.Icon = Teams.Symbols[p.Team]; g.icon.Color = Color.Lerp(Palette.Team[p.Team], Color.white, 0.2f);
                    g.fill.style.width = Length.Percent(p.SoakShare * 100f); g.fill.style.backgroundColor = Palette.Danger; g.fill.parent.style.visibility = p.SoakShare > 0.02f ? Visibility.Visible : Visibility.Hidden; g.e.style.opacity = ally ? 0.9f : 1f;
                }
            for (; n < _tagPool.Count; n++) _tagPool[n].e.style.display = DisplayStyle.None;
        }
    }
}
