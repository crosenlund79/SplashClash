using System.Collections.Generic;
using SplashClash.Territory;
using UnityEngine;
using UnityEngine.AI;

namespace SplashClash
{
    /// <summary>A loaded arena: spawns, stations, territory, navigation and the points AI can choose to paint.</summary>
    public sealed class Arena : MonoBehaviour
    {
        /// <summary>A place the ring of King of the Splash can visit.</summary>
        public struct Zone { public Vector3 position; public float radius; public Zone(Vector3 p, float r) { position = p; radius = r; } }

        public ArenaId Id;
        public readonly List<Zone> Zones = new List<Zone>();
        public readonly List<Vector3> SoloSpawns = new List<Vector3>();
        public readonly List<Vector3> Bushes = new List<Vector3>();
        /// <summary>Tiles from which at least one direction is blocked nearby: candidates for hiding and ambushes.</summary>
        public readonly List<Vector3> CoverSpots = new List<Vector3>();
        public readonly GameObject[] Pads = new GameObject[3], NeutralPads = new GameObject[3];
        public struct Tile { public Vector3 position; public int bx, bz, layer; }

        public TerritoryMap Territory;
        public Transform DynamicRoot;
        public readonly List<RefillStation> Stations = new List<RefillStation>();
        public readonly List<SplashBarrel> Barrels = new List<SplashBarrel>();
        public readonly List<Tile> Tiles = new List<Tile>();
        public readonly List<Rigidbody> Toys = new List<Rigidbody>();
        readonly List<Vector3> _toyHome = new List<Vector3>();
        public SprinklerStation Sprinkler;
        public Vector3[] SpawnCenters;
        public float[] SpawnYaw;
        public float PoolRadius, Radius = 25.6f;
        NavMeshDataInstance _nav;
        static PhysicsMaterial s_bouncy;
        static readonly Collider[] s_near = new Collider[32];
        static readonly List<IWaterTarget> s_targets = new List<IWaterTarget>();

        public static PhysicsMaterial Bouncy
        {
            get
            {
                if (!s_bouncy) s_bouncy = new PhysicsMaterial("Inflatable") { bounciness = 0.75f, dynamicFriction = 0.3f, staticFriction = 0.3f, bounceCombine = PhysicsMaterialCombine.Maximum };
                return s_bouncy;
            }
        }

        public void Finish(MatchConfig cfg, List<PaintableSurface> surfaces)
        {
            Physics.SyncTransforms();
            Territory = gameObject.AddComponent<TerritoryMap>();
            var area = new Bounds(Vector3.zero, new Vector3(Radius * 2f, 10f, Radius * 2f));
            cfg.territory.teams = Teams.Max;
            Territory.Build(area, surfaces, Layers.ArenaMask, cfg.territory, p =>
            {
                Vector3 f = new Vector3(p.x, 0f, p.z);
                if (f.magnitude > Radius - 0.35f) return false;
                foreach (var s in SpawnCenters) if ((new Vector3(s.x, 0f, s.z) - f).sqrMagnitude < 2.7f * 2.7f) return false;
                return true;
            });
            World.Territory = Territory;
            BuildNavigation();
            BuildTiles();
            // Solo spawns: the three pads plus the points between them, all snapped to walkable ground.
            SoloSpawns.InsertRange(0, SpawnCenters);
            NavMeshHit h;
            for (int i = 0; i < SoloSpawns.Count; i++) if (NavMesh.SamplePosition(SoloSpawns[i], out h, 3f, NavMesh.AllAreas)) SoloSpawns[i] = h.position + Vector3.up * 0.05f;
            foreach (var t in Tiles)
            {
                if (((t.bx * 7 + t.bz * 13) & 1) == 0) continue;
                for (int a = 0; a < 8; a++) if (Physics.Raycast(t.position + Vector3.up * 1.1f, Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward, 1.7f, Layers.ArenaMask, QueryTriggerInteraction.Ignore)) { CoverSpots.Add(t.position); break; }
            }
        }

        /// <summary>Colours the pads that are in use and greys out the others.</summary>
        public void Assign(int teams)
        {
            for (int i = 0; i < 3; i++) { if (Pads[i]) Pads[i].SetActive(i < teams); if (NeutralPads[i]) NeutralPads[i].SetActive(i >= teams); }
        }

        /// <summary>A team's own pad. Solo players have none.</summary>
        public bool Home(int team, out Vector3 at)
        {
            bool has = team < 3 && (World.Match == null || !World.Match.Setup.Solo);
            at = has ? SpawnCenters[team] : Vector3.zero;
            return has;
        }

        /// <summary>Removes the arena at once, so the next one can be built in the same frame.</summary>
        public void Unload()
        {
            if (_nav.valid) _nav.Remove();
            gameObject.SetActive(false);
            foreach (var f in GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) Destroy(f.sharedMesh);
            foreach (var c in GetComponentsInChildren<MeshCollider>(true)) if (c.sharedMesh) Destroy(c.sharedMesh);
            Destroy(gameObject);
        }

        void BuildNavigation()
        {
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(new Vector3(0f, 2f, 0f), new Vector3(64f, 14f, 64f));
            NavMeshBuilder.CollectSources(bounds, Layers.ArenaMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = 0.42f; s.agentHeight = 1.7f; s.agentSlope = 42f; s.agentClimb = 0.32f;
            s.overrideVoxelSize = true; s.voxelSize = 0.12f; s.minRegionArea = 3f;
            var data = NavMeshBuilder.BuildNavMeshData(s, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data != null) _nav = NavMesh.AddNavMeshData(data);
            else Debug.LogError("[SplashClash] NavMesh build failed");
        }

        void BuildTiles()
        {
            var g = Territory.Grid;
            var path = new NavMeshPath();
            for (int l = 0; l < g.Layers; l++)
                for (int bz = 0; bz < g.BlocksZ; bz++)
                    for (int bx = 0; bx < g.BlocksX; bx++)
                    {
                        int count = 0; Vector3 sum = Vector3.zero;
                        for (int z = bz * g.BlockSize; z < Mathf.Min(g.Depth, (bz + 1) * g.BlockSize); z++)
                            for (int x = bx * g.BlockSize; x < Mathf.Min(g.Width, (bx + 1) * g.BlockSize); x++)
                                if (g.Paintable[g.Index(x, z, l)]) { count++; sum += g.CellCenter(x, z, l); }
                        if (count < g.BlockSize * g.BlockSize / 4) continue;
                        NavMeshHit h;
                        if (!NavMesh.SamplePosition(sum / count, out h, 0.9f, NavMesh.AllAreas)) continue;
                        if (Mathf.Abs(h.position.y - sum.y / count) > 0.5f) continue;
                        if (!NavMesh.CalculatePath(SpawnCenters[0], h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                        Tiles.Add(new Tile { position = h.position, bx = bx, bz = bz, layer = l });
                    }
        }

        public Vector3 SpawnPosition(int team, int slot)
        {
            Quaternion q = Quaternion.Euler(0f, SpawnYaw[team], 0f);
            return SpawnCenters[team] + q * new Vector3((slot - 1.5f) * 1.25f, 0.05f, slot == 1 || slot == 2 ? 1.5f : 0.4f);
        }

        /// <summary>Water per second this participant receives from where they stand.</summary>
        public float RefillRate(Participant p)
        {
            var cfg = GameConfig.Active.match;
            Vector3 at = p.Position;
            Vector3 home;
            if (Home(p.Team, out home) && (at - home).sqrMagnitude < 3.2f * 3.2f) return cfg.spawnRefillPerSecond;
            foreach (var s in Stations) if ((at - s.transform.position).sqrMagnitude < s.Range * s.Range) return s.Contested ? cfg.stationRefillPerSecond * 0.4f : cfg.stationRefillPerSecond;
            if (PoolRadius > 0f && at.y < 0.8f && new Vector2(at.x, at.z).magnitude < PoolRadius) return cfg.poolRefillPerSecond;
            return 0f;
        }

        public List<IWaterTarget> WaterTargetsNear(Vector3 c, float r)
        {
            s_targets.Clear();
            int n = Physics.OverlapSphereNonAlloc(c, r, s_near, Layers.PropMask | Layers.BarricadeMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++) { var t = s_near[i].GetComponentInParent<IWaterTarget>(); if (t != null && !s_targets.Contains(t)) s_targets.Add(t); }
            return s_targets;
        }

        public void AddToy(Rigidbody rb) { Toys.Add(rb); _toyHome.Add(rb.position); }

        public void ResetArena()
        {
            Territory.ResetTerritory();
            foreach (var b in Barrels) b.ResetBarrel();
            if (Sprinkler) Sprinkler.ResetStation();
            foreach (Transform t in DynamicRoot) Destroy(t.gameObject);
            for (int i = 0; i < Toys.Count; i++)
            {
                Toys[i].position = _toyHome[i]; Toys[i].transform.position = _toyHome[i];
                if (!Toys[i].isKinematic) { Toys[i].linearVelocity = Vector3.zero; Toys[i].angularVelocity = Vector3.zero; }
            }
        }

        void FixedUpdate()
        {
            for (int i = 0; i < Toys.Count; i++)
                if (Toys[i].position.y < -2f || Toys[i].position.magnitude > Radius + 8f) { Toys[i].position = _toyHome[i] + Vector3.up * 3f; Toys[i].linearVelocity = Vector3.zero; }
        }

        void OnDestroy() { if (_nav.valid) _nav.Remove(); }
    }
}
