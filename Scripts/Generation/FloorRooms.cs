using System;
using System.Collections.Generic;
using System.Linq;
using RoomInVR.Planning;
using UnityEngine;

namespace RoomInVR.Generation
{
    /// <summary>
    /// Splits the floor into rooms, so every room can get its own floor covering.
    /// A grid over the floor is flooded from free cells; cells under walls (door openings included)
    /// stop the flood, so walls separate rooms. Wall cells then join a neighboring room, so the room
    /// floors cover the whole floor and meet under the walls, where the seams are not visible.
    /// </summary>
    public static class FloorRooms
    {
        const float CellSize = 0.1f;
        const int NoRoom = -1;

        /// <summary>The top faces of all rooms (x/z polygons, counter-clockwise), one list per room.</summary>
        public static List<List<List<Vector2>>> Split(IReadOnlyList<Vector2> floor, IReadOnlyList<List<Vector2>> walls)
        {
            var min = new Vector2(floor.Min(p => p.x), floor.Min(p => p.y));
            var max = new Vector2(floor.Max(p => p.x), floor.Max(p => p.y));
            int columns = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / CellSize));
            int rows = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / CellSize));

            var pieces = new List<Vector2>[columns, rows]; // part of the floor inside the cell (null = outside)
            var full = new bool[columns, rows];
            var blocked = new bool[columns, rows];
            for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                {
                    var cell = CellCorners(min, x, z);
                    full[x, z] = cell.All(corner => FloorPlanModel.Contains(floor, corner)) &&
                                 FloorPlanModel.Contains(floor, min + new Vector2(x + .5f, z + .5f) * CellSize);
                    pieces[x, z] = full[x, z] ? cell : ClipToCell(floor, min, x, z);
                    blocked[x, z] = pieces[x, z] != null && SamplePoints(min, x, z).Any(p => walls.Any(wall => FloorPlanModel.Contains(wall, p)));
                }

            var room = FloodRooms(pieces, blocked, columns, rows, out int roomCount);
            var result = Enumerable.Range(0, Mathf.Max(1, roomCount)).Select(_ => new List<List<Vector2>>()).ToList();
            for (int z = 0; z < rows; z++)
                for (int x = 0; x < columns; x++)
                {
                    if (pieces[x, z] == null) continue;
                    int id = Mathf.Max(room[x, z], 0);
                    if (!full[x, z]) { result[id].Add(pieces[x, z]); continue; }
                    // Merge a run of full cells of the same room into one rectangle (fewer triangles).
                    int end = x;
                    while (end + 1 < columns && full[end + 1, z] && Mathf.Max(room[end + 1, z], 0) == id) end++;
                    result[id].Add(Rectangle(min + new Vector2(x, z) * CellSize, min + new Vector2(end + 1, z + 1) * CellSize));
                    x = end;
                }
            return result.Where(faces => faces.Count > 0).ToList();
        }

        /// <summary>Numbers the rooms: free cells connected without crossing a wall form one room.</summary>
        static int[,] FloodRooms(List<Vector2>[,] pieces, bool[,] blocked, int columns, int rows, out int roomCount)
        {
            var room = new int[columns, rows];
            for (int x = 0; x < columns; x++) for (int z = 0; z < rows; z++) room[x, z] = NoRoom;
            roomCount = 0;
            var queue = new Queue<Vector2Int>();
            for (int z = 0; z < rows; z++)
                for (int x = 0; x < columns; x++)
                {
                    if (pieces[x, z] == null || blocked[x, z] || room[x, z] != NoRoom) continue;
                    room[x, z] = roomCount;
                    queue.Enqueue(new Vector2Int(x, z));
                    Spread(queue, room, cell => pieces[cell.x, cell.y] != null && !blocked[cell.x, cell.y]);
                    roomCount++;
                }

            // Cells under walls join the room next to them (seeded from all room cells at once).
            for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                    if (room[x, z] != NoRoom) queue.Enqueue(new Vector2Int(x, z));
            Spread(queue, room, cell => pieces[cell.x, cell.y] != null);
            return room;
        }

        /// <summary>Breadth-first flood: unassigned neighbors that pass the test get the room of the cell they are reached from.</summary>
        static void Spread(Queue<Vector2Int> queue, int[,] room, Func<Vector2Int, bool> canEnter)
        {
            int columns = room.GetLength(0), rows = room.GetLength(1);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var step in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var next = cell + step;
                    if (next.x < 0 || next.y < 0 || next.x >= columns || next.y >= rows) continue;
                    if (room[next.x, next.y] != NoRoom || !canEnter(next)) continue;
                    room[next.x, next.y] = room[cell.x, cell.y];
                    queue.Enqueue(next);
                }
            }
        }

        static List<Vector2> CellCorners(Vector2 min, int x, int z) =>
            Rectangle(min + new Vector2(x, z) * CellSize, min + new Vector2(x + 1, z + 1) * CellSize);

        static List<Vector2> Rectangle(Vector2 from, Vector2 to) =>
            new() { from, new Vector2(to.x, from.y), to, new Vector2(from.x, to.y) };

        /// <summary>Center and corners (slightly inside), so even walls as thin as a cell block it.</summary>
        static IEnumerable<Vector2> SamplePoints(Vector2 min, int x, int z)
        {
            yield return min + new Vector2(x + .5f, z + .5f) * CellSize;
            foreach (var corner in new[] { new Vector2(.1f, .1f), new Vector2(.9f, .1f), new Vector2(.9f, .9f), new Vector2(.1f, .9f) })
                yield return min + (new Vector2(x, z) + corner) * CellSize;
        }

        /// <summary>The part of the floor polygon inside a cell (Sutherland-Hodgman clipping), or null if none.</summary>
        static List<Vector2> ClipToCell(IReadOnlyList<Vector2> floor, Vector2 min, int x, int z)
        {
            var from = min + new Vector2(x, z) * CellSize;
            var to = from + Vector2.one * CellSize;
            var points = floor.ToList();
            points = Clip(points, p => p.x - from.x);
            points = Clip(points, p => to.x - p.x);
            points = Clip(points, p => p.y - from.y);
            points = Clip(points, p => to.y - p.y);
            if (points.Count < 3) return null;
            try { return FloorPlanGeometry.CleanPolygon(points); }
            catch (InvalidOperationException) { return null; } // only a sliver of the floor touches this cell
        }

        /// <summary>Keeps the part of the polygon where inside(p) >= 0.</summary>
        static List<Vector2> Clip(List<Vector2> polygon, Func<Vector2, float> inside)
        {
            var result = new List<Vector2>();
            for (int i = 0; i < polygon.Count; i++)
            {
                var a = polygon[i]; var b = polygon[(i + 1) % polygon.Count];
                float da = inside(a), db = inside(b);
                if (da >= 0) result.Add(a);
                if (da >= 0 != db >= 0) result.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            return result;
        }
    }
}
