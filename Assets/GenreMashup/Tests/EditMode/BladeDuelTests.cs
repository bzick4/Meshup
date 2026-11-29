using System;
using System.Collections.Generic;
using System.Reflection;
using GenreMashup.Core;
using GenreMashup.FoolsBlade;
using NUnit.Framework;

namespace GenreMashup.Tests
{
    public sealed class BladeDuelTests
    {
        [Test]
        public void TrumpBeatsOtherSuitsAndHigherRankBeatsSameSuit()
        {
            var attack = new Card(Suit.Spades, 10);
            Assert.That(new Card(Suit.Spades, 11).Beats(attack, Suit.Hearts), Is.True);
            Assert.That(new Card(Suit.Spades, 9).Beats(attack, Suit.Hearts), Is.False);
            Assert.That(new Card(Suit.Hearts, 6).Beats(attack, Suit.Hearts), Is.True);
            Assert.That(new Card(Suit.Diamonds, 14).Beats(attack, Suit.Hearts), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ThrowInRanksComeFromAttackAndDefenseCards(bool defended)
        {
            var duel = new BladeDuel(new Random(0), 0, 0);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var hands = (List<Card>[])typeof(BladeDuel).GetField("_hands", fields).GetValue(duel);
            typeof(BladeDuel).GetField("_attacker", fields).SetValue(duel, 1);
            hands[0].Clear();
            hands[0].Add(new Card(Suit.Spades, 8));
            hands[1].Clear();
            hands[1].AddRange(new[] {
                new Card(Suit.Spades, 7), new Card(Suit.Hearts, 7), new Card(Suit.Clubs, 8), new Card(Suit.Diamonds, 9)
            });

            Assert.That(duel.Play(0), Is.True);
            Assert.That(defended ? duel.Play(0) : duel.Take(), Is.True);
            Assert.That(duel.ThrowInRanks(), Is.EqualTo(defended ? new[] { 7, 8 } : new[] { 7 }));
            Assert.That(duel.CanPlay(0), Is.True);
            Assert.That(duel.CanPlay(1), Is.EqualTo(defended));
            Assert.That(duel.Play(2), Is.False);
            if (defended)
            {
                Assert.That(duel.Play(1), Is.True);
                Assert.That(duel.Table[1].Attack.Rank, Is.EqualTo(8));
            }
            else
            {
                duel.Tick(1);
                Assert.That(duel.Table[1].Attack.Rank, Is.EqualTo(7));
                duel.Tick(1);
                Assert.That(duel.ResolvingStrike, Is.True);
                Assert.That(duel.Table.Count, Is.EqualTo(2));
            }
        }

        [Test]
        public void EnemyAttackWaitsForExplicitPlayerTake()
        {
            BladeDuel duel = null;
            for (int seed = 0; seed < 40; seed++)
            {
                var candidate = new BladeDuel(new Random(seed), 0, 0);
                if (candidate.Turn == 1) { duel = candidate; break; }
            }
            Assert.That(duel, Is.Not.Null);
            var cues = new System.Collections.Generic.List<BladeCue>();
            duel.Cue += (_, cue, _, _) => cues.Add(cue);
            duel.Tick(1);
            Assert.That(cues, Is.Empty);
            Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Defend));
            Assert.That(duel.Turn, Is.Zero);
            Assert.That(duel.Pass(), Is.False);
            for (int i = 0; i < 10; i++) duel.Tick(1);
            Assert.That(duel.Hand.Count, Is.EqualTo(6));
            Assert.That(duel.Health, Is.EqualTo(duel.MaxHealth(0)));
            Assert.That(duel.Table.Count, Is.EqualTo(1));
            Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Defend));
            Assert.That(duel.Take(), Is.True);
            Assert.That(cues, Is.Empty);
            Assert.That(duel.Pass(), Is.True);
            Assert.That(cues, Is.EqualTo(new[] { BladeCue.Strike }));
            Assert.That(duel.Health, Is.EqualTo(duel.MaxHealth(0)));
            Assert.That(duel.Pass(), Is.False);
            duel.Tick(.2f);
            Assert.That(duel.Health, Is.EqualTo(duel.MaxHealth(0)));
            duel.Tick(1);
            Assert.That(cues, Is.EqualTo(new[] { BladeCue.Strike, BladeCue.Hit }));
            Assert.That(duel.Hand.Count, Is.GreaterThan(6));
            Assert.That(duel.ActionText, Does.Contain("Вы взяли со стола"));

            Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Attack));
            Assert.That(duel.Turn, Is.EqualTo(1));
            Assert.That(duel.Table, Is.Empty);
            int handAfterTake = duel.Hand.Count;
            int healthAfterTake = duel.Health;
            int cuesAfterTake = cues.Count;

            duel.Tick(1);
            Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Defend));
            Assert.That(duel.Turn, Is.Zero);
            Assert.That(duel.CanTake, Is.True);
            for (int i = 0; i < 10; i++) duel.Tick(1);
            Assert.That(duel.Table.Count, Is.EqualTo(1));
            Assert.That(duel.Hand.Count, Is.EqualTo(handAfterTake));
            Assert.That(duel.Health, Is.EqualTo(healthAfterTake));
            Assert.That(cues.Count, Is.EqualTo(cuesAfterTake));
        }

        [Test]
        public void AfterSuccessfulDefenseTheNewCardComesFromTheDeck()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var duel = new BladeDuel(new Random(seed), 0, 0);
                if (duel.Turn != 1) continue;
                duel.Tick(1);
                for (int card = 0; card < duel.Hand.Count; card++)
                {
                    if (!duel.CanPlay(card)) continue;
                    var cues = new System.Collections.Generic.List<BladeCue>();
                    duel.Cue += (_, cue, _, _) => cues.Add(cue);
                    Assert.That(duel.Play(card), Is.True);
                    Assert.That(duel.Hand.Count, Is.EqualTo(5));
                    Card attack = duel.Table[0].Attack;
                    int deckBefore = duel.Remaining;
                    Assert.That(duel.Pass(), Is.True);
                    Assert.That(cues, Is.EqualTo(new[] { BladeCue.Parry }));
                    Assert.That(duel.Hand.Count, Is.EqualTo(6));
                    Assert.That(duel.Hand, Has.No.Member(attack));
                    Assert.That(duel.Remaining, Is.EqualTo(deckBefore - 2));
                    Assert.That(duel.Health, Is.EqualTo(duel.MaxHealth(0)));
                    Assert.That(duel.ActionText, Does.Contain("Из колоды").IgnoreCase);
                    return;
                }
            }
            Assert.Fail("No defendable opening attack in the seeded deals.");
        }

        [Test]
        public void MageChoosesDiamondsInSomeDealsWhereStandardDoesNot()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var standard = new BladeDuel(new Random(seed), 0, 0);
                var mage = new BladeDuel(new Random(seed), 0, 0, BladeEnemyStyle.Mage);
                if (mage.Turn != 1) continue;
                standard.Tick(1);
                mage.Tick(1);
                if (standard.Table[0].Attack.Suit != Suit.Diamonds && mage.Table[0].Attack.Suit == Suit.Diamonds)
                    return;
            }
            Assert.Fail("Mage never chose a different opening diamond.");
        }

        [TestCase(BladeEnemyStyle.Standard)]
        [TestCase(BladeEnemyStyle.Samurai)]
        [TestCase(BladeEnemyStyle.Ninja)]
        [TestCase(BladeEnemyStyle.Mage)]
        public void DealtDuelsCanFinishUsingOnlyLegalActions(BladeEnemyStyle style)
        {
            int totalDamage = 0;
            int strikes = 0, hits = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var duel = new BladeDuel(new Random(seed), 0, 0, style);
                Assert.That(duel.Hand.Count, Is.EqualTo(6));
                Assert.That(duel.EnemyCards, Is.EqualTo(6));
                Assert.That(duel.Remaining, Is.EqualTo(24));

                int healthDelta = 0;
                duel.Cue += (_, cue, _, amount) =>
                {
                    if (cue == BladeCue.Strike) strikes++;
                    if (cue == BladeCue.Hit) { hits++; healthDelta -= amount; totalDamage += amount; }
                    if (cue == BladeCue.Heal) healthDelta += amount;
                };
                for (int turn = 0; turn < 500 && duel.Result == RunResult.Playing; turn++)
                {
                    int previousDelta = healthDelta;
                    int previousHealth = duel.Health + duel.EnemyHealth;
                    if (duel.Turn == 1 || duel.ResolvingStrike) duel.Tick(1);
                    else
                    {
                        int play = -1;
                        for (int index = 0; index < duel.Hand.Count; index++)
                            if (duel.CanPlay(index)) { play = index; break; }
                        Assert.That(play >= 0 ? duel.Play(play) : duel.CanTake ? duel.Take() : duel.Pass(), Is.True);
                    }
                    Assert.That(duel.Table.Count, Is.LessThanOrEqualTo(6));
                    Assert.That(healthDelta - previousDelta, Is.EqualTo(duel.Health + duel.EnemyHealth - previousHealth));
                }
                Assert.That(duel.Result, Is.Not.EqualTo(RunResult.Playing), $"seed {seed}");

            }
            Assert.That(totalDamage, Is.GreaterThan(0));
            Assert.That(strikes, Is.EqualTo(hits));
        }
    }
}
