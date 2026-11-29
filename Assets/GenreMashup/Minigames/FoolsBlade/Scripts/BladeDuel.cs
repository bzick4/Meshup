using System;
using System.Collections.Generic;
using GenreMashup.Core;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GenreMashup.EditModeTests")]

namespace GenreMashup.FoolsBlade
{
    internal enum Suit { Spades, Clubs, Hearts, Diamonds }
    internal enum DuelPhase { Attack, Defend, ThrowAfterTake }
    internal enum BladeCue { Strike, Parry, Hit, Heal }

    internal readonly struct Card
    {
        public readonly Suit Suit;
        public readonly int Rank;

        public Card(Suit suit, int rank)
        {
            Suit = suit;
            Rank = rank;
        }

        public string RankLabel => FormatRank(Rank);
        public static string FormatRank(int rank) => rank switch { 11 => "В", 12 => "Д", 13 => "К", 14 => "Т", _ => rank.ToString() };
        public string SuitLabel => Suit switch { Suit.Spades => "♠", Suit.Clubs => "♣", Suit.Hearts => "♥", _ => "♦" };
        public string Label => RankLabel + SuitLabel;

        public bool Beats(Card attack, Suit trump) =>
            Suit == attack.Suit ? Rank > attack.Rank : Suit == trump;
    }

    internal sealed class BladeDuel : IMinigameSession
    {
        private readonly List<Card> _deck = new();
        private readonly List<Card>[] _hands = { new(), new() };
        private readonly List<(Card Attack, Card? Defense)> _table = new();
        private readonly int[] _health;
        private readonly int[] _maxHealth;
        private readonly int _power;
        private readonly BladeEnemyStyle _enemyStyle;
        private const float StrikeLead = .48f;
        private float _aiTime, _untilImpact;
        public bool ResolvingStrike => _untilImpact > 0;
        private int _limit;
        private int _attacker;
        private int Defender => 1 - _attacker;
        public int Turn => Phase == DuelPhase.Defend ? Defender : _attacker;
        public DuelPhase Phase { get; private set; }
        public RunResult Result { get; private set; }
        public bool Paused { get; set; }
        public bool Draw { get; private set; }
        public Card Trump { get; }
        public int Remaining => _deck.Count;
        public int EnemyCards => _hands[1].Count;
        public int Health => _health[0];
        public int EnemyHealth => _health[1];
        public int MaxHealth(int fighter) => _maxHealth[fighter];
        public event Action<int, BladeCue, Suit, int> Cue;
        public IReadOnlyList<Card> Hand => _hands[0];
        public IReadOnlyList<(Card Attack, Card? Defense)> Table => _table;
        public string ActionText { get; private set; } = "Рыцари готовы к поединку";

        public BladeDuel(Random random, int vitality, int power, BladeEnemyStyle enemyStyle = BladeEnemyStyle.Standard)
        {
            _maxHealth = new[] { 32 + vitality * 2, 32 };
            _health = (int[])_maxHealth.Clone();
            _power = power;
            _enemyStyle = enemyStyle;
            for (int suit = 0; suit < 4; suit++)
                for (int rank = 6; rank <= 14; rank++)
                    _deck.Add(new Card((Suit)suit, rank));
            for (int i = _deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
            }
            Trump = _deck[0];
            Refill(0);
            Refill(1);
            _attacker = LowestTrump(_hands[1]) < LowestTrump(_hands[0]) ? 1 : 0;
            _limit = Math.Min(5, _hands[Defender].Count);
        }

        private int LowestTrump(List<Card> hand)
        {
            int rank = int.MaxValue;
            foreach (var card in hand)
                if (card.Suit == Trump.Suit) rank = Math.Min(rank, card.Rank);
            return rank;
        }

        public bool CanPlay(int index)
        {
            var hand = _hands[Turn];
            if (Result != RunResult.Playing || Paused || ResolvingStrike || index < 0 || index >= hand.Count) return false;
            var card = hand[index];
            if (Phase == DuelPhase.Defend) return card.Beats(_table[^1].Attack, Trump.Suit);
            if (_table.Count >= _limit) return false;
            return _table.Count == 0 || MatchesTableRank(card.Rank);
        }

        private bool MatchesTableRank(int rank)
        {
            foreach (var pair in _table)
                if (pair.Attack.Rank == rank || pair.Defense?.Rank == rank) return true;
            return false;
        }

        public IEnumerable<int> ThrowInRanks()
        {
            for (int rank = 6; rank <= 14; rank++)
                if (MatchesTableRank(rank)) yield return rank;
        }

        public bool CanTake => Result == RunResult.Playing && !Paused && !ResolvingStrike && Phase == DuelPhase.Defend;
        public bool CanPass => Result == RunResult.Playing && !Paused && !ResolvingStrike && Phase != DuelPhase.Defend && _table.Count > 0;

        public bool Play(int index)
        {
            if (!CanPlay(index)) return false;
            int player = Turn;
            var card = _hands[player][index];
            _hands[player].RemoveAt(index);
            string actor = player == 0 ? "Вы" : "Противник";
            if (Phase == DuelPhase.Defend)
            {
                _table[^1] = (_table[^1].Attack, card);
                ActionText = $"{actor} · парирование {card.Label}";
                Phase = DuelPhase.Attack;
                Cue?.Invoke(player, BladeCue.Parry, card.Suit, 0);
            }
            else
            {
                _table.Add((card, null));
                ActionText = $"{actor} · карта атаки {card.Label}";
                if (Phase != DuelPhase.ThrowAfterTake) Phase = DuelPhase.Defend;
            }
            return true;
        }

        public bool Take()
        {
            if (!CanTake) return false;
            ActionText = Defender == 0 ? "Вы выбрали «Взять»" : "Противник выбрал «Взять»";
            Phase = DuelPhase.ThrowAfterTake;
            return true;
        }

        public bool Pass()
        {
            if (!CanPass) return false;
            bool taken = Phase == DuelPhase.ThrowAfterTake;
            if (taken)
            {
                for (int i = _table.Count - 1; i >= 0; i--)
                {
                    var pair = _table[i];
                    if (pair.Defense.HasValue) continue;
                    var card = pair.Attack;
                    string strike = card.Suit switch
                    {
                        Suit.Clubs => "тяжёлый удар", Suit.Hearts => "удар с лечением",
                        Suit.Diamonds => "магический удар", _ => "удар мечом"
                    };
                    string actor = _attacker == 0 ? "Вы" : "Противник";
                    ActionText = $"{actor} · {strike} {card.Label}";
                    _untilImpact = StrikeLead;
                    Cue?.Invoke(_attacker, BladeCue.Strike, card.Suit, 0);
                    return true;
                }
            }

            ResolveRound(taken);
            return true;
        }

        private void ResolveRound(bool taken)
        {
            int damage = 0;
            foreach (var pair in _table)
            {
                if (taken)
                {
                    _hands[Defender].Add(pair.Attack);
                    if (pair.Defense.HasValue) _hands[Defender].Add(pair.Defense.Value);
                }
                if (pair.Defense.HasValue) Heal(Defender, pair.Defense.Value);
                else
                {
                    damage += 2 + (pair.Attack.Rank - 6) / 3 + (pair.Attack.Suit == Trump.Suit ? 1 : 0)
                        + (_attacker == 0 ? _power : 0);
                    Heal(_attacker, pair.Attack);
                }
            }
            int beforeHit = _health[Defender];
            _health[Defender] = Math.Max(0, beforeHit - damage);
            if (beforeHit > _health[Defender]) Cue?.Invoke(Defender, BladeCue.Hit, default, beforeHit - _health[Defender]);
            int landed = beforeHit - _health[Defender];
            int tableCards = _table.Count;
            foreach (var pair in _table)
                if (pair.Defense.HasValue) tableCards++;
            string round = taken
                ? Defender == 0 ? $"Вы взяли со стола · +{tableCards} в руку" : $"Противник взял со стола · +{tableCards} в руку"
                : "Бито · атака отражена";
            if (landed > 0) round += $" · урон {landed}";

            _table.Clear();
            int playerCardsBeforeDraw = Hand.Count;
            Refill(_attacker);
            Refill(Defender);
            int drawn = Hand.Count - playerCardsBeforeDraw;
            ActionText = drawn > 0 ? $"{round}\nВ вашу руку из колоды · +{drawn}" : round;
            if (!taken) _attacker = Defender;
            Phase = DuelPhase.Attack;
            _limit = Math.Min(6, _hands[Defender].Count);
            CompleteIfNeeded();
        }

        private void Heal(int player, Card card)
        {
            if (card.Suit != Suit.Hearts) return;
            int before = _health[player];
            _health[player] = Math.Min(_maxHealth[player], before + 1 + (card.Rank - 6) / 4 +
                (Trump.Suit == Suit.Hearts ? 1 : 0));
            if (_health[player] > before) Cue?.Invoke(player, BladeCue.Heal, card.Suit, _health[player] - before);
        }

        private void Refill(int player)
        {
            var hand = _hands[player];
            while (hand.Count < 6 && _deck.Count > 0)
            {
                hand.Add(_deck[^1]);
                _deck.RemoveAt(_deck.Count - 1);
            }
            hand.Sort((a, b) => a.Suit == b.Suit ? a.Rank.CompareTo(b.Rank) :
                (a.Suit == Trump.Suit ? 4 : (int)a.Suit).CompareTo(b.Suit == Trump.Suit ? 4 : (int)b.Suit));
        }

        private void CompleteIfNeeded()
        {
            if (Health == 0 || EnemyHealth == 0)
                Result = Health == 0 ? RunResult.Defeat : RunResult.Victory;
            else if (Remaining == 0 && (Hand.Count == 0 || EnemyCards == 0))
            {
                if (Hand.Count == EnemyCards) Draw = Health == EnemyHealth;
                bool won = Hand.Count == 0 && (EnemyCards > 0 || Health > EnemyHealth);
                Result = won ? RunResult.Victory : RunResult.Defeat;
            }
        }

        public void Tick(float seconds)
        {
            if (Paused || Result != RunResult.Playing) return;
            if (ResolvingStrike)
            {
                _untilImpact = Math.Max(0, _untilImpact - seconds);
                if (!ResolvingStrike) ResolveRound(taken: true);
                return;
            }
            if (Turn == 0) { _aiTime = 0; return; }
            _aiTime += seconds;
            if (_aiTime < .8f) return;
            _aiTime = 0;
            int best = -1;
            int cost = int.MaxValue;
            var hand = _hands[1];
            for (int i = 0; i < hand.Count; i++)
            {
                if (!CanPlay(i)) continue;
                var card = hand[i];
                int value = EnemyCardCost(card, hand);
                if (value >= cost) continue;
                cost = value;
                best = i;
            }
            if (best >= 0 && !EnemyShouldHoldTrump(hand[best], hand.Count)) Play(best);
            else if (CanTake) Take();
            else Pass();
        }

        private int EnemyCardCost(Card card, List<Card> hand)
        {
            int cost = card.Rank + (card.Suit == Trump.Suit ? 20 : 0);
            if (Phase == DuelPhase.Defend) return cost;
            if (_enemyStyle == BladeEnemyStyle.Mage)
                return cost - (card.Suit == Suit.Diamonds ? 10 : 0);
            if (_enemyStyle == BladeEnemyStyle.Samurai && _table.Count == 0)
            {
                int followUps = 0;
                foreach (var other in hand)
                    if (other.Rank == card.Rank && other.Suit != card.Suit) followUps++;
                return cost - followUps * 7;
            }
            return cost;
        }

        private bool EnemyShouldHoldTrump(Card card, int handSize) =>
            _enemyStyle == BladeEnemyStyle.Ninja && Phase == DuelPhase.Attack && _table.Count > 0 &&
            Remaining > 0 && handSize > 1 && card.Suit == Trump.Suit;
    }
}
