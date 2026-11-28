using UnityEngine;
using UnityEngine.SceneManagement;

namespace GenreMashup.Core
{
    public interface IPausable { bool Paused { get; set; } }
    public enum RunResult { Playing, Victory, Defeat }
    public interface IMinigameSession : IPausable
    {
        RunResult Result { get; }
        void Tick(float seconds);
    }

    public interface ISceneLoader { void Load(string scene); }

    public sealed class SceneLoader : ISceneLoader
    {
        public void Load(string scene) => SceneManager.LoadScene(scene);
    }

    // Здесь хранится только контекст навигации и общие сервисы.
    public sealed class Flow
    {
        public static Flow Current { get; private set; }
        public MinigameCatalog Catalog { get; }
        public SaveService Save { get; }
        public AppSettings Settings { get; }
        public AudioService Audio { get; }
        public MinigameDefinition Game { get; private set; }
        public int LevelIndex { get; private set; }
        public bool OpenGameMenu { get; private set; }
        private readonly ISceneLoader _loader = new SceneLoader();

        private Flow(MinigameCatalog catalog, ISaveStorage storage)
        {
            Catalog = catalog;
            Save = new SaveService(storage ?? DefaultStorage());
            Settings = Save.LoadSettings();
#if UNITY_WEBGL && !UNITY_EDITOR
            Audio = new AudioService(Settings);
#else
            Audio = new AudioService(Settings, Resources.Load<UnityEngine.Audio.AudioMixer>("GenreMixer"));
#endif
            ScreenOrientationService.Apply(Settings.Layout);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = null;

        public static Flow Get(MinigameCatalog catalog = null, ISaveStorage storage = null) =>
            Current ??= new Flow(catalog != null ? catalog : Resources.Load<MinigameCatalog>("MinigameCatalog"), storage);

        private static ISaveStorage DefaultStorage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebSaveStorage();
#else
            return new FileSaveStorage(System.IO.Path.Combine(Application.persistentDataPath, "genre"));
#endif
        }

        public void Select(MinigameDefinition game) { Game = game; LevelIndex = 0; }
        public void Play(MinigameDefinition game, int index)
        {
            if (!game.Available || !Save.LoadProgress(game.Id).IsUnlocked(game, index)) return;
            Game = game;
            LevelIndex = index;
            _loader.Load(game.Scene);
        }

        public void Menu(bool showGameMenu)
        {
            OpenGameMenu = showGameMenu;
            _loader.Load("MainMenu");
        }
    }
}
