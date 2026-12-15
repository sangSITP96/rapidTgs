using System.Collections.Generic;
using Game.Battle;
using Game.Persistence;
using UnityEngine;

namespace Game.Troops
{
    public sealed class CommanderTroopRoster : MonoBehaviour, ITroopUnitRoster
    {
        [SerializeField] private string _commanderId = "local-commander";

        private readonly List<TroopUnit> _allUnits = new List<TroopUnit>();
        private readonly HashSet<TroopUnit> _deployed = new HashSet<TroopUnit>();
        private bool _seeded;
        private bool _restoredFromSave;

        public string CommanderId => _commanderId;
        public int OwnedUnitCount => _allUnits.Count;

        private void Awake()
        {
            EnsureSeededIfEmpty();
        }

        private void Start()
        {
            EnsureSeededIfEmpty();
        }

        public void SetCommanderId(string commanderId)
        {
            if (!string.IsNullOrWhiteSpace(commanderId))
                _commanderId = commanderId;
        }

        public IReadOnlyList<TroopUnit> GetAvailableUnits()
        {
            EnsureSeededIfEmpty();
            var available = new List<TroopUnit>(_allUnits.Count);
            for (int i = 0; i < _allUnits.Count; i++)
            {
                TroopUnit unit = _allUnits[i];
                if (unit != null && !_deployed.Contains(unit))
                    available.Add(unit);
            }

            return available;
        }

        public IReadOnlyList<TroopUnit> GetAllUnits()
        {
            EnsureSeededIfEmpty();
            return _allUnits;
        }

        public TroopUnit FindByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            for (int i = 0; i < _allUnits.Count; i++)
            {
                TroopUnit unit = _allUnits[i];
                if (unit != null && unit.Name == name)
                    return unit;
            }

            return null;
        }

        public bool TryMarkDeployed(TroopUnit unit)
        {
            if (unit == null)
                return false;
            return _deployed.Add(unit);
        }

        public bool IsDeployed(TroopUnit unit)
        {
            return unit != null && _deployed.Contains(unit);
        }

        public void ResetDeployedForTesting()
        {
            _deployed.Clear();
        }

        public bool TryAddUnit(TroopUnit unit)
        {
            if (unit == null)
                return false;

            EnsureSeededIfEmpty();
            if (_allUnits.Contains(unit))
                return true;

            _allUnits.Add(unit);
            return true;
        }

        public TroopUnit CreateReinforcementUnit(string name, TroopUnitType type, int infantry, int cavalry, int archers)
        {
            return CreateAndAddUnit(name, type, infantry, cavalry, archers);
        }

        public TroopUnit CreateHiredUnit(string name, TroopUnitType type, int infantry, int cavalry, int archers)
        {
            return CreateAndAddUnit(name, type, infantry, cavalry, archers);
        }

        public void EnsureSeededIfEmpty()
        {
            if (_allUnits.Count > 0)
            {
                _seeded = true;
                return;
            }

            // Legitimate empty army after a successful load — do not invent demo troops.
            if (_restoredFromSave)
            {
                _seeded = true;
                return;
            }

            // Demo/testing only: seed placeholder units when roster was never loaded.
            SeedDefaultUnits();
        }

        public void CaptureToSave(List<TroopUnitSaveEntry> destination)
        {
            if (destination == null)
                return;

            destination.Clear();
            for (int i = 0; i < _allUnits.Count; i++)
            {
                TroopUnit unit = _allUnits[i];
                if (unit == null)
                    continue;

                destination.Add(CaptureUnit(unit, _deployed.Contains(unit)));
            }
        }

        public void RestoreFromSave(IReadOnlyList<TroopUnitSaveEntry> entries)
        {
            _allUnits.Clear();
            _deployed.Clear();
            _seeded = true;
            _restoredFromSave = true;

            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                TroopUnitSaveEntry entry = entries[i];
                if (entry == null)
                    continue;

                TroopUnit unit = RestoreUnit(entry);
                if (unit == null)
                    continue;

                _allUnits.Add(unit);
                if (entry.deployed)
                    _deployed.Add(unit);
            }
        }

        private static TroopUnitSaveEntry CaptureUnit(TroopUnit unit, bool deployed)
        {
            ArmyComposition comp = unit.DirectTroops;
            var entry = new TroopUnitSaveEntry
            {
                name = unit.Name,
                unitType = (int)unit.UnitType,
                infantry = comp.Infantry,
                cavalry = comp.Cavalry,
                archers = comp.Archers,
                deployed = deployed,
                children = null
            };

            if (unit.ChildCount > 0)
            {
                entry.children = new List<TroopUnitSaveEntry>(unit.ChildCount);
                for (int i = 0; i < unit.ChildCount; i++)
                {
                    TroopUnit child = unit.Children[i];
                    if (child != null)
                        entry.children.Add(CaptureUnit(child, false));
                }
            }

            return entry;
        }

        private static TroopUnit RestoreUnit(TroopUnitSaveEntry entry)
        {
            var type = (TroopUnitType)entry.unitType;
            var unit = new TroopUnit(type, entry.name);
            unit.TrySetDirectTroops(entry.infantry, entry.cavalry, entry.archers, out _);

            if (entry.children == null || entry.children.Count == 0)
                return unit;

            for (int i = 0; i < entry.children.Count; i++)
            {
                TroopUnitSaveEntry childEntry = entry.children[i];
                if (childEntry == null)
                    continue;

                TroopUnit child = RestoreUnit(childEntry);
                if (child == null)
                    continue;

                if (!unit.TryAddChild(child, out string error))
                    Debug.LogWarning($"[CommanderTroopRoster] Restore child failed ({unit.Name} ← {child.Name}): {error}");
            }

            return unit;
        }

        private TroopUnit CreateAndAddUnit(string name, TroopUnitType type, int infantry, int cavalry, int archers)
        {
            EnsureSeededIfEmpty();
            var unit = new TroopUnit(type, name);
            if (!unit.TrySetDirectTroops(infantry, cavalry, archers, out string error))
            {
                Debug.LogWarning($"[CommanderTroopRoster] Failed to create {name}: {error}");
                return null;
            }

            _allUnits.Add(unit);
            return unit;
        }

        private void SeedDefaultUnits()
        {
            _seeded = true;
            _allUnits.Clear();
            _deployed.Clear();

            _allUnits.Add(Build(TroopUnitType.Platoon, "Platoon A", 16, 8, 8));
            _allUnits.Add(Build(TroopUnitType.Platoon, "Platoon B", 20, 4, 8));
            _allUnits.Add(Build(TroopUnitType.Squad, "Squad A", 8, 0, 0));
        }

        private static TroopUnit Build(TroopUnitType type, string name, int infantry, int cavalry, int archers)
        {
            var unit = new TroopUnit(type, name);
            if (!unit.TrySetDirectTroops(new ArmyComposition(infantry, cavalry, archers), out string error))
                Debug.LogWarning($"[CommanderTroopRoster] Failed to seed {name}: {error}");
            return unit;
        }
    }
}
