using System;
using Game.Battle;
using Game.Troops;
using UnityEngine;

namespace Game.Army
{
    [Serializable]
    public sealed class BrigadeContractDefinition
    {
        [SerializeField] private string contractId = "brigade-contract";
        [SerializeField] private string displayName = "Mercenary Brigade";
        [SerializeField, Min(0)] private int goldPrice = 1200;
        [SerializeField, Min(0)] private int initialAvailable = 3;
        [SerializeField, Min(1)] private int battalions = 1;
        [SerializeField, Min(1)] private int companiesPerBattalion = 2;
        [SerializeField, Min(1)] private int platoonsPerCompany = 2;
        [SerializeField, Min(0)] private int infantryPerPlatoon = 16;
        [SerializeField, Min(0)] private int cavalryPerPlatoon = 8;
        [SerializeField, Min(0)] private int archersPerPlatoon = 8;

        public string ContractId =>
            string.IsNullOrWhiteSpace(contractId) ? displayName : contractId;

        public string DisplayName =>
            string.IsNullOrWhiteSpace(displayName) ? ContractId : displayName;

        public int GoldPrice => Mathf.Max(0, goldPrice);
        public int InitialAvailable => Mathf.Max(0, initialAvailable);
        public int Battalions => Mathf.Max(1, battalions);
        public int CompaniesPerBattalion => Mathf.Max(1, companiesPerBattalion);
        public int PlatoonsPerCompany => Mathf.Max(1, platoonsPerCompany);
        public int InfantryPerPlatoon => Mathf.Max(0, infantryPerPlatoon);
        public int CavalryPerPlatoon => Mathf.Max(0, cavalryPerPlatoon);
        public int ArchersPerPlatoon => Mathf.Max(0, archersPerPlatoon);

        public ArmyComposition PlatoonComposition =>
            new ArmyComposition(InfantryPerPlatoon, CavalryPerPlatoon, ArchersPerPlatoon);

        public int EstimatedTroopTotal =>
            Battalions * CompaniesPerBattalion * PlatoonsPerCompany *
            (InfantryPerPlatoon + CavalryPerPlatoon + ArchersPerPlatoon);

        public BrigadeContractDefinition()
        {
        }

        public BrigadeContractDefinition(
            string contractId,
            string displayName,
            int goldPrice,
            int initialAvailable,
            int battalions,
            int companiesPerBattalion,
            int platoonsPerCompany,
            int infantryPerPlatoon,
            int cavalryPerPlatoon,
            int archersPerPlatoon)
        {
            this.contractId = contractId;
            this.displayName = displayName;
            this.goldPrice = Mathf.Max(0, goldPrice);
            this.initialAvailable = Mathf.Max(0, initialAvailable);
            this.battalions = Mathf.Max(1, battalions);
            this.companiesPerBattalion = Mathf.Max(1, companiesPerBattalion);
            this.platoonsPerCompany = Mathf.Max(1, platoonsPerCompany);
            this.infantryPerPlatoon = Mathf.Max(0, infantryPerPlatoon);
            this.cavalryPerPlatoon = Mathf.Max(0, cavalryPerPlatoon);
            this.archersPerPlatoon = Mathf.Max(0, archersPerPlatoon);
        }
        public TroopUnit BuildBrigadeTree(string brigadeName = null)
        {
            string rootName = string.IsNullOrWhiteSpace(brigadeName) ? DisplayName : brigadeName;
            var brigade = new TroopUnit(TroopUnitType.Brigade, rootName);
            for (int b = 0; b < Battalions; b++)
            {
                var battalion = new TroopUnit(TroopUnitType.Battalion, $"Battalion {b + 1}");
                for (int c = 0; c < CompaniesPerBattalion; c++)
                {
                    var company = new TroopUnit(TroopUnitType.Company, $"Company {c + 1}");
                    for (int p = 0; p < PlatoonsPerCompany; p++)
                    {
                        var platoon = new TroopUnit(
                            TroopUnitType.Platoon,
                            $"Platoon {p + 1}");
                        if (!platoon.TrySetDirectTroops(PlatoonComposition, out string setError))
                        {
                            Debug.LogWarning($"[BrigadeContract] Platoon composition failed: {setError}");
                            continue;
                        }

                        if (!company.TryAddChild(platoon, out string addPlatoonError))
                        {
                            Debug.LogWarning($"[BrigadeContract] Add platoon failed: {addPlatoonError}");
                        }
                    }

                    if (!battalion.TryAddChild(company, out string addCompanyError))
                        Debug.LogWarning($"[BrigadeContract] Add company failed: {addCompanyError}");
                }

                if (!brigade.TryAddChild(battalion, out string addBnError))
                    Debug.LogWarning($"[BrigadeContract] Add battalion failed: {addBnError}");
            }

            return brigade;
        }
    }
}
