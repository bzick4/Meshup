using System.Collections.Generic;
using GenreMashup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.SoulMerge
{
    public sealed class ArenaView
    {
        private sealed class FighterView
        {
            public RectTransform Root;
            public Image Art;
            public Image Health;
            public Image Effect;
            public Image Impact;
            public TMP_Text ShieldCue;
            public Outline SurchargeAura;
            public TMP_Text DamageLabel;
            public int LastHealth;
            public float DamageTime;
            public float Death;
            public int Order;
            public int ShownAttacks;
            public float AttackTime;
            public float StepTime;
            public float LastX;
            public Vector2 Center;
            public Rect Slot;
        }

        private readonly SoulSession _run;
        private readonly RectTransform _stage;
        private readonly Image _life;
        private readonly TMP_Text _reserve;
        private readonly RectTransform _effects;
        private const float AttackAnimation = .34f;
        private readonly TMP_Text _lifeText, _wave, _notice;
        private readonly Image[] _waveMarkers;
        private Fighter _enragedBoss;
        private readonly Dictionary<Fighter, FighterView> _views = new();
        private readonly List<Fighter> _expired = new();
        private readonly List<Fighter> _visible = new();
        private readonly List<float> _positions = new();
        private readonly List<Rect> _slots = new();
        private readonly ArenaFormation _formation = new();
        private int _nextOrder;
        private readonly Sprite _undead, _enemy, _boss;
        private readonly Color _accent, _equippedTint;
        private readonly TMP_Text _lessonTitle, _lessonBody;
        private readonly Button _startBattle;
        private readonly SoulLevel _level;
        private readonly Outline _arenaFocus, _healthFocus;
        private bool _battleConfirmed, _sawCurse;
        private int _firstReward;
        private float _energyFocusTime;
        public bool AwaitingBattleConfirmation => _startBattle != null && _run.Started && !_battleConfirmed;
        public bool HighlightsEnergy => _energyFocusTime > 0;
        private float _noticeClock;
        private string _lastNotice;

        public ArenaView(RectTransform world, SoulSession run, Color accent, Sprite backdrop, Sprite mage,
            Sprite undead, Sprite enemy, Sprite boss, SoulLevel level, Color tint)
        {
            _run = run;
            _level = level;
            _accent = accent;
            _equippedTint = tint;
            _undead = undead;
            _enemy = enemy;
            _boss = boss;
            var header = Ui.Fill(world, "Прогресс арены", Ui.Ink).rectTransform;
            Ui.Place(header, .02f, .875f, .98f, .994f);
            _wave = Ui.Text(header, "", 42, Ui.Paper, TextAlignmentOptions.MidlineLeft);
            _wave.fontStyle = FontStyles.Bold;
            Ui.Place(_wave.rectTransform, .037f, .11f, .72f, .94f);
            _waveMarkers = new Image[run.Arena.WaveCount];
            for (int i = 0; i < _waveMarkers.Length; i++)
            {
                float width = .23f / _waveMarkers.Length;
                var marker = Ui.Fill(header, $"Волна {i + 1}", Ui.Line);
                Ui.Place(marker.rectTransform, .73f + i * width, .36f, .73f + (i + .78f) * width, .62f);
                _waveMarkers[i] = marker;
            }
            bool tutorial = run.AwaitingFirstSummon;
            if (tutorial)
            {
                var lesson = Ui.Fill(world, "Обучение", Ui.Plate).rectTransform;
                Ui.Place(lesson, .03f, .063f, .97f, .245f);
                _lessonTitle = Ui.Text(lesson, "", 40, Ui.Gold);
                _lessonBody = Ui.Text(lesson, "", 37, Ui.Paper);
                Ui.Place(_lessonTitle.rectTransform, .03f, .61f, .97f, .98f);
                Ui.Place(_lessonBody.rectTransform, .035f, .04f, .965f, .60f);
                run.Arena.EnemyDefeated += reward =>
                {
                    if (_firstReward > 0 || reward <= 0) return;
                    _firstReward = reward;
                    _energyFocusTime = 7;
                };
            }
            var well = Ui.Fill(world, "Кладбище", Ui.Ink).rectTransform;
            Ui.Place(well, .02f, tutorial ? .322f : .201f, .98f, .87f);
            _stage = Ui.Rect(well, "Арена");
            GameplayViewportController.Fit(_stage, 2);
            var art = Ui.Fill(_stage, level.Title, backdrop != null ? Color.white : Ui.Plate);
            _arenaFocus = AddFocus(art.gameObject);
            art.sprite = backdrop;
            var altar = Ui.Fill(_stage, "Некромант", mage != null ? Color.white : accent);
            altar.sprite = mage;
            altar.preserveAspect = true;
            Ui.Place(altar.rectTransform, .025f, .13f, .165f, .47f);
            _effects = Ui.Rect(_stage, "Боевые эффекты");
            _reserve = Ui.Text(_stage, "", 28, Ui.Paper, TextAlignmentOptions.TopRight);
            Ui.Place(_reserve.rectTransform, .39f, .79f, .98f, .97f);
            var lifeBack = Ui.Fill(world, "Шкала здоровья", Ui.Ink).rectTransform;
            Ui.Place(lifeBack, .03f, tutorial ? .251f : .113f, .97f, tutorial ? .315f : .192f);
            _healthFocus = AddFocus(lifeBack.gameObject);
            _life = Ui.Fill(lifeBack, "Здоровье", new Color(.09f, .40f, .38f));
            _lifeText = Ui.Text(lifeBack, "", 43, Ui.Paper);
            _notice = Ui.Text(world, "", 37, Ui.Muted);
            Ui.Place(_notice.rectTransform, .04f, .008f, .96f, tutorial ? .058f : .107f);
            if (tutorial)
            {
                _startBattle = Ui.ButtonAt(world, "Начать бой", () => _battleConfirmed = true,
                    .60f, .746f, .967f, .849f, Ui.Gold, 40);
                _startBattle.gameObject.SetActive(false);
            }
            run.Bridge.Notice += notice => { _lastNotice = notice; _noticeClock = 3.5f; };
            run.Arena.FighterEnraged += fighter =>
            {
                if (!fighter.Friendly) _enragedBoss = fighter;
            };
            run.Arena.FighterDied += fighter =>
            {
                if (_views.TryGetValue(fighter, out var view)) view.Death = .24f;
            };
        }

        public void Refresh(float time, bool tileSelected)
        {
            var arena = _run.Arena;
            _energyFocusTime = Mathf.Max(0, _energyFocusTime - time);
            bool arenaFocus = AwaitingBattleConfirmation;
            _arenaFocus.enabled = arenaFocus;
            _healthFocus.enabled = _battleConfirmed && _firstReward == 0;
            if (_startBattle != null) _startBattle.gameObject.SetActive(arenaFocus);
            _noticeClock = Mathf.Max(0, _noticeClock - time);
            _wave.text = !_run.Started ? (_run.AwaitingFirstSummon ? "Арена · ждёт первого призыва" : "Арена · первый ход или призыв запускает бой") :
                arenaFocus ? "Арена · скелет готов к бою" : arena.HasEnemies ? $"Волна {arena.Wave}/{arena.WaveCount} · {arena.CurrentWaveTitle}" :
                arena.Wave < arena.WaveCount ? $"Волна {arena.Wave + 1}/{arena.WaveCount} через {Mathf.CeilToInt(arena.NextWave)} с" :
                $"Волна {arena.Wave}/{arena.WaveCount}";
            _lifeText.text = $"Некромант   {arena.Health}/{arena.MaxHealth}";
            _life.color = arena.Health <= arena.MaxHealth * .35f
                ? new Color(.64f, .20f, .30f) : new Color(.09f, .40f, .38f);
            for (int i = 0; i < _waveMarkers.Length; i++)
                _waveMarkers[i].color = i + 1 < arena.Wave || arena.Completed ? _accent :
                    i + 1 == arena.Wave ? Ui.Gold : Ui.Line;
            Ui.Place(_life.rectTransform, 0, 0, Mathf.Clamp01((float)arena.Health / arena.MaxHealth), 1);
            int surcharge = arena.SummonSurcharge;
            bool enrage = _enragedBoss != null && _enragedBoss.Health > 0;
            _notice.color = enrage ? new Color(1f, .50f, .52f) : surcharge > 0 ? Ui.Gold : Ui.Muted;
            _notice.text = enrage ? $"Фаза II · паладин бьёт сильнее · цена призыва +{surcharge}" : surcharge > 0 ? $"Обет жреца · призывы дороже на {surcharge} энергии, пока он жив" :
                _noticeClock > 0 ? _lastNotice :
                _run.Board.HasCurse ? "Фиолетовые клетки закрыты до конца проклятия" : "Цель · защитите некроманта и отбейте все волны";

            if (_lessonTitle != null) RefreshLesson(tileSelected);

            foreach (var fighter in arena.Fighters)
                if (!_views.ContainsKey(fighter)) _views.Add(fighter, Create(fighter));

            _expired.Clear();
            _visible.Clear();
            foreach (var pair in _views)
            {
                if (pair.Key.Health <= 0)
                {
                    pair.Value.Death -= time;
                    if (pair.Value.Death <= 0)
                    {
                        Object.Destroy(pair.Value.Root.gameObject);
                        Object.Destroy(pair.Value.Effect.gameObject);
                        Object.Destroy(pair.Value.Impact.gameObject);
                        _expired.Add(pair.Key);
                        continue;
                    }
                }
                _visible.Add(pair.Key);
            }
            foreach (var fighter in _expired) _views.Remove(fighter);

            _visible.Sort(CompareFighters);
            _positions.Clear();
            foreach (var fighter in _visible) _positions.Add(fighter.X);
            _formation.Arrange(_positions, _slots);

            int overflow = 0;
            for (int i = 0; i < _visible.Count; i++)
            {
                var fighter = _visible[i];
                var view = _views[fighter];
                var slot = _slots[i];
                if (slot.width == 0)
                {
                    if (fighter.Health > 0) overflow++;
                    view.Slot = Rect.zero;
                    view.Root.gameObject.SetActive(false);
                    view.Effect.enabled = view.Impact.enabled = false;
                    continue;
                }

                view.Center = view.Slot.width == 0 ? slot.center :
                    Vector2.MoveTowards(view.Center, slot.center, time * 1.85f);
                slot.center = view.Center;
                view.Slot = slot;
                view.Root.gameObject.SetActive(true);
                Ui.Place(view.Root, slot.xMin, slot.yMin, slot.xMax, slot.yMax);
            }

            _reserve.text = overflow > 0 ? $"Ещё в отряде: +{overflow}" : "";
            foreach (var fighter in _visible)
            {
                var view = _views[fighter];
                if (view.Slot.width > 0) AnimateFighter(fighter, view, time);
            }
        }

        private int CompareFighters(Fighter left, Fighter right)
        {
            // Противники и редкие призывы сохраняют места при переполнении.
            int alive = (right.Health > 0).CompareTo(left.Health > 0);
            if (alive != 0) return alive;
            int side = left.Friendly.CompareTo(right.Friendly);
            if (side != 0) return side;
            int tier = right.SummonTile.CompareTo(left.SummonTile);
            return tier != 0 ? tier : _views[left].Order.CompareTo(_views[right].Order);
        }

        private void AnimateFighter(Fighter fighter, FighterView view, float time)
        {
            bool alive = fighter.Health > 0;
            bool walking = alive && Mathf.Abs(view.LastX - fighter.X) > .0001f;
            view.LastX = fighter.X;
            view.StepTime = walking ? view.StepTime + time * 36 : 0;

            if (view.ShownAttacks != fighter.Attacks)
            {
                view.ShownAttacks = fighter.Attacks;
                view.AttackTime = AttackAnimation;
            }

            view.AttackTime = Mathf.Max(0, view.AttackTime - time);
            float attack = 1 - view.AttackTime / AttackAnimation;
            float swing = view.AttackTime > 0 ? Mathf.Sin(attack * Mathf.PI) : 0;
            bool ranged = fighter.Stats.Range >= .15f;
            bool charge = fighter.LastAttackCharged && view.AttackTime > 0;
            var origin = view.Center + new Vector2(0, .01f);
            var destination = TargetPoint(fighter, origin);
            float sign = Mathf.Sign(destination.x - origin.x);
            float recoil = fighter.Flash / .15f;
            float walk = walking ? Mathf.Abs(Mathf.Sin(view.StepTime)) : 0;
            float drop = alive ? 0 : 1 - view.Death / .24f;
            var pose = view.Art.rectTransform;
            var size = view.Root.rect.size;

            pose.anchoredPosition = new Vector2(
                size.x * sign * ((charge ? .65f : ranged ? -.12f : .25f) * swing - .10f * recoil),
                size.y * (.085f * walk - .20f * drop));
            pose.localRotation = Quaternion.Euler(0, 0, -sign * swing * (charge ? 25 : ranged ? 7 : 18) + drop * 24);
            if (view.ShieldCue != null)
            {
                view.ShieldCue.enabled = fighter.ShieldFlash > 0 && alive;
                view.ShieldCue.alpha = Mathf.Clamp01(fighter.ShieldFlash / .18f);
            }

            Color skin = fighter.Enraged ? new Color(1f, .57f, .58f)
                : fighter.Friendly ? Color.Lerp(Color.white, _equippedTint, .52f) : Color.white;
            if (fighter.ShieldFlash > 0) skin = Color.Lerp(skin, _accent, .55f);
            if (fighter.Flash > 0) skin = Color.Lerp(skin, new Color(1, .48f, .52f), recoil);
            skin.a = alive ? 1 : Mathf.Clamp01(view.Death / .24f);
            view.Art.color = skin;

            int health = Mathf.Max(0, fighter.Health);
            if (health < view.LastHealth)
            {
                view.DamageLabel.text = $"−{view.LastHealth - health}";
                view.DamageTime = .62f;
            }
            view.LastHealth = health;
            view.DamageTime = Mathf.Max(0, view.DamageTime - time);
            view.DamageLabel.enabled = view.DamageTime > 0;
            view.DamageLabel.alpha = Mathf.Clamp01(view.DamageTime / .20f);
            view.DamageLabel.rectTransform.anchoredPosition = new Vector2(0, size.y * (.62f - view.DamageTime) * .26f);
            if (view.SurchargeAura != null) view.SurchargeAura.enabled = alive;
            Ui.Place(view.Health.rectTransform, 0, 0, (float)health / fighter.Stats.Health, 1);
            AnimateEffect(view, fighter, origin, destination, ranged, attack);
        }

        private Vector2 TargetPoint(Fighter fighter, Vector2 origin)
        {
            if (fighter.AttackTarget == null)
                return new Vector2(fighter.Friendly ? origin.x + .10f : .09f, origin.y);
            if (_views.TryGetValue(fighter.AttackTarget, out var target) && target.Slot.width > 0)
                return target.Center + new Vector2(0, .01f);
            return new Vector2(Mathf.Clamp(fighter.AttackTarget.X, .17f, .96f), origin.y);
        }

        private void AnimateEffect(FighterView view, Fighter fighter, Vector2 from, Vector2 to, bool ranged, float attack)
        {
            bool active = view.AttackTime > 0 && fighter.Health > 0;
            view.Effect.enabled = active && attack > .13f && attack < (ranged ? .72f : .68f);
            view.Impact.enabled = active && attack >= (ranged ? .66f : .42f) && attack < .92f;
            var tint = fighter.LastAttackCharged ? new Color(.73f, 1f, .89f) : fighter.Friendly ? _accent : Ui.Gold;
            if (view.Effect.enabled)
            {
                var point = ranged
                    ? Vector2.Lerp(from, to, Mathf.InverseLerp(.13f, .72f, attack))
                    : Vector2.Lerp(from, to, .44f);
                var direction = Vector2.Scale(to - from, _stage.rect.size);
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                view.Effect.color = tint;
                PlaceEffect(view.Effect.rectTransform, point, ranged ? .058f : fighter.LastAttackCharged ? .12f : .064f, ranged ? .010f : .026f,
                    ranged ? angle : angle + Mathf.Lerp(-58, 59, attack));
            }
            if (view.Impact.enabled)
            {
                float flash = Mathf.InverseLerp(.92f, ranged ? .66f : .42f, attack);
                tint.a = flash;
                view.Impact.color = tint;
                PlaceEffect(view.Impact.rectTransform, to,  .021f + (fighter.Stats.Splash ? .075f : .025f) * (1 - flash), .056f, 45);
            }
        }

        private static void PlaceEffect(RectTransform effect, Vector2 point, float width, float height, float angle)
        {
            Ui.Place(effect, point.x - width / 2, point.y - height / 2, point.x + width / 2, point.y + height / 2);
            effect.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private static Outline AddFocus(GameObject target)
        {
            var outline = target.AddComponent<Outline>();
            outline.effectColor = Ui.Gold;
            outline.effectDistance = new Vector2(4, -4);
            outline.enabled = false;
            return outline;
        }

        private void RefreshLesson(bool tileSelected)
        {
            _sawCurse |= _run.Board.HasCurse;
            if (_run.AwaitingFirstSummon)
            {
                if (_run.Bridge.HasSummon())
                    SetLesson("2 / 5 · Призыв", tileSelected
                        ? "Нажмите золотую кнопку «Призвать» или пробел. Вы потратите плитку и указанную энергию."
                        : $"Посмотрите на запас энергии над полем: {_run.Bridge.Energy}. Теперь нажмите золотую плитку 4.");
                else
                    SetLesson("1 / 5 · Слияние", _run.Bridge.Score == 0
                        ? $"Нажмите золотую ← под полем. Две двойки дадут плитку 4 и +{Mathf.Max(1, 4 / _level.EnergyDivisor)} энергии."
                        : "Слияния дают энергию. Продолжайте, пока золотая рамка не отметит доступный призыв.");
            }
            else if (AwaitingBattleConfirmation)
                SetLesson("3 / 5 · Бой", "Найдите скелета слева на арене, рядом с некромантом. Нажмите «Начать бой» — скелет атакует сам.");
            else if (_sawCurse)
                SetLesson("5 / 5 · Проклятие", _run.Board.HasCurse
                    ? "Паладин закрыл фиолетовую клетку. Число показывает, через сколько секунд она откроется."
                    : "Клетка открылась. Продолжайте призывать бойцов, чтобы победить паладина.");
            else if (HighlightsEnergy)
                SetLesson("4 / 5 · Награда за врага", $"Посмотрите на счётчик над полем: первый враг дал +{_firstReward} энергии. Тратьте энергию на подкрепление.");
            else if (_firstReward > 0)
                SetLesson("4 / 5 · Награда за уровень", $"Победите паладина: +{_level.Reward} душ на улучшения. За {_level.TwoStars:P0} здоровья — 2 звезды, за {_level.ThreeStars:P0} — 3.");
            else
                SetLesson("3 / 5 · Бой", "Следите за полосой под ареной. Если здоровье некроманта упадёт до нуля, бой проигран. Призывайте подкрепление.");
        }

        private void SetLesson(string title, string body)
        {
            if (_lessonTitle.text != title) _lessonTitle.text = title;
            if (_lessonBody.text != body) _lessonBody.text = body;
        }

        private FighterView Create(Fighter fighter)
        {
            var sprite = fighter.Stats.Sprite != null ? fighter.Stats.Sprite :
                fighter.Friendly ? _undead : fighter.Stats.CurseInterval > 0 ? _boss : _enemy;
            var root = Ui.Rect(_stage, fighter.Stats.Title);
            var image = Ui.Fill(root, "Спрайт", Color.white);
            if (fighter.Stats.VisualPrefab != null)
            {
                var skin = fighter.Stats.VisualPrefab.GetComponentInChildren<SpriteRenderer>();
                if (skin != null && skin.sprite != null) sprite = skin.sprite;
            }
            image.sprite = sprite;
            image.preserveAspect = true;
            Ui.Place(image.rectTransform, 0, 0, 1, .925f);
            var bar = Ui.Fill(root, "Здоровье", Ui.Ink).rectTransform;
            Ui.Place(bar, .17f, .925f, .83f, 1);
            var damage = Ui.Text(root, "", 31, new Color(1f, .69f, .60f), TextAlignmentOptions.MidlineRight);
            damage.fontStyle = FontStyles.Bold;
            Ui.Place(damage.rectTransform, .54f, .65f, .99f, .94f);
            damage.enabled = false;

            var effect = Ui.Fill(_effects, $"Замах или выстрел · {fighter.Stats.Title}", Color.white);
            var impact = Ui.Fill(_effects, $"Попадание · {fighter.Stats.Title}", Color.white);
            effect.enabled = impact.enabled = false;
            _effects.SetAsLastSibling();
            _reserve.rectTransform.SetAsLastSibling();
            TMP_Text shield = null;
            if (fighter.Stats.Role == FighterRole.Guardian)
            {
                shield = Ui.Text(root, "БЛОК", 29, _accent);
                shield.fontStyle = FontStyles.Bold;
                Ui.Place(shield.rectTransform, .10f, .47f, .91f, .70f);
                shield.enabled = false;
            }
            var aura = !fighter.Friendly && fighter.Stats.SummonSurcharge > 0 ? AddFocus(image.gameObject) : null;
            return new FighterView
            {
                Root = root, Art = image, Health = Ui.Fill(bar, "Запас", fighter.Friendly ? _accent : new Color(.95f, .37f, .44f)),
                Effect = effect, Impact = impact, ShieldCue = shield, Order = _nextOrder++, SurchargeAura = aura,
                DamageLabel = damage, LastHealth = fighter.Health, LastX = fighter.X
            };
        }
    }
}
