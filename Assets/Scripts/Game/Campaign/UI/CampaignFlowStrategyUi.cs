using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.General;
using Game.Troops;
using UnityEngine;

namespace Game.Campaign.UI
{
    public sealed partial class CampaignFlowController
    {
        private void HideStrategyUi() => _strategyPopup?.Hide();

        private void EnsureStrategyView()
        {
            if (_strategyPopup != null && !_strategyPopup.HasModernRowLayout)
            {
                Destroy(_strategyPopup.gameObject);
                _strategyPopup = null;
            }

            if (_strategyPopup != null)
                return;

            CampaignStrategyPopupView found =
                FindFirstObjectByType<CampaignStrategyPopupView>(FindObjectsInactive.Include);
            if (found != null && found.HasModernRowLayout)
            {
                _strategyPopup = found;
                return;
            }

            if (found != null && !found.HasModernRowLayout)
                Destroy(found.gameObject);

            if (_strategyPopupPrefab != null && _strategyPopupPrefab.HasModernRowLayout)
            {
                Transform parent = ResolveStrategyUiParent();
                _strategyPopup = Instantiate(_strategyPopupPrefab, parent, false);
                _strategyPopup.name = "CampaignStrategyPopup";
                _strategyPopup.gameObject.SetActive(false);
                return;
            }

            Debug.LogWarning(
                "[Campaign] Strategy UI missing. Assign a CampaignStrategyPopup instance on " +
                "CampaignFlowController, or set Strategy Popup Prefab " +
                "(Tools/Campaign/Build Strategy UI Prefabs). Runtime CreateRuntime is disabled.");
        }

        private Transform ResolveStrategyUiParent()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
                return canvas.transform;

            CampaignTroopSelectionPopupView troop = _troopSelectionPopup != null
                ? _troopSelectionPopup
                : FindFirstObjectByType<CampaignTroopSelectionPopupView>(FindObjectsInactive.Include);
            if (troop != null)
            {
                Canvas troopCanvas = troop.GetComponentInParent<Canvas>();
                if (troopCanvas != null)
                    return troopCanvas.transform;
            }

            return transform;
        }

        private void ShowStrategySelection()
        {
            if (!_testingArmed)
                return;

            EnsureStrategyView();
            if (_strategyPopup == null || _generalAdvisor == null)
            {
                Debug.LogWarning("[Campaign] Strategy UI/Advisor missing — falling back to troop selection.");
                ShowTroopSelection();
                return;
            }

            Campaign campaign = _service != null ? _service.ActiveCampaign : null;
            GeneralStrategyAdvice advice = _generalAdvisor.BuildStrategyAdvice(campaign);

            float hours = _service != null && _service.Settings != null
                ? _service.Settings.CampaignDurationGameHours
                : 0f;
            string durationLabel = hours > 0f
                ? $"{hours.ToString("0.##", CultureInfo.InvariantCulture)} HOURS"
                : string.Empty;

            _troopSelectionPopup?.Hide();
            _strategyPopup.Show(
                advice != null ? advice.Options : null,
                "CAMPAIGN STRATEGIES",
                "The General has tested thousands of troop combinations. Choose a strategy to use for this campaign.",
                durationLabel,
                hours > 0f ? hours : 24f);
        }

        private void OnStrategySelected(StrategyOption option)
        {
            if (!_testingArmed || option == null || _service == null)
                return;

            Campaign campaign = _service.ActiveCampaign;
            if (campaign == null)
                return;

            _pendingStrategy = option;
            float genericPWin = _service != null && _service.Settings != null
                ? Mathf.Clamp01(_service.Settings.GenericBattleWinChance)
                : 0.9f;
            campaign.SetSelectedStrategy(option.optionId, option.isPreferred, genericPWin);

            _pendingSelectedUnits.Clear();
            IReadOnlyList<TroopUnit> ownerUnits = option.GetOwnerUnits();
            for (int i = 0; i < ownerUnits.Count; i++)
            {
                if (ownerUnits[i] != null)
                    _pendingSelectedUnits.Add(ownerUnits[i]);
            }

            HideStrategyUi();
            ShowTroopSelection();
            Debug.Log(
                $"[Campaign] Strategy selected '{option.title}' id={option.optionId} " +
                $"preferred={option.isPreferred} ownerUnits={_pendingSelectedUnits.Count} " +
                $"genericPWin={genericPWin:0.###} " +
                $"projectedW/L={option.projection?.projectedWins}/{option.projection?.projectedLosses} " +
                $"projectedSilver={option.projection?.projectedSilver}");
        }

        private void OnStrategyBack()
        {
            if (!_testingArmed)
                return;

            HideStrategyUi();
            ClearPendingFlowState(clearStrategyOnCampaign: true, _service?.ActiveCampaign);
            ShowOfferOrBriefing(_service?.ActiveCampaign);
        }

        private void ShowTroopSelection()
        {
            if (!_testingArmed || _troopSelectionPopup == null)
                return;

            IReadOnlyList<TroopUnit> strategyOwnerUnits =
                _pendingStrategy != null ? _pendingStrategy.GetOwnerUnits() : null;

            bool hasStrategyOwnerForces = strategyOwnerUnits != null && strategyOwnerUnits.Count > 0;
            IReadOnlyList<TroopUnit> available;
            bool preselectAll;

            if (hasStrategyOwnerForces)
            {
                available = strategyOwnerUnits;
                preselectAll = true;
            }
            else
            {
                available = _roster != null
                    ? _roster.GetAvailableUnits()
                    : System.Array.Empty<TroopUnit>();
                preselectAll = false;

                if (_pendingStrategy != null)
                {
                    Debug.LogWarning(
                        "[Campaign] Selected strategy has no Owner brigades — " +
                        "showing roster available units instead. Hire/attach Brigades or check roster seed.");
                }
            }

            string adviceText = null;
            if (_generalAdvisor != null)
            {
                GeneralTroopAdvice troopAdvice =
                    _generalAdvisor.BuildTroopAdvice(_service != null ? _service.ActiveCampaign : null);
                adviceText = FormatTroopAdvice(troopAdvice);
            }

            if (_pendingStrategy != null)
            {
                var sb = new StringBuilder();
                if (!string.IsNullOrEmpty(adviceText))
                    sb.Append(adviceText).Append("\n\n");
                sb.Append(hasStrategyOwnerForces
                    ? "Strategy forces locked from selection. Confirm units then Review Route."
                    : "This strategy had no Owner brigades. Pick units from your roster, then Review Route.");
                adviceText = sb.ToString();
            }

            _troopSelectionPopup.Show(available, adviceText, preselectAll);
        }

        private static string FormatTroopAdvice(GeneralTroopAdvice advice)
        {
            if (advice == null)
                return null;

            var sb = new StringBuilder();
            sb.Append("THE GENERAL\n");
            sb.Append(advice.GeneralMessage);
            if (advice.AvailableUnits != null && advice.AvailableUnits.Count > 0)
            {
                sb.Append("\n\nAvailable:");
                for (int i = 0; i < advice.AvailableUnits.Count; i++)
                {
                    AvailableTroopUnitSummary u = advice.AvailableUnits[i];
                    sb.Append("\n• ").Append(u.Name)
                        .Append(" — I:").Append(u.Composition.Infantry)
                        .Append(" C:").Append(u.Composition.Cavalry)
                        .Append(" A:").Append(u.Composition.Archers);
                }
            }

            if (!string.IsNullOrEmpty(advice.TroopConditionNote))
                sb.Append("\n\n").Append(advice.TroopConditionNote);
            if (!string.IsNullOrEmpty(advice.UncertaintyNote))
                sb.Append("\n").Append(advice.UncertaintyNote);
            return sb.ToString();
        }

        private void OnTroopBack()
        {
            if (!_testingArmed)
                return;

            _troopSelectionPopup?.Hide();
            _generalRouteAdvice?.Hide();
            ClearRoutePreviewVisuals();
            _service?.ClearPendingMarchRoute();
            _pendingSelectedUnits.Clear();
            _pendingApprovedRoute = null;

            if (_useStrategySelection)
            {
                ClearPendingFlowState(clearStrategyOnCampaign: true, _service?.ActiveCampaign);
                ShowStrategySelection();
                return;
            }

            ShowOfferOrBriefing(_service?.ActiveCampaign);
        }
    }
}
