using System;
using TMPro;
using UnityEngine;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // Never move the root, button, icon or tooltip anchors. One focus stop may
        // contain two lines. Measure after localization, icon layout and bolding.
        private static void FitBrowserRowText(ref BrowserRowRenderContext ctx)
        {
            BrowserRowKind kind = ctx.Line.RowKind;
            if (kind == BrowserRowKind.FullNote) return; // wrapped before pagination
            bool paired = kind == BrowserRowKind.Default || kind == BrowserRowKind.LootSectionHeader ||
                kind == BrowserRowKind.ChipUnlock;
            float left = BrowserRunWidth(ctx.Left);
            float right = BrowserRunWidth(ctx.Right);
            if (paired && ctx.LeftRt != null && ctx.RightRt != null && right > 0f)
            {
                bool glyph = ctx.Line.Action.Kind == BrowserActionKind.OpenItem && BrowserInterfaceIconLayoutEnabled;
                float edge = BrowserColumnCoordinate(glyph ? 660f : 688f, _browserViewport.Width);
                float start = ctx.LeftRt.anchoredPosition.x;
                float available = edge - start - 10f;
                float value = BrowserValueWidth(available, left, right, ctx.RightRt.sizeDelta.x);
                SetBrowserRectSizeIfChanged(ctx.LeftRt, available - value, ctx.LeftRt.sizeDelta.y);
                SetBrowserRectPositionIfChanged(ctx.RightRt, edge - value, 0f);
                SetBrowserRectSizeIfChanged(ctx.RightRt, value, ctx.RightRt.sizeDelta.y);
            }
            FitBrowserCell(ctx.Left, left);
            FitBrowserCell(ctx.Right, right);
            if (paired) return;
            FitBrowserCell(ctx.FactionReward, BrowserRunWidth(ctx.FactionReward));
            FitBrowserCell(ctx.FactionUnlock, BrowserRunWidth(ctx.FactionUnlock));
            FitBrowserCell(ctx.FactionCurrent, BrowserRunWidth(ctx.FactionCurrent));
            FitBrowserCell(ctx.FactionState, BrowserRunWidth(ctx.FactionState));
        }

        private static float BrowserRunWidth(TMP_Text field)
        {
            if (field == null || !field.gameObject.activeSelf || string.IsNullOrEmpty(field.text)) return 0f;
            // TMP's auto-size can report a previous row's size in a recycled cell.
            SetBrowserAutoSizingIfChanged(field, false);
            SetBrowserWordWrappingIfChanged(field, false);
            return field.GetPreferredValues(field.text, 32768f, 4096f).x + 5f;
        }

        private static void FitBrowserCell(TMP_Text field, float measured)
        {
            if (measured <= 0f) return;
            RectTransform rect = field.rectTransform;
            float width = rect.sizeDelta.x;
            if (width <= 0f) return;
            float height = Math.Min(37f, rect.sizeDelta.y);
            if (measured <= width && field.text.IndexOf('\n') < 0) return;
            // A soft wrap handles words, CJK and nonbreaking ranks. Measure the
            // actual font metrics: two lines at the original size may exceed 37.
            SetBrowserWordWrappingIfChanged(field, true);
            float size = field.fontSize;
            Vector2 bounds = field.GetPreferredValues(field.text, Math.Max(1f, width - 3f), 4096f);
            if (bounds.y > height - 1f || bounds.x > width - 1f)
            {
                SetBrowserFontSizeMaxIfChanged(field, size);
                SetBrowserFontSizeMinIfChanged(field, Math.Min(9f, size));
                SetBrowserAutoSizingIfChanged(field, true);
            }
        }
    }
}
