using Game.Army;
using Game.Currency;
using Game.Recruitment;
using Game.Troops;
using UnityEngine;

namespace Game.Persistence
{
    [DefaultExecutionOrder(-40)]
    public sealed class CommanderProgressPersistence : MonoBehaviour
    {
        [SerializeField] private CurrencySystem currency;
        [SerializeField] private MercenaryPool pool;
        [SerializeField] private BrigadeContractPool brigadeContractPool;
        [SerializeField] private CommanderTroopRoster roster;
        [SerializeField] private ColonyArmyRegistry armyRegistry;
        [SerializeField] private string fileName = "commander_progress.json";
        [SerializeField] private bool loadOnAwake = true;
        [SerializeField] private bool saveOnQuit = true;

        private CommanderProgressRepository _repository;
        private bool _loaded;
        private bool _suppressSaveOnQuit;

        public string FilePath => _repository != null ? _repository.FilePath : string.Empty;
        public bool HasLoaded => _loaded;

        private void Awake()
        {
            _repository = new CommanderProgressRepository(fileName);
            ResolveRefs();
            if (loadOnAwake)
                LoadNow();
        }

        private void OnApplicationQuit()
        {
            if (saveOnQuit && !_suppressSaveOnQuit)
                SaveNow();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && saveOnQuit && !_suppressSaveOnQuit)
                SaveNow();
        }

        public void ResolveRefs()
        {
            if (currency == null)
                currency = FindFirstObjectByType<CurrencySystem>();
            if (pool == null)
                pool = GetComponent<MercenaryPool>() ?? FindFirstObjectByType<MercenaryPool>();
            if (brigadeContractPool == null)
                brigadeContractPool = GetComponent<BrigadeContractPool>()
                                      ?? FindFirstObjectByType<BrigadeContractPool>();
            if (roster == null)
                roster = FindFirstObjectByType<CommanderTroopRoster>();
            if (armyRegistry == null)
                armyRegistry = GetComponent<ColonyArmyRegistry>()
                               ?? FindFirstObjectByType<ColonyArmyRegistry>();
        }

        public void LoadNow()
        {
            _suppressSaveOnQuit = false;
            ResolveRefs();
            pool?.EnsureInitialized();
            brigadeContractPool?.EnsureInitialized();
            armyRegistry?.EnsureArmies();

            CommanderProgressSaveData data = _repository.Load();
            if (data == null)
            {
                if (currency != null && currency.Gold == 0 && currency.Silver == 0)
                    currency.ResetToStartingBalances();

                roster?.EnsureSeededIfEmpty();
                _loaded = true;
                Debug.Log("[Persistence] No save found — using defaults / seed roster.");
                return;
            }

            if (data.hasCurrency && currency != null)
                currency.ApplyLoadedBalances(data.gold, data.silver);

            if (data.hasPool && pool != null && data.pool != null)
                pool.ApplyAvailability(data.pool);

            if (data.hasBrigadeContracts && brigadeContractPool != null && data.brigadeContracts != null)
                brigadeContractPool.ApplyAvailability(data.brigadeContracts);

            if (data.hasArmy && roster != null && data.army != null)
                roster.RestoreFromSave(data.army);
            else
                roster?.EnsureSeededIfEmpty();

            if (armyRegistry != null)
            {
                if (data.hasDirectionalArmies && data.directionalArmies != null)
                {
                    armyRegistry.RestoreFromAssignments(
                        data.directionalArmies,
                        name => roster != null ? roster.FindByName(name) : null);
                }
                else
                {
                    armyRegistry.EnsureArmies();
                }
            }

            _loaded = true;
            Debug.Log(
                $"[Persistence] Loaded progress. Gold={currency?.Gold}, " +
                $"Army={roster?.OwnedUnitCount}, file={_repository.FilePath}");
        }

        public void SaveNow()
        {
            _suppressSaveOnQuit = false;
            ResolveRefs();
            if (_repository == null)
                _repository = new CommanderProgressRepository(fileName);

            var data = new CommanderProgressSaveData();

            if (currency != null)
            {
                data.hasCurrency = true;
                data.gold = currency.Gold;
                data.silver = currency.Silver;
            }

            if (pool != null)
            {
                data.hasPool = true;
                pool.CaptureAvailability(data.pool);
            }

            if (brigadeContractPool != null)
            {
                data.hasBrigadeContracts = true;
                brigadeContractPool.CaptureAvailability(data.brigadeContracts);
            }

            if (roster != null)
            {
                data.hasArmy = true;
                roster.CaptureToSave(data.army);
            }

            if (armyRegistry != null)
            {
                data.hasDirectionalArmies = true;
                armyRegistry.CaptureAssignments(data.directionalArmies);
            }

            _repository.Save(data);
        }

        public void DeleteSave()
        {
            _suppressSaveOnQuit = true;
            if (_repository == null)
                _repository = new CommanderProgressRepository(fileName);
            _repository.Delete();
        }
    }
}
