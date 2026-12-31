using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SplashClash
{
    /// <summary>
    /// Bot for every mode. A slow decision tick picks a goal by utility, a fast tick steers and aims. Each bot has a character of its own. It acts only through
    /// <see cref="ParticipantCommand"/>, so it has exactly the player's equipment; difficulty changes aim, reactions and choices.
    /// </summary>
    public sealed class BotBrain : ICommandSource
    {
        public enum Goal { Paint, Fight, Refill, Sprinkler, TakeCover, Hunt, Zone }

        readonly Participant P;
        AiDifficulty _d;
        public Goal Current { get; private set; }
        public Vector3 Destination { get; private set; }
        public Participant Enemy { get; private set; }
        public string Note { get; private set; } = "";
        public int StuckCount { get; private set; }

        readonly NavMeshPath _path = new NavMeshPath();
        Vector3[] _corners = new Vector3[0];
        int _corner;
        float _decide, _repath, _perceive, _seen, _strafeFlip, _strafe = 1f, _stuckTimer, _unstick, _sweep, _fireHold, _goalAge;
        Vector3 _stuckFrom, _aimDir = Vector3.forward, _unstickDir;
        float _aimDist = 8f, _noise;
        Participant _candidate;
        Arena.Tile _tile; bool _hasTile;
        // Bomber plan.
        float _charge = -1f, _holdFor; bool _headshot; Vector3 _throwAt; float _throwPause; int _size = 1;

        // Character: how bold, how steady, how careful, which way it likes to go round, how fond of its water gun.
        readonly float _bold, _shaky, _careful, _side, _gunLove;
        float _settle, _swapHold, _flank, _flankIn = 3f, _dodgeCheck, _dodge, _burst, _rest, _wander, _wantPressure = 0.9f; Vector3 _flankTo, _dodgeDir, _zoneSpot; bool _dodgeJump; Participant _prey;
        public string Character { get { return "bold " + _bold.ToString("0.0") + " shaky " + _shaky.ToString("0.0") + " careful " + _careful.ToString("0.0"); } }
        bool Ground { get { return World.Match.ByGround; } }

        public BotBrain(Participant p, AiDifficulty d) { P = p; _d = d;
            _bold = Random.Range(0.7f, 1.4f); _shaky = Random.Range(0.75f, 1.35f); _careful = Mathf.Clamp(Random.Range(0.8f, 1.3f) / Mathf.Sqrt(_bold), 0.7f, 1.35f); _side = Random.value < 0.5f ? -1f : 1f; _gunLove = Random.Range(-0.15f, 0.25f);
            _noise = Random.value * 100f; _decide = Random.value * 0.3f; _strafeFlip = Random.value; }
        public void SetDifficulty(AiDifficulty d) { _d = d; }

        bool Bomber { get { return P.Class.id == ClassId.Bomber; } }
        bool Defender { get { return P.Class.id == ClassId.Defender; } }

        public void Fill(Participant self, ref ParticipantCommand cmd, float dt)
        {
            cmd.aimPoint = P.AimPoint;
            if (World.FreezeAi) return;
            if (!P.CanAct) { _corners = new Vector3[0]; _charge = -1f; _decide = 0.1f; _stuckTimer = 0f; _stuckFrom = P.transform.position; return; }
            if (World.Match != null && !World.Match.AllowInput) return;
            _goalAge += dt;
            Perceive(dt);
            _decide -= dt;
            if (_decide <= 0f) { _decide = _d.decisionInterval * Random.Range(0.8f, 1.3f); Decide(); }
            Move(ref cmd, dt);
            Act(ref cmd, dt);
            Unstick(ref cmd, dt);
            Dodge(ref cmd, dt);
        }

        // ---------------------------------------------------------------- senses

        void Perceive(float dt)
        {
            if (Enemy != null) { if (!Enemy.CanBeHit || (Enemy.Position - P.transform.position).magnitude > _d.sightRange * 1.3f) { Enemy = null; _seen = 0f; } }
            if (_candidate != null) _seen += dt;
            if (_candidate != null && _seen >= _d.reactionTime * Mathf.Lerp(1f, _shaky, 0.5f)) { if (Enemy != _candidate) _settle = 1f; Enemy = _candidate; }
            _perceive -= dt;
            if (_perceive > 0f) return;
            _perceive = 0.18f;
            Participant best = null; float bs = float.MaxValue;
            foreach (var e in World.Match.Participants)
            {
                if (e.Team == P.Team || !e.CanBeHit) continue;
                Vector3 d = e.Position - P.transform.position; float dist = d.magnitude;
                if (dist > _d.sightRange) continue;
                bool behind = Vector3.Dot(d, P.transform.forward) < 0f && dist > 6f && e != P.LastAttacker;
                if (behind || !World.Sees(P, e)) continue;
                float s = dist - e.SoakShare * 6f - (e == P.LastAttacker ? 3f : 0f) - (e == Enemy ? 2f : 0f);
                foreach (var a in World.Match.Participants) if (a.Team == P.Team && a != P && a.LastAttacker == e && a.SoakShare > 0.2f && a.Pressure > 1f) s -= Defender ? 4f : 1.5f;
                if (World.Zone != null && World.Zone.Inside(e)) s -= 3f;
                if (s < bs) { bs = s; best = e; }
            }
            if (best != _candidate) { _candidate = best; _seen = best == Enemy ? 9f : 0f; }
            if (best == null && Enemy != null && !World.Clear(P.Head, Enemy.Chest)) { if (Random.value < 0.25f) Enemy = null; }
        }

        float FightRange { get { return P.Equipment.GunOut ? P.Equipment.Gun.bestTo + 1.5f : OwnRange; } }
        float OwnRange { get { return Bomber ? 14f : Defender ? 13f : 9.5f; } }

        // ---------------------------------------------------------------- goals

        void Decide()
        {
            var arena = World.Arena;
            float water = P.WaterShare;
            if (Current == Goal.Refill && water < 0.9f && _goalAge < 9f) return;
            if (water < (Bomber ? 0.14f : 0.1f)) { GoRefill(); return; }

            if (Current == Goal.TakeCover && _goalAge < 3.5f && P.SoakShare > 0.35f) return;
            bool nearlyDone = Enemy != null && Enemy.SoakShare > 0.75f && Enemy.SoakShare > P.SoakShare;
            if (Enemy != null && !nearlyDone && (P.SoakShare * _careful > 0.68f || (P.Pressure * _careful > 26f && P.SoakShare > 0.35f)) && Random.value < 0.75f && FindCover()) return;
            // Quiet moment: fill up before the tank is empty.
            if (Enemy == null && water < 0.32f && P.Pressure < 1f && Random.value < 0.35f) { GoRefill(); return; }

            var sp = arena.Sprinkler;
            if (Current == Goal.Sprinkler && _goalAge < 7f && sp != null && sp.Cooldown <= 0f && sp.Owner != P.Team) return;
            if (sp != null && Ground && sp.Cooldown <= 0f && sp.Owner != P.Team && Planar(sp.transform.position) < 15f && Random.value < 0.4f && !AllyHas(Goal.Sprinkler))
            {
                Set(Goal.Sprinkler, sp.transform.position + (P.transform.position - sp.transform.position).normalized * 1.6f, "sprinkler");
                return;
            }

            if (World.Zone != null && ZoneGoal()) return;

            if (Enemy != null)
            {
                float dist = Planar(Enemy.Position);
                bool threatened = P.LastAttacker == Enemy && P.SoakShare > 0.12f;
                float want = _d.aggression * _bold * (Ground ? 1f : 2f) * (Defender ? 1.35f : Bomber ? 1.1f : 0.75f) + (threatened ? 0.35f : 0f) + Enemy.SoakShare * 0.35f - Mathf.Max(0f, dist - FightRange) * 0.12f;
                if (Current == Goal.Fight ? want > 0.3f : Random.value < want) { Set(Goal.Fight, Enemy.Position, "fight " + Enemy.DisplayName); return; }
            }

            if (Hunting()) return;
            bool arrived = !_hasTile || Planar(_tile.position) < 1.6f || Gain(_tile) < 0.25f;
            if (Current == Goal.Paint && !arrived && _goalAge < 9f) return;
            PickTile();
        }

        /// <summary>King of the Splash: most stand in the ring, one per team prowls around it.</summary>
        bool ZoneGoal()
        {
            var z = World.Zone; bool inside = z.Inside(P);
            if (World.Match.Setup.perTeam > 2 && P.Id % World.Match.Setup.perTeam == 2 && (Enemy != null || z.Holder == P.Team) && Planar(z.Center) < 16f) return false;
            // The quick ones leave early for the next ring.
            bool ahead = z.TimeLeft < SplashZone.Notice * 0.8f && (P.Id & 1) == 0; Vector3 c = ahead ? z.Next : z.Center;
            if (Current != Goal.Zone || _wander <= 0f || (_zoneSpot - c).magnitude > z.Radius + 0.5f)
            {
                _wander = Random.Range(1.4f, 3.4f); Vector2 o = Random.insideUnitCircle * z.Radius * 0.72f; _zoneSpot = c + new Vector3(o.x, 0f, o.y);
            }
            Set(Goal.Zone, _zoneSpot, inside ? "hold ring" : "to the ring"); return true;
        }

        /// <summary>Goes after somebody: always in the fighting modes, in Splash Battle only when they are nearly soaked.</summary>
        bool Hunting()
        {
            Participant best = null; float bs = Ground ? 0.55f - 0.15f * (_bold - 1f) : float.MinValue;
            foreach (var e in World.Match.Participants)
            {
                if (e.Team == P.Team || !e.CanBeHit) continue;
                float d = Planar(e.Position), s;
                if (Ground) { if (d > 15f || P.SoakShare > 0.5f) continue; s = e.SoakShare * _bold - d * 0.025f; }
                else s = -d + e.SoakShare * 9f + (e == _prey ? 3f : 0f);
                foreach (var a in World.Match.Participants) if (a != P && a.Team == P.Team) { var b = a.Source as BotBrain; if (b != null && b.Current == Goal.Hunt && b._prey == e) s -= Ground ? 0.4f : 6f; }
                if (s > bs) { bs = s; best = e; }
            }
            if (best == null) return false;
            _prey = best;
            // Come from the side instead of straight down the lane.
            Vector3 to = P.transform.position - best.Position; to.y = 0f; float dist = to.magnitude; Vector3 at = best.Position;
            if (dist > 9f) at += Quaternion.Euler(0f, 62f * _side, 0f) * to / dist * Mathf.Min(8f, dist * 0.5f);
            Set(Goal.Hunt, at, "hunt " + best.DisplayName); return true;
        }

        void Set(Goal g, Vector3 to, string note)
        {
            if (g != Current || (to - Destination).sqrMagnitude > 1f) _repath = 0f;
            if (g != Current || g == Goal.Paint) _goalAge = 0f;
            Current = g; Destination = to; Note = note;
        }

        bool AllyHas(Goal g)
        {
            foreach (var a in World.Match.Participants) if (a != P && a.Team == P.Team && a.InPlay) { var b = a.Source as BotBrain; if (b != null && b.Current == g) return true; }
            return false;
        }

        void GoRefill()
        {
            Vector3 best; float bd = World.Arena.Home(P.Team, out best) ? Planar(best) + 3f : 99f;
            foreach (var s in World.Arena.Stations)
            {
                float d = Planar(s.transform.position) + (s.Contested ? 5f * _careful : 0f);
                foreach (var e in World.Match.Participants) if (e.Team != P.Team && e.CanBeHit && (e.Position - s.transform.position).sqrMagnitude < 25f) d += 5f * _careful;
                if (d < bd) { bd = d; best = s.transform.position + (P.transform.position - s.transform.position).normalized * 1.4f; }
            }
            if (World.Arena.PoolRadius > 0f && Planar(Vector3.zero) < 7f && bd > 11f) best = new Vector3(P.transform.position.x, 0f, P.transform.position.z).normalized * 3f;
            Set(Goal.Refill, best, "refill");
        }

        bool FindCover()
        {
            var spots = World.Arena.CoverSpots; if (spots.Count == 0) return false;
            float best = float.MaxValue; Vector3 at = Vector3.zero;
            for (int i = 0; i < 24; i++)
            {
                Vector3 t = spots[Random.Range(0, spots.Count)];
                float d = Planar(t);
                if (d > 13f || d < 1f || World.Clear(t + Vector3.up * 1.1f, Enemy.Chest, Layers.SightMask)) continue;
                float s = d - Vector3.Distance(t, Enemy.Position) * 0.3f;
                if (s < best) { best = s; at = t; }
            }
            if (best == float.MaxValue) return false;
            Set(Goal.TakeCover, at, "take cover");
            return true;
        }

        /// <summary>0..1+ value of a tile: enemy ground counts a little more than neutral.</summary>
        float Gain(in Arena.Tile t)
        {
            var g = World.Territory.Grid;
            float enemy = 0f;
            for (int o = 1; o <= g.Teams; o++) if (o != P.Team + 1) enemy += g.BlockCount(t.bx, t.bz, t.layer, o);
            return (enemy * 1.2f + g.BlockCount(t.bx, t.bz, t.layer, 0)) / (g.BlockSize * g.BlockSize);
        }

        void PickTile()
        {
            var tiles = World.Arena.Tiles;
            float best = float.MinValue; Arena.Tile pick = tiles[Random.Range(0, tiles.Count)];
            for (int i = 0; i < _d.paintCandidates; i++)
            {
                var t = tiles[Random.Range(0, tiles.Count)];
                float d = Planar(t.position);
                float s = Gain(t) * (Defender ? 1.6f : 2.2f) - d * 0.075f;
                if (d < 2.5f) s -= 0.6f;
                foreach (var a in World.Match.Participants)
                {
                    if (a == P || a.Team != P.Team || !a.InPlay) continue;
                    var b = a.Source as BotBrain;
                    Vector3 other = b != null && b.Current == Goal.Paint ? b.Destination : a.Position;
                    float ad = Vector3.Distance(other, t.position);
                    if (ad < 5f) s -= Defender ? 0.1f : 0.7f;
                    // Defenders like to stay one room away from a teammate they can protect.
                    if (Defender && ad > 4f && ad < 9f) s += 0.35f;
                }
                if (s > best) { best = s; pick = t; }
            }
            _tile = pick; _hasTile = true;
            Set(Goal.Paint, pick.position, "paint " + Gain(pick).ToString("0.0"));
        }

        // ---------------------------------------------------------------- movement

        float Planar(Vector3 p) { Vector3 d = p - P.transform.position; d.y = 0f; return d.magnitude; }

        void Repath(Vector3 to)
        {
            NavMeshHit a, b;
            if (!NavMesh.SamplePosition(P.transform.position, out a, 1.6f, NavMesh.AllAreas)) return;
            if (!NavMesh.SamplePosition(to, out b, 2.5f, NavMesh.AllAreas)) return;
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, _path) || _path.status == NavMeshPathStatus.PathInvalid) return;
            _corners = _path.corners; _corner = _corners.Length > 1 ? 1 : 0;
        }

        void Move(ref ParticipantCommand cmd, float dt)
        {
            Vector3 dest = Destination;
            Vector3 dir = Vector3.zero;
            bool strafing = false;
            if (Current == Goal.Fight && Enemy != null)
            {
                var gun = P.Equipment.Gun; float pref = P.Equipment.GunOut ? Mathf.Lerp(gun.bestFrom, gun.bestTo, 0.5f) : Bomber ? 9.5f : Defender ? 7f : 6f, dist = Planar(Enemy.Position);
                bool sight = World.Clear(P.Head, Enemy.Chest);
                // Now and then break off and come back from another angle.
                _flankIn -= dt; _flank -= dt;
                if (_flankIn <= 0f)
                {
                    _flankIn = Random.Range(3.5f, 8f) / _bold; if (Random.value < 0.3f) _strafe = -_strafe;
                    Vector3 away = P.transform.position - Enemy.Position; away.y = 0f; NavMeshHit spot;
                    if (NavMesh.SamplePosition(Enemy.Position + Quaternion.Euler(0f, Random.Range(60f, 115f) * _side, 0f) * away.normalized * pref, out spot, 2f, NavMesh.AllAreas)) { _flank = 2.2f; _flankTo = spot.position; _repath = 0f; } else _flank = 0f;
                    if (Random.value < 0.35f) _flankIn *= 0.5f;
                }
                if (_flank > 0f && Planar(_flankTo) > 1.2f) dest = _flankTo;
                else if (sight && dist < pref + 2.5f)
                {
                    _strafeFlip -= dt;
                    if (_strafeFlip <= 0f) { _strafeFlip = Random.Range(0.7f, 1.9f); _strafe = -_strafe; }
                    Vector3 to = Enemy.Position - P.transform.position; to.y = 0f; to.Normalize();
                    dir = Vector3.Cross(Vector3.up, to) * _strafe + to * Mathf.Clamp((dist - pref) * 0.4f, -1f, 1f);
                    dir = dir.normalized * 0.9f; strafing = true;
                    NavMeshHit edge;
                    if (NavMesh.Raycast(P.transform.position, P.transform.position + dir * 1.2f, out edge, NavMesh.AllAreas)) { _strafe = -_strafe; dir = Vector3.zero; }
                }
                else dest = Enemy.Position;
            }
            if (!strafing)
            {
                _repath -= dt;
                if (_repath <= 0f && P.Motor.Grounded) { _repath = Random.Range(0.7f, 1.1f); Repath(dest); }
                float stop = Current == Goal.Refill ? 0.5f : Current == Goal.Sprinkler ? 0.4f : 0.7f;
                while (_corner < _corners.Length)
                {
                    Vector3 c = _corners[_corner] - P.transform.position; float h = Mathf.Abs(c.y); c.y = 0f;
                    if (c.magnitude < (_corner == _corners.Length - 1 ? stop : 0.45f) && h < 1.4f) { _corner++; continue; }
                    dir = c.normalized; break;
                }
                // Finish a refill or a hold instead of jittering on the spot.
                _wander -= dt;
                if (dir == Vector3.zero && Current == Goal.Zone && _wander > 0.6f) _wander = 0.6f;
                if (dir == Vector3.zero && (Current == Goal.Paint || Current == Goal.Hunt)) _decide = Mathf.Min(_decide, 0.05f);
                if (dir == Vector3.zero && Current == Goal.Refill && !P.Refilling && P.WaterShare < 0.8f && _goalAge > 2f) _decide = 0f;
            }
            // Side-step teammates and loose crowding.
            foreach (var a in World.Match.Participants)
            {
                if (a == P || !a.InPlay) continue;
                Vector3 d = P.transform.position - a.Position; d.y = 0f; float m = d.magnitude;
                if (m < 1.1f && m > 0.01f) dir += d / m * (1.1f - m) * 0.9f;
            }
            cmd.move = Vector3.ClampMagnitude(dir, 1f);
            float remaining = Planar(dest);
            cmd.sprint = !strafing && remaining > 7f && (Current != Goal.Paint || !Ground || P.WaterShare < 0.2f || Bomber);
            if (Current == Goal.Sprinkler && World.Arena.Sprinkler != null && World.Arena.Sprinkler.CanUse(P)) { cmd.interact = true; if (remaining < 1f) cmd.move = Vector3.zero; }
            cmd.interact |= Current == Goal.Refill;
        }

        void Unstick(ref ParticipantCommand cmd, float dt)
        {
            if (_unstick > 0f) { _unstick -= dt; cmd.move = _unstickDir; return; }
            if (cmd.move.sqrMagnitude < 0.2f || P.Staggered) { _stuckTimer = 0f; _stuckFrom = P.transform.position; return; }
            _stuckTimer += dt;
            if (_stuckTimer < 1.1f) return;
            float moved = Vector3.Distance(P.transform.position, _stuckFrom);
            _stuckTimer = 0f; _stuckFrom = P.transform.position;
            if (moved > 0.55f) { StuckCount = 0; return; }
            StuckCount++;
            cmd.jump = true;
            _unstick = 0.45f; _unstickDir = Quaternion.Euler(0f, Random.Range(80f, 200f) * (Random.value < 0.5f ? -1f : 1f), 0f) * cmd.move.normalized;
            _repath = 0f;
            if (StuckCount >= 2) { _hasTile = false; Current = Goal.Paint; _decide = 0f; }
        }

        /// <summary>Gets out from under a balloon, if it was noticed in time.</summary>
        void Dodge(ref ParticipantCommand cmd, float dt)
        {
            _dodge -= dt; _dodgeCheck -= dt;
            if (_dodge > 0f) { cmd.move = _dodgeDir; cmd.sprint = true; if (_dodgeJump) { cmd.jump = true; _dodgeJump = false; } return; }
            if (_dodgeCheck > 0f) return;
            _dodgeCheck = 0.12f; Vector3 away; float time;
            if (!World.Balloons.Threat(P, out away, out time)) return;
            // One look per balloon: slow or easy bots simply miss it.
            _dodgeCheck = 0.6f;
            if (time < _d.reactionTime * 0.55f || Random.value > Mathf.Clamp01(1.05f - _d.reactionTime * 1.3f) * _careful) return;
            NavMeshHit edge; if (NavMesh.Raycast(P.transform.position, P.transform.position + away * 1.5f, out edge, NavMesh.AllAreas)) away = -away;
            _dodgeDir = away; _dodge = Mathf.Min(0.55f, time + 0.15f); _dodgeJump = Random.value < 0.3f;
        }

        // ---------------------------------------------------------------- aim and fire

        /// <summary>How well a distance suits a weapon: 1 inside the band, falling off outside.</summary>
        static float Fit(float d, float from, float to) { return d < from ? 1f - (from - d) * 0.14f : d > to ? 1f - (d - to) * 0.22f : 1f; }

        /// <summary>Takes whatever suits the distance. Painting is always done with the class equipment.</summary>
        void ChooseSlot(ref ParticipantCommand cmd, bool fight, float dt)
        {
            var eq = P.Equipment; _swapHold -= dt;
            if (_swapHold > 0f || eq.Swapping || eq.Reloading || _charge >= 0f || eq.Pressure > 0f) return;
            bool gun;
            if (!fight) { if (Ground && eq.GunOut && P.LastAttacker == null || Ground && Enemy == null) gun = false; else return; }
            else
            {
                float d = Planar(Enemy.Position), own = Bomber ? Fit(d, 5.5f, 13f) : Defender ? Fit(d, 3f, 11.5f) : Fit(d, 0f, 8f), g = Fit(d, eq.Gun.bestFrom, eq.Gun.bestTo) + _gunLove + (Ground ? -0.05f : 0.08f);
                if (eq.Ammo < 1f && P.Water < eq.Gun.shot.waterCost * 3f) g -= 1f;
                gun = g > own + (eq.GunOut ? -0.15f : 0.15f);
            }
            if (gun == eq.GunOut) return;
            cmd.slot = gun ? 1 : 0; _swapHold = Random.Range(2f, 4f);
        }

        void GunAct(ref ParticipantCommand cmd, bool fight, float dt)
        {
            var eq = P.Equipment; var g = eq.Gun;
            if (!fight)
            {
                cmd.reload = eq.AmmoShare < 0.6f && !eq.Reloading;
                Vector3 ahead = P.transform.position + (cmd.move.sqrMagnitude > 0.1f ? cmd.move.normalized : P.transform.forward) * 8f + Vector3.up * 1.1f;
                cmd.aimPoint = Aim(ahead, dt, false); cmd.primary = eq.Pressure > 0f && eq.Pressure < 1f; return;
            }
            float dist = Planar(Enemy.Position), speed = g.mode == GunMode.Pressure ? Mathf.Lerp(g.minSpeed, g.shot.speed, Mathf.Max(eq.Pressure, 0.4f)) : g.shot.speed;
            Vector3 want = Lead(Enemy, dist / speed, Enemy.Chest);
            cmd.aimPoint = Aim(want, dt, true); cmd.aimHasTarget = true; float off = Vector3.Angle(_aimDir, want - Eye);
            if (g.mode == GunMode.Pressure)
            {
                if (eq.Pressure <= 0f) _wantPressure = Mathf.Clamp(Random.Range(0.55f, 1.1f), 0f, 1f);
                cmd.primary = eq.Pressure < _wantPressure || off > 6f;
            }
            else if (g.mode == GunMode.Scatter) cmd.primary = dist < g.bestTo + 1f && off < 16f;
            else cmd.primary = dist < g.bestTo + 2f && off < 12f && Bursting(dt);
            if (Defender && dist < P.Class.secondary.range * 0.7f && Random.value < dt * 3f) cmd.secondary = true;
        }

        /// <summary>People let go of the trigger now and then; easy bots more often.</summary>
        bool Bursting(float dt)
        {
            if (_rest > 0f) { _rest -= dt; if (_rest <= 0f) _burst = Random.Range(0.9f, 2.4f); return false; }
            _burst -= dt; if (_burst <= 0f) _rest = Random.Range(0.12f, 0.25f) + _d.reactionTime * 0.5f; return true;
        }

        void Act(ref ParticipantCommand cmd, float dt)
        {
            _settle = Mathf.Max(0f, _settle - dt * 0.9f);
            _throwPause -= dt; _fireHold -= dt;
            bool fight = Enemy != null && World.Clear(P.Head, Enemy.Chest) && (Current == Goal.Fight || Current == Goal.Zone || Current == Goal.Hunt || Planar(Enemy.Position) < 7f || P.LastAttacker == Enemy) && Planar(Enemy.Position) < FightRange + 2f;
            ChooseSlot(ref cmd, fight, dt);
            if (P.Equipment.GunOut) { GunAct(ref cmd, fight, dt); return; }
            if (Bomber) { BomberAct(ref cmd, fight, dt); return; }
            Vector3 want; bool fire;
            if (fight)
            {
                float speed = P.Class.primary.speed, dist = Planar(Enemy.Position);
                want = Lead(Enemy, dist / speed, Enemy.Chest);
                fire = P.Water >= P.Class.primary.waterCost && dist < FightRange + 1f && Bursting(dt);
                if (Defender)
                {
                    if (dist < P.Class.secondary.range * 0.8f) cmd.secondary = true;
                    if (dist > 4.5f && P.SoakShare > 0.12f && P.Equipment.AbilityCooldown <= 0f && Random.value < _d.abilityUse * dt * 2.5f) cmd.ability = true;
                }
                else if (dist < 4.5f && P.WaterShare > 0.3f && Random.value < dt * 3f) cmd.secondary = true;
            }
            else
            {
                // Paint like a gardener: sweep the ground ahead and skip what is already ours.
                _sweep += dt * (Defender ? 2.1f : 3.4f);
                Vector3 heading = cmd.move.sqrMagnitude > 0.05f ? cmd.move.normalized : P.transform.forward;
                float swing = Defender ? 32f : 48f, reach = Defender ? 7.5f : 5.5f + Mathf.Sin(_sweep * 0.63f) * 2.2f;
                want = P.transform.position + Quaternion.Euler(0f, Mathf.Sin(_sweep) * swing, 0f) * heading * reach;
                float h; var g = World.Territory.Grid;
                int layer = g.LayerBelow(want + Vector3.up * 1.2f, 4f, out h);
                want.y = layer >= 0 ? h : P.transform.position.y;
                int owner = layer >= 0 ? g.OwnerAt(want + Vector3.up * 0.2f, 4f) : -1;
                if (owner >= 0 && owner != P.Team + 1) _fireHold = Defender ? 0.05f : 0.16f;
                bool reserve = Current == Goal.Refill || Current == Goal.TakeCover || (Current == Goal.Sprinkler && P.WaterShare < 0.4f);
                fire = _fireHold > 0f && !reserve && (Ground || P.WaterShare > 0.75f);
                if (!Defender && fire && P.WaterShare > 0.55f && P.Equipment.AbilityCooldown <= 0f && LocalGain() > 0.55f && Random.value < _d.abilityUse * dt * 2f) cmd.ability = true;
                if (!Defender && fire && P.WaterShare > 0.6f && LocalGain() > 0.7f && Random.value < dt * 0.6f) cmd.secondary = true;
            }
            cmd.aimPoint = Aim(want, dt, fight);
            cmd.aimHasTarget = true;
            cmd.primary = fire && (!fight || Vector3.Angle(_aimDir, want - Eye) < 14f);
        }

        Vector3 Eye { get { return P.transform.position + Vector3.up * 1.2f; } }

        Vector3 Lead(Participant e, float time, Vector3 at) { Vector3 v = e.Velocity; v.y *= 0.3f; return at + v * time * _d.leadAccuracy; }

        /// <summary>Turns the aim at a limited rate and adds slow wander, so misses look human.</summary>
        Vector3 Aim(Vector3 want, float dt, bool precise)
        {
            Vector3 to = want - Eye; float dist = to.magnitude;
            _aimDir = Vector3.RotateTowards(_aimDir, to.normalized, _d.turnSpeed * Mathf.Deg2Rad * dt, 1f);
            _aimDist = Mathf.Lerp(_aimDist, dist, 1f - Mathf.Exp(-12f * dt));
            float e = precise ? _d.aimError * _shaky * (1f + 1.2f * _settle) : 1.5f, t = Time.time * 1.3f + _noise;
            Quaternion err = Quaternion.Euler((Mathf.PerlinNoise(t, 3f) - 0.5f) * 2f * e * 0.7f, (Mathf.PerlinNoise(7f, t) - 0.5f) * 2f * e, 0f);
            return Eye + err * _aimDir * _aimDist;
        }

        float LocalGain()
        {
            var g = World.Territory.Grid; int x, z;
            if (!g.TryCell(P.transform.position + P.transform.forward * 4f, out x, out z)) return 0f;
            int bx = x / g.BlockSize, bz = z / g.BlockSize; float mine = 0f, all = 0f;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                int cx = bx + i, cz = bz + j;
                if (cx < 0 || cz < 0 || cx >= g.BlocksX || cz >= g.BlocksZ) continue;
                for (int o = 0; o <= g.Teams; o++) { int c = g.BlockCount(cx, cz, 0, o); all += c; if (o == P.Team + 1) mine += c; }
            }
            return all < 1f ? 0f : 1f - mine / all;
        }

        void BomberAct(ref ParticipantCommand cmd, bool fight, float dt)
        {
            var eq = (BomberEquipment)P.Equipment;
            if (_charge >= 0f)
            {
                // A charged throw in progress: keep tracking, let go when the power is right.
                Vector3 at = _throwAt;
                if (fight)
                {
                    var b = eq.Balloon; float speed = Mathf.Lerp(b.minLaunchSpeed, b.maxLaunchSpeed, _charge);
                    at = Lead(Enemy, Planar(Enemy.Position) / speed + 0.1f, _headshot ? Enemy.Head : b.size >= BalloonSize.Large ? Enemy.Position + Vector3.up * 0.5f : Enemy.Chest);
                }
                cmd.aimPoint = Aim(at, dt, fight); cmd.aimHasTarget = true;
                _holdFor += dt;
                cmd.secondary = eq.Charge < _charge && _holdFor < 2.5f;
                if (!cmd.secondary) { _charge = -1f; _throwPause = eq.Balloon.throwInterval + Random.Range(0.1f, 0.5f) + _d.reactionTime * 0.5f; }
                return;
            }
            Vector3 target; bool any = false;
            if (fight)
            {
                float dist = Planar(Enemy.Position);
                _size = ChooseSize(dist, Cluster(Enemy.Position), 0f, eq);
                var b = GameConfig.Active.balloons[_size];
                float speed = Mathf.Lerp(b.minLaunchSpeed, b.maxLaunchSpeed, b.quickThrowCharge);
                if (_throwPause <= 0f) _headshot = Random.value < _d.headshotIntent;
                target = Lead(Enemy, dist / speed + b.windup, _headshot ? Enemy.Head : _size >= 2 ? Enemy.Position + Vector3.up * 0.4f : Enemy.Chest);
                any = true;
                if (P.Equipment.AbilityCooldown <= 0f && dist < 12f && (Cluster(Enemy.Position) > 1 || P.SoakShare > 0.3f) && Random.value < _d.abilityUse * dt * 2f) cmd.ability = true;
            }
            else
            {
                if (_throwPause <= 0f || !_hasThrowTile) FindThrowTile();
                target = _throwAt;
                any = _hasThrowTile && (Ground || P.WaterShare > 0.8f) && Current != Goal.Refill && Current != Goal.TakeCover;
                if (any) _size = ChooseSize(Planar(target), 0, _throwGain, eq);
                if (any && P.Equipment.AbilityCooldown <= 0f && LocalGain() > 0.6f && Random.value < _d.abilityUse * dt * 0.7f) cmd.ability = true;
            }
            if ((int)eq.Size != _size) cmd.selectSize = _size;
            if (!any) { cmd.aimPoint = Aim(P.transform.position + (cmd.move.sqrMagnitude > 0.1f ? cmd.move.normalized : P.transform.forward) * 7f, dt, false); return; }
            cmd.aimPoint = Aim(target, dt, fight); cmd.aimHasTarget = true;
            if (_throwPause > 0f || !eq.Ready || (int)eq.Size != _size || Vector3.Angle(_aimDir, target - Eye) > 8f) return;

            float need = PowerFor(eq, target);
            var def = eq.Balloon;
            if (need < 0f) { _hasThrowTile = false; _throwPause = 0.25f; return; }
            bool charged = Mathf.Abs(need - def.quickThrowCharge) > 0.12f || (fight && (_headshot || Random.value < _d.chargedThrowChance));
            if (charged)
            {
                _charge = need > def.quickThrowCharge ? need : Mathf.Abs(need - def.quickThrowCharge) > 0.12f ? need : Random.Range(0.75f, 0.98f);
                _holdFor = 0f; _throwAt = target; cmd.secondary = true;
            }
            else { cmd.primary = true; _throwPause = def.throwInterval + def.windup + Random.Range(0.05f, 0.45f) + (fight ? _d.reactionTime * 0.6f : 0.1f); }
            _hasThrowTile = false;
        }

        bool _hasThrowTile; float _throwGain;

        void FindThrowTile()
        {
            var tiles = World.Arena.Tiles; float best = 0.3f; _hasThrowTile = false;
            Vector3 f = P.LastCommand.move.sqrMagnitude > 0.1f ? P.LastCommand.move.normalized : P.transform.forward;
            for (int i = 0; i < _d.paintCandidates * 2; i++)
            {
                var t = tiles[Random.Range(0, tiles.Count)];
                Vector3 d = t.position - P.transform.position; float h = Mathf.Abs(d.y); d.y = 0f; float m = d.magnitude;
                if (m < 4f || m > 15f || h > 3f) continue;
                float gain = Gain(t), s = gain + Vector3.Dot(d / m, f) * 0.35f - m * 0.02f;
                if (s <= best) continue;
                best = s; _throwAt = t.position; _throwGain = gain; _hasThrowTile = true;
            }
        }

        int Cluster(Vector3 at)
        {
            int n = 0;
            foreach (var e in World.Match.Participants) if (e.Team != P.Team && e.CanBeHit && (e.Position - at).sqrMagnitude < 14f) n++;
            return n;
        }

        /// <summary>Small for far or quick targets, medium in general, large and XXL for groups and close contested ground.</summary>
        int ChooseSize(float dist, int cluster, float gain, BomberEquipment eq)
        {
            if (_throwPause > 0.05f) return _size;
            int s;
            if (cluster > 0)
            {
                if (_headshot) return dist < 7f ? 1 : 0;
                float speed = Enemy != null ? Enemy.Velocity.magnitude : 0f;
                if (dist > 12.5f || (speed > 6f && dist > 8f)) s = 0;
                else if (cluster >= 2 && dist < 9.5f) s = Random.value < 0.55f ? 3 : 2;
                else if (dist < 9f && Random.value < 0.45f) s = 2;
                else s = 1;
            }
            else s = gain > 0.85f && dist < 9.5f ? (Random.value < 0.3f ? 3 : 2) : gain > 0.55f ? (dist < 11f && Random.value < 0.5f ? 2 : 1) : dist > 12f ? 0 : 1;
            while (s > 0 && !eq.CanAfford((BalloonSize)s)) s--;
            return s;
        }

        /// <summary>Lowest charge whose arc reaches the target without clipping cover; prefers the quick throw. -1 when nothing works.</summary>
        float PowerFor(BomberEquipment eq, Vector3 target)
        {
            var b = eq.Balloon; Vector3 from = P.transform.position + Vector3.up * 1.5f;
            for (int i = 0; i < 5; i++)
            {
                float c = i == 0 ? b.quickThrowCharge : i == 1 ? 0.7f : i == 2 ? 0.95f : i == 3 ? 0.2f : 0.02f;
                Vector3 v;
                if (!Ballistics.Solve(from, target, Mathf.Lerp(b.minLaunchSpeed, b.maxLaunchSpeed, c), b.gravityScale, out v)) continue;
                float time = Ballistics.FlightTime(from, target, v); Vector3 p = from; bool ok = true;
                const int steps = 7;
                for (int k = 0; k < steps && ok; k++) { Vector3 q = p; Ballistics.Step(ref p, ref v, b.gravityScale, time * 0.94f / steps); ok = World.Clear(q, p, Layers.ArenaMask | Layers.BarricadeMask); }
                if (ok) return c;
            }
            return -1f;
        }

        public IReadOnlyList<Vector3> Corners { get { return _corners; } }
    }
}
