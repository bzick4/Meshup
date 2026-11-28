using System.Collections.Generic;
using GenreMashup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.SnakeSurvivor
{
    public sealed class SurvivorArenaView
    {
        private sealed class ZombieView
        {
            public Image Art, Life;
        }

        private readonly SurvivorLevel _level;
        private readonly SurvivorSession _session;
        private readonly RectTransform _stage;
        private readonly Image _hero, _heroHealth, _tracer, _acid, _blast;
        private readonly Color _uniform;
        private readonly TMP_Text _status, _lesson, _note;
        private readonly Dictionary<ArenaZombie, ZombieView> _zombies = new();
        private readonly List<ArenaZombie> _gone = new();
        private float _shotTime, _spitTime, _hitTime, _blastTime, _noticeTime;
        private Vector2 _from, _to, _acidFrom, _acidTo;
        private string _lastNotice;

        public SurvivorArenaView(RectTransform panel, SurvivorLevel level, SurvivorSession session, Color uniform)
        {
            _level = level;
            _session = session;
            _uniform = uniform;
            var header = Ui.Fill(panel, "Состояние выжившего", Ui.Ink).rectTransform;
            Ui.Place(header, .02f, .899f, .98f, .994f);
            _status = Ui.Text(header, "", 38, Ui.Paper);
            _status.fontStyle = FontStyles.Bold;
            var well = Ui.Fill(panel, "Промышленный двор", Ui.Ink).rectTransform;
            Ui.Place(well, .02f, .30f, .98f, .894f);
            _stage = Ui.Rect(well, "Арена выжившего");
            GameplayViewportController.Fit(_stage, 2);
            var backdrop = Ui.Fill(_stage, "Фон двора", level.Backdrop != null ? Color.white : Ui.Plate);
            backdrop.sprite = level.Backdrop;
            _hero = Ui.Fill(_stage, "Выживший", Color.white);
            _hero.sprite = level.Survivor;
            _hero.preserveAspect = true;
            _tracer = Ui.Fill(_stage, "Трассер выстрела", Ui.Gold);
            _acid = Ui.Fill(_stage, "Выстрел плевуна", Color.white);
            _blast = Ui.Fill(_stage, "Вспышка гранаты", new Color(1f, .60f, .26f, .7f));

            var life = Ui.Fill(panel, "Шкала здоровья", Ui.Ink).rectTransform;
            Ui.Place(life, .025f, .224f, .975f, .292f);
            _heroHealth = Ui.Fill(life, "Запас здоровья", new Color(.13f, .50f, .40f));
            var lesson = Ui.Fill(panel, "Подсказка арены", Ui.Plate).rectTransform;
            Ui.Place(lesson, .025f, .072f, .975f, .214f);
            _lesson = Ui.Text(lesson, "", 37, Ui.Paper);
            Ui.Place(_lesson.rectTransform, .026f, 0, .974f, 1);
            _note = Ui.Text(panel, "", 30, Ui.Gold);
            Ui.Place(_note.rectTransform, .026f, .009f, .974f, .065f);
            session.Arena.Fired += (from, to) => { _from = from; _to = to; _shotTime = .20f; };
            session.Arena.Spat += (from, to) => { _acidFrom = from; _acidTo = to; _spitTime = .3f; };
            session.Arena.Bitten += damage => { if (damage > 0) _hitTime = .25f; };
            session.Arena.GrenadeUsed += () => _blastTime = .32f;
        }

        public void Refresh(float seconds)
        {
            var arena = _session.Arena;
            _shotTime = Mathf.Max(0, _shotTime - seconds);
            _spitTime = Mathf.Max(0, _spitTime - seconds);
            _hitTime = Mathf.Max(0, _hitTime - seconds);
            _blastTime = Mathf.Max(0, _blastTime - seconds);
            _noticeTime = Mathf.Max(0, _noticeTime - seconds);
            if (_session.Notice != _lastNotice)
            {
                _lastNotice = _session.Notice;
                _noticeTime = 4.5f;
            }
            string wave = arena.Wave > 0 ? $"Волна {arena.Wave}/{_level.Waves.Length}" : "Двор";
            _status.text = $"{wave}   ·   ОЗ {arena.Health}/{arena.MaxHealth}   ·   Патроны {arena.Ammo}";
            var boss = arena.Boss;
            Ui.Place(_heroHealth.rectTransform, 0, 0, (float)arena.Health / arena.MaxHealth, 1);
            _heroHealth.color = arena.Health * 3 <= arena.MaxHealth ? new Color(.72f, .23f, .35f) : new Color(.13f, .50f, .40f);
            _lesson.text = _level.TeachesBasics ? BasicLesson() :
                !_session.Started ? $"{_level.Weapon} · {_level.Description}" :
                boss != null ? $"Мутант-носитель · {boss.Health}/{boss.Rules.Health} ОЗ" +
                    (boss.Enraged ? " · Фаза II: чаще блокирует клетки" : " · Уничтожьте его для эвакуации") :
                arena.Ammo == 0 ? "Патроны закончились. Соберите ящик, чтобы выживший снова стрелял." :
                arena.Wave > 0 ? $"{arena.WaveTitle} · {_level.Weapon}" : $"Готовьтесь к первой волне · {_level.Weapon}";
            _note.text = boss?.Enraged == true ? "Мутант вошёл во вторую фазу · держите запас патронов" :
                _noticeTime > 0 ? _lastNotice : arena.ShieldLeft > 0
                ? $"Активный щит · {Mathf.CeilToInt(arena.ShieldLeft)} с"
                : $"Цель · прожить {Mathf.CeilToInt(_level.DurationSeconds)} с";

            Place(_hero.rectTransform, arena.Position, .108f, .24f);
            _hero.color = _hitTime > 0 ? new Color(1, .43f, .43f) :
                arena.ShieldLeft > 0 ? new Color(.63f, .89f, 1) : _uniform;
            _hero.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_session.Elapsed * 11) * 4);
            foreach (var zombie in arena.Zombies)
            {
                if (!_zombies.TryGetValue(zombie, out var view)) _zombies.Add(zombie, view = AddZombie(zombie));
                float size = zombie.Rules.Kind switch { ZombieKind.Boss => .17f, ZombieKind.Brute => .127f, _ => .102f };
                Place(view.Art.rectTransform, zombie.Position, size, size * 2.2f);
                Ui.Place(view.Life.rectTransform, 0, 0, Mathf.Clamp01((float)zombie.Health / zombie.Rules.Health), 1);
                view.Art.color = zombie.Flash > 0 ? new Color(1, .49f, .44f) :
                    zombie.Enraged ? new Color(1, .62f, .73f) :
                    zombie.Rules.Kind == ZombieKind.Spitter ? new Color(.77f, 1, .66f) : Color.white;
            }
            _gone.Clear();
            foreach (var entry in _zombies)
                if (entry.Key.Health <= 0) { Object.Destroy(entry.Value.Art.gameObject); _gone.Add(entry.Key); }
            foreach (var zombie in _gone) _zombies.Remove(zombie);

            DrawTracer(_tracer, _from, _to, _shotTime, Ui.Gold);
            DrawTracer(_acid, _acidFrom, _acidTo, _spitTime, new Color(.58f, 1, .40f));
            _blast.enabled = _blastTime > 0;
            if (_blast.enabled)
            {
                float spread = 1 - _blastTime / .32f;
                Place(_blast.rectTransform, arena.Position, .20f + spread * .55f, .23f + spread * .68f);
                _blast.color = new Color(1, .63f, .22f, .36f * (1 - spread));
                _blast.rectTransform.localRotation = Quaternion.Euler(0, 0, spread * 40);
            }
        }

        private string BasicLesson() =>
            !_session.Started ? "1 · Соберите первые патроны змейкой. Герой ждёт на арене." :
            _session.Arena.Shots == 0 ? "2 · Смотрите на арену. С патронами герой сам выстрелит в ближайшего зомби." :
            _session.BlocksPlaced == 0 ? "3 · Следите за запасом патронов. Мутант выйдет во второй волне." :
            "4 · Мутант перекрывает клетки змейки. Обходите их, пока таймер не истечёт.";

        private void DrawTracer(Image tracer, Vector2 from, Vector2 to, float time, Color color)
        {
            tracer.enabled = time > 0;
            if (!tracer.enabled) return;
            var vector = Vector2.Scale(to - from, _stage.rect.size);
            Place(tracer.rectTransform, (to + from) * .5f, .001f, .012f);
            tracer.rectTransform.sizeDelta = new Vector2(vector.magnitude, 0);
            tracer.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg);
            color.a = Mathf.Clamp01(time * 7);
            tracer.color = color;
            tracer.rectTransform.SetAsLastSibling();
        }

        private ZombieView AddZombie(ArenaZombie zombie)
        {
            string name = zombie.Rules.Kind switch
            {
                ZombieKind.Jammer => "Мутант-помеха", ZombieKind.Spitter => "Плевун",
                ZombieKind.Boss => "Мутант-носитель", _ => "Зомби"
            };
            var art = Ui.Fill(_stage, name, Color.white);
            art.sprite = zombie.Rules.Kind switch
            {
                ZombieKind.Runner => _level.Runner,
                ZombieKind.Jammer => _level.Jammer,
                ZombieKind.Brute => _level.Brute,
                ZombieKind.Boss => _level.Boss,
                ZombieKind.Spitter => _level.Jammer,
                _ => _level.Walker
            };
            art.preserveAspect = true;
            var bar = Ui.Fill(art.transform, "Шкала зомби", Ui.Ink).rectTransform;
            Ui.Place(bar, .09f, .94f, .91f, 1);
            var life = Ui.Fill(bar, "Здоровье", zombie.Rules.Kind == ZombieKind.Jammer
                ? new Color(.74f, .45f, 1) : new Color(1, .42f, .38f));
            return new ZombieView { Art = art, Life = life };
        }

        private static void Place(RectTransform rect, Vector2 at, float width, float height) =>
            Ui.Place(rect, at.x - width / 2, at.y - height / 2, at.x + width / 2, at.y + height / 2);
    }
}
