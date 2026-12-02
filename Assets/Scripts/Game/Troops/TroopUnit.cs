using System;
using System.Collections.Generic;
using System.Text;
using Game.Battle;
using UnityEngine;

namespace Game.Troops
{
    [Serializable]
    public sealed class TroopUnit
    {
        [SerializeField] private string _name;
        [SerializeField] private TroopUnitType _unitType = TroopUnitType.Squad;
        [SerializeField] private ArmyComposition _directTroops;
        [SerializeField] private List<TroopUnit> _children = new List<TroopUnit>();

        public string Name
        {
            get => string.IsNullOrWhiteSpace(_name) ? _unitType.ToString() : _name;
            set => _name = value;
        }

        public TroopUnitType UnitType => _unitType;
        public int Capacity => TroopUnitRules.GetCapacity(_unitType);
        public ArmyComposition DirectTroops => _directTroops;
        public IReadOnlyList<TroopUnit> Children => _children;
        public int ChildCount => _children != null ? _children.Count : 0;

        public TroopUnit(TroopUnitType unitType, string name = null)
        {
            _unitType = unitType;
            _name = name;
            _directTroops = new ArmyComposition(0, 0, 0);
            _children = new List<TroopUnit>();
        }

        public ArmyComposition GetAggregateComposition()
        {
            ArmyComposition total = _directTroops;
            if (_children == null)
                return total;

            for (int i = 0; i < _children.Count; i++)
            {
                TroopUnit child = _children[i];
                if (child == null)
                    continue;
                total += child.GetAggregateComposition();
            }

            return total;
        }

        public int GetAggregateTotal()
        {
            return GetAggregateComposition().Total;
        }

        public bool TrySetDirectTroops(ArmyComposition troops, out string error)
        {
            troops = ArmyComposition.ClampNonNegative(troops.Infantry, troops.Cavalry, troops.Archers);
            int childrenTotal = GetChildrenAggregateTotal();
            long newTotal = (long)childrenTotal + troops.Total;
            int capacity = Capacity;
            if (capacity != int.MaxValue && newTotal > capacity)
            {
                error = "capacity exceeded";
                return false;
            }

            _directTroops = troops;
            error = null;
            return true;
        }

        public bool TrySetDirectTroops(int infantry, int cavalry, int archers, out string error)
        {
            return TrySetDirectTroops(new ArmyComposition(infantry, cavalry, archers), out error);
        }

        public bool TryAddChild(TroopUnit child, out string error)
        {
            if (child == null)
            {
                error = "child is null";
                return false;
            }

            if (!TroopUnitRules.CanHaveChildren(_unitType))
            {
                error = $"{_unitType} cannot have children.";
                return false;
            }

            if (!TroopUnitRules.IsValidChildType(_unitType, child.UnitType))
            {
                TroopUnitType? expected = TroopUnitRules.GetChildType(_unitType);
                error = $"{_unitType} expects child type {expected}, got {child.UnitType}.";
                return false;
            }

            if (_children == null)
                _children = new List<TroopUnit>();

            if (_children.Contains(child))
            {
                error = "child already attached.";
                return false;
            }

            int maxChildren = TroopUnitRules.GetMaxChildren(_unitType);
            if (_children.Count >= maxChildren)
            {
                error = $"{_unitType} already has {_children.Count} children (max {maxChildren}).";
                return false;
            }

            int capacity = Capacity;
            if (capacity != int.MaxValue)
            {
                long newTotal = (long)GetAggregateTotal() + child.GetAggregateTotal();
                if (newTotal > capacity)
                {
                    error = "capacity exceeded";
                    return false;
                }
            }

            _children.Add(child);
            error = null;
            return true;
        }

        public bool RemoveChild(TroopUnit child)
        {
            if (child == null || _children == null)
                return false;
            return _children.Remove(child);
        }

        public void ClearChildren()
        {
            if (_children == null)
                _children = new List<TroopUnit>();
            else
                _children.Clear();
        }

        public int GetChildrenAggregateTotal()
        {
            if (_children == null)
                return 0;

            int total = 0;
            for (int i = 0; i < _children.Count; i++)
            {
                if (_children[i] != null)
                    total += _children[i].GetAggregateTotal();
            }

            return total;
        }

        public bool IsWithinCapacity()
        {
            int capacity = Capacity;
            if (capacity == int.MaxValue)
                return true;
            return GetAggregateTotal() <= capacity;
        }
        public string FormatHierarchy(int indent = 0)
        {
            var sb = new StringBuilder();
            AppendHierarchy(sb, indent);
            return sb.ToString();
        }

        private void AppendHierarchy(StringBuilder sb, int indent)
        {
            for (int i = 0; i < indent; i++)
                sb.Append("  ");

            ArmyComposition agg = GetAggregateComposition();
            sb.AppendLine(
                $"{_unitType} '{Name}' children={ChildCount} " +
                $"I/C/A={agg.Infantry}/{agg.Cavalry}/{agg.Archers} (total={agg.Total})");

            if (_children == null)
                return;

            for (int i = 0; i < _children.Count; i++)
            {
                TroopUnit child = _children[i];
                if (child != null)
                    child.AppendHierarchy(sb, indent + 1);
            }
        }

        public override string ToString()
        {
            ArmyComposition agg = GetAggregateComposition();
            return $"{Name} [{_unitType}] {agg.Infantry}/{agg.Cavalry}/{agg.Archers}";
        }
    }
}
