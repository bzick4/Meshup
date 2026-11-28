using System;
using GenreMashup.Core;
using UnityEngine;

namespace GenreMashup.SnakeSurvivor
{
    public sealed class SurvivorSession : IMinigameSession
    {
        private readonly SurvivorLevel _level;
        private float _stepTime, _recovery;
        private int _shieldPickups, _jammedPickups;
        public SnakeBoard Board { get; }
        public SurvivorArena Arena { get; }
        public bool Started { get; private set; }
        public bool Paused { get; set; }
        public RunResult Result { get; private set; }
        public float Elapsed { get; private set; }
        public int AmmoPickups { get; private set; }
        public int Pickups { get; private set; }
        public int BlocksPlaced { get; private set; }
        public int Crashes { get; private set; }
        public bool Recovering => _recovery > 0;
        public float RecoveryRemaining => _recovery;
        public int CrashAmmoLost { get; private set; }
        public string CrashReason => Board.LastCollision.Cause switch
        {
            SnakeCollision.Border => "Удар о край поля",
            SnakeCollision.Body => "Столкновение с хвостом",
            SnakeCollision.Crate => "Удар о ящик",
            _ => "Въезд в перекрытую клетку"
        };
        public int Score => Arena.Kills * 100 + Pickups * 25;
        public int Stars => Arena.Health >= Arena.MaxHealth * .70f ? 3 : Arena.Health >= Arena.MaxHealth * .35f ? 2 : 1;
        public string Notice { get; private set; }
        public int TrialCount => _level.Trial switch
        {
            SurvivorTrial.Pickups => Pickups,
            SurvivorTrial.LowCrashes => Crashes,
            SurvivorTrial.ShieldPickups => _shieldPickups,
            SurvivorTrial.JammedPickups => _jammedPickups,
            _ => 0
        };
        public bool TrialReached => _level.Trial != SurvivorTrial.None &&
            (_level.Trial == SurvivorTrial.LowCrashes ? TrialCount <= _level.TrialTarget : TrialCount >= _level.TrialTarget);
        public event Action<Supply> PickedUp;

        public SurvivorSession(SurvivorLevel level, MinigameProgress progress, System.Random random)
        {
            _level = level;
            Board = new SnakeBoard(level, random);
            Arena = new SurvivorArena(level, progress.Vitality, progress.Power);
            Arena.Jammed += () =>
            {
                if (!Board.AddBlock()) return;
                BlocksPlaced++;
                Notice = "Мутант заблокировал клетку змейки";
            };
        }

        public bool Steer(SnakeDirection direction)
        {
            if (Paused || Recovering || Result != RunResult.Playing) return false;
            if (!Started)
            {
                if (direction != SnakeDirection.Right) return false;
                Started = true;
                _stepTime = _level.StepSeconds;
                return true;
            }
            return Board.QueueTurn(direction);
        }

        public void Tick(float seconds)
        {
            if (!Started || Paused || Result != RunResult.Playing) return;
            Elapsed += seconds;
            Board.TickBlocks(seconds);
            if (Recovering) _recovery = Mathf.Max(0, _recovery - seconds);
            else
            {
                _stepTime += seconds;
                while (_stepTime >= _level.StepSeconds)
                {
                    _stepTime -= _level.StepSeconds;
                    if (!AdvanceSnake()) break;
                }
            }

            Arena.Tick(seconds, Elapsed);
            if (Arena.Health <= 0) Result = RunResult.Defeat;
            else if (Elapsed >= _level.DurationSeconds && (!_level.RequiresBoss || Arena.BossDefeated)) Result = RunResult.Victory;
        }

        private bool AdvanceSnake()
        {
            switch (Board.Step(out var item))
            {
                case SnakeStep.PickedUp:
                    Pickups++;
                    if (Board.Blocks.Count > 0) _jammedPickups++;
                    switch (item.Kind)
                    {
                        case Supply.Ammo:
                            AmmoPickups++;
                            Arena.AddAmmo(item.Amount);
                            Notice = $"На арену доставлены патроны · +{item.Amount}";
                            break;
                        case Supply.Medkit:
                            int healthBefore = Arena.Health;
                            Arena.Heal(item.Amount);
                            int restored = Arena.Health - healthBefore;
                            Notice = restored > 0 ? $"Аптечка · +{restored} ОЗ" : "Аптечка · здоровье уже полное";
                            break;
                        case Supply.Shield:
                            _shieldPickups++;
                            Arena.Shield(item.Amount);
                            Notice = $"Щит · защита на {item.Amount} с";
                            break;
                        case Supply.Grenade:
                            Arena.Grenade(item.Amount);
                            Notice = "Граната · взрыв вокруг выжившего";
                            break;
                    }
                    PickedUp?.Invoke(item.Kind);
                    break;
                case SnakeStep.Crashed:
                    Crashes++;
                    CrashAmmoLost = Arena.LoseAmmo(_level.CrashAmmoLoss);
                    Board.Reset();
                    Board.Refill();
                    _stepTime = 0;
                    _recovery = _level.RecoverySeconds;
                    Notice = CrashAmmoLost > 0 ? $"{CrashReason} · −{CrashAmmoLost} патр." : $"{CrashReason} · бой продолжается";
                    return false;
            }
            return true;
        }
    }
}
