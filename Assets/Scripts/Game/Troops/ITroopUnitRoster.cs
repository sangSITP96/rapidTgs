using System.Collections.Generic;

namespace Game.Troops
{
    public interface ITroopUnitRoster
    {
        string CommanderId { get; }

        IReadOnlyList<TroopUnit> GetAvailableUnits();
        bool TryMarkDeployed(TroopUnit unit);

        void ResetDeployedForTesting();
        bool TryAddUnit(TroopUnit unit);
    }
}
