using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using MGSC;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private static TMP_Text _inspectorItemIdText;

        private static string GetBrowserNavigationHelp()
        {
            return NormalizeModUiText(Ui("ui.navigation_keys")) + "\n" +
                NormalizeModUiText(Ui("ui.scroll_close_keys"));
        }

        // Test13 general presentation owner: browser shell, stable geometry, chrome and
        // tab rows. Catalog-specific presentation lives in BrowserCatalogPresentation.

        private static string GetBrowserCloseButtonLabel()
        {
            // The close button uses the localized action word only. The assigned hotkey
            // is already shown elsewhere in QII and keeping it out of this compact header
            // control avoids the duplicated "[X] ... X" look. The right-side glyph is
            // semantic (close), not a key binding.
            string text = NormalizeModUiText(HotkeyUi("chrome.close"));
            int bracket = text.IndexOf(']');
            if (bracket >= 0 && bracket + 1 < text.Length)
                text = text.Substring(bracket + 1).TrimStart();
            return text;
        }

        private static void EnsureInspectorPanel()
        {
            if (_inspectorCanvas == null || _inspectorCanvasObject == null)
            {
                GameObject existingCanvas = GameObject.Find("QII_ItemInspectorCanvas");
                if (existingCanvas != null)
                {
                    _inspectorCanvasObject = existingCanvas;
                    _inspectorCanvas = existingCanvas.GetComponent<Canvas>();
                    _inspectorGraphicRaycaster = existingCanvas.GetComponent<GraphicRaycaster>();
                }

                if (_inspectorCanvas == null)
                {
                    _inspectorCanvasObject = new GameObject("QII_ItemInspectorCanvas");
                    _inspectorCanvas = _inspectorCanvasObject.AddComponent<Canvas>();
                    _inspectorCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    _inspectorCanvas.sortingOrder = 32000;

                    CanvasScaler scaler = _inspectorCanvasObject.AddComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;

                    _inspectorGraphicRaycaster = _inspectorCanvasObject.AddComponent<GraphicRaycaster>();
                }
            }

            if (_inspectorCanvas == null)
                throw new InvalidOperationException("Item Intelligence overlay canvas could not be created.");

            CaptureInspectorStyle(_activeTooltip);

            // A dedicated full-screen raycast blocker sits below the inspector panel
            // but above every vanilla canvas. This prevents inventory cells behind F2
            // from receiving hover/click/drag events while Item Intelligence is open.
            if (_inspectorInputBlocker == null)
            {
                _inspectorInputBlocker = new GameObject("QII_ItemInspectorInputBlocker");
                _inspectorInputBlocker.transform.SetParent(_inspectorCanvas.transform, false);

                RectTransform blockerRect = _inspectorInputBlocker.AddComponent<RectTransform>();
                blockerRect.anchorMin = Vector2.zero;
                blockerRect.anchorMax = Vector2.one;
                blockerRect.offsetMin = Vector2.zero;
                blockerRect.offsetMax = Vector2.zero;

                Image blockerImage = _inspectorInputBlocker.AddComponent<Image>();
                blockerImage.color = new Color(0f, 0f, 0f, 0.001f);
                blockerImage.raycastTarget = true;

                Button blockerButton = _inspectorInputBlocker.AddComponent<Button>();
                blockerButton.transition = Selectable.Transition.None;
                blockerButton.targetGraphic = blockerImage;
                blockerButton.interactable = true;

                _inspectorInputBlocker.SetActive(false);
            }

            if (_inspectorRoot != null)
            {
                PositionInspectorPanel();
                return;
            }

            ResetBrowserInterfaceIconPresentation();
            InvalidateBrowserRowRenderCache();
            _inspectorRoot = new GameObject("QII_ItemBrowser");
            // Configure children before enabling their Unity/TMP lifecycle callbacks.
            _inspectorRoot.SetActive(false);
            _inspectorRoot.transform.SetParent(_inspectorCanvas.transform, false);
            _inspectorRoot.transform.localScale = Vector3.one;
            _inspectorRoot.transform.SetAsLastSibling();
            _inspectorRoot.transform.localRotation = Quaternion.identity;
            _inspectorRoot.transform.SetAsLastSibling();

            _inspectorRect = _inspectorRoot.AddComponent<RectTransform>();
            _inspectorRect.anchorMin = new Vector2(0f, 0.5f);
            _inspectorRect.anchorMax = new Vector2(0f, 0.5f);
            _inspectorRect.pivot = new Vector2(0f, 0.5f);
            _inspectorRect.sizeDelta = new Vector2(736f, 870f);
            _inspectorRect.anchoredPosition = new Vector2(22f, 0f);

            Image background = _inspectorRoot.AddComponent<Image>();
            background.color = new Color(0.010f, 0.027f, 0.023f, 0.985f);
            background.raycastTarget = true;
            CanvasGroup browserCanvasGroup = _inspectorRoot.AddComponent<CanvasGroup>();
            browserCanvasGroup.interactable = true;
            browserCanvasGroup.blocksRaycasts = true;
            browserCanvasGroup.ignoreParentGroups = true;

            Outline outline = _inspectorRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.48f, 0.77f, 0.59f, 0.96f);
            outline.effectDistance = new Vector2(1f, -1f);

            // Header
            CreateBrowserPreviewIcon();

            GameObject titleGo = CreateBrowserText("Title", _inspectorRoot.transform,
                new Vector2(78f, -5f), new Vector2(326f, 36f),
                27f, new Color(0.74f, 0.88f, 0.65f, 1f), FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            _inspectorTitle = titleGo.GetComponent<TMP_Text>();
            SetBrowserWordWrappingIfChanged(_inspectorTitle, false);
            // The Item-ID micro update reduced this rect too aggressively: TMP can
            // vertically truncate the entire 27px title when only 32px are available.
            // Keep the compact two-line header, but let TMP shrink only if the current
            // font metrics/localized name need it. This preserves the 27px target size
            // while making the item name fail-visible instead of disappearing.
            _inspectorTitle.enableAutoSizing = true;
            _inspectorTitle.fontSizeMin = 18f;
            _inspectorTitle.fontSizeMax = 27f;
            _inspectorTitle.overflowMode = TextOverflowModes.Truncate;

            CreateBrowserItemIdLine();
            CreateBrowserHeaderNavigationControls();

            GameObject closeButtonGo = new GameObject("CloseButton");
            closeButtonGo.transform.SetParent(_inspectorRoot.transform, false);
            RectTransform closeButtonRt = closeButtonGo.AddComponent<RectTransform>();
            closeButtonRt.anchorMin = new Vector2(0f, 1f);
            closeButtonRt.anchorMax = new Vector2(0f, 1f);
            closeButtonRt.pivot = new Vector2(0f, 1f);
            closeButtonRt.anchoredPosition = new Vector2(576f, -14f);
            closeButtonRt.sizeDelta = new Vector2(126f, 34f);

            Image closeBg = closeButtonGo.AddComponent<Image>();
            // Header-control treatment: deliberately flatter and darker than a normal
            // action button so it reads as part of the QII chrome, not a sticker.
            closeBg.color = new Color(0.017f, 0.047f, 0.040f, 0.38f);
            closeBg.raycastTarget = true;

            Outline closeOutline = closeButtonGo.AddComponent<Outline>();
            closeOutline.effectColor = new Color(0.25f, 0.53f, 0.44f, 0.24f);
            closeOutline.effectDistance = new Vector2(1f, -1f);

            Button closeButton = closeButtonGo.AddComponent<Button>();
            closeButton.targetGraphic = closeBg;
            closeButton.transition = Selectable.Transition.ColorTint;
            ColorBlock closeColors = closeButton.colors;
            closeColors.normalColor = Color.white;
            closeColors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            closeColors.pressedColor = new Color(0.90f, 0.98f, 0.92f, 1f);
            closeColors.selectedColor = Color.white;
            closeColors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.5f);
            closeColors.colorMultiplier = 1f;
            closeButton.colors = closeColors;
            closeButton.onClick.AddListener(delegate { CloseInspector(); });

            // The localized action remains the authoritative label. The optional
            // procedural close glyph is a non-raycast child and the MCM switch restores
            // this exact text-only rectangle without changing click/Esc/hotkey behavior.
            GameObject closeTextGo = CreateBrowserText("CloseHint", closeButtonGo.transform,
                new Vector2(10f, -1f), new Vector2(106f, 32f),
                14f, new Color(0.43f, 0.68f, 0.59f, 0.96f), FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft);
            _browserCloseText = closeTextGo.GetComponent<TMP_Text>();
            _browserCloseText.enableAutoSizing = true;
            _browserCloseText.fontSizeMin = 10f;
            _browserCloseText.fontSizeMax = 14f;
            _browserCloseText.text = GetBrowserCloseButtonLabel();
            CreateBrowserCloseInterfaceIcon(closeButtonGo.transform);

            CreateBrowserRule(_inspectorRoot.transform, 64f);

            CreateBrowserSearchUi();

            GameObject statsGo = CreateBrowserText("Stats", _inspectorRoot.transform,
                new Vector2(18f, -116f), new Vector2(548f, 34f),
                15f, new Color(0.43f, 0.69f, 0.59f, 1f), FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft);
            _browserStatsText = statsGo.GetComponent<TMP_Text>();
            CreateBrowserTradeLayoutControls();

            // Tabs. They are constant objects and are only recolored/relabelled.
            string[] tabs = new string[]
            {
                Ui("tab.overview.short"), Ui("tab.magnum.short"), Ui("tab.recipes.short"), Ui("tab.trade.short"),
                Ui("tab.ammo.short"), Ui("tab.factions.short"), Ui("tab.loot.short")
            };
            float tabX = 16f;
            float tabWidth = 96f;
            for (int i = 0; i < BrowserTabCount; i++)
            {
                int capturedTab = i;
                GameObject tab = new GameObject("Tab_" + i.ToString(CultureInfo.InvariantCulture));
                tab.transform.SetParent(_inspectorRoot.transform, false);
                RectTransform tabRt = tab.AddComponent<RectTransform>();
                tabRt.anchorMin = new Vector2(0f, 1f);
                tabRt.anchorMax = new Vector2(0f, 1f);
                tabRt.pivot = new Vector2(0f, 1f);
                tabRt.anchoredPosition = new Vector2(tabX + i * (tabWidth + 4f), -156f);
                tabRt.sizeDelta = new Vector2(tabWidth, 38f);

                Image tabBg = tab.AddComponent<Image>();
                tabBg.color = new Color(0.025f, 0.065f, 0.055f, 0.92f);
                BrowserTabBackgrounds[i] = tabBg;

                Button button = tab.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(delegate { SetBrowserTab(capturedTab); });

                GameObject labelGo = CreateBrowserText("Label", tab.transform,
                    new Vector2(0f, 0f), new Vector2(tabWidth, 38f),
                    13f, new Color(0.44f, 0.70f, 0.60f, 1f), FontStyles.Bold,
                    TextAlignmentOptions.Center);
                TMP_Text label = labelGo.GetComponent<TMP_Text>();
                // Centered tabs already have an inset from the button edges. The
                // generic six-unit text margins clip long labels such as MÜHİMMAT.
                label.margin = new Vector4(2f, 0f, 2f, 0f);
                label.text = NormalizeModUiText(tabs[i]);
                BrowserTabTexts[i] = label;
                CreateBrowserTabInterfaceIcon(tab.transform, i);
            }

            CreateBrowserRule(_inspectorRoot.transform, 202f);

            // Fixed row pool. No ContentSizeFitter, VerticalLayoutGroup, Destroy or Instantiate on F2.
            float rowTop = 221f;
            float rowHeight = 39f;
            for (int i = 0; i < BrowserRowCapacity; i++)
            {
                GameObject row = new GameObject("BrowserRow_" + i.ToString(CultureInfo.InvariantCulture));
                row.SetActive(false);
                row.transform.SetParent(_inspectorRoot.transform, false);
                RectTransform rowRt = row.AddComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0f, 1f);
                rowRt.anchorMax = new Vector2(0f, 1f);
                rowRt.pivot = new Vector2(0f, 1f);
                rowRt.anchoredPosition = new Vector2(14f, -(rowTop + i * rowHeight));
                rowRt.sizeDelta = new Vector2(708f, rowHeight - 2f);

                Image rowBg = row.AddComponent<Image>();
                rowBg.color = i % 2 == 0
                    ? new Color(0.018f, 0.050f, 0.043f, 0.45f)
                    : new Color(0.010f, 0.034f, 0.030f, 0.18f);
                rowBg.raycastTarget = true;
                BrowserRowBackground[i] = rowBg;

                int capturedRow = i;
                Outline rowOutline = row.AddComponent<Outline>();
                rowOutline.effectColor = new Color(0.42f, 0.80f, 0.59f, 0.90f);
                rowOutline.effectDistance = new Vector2(1f, -1f);
                rowOutline.enabled = false;
                BrowserRowOutlines[i] = rowOutline;

                Button rowButton = row.AddComponent<Button>();
                rowButton.transition = Selectable.Transition.ColorTint;
                rowButton.targetGraphic = rowBg;
                rowButton.interactable = false;

                ColorBlock rowColors = rowButton.colors;
                rowColors.normalColor = Color.white;
                rowColors.highlightedColor = new Color(0.72f, 1.00f, 0.78f, 1f);
                rowColors.pressedColor = new Color(1.00f, 0.88f, 0.52f, 1f);
                rowColors.selectedColor = rowColors.highlightedColor;
                rowColors.disabledColor = Color.white;
                rowColors.colorMultiplier = 1.0f;
                rowColors.fadeDuration = 0.08f;
                rowButton.colors = rowColors;

                rowButton.onClick.AddListener(delegate { HandleBrowserRowClick(capturedRow); });
                BrowserRowButtons[i] = rowButton;
                row.AddComponent<TradeRowFocus>().Slot = capturedRow;
                AttachBrowserWeaponModeTooltipTarget(row);

                GameObject iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(row.transform, false);
                RectTransform iconRt = iconGo.AddComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(8f, 0f);
                iconRt.sizeDelta = new Vector2(22f, 22f);
                Image rowIcon = iconGo.AddComponent<Image>();
                rowIcon.preserveAspect = true;
                rowIcon.raycastTarget = false;
                rowIcon.enabled = false;
                AttachBrowserItemTooltipTarget(rowIcon);
                AttachBrowserItemIconNavigation(rowIcon, capturedRow, false);

                GameObject leftGo = CreateBrowserText("Left", row.transform,
                    new Vector2(36f, 0f), new Vector2(404f, rowHeight - 2f),
                    18f, new Color(0.46f, 0.72f, 0.61f, 1f), FontStyles.Normal,
                    TextAlignmentOptions.MidlineLeft);
                GameObject rightGo = CreateBrowserText("Right", row.transform,
                    new Vector2(438f, 0f), new Vector2(224f, rowHeight - 2f),
                    16f, new Color(0.86f, 0.85f, 0.61f, 1f), FontStyles.Normal,
                    TextAlignmentOptions.MidlineRight);

                BrowserRowRoots[i] = row;
                BrowserRowLeft[i] = leftGo.GetComponent<TMP_Text>();
                AttachBrowserItemTextNavigation(BrowserRowLeft[i], capturedRow);
                BrowserRowRight[i] = rightGo.GetComponent<TMP_Text>();
                BrowserRowIcons[i] = rowIcon;

                GameObject actionIconGo = new GameObject("ActionGlyph");
                actionIconGo.transform.SetParent(row.transform, false);
                RectTransform actionIconRt = actionIconGo.AddComponent<RectTransform>();
                actionIconRt.anchorMin = new Vector2(0f, 0.5f);
                actionIconRt.anchorMax = new Vector2(0f, 0.5f);
                actionIconRt.pivot = new Vector2(0f, 0.5f);
                actionIconRt.anchoredPosition = new Vector2(674f, 0f);
                actionIconRt.sizeDelta = new Vector2(18f, 18f);
                Image actionIcon = actionIconGo.AddComponent<Image>();
                actionIcon.preserveAspect = true;
                actionIcon.raycastTarget = false;
                actionIcon.enabled = false;
                BrowserRowActionIcons[i] = actionIcon;
            }

            _browserScrollScrollbar = CreateBrowserPageScrollbar(
                "BrowserPageScrollbar",
                _inspectorRoot.transform,
                new Vector2(724f, -221f),
                new Vector2(10f, 544f),
                HandleBrowserPageScrollbar);

            CreateBrowserRule(_inspectorRoot.transform, 775f);

            GameObject scrollGo = CreateBrowserText("ScrollStatus", _inspectorRoot.transform,
                new Vector2(18f, -772f), new Vector2(210f, 52f),
                15f, new Color(0.70f, 0.82f, 0.60f, 1f), FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            _browserScrollText = scrollGo.GetComponent<TMP_Text>();

            GameObject helpGo = CreateBrowserText("Help", _inspectorRoot.transform,
                new Vector2(235f, -772f), new Vector2(483f, 52f),
                BrowserHelpFontSize, BrowserHelpColor, FontStyles.Normal,
                TextAlignmentOptions.MidlineRight);
            _browserHelpText = helpGo.GetComponent<TMP_Text>();
            // Two authored lines keep every shortcut readable at the minimum width.
            _browserHelpText.enableAutoSizing = false;
            SetBrowserWordWrappingIfChanged(_browserHelpText, true);

            CreateBrowserViewportControls();
            _browserViewportScreenWidth = 0;
            FinalizeBrowserInterfaceIconPresentation();
            RefreshModderSpawnPanel();
            UpdateBrowserChromeLocalization();
            UpdateBrowserSearchStatus();

            RefreshInspectorAnchorFromTooltip();
            PositionInspectorPanel();
            _inspectorRoot.SetActive(false);
        }

        private static void CreateBrowserSearchUi()
        {
            GameObject searchGo = new GameObject("GlobalItemSearch");
            searchGo.transform.SetParent(_inspectorRoot.transform, false);

            RectTransform searchRt = searchGo.AddComponent<RectTransform>();
            searchRt.anchorMin = new Vector2(0f, 1f);
            searchRt.anchorMax = new Vector2(0f, 1f);
            searchRt.pivot = new Vector2(0f, 1f);
            searchRt.anchoredPosition = new Vector2(18f, -72f);
            searchRt.sizeDelta = new Vector2(536f, 34f);

            Image searchBg = searchGo.AddComponent<Image>();
            searchBg.color = new Color(0.015f, 0.046f, 0.039f, 0.98f);
            searchBg.raycastTarget = true;

            Outline searchOutline = searchGo.AddComponent<Outline>();
            searchOutline.effectColor = new Color(0.25f, 0.61f, 0.50f, 0.90f);
            searchOutline.effectDistance = new Vector2(1f, -1f);

            TMP_InputField input = searchGo.AddComponent<TMP_InputField>();
            _browserSearchInput = input;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.characterLimit = 80;
            input.targetGraphic = searchBg;

            GameObject viewportGo = new GameObject("Text Area");
            viewportGo.transform.SetParent(searchGo.transform, false);
            RectTransform viewportRt = viewportGo.AddComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = new Vector2(10f, 2f);
            viewportRt.offsetMax = new Vector2(-10f, -2f);
            viewportGo.AddComponent<RectMask2D>();
            input.textViewport = viewportRt;
            CreateBrowserSearchInterfaceIcon(viewportRt);

            GameObject placeholderGo = new GameObject("Placeholder");
            placeholderGo.transform.SetParent(viewportGo.transform, false);
            RectTransform placeholderRt = placeholderGo.AddComponent<RectTransform>();
            placeholderRt.anchorMin = Vector2.zero;
            placeholderRt.anchorMax = Vector2.one;
            placeholderRt.offsetMin = Vector2.zero;
            placeholderRt.offsetMax = Vector2.zero;

            TextMeshProUGUI placeholder = placeholderGo.AddComponent<TextMeshProUGUI>();
            ConfigureInspectorText(placeholder, 18f, new Color(0.60f, 0.77f, 0.65f, 1f), FontStyles.Normal);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            SetBrowserWordWrappingIfChanged(placeholder, false);
            placeholder.raycastTarget = false;
            input.placeholder = placeholder;

            GameObject textGo = new GameObject("Text");
            textGo.transform.SetParent(viewportGo.transform, false);
            RectTransform textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            TextMeshProUGUI inputText = textGo.AddComponent<TextMeshProUGUI>();
            ConfigureInspectorText(inputText, 18f, new Color(0.72f, 0.88f, 0.68f, 1f), FontStyles.Normal);
            inputText.alignment = TextAlignmentOptions.MidlineLeft;
            SetBrowserWordWrappingIfChanged(inputText, false);
            inputText.raycastTarget = false;
            input.textComponent = inputText;

            input.onValueChanged.AddListener(delegate(string value)
            {
                if (_browserSearchSuppressEvents) return;
                if (!string.IsNullOrEmpty(value)) CloseBrowserCatalog();
                RefreshBrowserSearchSuggestions(value);
            });

            input.onSubmit.AddListener(delegate(string value)
            {
                SubmitBrowserSearch(value);
            });

            GameObject statusGo = CreateBrowserText("SearchStatus", _inspectorRoot.transform,
                new Vector2(562f, -72f), new Vector2(74f, 34f),
                11f, new Color(0.52f, 0.72f, 0.60f, 1f), FontStyles.Normal,
                TextAlignmentOptions.MidlineRight);
            _browserSearchStatusText = statusGo.GetComponent<TMP_Text>();

            CreateBrowserCatalogButton();
        }

        private static void CreateBrowserItemIdLine()
        {
            GameObject itemIdGo = CreateBrowserText("ItemId", _inspectorRoot.transform,
                new Vector2(78f, -42f), new Vector2(326f, 20f),
                13f, Color.white, FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft);
            _inspectorItemIdText = itemIdGo.GetComponent<TMP_Text>();
            SetBrowserWordWrappingIfChanged(_inspectorItemIdText, false);
            _inspectorItemIdText.overflowMode = TextOverflowModes.Truncate;
            _inspectorItemIdText.raycastTarget = true;

            Button copyButton = itemIdGo.AddComponent<Button>();
            copyButton.targetGraphic = _inspectorItemIdText;
            copyButton.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = copyButton.colors;
            // The button owns the palette. White text vertices avoid a second tint.
            colors.normalColor = new Color(0.52f, 0.72f, 0.60f, 1f);
            colors.highlightedColor = new Color(0.70f, 0.90f, 0.72f, 1f);
            colors.pressedColor = new Color(0.94f, 0.86f, 0.52f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.42f, 0.54f, 0.48f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            copyButton.colors = colors;
            UnityEngine.UI.Navigation navigation = copyButton.navigation;
            navigation.mode = UnityEngine.UI.Navigation.Mode.None;
            copyButton.navigation = navigation;
            copyButton.onClick.AddListener(delegate
            {
                if (string.IsNullOrEmpty(_inspectorItemId)) return;
                GUIUtility.systemCopyBuffer = _inspectorItemId;
                VerboseLog("[ItemIntelligence] Item ID copied: " + _inspectorItemId + ".");
            });
        }

        private static void CreateBrowserPreviewIcon()
        {
            GameObject preview = new GameObject("ItemPreview");
            preview.transform.SetParent(_inspectorRoot.transform, false);

            RectTransform rt = preview.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(18f, -8f);
            rt.sizeDelta = new Vector2(48f, 48f);

            Image bg = preview.AddComponent<Image>();
            bg.color = new Color(0.018f, 0.055f, 0.046f, 0.92f);
            bg.raycastTarget = true;

            Outline outline = preview.AddComponent<Outline>();
            outline.effectColor = new Color(0.34f, 0.67f, 0.53f, 0.92f);
            outline.effectDistance = new Vector2(1f, -1f);

            GameObject iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(preview.transform, false);
            RectTransform iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(40f, 40f);

            _browserPreviewImage = iconGo.AddComponent<Image>();
            _browserPreviewImage.preserveAspect = true;
            _browserPreviewImage.raycastTarget = false;

            // Ported literally from the working LoadoutPresets R18 architecture:
            // the native handler lives on the same raycast target as the icon and the
            // EventSystem calls it normally. A separate guard only raises the tooltip
            // canvas after ItemTooltipHandler has created it.
            if (_compatTooltip)
            {
                _browserPreviewTooltipHandler =
                    preview.AddComponent<ItemTooltipHandler>();

                if (preview.GetComponent<BrowserModalTooltipLayerGuard>() == null)
                    preview.AddComponent<BrowserModalTooltipLayerGuard>();
            }
            else
            {
                _browserPreviewTooltipHandler = null;
            }
        }

        private static void CreateBrowserSearchDropdown()
        {
            _browserSearchDropdown = new GameObject("GlobalItemSearchDropdown");
            _browserSearchDropdown.transform.SetParent(_inspectorRoot.transform, false);

            RectTransform dropdownRt = _browserSearchDropdown.AddComponent<RectTransform>();
            dropdownRt.anchorMin = new Vector2(0f, 1f);
            dropdownRt.anchorMax = new Vector2(0f, 1f);
            dropdownRt.pivot = new Vector2(0f, 1f);
            dropdownRt.anchoredPosition = new Vector2(18f, -109f);
            dropdownRt.sizeDelta = new Vector2(700f, BrowserSearchVisibleRows * 35f + 8f);

            Image dropdownBg = _browserSearchDropdown.AddComponent<Image>();
            dropdownBg.color = new Color(0.007f, 0.026f, 0.022f, 0.995f);
            dropdownBg.raycastTarget = true;

            Outline dropdownOutline = _browserSearchDropdown.AddComponent<Outline>();
            dropdownOutline.effectColor = new Color(0.32f, 0.69f, 0.54f, 0.96f);
            dropdownOutline.effectDistance = new Vector2(1f, -1f);

            for (int i = 0; i < BrowserSearchVisibleRows; i++)
            {
                int captured = i;

                GameObject row = new GameObject("SearchResult_" + i.ToString(CultureInfo.InvariantCulture));
                row.transform.SetParent(_browserSearchDropdown.transform, false);

                RectTransform rowRt = row.AddComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0f, 1f);
                rowRt.anchorMax = new Vector2(0f, 1f);
                rowRt.pivot = new Vector2(0f, 1f);
                rowRt.anchoredPosition = new Vector2(4f, -(4f + i * 35f));
                rowRt.sizeDelta = new Vector2(692f, 33f);

                Image rowBg = row.AddComponent<Image>();
                rowBg.color = i % 2 == 0
                    ? new Color(0.023f, 0.065f, 0.053f, 0.98f)
                    : new Color(0.014f, 0.044f, 0.038f, 0.98f);
                rowBg.raycastTarget = true;

                Button button = row.AddComponent<Button>();
                button.targetGraphic = rowBg;
                button.transition = Selectable.Transition.ColorTint;

                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.72f, 1.00f, 0.79f, 1f);
                colors.pressedColor = new Color(0.96f, 0.88f, 0.58f, 1f);
                colors.selectedColor = colors.highlightedColor;
                colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.06f;
                button.colors = colors;

                button.onClick.AddListener(delegate
                {
                    string itemId = BrowserSearchRowItemIds[captured];
                    if (!string.IsNullOrEmpty(itemId))
                        SelectBrowserSearchItem(itemId);
                });

                GameObject iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(row.transform, false);
                RectTransform iconRt = iconGo.AddComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(8f, 0f);
                iconRt.sizeDelta = new Vector2(24f, 24f);

                Image icon = iconGo.AddComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.enabled = false;
                AttachBrowserItemTooltipTarget(icon);

                GameObject nameGo = CreateBrowserText("Name", row.transform,
                    new Vector2(40f, 0f), new Vector2(466f, 33f),
                    16f, new Color(0.68f, 0.87f, 0.68f, 1f), FontStyles.Normal,
                    TextAlignmentOptions.MidlineLeft);

                GameObject idGo = CreateBrowserText("Id", row.transform,
                    new Vector2(508f, 0f), new Vector2(176f, 33f),
                    11f, new Color(0.30f, 0.53f, 0.47f, 1f), FontStyles.Normal,
                    TextAlignmentOptions.MidlineRight);

                BrowserSearchRowRoots[i] = row;
                BrowserSearchRowNames[i] = nameGo.GetComponent<TMP_Text>();
                BrowserSearchRowIds[i] = idGo.GetComponent<TMP_Text>();
                BrowserSearchRowIcons[i] = icon;
                BrowserSearchRowButtons[i] = button;
                BrowserSearchRowItemIds[i] = string.Empty;

                row.SetActive(false);
            }

            _browserSearchScrollbar = CreateBrowserPageScrollbar(
                "SearchPageScrollbar",
                _browserSearchDropdown.transform,
                new Vector2(687f, -4f),
                new Vector2(8f, BrowserSearchVisibleRows * 35f - 8f),
                HandleBrowserSearchScrollbar);

            _browserSearchDropdown.SetActive(false);
        }

        private static void RenderBrowserSearchCurrentPage()
        {
            int total = BrowserSearchCurrentMatches.Count;
            int maxOffset = Math.Max(0, total - BrowserSearchVisibleRows);
            _browserSearchScrollOffset = Mathf.Clamp(_browserSearchScrollOffset, 0, maxOffset);

            int start = _browserSearchScrollOffset;
            for (int i = 0; i < BrowserSearchVisibleRows; i++)
            {
                GameObject row = BrowserSearchRowRoots[i];
                if (row == null) continue;
                int matchIndex = start + i;

                if (matchIndex >= total)
                {
                    BrowserSearchRowItemIds[i] = string.Empty;
                    if (BrowserSearchRowIcons[i] != null)
                        SetBrowserItemTooltipTarget(
                            BrowserSearchRowIcons[i], string.Empty, false);
                    if (BrowserSearchRowButtons[i] != null)
                        SetBrowserInteractableIfChanged(BrowserSearchRowButtons[i], false);
                    SetBrowserActiveIfChanged(row, false);
                    continue;
                }

                BrowserSearchMatch match = BrowserSearchCurrentMatches[matchIndex];
                string display = match.DisplayName;
                if (string.IsNullOrEmpty(display))
                    display = HumanizeIdentifier(match.ItemId);

                BrowserSearchRowItemIds[i] = match.ItemId;
                if (BrowserSearchRowNames[i] != null)
                    SetBrowserTextIfChanged(BrowserSearchRowNames[i], NormalizeGameText(display));
                if (BrowserSearchRowIds[i] != null)
                    SetBrowserTextIfChanged(BrowserSearchRowIds[i], match.ItemId);

                Image icon = BrowserSearchRowIcons[i];
                if (icon != null)
                {
                    Sprite nextIcon = TryResolveItemSmallIcon(match.ItemId);
                    SetBrowserImageSpriteIfChanged(icon, nextIcon);
                    SetBrowserImageEnabledIfChanged(icon, nextIcon != null);
                    SetBrowserItemTooltipTarget(icon, match.ItemId, icon.enabled);
                }

                if (BrowserSearchRowButtons[i] != null)
                    SetBrowserInteractableIfChanged(BrowserSearchRowButtons[i], true);
                SetBrowserActiveIfChanged(row, true);
            }

            UpdateBrowserSearchStatus();
            SyncBrowserContinuousScrollbar(_browserSearchScrollbar, total, BrowserSearchVisibleRows, _browserSearchScrollOffset);
            if (total == 0)
            {
                HideBrowserSearchDropdown();
                return;
            }

            SetBrowserActiveIfChanged(_browserSearchDropdown, true);
            _browserSearchDropdown.transform.SetAsLastSibling();
        }

        private static void UpdateBrowserSearchStatus()
        {
            if (_browserSearchInput != null && _browserSearchInput.placeholder != null)
            {
                TMP_Text placeholder = _browserSearchInput.placeholder as TMP_Text;
                if (placeholder != null)
                    SetBrowserTextIfChanged(placeholder, NormalizeModUiText(Ui(ModderMode ? "ui.search_item_modder" : "ui.search_item")));
            }

            if (_browserSearchStatusText == null) return;

            bool hasQuery =
                _browserSearchInput != null &&
                !string.IsNullOrEmpty(NormalizeBrowserSearchText(_browserSearchInput.text));

            if (hasQuery)
            {
                int first = _browserSearchLastResultCount <= 0 ? 0 : _browserSearchScrollOffset + 1;
                int last = Math.Min(_browserSearchLastResultCount, _browserSearchScrollOffset + BrowserSearchVisibleRows);
                string range = _browserSearchLastResultCount > BrowserSearchVisibleRows
                    ? "  /  " + first.ToString(CultureInfo.InvariantCulture) + "-" +
                      last.ToString(CultureInfo.InvariantCulture)
                    : string.Empty;
                SetBrowserTextIfChanged(_browserSearchStatusText, NormalizeGameText(
                    _browserSearchLastResultCount.ToString(CultureInfo.InvariantCulture) + range));
                return;
            }

            if (_browserSearchWarmupActive && BrowserSearchIndexItemIds.Count > 0)
            {
                int percent = (int)((long)_browserSearchWarmupIndex * 100L / BrowserSearchIndexItemIds.Count);
                SetBrowserTextIfChanged(_browserSearchStatusText, NormalizeGameText(
                    percent.ToString(CultureInfo.InvariantCulture) + "%"));
            }
            else
            {
                SetBrowserTextIfChanged(_browserSearchStatusText, NormalizeGameText(
                    BrowserSearchIndexItemIds.Count.ToString(CultureInfo.InvariantCulture)));
            }
        }

        private static GameObject CreateBrowserText(string name, Transform parent, Vector2 position, Vector2 size,
            float fontSize, Color color, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            ConfigureInspectorText(tmp, fontSize, color, style);
            tmp.alignment = alignment;
            SetBrowserWordWrappingIfChanged(tmp, false);
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
                        if (string.Equals(name, "Label", StringComparison.Ordinal))
            {
                Outline outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.04f, 0.16f, 0.12f, 0.95f);
                outline.effectDistance = new Vector2(1f, -1f);
            }
            return go;
        }

        private static void CreateBrowserRule(Transform parent, float y)
        {
            GameObject line = new GameObject("Rule_" + ((int)y).ToString(CultureInfo.InvariantCulture));
            line.transform.SetParent(parent, false);
            RectTransform rt = line.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(12f, -y);
            rt.sizeDelta = new Vector2(712f, 1f);
            Image image = line.AddComponent<Image>();
            image.color = new Color(0.24f, 0.55f, 0.47f, 0.85f);
            image.raycastTarget = false;
        }

        private static Scrollbar CreateBrowserPageScrollbar(
            string name,
            Transform parent,
            Vector2 position,
            Vector2 size,
            Action<float> onValueChanged)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);

            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            Image track = root.AddComponent<Image>();
            track.color = new Color(0.010f, 0.038f, 0.032f, 0.96f);
            track.raycastTarget = true;

            Outline trackOutline = root.AddComponent<Outline>();
            trackOutline.effectColor = new Color(0.22f, 0.52f, 0.43f, 0.88f);
            trackOutline.effectDistance = new Vector2(1f, -1f);

            GameObject slidingArea = new GameObject("SlidingArea");
            slidingArea.transform.SetParent(root.transform, false);
            RectTransform slidingRt = slidingArea.AddComponent<RectTransform>();
            slidingRt.anchorMin = Vector2.zero;
            slidingRt.anchorMax = Vector2.one;
            slidingRt.pivot = new Vector2(0.5f, 0.5f);
            slidingRt.offsetMin = new Vector2(2f, 2f);
            slidingRt.offsetMax = new Vector2(-2f, -2f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(slidingArea.transform, false);
            RectTransform handleRt = handle.AddComponent<RectTransform>();
            handleRt.anchorMin = Vector2.zero;
            handleRt.anchorMax = Vector2.one;
            handleRt.pivot = new Vector2(0.5f, 0.5f);
            handleRt.offsetMin = Vector2.zero;
            handleRt.offsetMax = Vector2.zero;

            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.37f, 0.73f, 0.57f, 0.98f);
            handleImage.raycastTarget = true;

            Outline handleOutline = handle.AddComponent<Outline>();
            handleOutline.effectColor = new Color(0.63f, 0.91f, 0.68f, 0.88f);
            handleOutline.effectDistance = new Vector2(1f, -1f);

            Scrollbar scrollbar = root.AddComponent<Scrollbar>();
            scrollbar.handleRect = handleRt;
            scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.size = 1f;
            scrollbar.value = 1f;

            ColorBlock colors = scrollbar.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.78f, 1.00f, 0.82f, 1f);
            colors.pressedColor = new Color(1.00f, 0.90f, 0.58f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.46f, 0.58f, 0.50f, 0.72f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            scrollbar.colors = colors;

            UnityEngine.UI.Navigation navigation = scrollbar.navigation;
            navigation.mode = UnityEngine.UI.Navigation.Mode.None;
            scrollbar.navigation = navigation;

            if (onValueChanged != null)
                scrollbar.onValueChanged.AddListener(delegate(float value)
                {
                    if (!_browserScrollbarSync)
                        onValueChanged(value);
                });

            root.SetActive(false);
            return scrollbar;
        }

        private static void SyncBrowserContinuousScrollbar(
            Scrollbar scrollbar, int totalRows, int visibleRows, int offset)
        {
            if (scrollbar == null) return;
            int maxOffset = Math.Max(0, totalRows - visibleRows);
            bool visible = maxOffset > 0;
            if (scrollbar.gameObject.activeSelf != visible)
                scrollbar.gameObject.SetActive(visible);
            if (!visible) return;

            _browserScrollbarSync = true;
            try
            {
                if (scrollbar.numberOfSteps != 0) scrollbar.numberOfSteps = 0;
                float nextSize = Mathf.Clamp((float)visibleRows / Math.Max(1, totalRows), 0.08f, 0.92f);
                if (Mathf.Abs(scrollbar.size - nextSize) > 0.0001f) scrollbar.size = nextSize;
                float nextValue = 1f - ((float)Mathf.Clamp(offset, 0, maxOffset) / maxOffset);
                if (Mathf.Abs(scrollbar.value - nextValue) > 0.0001f) scrollbar.value = nextValue;
            }
            finally
            {
                _browserScrollbarSync = false;
            }
        }

        private static int BrowserOffsetFromScrollbarValue(float value, int totalRows, int visibleRows)
        {
            int maxOffset = Math.Max(0, totalRows - visibleRows);
            if (maxOffset <= 0) return 0;
            return Mathf.Clamp(
                Mathf.RoundToInt((1f - Mathf.Clamp01(value)) * maxOffset),
                0, maxOffset);
        }

        private static void HandleBrowserPageScrollbar(float value)
        {
            if (!_inspectorOpen || _browserCatalogOpen) return;
            int next = BrowserOffsetFromScrollbarValue(value, BrowserLines.Count, BrowserVisibleRows);
            if (next == BrowserNavigation.ScrollOffset) return;
            BrowserNavigation.SetScrollOffset(next);
            RenderBrowserRowsOnly();
        }

        private static void HandleBrowserCatalogScrollbar(float value)
        {
            if (!_inspectorOpen || !_browserCatalogOpen) return;
            int next = BrowserOffsetFromScrollbarValue(
                value, BrowserCatalogFilteredItemIds.Count, BrowserCatalogVisibleRows);
            if (next == _browserCatalogScrollOffset) return;
            _browserCatalogScrollOffset = next;
            RenderBrowserCatalogRows();
        }

        private static void HandleBrowserSearchScrollbar(float value)
        {
            if (!_inspectorOpen || _browserSearchDropdown == null || !_browserSearchDropdown.activeSelf)
                return;
            int next = BrowserOffsetFromScrollbarValue(
                value, BrowserSearchCurrentMatches.Count, BrowserSearchVisibleRows);
            if (next == _browserSearchScrollOffset) return;
            _browserSearchScrollOffset = next;
            RenderBrowserSearchCurrentPage();
        }

        private static void CaptureInspectorStyle(Component tooltip)
        {
            if (tooltip == null) return;
            try
            {
                TMP_Text[] texts = tooltip.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    TMP_Text candidate = texts[i];
                    if (candidate == null || candidate.font == null) continue;
                    _inspectorFont = candidate.font;
                    break;
                }

                // Font size is intentionally not inherited. Quasimorph uses multiple
                // canvases/scales; inheriting the numeric TMP size can produce giant text.
            }
            catch { }
        }

        private static void RefreshInspectorAnchorFromTooltip()
        {
            // Item Intelligence is a modal browser, not a tooltip follower. Always keep it
            // on the same side so Alt-Tab, hover changes and different inventory layouts
            // cannot make the window jump between left and right.
            _inspectorPinnedTooltipOnRight = false;
        }

        private static void PositionInspectorPanel()
        {
            if (_inspectorRect == null || _inspectorCanvas == null) return;

            if (_inspectorPinnedTooltipOnRight)
            {
                _inspectorRect.anchorMin = new Vector2(0f, 0.5f);
                _inspectorRect.anchorMax = new Vector2(0f, 0.5f);
                _inspectorRect.pivot = new Vector2(0f, 0.5f);
                _inspectorRect.anchoredPosition = new Vector2(26f, 0f);
            }
            else
            {
                _inspectorRect.anchorMin = new Vector2(1f, 0.5f);
                _inspectorRect.anchorMax = new Vector2(1f, 0.5f);
                _inspectorRect.pivot = new Vector2(1f, 0.5f);
                _inspectorRect.anchoredPosition = new Vector2(-26f, 0f);
            }

            ApplyBrowserViewport();
            if (BrowserExpanded)
            {
                _inspectorRect.anchorMin = new Vector2(0.5f, 0.5f);
                _inspectorRect.anchorMax = new Vector2(0.5f, 0.5f);
                _inspectorRect.pivot = new Vector2(0.5f, 0.5f);
                _inspectorRect.anchoredPosition = new Vector2(
                    ModderMode ? BrowserDrawerWidth * _browserViewport.Scale * 0.5f : 0f, 0f);
            }
            else
            {
                float margin = _browserViewport.CanvasWidth * (1f - BrowserScreenFraction) * 0.5f;
                _inspectorRect.anchoredPosition = new Vector2(_inspectorPinnedTooltipOnRight ? margin : -margin, 0f);
            }
            UpdateModderSpawnPanelPosition();
            _inspectorRoot.transform.SetAsLastSibling();
        }

        private static void RenderBrowser(string itemId)
        {
            if (_inspectorRoot == null) return;
            bool hasItem = !string.IsNullOrEmpty(itemId);
            bool measureTrade = hasItem && BrowserNavigation.Tab == (int)BrowserTabId.Trade;
            long renderStarted = measureTrade ? TradePerfTimestamp() : 0;

            ApplyBrowserViewport();
            EnsureLocalizationCacheLanguage();
            RefreshBrowserLanguageFonts();
            if (_inspectorTitle != null)
                SetBrowserTextIfChanged(_inspectorTitle, hasItem ? NormalizeGameText(LocalizeItem(itemId)) : NormalizeModUiText(Ui("ui.catalog")));
            if (_inspectorItemIdText != null)
                SetBrowserTextIfChanged(_inspectorItemIdText, hasItem ? NormalizeModUiText(Ui("ui.item_id")) + ": " + itemId : string.Empty);

            UpdateBrowserPreview(itemId);
            RefreshModderSpawnPanel();
            UpdateBrowserChromeLocalization();
            UpdateBrowserTabs();
            if (hasItem) UpdateBrowserStats(itemId);
            else SetBrowserTextIfChanged(_browserStatsText, string.Empty);
            UpdateBrowserTradeLayoutControls();

            ClearTradeRows();
            if (!measureTrade) ResetTradeFocus();
            BrowserLines.Clear();
            VisibleRewardLimits.Clear();
            _watchRecipeStations = false;
#if QII_UNITY_6000_6
            _unlockedProductionItems = null;
            _unlockedProductionResolveAttempted = false;
#endif
            if (!hasItem) BrowserLines.Add(BrowserLine.FullNote(Ui("ui.search_item")));
            else switch ((BrowserTabId)BrowserNavigation.Tab)
            {
                case BrowserTabId.Overview:
                    BuildBrowserOverview(itemId);
                    break;
                case BrowserTabId.Magnum:
                    if (ShowMagnumUses) { EnsureBrowserFactionColumnsUi(); BuildBrowserMagnum(itemId); }
                    break;
                case BrowserTabId.Recipes:
                    BuildBrowserRecipes(itemId);
                    break;
                case BrowserTabId.Trade:
                    // Trade and Factions share the four pooled table-column texts.
                    // Since v1.7.37 they are lazy, so Trade must explicitly materialize them too.
                    EnsureBrowserFactionColumnsUi();
                    BuildBrowserTrade(itemId);
                    break;
                case BrowserTabId.Ammo:
                    if (ShowAmmoRelations) BuildBrowserAmmo(itemId);
                    break;
                case BrowserTabId.Factions:
                    EnsureBrowserFactionColumnsUi();
                    BuildBrowserFactionTechnology(itemId);
                    break;
                case BrowserTabId.Loot:
                    // Loot reuses the same lazy pooled table columns as Trade/Factions.
                    // Materialize them before rendering or only the left column is visible
                    // when Loot is the first table tab opened in a fresh inspector session.
                    EnsureBrowserFactionColumnsUi();
                    EnsureBrowserLootProgressUi();
                    if (ShowSources) BuildBrowserLootSources(itemId);
                    break;
                default:
                    BrowserNavigation.StartItem((int)BrowserTabId.Overview);
                    BuildBrowserOverview(itemId);
                    break;
            }

            if (measureTrade) ShowTradeKeys();
            WrapBrowserNoteRows();
            if (BrowserLinesNeedRecipeContextUi()) EnsureBrowserRecipeContextUi();

            BrowserNavigation.ClampScrollOffset(BrowserLines.Count, BrowserVisibleRows);
            RenderBrowserRowsOnly();
            UpdateLootProgressUi();
            PositionInspectorPanel();
            if (measureTrade) RecordTradePerformance(TradePerfStage.Render, renderStarted);
        }



        private static void UpdateBrowserChromeLocalization()
        {
            bool ru = IsRussian();
            ApplyBrowserHelpReadability();

            if (_browserCloseText != null)
                SetBrowserTextIfChanged(_browserCloseText, GetBrowserCloseButtonLabel());

            if (_browserHelpText != null)
                SetBrowserTextIfChanged(_browserHelpText, GetBrowserNavigationHelp());

            UpdateBrowserViewportControls();
            LayoutBrowserViewportChrome();
            UpdateBrowserSearchStatus();
            UpdateBrowserCatalogButtonStyle();
            UpdateBrowserHeaderActions();
            UpdateBrowserTradeLayoutControls();
            if (_browserCatalogOpen) RefreshBrowserCatalog();
        }

        private static string GetBrowserTabLabel(int tab)
        {
            switch ((BrowserTabId)tab)
            {
                case BrowserTabId.Overview: return Ui("tab.overview");
                case BrowserTabId.Magnum: return Ui("tab.magnum");
                case BrowserTabId.Recipes: return Ui("tab.recipes");
                case BrowserTabId.Trade: return Ui("tab.trade");
                case BrowserTabId.Ammo: return Ui("tab.ammo");
                case BrowserTabId.Factions: return Ui("tab.factions");
                case BrowserTabId.Loot: return Ui("tab.loot");
                default: return string.Empty;
            }
        }

        private static void UpdateBrowserTabs()
        {
            float tabFontSize = GetBrowserInterfaceTabFontSize();

            for (int i = 0; i < BrowserTabCount; i++)
            {
                bool available = !string.IsNullOrEmpty(_inspectorItemId) && IsBrowserTabCompatibilityAvailable(i);
                bool selected = available && i == BrowserNavigation.Tab;
                TMP_Text tabText = BrowserTabTexts[i];
                if (tabText != null)
                {
                    SetBrowserTextIfChanged(tabText, NormalizeModUiText(GetBrowserInterfaceTabLabel(i, GetBrowserTabLabel(i))));
                    SetBrowserFontSizeIfChanged(tabText, tabFontSize);
                    // Only long labels may shrink, within a bounded range. Do not
                    // pre-shrink every label just because its language is CJK/Latin.
                    SetBrowserAutoSizingIfChanged(tabText, true);
                    SetBrowserFontSizeMinIfChanged(tabText, EnhancedReadability ? 13f : 12f);
                    SetBrowserFontSizeMaxIfChanged(tabText, tabFontSize);
                    SetBrowserWordWrappingIfChanged(tabText, false);
                    SetBrowserGraphicColorIfChanged(tabText, !available
                        ? new Color(0.38f, 0.38f, 0.38f, 1f)
                        : (selected
                            ? new Color(0.88f, 0.90f, 0.62f, 1f)
                            : BrowserAvailableTabColor));
                    UpdateBrowserTabInterfaceIconStyle(i, available, selected);
                }
                SetBrowserGraphicColorIfChanged(BrowserTabBackgrounds[i], selected
                    ? new Color(0.060f, 0.145f, 0.100f, 0.98f)
                    : new Color(0.025f, 0.065f, 0.055f, 0.92f));
            }
        }

        private static void BuildBrowserMagnumResearch(string itemId)
        {
            bool ru = IsRussian();

            if (!ShowMagnumUses) return;

            if (!_compatMagnum)
            {
                AddCompatibilityUnavailableLine("Magnum");
                return;
            }
            EnsureRuntimeIndexesReady();
            TryResolveMagnumProgressionLightweight();

            List<MagnumUse> uses;
            if (!MagnumUses.TryGetValue(itemId, out uses) || uses == null || uses.Count == 0)
            {
                int required = GetVisibleMagnumRequired(itemId);
                if (required > 0)
                {
                    BrowserLines.Add(BrowserLine.Section(Ui("label.magnum")));
                    BrowserLines.Add(BrowserLine.Accent(Ui("ui.total_remaining"), required.ToString(CultureInfo.InvariantCulture)));
                    BrowserLines.Add(BrowserLine.FullNote(Ui("ui.vanilla_exposes_the_remaining_total_but_the_rela")));
                }
                else if (ShowFutureMagnumUses)
                    BrowserLines.Add(BrowserLine.FullNote(Ui("ui.no_related_magnum_research_was_found")));
                return;
            }

            if (!ShowFutureMagnumUses)
            {
                bool anyVisibleUse = false;
                for (int i = 0; i < uses.Count; i++)
                {
                    MagnumUse use = uses[i];
                    if (use == null) continue;
                    bool? purchased = CallBool(_magnumProgression, "IsPerkPurchased", use.PerkId);
                    if (purchased.HasValue && !purchased.Value)
                    {
                        bool? available = CallBool(_magnumProgression, "IsAvailableToUpgrade", use.PerkId);
                        if (!available.HasValue || !available.Value) continue;
                    }
                    anyVisibleUse = true;
                    break;
                }
                if (!anyVisibleUse) return;
            }

            int current = 0;
            int future = 0;
            int completed = 0;
            int unknownState = 0;
            int unknownRequired = 0;
            BrowserLines.Add(BrowserLine.Section(Ui("ui.magnum_research_2")));

            for (int i = 0; i < uses.Count; i++)
            {
                MagnumUse use = uses[i];
                if (use == null) continue;

                bool? purchased = CallBool(_magnumProgression, "IsPerkPurchased", use.PerkId);
                string state;
                if (!purchased.HasValue)
                {
                    state = Ui("ui.state_unknown");
                    unknownState++;
                    unknownRequired += Math.Max(0, use.Quantity);
                }
                else if (purchased.Value)
                {
                    state = Ui("ui.completed");
                    completed++;
                }
                else
                {
                    bool? available = CallBool(_magnumProgression, "IsAvailableToUpgrade", use.PerkId);
                    if (available.HasValue && available.Value)
                    {
                        state = Ui("ui.available");
                        current += use.Quantity;
                    }
                    else
                    {
                        if (!ShowFutureMagnumUses) continue;
                        state = Ui("ui.locked");
                        future += use.Quantity;
                    }
                }

                string route = BuildMagnumResearchRoute(use, ru);
                BrowserLines.Add(BrowserLine.MagnumResearchRow(
                    route,
                    "x" + use.Quantity.ToString(CultureInfo.InvariantCulture),
                    state));
            }

            BrowserLines.Add(BrowserLine.Section(Ui("ui.status")));
            if (completed > 0) BrowserLines.Add(BrowserLine.Normal(Ui("ui.completed_research"), completed.ToString(CultureInfo.InvariantCulture)));
            if (current > 0) BrowserLines.Add(BrowserLine.Normal(Ui("ui.available_now"), current.ToString(CultureInfo.InvariantCulture)));
            if (ShowFutureMagnumUses && future > 0)
                BrowserLines.Add(BrowserLine.Normal(Ui("ui.in_locked_branches"), future.ToString(CultureInfo.InvariantCulture)));

            int vanillaTotal = GetSafeMagnumRequired(itemId);
            int openResearchTotal = current +
                (ShowFutureMagnumUses ? unknownRequired + future : 0);

            // If MagnumProgression returned a definite purchased state for every linked
            // research, the per-research graph is more informative than vanilla /N.
            // In particular, "all linked research completed" must mean zero remaining.
            int effectiveTotal = ShowFutureMagnumUses && unknownState > 0
                ? vanillaTotal
                : openResearchTotal;

            BrowserLines.Add(BrowserLine.Accent(
                Ui("ui.required_for_open_research"),
                effectiveTotal.ToString(CultureInfo.InvariantCulture)));

            PriceSnapshot price;
            if (PriceByItem.TryGetValue(itemId, out price))
            {
                BrowserLines.Add(BrowserLine.Normal(Ui("ui.owned"), price.Owned.ToString(CultureInfo.InvariantCulture)));
                if (ShowMagnumSurplus)
                    BrowserLines.Add(BrowserLine.Normal(Ui("ui.after_open_research"),
                        Math.Max(0, price.Owned - effectiveTotal).ToString(CultureInfo.InvariantCulture)));
            }

            if (effectiveTotal == 0 && completed > 0 && unknownState == 0)
                BrowserLines.Add(BrowserLine.FullNote(Ui("ui.all_related_research_is_already_completed")));

            if (ShowFutureMagnumUses && unknownState > 0 && vanillaTotal != openResearchTotal)
            {
                Debug.LogWarning("[ItemIntelligence] Magnum remaining mismatch for " + itemId +
                    ": vanilla=" + vanillaTotal +
                    ", indexedOpen=" + openResearchTotal +
                    ", unknownStates=" + unknownState + ".");
            }
        }

        private static void BuildBrowserRecipes(string itemId)
        {
            bool ru = IsRussian();
            bool hasDecay = AppendItemDecayRelations(itemId);

            bool recipesAvailable = ShowRecipes && _compatRecipes;
            bool disassemblyAvailable = _compatDisassembly;

            if (!recipesAvailable && !disassemblyAvailable)
            {
                if (ShowRecipes) AddCompatibilityUnavailableLine("Recipes");
                AddCompatibilityUnavailableLine("Disassembly");

                return;
            }

            string relationId =
                ResolveStaticRelationItemId(itemId);

            List<RecipeUse> used = null;
            List<RecipeDef> crafted = null;
            List<StationProductionRelation> stationProduced = null;
            List<StationProductionRelation> stationUsed = null;
            List<DisassemblyOutput> disassembly = null;
            List<DisassemblySource> disassemblySources = null;

            bool hasUsed =
                recipesAvailable &&
                UsedInRecipes.TryGetValue(
                    relationId,
                    out used) &&
                used != null &&
                used.Count > 0;

            bool hasCrafted =
                recipesAvailable &&
                CraftedFromRecipes.TryGetValue(
                    relationId,
                    out crafted) &&
                crafted != null &&
                crafted.Count > 0;

            bool hasStationProduced =
                recipesAvailable &&
                StationProductionByOutputItem.TryGetValue(
                    relationId,
                    out stationProduced) &&
                stationProduced != null &&
                stationProduced.Count > 0;

            bool hasStationUsed =
                recipesAvailable &&
                StationProductionByInputItem.TryGetValue(
                    relationId,
                    out stationUsed) &&
                stationUsed != null &&
                stationUsed.Count > 0;

            bool hasDisassembly =
                disassemblyAvailable &&
                DisassemblyOutputsByItem.TryGetValue(
                    itemId,
                    out disassembly) &&
                disassembly != null &&
                disassembly.Count > 0;

            bool hasDisassemblySources =
                disassemblyAvailable &&
                _disassemblyWarmupComplete &&
                DisassemblySourcesByOutputItem.TryGetValue(
                    itemId,
                    out disassemblySources) &&
                disassemblySources != null &&
                disassemblySources.Count > 0;

            if (!hasUsed && !hasCrafted && !hasStationProduced && !hasStationUsed && !hasDisassembly && !hasDisassemblySources)
            {
                if (hasDecay) return;
                if (_disassemblyWarmupActive)
                {
                    int pct = DisassemblyWarmupItems.Count <= 0 ? 0 :
                        Mathf.Clamp((_disassemblyWarmupIndex * 100) / DisassemblyWarmupItems.Count, 0, 100);
                    BrowserLines.Add(BrowserLine.Note((Ui("ui.disassembly_index")) +
                        pct.ToString(CultureInfo.InvariantCulture) + "%"));
                }
                else
                {
                    if (recipesAvailable && disassemblyAvailable)
                    {
                        BrowserLines.Add(
                            BrowserLine.Note(
                                Ui("ui.no_recipe_or_disassembly_relationships")));
                    }
                    else if (recipesAvailable)
                    {
                        BrowserLines.Add(
                            BrowserLine.Note(
                                Ui("ui.no_recipe_relationships")));

                        AddCompatibilityUnavailableLine(
                            "Disassembly");
                    }
                    else if (disassemblyAvailable)
                    {
                        BrowserLines.Add(
                            BrowserLine.Note(
                                Ui("ui.no_disassembly_relationships")));
                    }
                }
                return;
            }

            if (UsesInheritedStaticRelations(itemId))
                AddModifiedRelationBrowserNote(itemId);

            if (hasUsed)
            {
                Dictionary<string, RecipeUseGroup> groups = new Dictionary<string, RecipeUseGroup>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < used.Count; i++)
                {
                    RecipeUse use = used[i];
                    if (use == null || string.IsNullOrEmpty(use.OutputItemId)) continue;
                    string key = use.OutputItemId + "|" + use.Kind;
                    RecipeUseGroup group;
                    if (!groups.TryGetValue(key, out group))
                    {
                        group = new RecipeUseGroup(use.OutputItemId, use.Kind);
                        groups[key] = group;
                    }

                    group.Variants++;
                    if (!string.IsNullOrEmpty(use.RecipeId) && !group.RecipeIds.Contains(use.RecipeId))
                        group.RecipeIds.Add(use.RecipeId);
                    if (group.MinQuantity <= 0 || use.Quantity < group.MinQuantity) group.MinQuantity = use.Quantity;
                    if (use.Quantity > group.MaxQuantity) group.MaxQuantity = use.Quantity;
                }

                List<RecipeUseGroup> ordered = ConsolidateRecipeUseFamilies(new List<RecipeUseGroup>(groups.Values));
                BrowserLines.Add(BrowserLine.Section((Ui("ui.used_in_2")) + "  /  " + ordered.Count.ToString(CultureInfo.InvariantCulture)));
                ordered.Sort(delegate(RecipeUseGroup a, RecipeUseGroup b)
                {
                    return string.Compare(LocalizeItem(a.OutputItemId), LocalizeItem(b.OutputItemId), StringComparison.OrdinalIgnoreCase);
                });

                for (int i = 0; i < ordered.Count; i++)
                {
                    RecipeUseGroup group = ordered[i];
                    string quantity = group.MinQuantity == group.MaxQuantity
                        ? "x" + group.MinQuantity.ToString(CultureInfo.InvariantCulture)
                        : "x" + group.MinQuantity.ToString(CultureInfo.InvariantCulture) + "-" + group.MaxQuantity.ToString(CultureInfo.InvariantCulture);
                    string right = quantity + "  /  " + LocalizeKind(group.Kind, ru);
                    if (group.Variants > 1)
                        right += "  /  " + group.Variants.ToString(CultureInfo.InvariantCulture) + (Ui("ui.var"));

                    string chipItemId = group.Kind == "Production" && RecipeChipSourcesReady()
                        ? GetFamilyPrimaryDatadisk(group.OutputItemIds) : string.Empty;
                    int chipStatus = GetFamilyDatadiskStatus(group.OutputItemIds, chipItemId);
                    string unlock = RecipeChipUnlockId(chipItemId, group.OutputItemId);
                    if (string.IsNullOrEmpty(unlock) && !string.IsNullOrEmpty(chipItemId))
                        foreach (string output in group.OutputItemIds)
                        {
                            unlock = RecipeChipUnlockId(chipItemId, output);
                            if (!string.IsNullOrEmpty(unlock)) break;
                        }
                    BrowserLines.Add(BrowserLine.RecipeItem(group.OutputItemId, right, chipItemId, chipStatus, unlock));
                }
            }

            if (hasCrafted)
            {
                BrowserLines.Add(BrowserLine.Section((Ui("ui.crafted_from_2")) + "  /  " + crafted.Count.ToString(CultureInfo.InvariantCulture)));
                for (int r = 0; r < crafted.Count; r++)
                {
                    RecipeDef recipe = crafted[r];
                    if (recipe == null) continue;
                    AddRecipeDetails(recipe, r + 1, ru);
                }
            }

            if (hasDisassembly)
            {
                bool randomDisassemblyPool = IsRandomDisassemblyPool(itemId, disassembly);

                BrowserLines.Add(BrowserLine.Section(
                    (Ui("ui.disassembly_outputs")) +
                    "  /  " + disassembly.Count.ToString(CultureInfo.InvariantCulture)));

                if (randomDisassemblyPool)
                    BrowserLines.Add(BrowserLine.Note(Ui("ui.possible_outcomes")));

                List<DisassemblyOutput> orderedOutputs = new List<DisassemblyOutput>(disassembly);
                orderedOutputs.Sort(delegate(DisassemblyOutput a, DisassemblyOutput b)
                {
                    return string.Compare(LocalizeItem(a.ItemId), LocalizeItem(b.ItemId), StringComparison.OrdinalIgnoreCase);
                });

                for (int i = 0; i < orderedOutputs.Count; i++)
                {
                    DisassemblyOutput output = orderedOutputs[i];
                    if (output == null || string.IsNullOrEmpty(output.ItemId)) continue;
                    BrowserLines.Add(BrowserLine.Item(output.ItemId, FormatDisassemblyOutput(output, ru)));
                }
            }

            if (hasDisassemblySources)
            {
                List<DisassemblySource> orderedSources = new List<DisassemblySource>(disassemblySources);
                orderedSources.Sort(delegate(DisassemblySource a, DisassemblySource b)
                {
                    return string.Compare(LocalizeItem(a.ItemId), LocalizeItem(b.ItemId), StringComparison.OrdinalIgnoreCase);
                });

                BrowserLines.Add(BrowserLine.Section(
                    Ui("ui.obtained_by_disassembling") +
                    "  /  " + orderedSources.Count.ToString(CultureInfo.InvariantCulture)));

                for (int i = 0; i < orderedSources.Count; i++)
                {
                    DisassemblySource source = orderedSources[i];
                    if (source == null || string.IsNullOrEmpty(source.ItemId)) continue;
                    BrowserLines.Add(BrowserLine.Item(source.ItemId, FormatDisassemblySource(source, ru)));
                }
            }

            if (hasStationProduced || hasStationUsed)
            {
                BrowserLines.Add(BrowserLine.FullNote(Ui("ui.station_production_note")));

                if (hasStationProduced)
                {
                    BrowserLines.Add(BrowserLine.FullSection(
                        Ui("ui.station_production_produced_from") + "  /  " +
                        stationProduced.Count.ToString(CultureInfo.InvariantCulture)));
                    AddBrowserStationProductionRelations(stationProduced, true);
                }

                if (hasStationUsed)
                {
                    BrowserLines.Add(BrowserLine.FullSection(
                        Ui("ui.station_production_used_to_produce") + "  /  " +
                        stationUsed.Count.ToString(CultureInfo.InvariantCulture)));
                    AddBrowserStationProductionRelations(stationUsed, false);
                }
            }
        }

        private static void ConfigureInspectorText(TMP_Text text, float size, Color color, FontStyles style)
        {
            if (text == null) return;
            ApplyUiFont(text);
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Truncate;
            text.margin = new Vector4(6f, 0f, 6f, 0f);
        }

        private static void AddModifiedRelationBrowserNote(string itemId)
        {
            if (!UsesInheritedStaticRelations(itemId))
                return;

            string baseId = ResolveStaticRelationItemId(itemId);
            string baseName = NormalizeGameText(LocalizeItem(baseId));

            if (string.IsNullOrEmpty(baseName) ||
                string.Equals(baseName, baseId, StringComparison.OrdinalIgnoreCase))
                baseName = HumanizeIdentifier(baseId);

            BrowserLines.Add(BrowserLine.Note(Ui("note.improved_variant")));
        }
    }
}
