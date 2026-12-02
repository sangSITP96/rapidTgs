using System;
using System.Collections.Generic;
using Game.Persistence;
using UnityEngine;

namespace Game.Army
{
    public sealed class BrigadeContractPool : MonoBehaviour
    {
        [SerializeField] private BrigadeContractSettings settings;

        private readonly List<BrigadeContractRuntimeState> _contracts =
            new List<BrigadeContractRuntimeState>();
        private bool _initialized;

        public IReadOnlyList<BrigadeContractRuntimeState> Contracts => _contracts;
        public BrigadeContractSettings Settings => settings;

        public event Action Changed;

        public void SetSettings(BrigadeContractSettings contractSettings)
        {
            settings = contractSettings;
        }

        public void EnsureInitialized()
        {
            if (_initialized)
                return;
            RebuildFromSettings();
        }

        public void RebuildFromSettings()
        {
            _contracts.Clear();
            if (settings != null && settings.Contracts != null)
            {
                for (int i = 0; i < settings.Contracts.Count; i++)
                {
                    BrigadeContractDefinition def = settings.Contracts[i];
                    if (def == null)
                        continue;
                    _contracts.Add(new BrigadeContractRuntimeState(def, def.InitialAvailable));
                }
            }

            _initialized = true;
            Changed?.Invoke();
        }

        public BrigadeContractRuntimeState Find(string contractId)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(contractId))
                return null;

            for (int i = 0; i < _contracts.Count; i++)
            {
                if (_contracts[i] != null && _contracts[i].ContractId == contractId)
                    return _contracts[i];
            }

            return null;
        }

        public bool TryConsume(string contractId, int quantity, out string error)
        {
            EnsureInitialized();
            if (quantity <= 0)
            {
                error = "Quantity must be greater than zero.";
                return false;
            }

            BrigadeContractRuntimeState state = Find(contractId);
            if (state == null)
            {
                error = "Brigade contract not found.";
                return false;
            }

            if (quantity > state.Available)
            {
                error = $"Only {state.Available} contract(s) available.";
                return false;
            }

            if (!state.TryDecrease(quantity))
            {
                error = "Failed to update contract availability.";
                return false;
            }

            error = null;
            Changed?.Invoke();
            return true;
        }

        public void CaptureAvailability(List<BrigadeContractAvailabilitySaveEntry> destination)
        {
            EnsureInitialized();
            if (destination == null)
                return;

            destination.Clear();
            for (int i = 0; i < _contracts.Count; i++)
            {
                BrigadeContractRuntimeState state = _contracts[i];
                if (state == null)
                    continue;
                destination.Add(new BrigadeContractAvailabilitySaveEntry
                {
                    contractId = state.ContractId,
                    available = state.Available
                });
            }
        }

        public void ApplyAvailability(IReadOnlyList<BrigadeContractAvailabilitySaveEntry> entries)
        {
            EnsureInitialized();
            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                BrigadeContractAvailabilitySaveEntry entry = entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.contractId))
                    continue;

                BrigadeContractRuntimeState state = Find(entry.contractId);
                if (state != null)
                    state.SetAvailable(entry.available);
            }

            Changed?.Invoke();
        }
    }
}
