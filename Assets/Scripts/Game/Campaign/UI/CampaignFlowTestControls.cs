using System.Collections.Generic;
using Game.Core.WorldTime;
using Game.Troops;
using UnityEngine;

namespace Game.Campaign.UI
{
    public sealed partial class CampaignFlowController
    {
        private void WireTestControls(bool bind)
        {
            if (_testControls == null)
                return;

            if (bind)
            {
                _testControls.AddReinforcementClicked += OnAddReinforcement;
                _testControls.ForceBattleClicked += OnForceBattle;
                _testControls.Advance2hClicked += OnAdvance2h;
                _testControls.Advance6hClicked += OnAdvance6h;
                _testControls.CompleteNowClicked += OnCompleteNow;
            }
            else
            {
                _testControls.AddReinforcementClicked -= OnAddReinforcement;
                _testControls.ForceBattleClicked -= OnForceBattle;
                _testControls.Advance2hClicked -= OnAdvance2h;
                _testControls.Advance6hClicked -= OnAdvance6h;
                _testControls.CompleteNowClicked -= OnCompleteNow;
            }
        }

        private void OnAddReinforcement()
        {
            if (!_testingArmed)
            {
                Debug.LogWarning(
                    "[Campaign] Add Reinforcement ignored — Campaign Test not armed (Develop Mode → Campaign Debug).");
                return;
            }

            ResolveRefs();
            if (_service == null)
            {
                Debug.LogWarning("[Campaign] Add Reinforcement failed — CampaignService missing.");
                return;
            }

            if (_roster == null)
            {
                Debug.LogWarning("[Campaign] Add Reinforcement failed — CommanderTroopRoster missing.");
                return;
            }

            Campaign campaign = _service.ActiveCampaign;
            if (campaign == null)
            {
                Debug.LogWarning(
                    "[Campaign] Add Reinforcement failed — no active Campaign. Offer → Accept → March first.");
                return;
            }

            if (campaign.LifecycleState != CampaignLifecycleState.Active)
            {
                Debug.LogWarning(
                    $"[Campaign] Add Reinforcement ignored — Campaign is {campaign.LifecycleState} " +
                    "(wait until Active / At Camp).");
                return;
            }

            const string supportId = "support-commander-b";
            _service.SupportAccept(supportId);
            TroopUnit unit = _roster.CreateReinforcementUnit(
                "Support Platoon",
                TroopUnitType.Platoon,
                16, 8, 8);
            var list = new List<TroopUnit> { unit };
            if (!_service.MarchSelectedSupportUnits(supportId, list))
            {
                Debug.LogWarning("[Campaign] Add Reinforcement failed — could not march/join Support unit.");
                return;
            }

            Debug.Log(
                $"[Campaign] Reinforcement added: {unit.Name} for {supportId}. " +
                $"InCamp total={_service.CountCommanderSideInCampTroops()} " +
                $"(Support={_service.CountSupportInCampTroops()}).");

            _activePanel?.Show();
            RefreshActivePanel(_service.ActiveCampaign);
        }

        private void OnForceBattle()
        {
            if (!_testingArmed)
                return;
            _service?.DebugForceResolveBattle();
        }

        private void OnAdvance2h() => AdvanceHours(2);

        private void OnAdvance6h() => AdvanceHours(6);

        private void AdvanceHours(int hours)
        {
            if (!_testingArmed)
                return;
            if (_worldTime == null)
                _worldTime = FindFirstObjectByType<WorldTime>();
            _worldTime?.Advance(hours * (double)WorldTime.SecondsPerHour);
            _monitoringRefreshTimer = 0f;
            RefreshMonitoringIfTraveling();
        }

        private void OnCompleteNow()
        {
            if (!_testingArmed)
                return;
            _service?.CompleteCampaign();
        }
    }
}
