using System;
using UnityEngine;

namespace Game.Army
{
    [Serializable]
    public sealed class BrigadeContractRuntimeState
    {
        [SerializeField] private BrigadeContractDefinition definition;
        [SerializeField] private int available;

        public BrigadeContractDefinition Definition => definition;
        public string ContractId => definition != null ? definition.ContractId : string.Empty;
        public string DisplayName => definition != null ? definition.DisplayName : string.Empty;
        public int GoldPrice => definition != null ? definition.GoldPrice : 0;
        public int Available => available;
        public int EstimatedTroopTotal => definition != null ? definition.EstimatedTroopTotal : 0;

        public BrigadeContractRuntimeState(BrigadeContractDefinition definition, int available)
        {
            this.definition = definition;
            this.available = Mathf.Max(0, available);
        }

        public void SetAvailable(int value) => available = Mathf.Max(0, value);

        public bool TryDecrease(int quantity)
        {
            if (quantity <= 0 || quantity > available)
                return false;
            available -= quantity;
            return true;
        }
    }
}
