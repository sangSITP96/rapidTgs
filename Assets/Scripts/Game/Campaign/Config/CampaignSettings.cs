using UnityEngine;

namespace Game.Campaign
{
    [CreateAssetMenu(fileName = "CampaignSettings", menuName = "Game/Campaign/Campaign Settings")]
    public sealed class CampaignSettings : ScriptableObject
    {
        [Header("Battle Schedule")]
        [SerializeField, Min(1)] private int battlesPerDay = 4;
        [SerializeField, Min(0.1f)] private float battleDurationGameHours = 2f;

        [Header("Campaign Duration")]
        [SerializeField, Min(0.1f)] private float campaignDurationGameHours = 24f;

        [Header("Silver Reward")]
        [SerializeField] private int baseSilverPayment = 100;
        [SerializeField] private int silverPerBattleWin = 10;
        [SerializeField] private int silverPerBattleLoss = -5;

        [Header("Force Selection")]
        [SerializeField] private bool equalArmySizeForAlpha = true;

        [Header("Temporary Alpha Assumptions")]
        [SerializeField] private bool temporaryAlphaRewardOwnerOnly = true;
        [SerializeField] private bool requireLargeBattleMode = true;

        [Header("Battle Simulation Mode")]
        [SerializeField] private CampaignBattleSimMode battleSimMode = CampaignBattleSimMode.Rps;

        [Header("Strategy")]
        [SerializeField, Min(1)] private int strategyOptionCount = 3;
        [SerializeField] private MockCommanderEntry[] mockCommanders =
        {
            new MockCommanderEntry
            {
                commanderId = "support-commander-b",
                displayName = "Player B",
                infantry = 24,
                cavalry = 8,
                archers = 8
            },
            new MockCommanderEntry
            {
                commanderId = "support-commander-c",
                displayName = "Player C",
                infantry = 16,
                cavalry = 16,
                archers = 8
            }
        };

        [Header("Projection")]
        [SerializeField, Range(0.05f, 0.95f)] private float rpsProjectedWinRate = 0.5f;

        [Header("Generic Battle")]
        [SerializeField, Range(0.05f, 0.95f)] private float genericBattleWinChance = 0.9f;
        [SerializeField, Range(0.05f, 1f)] private float genericWinnerSurviveRate = 0.85f;
        [SerializeField, Range(0f, 0.95f)] private float genericLoserSurviveRate = 0.45f;

        [Header("Generic Narrative Projections")]
        [SerializeField] private StrategyNarrativeProjectionEntry[] narrativeProjections =
        {
            new StrategyNarrativeProjectionEntry { projectedWinRate = 0.92f, authoredRSquared = 0.93f },
            new StrategyNarrativeProjectionEntry { projectedWinRate = 0.90f, authoredRSquared = 0.90f },
            new StrategyNarrativeProjectionEntry { projectedWinRate = 0.88f, authoredRSquared = 0.87f }
        };

        [Header("Prediction Accuracy")]
        [SerializeField, Range(0.05f, 1f)] private float predictionAccuracyChance = 0.8f;
        [SerializeField, Range(0.01f, 1f)] private float predictionTolerance = 0.1f;

        public int BattlesPerDay => battlesPerDay;
        public float BattleDurationGameHours => battleDurationGameHours;
        public float CampaignDurationGameHours => campaignDurationGameHours;
        public double CampaignDurationGameSeconds => campaignDurationGameHours * 3600d;
        public double BattleDurationGameSeconds => battleDurationGameHours * 3600d;

        public int BaseSilverPayment => baseSilverPayment;
        public int SilverPerBattleWin => silverPerBattleWin;
        public int SilverPerBattleLoss => silverPerBattleLoss;

        public bool EqualArmySizeForAlpha => equalArmySizeForAlpha;
        public bool TemporaryAlphaRewardOwnerOnly => temporaryAlphaRewardOwnerOnly;
        public bool RequireLargeBattleMode => requireLargeBattleMode;

        public CampaignBattleSimMode BattleSimMode => battleSimMode;

        public void SetBattleSimModeForTesting(CampaignBattleSimMode mode) => battleSimMode = mode;

        public int StrategyOptionCount => strategyOptionCount;
        public MockCommanderEntry[] MockCommanders => mockCommanders;

        public float RpsProjectedWinRate => rpsProjectedWinRate;
        public float GenericBattleWinChance => genericBattleWinChance;
        public float GenericWinnerSurviveRate => genericWinnerSurviveRate;
        public float GenericLoserSurviveRate => genericLoserSurviveRate;
        public StrategyNarrativeProjectionEntry[] NarrativeProjections => narrativeProjections;
        public float PredictionAccuracyChance => predictionAccuracyChance;
        public float PredictionTolerance => predictionTolerance;

        public void SetBattlesPerDayForTesting(int value) => battlesPerDay = Mathf.Max(1, value);

        public StrategyNarrativeProjectionEntry GetNarrativeProjection(int optionIndex)
        {
            if (narrativeProjections == null || narrativeProjections.Length == 0)
            {
                return new StrategyNarrativeProjectionEntry
                {
                    projectedWinRate = genericBattleWinChance,
                    authoredRSquared = 0.9f
                };
            }

            int i = Mathf.Clamp(optionIndex, 0, narrativeProjections.Length - 1);
            StrategyNarrativeProjectionEntry entry = narrativeProjections[i];
            if (entry == null)
            {
                return new StrategyNarrativeProjectionEntry
                {
                    projectedWinRate = genericBattleWinChance,
                    authoredRSquared = 0.9f
                };
            }

            return entry;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            battlesPerDay = Mathf.Max(1, battlesPerDay);
            battleDurationGameHours = Mathf.Max(0.1f, battleDurationGameHours);
            campaignDurationGameHours = Mathf.Max(0.1f, campaignDurationGameHours);
            strategyOptionCount = Mathf.Clamp(strategyOptionCount, 1, 6);

            genericBattleWinChance = Mathf.Clamp(genericBattleWinChance, 0.05f, 0.95f);
            predictionAccuracyChance = Mathf.Clamp(predictionAccuracyChance, 0.05f, 1f);
            predictionTolerance = Mathf.Clamp(predictionTolerance, 0.01f, 1f);

            if (genericLoserSurviveRate >= genericWinnerSurviveRate)
                genericLoserSurviveRate = Mathf.Max(0f, genericWinnerSurviveRate - 0.05f);

            if (narrativeProjections != null)
            {
                for (int i = 0; i < narrativeProjections.Length; i++)
                {
                    if (narrativeProjections[i] == null)
                        continue;
                    narrativeProjections[i].projectedWinRate =
                        Mathf.Clamp(narrativeProjections[i].projectedWinRate, 0.05f, 0.95f);
                    narrativeProjections[i].authoredRSquared =
                        Mathf.Clamp01(narrativeProjections[i].authoredRSquared);
                }
            }
        }
#endif
    }
}
