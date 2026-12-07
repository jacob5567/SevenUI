using System.Collections.Generic;
using System.Text;
using RoR2.UI;
using UnityEngine;

namespace SevenUI
{
    // Shows Drifter's bag display as a SevenUI panel (BagPanel). The game makes the display, an overlay with a
    // BaggedCardController, when something is bagged and destroys it when the bag empties, so each card is styled once
    // when it appears and its panel is updated every frame while it lasts.
    internal sealed class BagPanelStyler : IStyler
    {
        private readonly HUD hud;
        private readonly Transform root;
        private readonly StyleRecorder recorder = new StyleRecorder();
        private readonly HashSet<BaggedCardController> seen = new HashSet<BaggedCardController>();
        private readonly List<BagPanel> panels = new List<BagPanel>();
        private readonly List<BaggedCardController> found = new List<BaggedCardController>();

        public BagPanelStyler(HUD hud, Transform root)
        {
            this.hud = hud;
            this.root = root;
        }

        public bool Enabled => SevenUIPlugin.Settings.FlatPanels.Value && SevenUIPlugin.Settings.DrifterBagPanel.Value;

        // The tests read each panel.
        public IReadOnlyList<BagPanel> Panels => panels;

        public void Apply()
        {
            root.GetComponentsInChildren(true, found);
            foreach (BaggedCardController card in found)
            {
                if (!seen.Add(card)) continue;
                BagPanel panel = BagPanel.Style(card, hud, recorder);
                if (panel != null)
                {
                    panels.Add(panel);
                }
                else if (SevenUIPlugin.Settings.DebugLogging.Value)
                {
                    SevenUIPlugin.Log.LogInfo($"Bag display '{card.name}' left as the game draws it: no overlay found");
                }
            }
            found.Clear();
        }

        public void Restore()
        {
            recorder.Restore();
            panels.Clear();
            seen.Clear();
        }

        public void Update()
        {
            seen.RemoveWhere(card => !card);
            panels.RemoveAll(panel => !panel.Alive);
            foreach (BagPanel panel in panels)
            {
                panel.Update();
            }
        }

        public void Describe(StringBuilder output)
        {
            output.AppendLine($"  bag panels: {panels.Count}");
            foreach (BagPanel panel in panels)
            {
                panel.Describe(output);
            }
        }
    }
}
