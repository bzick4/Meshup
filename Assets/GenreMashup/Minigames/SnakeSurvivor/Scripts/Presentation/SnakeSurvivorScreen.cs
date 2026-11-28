using System;
using GenreMashup.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GenreMashup.SnakeSurvivor
{
    public sealed class SnakeSurvivorScreen : GameScreen
    {
        private SurvivorSession _run;
        private SurvivorLevel _level;
        private SnakeBoardView _board;
        private SurvivorArenaView _arena;
        private InputActionMap _map;
        private InputAction[] _directions;
        private InputAction _pause;
        private AudioSource _sound;
        private AudioClip _pickup, _shot, _crash, _jam;
        private bool _finished;
        private int _lastCrashes, _lastBlocks;
        protected override IMinigameSession Session => _run;

        protected override void BuildGame()
        {
            _level = (SurvivorLevel)Level;
            _run = new SurvivorSession(_level, Progress, new System.Random());
            _board = new SnakeBoardView(Mechanics, _level, _run, Steer,
                direction => { if (App.Settings.Swipe) Steer(direction); });
            Color uniform = Color.white;
            foreach (var stage in Game.Levels)
                if (stage.Id == Progress.Equipped && Progress.Record(stage.Id)?.TrialCompleted == true)
                    uniform = Color.Lerp(Color.white, stage.TrialTint, .48f);
            _arena = new SurvivorArenaView(World, _level, _run, uniform);
            _map = new InputActionMap("Snake Survivor");
            _directions = new[] { DirectionKeys("Right", "rightArrow", "d"), DirectionKeys("Up", "upArrow", "w"),
                DirectionKeys("Left", "leftArrow", "a"), DirectionKeys("Down", "downArrow", "s") };
            _pause = _map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            _map.Enable();
            _sound = gameObject.AddComponent<AudioSource>();
            _pickup = Resources.Load<AudioClip>("Snake/Pickup");
            _shot = Resources.Load<AudioClip>("Snake/Shot");
            _crash = Resources.Load<AudioClip>("Snake/Crash");
            _jam = Resources.Load<AudioClip>("Snake/Jam");
            _run.Arena.Fired += (_, _) => App.Audio.Play(_sound, _shot);
            _run.PickedUp += supply =>
            {
                App.Audio.Play(_sound, _pickup);
                string label = supply switch
                {
                    Supply.Ammo => "Патроны", Supply.Medkit => "Аптечка", Supply.Shield => "Щит", _ => "Граната"
                };
                if (Array.IndexOf(Progress.Collection, label) >= 0) return;
                Array.Resize(ref Progress.Collection, Progress.Collection.Length + 1);
                Progress.Collection[^1] = label;
            };
            Draw(0);
        }

        private InputAction DirectionKeys(string name, string arrow, string letter)
        {
            var action = _map.AddAction(name, InputActionType.Button, "<Keyboard>/" + arrow);
            action.AddBinding("<Keyboard>/" + letter);
            return action;
        }

        protected override void Update()
        {
            base.Update();
            if (_run == null || _finished) return;
            if (_pause.WasPressedThisFrame()) TogglePause();
            if (_run.Paused) return;
            for (int i = 0; i < _directions.Length; i++)
                if (_directions[i].WasPressedThisFrame()) Steer((SnakeDirection)i);

            float delta = Mathf.Min(.1f, Time.unscaledDeltaTime);
            _run.Tick(delta);
            if (_lastCrashes != _run.Crashes) App.Audio.Play(_sound, _crash);
            if (_lastBlocks != _run.BlocksPlaced) App.Audio.Play(_sound, _jam);
            _lastCrashes = _run.Crashes;
            _lastBlocks = _run.BlocksPlaced;
            Draw(delta);
            if (_run.Result == RunResult.Playing) return;
            _finished = true;
            ShowResult(_run.Score, _run.Stars, "Выживший пал",
                "Сначала запасите патроны. При низком здоровье ищите аптечку или щит.", _run.TrialReached);
        }

        private void Steer(SnakeDirection direction) => _run.Steer(direction);

        private void Draw(float seconds)
        {
            var timeLeft = Mathf.CeilToInt(Mathf.Max(0, _level.DurationSeconds - _run.Elapsed));
            string objective = timeLeft == 0 && _level.RequiresBoss && !_run.Arena.BossDefeated
                ? "Уничтожьте босса" : $"До эвакуации {timeLeft} с";
            Status.text = $"{Game.Title}  /  {Level.Title}  ·  {objective}";
            if (TrialStatus != null)
            {
                string count = _level.Trial == SurvivorTrial.LowCrashes ? $"сейчас {_run.Crashes}"
                    : $"{Mathf.Min(_run.TrialCount, _level.TrialTarget)}/{_level.TrialTarget}";
                TrialStatus.text = $"Испытание · {Level.TrialGoal} · {count}";
                TrialStatus.color = _run.TrialReached ? Ui.Gold : Ui.Muted;
            }
            _board.Refresh();
            _arena.Refresh(seconds);
        }

        private void OnDestroy()
        {
            _map?.Disable();
            _map?.Dispose();
        }
    }
}
