using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashClash
{
    /// <summary>In-match HUD. Everything readable in peripheral vision: standings on top, soak left, water right, equipment centre.</summary>
    public sealed class HudView
    {
        public readonly VisualElement Root = new VisualElement { pickingMode = PickingMode.Ignore };
        readonly GameApp _app;
        readonly VisualElement[] _seg = new VisualElement[Teams.Max], _chip = new VisualElement[Teams.Max]; readonly Label[] _pct = new Label[Teams.Max];
        readonly float[] _shown = new float[Teams.Max]; readonly VisualElement _bar;
        readonly VisualElement _gunSlot, _classSlot, _feed, _board, _zoneTag; readonly VectorIcon _gunIcon, _classIcon, _zoneIcon; readonly Label _gunAmmo, _gunKey, _mode, _zoneText; readonly LensDrops _lens;
        MatchSetup _boundSetup; float _boardAge; bool _boardOn;
        sealed class Feed { public VisualElement e; public float age; } readonly List<Feed> _feeds = new List<Feed>();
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
            _lens = new LensDrops(); Root.Add(_lens); _tags = Full(); _cross = new Crosshair(); Root.Add(_cross);
            var top = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "hud-top"); Root.Add(top);
            _timer = GameUi.Text("4:00", "display", "timer"); top.Add(_timer);
            _mode = GameUi.Text("", "mode-line"); top.Add(_mode);
            var bar = _bar = GameUi.El(new VisualElement(), "share-bar"); top.Add(bar);
            var chips = GameUi.El(new VisualElement(), "share-chips"); top.Add(chips);
            for (int i = 0; i < Teams.Max; i++)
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
            _classSlot = GameUi.El(new VisualElement(), "balloon-slot"); _classIcon = new VectorIcon("sprayer", 62, Color.white); _classSlot.Add(_classIcon); _classSlot.Add(GameUi.Text("1", "display", "balloon-key")); _balloons.Add(_classSlot);
            _gunSlot = GameUi.El(new VisualElement(), "balloon-slot", "gun-slot"); _gunIcon = new VectorIcon("gun0", 74, Color.white); _gunSlot.Add(_gunIcon); _gunKey = GameUi.Text("5", "display", "balloon-key"); _gunSlot.Add(_gunKey); _gunAmmo = GameUi.Text("", "display", "gun-ammo"); _gunSlot.Add(_gunAmmo); _balloons.Add(_gunSlot);
            _zoneTag = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "zone-tag"); _zoneIcon = new VectorIcon("crown", 46, Color.white).Badge(Palette.Ink.Alpha(0.75f)); _zoneTag.Add(_zoneIcon); _zoneText = GameUi.Text("", "display", "zone-text"); _zoneTag.Add(_zoneText); Root.Add(_zoneTag);
            _feed = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "feed"); Root.Add(_feed);
            _prompt = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "prompt"); Root.Add(_prompt);
            var pill = GameUi.El(new VisualElement(), "prompt-pill"); _prompt.Add(pill); _promptKey = GameUi.Text("E", "key"); pill.Add(_promptKey); _promptText = GameUi.Text("", "prompt-text"); pill.Add(_promptText);
            _pops = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "pops"); Root.Add(_pops);
            var ann = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "announce"); Root.Add(ann); _announce = GameUi.Text("", "display", "pop"); _announce.style.fontSize = 64; ann.Add(_announce);
            var mid = Full(); GameUi.El(mid, "center"); _count = GameUi.Text("", "display", "big-count"); mid.Add(_count);
            var res = Full(); GameUi.El(res, "center"); _respawn = GameUi.Text("", "display", "pop"); _respawn.style.fontSize = 60; _respawn.style.marginTop = -160; res.Add(_respawn);
            _board = Full(); GameUi.El(_board, "center"); _board.style.display = DisplayStyle.None;
        }

        VisualElement Full() { var e = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "fill"); Root.Add(e); return e; }
        static void Key(VisualElement on, string k) { var l = GameUi.Text(k, "key"); l.style.position = Position.Absolute; l.style.bottom = -9; l.style.alignSelf = Align.Center; l.style.fontSize = 15; l.style.paddingTop = l.style.paddingBottom = 2; on.style.alignItems = Align.Center; on.Add(l); }

        public void Bind()
        {
            GameEvents.Impact += OnImpact; GameEvents.Soaked += OnSoaked; GameEvents.Hit += OnHit; GameEvents.Announce += OnAnnounce;
        }
        public void Unbind()
        {
            GameEvents.Impact -= OnImpact; GameEvents.Soaked -= OnSoaked; GameEvents.Hit -= OnHit; GameEvents.Announce -= OnAnnounce;
        }

        Participant Me { get { return World.Match != null ? World.Match.Human : null; } }

        void OnImpact(Participant by, Participant victim, ImpactResult r, bool direct)
        {
            var me = Me; if (me == null) return;
            if (by == me)
            {
                bool head = direct && r.input.region == HitRegion.Head;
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

        /// <summary>Markers and sounds for registered hits only; near misses stay silent.</summary>
        void OnHit(HitReport h)
        {
            var me = Me; if (me == null || h.attacker == null) return;
            if (h.attacker == me && h.victim != me)
            {
                _cross.Mark(h.tier, h.heat, h.knockout, h.knockout ? 1f : h.victim.SoakShare); _hitAt[h.victim] = Time.time;
                if (h.tier == HitTier.Power) AudioManager.PlayUi(Sfx.MarkPower, 0.85f);
                else if (h.tier == HitTier.Direct) AudioManager.PlayUi(Sfx.MarkDirect, 0.75f);
                else if (h.tier == HitTier.Indirect) AudioManager.PlayUi(Sfx.MarkSplash, 0.65f);
                // Stream ticks climb while the jet stays on target.
                else AudioManager.PlayUi(Sfx.MarkStream, 0.5f + 0.15f * h.heat, 1f + 0.4f * h.heat);
                if (h.tier == HitTier.Power && h.kind == HitKind.Balloon && h.size == BalloonSize.XXL) _app.Camera.Punch(0.35f);
            }
            else if (h.victim == me && h.attacker != me)
            {
                Vector3 d = h.attacker.Position - me.Position; float a = Mathf.DeltaAngle(_app.Camera.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); int slot = h.attacker.Id & 3;
                _cross.From[slot] = a; _cross.FromLife[slot] = 1f; _cross.FromColor[slot] = Palette.Team[h.attacker.Team];
                _lens.Add(h.tier == HitTier.Power ? 11 : h.tier == HitTier.Direct ? 6 : h.tier == HitTier.Indirect ? 3 : Random.value < 0.25f ? 1 : 0, h.tier >= HitTier.Direct ? 34f : 18f);
            }
        }

        void OnSoaked(Participant by, Participant victim)
        {
            var me = Me; if (me == null) return;
            if (by == me) AddPop("SOAKED " + victim.DisplayName.ToUpperInvariant() + (me.Stats.streak > 1 ? "  x" + me.Stats.streak : ""), Palette.TeamLight[victim.Team], 44);
            if (by == null) return;
            if (_feeds.Count > 4) { _feeds[0].e.RemoveFromHierarchy(); _feeds.RemoveAt(0); }
            var row = GameUi.El(new VisualElement(), "feed-row"); if (by == me || victim == me) row.AddToClassList("feed-mine");
            row.Add(new VectorIcon(Teams.Symbols[by.Team], 20, Color.Lerp(Palette.Team[by.Team], Color.white, 0.25f))); row.Add(GameUi.Text(by.DisplayName, "feed-name")); row.Add(new VectorIcon("drop", 18, Color.white)); row.Add(GameUi.Text(victim.DisplayName, "feed-name")); row.Add(new VectorIcon(Teams.Symbols[victim.Team], 20, Color.Lerp(Palette.Team[victim.Team], Color.white, 0.25f)));
            _feed.Add(row); _feeds.Add(new Feed { e = row });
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
            Standings(m, me, lab, dt);
            string cnt = m.Phase == MatchPhase.Countdown ? (m.Countdown <= 3f ? Mathf.CeilToInt(m.Countdown).ToString() : "") : m.Phase == MatchPhase.Playing && m.TimeLeft > m.Length - 0.9f ? "SPLASH!" : m.Phase == MatchPhase.Playing && m.TimeLeft < 5f ? sec.ToString() : m.Phase == MatchPhase.Finished ? "TIME!" : "";
            if (cnt != _lastCount) { _lastCount = cnt; _count.text = cnt; _countAge = 0f; }
            _countAge += dt; { float k = Mathf.Clamp01(_countAge / 0.25f); _count.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.7f, 1f, k * (2f - k))); _count.style.opacity = m.Phase == MatchPhase.Playing && m.TimeLeft < 5f ? 0.45f : Mathf.Clamp01(1.6f - _countAge * 1.2f) + (m.Phase == MatchPhase.Finished ? 1f : 0f); }
            _announceAge += dt; _announce.style.opacity = Mathf.Clamp01(2.2f - _announceAge); _announce.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(_announceAge * 6f)));
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i]; p.age += dt; float k = Mathf.Clamp01(p.age / 0.22f), s = 1f + 2.7f * Mathf.Pow(k - 1f, 3f) + 1.7f * Mathf.Pow(k - 1f, 2f);
                p.l.style.scale = new Scale(Vector3.one * Mathf.Max(0.01f, s)); p.l.style.opacity = Mathf.Clamp01((1.5f - p.age) * 3f);
                if (p.age > 1.5f) { p.l.RemoveFromHierarchy(); _live.RemoveAt(i); }
            }
            for (int i = _feeds.Count - 1; i >= 0; i--) { var f = _feeds[i]; f.age += dt; f.e.style.opacity = Mathf.Clamp01((5f - f.age) * 2f); if (f.age > 5f) { f.e.RemoveFromHierarchy(); _feeds.RemoveAt(i); } }
            Tags(m, me); ZoneTag(me); Board(m, me, dt); _lens.Step(dt);
            if (me == null) return;

            Color team = Palette.Team[me.Team]; var eq = me.Equipment; var b = eq as BomberEquipment;
            _soak.Set(me.SoakShare, me.LastAttacker != null ? Palette.Team[me.LastAttacker.Team] : Palette.Sky, dt, me.SoakShare > 0.7f && me.InPlay);
            _water.Set(me.WaterShare, team, dt, me.WaterShare < 0.18f);
            int ci = (int)me.Class.id; _ability.Icon = new[] { "surge", "party", "barricade" }[ci]; _second.Icon = new[] { "burst", "charge", "blast" }[ci];
            bool ready = eq.AbilityCooldown <= 0f; _ability.SetRing(eq.AbilityActive > 0f ? eq.AbilityActive / Mathf.Max(0.1f, me.Class.ability.duration) : 1f - eq.AbilityCooldownShare, eq.AbilityActive > 0f ? Color.white : ready ? Palette.Sunny : team); _ability.Dim = !ready && eq.AbilityActive <= 0f;
            _ability.style.scale = new Scale(Vector3.one * (ready ? 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 5f) : 0.94f));
            float sc = b != null ? b.Charge : 1f - eq.SecondaryCooldownShare; _second.SetRing(sc, b != null ? Palette.Sunny : team); _second.Dim = b == null && sc < 1f;
            for (int i = 0; i < 4; i++) _slot[i].style.display = b != null ? DisplayStyle.Flex : DisplayStyle.None;
            _classSlot.style.display = b == null ? DisplayStyle.Flex : DisplayStyle.None; _classIcon.Icon = ci == 0 ? "sprayer" : "cannon"; _classIcon.Color = team; _classSlot.EnableInClassList("balloon-on", !eq.GunOut);
            _gunSlot.EnableInClassList("balloon-on", eq.GunOut); _gunIcon.Icon = eq.Gun.icon; _gunIcon.Color = team; _gunIcon.Dim = eq.Ammo < 1f; _gunKey.text = b != null ? "5" : "2"; _gunAmmo.text = eq.Reloading ? "..." : Mathf.FloorToInt(eq.Ammo).ToString(); _gunAmmo.style.color = !eq.Reloading && eq.AmmoShare < 0.25f ? Palette.Danger : eq.GunOut ? Palette.Ink : Color.white;
            _second.style.display = b != null && eq.GunOut ? DisplayStyle.None : DisplayStyle.Flex;
            if (b != null) for (int i = 0; i < 4; i++) { _slot[i].EnableInClassList("balloon-on", !eq.GunOut && (int)b.Size == i); _slotIcon[i].Color = team; _slotIcon[i].Dim = !b.CanAfford((BalloonSize)i); }

            _cross.style.display = me.InPlay && me.State != Participant.LifeState.Down ? DisplayStyle.Flex : DisplayStyle.None;
            _cross.Step(dt); bool gunOut = eq.GunOut;
            _cross.Charge = gunOut ? eq.Pressure : b != null && b.Charging ? Mathf.Max(0.01f, b.Charge) : 0f; _cross.Team = team; _cross.Reload = b != null && !gunOut ? b.ThrowCooldownShare : 0f;
            _cross.Ammo = gunOut ? eq.AmmoShare : -1f; _cross.GunReload = gunOut && eq.Reloading ? eq.ReloadShare : -1f; _cross.Spread = gunOut ? Mathf.Min(24f, eq.Gun.shot.spread * 1.1f) : 0f;
            _cross.OnEnemy = _app.Camera.AimedAt != null && _app.Camera.AimedAt.Team != me.Team && _app.Camera.AimedAt.InPlay;
            { Vector3 v; var w = gunOut ? eq.Gun.shot : me.Class.primary; if (gunOut) b = null; float sp = b != null ? Mathf.Lerp(b.Balloon.minLaunchSpeed, b.Balloon.maxLaunchSpeed, b.Charging ? b.Charge : b.Balloon.quickThrowCharge) : w.speed; _cross.InRange = Ballistics.Solve(me.Chest, me.AimPoint, sp, b != null ? b.Balloon.gravityScale : w.gravityScale, out v); }
            { var pc = _app.Camera; Vector3 v = pc.Blocked ? pc.Cam.WorldToViewportPoint(pc.BlockedPoint) : Vector3.zero; _cross.IsBlocked = pc.Blocked && v.z > 0.2f; _cross.Blocked = new Vector2(v.x * _tags.contentRect.width, (1f - v.y) * _tags.contentRect.height); }
            for (int i = 0; i < 4; i++) _cross.FromLife[i] = Mathf.Max(0f, _cross.FromLife[i] - dt * 1.4f);
            _cross.MarkDirtyRepaint();

            Prompt(me, m);
            bool gone = me.State == Participant.LifeState.Out || me.State == Participant.LifeState.Soaked;
            _respawn.text = !gone || m.Phase == MatchPhase.Finished ? "" : "SOAKED!  Back in " + Mathf.Max(1, Mathf.CeilToInt(me.RespawnTimer));
        }

        /// <summary>Ground shares in Splash Battle, points elsewhere. The bar only makes sense for ground.</summary>
        void Standings(MatchManager m, Participant me, bool lab, float dt)
        {
            int sides = m.Sides; bool ground = m.ByGround || lab;
            if (_boundSetup != m.Setup)
            {
                _boundSetup = m.Setup; _bar.style.display = ground ? DisplayStyle.Flex : DisplayStyle.None; _mode.text = lab ? "" : m.Setup.ModeName;
                for (int i = 0; i < Teams.Max; i++) { _seg[i].style.display = _chip[i].style.display = i < sides ? DisplayStyle.Flex : DisplayStyle.None; _shown[i] = 0f; }
                foreach (var f in _feeds) f.e.RemoveFromHierarchy(); _feeds.Clear(); _hitAt.Clear();
            }
            float top = 0f; for (int i = 0; i < sides; i++) top = Mathf.Max(top, m.Standing(i));
            for (int i = 0; i < sides; i++)
            {
                float s = m.Standing(i); _shown[i] = ground ? Mathf.Lerp(_shown[i], s, 1f - Mathf.Exp(-6f * dt)) : s;
                if (ground) _seg[i].style.width = Length.Percent(s * 100f);
                _pct[i].text = lab ? (_shown[i] * 100f).ToString("0") + "%" : m.Show(_shown[i]);
                _chip[i].EnableInClassList("chip-lead", s >= top && s > 0.01f); _chip[i].EnableInClassList("chip-mine", me != null && me.Team == i);
            }
        }

        /// <summary>Points at the ring from anywhere and says who holds it.</summary>
        void ZoneTag(Participant me)
        {
            var z = World.Zone; bool on = z != null && me != null; _zoneTag.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (!on) return;
            var cam = _app.Camera.Cam; float w = _tags.contentRect.width, h = _tags.contentRect.height; if (w < 2f) return;
            Vector3 v = cam.WorldToViewportPoint(z.Center + Vector3.up * 3.4f); if (v.z < 0f) { v.x = 1f - v.x; v.y = 0f; }
            bool inside = z.Inside(me); _zoneTag.style.left = (inside ? 0.5f : Mathf.Clamp(v.x, 0.06f, 0.94f)) * w; _zoneTag.style.top = (inside ? 0.23f : 1f - Mathf.Clamp(v.y, 0.3f, 0.78f)) * h;
            _zoneIcon.Color = z.Contested ? Color.white : z.Holder >= 0 ? Color.Lerp(Palette.Team[z.Holder], Color.white, 0.15f) : Palette.Sunny; _zoneIcon.SetRing(z.TimeLeft / SplashZone.Stay, z.TimeLeft < SplashZone.Notice ? Palette.Danger : Palette.Sunny);
            _zoneText.text = z.TimeLeft < SplashZone.Notice ? "Moves in " + Mathf.CeilToInt(z.TimeLeft) : z.Contested ? "Contested!" : inside ? (z.Holder == me.Team ? "Scoring!" : "Hold it") : Mathf.RoundToInt(Vector3.Distance(z.Center, me.Position)) + " m";
        }

        /// <summary>Full scoreboard while Tab is held.</summary>
        void Board(MatchManager m, Participant me, float dt)
        {
            var k = UnityEngine.InputSystem.Keyboard.current; bool on = k != null && k.tabKey.isPressed && me != null && m.Phase != MatchPhase.Finished && m.Phase != MatchPhase.Sandbox;
            _boardAge -= dt; if (on == _boardOn && (!on || _boardAge > 0f)) return;
            _boardOn = on; _boardAge = 0.5f; _board.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; _board.Clear();
            if (on) { var p = GameUi.El(new VisualElement(), "panel"); p.style.paddingTop = 20; p.style.paddingBottom = 22; p.Add(GameUi.Scoreboard(m)); _board.Add(p); }
        }

        void Prompt(Participant me, MatchManager m)
        {
            string key = null, text = null; var sp = World.Arena.Sprinkler; var eq = me.Equipment;
            if (m.AllowInput && me.CanAct)
            {
                if (sp != null && sp.CanUse(me)) { key = "E"; float h = sp.HoldShare(me); text = h > 0f ? "Turning... " + Mathf.RoundToInt(h * 100f) + "%" : sp.Running ? "Hold to steal the sprinkler" : "Hold to start the sprinkler"; }
                else if (me.Refilling) { key = "+"; text = "Refilling"; foreach (var s in World.Arena.Stations) if (s.Contested && (s.transform.position - me.Position).sqrMagnitude < s.Range * s.Range) text = "Contested tap, slow refill"; }
                else if (eq.GunOut && eq.Ammo < 1f && me.Water < eq.Gun.shot.waterCost) { key = "!"; text = "Empty: find a tap" + (World.Arena.PoolRadius > 0f ? " or the pool" : ""); }
                else if (me.WaterShare < 0.15f) { key = "!"; text = "Low on water: find a tap" + (World.Arena.PoolRadius > 0f ? ", the pool" : "") + (m.Setup.Solo ? "" : " or your base"); }
                else if (eq.GunOut && !eq.Reloading && eq.AmmoShare < 0.25f) { key = "R"; text = "Reload"; }
                else if (sp != null && _app.Camera.AimedAt == null && sp.Cooldown > 0f && (sp.transform.position - me.Position).sqrMagnitude < 7f) { key = "..."; text = "Sprinkler ready in " + Mathf.CeilToInt(sp.Cooldown); }
            }
            _prompt.style.display = key != null ? DisplayStyle.Flex : DisplayStyle.None; if (key == null) return;
            _promptKey.text = key; _promptText.text = text;
        }

        readonly Dictionary<Participant, float> _hitAt = new Dictionary<Participant, float>();
        float SinceHit(Participant p) { float t; return _hitAt.TryGetValue(p, out t) ? Time.time - t : 99f; }

        void Tags(MatchManager m, Participant me)
        {
            int n = 0; var cam = _app.Camera.Cam; float w = _tags.contentRect.width, h = _tags.contentRect.height;
            if (me != null && w > 1f)
                foreach (var p in m.Participants)
                {
                    if (p == me || !p.InPlay) continue;
                    bool ally = p.Team == me.Team; float d = Vector3.Distance(p.Position, cam.transform.position);
                    float since = ally ? 99f : SinceHit(p);
                    if (!ally && !(_app.Camera.AimedAt == p || since < 2.5f || (d < 13f && p.LastAttacker == me)) ) continue;
                    if (!ally && !World.Clear(cam.transform.position, p.Chest)) continue;
                    Vector3 v = cam.WorldToViewportPoint(p.Head + Vector3.up * 0.55f); if (v.z < 0.5f || v.x < -0.05f || v.x > 1.05f || v.y < 0f || v.y > 1f) continue;
                    if (n == _tagPool.Count)
                    {
                        var t = new Tag { e = GameUi.El(new VisualElement { pickingMode = PickingMode.Ignore }, "tag"), name = GameUi.Text("", "tag-name"), icon = new VectorIcon("drop", 22, Color.white), fill = new VisualElement() };
                        var bar = GameUi.El(new VisualElement(), "tag-bar"); t.fill.style.height = Length.Percent(100f); bar.Add(t.fill); t.e.Add(t.name); t.e.Add(t.icon); t.e.Add(bar); _tags.Add(t.e); _tagPool.Add(t);
                    }
                    var g = _tagPool[n++]; g.e.style.display = DisplayStyle.Flex; g.e.style.left = v.x * w; g.e.style.top = (1f - v.y) * h; g.name.text = d < 16f ? p.DisplayName : ""; g.icon.Icon = Teams.Symbols[p.Team]; g.icon.Color = Color.Lerp(Palette.Team[p.Team], Color.white, 0.2f);
                    g.fill.style.width = Length.Percent(p.SoakShare * 100f); g.fill.style.backgroundColor = Palette.Danger; g.fill.parent.style.visibility = p.SoakShare > 0.02f ? Visibility.Visible : Visibility.Hidden; g.e.style.opacity = ally ? 0.9f : 1f;
                    // The bar jumps with every hit of mine.
                    float bump = Mathf.Clamp01(1f - since * 5f); g.fill.parent.style.scale = new Scale(new Vector3(1f + 0.25f * bump, 1f + 0.9f * bump, 1f)); if (bump > 0f) g.fill.style.backgroundColor = Color.Lerp(Palette.Danger, Color.white, bump * 0.7f);
                }
            for (; n < _tagPool.Count; n++) _tagPool[n].e.style.display = DisplayStyle.None;
        }
    }
}
