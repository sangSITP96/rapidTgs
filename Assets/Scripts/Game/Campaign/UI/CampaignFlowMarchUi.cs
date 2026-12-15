using System.Collections.Generic;
using Game.General;
using Game.Navigation;
using Game.Troops;
using UnityEngine;

namespace Game.Campaign.UI
{
    public sealed partial class CampaignFlowController
    {
        private void OnReviewRoute()
        {
            if (!_testingArmed || _service == null || _troopSelectionPopup == null)
                return;

            List<TroopUnit> selected = ResolveOwnerUnitsForMarch();
            if (selected.Count == 0)
                return;

            _pendingSelectedUnits = selected;
            _pendingApprovedRoute = null;

            EnsurePathfinderBiomeData();

            if (!_service.TryPreviewOwnerMarchRoute(out NavigationRoute route, out string error))
            {
                if (!string.IsNullOrEmpty(error))
                    Debug.LogWarning($"[Campaign] Route preview failed: {error}");

                GeneralRouteAdvice failed = _generalAdvisor != null
                    ? _generalAdvisor.BuildRouteAdvice(route, GetDestinationOrDefault())
                    : new GeneralRouteAdvice
                    {
                        IsValid = false,
                        FailureReason = error,
                        GeneralMessage = string.Empty,
                        BodyLines = { "Distance: unavailable", "Weather: Clear" }
                    };

                _troopSelectionPopup.Hide();
                _navigation?.ShowRoutePreview(route);
                _generalRouteAdvice?.Show("ROUTE APPROVAL", failed, _generalPortrait);
                return;
            }

            Vector3 destination = route.Destination;
            GeneralRouteAdvice advice = _generalAdvisor != null
                ? _generalAdvisor.BuildRouteAdvice(route, destination)
                : new GeneralRouteAdvice
                {
                    IsValid = true,
                    Route = route,
                    ApproximateDistance = route.ApproximateDistance,
                    GeneralMessage = "Route ready for your approval.",
                    BodyLines = { $"Distance ≈ {route.ApproximateDistance:0.00}" }
                };

            _pendingApprovedRoute = route;
            _troopSelectionPopup.Hide();
            _navigation?.ShowRoutePreview(route);
            if (_generalRouteAdvice != null)
                _generalRouteAdvice.Show("ROUTE APPROVAL", advice, _generalPortrait);
            else
                Debug.LogWarning("[Campaign] GeneralRouteAdviceView missing — cannot approve march.");
        }

        private Vector3 GetDestinationOrDefault()
        {
            if (_service != null && _service.TryGetCampaignDestination(out Vector3 dest))
                return dest;
            return Vector3.zero;
        }

        private void OnRouteBack()
        {
            if (!_testingArmed)
                return;

            _generalRouteAdvice?.Hide();
            ClearRoutePreviewVisuals();
            _service?.ClearPendingMarchRoute();
            _pendingApprovedRoute = null;
            ShowTroopSelection();
            _pendingSelectedUnits.Clear();
        }

        private void OnApproveMarch()
        {
            if (!_testingArmed || _service == null)
                return;

            if (_pendingSelectedUnits == null || _pendingSelectedUnits.Count == 0)
            {
                Debug.LogWarning("[Campaign] Approve March ignored — no selected units.");
                return;
            }

            NavigationRoute approved = _pendingApprovedRoute;
            if (approved == null || !approved.IsValid)
                approved = _service.PendingMarchRoute;

            if (approved == null || !approved.IsValid)
            {
                Debug.LogWarning("[Campaign] Approve March ignored — no valid approved route.");
                return;
            }

            if (!_service.MarchSelectedOwnerUnits(_pendingSelectedUnits, approved))
                return;

            MarchPendingSupportForces();
            _pendingStrategy = null;

            _generalRouteAdvice?.Hide();
            ClearRoutePreviewVisuals();
            _pendingSelectedUnits.Clear();
            _pendingApprovedRoute = null;
            _activePanel?.Show();
            RefreshActivePanel(_service.ActiveCampaign);
            _monitoringRefreshTimer = 0f;
            RefreshMonitoringIfTraveling();
        }

        private void MarchPendingSupportForces()
        {
            if (_service == null || _pendingStrategy == null)
                return;

            var byCommander = new Dictionary<string, List<TroopUnit>>();
            for (int i = 0; i < _pendingStrategy.forces.Count; i++)
            {
                StrategyForceSlot slot = _pendingStrategy.forces[i];
                if (slot == null || slot.isOwner || slot.runtimeUnit == null)
                    continue;
                if (string.IsNullOrWhiteSpace(slot.commanderId))
                    continue;

                if (!byCommander.TryGetValue(slot.commanderId, out List<TroopUnit> list))
                {
                    list = new List<TroopUnit>();
                    byCommander[slot.commanderId] = list;
                }

                list.Add(slot.runtimeUnit);
            }

            foreach (KeyValuePair<string, List<TroopUnit>> pair in byCommander)
            {
                if (!_service.SupportAccept(pair.Key))
                {
                    Debug.LogWarning(
                        $"[Campaign] SupportAccept failed for '{pair.Key}' — " +
                        "strategy projection included this support but they will not march.");
                    continue;
                }

                if (!_service.MarchSelectedSupportUnits(pair.Key, pair.Value))
                {
                    Debug.LogWarning(
                        $"[Campaign] MarchSelectedSupportUnits failed for '{pair.Key}' " +
                        $"({pair.Value?.Count ?? 0} unit(s)) — support not InCamp despite strategy projection.");
                }
            }
        }

        /// <summary>
        /// Owner units for March: locked to Strategy Owner slots when present;
        /// otherwise whatever the Commander selected in Troop Selection.
        /// </summary>
        private List<TroopUnit> ResolveOwnerUnitsForMarch()
        {
            if (_pendingStrategy != null)
            {
                IReadOnlyList<TroopUnit> strategyOwners = _pendingStrategy.GetOwnerUnits();
                if (strategyOwners != null && strategyOwners.Count > 0)
                {
                    var locked = new List<TroopUnit>(strategyOwners.Count);
                    for (int i = 0; i < strategyOwners.Count; i++)
                    {
                        if (strategyOwners[i] != null)
                            locked.Add(strategyOwners[i]);
                    }

                    if (locked.Count > 0)
                        return locked;
                }
            }

            if (_troopSelectionPopup != null)
                return _troopSelectionPopup.GetSelectedUnits();

            return _pendingSelectedUnits != null
                ? new List<TroopUnit>(_pendingSelectedUnits)
                : new List<TroopUnit>();
        }

        private void OnMonitoringRest()
        {
            if (!_testingArmed || _travel == null)
                return;

            _travel.StartRest();
            _monitoringRefreshTimer = 0f;
            RefreshMonitoringIfTraveling();
        }

        private void OnMonitoringResume()
        {
            if (!_testingArmed || _travel == null)
                return;

            _travel.ResumeMarch();
            _monitoringRefreshTimer = 0f;
            RefreshMonitoringIfTraveling();
        }

        private void ClearRoutePreviewVisuals() => _navigation?.ClearRoutePreview();
    }
}
