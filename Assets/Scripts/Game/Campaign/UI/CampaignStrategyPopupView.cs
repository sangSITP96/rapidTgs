using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Campaign.UI
{
    public sealed class CampaignStrategyPopupView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _subtitleText;
        [SerializeField] private TMP_Text _durationText;
        [SerializeField] private Transform _listRoot;
        [SerializeField] private CampaignStrategyRowView _rowPrefab;
        [SerializeField] private Button _backButton;

        private readonly List<CampaignStrategyRowView> _rows = new List<CampaignStrategyRowView>();

        public event Action<StrategyOption> StrategySelected;
        public event Action BackClicked;

        public bool IsVisible =>
            isActiveAndEnabled &&
            gameObject.activeInHierarchy &&
            (_root == null || _root.activeInHierarchy);

        public bool HasModernRowLayout =>
            _rowPrefab != null &&
            _rowPrefab.GetComponentInChildren<CampaignStrategyLineChart>(true) != null &&
            _rowPrefab.HasDavidChartLayout;

        public void Setup(
            GameObject root,
            TMP_Text titleText,
            TMP_Text subtitleText,
            TMP_Text durationText,
            Transform listRoot,
            CampaignStrategyRowView rowPrefab,
            Button backButton)
        {
            _root = root;
            _titleText = titleText;
            _subtitleText = subtitleText;
            _durationText = durationText;
            _listRoot = listRoot;
            _rowPrefab = rowPrefab;
            _backButton = backButton;
            WireBack();
        }

        private void Awake()
        {
            WireBack();
        }

        private void WireBack()
        {
            if (_backButton == null)
                return;
            _backButton.onClick.RemoveListener(HandleBack);
            _backButton.onClick.AddListener(HandleBack);
        }

        private void HandleBack() => BackClicked?.Invoke();

        public void Show(
            IReadOnlyList<StrategyOption> options,
            string header = null,
            string shortDescription = null,
            string durationLabel = null,
            float campaignDurationHours = 24f)
        {
            gameObject.SetActive(true);
            if (_root != null && _root != gameObject)
                _root.SetActive(true);

            if (_titleText != null)
                _titleText.text = string.IsNullOrEmpty(header) ? "CAMPAIGN STRATEGIES" : header;

            if (_subtitleText != null)
            {
                string desc = string.IsNullOrEmpty(shortDescription)
                    ? "The General has tested thousands of troop combinations. Choose a strategy for this campaign."
                    : shortDescription;
                _subtitleText.gameObject.SetActive(true);
                _subtitleText.text = desc;
            }

            if (_durationText != null)
            {
                bool hasDuration = !string.IsNullOrEmpty(durationLabel);
                _durationText.gameObject.SetActive(hasDuration);
                if (_durationText.transform.parent != null &&
                    _durationText.transform.parent.name == "DurationBox")
                    _durationText.transform.parent.gameObject.SetActive(hasDuration);

                _durationText.richText = true;
                _durationText.text = hasDuration
                    ? "<size=11>CAMPAIGN DURATION</size>\n<size=18><b>" + durationLabel + "</b></size>"
                    : string.Empty;
            }

            int sharedChartMax = ComputeSharedChartMax(options);

            ClearRows();
            if (options != null && _rowPrefab != null && _listRoot != null)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (options[i] == null)
                        continue;
                    CampaignStrategyRowView row = Instantiate(_rowPrefab, _listRoot);
                    row.gameObject.SetActive(true);
                    row.Bind(options[i], i, sharedChartMax, campaignDurationHours);
                    row.SelectClicked += OnRowSelect;
                    _rows.Add(row);
                }
            }

            Canvas.ForceUpdateCanvases();
            var listRt = _listRoot as RectTransform;
            if (listRt != null)
            {
                for (int i = 0; i < _rows.Count; i++)
                {
                    if (_rows[i] != null)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(_rows[i].transform as RectTransform);
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
            }
        }

        public void Hide()
        {
            ClearRows();
            if (_root != null && _root != gameObject)
                _root.SetActive(false);
            gameObject.SetActive(false);
        }

        private static int ComputeSharedChartMax(IReadOnlyList<StrategyOption> options)
        {
            int rawMax = 1;
            if (options == null)
                return NiceAxisMax(rawMax);

            for (int i = 0; i < options.Count; i++)
            {
                StrategyOption option = options[i];
                if (option?.projection?.silverOverTime == null)
                    continue;
                IReadOnlyList<int> series = option.projection.silverOverTime;
                for (int p = 0; p < series.Count; p++)
                    rawMax = Mathf.Max(rawMax, series[p]);
                rawMax = Mathf.Max(rawMax, option.projection.projectedSilver);
            }

            return NiceAxisMax(rawMax);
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

        private void OnRowSelect(StrategyOption option)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i] != null)
                    _rows[i].SetHighlighted(_rows[i].Option == option);
            }

            StrategySelected?.Invoke(option);
        }

        private void ClearRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i] == null)
                    continue;
                _rows[i].SelectClicked -= OnRowSelect;
                Destroy(_rows[i].gameObject);
            }

            _rows.Clear();
        }
    }
}
