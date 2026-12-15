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

        [Header("Generic Win Probability")]
        [SerializeField, Range(0.05f, 0.95f)] private float genericPWinMin = 0.45f;
        [SerializeField, Range(0.05f, 0.95f)] private float genericPWinMax = 0.75f;

        [Header("Generic Battle Survivors")]
        [SerializeField, Range(0.05f, 1f)] private float genericWinnerSurviveRate = 0.85f;
        [SerializeField, Range(0f, 0.95f)] private float genericLoserSurviveRate = 0.45f;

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
        public float GenericPWinMin => genericPWinMin;
        public float GenericPWinMax => genericPWinMax;
        public float GenericWinnerSurviveRate => genericWinnerSurviveRate;
        public float GenericLoserSurviveRate => genericLoserSurviveRate;

        public void SetBattlesPerDayForTesting(int value) => battlesPerDay = Mathf.Max(1, value);

#if UNITY_EDITOR
        private void OnValidate()
        {
            battlesPerDay = Mathf.Max(1, battlesPerDay);
            battleDurationGameHours = Mathf.Max(0.1f, battleDurationGameHours);
            campaignDurationGameHours = Mathf.Max(0.1f, campaignDurationGameHours);
            strategyOptionCount = Mathf.Clamp(strategyOptionCount, 1, 6);

            genericPWinMin = Mathf.Clamp(genericPWinMin, 0.05f, 0.95f);
            genericPWinMax = Mathf.Clamp(genericPWinMax, 0.05f, 0.95f);
            if (genericPWinMax < genericPWinMin)
                genericPWinMax = genericPWinMin;

            if (genericLoserSurviveRate >= genericWinnerSurviveRate)
                genericLoserSurviveRate = Mathf.Max(0f, genericWinnerSurviveRate - 0.05f);
        }
#endif
    }
}
