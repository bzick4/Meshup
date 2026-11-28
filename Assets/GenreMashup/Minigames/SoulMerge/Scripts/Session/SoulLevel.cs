using System;
using GenreMashup.Core;
using UnityEngine;

namespace GenreMashup.SoulMerge
{
    public enum FighterRole { Standard, Duelist, Archer, Guardian }
    public enum SoulTrialRule { None, SummonDuelist, SurvivingArcher, SummonUnderCurse, SummonUnderVow, GuardInterceptions }

    [Serializable]
    public sealed class FighterStats
    {
        public string Title;
        public FighterRole Role;
        [Min(1)] public int Health = 10;
        [Min(1)] public int Damage = 3;
        [Min(.01f)] public float Speed = .09f;
        [Min(.1f)] public float Interval = 1;
        [Min(.01f)] public float Range = .055f;
        [Min(0)] public int Armor;
        [Min(0)] public float CurseInterval;
        [Min(0)] public int EnergyOnDeath;
        [Min(0)] public int SummonSurcharge;
        [Range(0, 1)] public float EnrageThreshold;
        [Min(0)] public int EnrageDamageBonus;
        public bool Splash;
        public Sprite Sprite;
        public GameObject VisualPrefab;
    }

    [Serializable]
    public sealed class SummonDefinition
    {
        public int Tile;
        [Min(0)] public int Cost;
        public FighterStats Fighter;
    }

    [Serializable]
    public sealed class EnemyWave
    {
        public string Title;
        public FighterStats[] Enemies;
    }

    [CreateAssetMenu(menuName = "Genre Mashup/Soul Merge/Уровень")]
    public sealed class SoulLevel : LevelDefinition
    {
        [Min(1)] public int Health = 28;
        [Min(0)] public int StartingEnergy = 3;
        [Min(1)] public int EnergyDivisor = 2;
        [Range(0, 1)] public float ChanceOfFour = .10f;
        public bool TeachFirstSummon;
        [Tooltip("Пустой список означает случайное поле.")]
        public int[] OpeningTiles;
        [Range(0, Board.Count - 1)] public int OpeningCurseCell;
        [Min(0)] public float OpeningCurseSeconds;
        public Sprite Backdrop;
        [Min(0)] public float OpeningSeconds = 6;
        [Min(0)] public float WaveBreak = 4;
        [Min(.1f)] public float CurseSeconds = 6;
        [Min(0)] public float DeadlockGrace = 2;
        [Min(0)] public int VitalityBonus = 4;
        [Min(0)] public int PowerBonus = 1;
        [Range(0, 1)] public float TwoStars = .35f;
        [Range(0, 1)] public float ThreeStars = .7f;
        public SoulTrialRule TrialRule;
        [Min(0)] public int TrialTarget;
        public SummonDefinition[] Summons;
        public EnemyWave[] Waves;
    }
}
