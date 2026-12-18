using System;
using Game.Battle;
using Game.Core.WorldTime;
using UnityEngine;

namespace Game.Campaign
{
    public static class CampaignBattleRunner
    {
        public const bool CommanderIsAttacker = true;

        public static bool TryRunBattle(
            Campaign campaign,
            CampaignSettings campaignSettings,
            BattleSettings battleSettings,
            WorldTime worldTime,
            IFistForceSelector fistSelector,
            out CampaignBattleRecord record,
            out string error)
        {
            record = null;
            error = null;

            if (campaign == null || campaignSettings == null || battleSettings == null || worldTime == null)
            {
                error = "Missing required references.";
                return false;
            }

            ArmyComposition commanderForce = CampaignForceAggregator.AggregateInCampCommanderForce(campaign);
            if (commanderForce.Total <= 0)
            {
                error = "No InCamp Commander-side troops to fight.";
                return false;
            }

            if (fistSelector == null)
                fistSelector = new RandomEqualFistForceSelector();

            int fistTotal = commanderForce.Total;

            int seed = unchecked(
                (int)worldTime.TotalGameSeconds ^
                (campaign.NextBattleIndex * 397) ^
                commanderForce.Total);

            ArmyComposition fistForce = fistSelector.CreateForce(fistTotal, seed ^ 0x5F3759DF);

            CampaignBattleSimMode mode = campaign.BattleSimMode;

            if (mode == CampaignBattleSimMode.Generic && campaign.HasSelectedStrategy)
            {
                return TryRunGenericBattle(
                    campaign,
                    campaignSettings,
                    worldTime,
                    commanderForce,
                    fistForce,
                    seed,
                    out record,
                    out error);
            }

            if (mode == CampaignBattleSimMode.Generic && !campaign.HasSelectedStrategy)
            {
                Debug.LogWarning(
                    "[Campaign] Generic mode but no Strategy selected — falling back to RPS for this battle " +
                    "(do not auto-lose on missing strategy data).");
            }

            if (campaignSettings.RequireLargeBattleMode)
            {
                int threshold = battleSettings.SmallBattleThreshold;
                if (commanderForce.Total < threshold || fistForce.Total < threshold)
                {
                    error =
                        $"Campaign Alpha requires Large Battle (both sides >= {threshold}). " +
                        $"Commander={commanderForce.Total}, F.I.S.T.={fistForce.Total}. " +
                        "Small Battle has no Surviving troops for WinningPercentage — limitation deferred.";
                    return false;
                }
            }

            return TryRunRpsBattle(
                campaign,
                battleSettings,
                worldTime,
                commanderForce,
                fistForce,
                seed,
                out record,
                out error);
        }

        private static bool TryRunRpsBattle(
            Campaign campaign,
            BattleSettings battleSettings,
            WorldTime worldTime,
            ArmyComposition commanderForce,
            ArmyComposition fistForce,
            int seed,
            out CampaignBattleRecord record,
            out string error)
        {
            record = null;
            error = null;

            var input = new BattleInput(commanderForce, fistForce);
            var context = new BattleContext(applyDefenderAdvantage: true, seed: seed);
            BattleResult result = BattleResolver.Resolve(input, context, battleSettings);

            if (!CampaignBattleOutcomeEvaluator.TryEvaluateFromLargeResult(
                    result,
                    CommanderIsAttacker,
                    out float cmdWp,
                    out float fistWp,
                    out CampaignBattleSideResult sideResult,
                    out error))
            {
                return false;
            }

            record = CampaignBattleRecord.CreateResolved(
                campaign.NextBattleIndex,
                worldTime.GetDayIndex(),
                worldTime.TotalGameSeconds,
                result,
                CommanderIsAttacker,
                cmdWp,
                fistWp,
                sideResult);

            FinalizeBattle(campaign, record, sideResult, cmdWp, fistWp, "RPS");
            return true;
        }

        private static bool TryRunGenericBattle(
            Campaign campaign,
            CampaignSettings campaignSettings,
            WorldTime worldTime,
            ArmyComposition commanderForce,
            ArmyComposition fistForce,
            int seed,
            out CampaignBattleRecord record,
            out string error)
        {
            record = null;
            error = null;

            float pWin = Mathf.Clamp01(campaignSettings.GenericBattleWinChance);
            var rng = new System.Random(seed);
            bool commanderWins = rng.NextDouble() < pWin;

            float winnerRate = Mathf.Clamp01(campaignSettings.GenericWinnerSurviveRate);
            float loserRate = Mathf.Clamp01(campaignSettings.GenericLoserSurviveRate);
            if (loserRate >= winnerRate)
                loserRate = Mathf.Max(0f, winnerRate - 0.05f);

            // Foundation only: General predicts a win using current survive rates.
            // Does not alter actual survivors and does not evaluate ±10% accuracy yet.
            ArmyComposition predictedCmd = ScaleSurvivors(commanderForce, winnerRate);
            ArmyComposition predictedFist = ScaleSurvivors(fistForce, loserRate);

            ArmyComposition cmdSurv = ScaleSurvivors(
                commanderForce,
                commanderWins ? winnerRate : loserRate);
            ArmyComposition fistSurv = ScaleSurvivors(
                fistForce,
                commanderWins ? loserRate : winnerRate);

            float cmdWp = CampaignBattleOutcomeEvaluator.SafeRatio(cmdSurv.Total, commanderForce.Total);
            float fistWp = CampaignBattleOutcomeEvaluator.SafeRatio(fistSurv.Total, fistForce.Total);

            CampaignBattleSideResult sideResult;
            const float epsilon = 1e-6f;
            if (cmdWp > fistWp + epsilon)
                sideResult = CampaignBattleSideResult.CommanderWin;
            else if (fistWp > cmdWp + epsilon)
                sideResult = CampaignBattleSideResult.FistWin;
            else
                sideResult = CampaignBattleSideResult.Draw;

            CampaignBattleSideResult expected = commanderWins
                ? CampaignBattleSideResult.CommanderWin
                : CampaignBattleSideResult.FistWin;
            if (sideResult != expected)
            {
                error =
                    "Generic mode WP inconsistent with rolled winner. " +
                    "Check GenericWinnerSurviveRate > GenericLoserSurviveRate.";
                return false;
            }

            record = CampaignBattleRecord.CreateResolvedFromSurvivors(
                campaign.NextBattleIndex,
                worldTime.GetDayIndex(),
                worldTime.TotalGameSeconds,
                commanderForce,
                fistForce,
                cmdSurv,
                fistSurv,
                cmdWp,
                fistWp,
                sideResult,
                seed,
                predictedCmd.Total,
                predictedFist.Total,
                CampaignBattleRecord.UnresolvedKronnectCellId);

            FinalizeBattle(
                campaign,
                record,
                sideResult,
                cmdWp,
                fistWp,
                $"Generic/pWin={pWin:0.###}/seed");
            return true;
        }

        private static void FinalizeBattle(
            Campaign campaign,
            CampaignBattleRecord record,
            CampaignBattleSideResult sideResult,
            float cmdWp,
            float fistWp,
            string modeTag)
        {
            campaign.AddBattleRecord(record);
            campaign.IncrementBattlesCompletedToday();
            CampaignTerritoryControlTracker.ApplyBattleResult(campaign, sideResult);

            Debug.Log(
                $"[Campaign] Battle #{record.BattleIndex} [{modeTag}] {sideResult} " +
                $"CmdWP={cmdWp:P1} ({record.CommanderSurviving.Total}/{record.CommanderTroopsSent.Total}) " +
                $"FistWP={fistWp:P1} ({record.FistSurviving.Total}/{record.FistTroopsSent.Total}) " +
                $"Controller={campaign.CurrentController}");
        }

        private static ArmyComposition ScaleSurvivors(ArmyComposition sent, float surviveRate)
        {
            surviveRate = Mathf.Clamp01(surviveRate);
            int inf = SurviveCount(sent.Infantry, surviveRate);
            int cav = SurviveCount(sent.Cavalry, surviveRate);
            int arch = SurviveCount(sent.Archers, surviveRate);
            return new ArmyComposition(inf, cav, arch);
        }

        private static int SurviveCount(int sent, float surviveRate)
        {
            if (sent <= 0)
                return 0;
            return Mathf.Clamp(Mathf.RoundToInt(sent * surviveRate), 0, sent);
        }
    }
}
