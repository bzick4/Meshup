using System;
using GenreMashup.Core;

namespace GenreMashup.SoulMerge
{
    public sealed class SoulSession : IMinigameSession
    {
        private readonly SoulLevel _level;
        private float _deadlockTime;
        private int _duelists, _summonsUnderCurse, _summonsUnderVow;
        public Board Board { get; }
        public Arena Arena { get; }
        public SoulBridge Bridge { get; }
        public bool Started { get; private set; }
        public bool AwaitingFirstSummon => _level.TeachFirstSummon && !Started;
        public bool Paused { get; set; }
        public float Seconds { get; private set; }
        public int TrialCount => _level.TrialRule switch
        {
            SoulTrialRule.SummonDuelist => _duelists,
            SoulTrialRule.SurvivingArcher => Arena.HasActiveArcher ? 1 : 0,
            SoulTrialRule.SummonUnderCurse => _summonsUnderCurse,
            SoulTrialRule.SummonUnderVow => _summonsUnderVow,
            SoulTrialRule.GuardInterceptions => Arena.ShieldIntercepts,
            _ => 0
        };
        public bool TrialGoalReached => _level.TrialRule != SoulTrialRule.None && TrialCount >= _level.TrialTarget;
        public RunResult Result { get; private set; }
        public string Reason { get; private set; }
        public string RetryTip { get; private set; }
        public int Stars => 1 + (Arena.Health >= Arena.MaxHealth * _level.TwoStars ? 1 : 0)
                              + (Arena.Health >= Arena.MaxHealth * _level.ThreeStars ? 1 : 0);

        public SoulSession(SoulLevel level, MinigameProgress progress, Random random, int[] initial = null)
        {
            _level = level;
            if (initial == null && level.OpeningTiles?.Length == Board.Count) initial = level.OpeningTiles;
            if (initial == null && level.TeachFirstSummon)
            {
                initial = new int[Board.Count];
                initial[1] = initial[2] = 2;
            }
            Board = new Board(random, level.ChanceOfFour, initial);
            if (level.OpeningCurseSeconds > 0) Board.SetCurse(level.OpeningCurseCell, level.OpeningCurseSeconds);
            Arena = new Arena(level, progress.Vitality, progress.Power);
            Bridge = new SoulBridge(level, Board, Arena);
            Bridge.Summoned += summon =>
            {
                if (summon.Fighter.Role == FighterRole.Duelist) _duelists++;
                if (Board.HasCurse) _summonsUnderCurse++;
                if (Arena.SummonSurcharge > 0) _summonsUnderVow++;
            };
        }

        public bool Move(Direction direction)
        {
            if (Paused || Result != RunResult.Playing || !Board.Move(direction)) return false;
            if (!_level.TeachFirstSummon) Started = true;
            return true;
        }

        public bool Summon(int index) =>
            !Paused && Result == RunResult.Playing && Bridge.TrySummon(index) && (Started = true);

        public void StartBattle()
        {
            if (!Paused && Result == RunResult.Playing) Started = true;
        }

        public void Tick(float seconds)
        {
            if (Paused || Result != RunResult.Playing) return;
            if (Started)
            {
                Seconds += seconds;
                Board.Tick(seconds);
                Arena.Tick(seconds);
            }
            else if (!AwaitingFirstSummon) return;
            if (Arena.Health <= 0) Lose("Некромант пал",
                "Оставляйте энергию на скелета из плитки 4. Когда последний боец погибает, призывайте замену сразу.");
            else if (Arena.Completed) Result = RunResult.Victory;
            else if (!Board.CanMove(Board.HasCurse) && !Bridge.HasSummon(ignoreSurcharge: true))
            {
                _deadlockTime += seconds;
                if (_deadlockTime >= _level.DeadlockGrace) Lose("На поле нет ходов и доступных призывов",
                    "Призывайте бойца, пока поле почти заполнено и ещё есть энергия. Призыв освободит клетку для ходов.");
            }
            else _deadlockTime = 0;
        }

        private void Lose(string reason, string retryTip)
        {
            Reason = reason;
            RetryTip = retryTip;
            Result = RunResult.Defeat;
        }
    }
}
