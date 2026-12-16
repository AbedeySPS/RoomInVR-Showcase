using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace RoomInVR
{
    public class QuestSceneControls : MonoBehaviour
    {
        [SerializeField] XROrigin origin;
        [SerializeField] Transform startPoint;
        [SerializeField] Text status;
        [SerializeField] Generation.FloorPlanGenerator generator;
        bool resetWasDown;
        int testClicks;
        public float EyeHeight => origin.CameraInOriginSpaceHeight;

        void Start() => ResetToStart();

        void Update()
        {
            // Pressing the left stick resets. The left menu button opens the furniture menu (HandMenuPanel).
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            bool resetDown = left.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool down) && down;
            bool resetPressed = resetDown && !resetWasDown;
            if (resetPressed && generator && generator.IsVisiting)
                generator.ReturnToEditor();
            else if (resetPressed || origin.transform.position.y < -1f)
                ResetToStart();
            resetWasDown = resetDown;
        }

        public void ResetToStart()
        {
            if (!origin || !origin.Camera || !startPoint || !status)
            {
                Debug.LogError("Quest-Szene: XR Origin, Kamera, Startpunkt oder Statustext fehlt.", this);
                enabled = false;
                return;
            }

            var controller = origin.GetComponent<CharacterController>();
            bool wasEnabled = controller && controller.enabled;
            if (controller) controller.enabled = false;
            // Die reale Kopfposition ausgleichen und die getrackte Augenhöhe erhalten.
            bool visiting = generator && generator.IsVisiting;
            origin.MatchOriginUpCameraForward(Vector3.up, visiting ? generator.VisitForward : startPoint.forward);
            origin.MoveCameraToWorldLocation((visiting ? generator.VisitStart : startPoint.position) + Vector3.up * origin.CameraInOriginSpaceHeight);
            if (controller) controller.enabled = wasEnabled;
            Physics.SyncTransforms();
            status.text = "Am Startpunkt";
        }

        public void TestInput()
        {
            testClicks++;
            status.text = $"UI-Eingabe erkannt: {testClicks}";
        }
    }
}
