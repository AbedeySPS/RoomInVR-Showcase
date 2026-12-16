using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RoomInVR.Placement
{
    /// <summary>
    /// An on/off switch (track with a sliding knob), so options look different from normal buttons.
    /// Only shows the state; the owner decides what a click does and calls <see cref="SetOn"/>.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ToggleSwitch : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image track;
        [SerializeField] RectTransform knob;
        [Tooltip("Gap between knob and track edge (UI pixels).")]
        [SerializeField] float knobInset = 4f;
        [SerializeField] Color onColor = new(0.80f, 0.47f, 0.32f, 1f);
        [SerializeField] Color offColor = new(0.33f, 0.31f, 0.29f, 1f);

        public void SetOn(bool on)
        {
            track.color = on ? onColor : offColor;
            float side = on ? 1f : 0f;
            knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(side, 0.5f);
            knob.anchoredPosition = new Vector2(on ? -knobInset : knobInset, 0f);
        }

        public void SetOnClick(UnityAction onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }
    }
}
