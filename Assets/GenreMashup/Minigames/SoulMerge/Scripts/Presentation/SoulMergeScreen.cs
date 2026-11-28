using System;
using GenreMashup.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GenreMashup.SoulMerge
{
    public sealed class SoulMergeScreen : GameScreen
    {
        [SerializeField] private Sprite _Backdrop, _Mage, _Undead, _Enemy, _Boss;
        [SerializeField] private AudioClip _Music, _Merge, _Summon, _Hit, _Victory, _Defeat;
        private SoulSession _run;
        private BoardView _board;
        private ArenaView _arena;
        private InputActionAsset _actions;
        private InputActionMap _input, _common;
        private InputAction _pause, _summon;
        private InputAction[] _moves;
        private AudioSource _sound, _music;
        private int _lastHealth;
        private bool _resultShown;
        protected override IMinigameSession Session => _run;

        protected override void BuildGame()
        {
            var level = (SoulLevel)Level;
            _run = new SoulSession(level, Progress, new System.Random());
            _board = new BoardView(Mechanics, _run, Game.Accent, Move, Summon,
                direction => { if (App.Settings.Swipe) Move(direction); });
            Color tint = Color.white;
            foreach (var candidate in Game.Levels)
                if (candidate.Id == Progress.Equipped && Progress.Record(candidate.Id)?.TrialCompleted == true)
                    tint = candidate.TrialTint;
            _arena = new ArenaView(World, _run, Game.Accent, level.Backdrop != null ? level.Backdrop : _Backdrop, _Mage, _Undead, _Enemy, _Boss, level, tint);
            _sound = gameObject.AddComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>();
            App.Audio.Music(_music, _Music);
            _lastHealth = _run.Arena.Health;
            _run.Bridge.Summoned += creature =>
            {
                if (Array.IndexOf(Progress.Collection, creature.Fighter.Title) >= 0) return;
                Array.Resize(ref Progress.Collection, Progress.Collection.Length + 1);
                Progress.Collection[^1] = creature.Fighter.Title;
            };
            _actions = Instantiate(Resources.Load<InputActionAsset>("PrototypeActions"));
            _input = _actions.FindActionMap("Soul Merge", true);
            _common = _actions.FindActionMap("Общий интерфейс", true);
            _moves = new[] { _input["Left"], _input["Right"], _input["Up"], _input["Down"] };
            _summon = _input["Summon"];
            _pause = _common["Pause"];
            _input.Enable();
            _common.Enable();
            Draw(0);
        }

        protected override void Update()
        {
            base.Update();
            if (_run == null) return;
            if (_pause.WasPressedThisFrame() && !_resultShown) TogglePause();
            if (_run.Paused || _resultShown)
            {
                if (_input.enabled) _input.Disable();
                return;
            }
            if (!_input.enabled) _input.Enable();
            for (int i = 0; i < _moves.Length; i++)
            {
                if (!_moves[i].WasPressedThisFrame()) continue;
                Move((Direction)i);
                break;
            }
            if (_summon.WasPressedThisFrame()) Summon();
            float delta = Mathf.Min(.1f, Time.unscaledDeltaTime);
            if (!_arena.AwaitingBattleConfirmation) _run.Tick(delta);
            if (_run.Arena.Health < _lastHealth) App.Audio.Play(_sound, _Hit);
            _lastHealth = _run.Arena.Health;
            Draw(delta);
            if (_run.Result == RunResult.Playing) return;
            _resultShown = true;
            App.Audio.Play(_sound, _run.Result == RunResult.Victory ? _Victory : _Defeat);
            ShowResult(_run.Bridge.Score, _run.Stars, _run.Reason, _run.RetryTip, _run.TrialGoalReached);
        }

        private void Draw(float time)
        {
            var elapsed = TimeSpan.FromSeconds(_run.Seconds);
            if (TrialStatus != null)
            {
                var level = (SoulLevel)Level;
                TrialStatus.text = $"Испытание · {level.TrialGoal}   {_run.TrialCount}/{level.TrialTarget}";
                TrialStatus.color = _run.TrialGoalReached ? Ui.Gold : Ui.Muted;
            }
            Status.text = $"{Game.Title}   /   {App.LevelIndex + 1}. {Level.Title}   ·   {elapsed:mm\\:ss}";
            _board.Refresh(time, _arena.AwaitingBattleConfirmation, _arena.HighlightsEnergy);
            _arena.Refresh(time, _board.Selection >= 0);
        }

        private void Move(Direction direction)
        {
            if (_arena.AwaitingBattleConfirmation || !_board.CanMove(direction)) return;
            int previousScore = _run.Bridge.Score;
            if (!_run.Move(direction)) return;
            _board.AnimateMove();
            if (previousScore != _run.Bridge.Score) App.Audio.Play(_sound, _Merge);
        }

        private void Summon()
        {
            if (_arena.AwaitingBattleConfirmation || !_run.Summon(_board.Selection)) return;
            _board.AnimateSummon();
            App.Audio.Play(_sound, _Summon);
        }

        private void OnDestroy()
        {
            _input?.Disable();
            _common?.Disable();
            if (_actions != null) Destroy(_actions);
        }
    }
}
