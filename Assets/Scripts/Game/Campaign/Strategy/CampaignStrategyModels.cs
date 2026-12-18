using System;
using System.Collections.Generic;
using Game.Battle;
using Game.Troops;

namespace Game.Campaign
{
    public enum CampaignBattleSimMode
    {
        Rps = 0,
        Generic = 1
    }

    [Serializable]
    public sealed class MockCommanderEntry
    {
        public string commanderId = "support-commander-b";
        public string displayName = "Player B";
        public int infantry = 24;
        public int cavalry = 8;
        public int archers = 8;
    }

    [Serializable]
    public sealed class StrategyNarrativeProjectionEntry
    {
        [UnityEngine.Range(0.05f, 0.95f)]
        public float projectedWinRate = 0.9f;

        [UnityEngine.Range(0f, 1f)]
        public float authoredRSquared = 0.92f;
    }

    [Serializable]
    public sealed class StrategyForceSlot
    {
        public string commanderId;
        public string commanderDisplayName;
        public bool isOwner;
        public string unitName;
        public TroopUnitType unitType;
        public ArmyComposition composition;
        public TroopUnit runtimeUnit;
    }

    [Serializable]
    public sealed class StrategyProjection
    {
        public int projectedBattles;
        public int projectedWins;
        public int projectedLosses;
        public int projectedSilver;
        public float winProbability;
        public float authoredRSquared;
        public readonly List<int> silverOverTime = new List<int>();
    }

    [Serializable]
    public sealed class StrategyOption
    {
        public string optionId;
        public string title;
        public string rationale;
        public bool isPreferred;
        public readonly List<StrategyForceSlot> forces = new List<StrategyForceSlot>();
        public StrategyProjection projection = new StrategyProjection();

        public IReadOnlyList<TroopUnit> GetOwnerUnits()
        {
            var list = new List<TroopUnit>();
            for (int i = 0; i < forces.Count; i++)
            {
                StrategyForceSlot slot = forces[i];
                if (slot != null && slot.isOwner && slot.runtimeUnit != null)
                    list.Add(slot.runtimeUnit);
            }

            return list;
        }

        public int GetTotalTroops()
        {
            int total = 0;
            for (int i = 0; i < forces.Count; i++)
            {
                if (forces[i] != null)
                    total += forces[i].composition.Total;
            }

            return total;
        }
    }
}
