using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnlockTree
{
    /// Looks borrowed from the game's own inventory window, so the panel sits naturally in the UI.
    static class Style
    {
        public static TMP_FontAsset Body, Title;
        public static Sprite Panel, Slot;
        public static Material PanelMat;
        public static Color Gold = new Color(1f, .78f, .36f), Steel = new Color(.62f, .78f, .9f), Dim = new Color(.55f, .55f, .55f),
                            Ink = new Color(.92f, .88f, .8f), LockedC = new Color(.3f, .3f, .3f, .9f);
        public static void Load()
        {
            if (Body) return;
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            Body = fonts.FirstOrDefault(f => f.name == "Valheim-AveriaSerifLibre") ?? fonts.FirstOrDefault();
            Title = fonts.FirstOrDefault(f => f.name == "Valheim-Norsebold") ?? Body;
            var gui = InventoryGui.instance;
            if (gui)
            {
                var bg = gui.m_player ? gui.m_player.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite && i.rectTransform.rect.width > 300) : null;
                if (bg) { Panel = bg.sprite; PanelMat = bg.material; }
                var slot = gui.m_playerGrid && gui.m_playerGrid.m_elementPrefab ? gui.m_playerGrid.m_elementPrefab.GetComponent<Image>() : null;
                if (slot) Slot = slot.sprite;
            }
        }
    }
}
