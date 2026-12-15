using System.Collections.Generic;
using Game.Core.WorldTime;
using Game.General;
using Game.General.UI;
using Game.Navigation;
using Game.Travel;
using Game.Troops;
using TGS;
using UnityEngine;

namespace Game.Campaign.UI
{
    /// <summary>
    /// Campaign placeholder UX + Phase 18 General advisor integration.
    /// Armed from Develop Mode → Campaign Debug.
    /// Closing Develop Mode hides Test Controls but keeps map offers armed
    /// so the player can tap the Colony Map (Develop Mode UI otherwise blocks the map).
    /// Partials: CampaignFlowStrategyUi, CampaignFlowMarchUi, CampaignFlowTestControls.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed partial class CampaignFlowController : MonoBehaviour
    {
        [SerializeField] private CampaignService _service;
        [SerializeField] private CommanderTroopRoster _roster;
        [SerializeField] private CampaignMapOfferHook _mapOfferHook;
        [SerializeField] private TgsBiomeMapData _biomeMapData;
        [SerializeField] private WorldTime _worldTime;
        [SerializeField] private GeneralAdvisor _generalAdvisor;
        [SerializeField] private NavigationController _navigation;
        [SerializeField] private TroopTravelController _travel;

        [Header("Main UX")]
        [SerializeField] private CampaignOfferPopupView _offerPopup;
        [SerializeField] private GeneralBriefingView _generalBriefing;
        [SerializeField] private CampaignStrategyPopupView _strategyPopup;
        [SerializeField] private CampaignStrategyPopupView _strategyPopupPrefab;
        [SerializeField] private CampaignTroopSelectionPopupView _troopSelectionPopup;
        [SerializeField] private GeneralRouteAdviceView _generalRouteAdvice;
        [SerializeField] private GeneralMonitoringView _generalMonitoring;
        [SerializeField] private CampaignActivePanelView _activePanel;
        [SerializeField] private CampaignResultPopupView _resultPopup;
        [SerializeField] private Sprite _generalPortrait;
        [SerializeField] private bool _useStrategySelection = true;

        [Header("Test only")]
        [SerializeField] private CampaignTestControlsView _testControls;

        [Header("State")]
        [SerializeField] private bool _testingArmed;

        [Header("General Briefing")]
        [SerializeField] private bool _useGeneralBriefing = true;

        private List<TroopUnit> _pendingSelectedUnits = new List<TroopUnit>();
        private NavigationRoute _pendingApprovedRoute;
        private float _monitoringRefreshTimer;
        private StrategyOption _pendingStrategy;

        /// <summary>Map offers + Campaign popups + Test Controls are live.</summary>
        public bool IsTestingArmed => _testingArmed;

        /// <summary>Backward-compatible alias for DevelopModeController.</summary>
        public bool DevelopModeSessionActive => _testingArmed;

        private void Awake()
        {
            ResolveRefs();
            WireUi(true);
            SetTestingArmed(false);
        }

        private void OnEnable()
        {
            ResolveRefs();
            if (_testingArmed)
                SubscribeService(true);
        }

        private void OnDisable() => SubscribeService(false);

        private void OnDestroy() => WireUi(false);

        /// <summary>
        /// Arms/disarms Campaign map offers + flow UI.
        /// Test Controls show only when <paramref name="showTestControls"/> is true
        /// (Develop Mode → Campaign). General → Open Navigation arms without Test Controls.
        /// </summary>
        public void SetTestingArmed(bool armed, bool showTestControls = true)
        {
            ResolveRefs();
            _testingArmed = armed;

            if (_mapOfferHook == null)
                _mapOfferHook = FindFirstObjectByType<CampaignMapOfferHook>();
            if (_mapOfferHook != null)
                _mapOfferHook.HookEnabled = armed;

            if (!armed)
            {
                SubscribeService(false);
                HideAllUi();
                ClearRoutePreviewVisuals();
                if (_testControls != null)
                    _testControls.SetVisible(false);
                Debug.Log("[Campaign] Testing disarmed — map offers off.");
                return;
            }

            SubscribeService(true);
            if (_testControls != null)
                _testControls.SetVisible(showTestControls);
            RefreshVisibleStateFromCampaign();
            Debug.Log(
                showTestControls
                    ? "[Campaign] Testing armed — Test Controls on; close Develop Mode to tap the map."
                    : "[Campaign] Testing armed — map offers on; Test Controls hidden.");
        }

        /// <summary>Legacy alias — same as SetTestingArmed.</summary>
        public void SetDevelopModeSessionActive(bool active) => SetTestingArmed(active);

        /// <summary>Legacy no-op alias; visibility follows armed state.</summary>
        public void SetTestControlsVisible(bool visible)
        {
            if (_testControls != null && _testingArmed)
                _testControls.SetVisible(visible);
        }

        private void Update()
        {
            if (!_testingArmed)
                return;

            Campaign campaign = _service != null ? _service.ActiveCampaign : null;
            if (campaign == null)
            {
                _generalMonitoring?.Hide();
                return;
            }

            bool track =
                campaign.LifecycleState == CampaignLifecycleState.Active ||
                (campaign.LifecycleState == CampaignLifecycleState.Offered &&
                 campaign.OwnerResponse == CampaignResponse.Accepted);

            if (!track)
            {
                _generalMonitoring?.Hide();
                return;
            }

            RefreshActivePanel(campaign);
            RefreshMonitoringIfTraveling();
        }

        private void RefreshMonitoringIfTraveling()
        {
            if (_generalAdvisor == null || _generalMonitoring == null || _travel == null)
                return;

            TravelStatus status = _travel.Status;
            bool show =
                status == TravelStatus.Marching ||
                status == TravelStatus.Resting ||
                status == TravelStatus.Camped;

            if (!show)
            {
                _generalMonitoring.Hide();
                return;
            }

            _monitoringRefreshTimer -= Time.unscaledDeltaTime;
            if (_monitoringRefreshTimer > 0f && _generalMonitoring.gameObject.activeSelf)
                return;

            _monitoringRefreshTimer = 0.5f;
            GeneralMonitoringAdvice advice = _generalAdvisor.BuildMonitoringAdvice();
            if (!_generalMonitoring.gameObject.activeSelf)
                _generalMonitoring.Show("MARCH STATUS", advice, _generalPortrait);
            else
                _generalMonitoring.Refresh("MARCH STATUS", advice, _generalPortrait);
        }

        private void ResolveRefs()
        {
            if (_service == null)
                _service = FindFirstObjectByType<CampaignService>();
            if (_roster == null)
                _roster = FindFirstObjectByType<CommanderTroopRoster>();
            if (_mapOfferHook == null)
                _mapOfferHook = FindFirstObjectByType<CampaignMapOfferHook>();
            if (_worldTime == null)
                _worldTime = FindFirstObjectByType<WorldTime>();
            if (_generalAdvisor == null)
                _generalAdvisor = FindFirstObjectByType<GeneralAdvisor>();
            if (_navigation == null)
                _navigation = FindFirstObjectByType<NavigationController>();
            if (_travel == null)
                _travel = FindFirstObjectByType<TroopTravelController>();

            if (_biomeMapData == null)
            {
                var gen = FindFirstObjectByType<TgsBiomeTerritoryGenerator>();
                if (gen != null)
                    _biomeMapData = gen.MapData;
            }
        }

        private void EnsurePathfinderBiomeData()
        {
            ResolveRefs();
            _generalAdvisor?.ResolveRefs();

            var pathfinder = FindFirstObjectByType<TgsNavigationPathfinder>();
            if (pathfinder == null)
                return;

            pathfinder.ResolveRefs();
            if (pathfinder.BiomeMapData != null)
            {
                if (_biomeMapData == null)
                    _biomeMapData = pathfinder.BiomeMapData;
                return;
            }

            if (_biomeMapData == null)
            {
                var gen = FindFirstObjectByType<TgsBiomeTerritoryGenerator>();
                if (gen != null)
                    _biomeMapData = gen.MapData;
            }

            if (_biomeMapData == null)
            {
                TgsBiomeMapData[] maps = Resources.FindObjectsOfTypeAll<TgsBiomeMapData>();
                for (int i = 0; i < maps.Length; i++)
                {
                    if (maps[i] == null)
                        continue;
                    _biomeMapData = maps[i];
                    break;
                }
            }

            if (_biomeMapData != null)
                pathfinder.SetBiomeMapData(_biomeMapData);
        }

        private void HideAllUi()
        {
            _offerPopup?.Hide();
            _generalBriefing?.Hide();
            HideStrategyUi();
            _troopSelectionPopup?.Hide();
            _generalRouteAdvice?.Hide();
            _generalMonitoring?.Hide();
            _activePanel?.Hide();
            _resultPopup?.Hide();
        }

        private void RefreshVisibleStateFromCampaign()
        {
            Campaign campaign = _service != null ? _service.ActiveCampaign : null;
            if (campaign == null)
                return;

            if (campaign.LifecycleState == CampaignLifecycleState.Offered &&
                campaign.OwnerResponse == CampaignResponse.Pending)
            {
                OnCampaignOffered(campaign);
                return;
            }

            if (campaign.LifecycleState == CampaignLifecycleState.Completed)
            {
                OnCampaignCompleted(campaign);
                return;
            }

            if (campaign.LifecycleState == CampaignLifecycleState.Active ||
                (campaign.LifecycleState == CampaignLifecycleState.Offered &&
                 campaign.OwnerResponse == CampaignResponse.Accepted))
            {
                _activePanel?.Show();
                RefreshActivePanel(campaign);
            }
        }

        private void WireUi(bool bind)
        {
            WireOfferAcceptDecline(bind);
            EnsureStrategyView();
            WireStrategyUi(bind);
            WireTroopAndRouteUi(bind);
            WireMonitoringAndResults(bind);
            WireTestControls(bind);
        }

        private void WireOfferAcceptDecline(bool bind)
        {
            if (_offerPopup != null)
            {
                if (bind)
                {
                    _offerPopup.AcceptClicked += OnAccept;
                    _offerPopup.DeclineClicked += OnDecline;
                }
                else
                {
                    _offerPopup.AcceptClicked -= OnAccept;
                    _offerPopup.DeclineClicked -= OnDecline;
                }
            }

            if (_generalBriefing == null)
                return;

            if (bind)
            {
                _generalBriefing.AcceptClicked += OnAccept;
                _generalBriefing.DeclineClicked += OnDecline;
            }
            else
            {
                _generalBriefing.AcceptClicked -= OnAccept;
                _generalBriefing.DeclineClicked -= OnDecline;
            }
        }

        private void WireStrategyUi(bool bind)
        {
            if (_strategyPopup == null)
                return;

            if (bind)
            {
                _strategyPopup.StrategySelected += OnStrategySelected;
                _strategyPopup.BackClicked += OnStrategyBack;
            }
            else
            {
                _strategyPopup.StrategySelected -= OnStrategySelected;
                _strategyPopup.BackClicked -= OnStrategyBack;
            }
        }

        private void WireTroopAndRouteUi(bool bind)
        {
            if (_troopSelectionPopup != null)
            {
                if (bind)
                {
                    _troopSelectionPopup.BackClicked += OnTroopBack;
                    _troopSelectionPopup.MarchClicked += OnReviewRoute;
                }
                else
                {
                    _troopSelectionPopup.BackClicked -= OnTroopBack;
                    _troopSelectionPopup.MarchClicked -= OnReviewRoute;
                }
            }

            if (_generalRouteAdvice == null)
                return;

            if (bind)
            {
                _generalRouteAdvice.BackClicked += OnRouteBack;
                _generalRouteAdvice.ApproveMarchClicked += OnApproveMarch;
            }
            else
            {
                _generalRouteAdvice.BackClicked -= OnRouteBack;
                _generalRouteAdvice.ApproveMarchClicked -= OnApproveMarch;
            }
        }

        private void WireMonitoringAndResults(bool bind)
        {
            if (_generalMonitoring != null)
            {
                if (bind)
                {
                    _generalMonitoring.RestClicked += OnMonitoringRest;
                    _generalMonitoring.ResumeClicked += OnMonitoringResume;
                }
                else
                {
                    _generalMonitoring.RestClicked -= OnMonitoringRest;
                    _generalMonitoring.ResumeClicked -= OnMonitoringResume;
                }
            }

            if (_resultPopup == null)
                return;

            if (bind)
                _resultPopup.OkClicked += OnResultOk;
            else
                _resultPopup.OkClicked -= OnResultOk;
        }

        private void OnCampaignOffered(Campaign campaign)
        {
            if (!_testingArmed || campaign == null)
                return;

            _activePanel?.Hide();
            HideStrategyUi();
            _troopSelectionPopup?.Hide();
            _generalRouteAdvice?.Hide();
            _generalMonitoring?.Hide();
            _resultPopup?.Hide();
            ClearPendingFlowState(clearStrategyOnCampaign: true, campaign);
            ClearRoutePreviewVisuals();
            _service?.ClearPendingMarchRoute();

            if (_useGeneralBriefing && _generalBriefing != null && _generalAdvisor != null)
            {
                _offerPopup?.Hide();
                GeneralBriefingAdvice advice = _generalAdvisor.BuildCampaignBriefing(campaign);
                _generalBriefing.Show("CAMPAIGN SELECTION", advice, _generalPortrait);
                return;
            }

            _generalBriefing?.Hide();
            if (_offerPopup == null)
                return;

            string label = CampaignTerritoryLabel.GetDisplayName(campaign.TerritoryIndex, _biomeMapData);
            _offerPopup.Show(label, CampaignTerritoryLabel.GetObjectivePlaceholder());
        }

        private void OnBattleResolved(Campaign campaign, CampaignBattleRecord record)
        {
            if (!_testingArmed || campaign == null)
                return;

            _activePanel?.Show();
            RefreshActivePanel(campaign);
        }

        private void OnAccept()
        {
            if (!_testingArmed || _service == null)
                return;

            if (!_service.OwnerAccept())
                return;

            _offerPopup?.Hide();
            _generalBriefing?.Hide();
            if (_useStrategySelection)
                ShowStrategySelection();
            else
                ShowTroopSelection();
        }

        private void OnDecline()
        {
            if (!_testingArmed)
                return;

            _service?.OwnerDecline();
            _service?.ClearPendingMarchRoute();
            ClearRoutePreviewVisuals();
            _offerPopup?.Hide();
            _generalBriefing?.Hide();
            HideStrategyUi();
            _troopSelectionPopup?.Hide();
            _generalRouteAdvice?.Hide();
            ClearPendingFlowState(clearStrategyOnCampaign: true, _service?.ActiveCampaign);
        }

        private void OnCampaignAccepted(Campaign campaign)
        {
        }

        private void OnCampaignDeclined(Campaign campaign)
        {
            if (!_testingArmed)
                return;

            _offerPopup?.Hide();
            _generalBriefing?.Hide();
            HideStrategyUi();
            _troopSelectionPopup?.Hide();
            _generalRouteAdvice?.Hide();
            _generalMonitoring?.Hide();
            _activePanel?.Hide();
            ClearRoutePreviewVisuals();
            ClearPendingFlowState(clearStrategyOnCampaign: false, null);
        }

        private void OnCampaignActivated(Campaign campaign)
        {
            if (!_testingArmed)
                return;

            _activePanel?.Show();
            RefreshActivePanel(campaign);
        }

        private void OnCampaignChanged(Campaign campaign)
        {
            if (!_testingArmed || campaign == null)
                return;

            if (campaign.LifecycleState == CampaignLifecycleState.Active ||
                (campaign.LifecycleState == CampaignLifecycleState.Offered &&
                 campaign.OwnerResponse == CampaignResponse.Accepted))
            {
                _activePanel?.Show();
                RefreshActivePanel(campaign);
            }
        }

        private void OnCampaignCompleted(Campaign campaign)
        {
            if (!_testingArmed)
                return;

            _activePanel?.Hide();
            _generalMonitoring?.Hide();
            ClearRoutePreviewVisuals();
            if (_resultPopup == null || campaign == null || _service == null)
                return;

            int silver = CampaignRewardCalculator.CalculateSilverAmount(campaign, _service.Settings);
            _resultPopup.Show(campaign, silver);
        }

        private void OnResultOk()
        {
            if (!_testingArmed)
                return;

            _resultPopup?.Hide();
        }

        private void ClearPendingFlowState(bool clearStrategyOnCampaign, Campaign campaign)
        {
            _pendingSelectedUnits.Clear();
            _pendingApprovedRoute = null;
            _pendingStrategy = null;
            if (clearStrategyOnCampaign)
                campaign?.ClearSelectedStrategy();
        }

        private void SubscribeService(bool bind)
        {
            if (_service == null)
                return;

            _service.CampaignOffered -= OnCampaignOffered;
            _service.CampaignAccepted -= OnCampaignAccepted;
            _service.CampaignDeclined -= OnCampaignDeclined;
            _service.CampaignActivated -= OnCampaignActivated;
            _service.CampaignCompleted -= OnCampaignCompleted;
            _service.CampaignChanged -= OnCampaignChanged;
            _service.BattleResolved -= OnBattleResolved;

            if (!bind)
                return;

            _service.CampaignOffered += OnCampaignOffered;
            _service.CampaignAccepted += OnCampaignAccepted;
            _service.CampaignDeclined += OnCampaignDeclined;
            _service.CampaignActivated += OnCampaignActivated;
            _service.CampaignCompleted += OnCampaignCompleted;
            _service.CampaignChanged += OnCampaignChanged;
            _service.BattleResolved += OnBattleResolved;
        }

        private void RefreshActivePanel(Campaign campaign)
        {
            if (!_testingArmed || _activePanel == null || campaign == null || _service == null)
                return;

            string label = CampaignTerritoryLabel.GetDisplayName(campaign.TerritoryIndex, _biomeMapData);
            int silver = CampaignRewardCalculator.CalculateSilverAmount(campaign, _service.Settings);
            _activePanel.Refresh(
                campaign,
                _service.Settings,
                _worldTime,
                label,
                silver,
                _service.CountCommanderSideMarchingTroops(),
                _service.CountCommanderSideInCampTroops());
        }

        private void ShowOfferOrBriefing(Campaign campaign)
        {
            if (campaign == null)
                return;

            if (_useGeneralBriefing && _generalBriefing != null && _generalAdvisor != null)
            {
                GeneralBriefingAdvice advice = _generalAdvisor.BuildCampaignBriefing(campaign);
                _generalBriefing.Show("CAMPAIGN SELECTION", advice, _generalPortrait);
                return;
            }

            if (_offerPopup == null)
                return;

            string label = CampaignTerritoryLabel.GetDisplayName(campaign.TerritoryIndex, _biomeMapData);
            _offerPopup.Show(label, CampaignTerritoryLabel.GetObjectivePlaceholder());
        }
    }
}
