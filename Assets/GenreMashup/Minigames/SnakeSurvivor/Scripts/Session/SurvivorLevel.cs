using System;
using GenreMashup.Core;
using UnityEngine;

namespace GenreMashup.SnakeSurvivor
{
    public enum Supply { Ammo, Medkit, Shield, Grenade }
    public enum ZombieKind { Walker, Runner, Jammer, Brute, Spitter, Boss }
    public enum SurvivorTrial { None, Pickups, LowCrashes, ShieldPickups, JammedPickups }

    [Serializable]
    public sealed class SupplyRules
    {
        public Supply Kind;
        [Min(1)] public int Amount = 1;
        [Min(0)] public int Growth;
    }

    [Serializable]
    public sealed class ZombieRules
    {
        public ZombieKind Kind;
        [Min(1)] public int Health;
        [Min(0)] public int Damage = 1;
        [Min(.01f)] public float Speed = .1f;
        [Min(0)] public float JamInterval;
        [Min(.01f)] public float Reach = .07f;
    }

    [Serializable]
    public sealed class SurvivorWave
    {
        public string Title;
        [Min(0)] public float StartsAt;
        public ZombieRules[] Enemies;
    }

    [CreateAssetMenu(menuName = "Genre Mashup/Snake Survivor/Уровень")]
    public sealed class SurvivorLevel : LevelDefinition
    {
        [Range(8, 24)] public int Columns = 12;
        [Range(8, 24)] public int Rows = 16;
        [Min(.08f)] public float StepSeconds = .34f;
        [Min(.1f)] public float RecoverySeconds = .85f;
        [Min(0)] public int CrashAmmoLoss = 2;
        [Min(.1f)] public float BlockSeconds = 8f;
        [Min(1)] public int Health = 14;
        public string Weapon = "Пистолет";
        [Min(1)] public int ShotDamage = 2;
        [Range(1, 4)] public int ShotTargets = 1;
        [Range(.1f, 1f)] public float ShotRange = .625f;
        [Min(0)] public int OpeningAmmo;
        public Vector2Int[] Crates;
        public bool TeachesBasics;
        public bool RequiresBoss;
        public SurvivorTrial Trial;
        [Min(0)] public int TrialTarget;
        [Min(.06f)] public float ShotSeconds = .42f;
        [Min(1)] public float DurationSeconds = 34;
        public SupplyRules[] Supplies;
        public SurvivorWave[] Waves;
        public Sprite Backdrop, Survivor, Walker, Runner, Jammer, Brute, Boss;
    }
}
