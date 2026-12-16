using RoomInVR.Placement;
using UnityEngine;
using UnityEngine.UI;

namespace RoomInVR.Lighting
{
    /// <summary>The settings bar on the light page of the hand menu: evening mode and "all lamps off".</summary>
    [DisallowMultipleComponent]
    public class LightingMenuControls : MonoBehaviour
    {
        [Tooltip("Empty = found in the scene.")]
        [SerializeField] RoomLighting lighting;
        [SerializeField] ToggleSwitch eveningSwitch;
        [SerializeField] Button allOffButton;

        void Awake()
        {
            if (!lighting) lighting = FindAnyObjectByType<RoomLighting>();
            eveningSwitch.SetOnClick(() => { if (lighting) lighting.SetEveningMode(!lighting.EveningMode); });
            allOffButton.onClick.AddListener(LampLight.AllOff);
        }

        void OnEnable()
        {
            if (lighting) lighting.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (lighting) lighting.Changed -= Refresh;
        }

        void Refresh() => eveningSwitch.SetOn(lighting && lighting.EveningMode);
    }
}
