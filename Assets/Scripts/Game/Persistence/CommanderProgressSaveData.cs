using System;
using System.Collections.Generic;

namespace Game.Persistence
{
    [Serializable]
    public sealed class CommanderProgressSaveData
    {
        public int gold;
        public int silver;
        public List<MercenaryAvailabilitySaveEntry> pool = new List<MercenaryAvailabilitySaveEntry>();
        public List<TroopUnitSaveEntry> army = new List<TroopUnitSaveEntry>();
        public List<BrigadeContractAvailabilitySaveEntry> brigadeContracts =
            new List<BrigadeContractAvailabilitySaveEntry>();
        public List<DirectionalArmySaveEntry> directionalArmies = new List<DirectionalArmySaveEntry>();
        public bool hasCurrency;
        public bool hasPool;
        public bool hasArmy;
        public bool hasBrigadeContracts;
        public bool hasDirectionalArmies;
    }

    [Serializable]
    public sealed class MercenaryAvailabilitySaveEntry
    {
        public string offerId;
        public int available;
    }

    [Serializable]
    public sealed class TroopUnitSaveEntry
    {
        public string name;
        public int unitType;
        public int infantry;
        public int cavalry;
        public int archers;
        public bool deployed;
        public List<TroopUnitSaveEntry> children;
    }

    [Serializable]
    public sealed class BrigadeContractAvailabilitySaveEntry
    {
        public string contractId;
        public int available;
    }

    [Serializable]
    public sealed class DirectionalArmySaveEntry
    {
        public int direction;
        public List<string> brigadeNames = new List<string>();
    }
}
