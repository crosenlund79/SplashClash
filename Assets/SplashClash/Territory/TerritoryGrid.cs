using System;
using System.Collections.Generic;
using UnityEngine;

namespace SplashClash.Territory
{
    /// <summary>One paint operation: a circle (length 0) or a capsule along <see cref="direction"/>.</summary>
    public struct PaintStamp
    {
        public Vector3 center;
        public Vector3 direction;
        public float length;
        public float radius;
        /// <summary>1 flips any cell at once; lower values need several passes to take enemy ground.</summary>
        public float strength;
        /// <summary>0 = clean circle, 1 = very splattery outline.</summary>
        public float raggedness;
        /// <summary>How far above or below the centre a surface may be and still be reached.</summary>
        public float verticalReach;
        public uint seed;

        public static PaintStamp Circle(Vector3 center, float radius, float strength, float raggedness, uint seed)
        {
            return new PaintStamp { center = center, radius = radius, strength = strength, raggedness = raggedness, seed = seed, verticalReach = Mathf.Max(0.7f, radius * 0.6f) };
        }
    }

    public struct PaintResult
    {
        /// <summary>Cells that changed to the painting team.</summary>
        public int claimed;
        /// <summary>The part of <see cref="claimed"/> that was taken from another team.</summary>
        public int stolen;
        public static PaintResult operator +(PaintResult a, PaintResult b) { a.claimed += b.claimed; a.stolen += b.stolen; return a; }
    }

    /// <summary>
    /// Pure ownership data for a layered height field. This is the single source of truth for scoring; visuals read from it.
    /// Owner 0 is neutral, owner n is team n-1. Counts are maintained incrementally, globally and per block (for AI queries).
    /// </summary>
    public sealed class TerritoryGrid
    {
        public readonly int Width, Depth, Layers, Teams, BlockSize, BlocksX, BlocksZ;
        public readonly float CellSize;
        public readonly Vector3 Origin;
        public readonly float[] Height;
        public readonly bool[] Paintable;
        public readonly byte[] Owner;
        /// <summary>How firmly the owner holds a cell (0..255). Weak paint erodes this before the cell flips.</summary>
        public readonly byte[] Hold;
        /// <summary>Cells whose owner or hold changed since the list was last cleared by the consumer.</summary>
        public readonly List<int> Changed = new List<int>(4096);

        readonly int[] _counts;
        readonly int[] _blockCounts;
        readonly bool[] _changedFlag;
        public int PaintableCount { get; private set; }

        public TerritoryGrid(int width, int depth, int layers, float cellSize, Vector3 origin, int teams, int blockSize)
        {
            Width = width; Depth = depth; Layers = layers; CellSize = cellSize; Origin = origin; Teams = teams; BlockSize = blockSize;
            BlocksX = (width + blockSize - 1) / blockSize;
            BlocksZ = (depth + blockSize - 1) / blockSize;
            int n = width * depth * layers;
            Height = new float[n]; Paintable = new bool[n]; Owner = new byte[n]; Hold = new byte[n]; _changedFlag = new bool[n];
            _counts = new int[teams + 1];
            _blockCounts = new int[BlocksX * BlocksZ * layers * (teams + 1)];
        }

        public int Index(int x, int z, int layer) { return (layer * Depth + z) * Width + x; }
        public float CellArea { get { return CellSize * CellSize; } }

        public Vector3 CellCenter(int x, int z, int layer)
        {
            return new Vector3(Origin.x + (x + 0.5f) * CellSize, Height[Index(x, z, layer)], Origin.z + (z + 0.5f) * CellSize);
        }

        public bool TryCell(Vector3 p, out int x, out int z)
        {
            x = Mathf.FloorToInt((p.x - Origin.x) / CellSize);
            z = Mathf.FloorToInt((p.z - Origin.z) / CellSize);
            return x >= 0 && z >= 0 && x < Width && z < Depth;
        }

        public void SetPaintable(int x, int z, int layer, float height)
        {
            int i = Index(x, z, layer);
            Height[i] = height;
            if (Paintable[i]) return;
            Paintable[i] = true;
            PaintableCount++;
            _counts[Owner[i]]++;
            _blockCounts[BlockSlot(x, z, layer) + Owner[i]]++;
        }

        int BlockSlot(int x, int z, int layer) { return ((layer * BlocksZ + z / BlockSize) * BlocksX + x / BlockSize) * (Teams + 1); }

        public int CountOf(int owner) { return _counts[owner]; }
        public int NeutralCount { get { return _counts[0]; } }
        public float ShareOfTeam(int team) { return PaintableCount == 0 ? 0f : (float)_counts[team + 1] / PaintableCount; }
        public float NeutralShare { get { return PaintableCount == 0 ? 1f : (float)_counts[0] / PaintableCount; } }

        public int BlockCount(int bx, int bz, int layer, int owner) { return _blockCounts[((layer * BlocksZ + bz) * BlocksX + bx) * (Teams + 1) + owner]; }

        /// <summary>Topmost paintable layer at or below the point, or -1.</summary>
        public int LayerBelow(Vector3 p, float maxDrop, out float height)
        {
            height = 0f;
            int x, z;
            if (!TryCell(p, out x, out z)) return -1;
            int best = -1;
            float bestH = float.NegativeInfinity;
            for (int l = 0; l < Layers; l++)
            {
                int i = Index(x, z, l);
                float h = Height[i];
                if (!Paintable[i] || h > p.y + 0.35f || p.y - h > maxDrop || h <= bestH) continue;
                best = l; bestH = h;
            }
            if (best >= 0) height = bestH;
            return best;
        }

        /// <summary>Owner (0 neutral, team+1) of the surface under a point; -1 when there is none.</summary>
        public int OwnerAt(Vector3 p, float maxDrop = 1.5f)
        {
            float h;
            int l = LayerBelow(p, maxDrop, out h);
            if (l < 0) return -1;
            int x, z;
            TryCell(p, out x, out z);
            return Owner[Index(x, z, l)];
        }

        public PaintResult Stamp(in PaintStamp s, int team)
        {
            var result = new PaintResult();
            if (s.radius <= 0f || team < 0 || team >= Teams) return result;
            Vector2 a = new Vector2(s.center.x, s.center.z);
            Vector2 dir = new Vector2(s.direction.x, s.direction.z);
            Vector2 b = a;
            if (s.length > 0f && dir.sqrMagnitude > 1e-6f) b = a + dir.normalized * s.length;
            float reach = s.radius * (1f + s.raggedness * 0.35f);
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach - Origin.x) / CellSize));
            int x1 = Mathf.Min(Width - 1, Mathf.FloorToInt((Mathf.Max(a.x, b.x) + reach - Origin.x) / CellSize));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach - Origin.z) / CellSize));
            int z1 = Mathf.Min(Depth - 1, Mathf.FloorToInt((Mathf.Max(a.y, b.y) + reach - Origin.z) / CellSize));
            Vector2 ab = b - a;
            float abLen2 = ab.sqrMagnitude;
            float p1 = (s.seed & 1023) * 0.00614f, p2 = ((s.seed >> 10) & 1023) * 0.00614f, p3 = ((s.seed >> 20) & 1023) * 0.00614f;
            for (int l = 0; l < Layers; l++)
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int i = Index(x, z, l);
                        if (!Paintable[i] || Mathf.Abs(Height[i] - s.center.y) > s.verticalReach) continue;
                        Vector2 p = new Vector2(Origin.x + (x + 0.5f) * CellSize, Origin.z + (z + 0.5f) * CellSize);
                        float t = abLen2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLen2) : 0f;
                        Vector2 d = p - (a + ab * t);
                        float dist = d.magnitude;
                        if (dist > reach) continue;
                        float r = s.radius;
                        if (s.raggedness > 0f)
                        {
                            float ang = Mathf.Atan2(d.y, d.x);
                            float n = Mathf.Sin(ang * 5f + p1) * 0.5f + Mathf.Sin(ang * 9f + p2) * 0.3f + Mathf.Sin(ang * 14f + p3) * 0.2f;
                            r *= 1f + s.raggedness * 0.35f * n;
                        }
                        if (dist > r) continue;
                        float strength = dist > r * 0.75f ? s.strength * 0.6f : s.strength;
                        Apply(i, x, z, l, team, strength, ref result);
                    }
            return result;
        }

        void Apply(int i, int x, int z, int layer, int team, float strength, ref PaintResult result)
        {
            byte mine = (byte)(team + 1);
            int power = Mathf.Clamp(Mathf.RoundToInt(strength * 255f), 1, 255);
            if (Owner[i] == mine)
            {
                if (Hold[i] == 255) return;
                Hold[i] = (byte)Mathf.Min(255, Hold[i] + power);
                MarkChanged(i);
                return;
            }
            int hold = Owner[i] == 0 ? 0 : Hold[i] - power;
            if (hold > 0) { Hold[i] = (byte)hold; MarkChanged(i); return; }
            if (Owner[i] != 0) result.stolen++;
            result.claimed++;
            int slot = BlockSlot(x, z, layer);
            _counts[Owner[i]]--; _blockCounts[slot + Owner[i]]--;
            Owner[i] = mine; Hold[i] = (byte)power;
            _counts[mine]++; _blockCounts[slot + mine]++;
            MarkChanged(i);
        }

        void MarkChanged(int i)
        {
            if (_changedFlag[i]) return;
            _changedFlag[i] = true;
            Changed.Add(i);
        }

        public void ClearChanged()
        {
            for (int k = 0; k < Changed.Count; k++) _changedFlag[Changed[k]] = false;
            Changed.Clear();
        }

        /// <summary>Returns every cell to neutral; the paintable mask and heights stay.</summary>
        public void ResetOwnership()
        {
            Array.Clear(Owner, 0, Owner.Length);
            Array.Clear(Hold, 0, Hold.Length);
            Array.Clear(_counts, 0, _counts.Length);
            Array.Clear(_blockCounts, 0, _blockCounts.Length);
            ClearChanged();
            for (int l = 0; l < Layers; l++)
                for (int z = 0; z < Depth; z++)
                    for (int x = 0; x < Width; x++)
                        if (Paintable[Index(x, z, l)]) { _counts[0]++; _blockCounts[BlockSlot(x, z, l)]++; }
        }

        /// <summary>Recounts everything from the cells. Used by tests and the developer overlay to prove the running totals.</summary>
        public bool Verify(int[] recount)
        {
            Array.Clear(recount, 0, recount.Length);
            for (int i = 0; i < Owner.Length; i++) if (Paintable[i]) recount[Owner[i]]++;
            for (int o = 0; o <= Teams; o++) if (recount[o] != _counts[o]) return false;
            return true;
        }
    }
}
