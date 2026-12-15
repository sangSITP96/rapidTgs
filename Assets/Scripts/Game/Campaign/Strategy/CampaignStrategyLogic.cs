using System.Collections.Generic;
using Game.Army;
using Game.Battle;
using Game.Troops;
using UnityEngine;

namespace Game.Campaign
{
    public static class CampaignStrategyLogic
    {
        public static List<StrategyOption> GenerateOptions(
            Campaign campaign,
            CommanderTroopRoster roster,
            ColonyArmyRegistry armyRegistry,
            CampaignSettings settings,
            string ownerCommanderId,
            BattleSettings battleSettings = null)
        {
            var options = new List<StrategyOption>();
            int count = settings != null ? Mathf.Clamp(settings.StrategyOptionCount, 1, 6) : 3;
            var ownerUnits = CollectOwnerCandidates(roster, armyRegistry);
            MockCommanderEntry[] mocks = settings != null ? settings.MockCommanders : null;

            CampaignBattleSimMode mode = campaign != null
                ? campaign.BattleSimMode
                : (settings != null ? settings.BattleSimMode : CampaignBattleSimMode.Rps);

            if (battleSettings == null)
                battleSettings = FindBattleSettings();

            if (ownerUnits.Count == 0 && roster != null)
            {
                IReadOnlyList<TroopUnit> available = roster.GetAvailableUnits();
                for (int i = 0; i < available.Count; i++)
                {
                    if (available[i] != null)
                        ownerUnits.Add(available[i]);
                }
            }

            ownerUnits.Sort((a, b) => b.GetAggregateTotal().CompareTo(a.GetAggregateTotal()));

            var usedOwnerUnits = new HashSet<TroopUnit>();
            var usedMockIndices = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                options.Add(BuildOption(
                    i,
                    ownerUnits,
                    mocks,
                    ownerCommanderId,
                    usedOwnerUnits,
                    usedMockIndices));
            }

            MarkPreferred(options);

            int minTotal = 0;
            int maxTotal = 0;
            if (mode == CampaignBattleSimMode.Generic)
                GetTroopTotalRange(options, out minTotal, out maxTotal);

            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] == null)
                    continue;

                float? genericPWin = null;
                if (mode == CampaignBattleSimMode.Generic)
                {
                    genericPWin = ComputeGenericPWin(
                        options[i].GetTotalTroops(),
                        minTotal,
                        maxTotal,
                        settings);
                }

                options[i].projection = BuildProjection(
                    options[i],
                    mode,
                    settings,
                    battleSettings,
                    genericPWin);
                options[i].rationale = BuildRationale(options[i], mode);
            }

            if (mode == CampaignBattleSimMode.Generic)
                LogGenericProjectionAudit(options, minTotal, maxTotal, settings);

            return options;
        }

        public static StrategyProjection BuildProjection(
            StrategyOption option,
            CampaignBattleSimMode mode,
            CampaignSettings settings,
            BattleSettings battleSettings,
            float? genericPWinOverride = null)
        {
            var projection = new StrategyProjection();

            int battlesPerDay = settings != null ? Mathf.Max(1, settings.BattlesPerDay) : 4;
            float durationHours = settings != null ? Mathf.Max(0.1f, settings.CampaignDurationGameHours) : 24f;
            int days = Mathf.Max(1, Mathf.CeilToInt(durationHours / 24f));
            int n = Mathf.Clamp(days * battlesPerDay, 1, 48);
            projection.projectedBattles = n;

            float pWin;
            if (mode == CampaignBattleSimMode.Generic)
            {
                pWin = genericPWinOverride ?? 0.6f;
            }
            else
            {
                pWin = EstimateRpsWinProbabilityFromLargeExpectations(option, settings, battleSettings);
            }

            projection.winProbability = pWin;

            int wins = Mathf.Clamp(Mathf.RoundToInt(n * pWin), 0, n);
            int losses = n - wins;
            projection.projectedWins = wins;
            projection.projectedLosses = losses;
            projection.projectedSilver = CampaignRewardCalculator.EstimateSilver(wins, losses, settings);

            BuildChartSilverOverTime(projection, n, wins, losses, pWin, settings);

            return projection;
        }

        public static float ComputeGenericPWin(
            int troopTotal,
            int minTotal,
            int maxTotal,
            CampaignSettings settings)
        {
            float pMin = settings != null ? settings.GenericPWinMin : 0.45f;
            float pMax = settings != null ? settings.GenericPWinMax : 0.75f;
            if (pMax < pMin)
                pMax = pMin;

            if (maxTotal <= minTotal)
                return 0.6f;

            float t = (troopTotal - minTotal) / (float)(maxTotal - minTotal);
            return Mathf.Lerp(pMin, pMax, Mathf.Clamp01(t));
        }

        private static void GetTroopTotalRange(
            List<StrategyOption> options,
            out int minTotal,
            out int maxTotal)
        {
            minTotal = 0;
            maxTotal = 0;
            bool any = false;
            if (options == null)
                return;

            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] == null)
                    continue;
                int total = options[i].GetTotalTroops();
                if (!any)
                {
                    minTotal = total;
                    maxTotal = total;
                    any = true;
                }
                else
                {
                    if (total < minTotal)
                        minTotal = total;
                    if (total > maxTotal)
                        maxTotal = total;
                }
            }
        }

        private static void LogGenericProjectionAudit(
            List<StrategyOption> options,
            int minTotal,
            int maxTotal,
            CampaignSettings settings)
        {
            if (options == null)
                return;

            int n = settings != null
                ? Mathf.Clamp(
                    Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0.1f, settings.CampaignDurationGameHours) / 24f))
                    * Mathf.Max(1, settings.BattlesPerDay),
                    1,
                    48)
                : 4;

            Debug.Log(
                $"[Campaign] Generic projection audit: battles={n} durationHours=" +
                $"{(settings != null ? settings.CampaignDurationGameHours : 24f):0.#} " +
                $"troopRange=[{minTotal},{maxTotal}] pWinRange=" +
                $"[{(settings != null ? settings.GenericPWinMin : 0.45f):0.##}," +
                $"{(settings != null ? settings.GenericPWinMax : 0.75f):0.##}]");

            for (int i = 0; i < options.Count; i++)
            {
                StrategyOption opt = options[i];
                if (opt == null || opt.projection == null)
                    continue;
                Debug.Log(
                    $"[Campaign] Generic option '{opt.title}' id={opt.optionId} " +
                    $"troops={opt.GetTotalTroops()} pWin={opt.projection.winProbability:0.###} " +
                    $"W/L={opt.projection.projectedWins}/{opt.projection.projectedLosses} " +
                    $"silver={opt.projection.projectedSilver}");
            }
        }

        private static void BuildChartSilverOverTime(
            StrategyProjection projection,
            int n,
            int totalWins,
            int totalLosses,
            float pWin,
            CampaignSettings settings)
        {
            projection.silverOverTime.Clear();
            projection.silverOverTime.Add(0);

            int basePay = settings != null ? settings.BaseSilverPayment : 100;
            int winPay = settings != null ? settings.SilverPerBattleWin : 10;
            int lossPay = settings != null ? settings.SilverPerBattleLoss : -5;

            int w = 0;
            int l = 0;
            for (int i = 1; i <= n; i++)
            {
                float expectedWinsSoFar = i * pWin;
                int targetW = Mathf.Clamp(Mathf.RoundToInt(expectedWinsSoFar), 0, i);
                if (targetW > w && w < totalWins)
                    w++;
                else if (l < totalLosses)
                    l++;
                else if (w < totalWins)
                    w++;

                projection.silverOverTime.Add(ChartSilverAtBattle(basePay, winPay, lossPay, n, i, w, l));
            }

            if (projection.silverOverTime.Count > 0)
                projection.silverOverTime[projection.silverOverTime.Count - 1] = projection.projectedSilver;
        }

        private static int ChartSilverAtBattle(
            int basePay,
            int winPay,
            int lossPay,
            int n,
            int battleIndex,
            int winsSoFar,
            int lossesSoFar)
        {
            float amortizedBase = basePay * (battleIndex / (float)Mathf.Max(1, n));
            return Mathf.RoundToInt(amortizedBase) + winsSoFar * winPay + lossesSoFar * lossPay;
        }

        private static float EstimateRpsWinProbabilityFromLargeExpectations(
            StrategyOption option,
            CampaignSettings campaignSettings,
            BattleSettings battleSettings)
        {
            ArmyComposition commander = AggregateStrategyComposition(option);
            if (commander.Total <= 0)
            {
                float fallback = campaignSettings != null ? campaignSettings.RpsProjectedWinRate : 0.5f;
                return Mathf.Clamp(fallback, 0.05f, 0.95f);
            }

            ArmyComposition fist = CreateBalancedEqualFist(commander.Total);

            float alphaMin = battleSettings != null ? battleSettings.CounterAdvantageMin : 0.60f;
            float alphaMax = battleSettings != null ? battleSettings.CounterAdvantageMax : 0.70f;
            if (alphaMax < alphaMin)
                alphaMax = alphaMin;
            float alpha = 0.5f * (alphaMin + alphaMax);

            float defenderAdvantage = battleSettings != null
                ? Mathf.Clamp(battleSettings.DefenderNeutralAdvantage, 0f, 0.45f)
                : 0.05f;
            float numericalStrength = battleSettings != null
                ? Mathf.Max(0f, battleSettings.NumericalSuperiorityStrength)
                : 0.35f;

            float forceFactor = BattleMath.ForceRatioFactor(
                commander.Total,
                fist.Total,
                numericalStrength);

            int cmdSurvivors = 0;
            int fistSurvivors = 0;
            for (int i = 0; i < BattleMath.AllTypes.Length; i++)
            {
                TroopType type = BattleMath.AllTypes[i];
                int cmdCount = commander.Get(type);
                int fistCount = fist.Get(type);

                float rawCmd = BattleMath.CompositionWeightedCasualtyProbability(
                    commander, type, fist, alpha, defenderAdvantage, selfIsAttacker: true);
                float rawFist = BattleMath.CompositionWeightedCasualtyProbability(
                    fist, type, commander, alpha, defenderAdvantage, selfIsAttacker: false);

                float pCmdDeath = BattleMath.AdjustCasualtyForForceRatio(rawCmd, forceFactor, selfIsAttacker: true);
                float pFistDeath = BattleMath.AdjustCasualtyForForceRatio(rawFist, forceFactor, selfIsAttacker: false);

                cmdSurvivors += Mathf.Clamp(
                    Mathf.RoundToInt(cmdCount * (1f - pCmdDeath)), 0, cmdCount);
                fistSurvivors += Mathf.Clamp(
                    Mathf.RoundToInt(fistCount * (1f - pFistDeath)), 0, fistCount);
            }

            float cmdWp = cmdSurvivors / (float)commander.Total;
            float fistWp = fistSurvivors / (float)fist.Total;

            return Mathf.Clamp(0.5f + (cmdWp - fistWp), 0.05f, 0.95f);
        }

        private static ArmyComposition AggregateStrategyComposition(StrategyOption option)
        {
            var total = new ArmyComposition(0, 0, 0);
            if (option?.forces == null)
                return total;

            for (int i = 0; i < option.forces.Count; i++)
            {
                StrategyForceSlot slot = option.forces[i];
                if (slot == null)
                    continue;
                total += slot.composition;
            }

            return total;
        }

        private static ArmyComposition CreateBalancedEqualFist(int totalTroops)
        {
            totalTroops = Mathf.Max(0, totalTroops);
            if (totalTroops == 0)
                return new ArmyComposition(0, 0, 0);

            int each = totalTroops / 3;
            int rem = totalTroops - each * 3;
            int infantry = each + (rem > 0 ? 1 : 0);
            int cavalry = each + (rem > 1 ? 1 : 0);
            int archers = each;
            return new ArmyComposition(infantry, cavalry, archers);
        }

        private static BattleSettings FindBattleSettings()
        {
            BattleSettings fromScene = Object.FindFirstObjectByType<BattleSettings>();
            if (fromScene != null)
                return fromScene;

            BattleSettings[] all = Resources.FindObjectsOfTypeAll<BattleSettings>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null)
                    return all[i];
            }

            return null;
        }

        private static List<TroopUnit> CollectOwnerCandidates(
            CommanderTroopRoster roster,
            ColonyArmyRegistry armyRegistry)
        {
            var units = new List<TroopUnit>();
            var seen = new HashSet<TroopUnit>();

            if (roster != null)
                roster.EnsureSeededIfEmpty();

            if (armyRegistry != null)
            {
                armyRegistry.EnsureArmies();
                var slots = armyRegistry.Slots;
                if (slots != null)
                {
                    for (int s = 0; s < slots.Count; s++)
                    {
                        TroopUnit army = slots[s] != null ? slots[s].army : null;
                        if (army == null)
                            continue;
                        for (int c = 0; c < army.ChildCount; c++)
                        {
                            TroopUnit child = army.Children[c];
                            if (child == null || child.UnitType != TroopUnitType.Brigade)
                                continue;
                            if (child.GetAggregateTotal() <= 0)
                                continue;
                            if (roster != null && roster.IsDeployed(child))
                                continue;
                            if (seen.Add(child))
                                units.Add(child);
                        }
                    }
                }
            }

            if (roster != null)
            {
                IReadOnlyList<TroopUnit> available = roster.GetAvailableUnits();
                for (int i = 0; i < available.Count; i++)
                {
                    TroopUnit u = available[i];
                    if (u == null || u.GetAggregateTotal() <= 0)
                        continue;
                    if (u.UnitType == TroopUnitType.Army)
                        continue;
                    if (seen.Add(u))
                        units.Add(u);
                }
            }

            RemoveNestedDuplicates(units);
            return units;
        }

        private static void RemoveNestedDuplicates(List<TroopUnit> units)
        {
            if (units == null || units.Count < 2)
                return;

            for (int i = units.Count - 1; i >= 0; i--)
            {
                TroopUnit candidate = units[i];
                if (candidate == null)
                {
                    units.RemoveAt(i);
                    continue;
                }

                for (int j = 0; j < units.Count; j++)
                {
                    if (i == j)
                        continue;
                    TroopUnit other = units[j];
                    if (other != null && ContainsDescendant(other, candidate))
                    {
                        units.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        private static bool ContainsDescendant(TroopUnit root, TroopUnit target)
        {
            if (root == null || target == null || root.ChildCount <= 0)
                return false;

            for (int i = 0; i < root.ChildCount; i++)
            {
                TroopUnit child = root.Children[i];
                if (child == null)
                    continue;
                if (child == target || ContainsDescendant(child, target))
                    return true;
            }

            return false;
        }

        private static StrategyOption BuildOption(
            int index,
            List<TroopUnit> rankedOwnerUnits,
            MockCommanderEntry[] mocks,
            string ownerCommanderId,
            HashSet<TroopUnit> usedOwnerUnits,
            HashSet<int> usedMockIndices)
        {
            var option = new StrategyOption
            {
                optionId = "strategy-" + (index + 1),
                title = index == 0 ? "General Plan" :
                    index == 1 ? "Support Mix" : "Alternate Mix"
            };

            TroopUnit primary = PickPrimaryOwnerUnit(index, rankedOwnerUnits, usedOwnerUnits);
            if (primary != null)
            {
                AddOwnerSlot(option, primary, ownerCommanderId);
                usedOwnerUnits?.Add(primary);

                if (index == 0)
                {
                    TroopUnit secondary = PickSecondaryOwnerUnit(
                        primary, rankedOwnerUnits, usedOwnerUnits);
                    if (secondary != null)
                    {
                        AddOwnerSlot(option, secondary, ownerCommanderId);
                        usedOwnerUnits.Add(secondary);
                    }
                }
            }

            bool addSupport = index > 0 && mocks != null && mocks.Length > 0;
            if (addSupport)
            {
                TroopType preferDifferentFrom = primary != null
                    ? GetDominantTroopType(primary.GetAggregateComposition())
                    : TroopType.Infantry;
                int mockIndex = PickMockIndex(mocks, usedMockIndices, preferDifferentFrom);
                if (mockIndex >= 0)
                {
                    MockCommanderEntry mock = mocks[mockIndex];
                    if (mock != null && !string.IsNullOrWhiteSpace(mock.commanderId))
                    {
                        AddMockSupportSlot(option, mock, mockIndex);
                        usedMockIndices?.Add(mockIndex);
                    }
                }
            }

            ApplyLeanTitleIfUseful(option, index);
            return option;
        }

        private static TroopUnit PickPrimaryOwnerUnit(
            int index,
            List<TroopUnit> rankedOwnerUnits,
            HashSet<TroopUnit> usedOwnerUnits)
        {
            if (rankedOwnerUnits == null || rankedOwnerUnits.Count == 0)
                return null;

            for (int i = 0; i < rankedOwnerUnits.Count; i++)
            {
                TroopUnit unit = rankedOwnerUnits[i];
                if (unit == null)
                    continue;
                if (usedOwnerUnits == null || !usedOwnerUnits.Contains(unit))
                    return unit;
            }

            return rankedOwnerUnits[Mathf.Clamp(index, 0, rankedOwnerUnits.Count - 1)];
        }

        private static TroopUnit PickSecondaryOwnerUnit(
            TroopUnit primary,
            List<TroopUnit> rankedOwnerUnits,
            HashSet<TroopUnit> usedOwnerUnits)
        {
            if (primary == null || rankedOwnerUnits == null)
                return null;

            TroopType primaryLean = GetDominantTroopType(primary.GetAggregateComposition());
            for (int i = 0; i < rankedOwnerUnits.Count; i++)
            {
                TroopUnit unit = rankedOwnerUnits[i];
                if (unit == null || unit == primary)
                    continue;
                if (usedOwnerUnits != null && usedOwnerUnits.Contains(unit))
                    continue;
                TroopType lean = GetDominantTroopType(unit.GetAggregateComposition());
                if (lean != primaryLean)
                    return unit;
            }

            return null;
        }

        private static int PickMockIndex(
            MockCommanderEntry[] mocks,
            HashSet<int> usedMockIndices,
            TroopType preferDifferentFrom)
        {
            if (mocks == null || mocks.Length == 0)
                return -1;

            int fallbackUnused = -1;
            for (int i = 0; i < mocks.Length; i++)
            {
                MockCommanderEntry mock = mocks[i];
                if (mock == null || string.IsNullOrWhiteSpace(mock.commanderId))
                    continue;
                if (usedMockIndices != null && usedMockIndices.Contains(i))
                    continue;

                if (fallbackUnused < 0)
                    fallbackUnused = i;

                var comp = new ArmyComposition(
                    Mathf.Max(0, mock.infantry),
                    Mathf.Max(0, mock.cavalry),
                    Mathf.Max(0, mock.archers));
                if (comp.Total <= 0)
                    continue;
                if (GetDominantTroopType(comp) != preferDifferentFrom)
                    return i;
            }

            if (fallbackUnused >= 0)
                return fallbackUnused;

            for (int i = 0; i < mocks.Length; i++)
            {
                if (mocks[i] != null && !string.IsNullOrWhiteSpace(mocks[i].commanderId))
                    return i;
            }

            return -1;
        }

        private static TroopType GetDominantTroopType(ArmyComposition composition)
        {
            int infantry = composition.Infantry;
            int cavalry = composition.Cavalry;
            int archers = composition.Archers;
            if (cavalry > infantry && cavalry > archers)
                return TroopType.Cavalry;
            if (archers > infantry && archers > cavalry)
                return TroopType.Archers;
            return TroopType.Infantry;
        }

        private static void ApplyLeanTitleIfUseful(StrategyOption option, int index)
        {
            if (option == null)
                return;

            ArmyComposition total = AggregateStrategyComposition(option);
            if (total.Total <= 0)
                return;

            int infantry = total.Infantry;
            int cavalry = total.Cavalry;
            int archers = total.Archers;
            if (cavalry > infantry && cavalry > archers)
                option.title = "Cavalry Focus";
            else if (archers > infantry && archers > cavalry)
                option.title = "Archers Focus";
            else if (infantry > cavalry && infantry > archers &&
                     infantry * 2 >= total.Total)
                option.title = index == 0 ? "Infantry Focus" : option.title;
        }

        private static void AddOwnerSlot(
            StrategyOption option,
            TroopUnit unit,
            string ownerCommanderId)
        {
            if (option == null || unit == null)
                return;

            for (int i = 0; i < option.forces.Count; i++)
            {
                if (option.forces[i] != null && option.forces[i].runtimeUnit == unit)
                    return;
            }

            option.forces.Add(new StrategyForceSlot
            {
                commanderId = ownerCommanderId,
                commanderDisplayName = "You",
                isOwner = true,
                unitName = unit.Name,
                unitType = unit.UnitType,
                composition = unit.GetAggregateComposition(),
                runtimeUnit = unit
            });
        }

        private static void AddMockSupportSlot(
            StrategyOption option,
            MockCommanderEntry mock,
            int mockIndex)
        {
            var comp = new ArmyComposition(
                Mathf.Max(0, mock.infantry),
                Mathf.Max(0, mock.cavalry),
                Mathf.Max(0, mock.archers));
            string brigadeLabel = "Brigade " + (mockIndex + 1);
            var unit = new TroopUnit(TroopUnitType.Brigade, brigadeLabel);
            unit.TrySetDirectTroops(comp, out _);

            string playerLabel = string.IsNullOrWhiteSpace(mock.displayName)
                ? mock.commanderId
                : mock.displayName;

            option.forces.Add(new StrategyForceSlot
            {
                commanderId = mock.commanderId,
                commanderDisplayName = playerLabel,
                isOwner = false,
                unitName = brigadeLabel,
                unitType = TroopUnitType.Brigade,
                composition = comp,
                runtimeUnit = unit
            });
        }

        private static string BuildRationale(StrategyOption option, CampaignBattleSimMode mode)
        {
            if (option == null)
                return string.Empty;

            if (mode == CampaignBattleSimMode.Generic)
            {
                StrategyProjection p = option.projection;
                if (p != null)
                {
                    return
                        $"Generic simulation: troop total {option.GetTotalTroops()} → " +
                        $"pWin {p.winProbability:0.##} ({p.projectedWins}W/{p.projectedLosses}L projected). " +
                        "Campaign Outcome still uses Territory control time.";
                }

                return
                    "Generic simulation: battle Win/Loss from relative troop totals. " +
                    "Campaign Outcome still uses Territory control time.";
            }

            return option.isPreferred
                ? "General recommended mix for this campaign. Battles resolve with RPS composition."
                : "Alternate force mix. Battles still resolve with RPS composition.";
        }

        private static void MarkPreferred(List<StrategyOption> options)
        {
            if (options == null || options.Count == 0)
                return;

            int preferred = -1;
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] == null)
                    continue;
                if (preferred < 0)
                    preferred = i;
                if (HasOwnerForce(options[i]))
                {
                    preferred = i;
                    break;
                }
            }

            if (preferred < 0)
                return;

            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] == null)
                    continue;
                options[i].isPreferred = i == preferred;
            }

        }

        private static bool HasOwnerForce(StrategyOption option)
        {
            if (option == null)
                return false;
            for (int i = 0; i < option.forces.Count; i++)
            {
                if (option.forces[i] != null && option.forces[i].isOwner)
                    return true;
            }

            return false;
        }
    }
}
