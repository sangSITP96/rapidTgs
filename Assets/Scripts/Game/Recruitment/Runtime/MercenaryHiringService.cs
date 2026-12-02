using System;
using Game.Army;
using Game.Currency;
using Game.Persistence;
using Game.Troops;
using UnityEngine;

namespace Game.Recruitment
{
    public sealed class MercenaryHiringService : MonoBehaviour
    {
        [SerializeField] private MercenaryPool pool;
        [SerializeField] private BrigadeContractPool brigadeContractPool;
        [SerializeField] private ColonyArmyRegistry armyRegistry;
        [SerializeField] private CurrencySystem currency;
        [SerializeField] private CommanderTroopRoster roster;
        [SerializeField] private CommanderProgressPersistence persistence;
        [SerializeField] private CardinalDirection defaultHireDirection = CardinalDirection.North;

        public event Action HiredSuccessfully;
        public event Action<string> HireFailed;

        public MercenaryPool Pool => pool;
        public BrigadeContractPool BrigadeContractPool => brigadeContractPool;
        public ColonyArmyRegistry ArmyRegistry => armyRegistry;
        public CurrencySystem Currency => currency;
        public CommanderTroopRoster Roster => roster;
        public CardinalDirection DefaultHireDirection
        {
            get => defaultHireDirection;
            set => defaultHireDirection = value;
        }

        private void Awake()
        {
            ResolveRefs();
        }

        public void ResolveRefs()
        {
            if (pool == null)
                pool = GetComponent<MercenaryPool>() ?? FindFirstObjectByType<MercenaryPool>();
            if (brigadeContractPool == null)
                brigadeContractPool = GetComponent<BrigadeContractPool>()
                                      ?? FindFirstObjectByType<BrigadeContractPool>();
            if (armyRegistry == null)
                armyRegistry = GetComponent<ColonyArmyRegistry>()
                               ?? FindFirstObjectByType<ColonyArmyRegistry>();
            if (currency == null)
                currency = FindFirstObjectByType<CurrencySystem>();
            if (roster == null)
                roster = FindFirstObjectByType<CommanderTroopRoster>();
            if (persistence == null)
                persistence = GetComponent<CommanderProgressPersistence>()
                              ?? FindFirstObjectByType<CommanderProgressPersistence>();
        }

        public bool CanHire(string offerId, int quantity, out string error, out int totalGold)
        {
            ResolveRefs();
            totalGold = 0;
            error = null;

            if (pool == null)
            {
                error = "Mercenary pool missing.";
                return false;
            }

            if (currency == null)
            {
                error = "Currency system missing.";
                return false;
            }

            if (roster == null)
            {
                error = "Commander roster missing.";
                return false;
            }

            if (quantity <= 0)
            {
                error = "Quantity must be greater than zero.";
                return false;
            }

            pool.EnsureInitialized();
            MercenaryOfferRuntimeState offer = pool.Find(offerId);
            if (offer == null)
            {
                error = "Mercenary offer not found.";
                return false;
            }

            if (offer.Available <= 0)
            {
                error = "Sold out.";
                return false;
            }

            if (quantity > offer.Available)
            {
                error = $"Only {offer.Available} available.";
                return false;
            }

            totalGold = offer.GoldPrice * quantity;
            if (totalGold < 0)
            {
                error = "Invalid price.";
                return false;
            }

            if (!currency.HasEnoughGold(totalGold))
            {
                error = $"Need {totalGold} Gold (have {currency.Gold}).";
                return false;
            }

            return true;
        }

        public bool TryHire(string offerId, int quantity, out string error)
        {
            if (!CanHire(offerId, quantity, out error, out int totalGold))
            {
                HireFailed?.Invoke(error);
                return false;
            }

            MercenaryOfferRuntimeState offer = pool.Find(offerId);
            if (offer == null)
            {
                error = "Mercenary offer not found.";
                HireFailed?.Invoke(error);
                return false;
            }

            if (totalGold > 0 && !currency.TrySpendGold(totalGold, $"Hire:{offer.DisplayName} x{quantity}"))
            {
                error = "Gold spend failed.";
                HireFailed?.Invoke(error);
                return false;
            }

            if (!pool.TryConsume(offerId, quantity, out error))
            {
                if (totalGold > 0)
                    currency.AddGold(totalGold, $"HireRollback:{offer.DisplayName}");
                HireFailed?.Invoke(error);
                return false;
            }

            for (int i = 0; i < quantity; i++)
            {
                TroopUnit unit = roster.CreateHiredUnit(
                    offer.DisplayName,
                    offer.UnitType,
                    offer.Infantry,
                    offer.Cavalry,
                    offer.Archers);

                if (unit == null)
                {
                    error = "Failed to add unit to commander army.";
                    HireFailed?.Invoke(error);
                    Debug.LogError(
                        $"[Recruitment] Hire partially applied after unit {i + 1}/{quantity}. " +
                        "Gold and pool already updated.");
                    return false;
                }
            }

            persistence?.SaveNow();
            error = null;
            HiredSuccessfully?.Invoke();
            Debug.Log(
                $"[Recruitment] Hired {quantity}x {offer.DisplayName} for {totalGold} Gold. " +
                $"Pool left={offer.Available}, Gold={currency.Gold}, ArmyUnits={roster.OwnedUnitCount}");
            return true;
        }

        public bool CanHireBrigadeContract(
            string contractId,
            CardinalDirection direction,
            out string error,
            out int totalGold)
        {
            ResolveRefs();
            totalGold = 0;
            error = null;

            if (brigadeContractPool == null)
            {
                error = "Brigade contract pool missing.";
                return false;
            }

            if (currency == null)
            {
                error = "Currency system missing.";
                return false;
            }

            if (roster == null)
            {
                error = "Commander roster missing.";
                return false;
            }

            if (armyRegistry == null)
            {
                error = "Colony army registry missing.";
                return false;
            }

            brigadeContractPool.EnsureInitialized();
            BrigadeContractRuntimeState contract = brigadeContractPool.Find(contractId);
            if (contract == null || contract.Definition == null)
            {
                error = "Brigade contract not found.";
                return false;
            }

            if (contract.Available <= 0)
            {
                error = "Contract sold out.";
                return false;
            }

            totalGold = contract.GoldPrice;
            if (!currency.HasEnoughGold(totalGold))
            {
                error = $"Need {totalGold} Gold (have {currency.Gold}).";
                return false;
            }

            armyRegistry.EnsureArmies();
            if (armyRegistry.GetArmy(direction) == null)
            {
                error = $"No Army for {direction}.";
                return false;
            }

            return true;
        }
        public bool TryHireBrigadeContract(
            string contractId,
            CardinalDirection direction,
            out string error,
            out TroopUnit hiredBrigade)
        {
            hiredBrigade = null;
            if (!CanHireBrigadeContract(contractId, direction, out error, out int totalGold))
            {
                HireFailed?.Invoke(error);
                return false;
            }

            BrigadeContractRuntimeState contract = brigadeContractPool.Find(contractId);
            BrigadeContractDefinition definition = contract.Definition;

            if (totalGold > 0 &&
                !currency.TrySpendGold(totalGold, $"BrigadeContract:{definition.DisplayName}"))
            {
                error = "Gold spend failed.";
                HireFailed?.Invoke(error);
                return false;
            }

            if (!brigadeContractPool.TryConsume(contractId, 1, out error))
            {
                if (totalGold > 0)
                    currency.AddGold(totalGold, $"BrigadeContractRollback:{definition.DisplayName}");
                HireFailed?.Invoke(error);
                return false;
            }
            string brigadeName = $"{definition.DisplayName} #{roster.OwnedUnitCount + 1}";

            TroopUnit brigade = definition.BuildBrigadeTree(brigadeName);
            if (brigade == null)
            {
                error = "Failed to build Brigade tree.";
                if (totalGold > 0)
                    currency.AddGold(totalGold, $"BrigadeContractRollback:{definition.DisplayName}");
                HireFailed?.Invoke(error);
                return false;
            }

            if (!roster.TryAddUnit(brigade))
            {
                error = "Failed to add Brigade to roster.";
                HireFailed?.Invoke(error);
                return false;
            }

            if (!armyRegistry.TryAttachBrigade(direction, brigade, out error))
            {
                HireFailed?.Invoke(error);
                return false;
            }

            hiredBrigade = brigade;
            persistence?.SaveNow();
            error = null;
            HiredSuccessfully?.Invoke();
            Debug.Log(
                $"[Recruitment] Hired Brigade contract '{definition.DisplayName}' → Army {direction} " +
                $"for {totalGold} Gold (one payment). Troops={brigade.GetAggregateTotal()}.\n" +
                brigade.FormatHierarchy());
            return true;
        }

        public bool TryHireBrigadeContract(string contractId, out string error, out TroopUnit hiredBrigade)
        {
            return TryHireBrigadeContract(contractId, defaultHireDirection, out error, out hiredBrigade);
        }
    }
}
