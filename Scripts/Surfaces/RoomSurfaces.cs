using System.Collections.Generic;
using RoomInVR.Generation;
using UnityEngine;

namespace RoomInVR.Surfaces
{
    /// <summary>
    /// Owns the finishes of the room: paints surfaces and remembers what each one got (by its id),
    /// so the walls keep their colors when the floor plan is generated again.
    /// Also makes the floor, walls and ceiling of every generated floor paintable; the ceiling takes the wall finish
    /// from "apply to all" until it is painted on its own.
    /// </summary>
    public class RoomSurfaces : MonoBehaviour
    {
        [Tooltip("Empty = found in the scene. Optional: without it only hand-placed surfaces can be painted.")]
        [SerializeField] FloorPlanGenerator generator;

        readonly Dictionary<string, SurfaceFinish> finishById = new();
        readonly Dictionary<SurfaceKind, SurfaceFinish> finishForAll = new(); // from "apply to all", for new surfaces too

        void Awake()
        {
            if (!generator) generator = FindAnyObjectByType<FloorPlanGenerator>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            if (generator) generator.Generated += OnFloorGenerated;
        }

        void OnDisable()
        {
            if (generator) generator.Generated -= OnFloorGenerated;
        }

        /// <summary>Paints one slot of a surface (e.g. one side of a wall, or one room of the floor).</summary>
        public void Paint(PaintableSurface surface, int slot, SurfaceFinish finish)
        {
            finishById[surface.SlotId(slot)] = finish;
            surface.Apply(finish, slot);
        }

        /// <summary>Paints every surface of one kind (e.g. all walls, both sides), also ones generated later.</summary>
        public void PaintAll(SurfaceKind kind, SurfaceFinish finish)
        {
            if (!finish.CanBeUsedOn(kind)) return;
            foreach (var surface in FindObjectsByType<PaintableSurface>(FindObjectsInactive.Include))
            {
                if (surface.Kind != kind) continue;
                for (int slot = 0; slot < surface.SlotCount; slot++)
                {
                    finishById.Remove(surface.SlotId(slot));
                    surface.Apply(finish, slot);
                }
            }
            finishForAll[kind] = finish;
            // Die Decke trägt die Wandfarbe mit, solange sie nicht eigens gestrichen wurde.
            if (kind == SurfaceKind.Wall && CeilingFollowsWalls && finish.CanBeUsedOn(SurfaceKind.Ceiling))
                foreach (var surface in FindObjectsByType<PaintableSurface>(FindObjectsInactive.Include))
                    if (surface.Kind == SurfaceKind.Ceiling)
                        for (int slot = 0; slot < surface.SlotCount; slot++) surface.Apply(finish, slot);
        }

        /// <summary>Slots painted on their own, by slot id (see <see cref="PaintableSurface.SlotId"/>). For saving.</summary>
        public IEnumerable<(string slotId, SurfaceFinish finish)> PaintedSlots
        {
            get { foreach (var pair in finishById) yield return (pair.Key, pair.Value); }
        }

        /// <summary>Finishes from "apply to all", by kind. For saving.</summary>
        public IEnumerable<(SurfaceKind kind, SurfaceFinish finish)> PaintedKinds
        {
            get { foreach (var pair in finishForAll) yield return (pair.Key, pair.Value); }
        }

        /// <summary>
        /// Replaces everything that was painted with a saved state, e.g. when a room is loaded.
        /// Surfaces that exist already get the restored finish or, without one, their look from before painting;
        /// surfaces generated later pick it up as usual. Returns how many entries were usable.
        /// </summary>
        public int Restore(IEnumerable<(string slotId, SurfaceFinish finish)> slots, IEnumerable<(SurfaceKind kind, SurfaceFinish finish)> kinds)
        {
            finishById.Clear();
            finishForAll.Clear();
            int restored = 0;
            foreach (var (slotId, finish) in slots)
                if (!string.IsNullOrEmpty(slotId) && finish && finish.IsValid) { finishById[slotId] = finish; restored++; }
            foreach (var (kind, finish) in kinds)
                if ((kind is SurfaceKind.Floor or SurfaceKind.Wall or SurfaceKind.Ceiling) && finish && finish.IsValid && finish.CanBeUsedOn(kind))
                { finishForAll[kind] = finish; restored++; }

            foreach (var surface in FindObjectsByType<PaintableSurface>(FindObjectsInactive.Include))
                for (int slot = 0; slot < surface.SlotCount; slot++)
                    if (TryFinishFor(surface, slot, out var finish)) surface.Apply(finish, slot);
                    else surface.ResetSlot(slot);
            return restored;
        }

        bool CeilingFollowsWalls => !finishForAll.ContainsKey(SurfaceKind.Ceiling) && !finishById.ContainsKey(FloorPlanGenerator.CeilingId);

        bool TryFinishFor(PaintableSurface surface, int slot, out SurfaceFinish finish)
        {
            if (finishById.TryGetValue(surface.SlotId(slot), out finish) || finishForAll.TryGetValue(surface.Kind, out finish)) return true;
            return surface.Kind == SurfaceKind.Ceiling && CeilingFollowsWalls &&
                finishForAll.TryGetValue(SurfaceKind.Wall, out finish) && finish.CanBeUsedOn(SurfaceKind.Ceiling);
        }

        void OnFloorGenerated(GameObject floor)
        {
            foreach (var part in floor.GetComponentsInChildren<GeneratedFloorPart>(true))
            {
                SurfaceKind kind = part.Kind switch
                {
                    FloorPartKind.Floor => SurfaceKind.Floor,
                    FloorPartKind.Wall => SurfaceKind.Wall,
                    FloorPartKind.Ceiling => SurfaceKind.Ceiling,
                    _ => SurfaceKind.None, // windows keep their look
                };
                if (kind == SurfaceKind.None) continue;

                var surface = part.gameObject.AddComponent<PaintableSurface>();
                surface.Initialize(kind, part.SourceId);
                for (int slot = 0; slot < surface.SlotCount; slot++)
                    if (TryFinishFor(surface, slot, out var finish))
                        surface.Apply(finish, slot);
            }
        }
    }
}
