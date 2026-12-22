using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ItemIntelligence
{
    // Observe the existing button. No Submit handler, navigation changes,
    // extra click target or change to the game's current selection.
    public sealed class TradeRowFocus : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler
    {
        public int Slot;
        public void OnPointerEnter(PointerEventData e) { ModMain.TradeFocusEvent(Slot, true); }
        public void OnPointerExit(PointerEventData e) { ModMain.TradeFocusEvent(Slot, false); }
        public void OnSelect(BaseEventData e) { ModMain.TradeFocusEvent(Slot, true); }
        public void OnDeselect(BaseEventData e) { ModMain.TradeFocusEvent(Slot, false); }
        private void OnDisable() { ModMain.TradeFocusEvent(Slot, false); }
    }

    public static partial class ModMain
    {
        private static TMP_Text _tradeDetail;
        private static int _tradePointerSlot = -1;
        private static int _tradeMarkedSlot = -1;
        private static string _tradeKeyStation;
        private static bool _tradeKeyBuys;

        private static void ShowTradeKeys()
        {
            if (_browserHelpText == null || !_tradeHasLimits) return;
            string keys = Ui("ui.trade_keys");
            string head = Ui("ui.navigation_keys") + "    " + keys;
            if (_browserHelpText.GetPreferredValues(head, 32768f, 4096f).x >
                _browserHelpText.rectTransform.sizeDelta.x - 4f) head = keys;
            SetBrowserTextIfChanged(_browserHelpText, NormalizeModUiText(head + "\n" + Ui("ui.scroll_close_keys")));
        }

        private static bool TradeInputActive()
        {
            return _inspectorOpen && BrowserNavigation.Tab == (int)BrowserTabId.Trade &&
                !_browserCatalogOpen && (_browserSearchInput == null || !_browserSearchInput.isFocused) &&
                (_browserSearchDropdown == null || !_browserSearchDropdown.activeSelf);
        }

        internal static void TradeFocusEvent(int slot, bool enter)
        {
            if (enter)
            {
                if (!TradeInputActive()) return;
                _tradePointerSlot = slot;
                _tradeKeyStation = null;
            }
            else
            {
                if (slot != _tradePointerSlot) return;
                _tradePointerSlot = -1;
            }
            RefreshTradeFocus();
        }

        private static TradeRowInfo TradeInfoAt(int index)
        {
            TradeRowInfo row;
            return index >= 0 && index < BrowserLines.Count &&
                TradeRows.TryGetValue(BrowserLines[index], out row) && row.Badge.Length != 0 ? row : null;
        }

        private static void TickTradeFocus()
        {
            if (!TradeInputActive())
            {
                if (_tradeMarkedSlot >= 0 || _tradePointerSlot >= 0) ResetTradeFocus();
                return;
            }
            if (!_tradeHasLimits) return;
            bool next = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.JoystickButton5);
            bool previous = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.JoystickButton4);
            if (next == previous) return;
            int first = BrowserNavigation.ScrollOffset;
            int end = Math.Min(BrowserLines.Count, first + BrowserVisibleRows);
            int step = next ? 1 : -1;
            int start = _tradeMarkedSlot >= 0 ? first + _tradeMarkedSlot + step : (next ? first : end - 1);
            _tradePointerSlot = -1;
            _tradeKeyStation = null;
            for (int i = start; i >= 0 && i < BrowserLines.Count; i += step)
            {
                TradeRowInfo row = TradeInfoAt(i);
                if (row == null) continue;
                _tradeKeyStation = row.Entry.StationId;
                _tradeKeyBuys = row.Access.StationBuys;
                if (i < first || i >= end)
                {
                    ScrollBrowserRows(i < first ? i - first : i - end + 1);
                    return;
                }
                break;
            }
            RefreshTradeFocus();
        }

        private static void ResetTradeFocus()
        {
            _tradePointerSlot = -1;
            _tradeKeyStation = null;
            SetTradeDetail(-1, null);
        }

        private static void RefreshTradeFocus()
        {
            if (!TradeInputActive())
            {
                ResetTradeFocus();
                return;
            }
            if (!_tradeHasLimits)
            {
                _tradeKeyStation = null;
                SetTradeDetail(-1, null);
                return;
            }
            int first = BrowserNavigation.ScrollOffset;
            if (_tradeKeyStation != null)
            {
                for (int i = 0; i < BrowserVisibleRows; i++)
                {
                    TradeRowInfo candidate = TradeInfoAt(first + i);
                    if (candidate == null || !candidate.IsSelection(_tradeKeyStation, _tradeKeyBuys)) continue;
                    SetTradeDetail(i, candidate);
                    return;
                }
                _tradeKeyStation = null;
            }
            TradeRowInfo hovered = _tradePointerSlot >= 0 && _tradePointerSlot < BrowserVisibleRows
                ? TradeInfoAt(first + _tradePointerSlot) : null;
            SetTradeDetail(hovered == null ? -1 : _tradePointerSlot, hovered);
        }

        private static void SetTradeDetail(int slot, TradeRowInfo row)
        {
            if (_tradeMarkedSlot >= 0 && _tradeMarkedSlot != slot && BrowserRowOutlines[_tradeMarkedSlot] != null)
                SetBrowserOutlineDistanceIfChanged(BrowserRowOutlines[_tradeMarkedSlot], new Vector2(1f, -1f));
            _tradeMarkedSlot = slot;
            if (row == null)
            {
                if (_tradeDetail == null || !_tradeDetail.gameObject.activeSelf) return;
                _tradeDetail.gameObject.SetActive(false);
                if (_browserHelpText != null) _browserHelpText.gameObject.SetActive(true);
                if (_browserScrollText != null) _browserScrollText.gameObject.SetActive(true);
                return;
            }
            if (_inspectorRoot == null || _browserHelpText == null || _browserScrollText == null) return;
            if (BrowserRowOutlines[slot] != null)
                SetBrowserOutlineDistanceIfChanged(BrowserRowOutlines[slot], new Vector2(2f, -2f));
            if (_tradeDetail == null)
            {
                _tradeDetail = CreateBrowserText("TradeDetail", _inspectorRoot.transform, Vector2.zero, Vector2.zero,
                    BrowserHelpFontSize, BrowserHelpColor, FontStyles.Normal, TextAlignmentOptions.MidlineLeft)
                    .GetComponent<TMP_Text>();
                _tradeDetail.raycastTarget = false;
                SetBrowserWordWrappingIfChanged(_tradeDetail, true);
                SetBrowserAutoSizingIfChanged(_tradeDetail, true);
                SetBrowserFontSizeMinIfChanged(_tradeDetail, 9f);
            }
            SetBrowserFontSizeMaxIfChanged(_tradeDetail, BrowserHelpFontSize);
            SetBrowserRectPositionIfChanged(_tradeDetail.rectTransform, 18f, 98f - _browserViewport.Height);
            SetBrowserRectSizeIfChanged(_tradeDetail.rectTransform, _browserViewport.Width - 36f, 52f);
            string owner = string.IsNullOrEmpty(row.Access.Owner) ? string.Empty : ResolveFactionDisplayName(row.Access.Owner);
            SetBrowserTextIfChanged(_tradeDetail, NormalizeModUiText(row.Detail(owner)));
            SetBrowserActiveIfChanged(_browserHelpText.gameObject, false);
            SetBrowserActiveIfChanged(_browserScrollText.gameObject, false);
            SetBrowserActiveIfChanged(_tradeDetail.gameObject, true);
        }
    }
}
