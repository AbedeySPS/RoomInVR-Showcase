using UnityEngine;
using UnityEngine.UI;

namespace RoomInVR.Planning
{
    /// <summary>
    /// Macht aus einem Knopf des Grundrisseditors einen Schalter (Beschriftung links, Schiene mit Knopf rechts),
    /// wie im Möbelmenü. Der Editor nutzt altes uGUI ohne runde Grafiken, darum entsteht die runde Form hier im Code.
    /// </summary>
    public class PlanSwitch
    {
        static readonly Color OnColor = new(.12f, .62f, .6f), OffColor = new(.3f, .34f, .37f), KnobColor = new(.93f, .95f, .95f);
        static Sprite roundSprite;
        readonly Image track;
        readonly RectTransform knob;

        public PlanSwitch(Button button)
        {
            var caption = button.GetComponentInChildren<Text>(true);
            if (caption)
            {
                caption.alignment = TextAnchor.MiddleLeft;
                var rect = caption.rectTransform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(14, 0); rect.offsetMax = new Vector2(-76, 0);
            }

            track = CreateImage("Schiene", button.transform, new Vector2(56, 30));
            track.type = Image.Type.Sliced;
            var trackRect = track.rectTransform;
            trackRect.anchorMin = trackRect.anchorMax = trackRect.pivot = new Vector2(1, .5f);
            trackRect.anchoredPosition = new Vector2(-12, 0);

            var knobImage = CreateImage("Knopf", track.transform, new Vector2(22, 22));
            knobImage.color = KnobColor;
            knob = knobImage.rectTransform;
        }

        public void SetOn(bool on)
        {
            track.color = on ? OnColor : OffColor;
            knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(on ? 1 : 0, .5f);
            knob.anchoredPosition = new Vector2(on ? -4 : 4, 0);
        }

        static Image CreateImage(string name, Transform parent, Vector2 size)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = size;
            image.sprite = RoundSprite();
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Weicher Kreis; als 9-Slice auch für die längliche Schiene.</summary>
        static Sprite RoundSprite()
        {
            if (roundSprite) return roundSprite;
            const int size = 64;
            const float radius = size / 2f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(radius, radius));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radius - distance) * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            roundSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0,
                SpriteMeshType.FullRect, Vector4.one * (radius - 1));
            return roundSprite;
        }
    }
}
