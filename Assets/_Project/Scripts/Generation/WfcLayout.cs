using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Scripting.LifecycleManagement;

namespace Dungeon.Generation
{
    public enum ModuleKind
    {
        SmallRoom,
        Passage,
        Hall
    }

    public enum Socket
    {
        None,
        Wall,
        Opening,
        Interior
    }

    public readonly struct ModulePlacement
    {
        public readonly ModuleKind Kind;
        public readonly int Rotation;
        public readonly int AnchorX;
        public readonly int AnchorZ;

        public ModulePlacement(ModuleKind kind, int rotation, int anchorX, int anchorZ)
        {
            Kind = kind;
            Rotation = rotation;
            AnchorX = anchorX;
            AnchorZ = anchorZ;
        }
    }

    [NoAutoStaticsCleanup]
    public static class WfcLayout
    {
        public const int Width = 9;
        public const int Height = 7;
        public const float CellSize = 8f;
        public const int MaxAttempts = 24;
        public const int EntranceX = 1;
        public const int EntranceZ = 3;
        public const int HallAnchorX = 5;
        public const int HallAnchorZ = 2;

        const int DirectionCount = 4;
        const int NodeBudget = 80000;

        static readonly int2[] Deltas = { new int2(1, 0), new int2(0, 1), new int2(-1, 0), new int2(0, -1) };
        static readonly Label[] Labels = BuildLabels();

        public static bool TryGenerate(int seed, List<ModulePlacement> placements)
        {
            placements.Clear();
            for (var attempt = 0; attempt < MaxAttempts; attempt++)
            {
                var rng = new Random(Mix(seed, attempt));
                if (!TryOnce(ref rng, placements))
                    continue;
                if (ReachesHall(placements))
                    return true;
                placements.Clear();
            }

            return false;
        }

        public static int2[] Footprint(ModuleKind kind, int rotation)
        {
            var size = kind == ModuleKind.Hall ? 3 : 1;
            var count = size * size;
            var cells = new int2[count];
            var index = 0;
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    cells[index] = RotateOffset(new int2(x, z), size, rotation);
                    index++;
                }
            }

            return cells;
        }

        public static Socket SocketAt(ModuleKind kind, int rotation, int offsetX, int offsetZ, int direction)
        {
            var size = kind == ModuleKind.Hall ? 3 : 1;
            var unrotated = InverseRotateOffset(new int2(offsetX, offsetZ), size, rotation);
            var localDirection = (direction - rotation + DirectionCount * 4) % DirectionCount;
            return UnrotatedSocket(kind, unrotated.x, unrotated.y, localDirection);
        }

        public static float Clearance(ModuleKind kind)
        {
            return kind == ModuleKind.Hall ? 8f : 2.5f;
        }

        static bool TryOnce(ref Random rng, List<ModulePlacement> placements)
        {
            var domains = CreateDomains();
            if (!ApplyPresets(domains))
                return false;

            var used = 0;
            if (!Search(domains, ref rng, ref used))
                return false;

            Extract(domains, placements);
            return true;
        }

        static List<int>[] CreateDomains()
        {
            var domains = new List<int>[Width * Height];
            for (var z = 0; z < Height; z++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var options = new List<int>();
                    for (var i = 0; i < Labels.Length; i++)
                    {
                        if (Labels[i].Kind == ModuleKind.Hall)
                            continue;
                        if (Fits(x, z, Labels[i]))
                            options.Add(i);
                    }

                    domains[Index(x, z)] = options;
                }
            }

            return domains;
        }

        static bool ApplyPresets(List<int>[] domains)
        {
            if (!Force(domains, EntranceX, EntranceZ, FindLabel(ModuleKind.SmallRoom, 0, 0, 0)))
                return false;

            for (var z = 0; z < 3; z++)
            {
                for (var x = 0; x < 3; x++)
                {
                    if (!Force(domains, HallAnchorX + x, HallAnchorZ + z, FindLabel(ModuleKind.Hall, 0, x, z)))
                        return false;
                }
            }

            for (var i = 0; i < domains.Length; i++)
            {
                if (!Propagate(domains, i))
                    return false;
            }

            return true;
        }

        static bool Force(List<int>[] domains, int x, int z, int label)
        {
            if (label < 0 || x < 0 || z < 0 || x >= Width || z >= Height)
                return false;

            var domain = domains[Index(x, z)];
            domain.Clear();
            domain.Add(label);
            return true;
        }

        static bool Search(List<int>[] domains, ref Random rng, ref int used)
        {
            used++;
            if (used > NodeBudget)
                return false;

            var best = -1;
            var bestCount = int.MaxValue;
            for (var i = 0; i < domains.Length; i++)
            {
                var count = domains[i].Count;
                if (count == 0)
                    return false;
                if (count > 1 && count < bestCount)
                {
                    bestCount = count;
                    best = i;
                }
            }

            if (best < 0)
                return true;

            var order = new List<int>(domains[best]);
            Order(order, ref rng);
            foreach (var choice in order)
            {
                var saved = Clone(domains);
                domains[best].Clear();
                domains[best].Add(choice);
                if (Propagate(domains, best) && Search(domains, ref rng, ref used))
                    return true;
                CopyInto(saved, domains);
            }

            return false;
        }

        static void Order(List<int> options, ref Random rng)
        {
            var keys = new float[options.Count];
            for (var i = 0; i < options.Count; i++)
                keys[i] = rng.NextFloat() / Weight(Labels[options[i]]);

            for (var i = 0; i < options.Count; i++)
            {
                var swap = i;
                for (var j = i + 1; j < options.Count; j++)
                {
                    if (keys[j] < keys[swap])
                        swap = j;
                }

                (options[i], options[swap]) = (options[swap], options[i]);
                (keys[i], keys[swap]) = (keys[swap], keys[i]);
            }
        }

        static float Weight(Label label)
        {
            if (label.Empty)
                return 8f;
            if (label.Kind == ModuleKind.Passage)
                return 5f;
            if (label.Kind == ModuleKind.SmallRoom)
                return 2f;
            return 1f;
        }

        static bool Propagate(List<int>[] domains, int start)
        {
            var queue = new Queue<int>();
            var queued = new bool[domains.Length];
            queue.Enqueue(start);
            queued[start] = true;
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                queued[current] = false;
                var x = current % Width;
                var z = current / Width;
                for (var direction = 0; direction < DirectionCount; direction++)
                {
                    var nextX = x + Deltas[direction].x;
                    var nextZ = z + Deltas[direction].y;
                    if (nextX < 0 || nextZ < 0 || nextX >= Width || nextZ >= Height)
                        continue;

                    var next = Index(nextX, nextZ);
                    if (!Revise(domains, current, next))
                        continue;
                    if (domains[next].Count == 0)
                        return false;
                    if (queued[next])
                        continue;
                    queue.Enqueue(next);
                    queued[next] = true;
                }
            }

            return true;
        }

        static bool Revise(List<int>[] domains, int from, int to)
        {
            var changed = false;
            var options = domains[to];
            for (var i = options.Count - 1; i >= 0; i--)
            {
                var supported = false;
                var candidates = domains[from];
                for (var j = 0; j < candidates.Count; j++)
                {
                    if (Compatible(from, candidates[j], to, options[i]))
                    {
                        supported = true;
                        break;
                    }
                }

                if (supported)
                    continue;
                options.RemoveAt(i);
                changed = true;
            }

            return changed;
        }

        static bool Compatible(int from, int fromLabel, int to, int toLabel)
        {
            var direction = DirectionBetween(from, to);
            var left = Labels[fromLabel];
            var right = Labels[toLabel];
            var leftSocket = left.Sockets[direction];
            var rightSocket = right.Sockets[(direction + 2) % DirectionCount];
            var same = SameModule(from, left, to, right);
            if (leftSocket == Socket.Interior || rightSocket == Socket.Interior)
                return same && leftSocket == Socket.Interior && rightSocket == Socket.Interior;
            if (left.Empty || right.Empty)
                return leftSocket != Socket.Opening && rightSocket != Socket.Opening;
            return (leftSocket == Socket.Opening && rightSocket == Socket.Opening)
                || (leftSocket == Socket.Wall && rightSocket == Socket.Wall);
        }

        static bool SameModule(int from, Label left, int to, Label right)
        {
            if (left.Empty || right.Empty || left.Kind != right.Kind || left.Rotation != right.Rotation)
                return false;

            var fromX = from % Width;
            var fromZ = from / Width;
            var toX = to % Width;
            var toZ = to / Width;
            return fromX - left.OffsetX == toX - right.OffsetX
                && fromZ - left.OffsetZ == toZ - right.OffsetZ;
        }

        static int DirectionBetween(int from, int to)
        {
            var dx = (to % Width) - (from % Width);
            var dz = (to / Width) - (from / Width);
            for (var i = 0; i < DirectionCount; i++)
            {
                if (Deltas[i].x == dx && Deltas[i].y == dz)
                    return i;
            }

            return 0;
        }

        static bool Fits(int x, int z, Label label)
        {
            if (label.Empty)
                return true;

            var size = label.Kind == ModuleKind.Hall ? 3 : 1;
            var anchorX = x - label.OffsetX;
            var anchorZ = z - label.OffsetZ;
            for (var oz = 0; oz < size; oz++)
            {
                for (var ox = 0; ox < size; ox++)
                {
                    var cell = RotateOffset(new int2(ox, oz), size, label.Rotation);
                    var cx = anchorX + cell.x;
                    var cz = anchorZ + cell.y;
                    if (cx < 0 || cz < 0 || cx >= Width || cz >= Height)
                        return false;

                    for (var direction = 0; direction < DirectionCount; direction++)
                    {
                        var socket = SocketAt(label.Kind, label.Rotation, cell.x, cell.y, direction);
                        if (socket != Socket.Opening)
                            continue;
                        var nx = cx + Deltas[direction].x;
                        var nz = cz + Deltas[direction].y;
                        if (nx < 0 || nz < 0 || nx >= Width || nz >= Height)
                            return false;
                    }
                }
            }

            return true;
        }

        static bool ReachesHall(List<ModulePlacement> placements)
        {
            var cells = new Occupant[Width * Height];
            foreach (var placement in placements)
            {
                foreach (var cell in Footprint(placement.Kind, placement.Rotation))
                {
                    var x = placement.AnchorX + cell.x;
                    var z = placement.AnchorZ + cell.y;
                    cells[Index(x, z)] = new Occupant(placement.Kind, placement.Rotation, cell.x, cell.y);
                }
            }

            var seen = new bool[Width * Height];
            var queue = new Queue<int>();
            var start = Index(EntranceX, EntranceZ);
            queue.Enqueue(start);
            seen[start] = true;
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (cells[current].Occupied && cells[current].Kind == ModuleKind.Hall)
                    return true;

                var x = current % Width;
                var z = current / Width;
                for (var direction = 0; direction < DirectionCount; direction++)
                {
                    var nx = x + Deltas[direction].x;
                    var nz = z + Deltas[direction].y;
                    if (nx < 0 || nz < 0 || nx >= Width || nz >= Height)
                        continue;
                    var next = Index(nx, nz);
                    if (seen[next] || !CanWalk(cells, x, z, nx, nz, direction))
                        continue;
                    seen[next] = true;
                    queue.Enqueue(next);
                }
            }

            return false;
        }

        static bool CanWalk(Occupant[] cells, int x, int z, int nx, int nz, int direction)
        {
            var from = cells[Index(x, z)];
            var to = cells[Index(nx, nz)];
            if (!from.Occupied || !to.Occupied)
                return false;

            var left = SocketAt(from.Kind, from.Rotation, from.OffsetX, from.OffsetZ, direction);
            var right = SocketAt(to.Kind, to.Rotation, to.OffsetX, to.OffsetZ, (direction + 2) % DirectionCount);
            if (left == Socket.Interior && right == Socket.Interior)
                return true;
            return left == Socket.Opening && right == Socket.Opening;
        }

        readonly struct Occupant
        {
            public readonly bool Occupied;
            public readonly ModuleKind Kind;
            public readonly int Rotation;
            public readonly int OffsetX;
            public readonly int OffsetZ;

            public Occupant(ModuleKind kind, int rotation, int offsetX, int offsetZ)
            {
                Occupied = true;
                Kind = kind;
                Rotation = rotation;
                OffsetX = offsetX;
                OffsetZ = offsetZ;
            }
        }

        static void Extract(List<int>[] domains, List<ModulePlacement> placements)
        {
            var seen = new HashSet<int>();
            for (var i = 0; i < domains.Length; i++)
            {
                var label = Labels[domains[i][0]];
                if (label.Empty)
                    continue;
                var x = i % Width;
                var z = i / Width;
                var anchorX = x - label.OffsetX;
                var anchorZ = z - label.OffsetZ;
                var key = ((int)label.Kind << 24) | (label.Rotation << 16) | (anchorX << 8) | anchorZ;
                if (!seen.Add(key))
                    continue;
                placements.Add(new ModulePlacement(label.Kind, label.Rotation, anchorX, anchorZ));
            }
        }

        static int FindLabel(ModuleKind kind, int rotation, int offsetX, int offsetZ)
        {
            for (var i = 0; i < Labels.Length; i++)
            {
                var label = Labels[i];
                if (!label.Empty && label.Kind == kind && label.Rotation == rotation && label.OffsetX == offsetX && label.OffsetZ == offsetZ)
                    return i;
            }

            return -1;
        }

        static uint Mix(int seed, int attempt)
        {
            var mixed = (uint)seed + (uint)attempt * 997u;
            return mixed == 0u ? 1u : mixed;
        }

        static List<int>[] Clone(List<int>[] domains)
        {
            var copy = new List<int>[domains.Length];
            for (var i = 0; i < domains.Length; i++)
                copy[i] = new List<int>(domains[i]);
            return copy;
        }

        static void CopyInto(List<int>[] saved, List<int>[] domains)
        {
            for (var i = 0; i < domains.Length; i++)
            {
                domains[i].Clear();
                domains[i].AddRange(saved[i]);
            }
        }

        static int Index(int x, int z)
        {
            return z * Width + x;
        }

        static int2 RotateOffset(int2 offset, int size, int rotation)
        {
            var current = offset;
            for (var i = 0; i < rotation; i++)
            {
                var center = (size - 1) * 0.5f;
                var dx = current.x - center;
                var dz = current.y - center;
                var rotatedX = (int)math.round(center + dz);
                var rotatedZ = (int)math.round(center - dx);
                current = new int2(rotatedX, rotatedZ);
            }

            return current;
        }

        static int2 InverseRotateOffset(int2 offset, int size, int rotation)
        {
            return RotateOffset(offset, size, (4 - (rotation % 4)) % 4);
        }

        static Socket UnrotatedSocket(ModuleKind kind, int x, int z, int direction)
        {
            if (kind == ModuleKind.SmallRoom)
                return direction == 0 ? Socket.Opening : Socket.Wall;
            if (kind == ModuleKind.Passage)
                return direction == 0 || direction == 2 ? Socket.Opening : Socket.Wall;

            var interior = direction switch
            {
                0 => x < 2,
                1 => z < 2,
                2 => x > 0,
                _ => z > 0
            };
            if (interior)
                return Socket.Interior;
            if (direction == 2 && x == 0 && z == 1)
                return Socket.Opening;
            return Socket.Wall;
        }

        static Label[] BuildLabels()
        {
            var labels = new List<Label> { Label.MakeEmpty() };
            AddRotations(labels, ModuleKind.SmallRoom, 1);
            AddRotations(labels, ModuleKind.Passage, 1);
            AddRotations(labels, ModuleKind.Hall, 3);
            return labels.ToArray();
        }

        static void AddRotations(List<Label> labels, ModuleKind kind, int size)
        {
            for (var rotation = 0; rotation < 4; rotation++)
            {
                for (var z = 0; z < size; z++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var offset = RotateOffset(new int2(x, z), size, rotation);
                        var sockets = new Socket[DirectionCount];
                        for (var direction = 0; direction < DirectionCount; direction++)
                            sockets[direction] = SocketAt(kind, rotation, offset.x, offset.y, direction);
                        labels.Add(new Label(kind, rotation, offset.x, offset.y, sockets));
                    }
                }
            }
        }

        readonly struct Label
        {
            public readonly bool Empty;
            public readonly ModuleKind Kind;
            public readonly int Rotation;
            public readonly int OffsetX;
            public readonly int OffsetZ;
            public readonly Socket[] Sockets;

            public Label(ModuleKind kind, int rotation, int offsetX, int offsetZ, Socket[] sockets)
            {
                Empty = false;
                Kind = kind;
                Rotation = rotation;
                OffsetX = offsetX;
                OffsetZ = offsetZ;
                Sockets = sockets;
            }

            public static Label MakeEmpty()
            {
                return new Label(true);
            }

            Label(bool empty)
            {
                Empty = empty;
                Kind = ModuleKind.SmallRoom;
                Rotation = 0;
                OffsetX = 0;
                OffsetZ = 0;
                Sockets = new[] { Socket.None, Socket.None, Socket.None, Socket.None };
            }
        }
    }
}
