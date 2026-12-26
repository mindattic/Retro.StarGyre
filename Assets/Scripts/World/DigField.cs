using System;
using UnityEngine;

namespace StarGyre
{
    /// <summary>What a mass that can be dug is like (RSG-T309). Sizes are world units about the rail's middle, z along it.</summary>
    public sealed class DigShape
    {
        public enum Grain { Rock, Sand, Ice }

        public Grain Of;
        /// <summary>Front to back where the ship flies; nothing in its reach is ever thicker.</summary>
        public float Thick = 6f;
        /// <summary>How high it stands, and how fast that falls away to the sides (0: level from wall to wall).</summary>
        public float Crest = 11f, Fall;
        /// <summary>The ground it lies on.</summary>
        public float Foot = -20f;
        /// <summary>Held all round, as in a tunnel: no crest and no foot.</summary>
        public bool Choke;
        /// <summary>How much of it is hard, 0 to 1.</summary>
        public float Hard;
        /// <summary>How far on one shot of the weakest laser takes the hole, in soft stuff and in hard.</summary>
        public float Soft = 1.6f, Stubborn = 0.95f;
        /// <summary>Openings: where round the ring, how wide each side in radians, and how thick a crust hides them (0: open).</summary>
        public (float angle, float half, float crust)[] Holes = new (float, float, float)[0];
        public int Seed = 1;
    }

    /// <summary>
    /// A block of matter as a grid of densities (RSG-T309): above 0 is solid. It can be bored, is asked now and then whether all of
    /// it still hangs together, lets sand run down to its angle of rest, and is drawn with naive surface nets: one point in every
    /// cell the surface passes through, at the middle of where it crosses the cell's edges, and one face for every edge it crosses.
    /// The method is Gibson's, public; this is written for the game. Plain arrays, kept and used again: digging makes no garbage.
    /// </summary>
    public sealed class DigField
    {
        public const float Cell = 0.6f;
        public const int Block = 16, MostX = 65, MostY = 65, MostZ = 24;
        const int Most = MostX * MostY * MostZ, MostV = 12000, MostT = 36000;
        /// <summary>Half the width of a hole. The ship is 1.27 to a wing tip, and its two guns fire 0.72 either side of it.</summary>
        public const float Wide = 2.6f, Track = Tunnel.RingRadius + 0.1f;
        public const int Angles = 72, Skins = 4;

        const byte Tough = 1, Cut = 2, Fused = 4, Bored = 8, Held = 16, Waiting = 32;

        public int NX, NY, NZ, BlocksX, BlocksY;
        public Vector3 Low;
        public DigShape Shape { get; private set; }
        /// <summary>Goes up whenever anything is taken away.</summary>
        public int Version { get; private set; }

        readonly float[] d = new float[Most];
        readonly byte[] flag = new byte[Most];
        readonly int[] seen = new int[Most], list = new int[Most];
        readonly float[] front = new float[MostX * MostY], back = new float[MostX * MostY], crest = new float[MostX];
        /// <summary>2: shot at, redraw first. 1: crept.</summary>
        public readonly byte[] Dirty = new byte[32];

        int I(int x, int y, int z) => x + NX * (y + NY * z);
        Vector3 At(int x, int y, int z) => new Vector3(Low.x + x * Cell, Low.y + y * Cell, Low.z + z * Cell);

        // ---------------------------------------------------------------- noise

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) * (1f / 16777216f);
            }
        }

        static int Floor(float v) { int i = (int)v; return v < i ? i - 1 : i; }

        /// <summary>Smooth noise, 0 to 1.</summary>
        public static float Noise(float x, float y, float z)
        {
            int i = Floor(x), j = Floor(y), k = Floor(z);
            x -= i; y -= j; z -= k;
            x = x * x * (3f - 2f * x); y = y * y * (3f - 2f * y); z = z * z * (3f - 2f * z);
            float a = Mathf.LerpUnclamped(Hash(i, j, k), Hash(i + 1, j, k), x), b = Mathf.LerpUnclamped(Hash(i, j + 1, k), Hash(i + 1, j + 1, k), x);
            float c = Mathf.LerpUnclamped(Hash(i, j, k + 1), Hash(i + 1, j, k + 1), x), e = Mathf.LerpUnclamped(Hash(i, j + 1, k + 1), Hash(i + 1, j + 1, k + 1), x);
            return Mathf.LerpUnclamped(Mathf.LerpUnclamped(a, b, y), Mathf.LerpUnclamped(c, e, y), z);
        }

        /// <summary>How far to the nearest of the points strewn one to a cell, and that point's own number, 0 to 1.</summary>
        static float Nearest(float x, float y, float z, out float own)
        {
            int i = Floor(x), j = Floor(y), k = Floor(z);
            float best = 9f;
            own = 0f;
            for (int c = -1; c <= 1; c++) for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++)
            {
                int p = i + a, q = j + b, r = k + c;
                float h = Hash(p, q, r), dx = p + 0.15f + 0.7f * h - x, dy = q + 0.15f + 0.7f * Hash(p + 71, q, r) - y, dz = r + 0.15f + 0.7f * Hash(p, q + 37, r) - z;
                float m = dx * dx + dy * dy + dz * dz;
                if (m < best) { best = m; own = h; }
            }
            return Mathf.Sqrt(best);
        }

        // ---------------------------------------------------------------- laying it down

        int row;
        /// <summary>Begin on a new shape: then <see cref="Fill"/> until it says it is done.</summary>
        public void Begin(DigShape s)
        {
            Shape = s;
            float high = s.Choke ? 18.6f : Mathf.Min(18.6f, s.Crest + 2.4f), low = s.Choke ? -18.6f : s.Foot - 1.2f;
            NX = 63;
            NY = Mathf.Min(MostY, Mathf.CeilToInt((high - low) / Cell) + 1);
            NZ = Mathf.Min(MostZ, Mathf.CeilToInt((s.Thick + 4.4f) / Cell) + 4);
            Low = new Vector3(-(NX - 1) * 0.5f * Cell, low, -(NZ - 1) * 0.5f * Cell);
            BlocksX = (NX - 2) / Block + 1;
            BlocksY = (NY - 2) / Block + 1;
            row = 0;
            Version++;
            stamp++;
            flooding = false;
            askAgain = true;
            slumpFrom = slumpTo = 0;
            Array.Clear(Dirty, 0, Dirty.Length);
            int n = 0;
            for (int y = 0; y < NY; y++)
                for (int x = 0; x < NX; x++, n++)
                {
                    float px = Low.x + x * Cell, py = Low.y + y * Cell;
                    front[n] = 1.1f * Noise(px * 0.21f, py * 0.21f, s.Seed) + 0.5f * Noise(px * 0.55f, py * 0.55f, s.Seed + 9);
                    back[n] = 1.1f * Noise(px * 0.21f, py * 0.21f, s.Seed + 40) + 0.5f * Noise(px * 0.55f, py * 0.55f, s.Seed + 49);
                }
            for (int x = 0; x < NX; x++)
            {
                float px = Low.x + x * Cell;
                crest[x] = s.Crest - s.Fall * Mathf.Abs(px * px * px) + 2.6f * (Noise(px * 0.19f, s.Seed + 3.5f, 0f) - 0.5f) + 0.5f * (Noise(px * 0.6f, s.Seed + 7.5f, 0f) - 0.5f);
            }
        }

        /// <summary>Work out so many rows more; true when it is all there.</summary>
        public bool Fill(int rows)
        {
            for (; rows > 0 && row < NY; rows--, row++) FillRow(row);
            return row >= NY;
        }

        void FillRow(int y)
        {
            DigShape s = Shape;
            float py = Low.y + y * Cell;
            for (int x = 0; x < NX; x++)
            {
                float px = Low.x + x * Cell, r = Mathf.Sqrt(px * px + py * py), half = s.Thick * 0.5f, side, up = 9f;
                if (s.Choke)
                {
                    half += Mathf.Min(1.9f, Mathf.Max(0f, r - 11.5f) * 0.35f);
                    side = 18.4f - r - 1.2f * front[x + NX * y];
                }
                else
                {
                    up = crest[x] - py;
                    half = half * Mathf.Lerp(0.5f, 1f, up / 9f) + Mathf.Min(1.9f, Mathf.Max(0f, -11.2f - py) * 0.32f);
                    side = 18.3f - Mathf.Abs(px) - 1.4f * front[x + NX * y];
                }
                float across = Mathf.Min(side, up * 0.75f), way = 99f, crust = 0f;
                if (r > 0.01f)
                    for (int h = 0; h < s.Holes.Length; h++)
                    {
                        float off = Mathf.Max(r * (Mathf.Abs(Tunnel.Delta(s.Holes[h].angle, Mathf.Atan2(py, px))) - s.Holes[h].half), Mathf.Max(5f - r, r - 11.6f));
                        if (off < way) { way = off; crust = s.Holes[h].crust; }
                    }
                bool edge = x == 0 || y == 0 || x == NX - 1 || y == NY - 1;
                bool held = s.Choke ? r > 16.2f : py < s.Foot + 1.6f || (s.Fall <= 0f && Mathf.Abs(px) > 15.6f);
                for (int z = 0; z < NZ; z++)
                {
                    int i = I(x, y, z);
                    byte f = held ? Held : (byte)0;
                    float pz = Low.z + z * Cell, face = pz + half - front[x + NX * y], v = Mathf.Min(across, Mathf.Min(face, half - pz - back[x + NX * y]));
                    if (v > -0.2f && v < 2.4f)
                    {
                        // Only ever worn away from the outline it was given, so it is never thicker than it says.
                        if (s.Of == DigShape.Grain.Rock) v -= Mathf.Max(0f, Nearest(px * 0.24f + 0.05f * py, py * 0.25f - 0.06f * px, pz * 0.25f + s.Seed, out float a) - 0.3f + 0.2f * a) * 2.2f;
                        else if (s.Of == DigShape.Grain.Ice) { Nearest(px * 0.27f + py * 0.08f, py * 0.24f, pz * 0.3f + s.Seed, out float a); v -= a * 1.5f; }
                        else v -= 0.13f * (1f + Mathf.Sin(py * 2.1f + 1.8f * Mathf.Sin(px * 0.28f + s.Seed)));
                    }
                    if (way < 2f)
                    {
                        float w = way - 0.5f + 0.6f * Noise(px * 0.7f, py * 0.7f, pz * 0.7f);
                        v = Mathf.Min(v, crust > 0f ? Mathf.Max(w, -half + front[x + NX * y] + crust - pz) : w);
                        if (way < 0.6f) f |= Bored;
                    }
                    if (v > 0f && s.Hard > 0f && Noise(px * 0.16f + 5f, py * 0.16f, pz * 0.2f + s.Seed) > 1f - 0.35f - 0.3f * s.Hard) f |= Tough;
                    d[i] = edge || z == 0 || z == NZ - 1 ? -1f : Mathf.Clamp(v, -1f, 1f);
                    flag[i] = f;
                    seen[i] = 0;
                }
            }
        }

        // ---------------------------------------------------------------- what is where

        public bool SolidAt(Vector3 p) => Density(p) > 0f;

        float Density(Vector3 p)
        {
            float x = (p.x - Low.x) / Cell, y = (p.y - Low.y) / Cell, z = (p.z - Low.z) / Cell;
            if (!(x >= 0f && y >= 0f && z >= 0f) || x >= NX - 1 || y >= NY - 1 || z >= NZ - 1) return -1f;
            int k = (int)z;
            return Mathf.LerpUnclamped(Flat(x, y, k), Flat(x, y, k + 1), z - k);
        }

        float Flat(float x, float y, int k)
        {
            int i = (int)x, j = (int)y, at = I(i, j, k);
            x -= i; y -= j;
            return Mathf.LerpUnclamped(Mathf.LerpUnclamped(d[at], d[at + 1], x), Mathf.LerpUnclamped(d[at + NX], d[at + NX + 1], x), y);
        }

        /// <summary>The first solid place on the way from a to b.</summary>
        public bool Meets(Vector3 a, Vector3 b, out Vector3 at)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.3f), 1, 160);
            for (int i = 0; i <= n; i++)
            {
                at = Vector3.LerpUnclamped(a, b, (float)i / n);
                if (Density(at) > 0f) return true;
            }
            at = b;
            return false;
        }

        // Where the hull goes, a little more than it fills however it is banked: so far across the ship's track, and so far out.
        static readonly float[] Off = { 0f, -1.55f, 1.55f, -0.8f, 0.8f, 0f, -0.9f, 0.9f, 0f, -0.9f, 0.9f, -1.3f, 1.3f, -1.3f, 1.3f };
        static readonly float[] High = { 8f, 8f, 8f, 8f, 8f, 6.95f, 6.95f, 6.95f, 9.05f, 9.05f, 9.05f, 7.4f, 7.4f, 8.65f, 8.65f };

        /// <summary>How deep the way through at this angle already goes: the first solid thing a hull would meet. Infinity when it is open.</summary>
        public float FloorAt(float angle, out bool tough)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            int best = NZ;
            tough = false;
            for (int o = 0; o < Off.Length; o++)
                {
                    float x = (c * High[o] - s * Off[o] - Low.x) / Cell, y = (s * High[o] + c * Off[o] - Low.y) / Cell;
                    if (x < 0f || y < 0f || x >= NX - 1 || y >= NY - 1) continue;
                    for (int k = 0; k < best; k++)
                        if (Flat(x, y, k) > 0f) { best = k; tough = (flag[I((int)(x + 0.5f), (int)(y + 0.5f), k)] & Tough) != 0; break; }
                }
            return best >= NZ ? float.PositiveInfinity : Low.z + best * Cell;
        }

        readonly int[] knownAt = new int[Angles], shots = new int[Angles];
        readonly float[] floors = new float[Angles];

        /// <summary>How many shots of the weakest laser it still takes to fly through at this angle, and how deep the hole is now.</summary>
        public int ShotsLeft(float angle, out float floor)
        {
            int a = Mathf.RoundToInt(Mathf.Repeat(angle, Tunnel.TwoPi) / Tunnel.TwoPi * Angles) % Angles;
            if (knownAt[a] != Version)
            {
                knownAt[a] = Version;
                Count(a * Tunnel.TwoPi / Angles, a);
            }
            floor = floors[a];
            return shots[a];
        }

        void Count(float angle, int a)
        {
            floors[a] = FloorAt(angle, out bool tough);
            shots[a] = 0;
            if (float.IsInfinity(floors[a])) return;
            // Down the middle and both sides: on from the floor by what each shot takes, until there is nothing more behind it.
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle), end = floors[a];
            for (int o = 0; o < Off.Length; o++)
                {
                    float x = (c * High[o] - s * Off[o] - Low.x) / Cell, y = (s * High[o] + c * Off[o] - Low.y) / Cell;
                    if (x < 0f || y < 0f || x >= NX - 1 || y >= NY - 1) continue;
                    for (int k = NZ - 1; k >= 0; k--) if (Flat(x, y, k) > 0f) { end = Mathf.Max(end, Low.z + (k + 1) * Cell); break; }
                }
            float z = floors[a];
            while (z < end + Dome && shots[a] < 40)
            {
                shots[a]++;
                z += tough ? Shape.Stubborn : Shape.Soft;
                int k = Mathf.Clamp((int)((z - Low.z) / Cell), 0, NZ - 1);
                tough = false;
                for (int o = 0; o < 3 && !tough; o++)
                {
                    int x = Mathf.Clamp((int)((c * 8f - s * Off[o] - Low.x) / Cell + 0.5f), 0, NX - 1), y = Mathf.Clamp((int)((s * 8f + c * Off[o] - Low.y) / Cell + 0.5f), 0, NY - 1);
                    tough = (flag[I(x, y, k)] & Tough) != 0 && d[I(x, y, k)] > 0f;
                }
            }
        }

        // ---------------------------------------------------------------- taking it away

        const float Other = 0.72f, Dome = 0.35f;       // how far apart the ship's line and a gun's are; how much shallower a hole's floor is at its edge than in its middle

        /// <summary>
        /// A shot fired along this angle struck here. It breaks the matter from there out to the ship's own track, and drives the hole
        /// at the track on from the floor it had: so each shot is worth the same however far off it was fired and whichever way the
        /// rail was bending. Returns how deep that floor is now; infinity when the way is open.
        /// </summary>
        public float Bore(Vector3 hit, float angle, float power, bool fuse)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle), lx = c * Track, ly = s * Track;
            float floor = FloorAt(angle, out bool tough);
            bool open = float.IsInfinity(floor);
            float to = open ? hit.z + 0.7f : floor + (tough ? Shape.Stubborn : Shape.Soft) * power;
            float wx = lx - hit.x, wy = ly - hit.y, len = Mathf.Max(0.01f, wx * wx + wy * wy);
            float reach = Wide + 1.2f;
            int x0 = Node(Mathf.Min(hit.x, lx) - reach, Low.x, NX), x1 = Node(Mathf.Max(hit.x, lx) + reach, Low.x, NX);
            int y0 = Node(Mathf.Min(hit.y, ly) - reach, Low.y, NY), y1 = Node(Mathf.Max(hit.y, ly) + reach, Low.y, NY);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = Low.x + x * Cell, py = Low.y + y * Cell, ax = px - lx, ay = py - ly, lane = Mathf.Sqrt(ax * ax + ay * ay);
                    float t = Mathf.Clamp01(((px - hit.x) * wx + (py - hit.y) * wy) / len), qx = px - hit.x - wx * t, qy = py - hit.y - wy * t, crack = Mathf.Sqrt(qx * qx + qy * qy);
                    float crackWide = Mathf.Lerp(0.85f, 1.5f, t), crackTo = Mathf.Lerp(hit.z + 0.8f, to, t * t);
                    if (lane > reach && crack > crackWide + 1.2f) continue;
                    float rough = 0.24f * Noise(px * 0.9f, py * 0.9f, to * 0.6f), dome = to - Dome * (lane * lane) / (Wide * Wide);
                    int i = I(x, y, 0);
                    for (int z = 0; z < NZ; z++, i += NX * NY)
                    {
                        if (d[i] <= -1f) continue;
                        float pz = Low.z + z * Cell;
                        float v = Mathf.Max(crack - crackWide + rough, pz - crackTo);
                        if (!open) v = Mathf.Min(v, Mathf.Max(lane - Wide + rough, pz - dome));
                        Take(i, v, fuse);
                    }
                    if (lane < Wide) for (int z = 0, j = I(x, y, 0); z < NZ; z++, j += NX * NY) flag[j] |= Bored;
                }
            floor = FloorAt(angle, out _);
            // Once a shot is through, what still clings to the sides of the hole goes with it, as far as the other gun's line: no sliver
            // is left that nobody could see, and the two guns need not each finish a hole of their own.
            if (float.IsInfinity(floor))
            {
                reach += Other;
                for (int y = Node(ly - reach, Low.y, NY), yn = Node(ly + reach, Low.y, NY); y <= yn; y++)
                    for (int x = Node(lx - reach, Low.x, NX), xn = Node(lx + reach, Low.x, NX); x <= xn; x++)
                    {
                        float px = Low.x + x * Cell, py = Low.y + y * Cell, v = Mathf.Sqrt((px - lx) * (px - lx) + (py - ly) * (py - ly)) - Wide - Other + 0.24f * Noise(px * 0.9f, py * 0.9f, 7f);
                        if (v < 1f) for (int z = 0, i = I(x, y, 0); z < NZ; z++, i += NX * NY) if (d[i] > -1f) Take(i, v, fuse);
                    }
                x0 = Mathf.Min(x0, Node(lx - reach, Low.x, NX)); x1 = Mathf.Max(x1, Node(lx + reach, Low.x, NX));
                y0 = Mathf.Min(y0, Node(ly - reach, Low.y, NY)); y1 = Mathf.Max(y1, Node(ly + reach, Low.y, NY));
            }
            Taken(x0, x1, y0, y1);
            return floor;
        }

        /// <summary>A ball of it gone, as an explosion does. False when there was nothing there.</summary>
        public bool Burst(Vector3 at, float radius, bool fuse)
        {
            float reach = radius + 1.2f;
            int x0 = Node(at.x - reach, Low.x, NX), x1 = Node(at.x + reach, Low.x, NX), y0 = Node(at.y - reach, Low.y, NY), y1 = Node(at.y + reach, Low.y, NY);
            int z0 = Node(at.z - reach, Low.z, NZ), z1 = Node(at.z + reach, Low.z, NZ);
            bool any = false;
            for (int z = z0; z <= z1; z++)
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int i = I(x, y, z);
                        if (d[i] <= -1f) continue;
                        Vector3 p = At(x, y, z);
                        float v = (p - at).magnitude - radius + 0.5f * Noise(p.x * 0.9f, p.y * 0.9f, p.z * 0.9f);
                        any |= v < 0f && d[i] > 0f;
                        Take(i, v, fuse);
                    }
            if (any) Taken(x0, x1, y0, y1);
            return any;
        }

        static int Node(float at, float low, int n) => Mathf.Clamp(Mathf.RoundToInt((at - low) / Cell), 0, n - 1);

        void Take(int i, float v, bool fuse)
        {
            if (v > 1f) return;
            if (d[i] > 0f && v < 0.9f) flag[i] = (byte)((flag[i] | Cut | (fuse ? Fused : 0)) & ~(fuse ? 0 : Fused));
            if (v < 0f) v *= 3f;        // well and truly gone, so that what settles beside it doesn't draw the edge back in
            if (v < d[i]) d[i] = Mathf.Max(v, -1f);
            if (Shape.Of == DigShape.Grain.Sand) Wake(i);
        }

        void Taken(int x0, int x1, int y0, int y1)
        {
            Version++;
            askAgain = true;
            Mark(x0, x1, y0, y1, 2);
        }

        void Mark(int x0, int x1, int y0, int y1, byte how)
        {
            int a = Mathf.Max(0, x0 - 1) / Block, b = Mathf.Min(BlocksX - 1, (x1 + 1) / Block), e = Mathf.Max(0, y0 - 1) / Block, f = Mathf.Min(BlocksY - 1, (y1 + 1) / Block);
            for (int y = e; y <= f; y++) for (int x = a; x <= b; x++) if (Dirty[x + y * BlocksX] < how) Dirty[x + y * BlocksX] = how;
        }

        // ---------------------------------------------------------------- sand runs

        const int MostWaiting = 16384;
        readonly int[] waiting = new int[MostWaiting];
        int slumpFrom, slumpTo, coin;
        public bool Running => slumpFrom != slumpTo;

        void Wake(int i)
        {
            if (d[i] <= 0f || (flag[i] & (Waiting | Held)) != 0) return;
            int next = (slumpTo + 1) % MostWaiting;
            if (next == slumpFrom) return;
            flag[i] |= Waiting;
            waiting[slumpTo] = i;
            slumpTo = next;
        }

        /// <summary>
        /// Look at so many grains that may have lost their footing, and let up to that many fall one step: down, or down to one side.
        /// What would run into a hole or out past the drift's own thickness pours away, so nothing dug is ever filled again. Returns
        /// how many poured away, and where the last of them was.
        /// </summary>
        public int Slump(int look, int most, out Vector3 at)
        {
            int lost = 0, layer = NX * NY;
            at = Vector3.zero;
            while (look-- > 0 && most > 0 && slumpFrom != slumpTo)
            {
                int i = waiting[slumpFrom];
                slumpFrom = (slumpFrom + 1) % MostWaiting;
                flag[i] &= unchecked((byte)~Waiting);
                if (d[i] <= 0f) continue;
                int z = i / layer, y = (i - z * layer) / NX, x = i - z * layer - y * NX;
                if (x < 1 || y < 2 || z < 1 || x >= NX - 1 || y >= NY - 1 || z >= NZ - 1) continue;
                int to = -1;
                // A roof comes down where nothing beside it bears it, so it closes to an arch and not a shaft.
                if (d[i - NX] <= 0f) { if (d[i - NX - 1] <= 0f && d[i - NX + 1] <= 0f) to = i - NX; }
                else if (Hash(x / 3, y / 3, z / 3) > 0.3f)       // a clod here and there holds, so that no edge is straight
                {
                    coin++;
                    for (int k = 0; k < 4 && to < 0; k++)
                    {
                        int w = (k + coin) & 3, step = w == 0 ? 1 : w == 1 ? -1 : w == 2 ? layer : -layer;
                        if (d[i + step] <= 0f && d[i + step - NX] <= 0f) to = i + step - NX;
                    }
                }
                if (to < 0) continue;
                most--;
                d[i] = -0.4f;
                float tz = Mathf.Abs(Low.z + to / layer * Cell);
                int ty = to % layer / NX, tx = to % layer % NX;
                if ((flag[to] & Bored) != 0 || tz > Shape.Thick * 0.5f - Cell || tx < 1 || tx >= NX - 1 || ty < 1) { lost++; at = At(x, y, z); }
                else
                {
                    d[to] = 0.4f;
                    flag[to] |= Cut;
                    seen[to] = stamp;       // it lies on something: the search under way must not call it loose
                    Wake(to);
                }
                Smooth(i, layer);
                if (tx > 1 && ty > 1 && tx < NX - 2 && ty < NY - 2 && z > 1 && z < NZ - 2) Smooth(to, layer);
                for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int up = i + NX + a + b * layer; if (up < d.Length) Wake(up); }
                Mark(x - 1, x + 1, y - 1, y + 1, 1);
                Version++;
                askAgain = true;
            }
            return lost;
        }

        /// <summary>Loose sand lies smooth: a grain's place and those round it lean toward their neighbours, without any changing from solid to empty.</summary>
        void Smooth(int i, int layer)
        {
            Lean(i, layer); Lean(i - 1, layer); Lean(i + 1, layer); Lean(i - NX, layer); Lean(i + NX, layer); Lean(i - layer, layer); Lean(i + layer, layer);
        }

        void Lean(int i, int layer)
        {
            if (i < layer || i >= NX * NY * (NZ - 1) || (flag[i] & Bored) != 0) return;
            float was = d[i], v = 0.4f * was + 0.1f * (d[i - 1] + d[i + 1] + d[i - NX] + d[i + NX] + d[i - layer] + d[i + layer]);
            d[i] = was > 0f ? Mathf.Max(v, 0.04f) : Mathf.Min(v, -0.04f);
        }

        // ---------------------------------------------------------------- nothing floats

        int stamp, head, tail, sown;
        bool flooding, askAgain;
        public bool Searching => flooding;

        /// <summary>
        /// Goes on with the search for what still hangs on to the ground or the walls, so many cells at a time, and starts again when more
        /// has been dug since. True when a search has just ended with something left hanging on nothing: see <see cref="Loose"/>.
        /// </summary>
        public bool Search(int cells)
        {
            int layer = NX * NY, all = layer * NZ;
            if (!flooding)
            {
                if (!askAgain) return false;
                askAgain = false;
                flooding = true;
                stamp++;
                head = tail = sown = 0;
            }
            // Everything that is held is where it starts from.
            for (int n = 0; sown < all && n < cells * 4; n++, sown++)
                if (d[sown] > 0f && (flag[sown] & Held) != 0 && seen[sown] != stamp) { seen[sown] = stamp; list[tail++] = sown; }
            while (head < tail && cells-- > 0)
            {
                int i = list[head++];       // the grid's rim is always empty, so there is a neighbour on every side
                Reach(i - 1); Reach(i + 1); Reach(i - NX); Reach(i + NX); Reach(i - layer); Reach(i + layer);
            }
            if (sown < all || head < tail) return false;
            flooding = false;
            for (int i = 0; i < all; i++) if (d[i] > 0f && seen[i] != stamp) return true;
            return false;
        }

        void Reach(int i)
        {
            if (d[i] <= 0f || seen[i] == stamp) return;
            seen[i] = stamp;
            list[tail++] = i;
        }

        /// <summary>Takes what hangs on nothing out of one block, into a copy of its own to be drawn from. Returns how many cells it was.</summary>
        public int Loose(int bx, int by, DigField into, out Vector3 middle)
        {
            int count = 0, x0 = bx * Block, x1 = Mathf.Min(NX - 1, x0 + Block), y0 = by * Block, y1 = Mathf.Min(NY - 1, y0 + Block);
            middle = Vector3.zero;
            for (int z = 0; z < NZ; z++)
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        int i = I(x, y, z);
                        if (d[i] <= 0f || seen[i] == stamp) continue;
                        if (count == 0 && into != null) into.Empty(this);
                        if (into != null) { into.d[i] = d[i]; into.flag[i] = flag[i]; }
                        middle += At(x, y, z);
                        d[i] = -0.4f;
                        count++;
                    }
            if (count == 0) return 0;
            middle /= count;
            Version++;
            Mark(x0, x1, y0, y1, 1);
            return count;
        }

        void Empty(DigField like)
        {
            NX = like.NX; NY = like.NY; NZ = like.NZ; Low = like.Low; BlocksX = like.BlocksX; BlocksY = like.BlocksY; Shape = like.Shape;
            for (int i = 0, n = NX * NY * NZ; i < n; i++) d[i] = -1f;
        }

        // ---------------------------------------------------------------- drawing it

        // One set for all: only one block is ever being drawn.
        public static readonly Vector3[] V = new Vector3[MostV], N = new Vector3[MostV];
        public static readonly int[] T = new int[MostT];
        /// <summary>Corners used, and where in T each skin's faces start: as it was, fresh cut, hard, fused; then the end.</summary>
        public static int Verts;
        public static readonly int[] Start = new int[Skins + 1];
        static readonly int[][] lists = { new int[MostT], new int[MostT], new int[MostT], new int[MostT] };
        static readonly int[] used = new int[Skins], corner = new int[(Block + 3) * (Block + 3) * MostZ];
        static readonly Vector3[] point = new Vector3[corner.Length], lean = new Vector3[corner.Length];

        /// <summary>Draws a block into V, N, T: flat faces for rock and ice, soft ones for sand. more: a cell further on every side.</summary>
        public void Draw(int bx, int by, bool more)
        {
            int o = more ? 1 : 0, x0 = bx * Block - o, y0 = by * Block - o, x1 = Mathf.Min(NX - 1, bx * Block + Block + o), y1 = Mathf.Min(NY - 1, by * Block + Block + o);
            x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0);
            bool soft = Shape.Of == DigShape.Grain.Sand;
            int cx0 = Mathf.Max(0, x0 - 1), cy0 = Mathf.Max(0, y0 - 1), wide = x1 - cx0, layer = wide * (y1 - cy0), up = NX * NY;
            Verts = 0;
            for (int i = 0; i < Skins; i++) used[i] = 0;
            for (int z = 0; z < NZ - 1; z++)
            {
                // One point to a cell, for the row before the block too: its faces lean on them, and the next block finds the same ones.
                int c = layer * z;
                for (int y = cy0; y < y1; y++)
                    for (int x = cx0, i = I(x, y, z); x < x1; x++, i++, c++)
                    {
                        float a0 = d[i], a1 = d[i + 1], a2 = d[i + NX], a3 = d[i + NX + 1], a4 = d[i + up], a5 = d[i + up + 1], a6 = d[i + up + NX], a7 = d[i + up + NX + 1];
                        int inside = (a0 > 0f ? 1 : 0) + (a1 > 0f ? 1 : 0) + (a2 > 0f ? 1 : 0) + (a3 > 0f ? 1 : 0) + (a4 > 0f ? 1 : 0) + (a5 > 0f ? 1 : 0) + (a6 > 0f ? 1 : 0) + (a7 > 0f ? 1 : 0);
                        corner[c] = -1;
                        if (inside == 0 || inside == 8) continue;
                        float px = 0f, py = 0f, pz = 0f;
                        int n = 0;
                        if (a0 > 0f != a1 > 0f) { px += a0 / (a0 - a1); n++; }
                        if (a2 > 0f != a3 > 0f) { px += a2 / (a2 - a3); py += 1f; n++; }
                        if (a4 > 0f != a5 > 0f) { px += a4 / (a4 - a5); pz += 1f; n++; }
                        if (a6 > 0f != a7 > 0f) { px += a6 / (a6 - a7); py += 1f; pz += 1f; n++; }
                        if (a0 > 0f != a2 > 0f) { py += a0 / (a0 - a2); n++; }
                        if (a1 > 0f != a3 > 0f) { py += a1 / (a1 - a3); px += 1f; n++; }
                        if (a4 > 0f != a6 > 0f) { py += a4 / (a4 - a6); pz += 1f; n++; }
                        if (a5 > 0f != a7 > 0f) { py += a5 / (a5 - a7); px += 1f; pz += 1f; n++; }
                        if (a0 > 0f != a4 > 0f) { pz += a0 / (a0 - a4); n++; }
                        if (a1 > 0f != a5 > 0f) { pz += a1 / (a1 - a5); px += 1f; n++; }
                        if (a2 > 0f != a6 > 0f) { pz += a2 / (a2 - a6); py += 1f; n++; }
                        if (a3 > 0f != a7 > 0f) { pz += a3 / (a3 - a7); px += 1f; py += 1f; n++; }
                        float k = Cell / n;
                        point[c] = new Vector3(Low.x + x * Cell + px * k, Low.y + y * Cell + py * k, Low.z + z * Cell + pz * k);
                        corner[c] = -2;     // there, not yet used
                        if (soft) lean[c] = new Vector3(a0 + a2 + a4 + a6 - a1 - a3 - a5 - a7, a0 + a1 + a4 + a5 - a2 - a3 - a6 - a7, a0 + a1 + a2 + a3 - a4 - a5 - a6 - a7).normalized;
                    }
            }
            // A face where the surface crosses an edge between two grid points; the four cells round that edge are its corners.
            for (int z = 0; z < NZ - 1; z++)
                for (int y = y0; y < y1; y++)
                    for (int x = x0, i = I(x, y, z); x < x1; x++, i++)
                    {
                        bool here = d[i] > 0f;
                        int c = (x - cx0) + wide * (y - cy0) + layer * z;
                        if (y > cy0 && z > 0 && here != d[i + 1] > 0f) Face(c, c - wide, c - wide - layer, c - layer, here, here ? i : i + 1, soft);
                        if (x > cx0 && z > 0 && here != d[i + NX] > 0f) Face(c, c - layer, c - layer - 1, c - 1, here, here ? i : i + NX, soft);
                        if (x > cx0 && y > cy0 && here != d[i + up] > 0f) Face(c, c - 1, c - 1 - wide, c - wide, here, here ? i : i + up, soft);
                    }
            int at = 0;
            for (int i = 0; i < Skins; i++)
            {
                Start[i] = at;
                Array.Copy(lists[i], 0, T, at, used[i]);
                at += used[i];
            }
            Start[Skins] = at;
        }

        void Face(int a, int b, int c, int e, bool forward, int solid, bool soft)
        {
            if (Verts + 4 > MostV || used[0] + used[1] + used[2] + used[3] + 6 > MostT) return;
            byte f = flag[solid];
            int skin = (f & Fused) != 0 ? 3 : (f & Tough) != 0 ? 2 : (f & Cut) != 0 ? 1 : 0;
            if (!forward) { int s = b; b = e; e = s; }
            int va, vb, vc, ve;
            if (soft) { va = Shared(a); vb = Shared(b); vc = Shared(c); ve = Shared(e); }
            else
            {
                Vector3 n = Vector3.Cross(point[c] - point[a], point[e] - point[b]).normalized;
                va = Own(a, n); vb = Own(b, n); vc = Own(c, n); ve = Own(e, n);
            }
            int[] t = lists[skin];
            int at = used[skin];
            t[at] = va; t[at + 1] = vb; t[at + 2] = vc; t[at + 3] = va; t[at + 4] = vc; t[at + 5] = ve;
            used[skin] = at + 6;
        }

        static int Own(int c, Vector3 n) { V[Verts] = point[c]; N[Verts] = n; return Verts++; }

        static int Shared(int c)
        {
            if (corner[c] >= 0) return corner[c];
            V[Verts] = point[c]; N[Verts] = lean[c];
            return corner[c] = Verts++;
        }
    }
}
