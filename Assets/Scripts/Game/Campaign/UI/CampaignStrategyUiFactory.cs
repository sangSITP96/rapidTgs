using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Campaign.UI
{
    public static class CampaignStrategyUiFactory
    {
        private static readonly Color PanelBg = new Color(0.10f, 0.09f, 0.08f, 0.97f);
        private static readonly Color PanelInner = new Color(0.14f, 0.12f, 0.10f, 0.55f);
        private static readonly Color Gold = new Color(0.78f, 0.64f, 0.32f, 1f);
        private static readonly Color GoldSoft = new Color(0.78f, 0.64f, 0.32f, 0.85f);
        private static readonly Color Parchment = new Color(0.86f, 0.80f, 0.68f, 0.98f);
        private static readonly Color DurationBox = new Color(0.90f, 0.84f, 0.70f, 0.98f);
        private static readonly Color Ink = new Color(0.16f, 0.12f, 0.08f, 1f);
        private static readonly Color InkMuted = new Color(0.35f, 0.28f, 0.20f, 1f);
        private static readonly Color SectionMuted = new Color(0.42f, 0.34f, 0.24f, 1f);
        private static readonly Color SelectBtn = new Color(0.18f, 0.14f, 0.10f, 1f);
        private static readonly Color BackBtn = new Color(0.22f, 0.18f, 0.14f, 1f);

        public static CampaignStrategyPopupView CreateRuntime(Transform parent)
        {
            var root = new GameObject("CampaignStrategyPopup", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(860f, 860f);
            root.GetComponent<Image>().color = PanelBg;

            AddFrameOverlay(root.transform, "GoldFrameOuter", Gold, inset: 0f, thickness: 3f);
            AddFrameOverlay(root.transform, "GoldFrameInner", GoldSoft, inset: 6f, thickness: 1.5f);

            var view = root.AddComponent<CampaignStrategyPopupView>();

            TMP_Text title = AddTmp(root.transform, "Title", "CAMPAIGN STRATEGIES", 26, FontStyles.Bold);
            Stretch(title.rectTransform, 0.90f, 0.97f, 28f, 150f);
            title.alignment = TextAlignmentOptions.Left;
            title.color = Gold;

            TMP_Text subtitle = AddTmp(
                root.transform,
                "Subtitle",
                "The General has tested thousands of troop combinations. Choose a strategy to use for this campaign.",
                13,
                FontStyles.Normal);
            Stretch(subtitle.rectTransform, 0.84f, 0.895f, 28f, 150f);
            subtitle.color = new Color(0.92f, 0.90f, 0.84f, 1f);
            subtitle.alignment = TextAlignmentOptions.TopLeft;
            subtitle.enableWordWrapping = true;

            var durationBox = new GameObject(
                "DurationBox",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline));
            durationBox.transform.SetParent(root.transform, false);
            var durationRt = durationBox.GetComponent<RectTransform>();
            durationRt.anchorMin = new Vector2(1f, 1f);
            durationRt.anchorMax = new Vector2(1f, 1f);
            durationRt.pivot = new Vector2(1f, 1f);
            durationRt.sizeDelta = new Vector2(168f, 64f);
            durationRt.anchoredPosition = new Vector2(-18f, -16f);
            durationBox.GetComponent<Image>().color = DurationBox;
            var durationOutline = durationBox.GetComponent<Outline>();
            durationOutline.effectColor = Gold;
            durationOutline.effectDistance = new Vector2(2f, -2f);

            TMP_Text duration = AddTmp(
                durationBox.transform,
                "Duration",
                "CAMPAIGN DURATION\n72 HOURS",
                12,
                FontStyles.Bold);
            StretchFull(duration.rectTransform);
            duration.alignment = TextAlignmentOptions.Center;
            duration.color = Ink;
            duration.richText = true;
            duration.enableWordWrapping = true;
            var durationPad = duration.gameObject.AddComponent<LayoutElement>();
            durationPad.ignoreLayout = true;

            var scrollGo = new GameObject("StrategyListScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(root.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.03f, 0.105f);
            scrollRt.anchorMax = new Vector2(0.97f, 0.825f);
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;
            scrollGo.GetComponent<Image>().color = PanelInner;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewport.GetComponent<RectTransform>();
            StretchFull(viewportRt);
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;

            var fitter = content.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewportRt;
            scroll.content = contentRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;

            Button back = AddButton(root.transform, "BackButton", "BACK", BackBtn);
            PlaceButton(back.GetComponent<RectTransform>(), 0.32f, 0.68f, 0.025f, 0.085f);
            var backOutline = back.gameObject.AddComponent<Outline>();
            backOutline.effectColor = GoldSoft;
            backOutline.effectDistance = new Vector2(1.5f, -1.5f);

            CampaignStrategyRowView rowPrefab = CreateRowPrefabTemplate();
            rowPrefab.transform.SetParent(root.transform, false);
            rowPrefab.gameObject.SetActive(false);

            view.Setup(root, title, subtitle, duration, content.transform, rowPrefab, back);
            root.SetActive(false);
            return view;
        }

        public static CampaignStrategyRowView CreateRowPrefabTemplate()
        {
            var root = new GameObject(
                "CampaignStrategyRow",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(LayoutElement));

            var rootImg = root.GetComponent<Image>();
            rootImg.color = Parchment;

            var rowOutline = root.GetComponent<Outline>();
            rowOutline.effectColor = Gold;
            rowOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var rootLe = root.GetComponent<LayoutElement>();
            rootLe.minHeight = 150f;
            rootLe.flexibleWidth = 1f;

            var rootVlg = root.GetComponent<VerticalLayoutGroup>();
            rootVlg.padding = new RectOffset(10, 10, 8, 8);
            rootVlg.spacing = 4f;
            rootVlg.childControlHeight = true;
            rootVlg.childControlWidth = true;
            rootVlg.childForceExpandHeight = false;
            rootVlg.childForceExpandWidth = true;

            var rootFitter = root.GetComponent<ContentSizeFitter>();
            rootFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            rootFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var highlight = CreateIgnoredOverlay(
                root.transform,
                "Highlight",
                new Color(0.78f, 0.64f, 0.32f, 0.16f));
            highlight.enabled = false;

            var accentImg = CreateIgnoredOverlay(root.transform, "AccentBar", Gold);
            accentImg.enabled = false;

            Transform header = CreateHorizontal(root.transform, "Header", 8f);
            header.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            AddLayoutElement(header.gameObject, preferredHeight: 28f, flexibleWidth: 1f);

            var badgeGo = new GameObject(
                "RankBadge",
                typeof(RectTransform),
                typeof(Image),
                typeof(LayoutElement));
            badgeGo.transform.SetParent(header, false);
            badgeGo.GetComponent<Image>().color = new Color(0.18f, 0.14f, 0.10f, 1f);
            var badgeLe = badgeGo.GetComponent<LayoutElement>();
            badgeLe.preferredWidth = 28f;
            badgeLe.preferredHeight = 28f;
            badgeLe.flexibleWidth = 0f;

            TMP_Text badge = AddTmp(badgeGo.transform, "Rank", "1", 16, FontStyles.Bold);
            StretchFull(badge.rectTransform);
            badge.alignment = TextAlignmentOptions.Center;
            badge.color = Gold;

            TMP_Text title = AddTmp(header, "Title", "Commanders —", 16, FontStyles.Bold);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.color = Ink;
            AddLayoutElement(title.gameObject, preferredHeight: 28f, flexibleWidth: 1f);

            TMP_Text r2 = AddTmp(header, "R2", "R² —", 13, FontStyles.Bold);
            r2.color = new Color(0.18f, 0.55f, 0.28f, 1f);
            r2.alignment = TextAlignmentOptions.MidlineRight;
            AddLayoutElement(r2.gameObject, preferredWidth: 72f, preferredHeight: 28f, flexibleWidth: 0f);

            var preferredChip = new GameObject(
                "PreferredChip",
                typeof(RectTransform),
                typeof(Image),
                typeof(LayoutElement),
                typeof(HorizontalLayoutGroup));
            preferredChip.transform.SetParent(header, false);
            preferredChip.SetActive(false);
            preferredChip.GetComponent<Image>().color = new Color(0.18f, 0.42f, 0.34f, 1f);
            preferredChip.GetComponent<LayoutElement>().preferredWidth = 1f;
            TMP_Text preferred = AddTmp(preferredChip.transform, "Preferred", string.Empty, 10, FontStyles.Bold);

            Transform commandersRow = CreateHorizontal(root.transform, "CommandersRow", 8f);
            commandersRow.gameObject.SetActive(false);
            AddLayoutElement(commandersRow.gameObject, preferredHeight: 0f, flexibleWidth: 1f);
            TMP_Text commanders = AddTmp(commandersRow, "Commanders", string.Empty, 12, FontStyles.Normal);

            Transform body = CreateHorizontal(root.transform, "Body", 10f);
            body.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            body.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            body.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            AddLayoutElement(body.gameObject, preferredHeight: 110f, flexibleWidth: 1f);

            Transform chartCol = CreateVertical(body, "ChartCol", 0f, 2f);
            AddLayoutElement(chartCol.gameObject, preferredWidth: 260f, preferredHeight: 110f, flexibleWidth: 1.2f);
            TMP_Text chartLabel = AddSectionLabel(chartCol, "ChartLabel", "SILVER OVER TIME");
            chartLabel.color = InkMuted;

            const float plotHeight = 66f;
            Transform chartRow = CreateHorizontal(chartCol, "ChartRow", 3f);
            AddLayoutElement(chartRow.gameObject, preferredHeight: 86f, flexibleWidth: 1f);
            var chartRowH = chartRow.GetComponent<HorizontalLayoutGroup>();
            chartRowH.childForceExpandWidth = true;
            chartRowH.childForceExpandHeight = false;
            chartRowH.childAlignment = TextAnchor.UpperLeft;

            var chartYColGo = new GameObject("ChartYCol", typeof(RectTransform), typeof(LayoutElement));
            chartYColGo.transform.SetParent(chartRow, false);
            AddLayoutElement(chartYColGo, preferredWidth: 32f, preferredHeight: plotHeight, flexibleWidth: 0f);

            var chartYTicks = new TMP_Text[3];
            float pad = CampaignStrategyLineChart.PlotVerticalPad;
            float yTop = (plotHeight - pad) / plotHeight;
            float yBot = pad / plotHeight;
            float[] yAnchors = { yTop, 0.5f, yBot };
            string[] yNames = { "ChartYMax", "ChartYMid", "ChartYZero" };
            for (int y = 0; y < 3; y++)
            {
                TMP_Text tick = AddTmp(chartYColGo.transform, yNames[y], "0", 9, FontStyles.Normal);
                tick.color = InkMuted;
                tick.alignment = TextAlignmentOptions.MidlineRight;
                tick.enableWordWrapping = false;
                tick.overflowMode = TextOverflowModes.Overflow;

                RectTransform tr = tick.rectTransform;
                tr.anchorMin = new Vector2(0f, yAnchors[y]);
                tr.anchorMax = new Vector2(1f, yAnchors[y]);
                tr.pivot = new Vector2(1f, 0.5f);
                tr.sizeDelta = new Vector2(0f, 14f);
                tr.anchoredPosition = Vector2.zero;
                chartYTicks[y] = tick;
            }

            Transform plotCol = CreateVertical(chartRow, "PlotCol", 0f, 0f);
            AddLayoutElement(plotCol.gameObject, preferredHeight: 86f, flexibleWidth: 1f);

            var chartGo = new GameObject(
                "LineChart",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(CampaignStrategyLineChart),
                typeof(LayoutElement));
            chartGo.transform.SetParent(plotCol, false);
            var chart = chartGo.GetComponent<CampaignStrategyLineChart>();
            chart.color = new Color(0.78f, 0.70f, 0.52f, 0.18f);
            chart.raycastTarget = false;
            AddLayoutElement(chartGo, preferredHeight: plotHeight, minHeight: 56f, flexibleWidth: 1f);

            var chartXRowGo = new GameObject("ChartXRow", typeof(RectTransform), typeof(LayoutElement));
            chartXRowGo.transform.SetParent(plotCol, false);
            AddLayoutElement(chartXRowGo, preferredHeight: 14f, flexibleWidth: 1f);

            const int xTickCount = 5;
            var chartXTicks = new TMP_Text[xTickCount];
            for (int t = 0; t < xTickCount; t++)
            {
                float a = t / (float)(xTickCount - 1);
                TextAlignmentOptions align =
                    t == 0 ? TextAlignmentOptions.Left :
                    t == xTickCount - 1 ? TextAlignmentOptions.Right :
                    TextAlignmentOptions.Center;
                float pivotX = t == 0 ? 0f : (t == xTickCount - 1 ? 1f : 0.5f);

                TMP_Text tick = AddTmp(chartXRowGo.transform, "ChartX" + t, "0h", 9, FontStyles.Normal);
                tick.color = InkMuted;
                tick.alignment = align;
                tick.enableWordWrapping = false;
                tick.overflowMode = TextOverflowModes.Overflow;

                RectTransform tr = tick.rectTransform;
                tr.anchorMin = new Vector2(a, 0f);
                tr.anchorMax = new Vector2(a, 1f);
                tr.pivot = new Vector2(pivotX, 0.5f);
                tr.sizeDelta = new Vector2(44f, 0f);
                tr.anchoredPosition = Vector2.zero;
                chartXTicks[t] = tick;
            }

            Transform playersCol = CreateVertical(body, "PlayersCol", 0f, 2f);
            AddLayoutElement(playersCol.gameObject, preferredWidth: 170f, preferredHeight: 110f, flexibleWidth: 0.85f);
            TMP_Text players = AddTmp(playersCol, "Players", "Players Required\n—", 12, FontStyles.Normal);
            players.color = Ink;
            players.enableWordWrapping = true;
            players.overflowMode = TextOverflowModes.Overflow;
            var playersLe = AddLayoutElement(players.gameObject, preferredHeight: 90f, flexibleWidth: 1f);
            playersLe.minHeight = 48f;
            players.gameObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            Transform rightCol = CreateVertical(body, "RightCol", 0f, 6f);
            AddLayoutElement(rightCol.gameObject, preferredWidth: 160f, preferredHeight: 110f, flexibleWidth: 0.75f);
            rightCol.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            TMP_Text metrics = AddTmp(rightCol, "Metrics", "PROJECTED SILVER\n0", 13, FontStyles.Normal);
            metrics.richText = true;
            metrics.color = Ink;
            metrics.alignment = TextAlignmentOptions.Center;
            metrics.enableWordWrapping = true;
            AddLayoutElement(metrics.gameObject, preferredHeight: 64f, flexibleWidth: 1f);

            Button select = AddButton(rightCol, "SelectButton", "Select", SelectBtn);
            AddLayoutElement(select.gameObject, preferredWidth: 132f, preferredHeight: 34f, flexibleWidth: 0f);
            var selectOutline = select.gameObject.AddComponent<Outline>();
            selectOutline.effectColor = Gold;
            selectOutline.effectDistance = new Vector2(1.5f, -1.5f);
            TMP_Text selectLabel = select.GetComponentInChildren<TMP_Text>();
            if (selectLabel != null)
                selectLabel.color = Gold;

            var row = root.AddComponent<CampaignStrategyRowView>();
            row.Setup(
                rootImg,
                accentImg,
                title,
                preferred,
                commanders,
                players,
                metrics,
                chart,
                select,
                highlight,
                chartYTicks,
                chartXTicks,
                r2,
                badge);
            return row;
        }

        private static void AddFrameOverlay(
            Transform parent,
            string name,
            Color color,
            float inset,
            float thickness)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = Color.clear;
            img.raycastTarget = false;
            go.GetComponent<LayoutElement>().ignoreLayout = true;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);

            CreateEdge(go.transform, "Top", color, new Vector2(0f, 1f), new Vector2(1f, 1f), thickness, true);
            CreateEdge(go.transform, "Bottom", color, new Vector2(0f, 0f), new Vector2(1f, 0f), thickness, true);
            CreateEdge(go.transform, "Left", color, new Vector2(0f, 0f), new Vector2(0f, 1f), thickness, false);
            CreateEdge(go.transform, "Right", color, new Vector2(1f, 0f), new Vector2(1f, 1f), thickness, false);
        }

        private static void CreateEdge(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            float thickness,
            bool horizontal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            go.GetComponent<Image>().raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (horizontal)
            {
                rt.sizeDelta = new Vector2(0f, thickness);
                rt.anchoredPosition = Vector2.zero;
                rt.offsetMin = new Vector2(0f, rt.offsetMin.y);
                rt.offsetMax = new Vector2(0f, rt.offsetMax.y);
            }
            else
            {
                rt.sizeDelta = new Vector2(thickness, 0f);
                rt.anchoredPosition = Vector2.zero;
                rt.offsetMin = new Vector2(rt.offsetMin.x, 0f);
                rt.offsetMax = new Vector2(rt.offsetMax.x, 0f);
            }
        }

        private static Image CreateIgnoredOverlay(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            StretchFull(go.GetComponent<RectTransform>());
            return img;
        }

        private static Transform CreateVertical(Transform parent, string name, float topPad, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var vlg = go.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(0, 0, (int)topPad, 0);
            vlg.spacing = spacing;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            return go.transform;
        }

        private static Transform CreateHorizontal(Transform parent, string name, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlHeight = true;
            hlg.childControlWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.childForceExpandWidth = false;
            return go.transform;
        }

        private static TMP_Text AddSectionLabel(Transform parent, string name, string text)
        {
            TMP_Text label = AddTmp(parent, name, text, 10, FontStyles.Bold);
            label.color = SectionMuted;
            label.characterSpacing = 1.1f;
            AddLayoutElement(label.gameObject, preferredHeight: 14f, flexibleWidth: 1f);
            return label;
        }

        private static LayoutElement AddLayoutElement(
            GameObject go,
            float preferredWidth = -1f,
            float preferredHeight = -1f,
            float flexibleWidth = -1f,
            float flexibleHeight = -1f,
            float minHeight = -1f)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null)
                le = go.AddComponent<LayoutElement>();
            if (preferredWidth >= 0f)
                le.preferredWidth = preferredWidth;
            if (preferredHeight >= 0f)
                le.preferredHeight = preferredHeight;
            if (flexibleWidth >= 0f)
                le.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0f)
                le.flexibleHeight = flexibleHeight;
            if (minHeight >= 0f)
                le.minHeight = minHeight;
            return le;
        }

        private static TMP_Text AddTmp(Transform parent, string name, string text, int size, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = Color.white;
            tmp.enableWordWrapping = true;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.alignment = TextAlignmentOptions.Left;
            return tmp;
        }

        private static Button AddButton(Transform parent, string name, string label, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            TMP_Text text = AddTmp(go.transform, "Label", label, 13, FontStyles.Bold);
            text.alignment = TextAlignmentOptions.Center;
            StretchFull(text.rectTransform);
            text.raycastTarget = false;
            return go.GetComponent<Button>();
        }

        private static void Stretch(RectTransform rt, float minY, float maxY, float left, float right)
        {
            rt.anchorMin = new Vector2(0f, minY);
            rt.anchorMax = new Vector2(1f, maxY);
            rt.offsetMin = new Vector2(left, 0f);
            rt.offsetMax = new Vector2(-right, 0f);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void PlaceButton(RectTransform rt, float minX, float maxX, float minY, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
