using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoomInVR.Planning
{
    public class PlanNumberField : InputField
    {
        public FloorPlanEditor editor;
        // Die Panel-Tastatur ist auch auf der Quest ohne native Bildschirmtastatur bedienbar.
        public override void OnSelect(BaseEventData data) => editor.FocusNumber(this);
        public override void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) editor.FocusNumber(this);
        }
    }
}
