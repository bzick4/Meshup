using System;
using System.IO;
using UnityEngine;

namespace GenreMashup.Core
{
    public interface ISaveStorage
    {
        string Read(string key);
        void Write(string key, string json);
        void Delete(string key);
    }

    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _root;
        public FileSaveStorage(string root) => _root = root;
        private string PathFor(string key) => Path.Combine(_root, key + ".json");
        public string Read(string key) => File.Exists(PathFor(key)) ? File.ReadAllText(PathFor(key)) : null;
        public void Write(string key, string json)
        {
            Directory.CreateDirectory(_root);
            var path = PathFor(key);
            File.WriteAllText(path + ".tmp", json);
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
        }
        public void Delete(string key) => File.Delete(PathFor(key));
    }

    public sealed class WebSaveStorage : ISaveStorage
    {
        public string Read(string key) => PlayerPrefs.GetString(key, "");
        public void Write(string key, string json) { PlayerPrefs.SetString(key, json); PlayerPrefs.Save(); }
        public void Delete(string key) { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
    }

    public enum ScreenOrientationMode { Auto, Portrait, Landscape }
    public enum GameplayLayoutMode { PortraitBottom, LandscapeLeft, LandscapeRight }

    [Serializable]
    public sealed class LayoutSettings
    {
        public ScreenOrientationMode Orientation;
        public bool ControlsRight;
        public float Split;
    }

    [Serializable]
    public sealed class AppSettings
    {
        public int Version = 1;
        public LayoutSettings Layout = new();
        public float Master = 1, Music = .65f, Sfx = .8f, Ui = .8f;
        public string Language = "ru";
        public bool Swipe = true;
    }

    [Serializable]
    public sealed class LevelRecord
    {
        public string Id;
        public int Stars, Score;
        public bool TrialCompleted;
    }

    public interface IMinigameProgress
    {
        bool IsUnlocked(MinigameDefinition game, int level);
    }

    [Serializable]
    public sealed class MinigameProgress : IMinigameProgress
    {
        public int Version = 1;
        public int Attempts, Wins, Currency, Vitality, Power;
        public LevelRecord[] Records = Array.Empty<LevelRecord>();
        public string[] Collection = Array.Empty<string>();
        public string Equipped;
        public LevelRecord Record(string id) => Array.Find(Records, entry => entry.Id == id);
        public bool IsUnlocked(MinigameDefinition game, int level) =>
            level >= 0 && level < game.Levels.Length && (level == 0 || Record(game.Levels[level - 1].Id) != null);
        public bool Award(LevelDefinition level, int stars, int score, bool trialCompleted = false)
        {
            Wins++;
            Currency += level.Reward + level.TrialBonus(trialCompleted);
            var record = Record(level.Id);
            if (record == null)
            {
                record = new LevelRecord { Id = level.Id };
                Array.Resize(ref Records, Records.Length + 1);
                Records[^1] = record;
            }
            record.Stars = Mathf.Max(record.Stars, stars);
            record.Score = Mathf.Max(record.Score, score);
            bool earned = trialCompleted && !record.TrialCompleted && !string.IsNullOrEmpty(level.TrialReward);
            record.TrialCompleted |= earned;
            return earned;
        }
        public int UpgradeCost(bool power) => 20 * (1 + (power ? Power : Vitality));
        public bool Buy(bool power)
        {
            var cost = UpgradeCost(power);
            if (Currency < cost) return false;
            Currency -= cost;
            if (power) Power++;
            else Vitality++;
            return true;
        }
    }

    public sealed class SaveService
    {
        private readonly ISaveStorage _storage;
        public SaveService(ISaveStorage storage) => _storage = storage;
        public AppSettings LoadSettings()
        {
            var settings = Read<AppSettings>("settings", item => item.Version == 1);
            settings.Layout ??= new LayoutSettings();
            return settings;
        }
        public MinigameProgress LoadProgress(string id)
        {
            var progress = Read<MinigameProgress>("progress-" + id, item => item.Version == 1);
            progress.Records = Array.FindAll(progress.Records ?? Array.Empty<LevelRecord>(), record => record != null);
            progress.Collection ??= Array.Empty<string>();
            return progress;
        }
        private T Read<T>(string key, Func<T, bool> valid) where T : class, new()
        {
            try
            {
                var json = _storage.Read(key);
                if (!string.IsNullOrEmpty(json))
                {
                    var item = JsonUtility.FromJson<T>(json);
                    if (item != null && valid(item)) return item;
                }
            }
            catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Ошибка чтения {key}: {error.Message}");
            }
            return new T();
        }
        public void Save(AppSettings settings) => _storage.Write("settings", JsonUtility.ToJson(settings));
        public void Save(string id, MinigameProgress progress) => _storage.Write("progress-" + id, JsonUtility.ToJson(progress));
        public void Reset(string id) => _storage.Delete("progress-" + id);
    }
}
