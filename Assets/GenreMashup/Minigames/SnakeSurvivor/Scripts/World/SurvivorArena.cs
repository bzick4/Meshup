using System;
using System.Collections.Generic;
using UnityEngine;

namespace GenreMashup.SnakeSurvivor
{
    public sealed class ArenaZombie
    {
        public ZombieRules Rules { get; }
        public Vector2 Position { get; internal set; }
        public int Health { get; internal set; }
        public float Flash { get; internal set; }
        public bool Enraged { get; internal set; }
        internal float BiteClock, JamClock;

        public ArenaZombie(ZombieRules rules, Vector2 position)
        {
            Rules = rules;
            Position = position;
            Health = rules.Health;
            JamClock = rules.JamInterval;
        }
    }

    public sealed class SurvivorArena
    {
        private readonly SurvivorLevel _level;
        private readonly int _damage;
        private readonly List<ArenaZombie> _zombies = new();
        private float _shotClock;
        private float _shield;
        public Vector2 Position { get; private set; } = new(.48f, .44f);
        public IReadOnlyList<ArenaZombie> Zombies => _zombies;
        public int MaxHealth { get; }
        public int Health { get; private set; }
        public int Ammo { get; private set; }
        public int Wave { get; private set; }
        public int Shots { get; private set; }
        public int Kills { get; private set; }
        public bool BossDefeated { get; private set; }
        public ArenaZombie Boss => _zombies.Find(zombie => zombie.Rules.Kind == ZombieKind.Boss && zombie.Health > 0);
        public string WaveTitle => Wave > 0 ? _level.Waves[Wave - 1].Title : "";
        public float ShieldLeft => _shield;
        public event Action Jammed;
        public event Action<Vector2, Vector2> Fired;
        public event Action<int> Bitten;
        public event Action<Vector2, Vector2> Spat;
        public event Action BossEnraged;
        public event Action GrenadeUsed;

        public SurvivorArena(SurvivorLevel level, int vitality, int power)
        {
            _level = level;
            MaxHealth = Health = level.Health + vitality * 2;
            Ammo = level.OpeningAmmo;
            _damage = level.ShotDamage + power;
        }

        public void AddAmmo(int amount) => Ammo += amount;

        public int LoseAmmo(int amount)
        {
            int lost = Mathf.Min(amount, Ammo);
            Ammo -= lost;
            return lost;
        }

        public void Heal(int amount) => Health = Mathf.Min(MaxHealth, Health + amount);
        public void Shield(int seconds) => _shield = Mathf.Max(_shield, seconds);

        public void Grenade(int damage)
        {
            foreach (var zombie in _zombies)
                if ((zombie.Position - Position).sqrMagnitude <= .20f) Hit(zombie, damage);
            GrenadeUsed?.Invoke();
            RemoveDefeated();
        }

        public void Tick(float time, float elapsed)
        {
            while (Wave < _level.Waves.Length && elapsed >= _level.Waves[Wave].StartsAt) SpawnWave();
            _shield = Mathf.Max(0, _shield - time);
            _shotClock -= time;

            ArenaZombie target = null;
            float nearest = float.MaxValue;
            foreach (var zombie in _zombies)
            {
                var distance = (zombie.Position - Position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                target = zombie;
            }

            if (target != null)
            {
                var patrol = new Vector2(.49f + Mathf.Sin(elapsed * .75f) * .17f,
                    .45f + Mathf.Cos(elapsed * .87f) * .13f);
                Vector2 away = nearest < .040f ? (Position - target.Position).normalized * .22f : Vector2.zero;
                Position = Vector2.MoveTowards(Position, patrol + away, time * .17f);
                Position = new Vector2(Mathf.Clamp(Position.x, .13f, .87f), Mathf.Clamp(Position.y, .15f, .80f));

                if (_shotClock <= 0 && Ammo > 0 && nearest <= _level.ShotRange * _level.ShotRange)
                {
                    Ammo--;
                    Shots++;
                    _shotClock = _level.ShotSeconds;
                    Fired?.Invoke(Position, target.Position);
                    Hit(target, _damage);
                    int extras = _level.ShotTargets - 1;
                    if (extras > 0)
                        foreach (var nearby in _zombies)
                        {
                            if (nearby == target || nearby.Health <= 0 ||
                                (nearby.Position - target.Position).sqrMagnitude > .0324f) continue;
                            Hit(nearby, _damage);
                            if (--extras == 0) break;
                        }
                }
            }

            foreach (var zombie in _zombies)
            {
                if (zombie.Health <= 0) continue;
                zombie.Flash = Mathf.Max(0, zombie.Flash - time);
                zombie.BiteClock -= time;
                if (zombie.Rules.JamInterval > 0)
                {
                    zombie.JamClock -= time;
                    if (zombie.JamClock <= 0)
                    {
                        zombie.JamClock += zombie.Rules.JamInterval * (zombie.Enraged ? .60f : 1f);
                        Jammed?.Invoke();
                    }
                }

                var difference = Position - zombie.Position;
                float reach = zombie.Rules.Reach > 0 ? zombie.Rules.Reach : .07f;
                if (difference.sqrMagnitude > reach * reach)
                    zombie.Position = Vector2.MoveTowards(zombie.Position, Position, time * zombie.Rules.Speed * (zombie.Enraged ? 1.25f : 1));
                else if (zombie.BiteClock <= 0 && Health > 0)
                {
                    zombie.BiteClock = .92f;
                    if (zombie.Rules.Kind == ZombieKind.Spitter) Spat?.Invoke(zombie.Position, Position);
                    int damage = _shield > 0 ? 0 : zombie.Rules.Damage + (zombie.Enraged ? 1 : 0);
                    Health = Mathf.Max(0, Health - damage);
                    Bitten?.Invoke(damage);
                }
                Separate(zombie, time);
            }
            RemoveDefeated();
        }

        private void SpawnWave()
        {
            var wave = _level.Waves[Wave++];
            for (int i = 0; i < wave.Enemies.Length; i++)
            {
                float x = (i + Wave) % 2 == 0 ? .06f : .94f;
                float y = .19f + ((i + Wave * 2) % 6) * .12f;
                var rules = wave.Enemies[i];
                _zombies.Add(new ArenaZombie(rules, new Vector2(x, y)));
                if (rules.Kind is ZombieKind.Jammer or ZombieKind.Boss) Jammed?.Invoke();
            }
        }

        private void Separate(ArenaZombie zombie, float time)
        {
            var push = Vector2.zero;
            foreach (var other in _zombies)
            {
                if (other == zombie || other.Health <= 0) continue;
                var difference = zombie.Position - other.Position;
                float distance = new Vector2(difference.x, difference.y * .55f).magnitude;
                if (distance > .001f && distance < .093f)
                    push += difference / distance * (.093f - distance);
            }
            var next = zombie.Position + Vector2.ClampMagnitude(push, .16f) * time * 3;
            zombie.Position = new Vector2(Mathf.Clamp(next.x, .055f, .945f), Mathf.Clamp(next.y, .12f, .85f));
        }

        private void Hit(ArenaZombie zombie, int damage)
        {
            zombie.Health -= damage;
            zombie.Flash = .18f;
            if (zombie.Rules.Kind != ZombieKind.Boss || zombie.Enraged ||
                zombie.Health <= 0 || zombie.Health * 2 > zombie.Rules.Health) return;
            zombie.Enraged = true;
            Jammed?.Invoke();
            Jammed?.Invoke();
            BossEnraged?.Invoke();
        }

        private void RemoveDefeated()
        {
            for (int i = _zombies.Count - 1; i >= 0; i--)
            {
                if (_zombies[i].Health > 0) continue;
                if (_zombies[i].Rules.Kind == ZombieKind.Boss) BossDefeated = true;
                _zombies.RemoveAt(i);
                Kills++;
            }
        }
    }
}
