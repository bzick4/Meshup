using GenreMashup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.FoolsBlade
{
    internal sealed class BladeArenaView : System.IDisposable
    {
        private static readonly Color Steel = new(.83f, .92f, .99f);
        private static readonly Color Magic = new(.76f, .60f, 1);
        private static readonly Color Heal = new(.56f, .96f, .69f);
        private static readonly Color Hit = new(1, .43f, .37f);
        private static readonly Color Panel = new(.105f, .095f, .09f);
        private static readonly Color Frame = new(.32f, .265f, .20f);
        private static readonly Color Ivory = new(.95f, .90f, .80f);
        private static readonly Color MutedIvory = new(.73f, .67f, .57f);
        private const float CueDuration = .56f;
        private const float HurtDuration = .60f;
        private const float ImpactBeforeFall = .14f;
        private const float FallDuration = .73f;

        private sealed class Fighter
        {
            public Image Art, Bar, Trail;
            public BladeKnightFrames Frames;
            public TMP_Text Health, Number;
            public float Time, Duration;
            public int StartFrame;
            public BladeCue Cue;
            public Suit Suit;
        }

        private readonly BladeDuel _duel;
        private readonly Fighter[] _fighters;
        private readonly TMP_Text _action, _actionDetail;
        private readonly Image _actionAccent;
        private readonly RectTransform _scene;
        private readonly string _enemyName;
        private readonly bool _enemyRanged;
        private const string PlayerPack = "Falcon";
        private float _time;
        public bool ActionPlaying => _fighters[0].Time > 0 || _fighters[1].Time > 0;

        public BladeArenaView(RectTransform world, BladeDuel duel, Sprite backdrop, Sprite knight, Sprite rival, bool useKnightPack,
            BladeLevel stage)
        {
            _duel = duel;
            _enemyName = stage?.EnemyName ?? "Багряный рыцарь";
            _enemyRanged = stage?.EnemyRanged ?? false;
            var scene = Ui.Fill(world, "Арена поединка", Ui.Ink).rectTransform;
            _scene = scene;
            Ui.Place(scene, .02f, .18f, .98f, .856f);
            var scenery = Ui.Fill(scene, "Турнирное ристалище", Color.white);
            scenery.sprite = backdrop;
            scenery.preserveAspect = false;
            _fighters = new[]
            {
                BuildFighter(world, scene, knight, "Сокол", .03f, .47f, new Color(.42f, .67f, .53f)),
                BuildFighter(world, scene, rival, _enemyName, .53f, .97f, new Color(.75f, .43f, .35f))
            };
            if (useKnightPack)
            {
                _fighters[0].Frames = new BladeKnightFrames(PlayerPack);
                _fighters[1].Frames = new BladeKnightFrames(stage?.EnemyPack ?? "Crimson",
                    stage?.EnemyFrameHeight ?? 86, stage?.EnemyPivotX ?? .25f);
            }
            var caption = Ui.Fill(world, "Подпись поединка", Panel).rectTransform;
            Ui.Place(caption, .02f, .032f, .98f, .156f);
            Ui.Place(Ui.Fill(caption, "Верхняя кромка", Frame).rectTransform, 0, .969f, 1, 1);
            _actionAccent = Ui.Fill(caption, "Отметка действия", MutedIvory);
            Ui.Place(_actionAccent.rectTransform, .020f, .21f, .025f, .79f);
            _action = Ui.Text(caption, "", 37, Ivory, TextAlignmentOptions.MidlineLeft);
            _action.fontStyle = FontStyles.Bold;
            _actionDetail = Ui.Text(caption, "", 26, MutedIvory, TextAlignmentOptions.MidlineLeft);
            Ui.Place(_actionDetail.rectTransform, .050f, .05f, .96f, .45f);
            duel.Cue += Animate;
            Tick(0);
        }

        private static Fighter BuildFighter(RectTransform world, RectTransform scene, Sprite sprite,
            string name, float left, float right, Color healthColor)
        {
            var frame = Ui.Fill(world, "Плашка · " + name, Frame).rectTransform;
            Ui.Place(frame, left, .875f, right, .985f);
            var panel = Ui.Fill(frame, "Фон плашки", Panel).rectTransform;
            Ui.Place(panel, 0, 0, 1, 1, 2);
            Ui.Place(Ui.Fill(panel, "Цвет бойца", healthColor).rectTransform, .034f, .32f, .048f, .88f);

            var label = Ui.Text(panel, name, 38, Ivory, TextAlignmentOptions.MidlineLeft);
            label.fontStyle = FontStyles.Bold;
            Ui.Place(label.rectTransform, .071f, .30f, .66f, .94f);
            var health = Ui.Text(panel, "", 31, Ivory, TextAlignmentOptions.MidlineRight);
            health.name = "Очки здоровья";
            Ui.Place(health.rectTransform, .67f, .30f, .955f, .94f);
            var track = Ui.Fill(panel, "Шкала · " + name, new Color(.21f, .18f, .16f)).rectTransform;
            Ui.Place(track, .034f, .117f, .966f, .233f);
            var art = Ui.Fill(scene, name, Color.white);
            art.sprite = sprite;
            art.preserveAspect = true;
            var trail = Ui.Fill(scene, "Эффект · " + name, Color.clear);
            var number = Ui.Text(scene, "", 45, Color.white);
            number.fontStyle = FontStyles.Bold;
            return new Fighter { Art = art, Bar = Ui.Fill(track, "Здоровье", healthColor), Trail = trail, Health = health, Number = number };
        }

        private void Animate(int actor, BladeCue cue, Suit suit, int amount)
        {
            var fighter = _fighters[actor];
            fighter.Cue = cue;
            fighter.Suit = suit;
            fighter.Duration = cue != BladeCue.Hit ? CueDuration :
                IsFallen(actor) ? ImpactBeforeFall + FallDuration : HurtDuration;
            fighter.Time = fighter.Duration;
            fighter.StartFrame = Time.frameCount + 1;
            fighter.Number.text = cue switch
            {
                BladeCue.Hit => $"−{amount}", BladeCue.Heal => $"+{amount}", BladeCue.Parry => "ОТБОЙ", _ => ""
            };
        }

        public void Refresh()
        {
            for (int i = 0; i < _fighters.Length; i++)
            {
                int hp = i == 0 ? _duel.Health : _duel.EnemyHealth;
                int max = _duel.MaxHealth(i);
                var fighter = _fighters[i];
                fighter.Health.text = $"{hp}/{max} ОЗ";
                fighter.Health.color = hp * 3 <= max ? Hit : Ivory;
                Ui.Place(fighter.Bar.rectTransform, 0, 0, hp / (float)max, 1);
            }

            string action = _duel.ActionText;
            int line = action.IndexOf('\n');
            bool hasDetail = line >= 0;
            _action.text = hasDetail ? action[..line] : action;
            _actionDetail.text = hasDetail ? action[(line + 1)..] : "";
            _actionDetail.enabled = hasDetail;
            Ui.Place(_action.rectTransform, .050f, hasDetail ? .43f : .08f, .96f, .92f);
            _actionAccent.color = action.StartsWith("Вы ") ? _fighters[0].Bar.color :
                action.StartsWith("Противник ") ? _fighters[1].Bar.color : MutedIvory;
        }

        public void Tick(float seconds)
        {
            _time += seconds;
            for (int i = 0; i < _fighters.Length; i++)
            {
                var fighter = _fighters[i];
                bool started = Time.frameCount >= fighter.StartFrame;
                float elapsed = fighter.Duration - fighter.Time;
                float progress = fighter.Duration > 0 ? elapsed / fighter.Duration : 1;
                float motion = Mathf.Sin(progress * Mathf.PI);
                float direction = i == 0 ? 1 : -1;
                float x = i == 0 ? .27f : .73f;
                bool active = started && fighter.Time > 0;
                bool fallen = IsFallen(i);
                bool falling = fallen && started && elapsed >= ImpactBeforeFall;
                float fallProgress = Mathf.Clamp01((elapsed - ImpactBeforeFall) / FallDuration);
                float attack = active && fighter.Cue == BladeCue.Strike ? motion : 0;
                bool hit = active && fighter.Cue == BladeCue.Hit;
                float recoil = hit || falling ? Mathf.Clamp01(elapsed / .075f) : 0;
                if (hit && !fallen)
                    recoil *= 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .075f) / .32f));
                if (active && fighter.Cue == BladeCue.Parry) recoil = motion * .6f;
                float lean = direction * (-18 * attack + 12 * recoil);
                float stride = fighter.Suit == Suit.Clubs ? .16f : fighter.Suit == Suit.Diamonds ? .06f : .12f;
                if (i == 1 && _enemyRanged) stride = .025f;
                x += direction * (attack * stride - .054f * recoil);
                float y = .11f - .06f * fallProgress + .02f * attack;
                bool hasFrames = fighter.Frames?.Available == true;
                if (hasFrames)
                {
                    float frameProgress = falling ? fallProgress : fallen ? Mathf.Clamp01(elapsed / ImpactBeforeFall) : progress;
                    fighter.Art.sprite = fighter.Frames.Frame(fighter.Cue, fighter.Suit, active, falling,
                        frameProgress, _time + i * .18f);
                    var art = fighter.Art.rectTransform;
                    art.anchorMin = art.anchorMax = new Vector2(x, .13f);
                    art.pivot = new Vector2(fighter.Frames.PivotX, 0);
                    art.anchoredPosition = Vector2.zero;
                    float scale = Mathf.Min(_scene.rect.height * .70f / 86, _scene.rect.width * .50f / 86);
                    art.sizeDelta = fighter.Art.sprite.rect.size * scale;
                    art.localScale = new Vector3(direction, 1, 1);
                }
                else
                {
                    Ui.Place(fighter.Art.rectTransform, x - .19f, y, x + .19f, y + .66f);
                    fighter.Art.rectTransform.localScale = new Vector3(1, 1 + .04f * attack - .08f * recoil, 1);
                    fighter.Art.rectTransform.localRotation = Quaternion.Euler(0, 0, falling ? direction * Mathf.Lerp(12, 68, fallProgress) : lean);
                }
                float flash = hit ? 1 - Mathf.Clamp01(elapsed / .24f) : 0;
                fighter.Art.color = Color.Lerp(Color.white, Hit, flash);
                float cueProgress = hit ? Mathf.Clamp01(elapsed / HurtDuration) : progress;
                DrawCue(fighter, x, direction, cueProgress, active, hasFrames);
                if (started) fighter.Time = Mathf.Max(0, fighter.Time - seconds);
            }
        }

        private bool IsFallen(int fighter) => (fighter == 0 ? _duel.Health : _duel.EnemyHealth) == 0;

        private static void DrawCue(Fighter fighter, float x, float direction, float progress, bool active, bool hasFrames)
        {
            Color color = fighter.Cue switch
            {
                BladeCue.Hit => Hit, BladeCue.Heal => Heal, BladeCue.Parry => Steel,
                _ => fighter.Suit switch { Suit.Diamonds => Magic, Suit.Hearts => Heal, Suit.Clubs => Ui.Gold, _ => Steel }
            };
            color.a = active ? Mathf.Sin(progress * Mathf.PI) : 0;
            float center = x + direction * .13f;
            float width = fighter.Cue == BladeCue.Strike ? .095f : .040f;
            float thickness = fighter.Suit == Suit.Clubs ? .017f : .010f;
            Ui.Place(fighter.Trail.rectTransform, center - width, .41f - thickness, center + width, .41f + thickness);
            fighter.Trail.rectTransform.localRotation = Quaternion.Euler(0, 0,
                fighter.Cue == BladeCue.Parry ? 72 * direction : -35 * direction);
            bool hasCueFrames = hasFrames && (fighter.Cue == BladeCue.Strike ||
                (fighter.Cue == BladeCue.Parry && fighter.Frames.HasGuard));
            fighter.Trail.color = hasCueFrames || fighter.Cue == BladeCue.Hit ? Color.clear : color;
            float y = .60f + .16f * progress;
            Ui.Place(fighter.Number.rectTransform, x - .18f, y, x + .18f, y + .14f);
            fighter.Number.color = color;
        }
        public void Dispose()
        {
            _duel.Cue -= Animate;
            foreach (var fighter in _fighters)
                fighter.Frames?.Dispose();
        }
    }
}
