using System;
using MGSC;
using UnityEngine;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private static string _pendingStationId = string.Empty;
        private static string _pendingReceiptId = string.Empty;
        private static SpaceStationPanel _recipeFocus;
        private static Vector3 _recipeFocusPointer;
        private static float _recipeFocusUntil;

        private static bool FocusRecipeStation(StarmapScreen map)
        {
            if (map == null || map.SelectedDestinationId != _pendingStarmapTargetId ||
                !Game11.Allows(_compatAssemblySha256, Game11.Feature.StationLinks)) return false;
            var window = GetMember(map, "_spaceStationsWindow") as SpaceStationsWindow;
            if (window == null || !window.isActiveAndEnabled || window.SpaceStationPanels == null) return false;
            SpaceStationPanel target = null;
            foreach (SpaceStationPanel panel in window.SpaceStationPanels)
            {
                if (panel == null || !panel.isActiveAndEnabled || panel.Station == null) continue;
                Station station = panel.Station;
                if (station.Id != _pendingStationId || station.SpaceObjectId != _pendingStarmapTargetId) continue;
                if (target != null || station.CurrentReceipts == null ||
                    !station.CurrentReceipts.Contains(_pendingReceiptId)) return false;
                target = panel;
            }
            if (target == null) return false;

            // The map builds a read-only station window (allowClicks=false).
            // Select shows the native tooltip. Never confirm a button or travel.
            MGSC.UI.Navigation.Select(target);
            if (MGSC.UI.Navigation.Selected != target)
            {
                // Mouse mode ignores Navigation.Select. Keep selection local to
                // the panel and release it as soon as the pointer moves.
                _recipeFocus = target;
                _recipeFocusPointer = Input.mousePosition;
                _recipeFocusUntil = Time.unscaledTime + 4f;
                target.Select();
            }
            return true;
        }

        private static void TickRecipeStationFocus()
        {
            if (_recipeFocus == null) return;
            if (!_recipeFocus.isActiveAndEnabled || MGSC.UI.Navigation.Selected == _recipeFocus)
            {
                _recipeFocus = null;
                return;
            }
            if (Time.unscaledTime >= _recipeFocusUntil || (Input.mousePosition - _recipeFocusPointer).sqrMagnitude > 4f)
                ClearRecipeStationFocus();
        }

        private static void ClearRecipeStationFocus()
        {
            SpaceStationPanel panel = _recipeFocus;
            _recipeFocus = null;
            _pendingStationId = _pendingReceiptId = string.Empty;
            if (panel != null && panel.isActiveAndEnabled)
            {
                try { panel.Diselect(); }
                catch (Exception ex) { VerboseLog("[ItemIntelligence][StarmapNav] " + ex.Message); }
            }
        }
    }
}
