using System;
using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>Tab buttons that switch between pages of a menu (e.g. "Möbel" and "Raum"). Shows one page at a time.</summary>
    [DisallowMultipleComponent]
    public class MenuTabs : MonoBehaviour
    {
        [Serializable]
        struct Tab
        {
            public CatalogButton button;
            public GameObject page;
        }

        [SerializeField] Tab[] tabs = Array.Empty<Tab>();
        [SerializeField, Min(0)] int startTab;

        void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i; // captured by the click handler
                tabs[i].button.SetOnClick(() => Show(index));
            }
            Show(startTab);
        }

        public void Show(int index)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].page.SetActive(i == index);
                tabs[i].button.SetSelected(i == index);
            }
        }
    }
}
