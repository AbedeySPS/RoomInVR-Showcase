using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace RoomInVR.Generation
{
    public class GeneratedTeleportArea : TeleportationArea
    {
        public FloorPlanGenerator Generator { get; set; }

        bool SafeHit(RaycastHit hit) => Generator && hit.collider && hit.normal.y > .99f && Generator.CanStandAt(hit.point);

        protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit hit, ref TeleportRequest request) =>
            SafeHit(hit) && base.GenerateTeleportRequest(interactor, hit, ref request);

        public override bool IsSelectableBy(IXRSelectInteractor interactor) => base.IsSelectableBy(interactor) &&
            (!(interactor is XRRayInteractor ray) || (ray.TryGetCurrent3DRaycastHit(out var hit) && SafeHit(hit)));
    }
}
