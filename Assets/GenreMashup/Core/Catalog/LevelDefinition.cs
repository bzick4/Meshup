using UnityEngine;

namespace GenreMashup.Core
{
    public class LevelDefinition : ScriptableObject
    {
        public const int TrialBonusPercent = 10;

        public string Id;
        public string Title;
        [TextArea] public string Description;
        [Min(0)] public int Reward = 30;
        public string TrialGoal;
        public string TrialReward;
        public Color TrialTint = Color.white;

        public int TrialBonus(bool completed) => completed && !string.IsNullOrEmpty(TrialGoal)
            ? (int)(((long)Reward * TrialBonusPercent + 50) / 100)
            : 0;
    }
}
