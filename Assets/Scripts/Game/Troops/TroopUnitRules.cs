namespace Game.Troops
{
    public static class TroopUnitRules
    {
        public const int MaxChildren = 4;

        private const int UnlimitedChildren = 256;

        public static int GetCapacity(TroopUnitType type)
        {
            switch (type)
            {
                case TroopUnitType.Squad: return 8;
                case TroopUnitType.Platoon: return 32;
                case TroopUnitType.Company: return 128;
                case TroopUnitType.Battalion: return 512;
                case TroopUnitType.Brigade: return int.MaxValue;
                case TroopUnitType.Army: return int.MaxValue;
                default: return 0;
            }
        }

        public static int GetMaxChildren(TroopUnitType type)
        {
            switch (type)
            {
                case TroopUnitType.Army:
                case TroopUnitType.Brigade:
                    return UnlimitedChildren;
                case TroopUnitType.Battalion:
                case TroopUnitType.Company:
                case TroopUnitType.Platoon:
                    return MaxChildren;
                default:
                    return 0;
            }
        }

        public static TroopUnitType? GetChildType(TroopUnitType type)
        {
            switch (type)
            {
                case TroopUnitType.Army: return TroopUnitType.Brigade;
                case TroopUnitType.Brigade: return TroopUnitType.Battalion;
                case TroopUnitType.Battalion: return TroopUnitType.Company;
                case TroopUnitType.Company: return TroopUnitType.Platoon;
                case TroopUnitType.Platoon: return TroopUnitType.Squad;
                default: return null;
            }
        }

        public static TroopUnitType? GetParentType(TroopUnitType type)
        {
            switch (type)
            {
                case TroopUnitType.Squad: return TroopUnitType.Platoon;
                case TroopUnitType.Platoon: return TroopUnitType.Company;
                case TroopUnitType.Company: return TroopUnitType.Battalion;
                case TroopUnitType.Battalion: return TroopUnitType.Brigade;
                case TroopUnitType.Brigade: return TroopUnitType.Army;
                default: return null;
            }
        }

        public static bool CanHaveChildren(TroopUnitType type)
        {
            return GetChildType(type).HasValue;
        }

        public static bool IsValidChildType(TroopUnitType parent, TroopUnitType child)
        {
            TroopUnitType? expected = GetChildType(parent);
            return expected.HasValue && expected.Value == child;
        }
    }
}
