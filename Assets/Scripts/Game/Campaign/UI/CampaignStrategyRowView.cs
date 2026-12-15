using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Campaign.UI
{
    public sealed class CampaignStrategyRowView : MonoBehaviour
    {
        private static readonly Color Parchment = new Color(0.90f, 0.84f, 0.70f, 0.98f);
        private static readonly Color HighlightTint = new Color(0.95f, 0.88f, 0.65f, 0.98f);

        [SerializeField] private Image _background;
        [SerializeField] private Image _accentBar;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _preferredText;
        [SerializeField] private TMP_Text _rankBadgeText;
        [SerializeField] private TMP_Text _commandersText;
        [SerializeField] private TMP_Text _r2Text;
        [SerializeField] private TMP_Text _playersText;
        [SerializeField] private TMP_Text _metricsText;
        [SerializeField] private CampaignStrategyLineChart _lineChart;
        [SerializeField] private TMP_Text[] _chartYTicks;
        [SerializeField] private TMP_Text[] _chartXTicks;
        [SerializeField] private Button _selectButton;
        [SerializeField] private Image _selectHighlight;

        private StrategyOption _option;
        private int _rankIndex;
        private Color _baseParchment = Parchment;

        public StrategyOption Option => _option;
        public event Action<StrategyOption> SelectClicked;

        public bool HasAlignedChartYAxis =>
            _chartYTicks != null &&
            _chartYTicks.Length >= 3 &&
            _chartYTicks[0] != null &&
            _chartYTicks[1] != null &&
            _chartYTicks[2] != null;

        public bool HasDavidChartLayout =>
            HasAlignedChartYAxis &&
            _r2Text != null &&
            _rankBadgeText != null &&
            _chartXTicks != null &&
            _chartXTicks.Length == 5;

        public void Setup(
            Image background,
            Image accentBar,
            TMP_Text titleText,
            TMP_Text preferredText,
            TMP_Text commandersText,
            TMP_Text playersText,
            TMP_Text metricsText,
            CampaignStrategyLineChart lineChart,
            Button selectButton,
            Image selectHighlight,
            TMP_Text[] chartYTicks = null,
            TMP_Text[] chartXTicks = null,
            TMP_Text r2Text = null,
            TMP_Text rankBadgeText = null)
        {
            _background = background;
            _accentBar = accentBar;
            _titleText = titleText;
            _preferredText = preferredText;
            _rankBadgeText = rankBadgeText;
            _commandersText = commandersText;
            _r2Text = r2Text;
            _playersText = playersText;
            _metricsText = metricsText;
            _lineChart = lineChart;
            _chartYTicks = chartYTicks;
            _chartXTicks = chartXTicks;
            _selectButton = selectButton;
            _selectHighlight = selectHighlight;
            WireSelect();
        }

        private void Awake() => WireSelect();

        private void WireSelect()
        {
            if (_selectButton == null)
                return;
            _selectButton.onClick.RemoveListener(HandleSelect);
            _selectButton.onClick.AddListener(HandleSelect);
        }

        private void HandleSelect() => SelectClicked?.Invoke(_option);

        public void Bind(
            StrategyOption option,
            int index,
            int sharedChartMaxY = 0,
            float campaignDurationHours = 24f)
        {
            _option = option;
            _rankIndex = Mathf.Max(0, index);
            if (option == null)
                return;

            _baseParchment = Parchment;
            if (_background != null)
                _background.color = _baseParchment;

            if (_rankBadgeText != null)
            {
                _rankBadgeText.gameObject.SetActive(true);
                _rankBadgeText.text = (_rankIndex + 1).ToString(CultureInfo.InvariantCulture);
                Transform badgeRoot = _rankBadgeText.transform.parent;
                if (badgeRoot != null)
                    badgeRoot.gameObject.SetActive(true);
            }

            List<string> players = CollectPlayerLabels(option);

            if (_titleText != null)
                _titleText.text = FormatCommandersTitle(players);

            if (_commandersText != null)
            {
                Transform commandersRow = _commandersText.transform.parent;
                if (commandersRow != null)
                    commandersRow.gameObject.SetActive(false);
                else
                    _commandersText.gameObject.SetActive(false);
            }

            if (_preferredText != null)
            {
                Transform chip = _preferredText.transform.parent;
                if (chip != null && chip.name == "PreferredChip")
                    chip.gameObject.SetActive(false);
                else
                    _preferredText.gameObject.SetActive(false);
                _preferredText.text = string.Empty;
            }

            if (_accentBar != null)
                _accentBar.enabled = false;

            if (_playersText != null)
                _playersText.text = FormatPlayersRequired(players);

            StrategyProjection p = option.projection ?? new StrategyProjection();
            if (_metricsText != null)
            {
                _metricsText.text =
                    $"<size=11>PROJECTED SILVER</size>\n" +
                    $"<size=22><b>{p.projectedSilver}</b></size>\n" +
                    $"<color=#2F7A3E>Wins {p.projectedWins}</color>   " +
                    $"<color=#A33A3A>Losses {p.projectedLosses}</color>";
                _metricsText.richText = true;
            }

            int chartMax = sharedChartMaxY > 0
                ? sharedChartMaxY
                : NiceAxisMax(Mathf.Max(MaxSilver(p.silverOverTime), p.projectedSilver));

            float r2 = ComputeRSquared(p.silverOverTime, p.projectedSilver);
            if (_r2Text != null)
            {
                _r2Text.gameObject.SetActive(true);
                _r2Text.text = "R² " + r2.ToString("0.00", CultureInfo.InvariantCulture);
            }

            if (_lineChart != null)
                _lineChart.SetValues(p.silverOverTime, chartMax, p.projectedSilver);

            UpdateChartAxisLabels(campaignDurationHours, chartMax);
            SetHighlighted(false);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_selectHighlight != null)
                _selectHighlight.enabled = highlighted;

            if (_background == null)
                return;

            _background.color = highlighted
                ? Color.Lerp(_baseParchment, HighlightTint, 0.35f)
                : _baseParchment;
        }

        private void UpdateChartAxisLabels(float durationHours, int maxY)
        {
            durationHours = Mathf.Max(0.1f, durationHours);
            maxY = Mathf.Max(1, maxY);

            if (_chartXTicks != null && _chartXTicks.Length > 0)
            {
                int n = _chartXTicks.Length;
                for (int i = 0; i < n; i++)
                {
                    if (_chartXTicks[i] == null)
                        continue;
                    float t = n == 1 ? 0f : i / (float)(n - 1);
                    _chartXTicks[i].text = FormatHours(durationHours * t) + "h";
                }
            }

            if (_chartYTicks != null && _chartYTicks.Length >= 3)
            {
                if (_chartYTicks[0] != null)
                    _chartYTicks[0].text = maxY.ToString(CultureInfo.InvariantCulture);
                if (_chartYTicks[1] != null)
                    _chartYTicks[1].text = (maxY / 2).ToString(CultureInfo.InvariantCulture);
                if (_chartYTicks[2] != null)
                    _chartYTicks[2].text = "0";
            }
        }

        private static string FormatHours(float hours)
        {
            if (Mathf.Abs(hours - Mathf.Round(hours)) < 0.05f)
                return Mathf.RoundToInt(hours).ToString(CultureInfo.InvariantCulture);
            return hours.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static int MaxSilver(IReadOnlyList<int> values)
        {
            int max = 1;
            if (values == null)
                return max;
            for (int i = 0; i < values.Count; i++)
                max = Mathf.Max(max, values[i]);
            return max;
        }

        private static int NiceAxisMax(int rawMax)
        {
            if (rawMax <= 0)
                return 1;

            double x = rawMax;
            int exp = (int)Mathf.Floor(Mathf.Log10((float)x));
            double[] factors = { 1d, 1.5d, 2d, 2.5d, 3d, 4d, 5d, 6d, 8d, 10d };

            for (int e = exp; e <= exp + 2; e++)
            {
                double mag = System.Math.Pow(10d, e);
                for (int f = 0; f < factors.Length; f++)
                {
                    int candidate = (int)System.Math.Round(factors[f] * mag);
                    if (candidate > rawMax)
                        return Mathf.Max(1, candidate);
                }
            }

            return rawMax;
        }

        private static float ComputeRSquared(IReadOnlyList<int> progression, int targetEnd)
        {
            if (progression == null || progression.Count < 2)
                return 1f;

            int n = progression.Count;
            double mean = 0d;
            for (int i = 0; i < n; i++)
                mean += progression[i];
            mean /= n;

            double ssTot = 0d;
            double ssRes = 0d;
            float denom = n - 1;
            for (int i = 0; i < n; i++)
            {
                double y = progression[i];
                double fitted = targetEnd * (i / (double)denom);
                double dMean = y - mean;
                double dFit = y - fitted;
                ssTot += dMean * dMean;
                ssRes += dFit * dFit;
            }

            if (ssTot < 1e-9d)
                return 1f;

            return Mathf.Clamp01((float)(1d - ssRes / ssTot));
        }

        private static List<string> CollectPlayerLabels(StrategyOption option)
        {
            var players = new List<string>();
            if (option?.forces == null)
                return players;

            var seenIds = new HashSet<string>();
            for (int i = 0; i < option.forces.Count; i++)
            {
                StrategyForceSlot slot = option.forces[i];
                if (slot == null)
                    continue;

                string idKey = !string.IsNullOrWhiteSpace(slot.commanderId)
                    ? slot.commanderId
                    : (slot.isOwner ? "__owner__" : null);
                if (idKey == null)
                    continue;
                if (!seenIds.Add(idKey))
                    continue;

                players.Add(PlayerLabel(slot));
            }

            return players;
        }

        private static string FormatCommandersTitle(List<string> players)
        {
            if (players == null || players.Count == 0)
                return "Commanders —";
            return "Commanders " + string.Join(" + ", players);
        }

        private static string FormatPlayersRequired(List<string> players)
        {
            if (players == null || players.Count == 0)
                return "Players Required\n—";

            var sb = new StringBuilder();
            sb.Append("Players Required (").Append(players.Count).Append(')');
            for (int i = 0; i < players.Count; i++)
                sb.Append('\n').Append("• ").Append(players[i]);
            return sb.ToString();
        }

        private static string PlayerLabel(StrategyForceSlot slot)
        {
            if (!string.IsNullOrWhiteSpace(slot.commanderDisplayName))
                return slot.commanderDisplayName;
            if (slot.isOwner)
                return "You";
            if (!string.IsNullOrWhiteSpace(slot.commanderId))
                return slot.commanderId;
            return "Player";
        }
    }
}
