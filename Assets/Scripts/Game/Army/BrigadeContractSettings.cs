using System.Collections.Generic;
using UnityEngine;

namespace Game.Army
{
    [CreateAssetMenu(
        fileName = "BrigadeContractSettings",
        menuName = "Game/Army/Brigade Contract Settings")]
    public sealed class BrigadeContractSettings : ScriptableObject
    {
        [SerializeField] private List<BrigadeContractDefinition> contracts = new List<BrigadeContractDefinition>
        {
            new BrigadeContractDefinition(
                "brigade-infantry-standard",
                "Infantry Brigade",
                1500,
                4,
                battalions: 1,
                companiesPerBattalion: 2,
                platoonsPerCompany: 2,
                infantryPerPlatoon: 24,
                cavalryPerPlatoon: 0,
                archersPerPlatoon: 8),
            new BrigadeContractDefinition(
                "brigade-mixed-assault",
                "Mixed Assault Brigade",
                2200,
                2,
                battalions: 2,
                companiesPerBattalion: 2,
                platoonsPerCompany: 2,
                infantryPerPlatoon: 16,
                cavalryPerPlatoon: 8,
                archersPerPlatoon: 8),
            new BrigadeContractDefinition(
                "brigade-cavalry-screen",
                "Cavalry Screen Brigade",
                1800,
                3,
                battalions: 1,
                companiesPerBattalion: 2,
                platoonsPerCompany: 2,
                infantryPerPlatoon: 0,
                cavalryPerPlatoon: 20,
                archersPerPlatoon: 4),
        };

        public IReadOnlyList<BrigadeContractDefinition> Contracts => contracts;

        public BrigadeContractDefinition Find(string contractId)
        {
            if (contracts == null || string.IsNullOrWhiteSpace(contractId))
                return null;

            for (int i = 0; i < contracts.Count; i++)
            {
                BrigadeContractDefinition c = contracts[i];
                if (c != null && c.ContractId == contractId)
                    return c;
            }

            return null;
        }
    }
}
