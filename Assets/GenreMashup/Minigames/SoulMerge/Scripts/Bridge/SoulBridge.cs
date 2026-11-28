using System;

namespace GenreMashup.SoulMerge
{
    public sealed class SoulBridge
    {
        private readonly SoulLevel _level;
        private readonly Board _board;
        private readonly Arena _arena;
        public int Energy { get; private set; }
        public int Score { get; private set; }
        public int Summons { get; private set; }
        public event Action<string> Notice;
        public event Action<SummonDefinition> Summoned;

        public SoulBridge(SoulLevel level, Board board, Arena arena)
        {
            _level = level;
            _board = board;
            _arena = arena;
            Energy = level.StartingEnergy;
            board.Merged += Merge;
            arena.EnemyDefeated += ReturnEnergy;
            arena.CurseCast += CastCurse;
        }

        private void Merge(int value)
        {
            int energy = Math.Max(1, value / _level.EnergyDivisor);
            Score += value;
            Energy += energy;
            Notice?.Invoke($"Слияние {value} · +{energy} энергии");
        }

        private void ReturnEnergy(int energy)
        {
            Energy += energy;
            if (energy > 0) Notice?.Invoke($"Враг повержен · +{energy} энергии");
        }

        private void CastCurse()
        {
            int tile = _board.Curse(_level.CurseSeconds);
            if (tile >= 0) Notice?.Invoke("Проклятие · пустая клетка временно заблокирована");
        }

        public SummonDefinition Definition(int tile) => Array.Find(_level.Summons, creature => creature.Tile == tile);
        public int Cost(SummonDefinition creature) => creature.Cost + _arena.SummonSurcharge;

        public bool CanSummon(int index) => CanSummon(index, _arena.SummonSurcharge);

        private bool CanSummon(int index, int surcharge) =>
            index >= 0 && index < Board.Count && _board.CurseLeft(index) <= 0 &&
            Definition(_board[index]) is { } creature && Energy >= creature.Cost + surcharge;

        public bool TrySummon(int index)
        {
            if (!CanSummon(index)) return false;
            var creature = Definition(_board[index]);
            int cost = Cost(creature);
            Energy -= cost;
            _board.Consume(index);
            _arena.Summon(creature.Fighter, creature.Tile);
            Summons++;
            Summoned?.Invoke(creature);
            Notice?.Invoke($"{creature.Fighter.Title} вышел на арену · −{cost} энергии");
            return true;
        }

        public bool HasSummon(bool ignoreSurcharge = false)
        {
            int surcharge = ignoreSurcharge ? 0 : _arena.SummonSurcharge;
            for (int i = 0; i < Board.Count; i++)
                if (CanSummon(i, surcharge)) return true;
            return false;
        }
    }
}
