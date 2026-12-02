using System.Collections.Generic;
using Game.Army;
using Game.Currency;
using Game.Persistence;
using Game.Recruitment;
using Game.Troops;
using UnityEngine;

namespace Game.Army.DebugTools
{
    public sealed class ColonyArmyDebugController : MonoBehaviour
    {
        private const float PanelWidth = 340f;
        private const float PanelMaxHeightRatio = 0.62f;
        private const float HierarchyViewHeight = 140f;
        private const float IndentPixels = 14f;

        [SerializeField] private MercenaryHiringService hiring;
        [SerializeField] private BrigadeContractPool contractPool;
        [SerializeField] private ColonyArmyRegistry armyRegistry;
        [SerializeField] private CommanderTroopRoster roster;
        [SerializeField] private CurrencySystem currency;
        [SerializeField] private CommanderProgressPersistence persistence;
        [SerializeField] private bool showGui = true;

        private int _selectedContractIndex;
        private CardinalDirection _hireDirection = CardinalDirection.North;
        private CardinalDirection _inspectDirection = CardinalDirection.North;
        private string _status = "Ready.";
        private Vector2 _scroll;
        private Vector2 _hierarchyScroll;
        private bool _showDebugTools;
        private bool _showHierarchy = true;
        private readonly HashSet<TroopUnit> _expanded = new HashSet<TroopUnit>();

        private void Awake()
        {
            ResolveRefs();
            EnsureRuntimeReady();
        }

        public void ResolveRefs()
        {
            if (hiring == null)
                hiring = FindFirstObjectByType<MercenaryHiringService>();
            if (contractPool == null)
                contractPool = FindFirstObjectByType<BrigadeContractPool>();
            if (armyRegistry == null)
                armyRegistry = FindFirstObjectByType<ColonyArmyRegistry>();
            if (roster == null)
                roster = FindFirstObjectByType<CommanderTroopRoster>();
            if (currency == null)
                currency = FindFirstObjectByType<CurrencySystem>();
            if (persistence == null)
                persistence = FindFirstObjectByType<CommanderProgressPersistence>();
        }

        private void EnsureRuntimeReady()
        {
            contractPool?.EnsureInitialized();
            armyRegistry?.EnsureArmies();
        }

        private void OnGUI()
        {
            if (!showGui)
                return;

            ResolveRefs();
            EnsureRuntimeReady();

            float height = Mathf.Min(Screen.height - 24f, Screen.height * PanelMaxHeightRatio);
            GUILayout.BeginArea(new Rect(10f, 10f, PanelWidth, height), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("Mercenary Troop Generator", BoldLabel());
            GUILayout.Label(
                $"Gold {GoldLabel()}  |  Roster {RosterCountLabel()}  |  " +
                $"Placeholders {(armyRegistry != null && armyRegistry.PlaceholdersSpawned ? "ON" : "off")}");
            GUILayout.Label(_status, GUI.skin.box);
            GUILayout.Space(4f);

            DrawContractsSection();
            GUILayout.Space(6f);
            DrawArmiesSection();
            GUILayout.Space(4f);
            DrawDebugToolsSection();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawContractsSection()
        {
            GUILayout.Label("1) Brigade Contracts", BoldLabel());
            if (contractPool == null)
            {
                GUILayout.Label("BrigadeContractPool missing.");
                return;
            }

            var contracts = contractPool.Contracts;
            if (contracts == null || contracts.Count == 0)
            {
                GUILayout.Label("No contracts configured.");
                return;
            }

            for (int i = 0; i < contracts.Count; i++)
            {
                BrigadeContractRuntimeState c = contracts[i];
                if (c == null)
                    continue;

                string line =
                    $"{c.DisplayName}  {c.GoldPrice}G  stock {c.Available}  ~{c.EstimatedTroopTotal}";
                if (GUILayout.Toggle(_selectedContractIndex == i, line))
                    _selectedContractIndex = i;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Army", GUILayout.Width(36f));
            DrawDirectionToggle(CardinalDirection.North, ref _hireDirection);
            DrawDirectionToggle(CardinalDirection.South, ref _hireDirection);
            DrawDirectionToggle(CardinalDirection.East, ref _hireDirection);
            DrawDirectionToggle(CardinalDirection.West, ref _hireDirection);
            GUILayout.EndHorizontal();

            GUILayout.Label($"Assign to: {_hireDirection} Army");

            int price = GetSelectedContractPrice();
            if (GUILayout.Button($"Hire Brigade ({price} Gold)", GUILayout.Height(28f)))
                HireSelected();
        }

        private void DrawArmiesSection()
        {
            GUILayout.Label("2) Four Armies", BoldLabel());
            if (armyRegistry == null)
            {
                GUILayout.Label("ColonyArmyRegistry missing.");
                return;
            }

            var slots = armyRegistry.Slots;
            if (slots != null)
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    ColonyArmyRegistry.ArmySlot slot = slots[i];
                    if (slot == null)
                        continue;

                    TroopUnit army = slot.army;
                    int brigades = CountBrigades(army);
                    int troops = army != null ? army.GetAggregateTotal() : 0;
                    bool selected = _inspectDirection == slot.direction;
                    string row = $"{slot.direction,-5}  Brigades {brigades}  Troops {troops}";
                    if (GUILayout.Toggle(selected, row))
                    {
                        if (_inspectDirection != slot.direction)
                        {
                            _inspectDirection = slot.direction;
                            _expanded.Clear();
                        }
                    }
                }
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(armyRegistry.PlaceholdersSpawned ? "Respawn Placeholders" : "Spawn Placeholders"))
            {
                armyRegistry.SpawnPlaceholders();
                _status = "Placeholders N/S/E/W on map.";
            }

            if (GUILayout.Button("Despawn", GUILayout.Width(70f)))
            {
                armyRegistry.DespawnPlaceholders();
                _status = "Placeholders despawned.";
            }
            GUILayout.EndHorizontal();

            _showHierarchy = GUILayout.Toggle(_showHierarchy, $"Hierarchy: {_inspectDirection} Army");
            if (_showHierarchy)
                DrawHierarchyViewer();
        }

        private void DrawHierarchyViewer()
        {
            TroopUnit army = armyRegistry != null ? armyRegistry.GetArmy(_inspectDirection) : null;

            _hierarchyScroll = GUILayout.BeginScrollView(
                _hierarchyScroll,
                GUI.skin.box,
                GUILayout.Height(HierarchyViewHeight));

            if (army == null)
            {
                GUILayout.Label("(no army)");
                GUILayout.EndScrollView();
                return;
            }

            GUILayout.Label($"{_inspectDirection} Army — {army.GetAggregateTotal()} troops", BoldLabel());

            if (army.ChildCount == 0)
            {
                GUILayout.EndScrollView();
                return;
            }
            for (int i = 0; i < army.ChildCount; i++)
            {
                TroopUnit brigade = army.Children[i];
                if (brigade == null)
                    continue;
                DrawHierarchyNode(brigade, 0);
            }

            GUILayout.EndScrollView();
        }

        private void DrawHierarchyNode(TroopUnit unit, int depth)
        {
            if (unit == null)
                return;

            bool hasChildren = unit.ChildCount > 0;
            bool expanded = hasChildren && _expanded.Contains(unit);

            GUILayout.BeginHorizontal();
            GUILayout.Space(depth * IndentPixels);

            if (hasChildren)
            {
                string marker = expanded ? "▼" : "▶";
                if (GUILayout.Button(marker, GUILayout.Width(22f), GUILayout.Height(20f)))
                {
                    if (expanded)
                        _expanded.Remove(unit);
                    else
                        _expanded.Add(unit);
                }
            }
            else
            {
                GUILayout.Space(26f);
            }

            GUILayout.Label($"{HierarchyLabel(unit)} — {unit.GetAggregateTotal()}");
            GUILayout.EndHorizontal();

            if (!expanded)
                return;

            for (int i = 0; i < unit.ChildCount; i++)
                DrawHierarchyNode(unit.Children[i], depth + 1);
        }

        private void DrawDebugToolsSection()
        {
            _showDebugTools = GUILayout.Toggle(_showDebugTools, "3) Debug Tools");
            if (!_showDebugTools)
                return;

            GUILayout.BeginVertical(GUI.skin.box);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+5000 Gold"))
            {
                currency?.AddGold(5000, "ColonyArmyDemo");
                _status = $"Gold = {GoldLabel()}";
            }

            if (GUILayout.Button("Save"))
            {
                persistence?.SaveNow();
                _status = "Saved.";
            }

            if (GUILayout.Button("Load"))
            {
                persistence?.LoadNow();
                EnsureRuntimeReady();
                _expanded.Clear();
                _status = "Loaded from disk.";
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Reset Save File"))
            {
                persistence?.DeleteSave();
                _status = "Save deleted — Stop/Play for fresh seed.";
            }

            if (GUILayout.Button("Collapse Hierarchy"))
            {
                _expanded.Clear();
                _status = "Hierarchy collapsed to Brigades.";
            }

            GUILayout.EndVertical();
        }

        private void DrawDirectionToggle(CardinalDirection direction, ref CardinalDirection current)
        {
            if (GUILayout.Toggle(current == direction, direction.ToString().Substring(0, 1), GUILayout.Width(28f)))
                current = direction;
        }

        private int GetSelectedContractPrice()
        {
            if (contractPool == null)
                return 0;

            contractPool.EnsureInitialized();
            var contracts = contractPool.Contracts;
            if (contracts == null ||
                _selectedContractIndex < 0 ||
                _selectedContractIndex >= contracts.Count ||
                contracts[_selectedContractIndex] == null)
                return 0;

            return contracts[_selectedContractIndex].GoldPrice;
        }

        private void HireSelected()
        {
            if (hiring == null || contractPool == null)
            {
                _status = "Hiring / contract pool missing.";
                return;
            }

            contractPool.EnsureInitialized();
            if (_selectedContractIndex < 0 || _selectedContractIndex >= contractPool.Contracts.Count)
            {
                _status = "Select a contract.";
                return;
            }

            BrigadeContractRuntimeState selected = contractPool.Contracts[_selectedContractIndex];
            if (selected == null)
            {
                _status = "Invalid contract.";
                return;
            }

            hiring.DefaultHireDirection = _hireDirection;
            if (hiring.TryHireBrigadeContract(
                    selected.ContractId,
                    _hireDirection,
                    out string error,
                    out TroopUnit brigade))
            {
                _inspectDirection = _hireDirection;
                _showHierarchy = true;
                _status =
                    $"Hired into {_hireDirection} Army: {DisplayName(brigade)} " +
                    $"({brigade.GetAggregateTotal()} troops). Gold {GoldLabel()}, Roster {RosterCountLabel()}.";
            }
            else
            {
                _status = "Hire failed: " + error;
            }
        }

        private static string DisplayName(TroopUnit unit)
        {
            return HierarchyLabel(unit);
        }
        private static string HierarchyLabel(TroopUnit unit)
        {
            if (unit == null)
                return "?";

            string name = unit.Name;
            if (string.IsNullOrWhiteSpace(name))
                name = unit.UnitType.ToString();

            if (unit.UnitType == TroopUnitType.Army || unit.UnitType == TroopUnitType.Brigade)
                return Truncate(StripDirectionTag(name), 36);

            string legacy = TryFormatLegacyChildLabel(name);
            if (!string.IsNullOrEmpty(legacy))
                return legacy;

            return Truncate(StripDirectionTag(name), 36);
        }

        private static string StripDirectionTag(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;

            return name
                .Replace(" (North)", string.Empty)
                .Replace(" (South)", string.Empty)
                .Replace(" (East)", string.Empty)
                .Replace(" (West)", string.Empty);
        }

        private static string TryFormatLegacyChildLabel(string name)
        {
            if (TryParseTrailingIndex(name, "Bn-", out int bn))
                return $"Battalion {bn}";
            if (TryParseTrailingIndex(name, "Battalion ", out bn))
                return $"Battalion {bn}";
            if (TryParseLocalIndex(name, "Coy-", out int coy))
                return $"Company {coy}";
            if (TryParseTrailingIndex(name, "Company ", out coy))
                return $"Company {coy}";

            if (TryParseLocalIndex(name, "Plt-", out int plt))
                return $"Platoon {plt}";
            if (TryParseTrailingIndex(name, "Platoon ", out plt))
                return $"Platoon {plt}";

            return null;
        }

        private static bool TryParseTrailingIndex(string name, string marker, out int index)
        {
            index = 0;
            int at = name.LastIndexOf(marker, System.StringComparison.Ordinal);
            if (at < 0)
                return false;

            string tail = name.Substring(at + marker.Length).Trim();
            int end = 0;
            while (end < tail.Length && char.IsDigit(tail[end]))
                end++;
            if (end == 0)
                return false;
            return int.TryParse(tail.Substring(0, end), out index);
        }

        private static bool TryParseLocalIndex(string name, string marker, out int index)
        {
            index = 0;
            int at = name.LastIndexOf(marker, System.StringComparison.Ordinal);
            if (at < 0)
                return false;

            string tail = name.Substring(at + marker.Length).Trim();
            string[] parts = tail.Split('-');
            if (parts.Length == 0)
                return false;
            return int.TryParse(parts[parts.Length - 1], out index);
        }

        private static string Truncate(string name, int max)
        {
            if (string.IsNullOrEmpty(name) || name.Length <= max)
                return name;
            return name.Substring(0, max - 1) + "…";
        }

        private static int CountBrigades(TroopUnit army)
        {
            if (army == null)
                return 0;

            int count = 0;
            for (int i = 0; i < army.ChildCount; i++)
            {
                TroopUnit child = army.Children[i];
                if (child != null && child.UnitType == TroopUnitType.Brigade)
                    count++;
            }

            return count;
        }

        private string GoldLabel() => currency != null ? currency.Gold.ToString() : "?";

        private string RosterCountLabel() => roster != null ? roster.OwnedUnitCount.ToString() : "?";

        private static GUIStyle BoldLabel()
        {
            return new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        }
    }
}
