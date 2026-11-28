using System;
using System.Collections.Generic;

namespace GenreMashup.SoulMerge
{
    public sealed class Fighter
    {
        public FighterStats Stats { get; }
        public bool Friendly { get; }
        public int Health { get; internal set; }
        public float X { get; internal set; }
        public float Flash { get; internal set; }
        public int SummonTile { get; }
        public Fighter AttackTarget { get; internal set; }
        public int Attacks { get; internal set; }
        public bool Enraged { get; internal set; }
        public bool LastAttackCharged { get; internal set; }
        public float ShieldFlash { get; internal set; }
        internal float AttackClock, CurseClock;
        internal int BonusDamage, LastChargeWave;

        public Fighter(FighterStats stats, bool friendly, float x, int summonTile = 0)
        {
            Stats = stats;
            Friendly = friendly;
            Health = stats.Health;
            X = x;
            SummonTile = summonTile;
            CurseClock = stats.CurseInterval;
        }
    }

    public sealed class Arena
    {
        private readonly SoulLevel _level;
        private readonly List<Fighter> _fighters = new();
        private readonly int _powerBonus;
        private float _waveClock;
        private float _necromancerClock;
        public int Health { get; private set; }
        public int MaxHealth { get; }
        public int ShieldIntercepts { get; private set; }
        public int Wave { get; private set; }
        public int WaveCount => _level.Waves.Length;
        public string CurrentWaveTitle => Wave > 0 ? _level.Waves[Wave - 1].Title : "";
        public bool HasActiveArcher => _fighters.Exists(fighter => fighter.Friendly && fighter.Health > 0 &&
            fighter.Stats.Role == FighterRole.Archer && fighter.Attacks > 0);
        public bool HasGuard => _fighters.Exists(fighter => fighter.Friendly && fighter.Health > 0);
        public bool HasEnemies => _fighters.Exists(fighter => !fighter.Friendly);

        public int SummonSurcharge
        {
            get
            {
                int surcharge = 0;
                foreach (var fighter in _fighters)
                    if (!fighter.Friendly && fighter.Health > 0) surcharge = Math.Max(surcharge, fighter.Stats.SummonSurcharge);
                return surcharge;
            }
        }

        public float NextWave => Math.Max(0, _waveClock);
        public bool Completed { get; private set; }
        public IReadOnlyList<Fighter> Fighters => _fighters;
        public event Action<int> EnemyDefeated;
        public event Action CurseCast;
        public event Action<Fighter> FighterDied;
        public event Action<Fighter> FighterEnraged;

        public Arena(SoulLevel level, int vitality, int power)
        {
            _level = level;
            MaxHealth = Health = level.Health + level.VitalityBonus * vitality;
            _powerBonus = level.PowerBonus * power;
            _waveClock = level.OpeningSeconds;
        }

        public void Summon(FighterStats stats, int tile = 0)
        {
            _fighters.Add(new Fighter(stats, true, .20f, tile) { BonusDamage = _powerBonus });
        }

        public void Tick(float time)
        {
            if (Completed || Health <= 0) return;
            foreach (var fighter in _fighters)
            {
                fighter.Flash = Math.Max(0, fighter.Flash - time);
                fighter.ShieldFlash = Math.Max(0, fighter.ShieldFlash - time);
            }
            if (!HasEnemies)
            {
                if (Wave == WaveCount) { Completed = true; return; }
                _waveClock -= time;
                if (_waveClock <= 0) SpawnWave();
                else return;
            }
            foreach (var fighter in _fighters)
            {
                if (fighter.Health <= 0) continue;
                fighter.AttackClock -= time;
                if (fighter.Stats.CurseInterval > 0)
                {
                    fighter.CurseClock -= time;
                    if (fighter.CurseClock <= 0)
                    {
                        fighter.CurseClock += fighter.Stats.CurseInterval * (fighter.Enraged ? .65f : 1f);
                        CurseCast?.Invoke();
                    }
                }
                var target = Closest(fighter);
                if (target == null && fighter.Friendly) continue;
                float targetX = target?.X ?? .09f;
                float delta = targetX - fighter.X;
                bool charge = fighter.Stats.Role == FighterRole.Duelist && fighter.LastChargeWave != Wave &&
                    Math.Abs(delta) > fighter.Stats.Range && Math.Abs(delta) <= .265f;
                if (charge)
                {
                    fighter.LastChargeWave = Wave;
                    fighter.X = targetX - Math.Sign(delta) * (fighter.Stats.Range * .75f);
                    fighter.AttackClock = 0;
                    delta = targetX - fighter.X;
                }
                if (fighter.Friendly && fighter.Stats.Role == FighterRole.Archer && delta >= 0 && delta < .145f)
                    fighter.X = Math.Max(.18f, fighter.X - time * fighter.Stats.Speed * .66f);

                if (Math.Abs(delta) > fighter.Stats.Range)
                {
                    fighter.X += Math.Sign(delta) * Math.Min(Math.Abs(delta), time * fighter.Stats.Speed);
                }
                else if (fighter.AttackClock <= 0)
                {
                    fighter.AttackClock = fighter.Stats.Interval * (fighter.Enraged ? .8f : 1f);
                    fighter.Attacks++;
                    fighter.LastAttackCharged = charge;
                    if (target != null && !fighter.Friendly) target = CoveredTarget(target);
                    fighter.AttackTarget = target;
                    int damage = fighter.Stats.Damage + fighter.BonusDamage + (charge ? 2 : 0) +
                        (fighter.Enraged ? fighter.Stats.EnrageDamageBonus : 0);
                    if (target == null) Health = Math.Max(0, Health - damage);
                    else
                    {
                        Hit(target, damage);
                        if (fighter.Stats.Splash)
                            foreach (var secondary in _fighters)
                                if (secondary != target && secondary.Friendly != fighter.Friendly &&
                                    Math.Abs(secondary.X - target.X) < .10f) Hit(secondary, damage / 2);
                    }
                }
            }
            // Некромант может добить противника у алтаря, но не заменяет армию.
            _necromancerClock -= time;
            if (_necromancerClock <= 0)
            {
                var invader = _fighters.Find(fighter => !fighter.Friendly && fighter.X < .22f && fighter.Health > 0);
                if (invader != null) { Hit(invader, 1); _necromancerClock = 1.1f; }
            }
            for (int i = _fighters.Count - 1; i >= 0; i--)
            {
                var fighter = _fighters[i];
                if (fighter.Health > 0) continue;
                _fighters.RemoveAt(i);
                FighterDied?.Invoke(fighter);
                if (!fighter.Friendly) EnemyDefeated?.Invoke(fighter.Stats.EnergyOnDeath);
            }
        }

        private Fighter CoveredTarget(Fighter target)
        {
            if (target.Stats.Role == FighterRole.Guardian) return target;
            Fighter protector = null;
            float distance = .19f;
            foreach (var candidate in _fighters)
            {
                if (!candidate.Friendly || candidate.Health <= 0 || candidate.Stats.Role != FighterRole.Guardian) continue;
                float gap = Math.Abs(candidate.X - target.X);
                if (gap >= distance) continue;
                protector = candidate;
                distance = gap;
            }
            if (protector == null) return target;

            protector.ShieldFlash = .36f;
            ShieldIntercepts++;
            return protector;
        }

        private Fighter Closest(Fighter origin)
        {
            Fighter closest = null;
            float distance = float.MaxValue;
            foreach (var candidate in _fighters)
            {
                if (candidate.Friendly == origin.Friendly || candidate.Health <= 0) continue;
                float next = Math.Abs(candidate.X - origin.X);
                if (next >= distance) continue;
                closest = candidate;
                distance = next;
            }
            return closest;
        }

        private void Hit(Fighter target, int damage)
        {
            if (target.Health <= 0) return;
            target.Health -= Math.Max(1, damage - target.Stats.Armor);
            target.Flash = .15f;
            if (target.Health > 0 && !target.Enraged && target.Stats.EnrageThreshold > 0 &&
                target.Health <= target.Stats.Health * target.Stats.EnrageThreshold)
            {
                target.Enraged = true;
                FighterEnraged?.Invoke(target);
            }
        }

        private void SpawnWave()
        {
            var wave = _level.Waves[Wave++];
            _waveClock = _level.WaveBreak;
            for (int i = 0; i < wave.Enemies.Length; i++)
                _fighters.Add(new Fighter(wave.Enemies[i], false, .88f + i * .04f));
        }
    }
}
