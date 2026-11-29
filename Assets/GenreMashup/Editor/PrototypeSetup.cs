using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GenreMashup.Core;
using GenreMashup.FoolsBlade;
using GenreMashup.SoulMerge;
using GenreMashup.SnakeSurvivor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GenreMashup.Editor
{
    public static class PrototypeSetup
    {
        private const string Root = "Assets/GenreMashup";
        private const string SharedArt = Root + "/Shared/Art/";
        private const string ResourcesPath = Root + "/Core/Catalog/Resources";
        private const string Soul = Root + "/Minigames/SoulMerge";
        private const string CatalogPath = ResourcesPath + "/MinigameCatalog.asset";
        private static readonly string[] SceneNames = { "SoulMerge", "SnakeSurvivor", "FoolsBlade", "BlockAndDrive" };

        [MenuItem("Genre Mashup/Setup Prototype", priority = 0)]
        public static void SetupPrototype()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            SetupCoreAssets();
            for (int i = 0; i < SceneNames.Length; i++) SetupGame(i);
            var catalog = AssetDatabase.LoadAssetAtPath<MinigameCatalog>(CatalogPath);
            var definitions = SceneNames.Select(name => AssetDatabase.LoadAssetAtPath<MinigameDefinition>(DefinitionPath(name)));
            var existing = catalog.Games ?? Array.Empty<MinigameDefinition>();
            var games = existing.Concat(definitions).Where(game => game != null).Distinct().ToArray();
            if (!existing.SequenceEqual(games))
            {
                catalog.Games = games;
                EditorUtility.SetDirty(catalog);
            }
            ConfigureBuildScenes(catalog);
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode && previous.Any(scene => !string.IsNullOrEmpty(scene.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            ValidateProject();
        }

        [MenuItem("Genre Mashup/Setup Core", priority = 10)]
        public static void SetupCore() => RunSetup(SetupCoreAssets);

        [MenuItem("Genre Mashup/Setup Soul Merge", priority = 11)]
        public static void SetupSoulMerge() => RunSetup(() => SetupGame(0));

        [MenuItem("Genre Mashup/Setup Snake Survivor", priority = 12)]
        public static void SetupSnakeSurvivor() => RunSetup(() => SetupGame(1));

        [MenuItem("Genre Mashup/Setup Fool's Blade", priority = 13)]
        public static void SetupFoolsBlade() => RunSetup(() => SetupGame(2));

        [MenuItem("Genre Mashup/Setup Block & Drive", priority = 14)]
        public static void SetupBlockAndDrive() => RunSetup(() => SetupGame(3));

        private static void RunSetup(Action create)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            SetupCoreAssets();
            create();
            ConfigureBuildScenes(AssetDatabase.LoadAssetAtPath<MinigameCatalog>(CatalogPath));
            AssetDatabase.SaveAssets();
            if (previous.Any(scene => !string.IsNullOrEmpty(scene.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }

        private static void SetupCoreAssets()
        {
            var catalog = Asset<MinigameCatalog>(CatalogPath, item => item.Games = Array.Empty<MinigameDefinition>());
            Scene<Bootstrap>(Root + "/Scenes/Bootstrap.unity", component => Reference(component, "_Catalog", catalog));
            Scene<MainMenu>(Root + "/Scenes/MainMenu.unity");
            SetupActions();
            MixerSetup.Ensure();
        }

        private static void SetupGame(int index)
        {
            string name = SceneNames[index];
            string folder = GamePath(name);
            var layout = Asset<LayoutConfiguration>(folder + "/Configs/Layout.asset", _ => { });
            var cover = ImportSprite(SharedArt + name + ".png");
            var icon = ImportSprite(SharedArt + name + "Icon.png");
            var level = index == 0 ? SetupFirstLevel() : null;
            var definition = Asset<MinigameDefinition>(DefinitionPath(name), game =>
            {
                game.Id = new[] { "soul-merge", "snake-survivor", "fools-blade", "block-and-drive" }[index];
                game.Title = new[] { "Soul Merge", "Snake Survivor", "Fool’s Blade", "Block & Drive" }[index];
                game.Subtitle = new[] { "2048 и некромантия", "Змейка и выживание", "Дурак и рыцарский бой", "Падающие блоки и гонки" }[index];
                game.Description = new[]
                {
                    "Объединяйте души и поднимайте нежить. Удержите Старое кладбище, пока паладин проклинает ваше поле.",
                    "Собирайте припасы змейкой и поддерживайте выжившего на арене.",
                    "Атакуйте и отбивайтесь картами, чтобы провести рыцаря через сражение.",
                    "Собирайте линии, чтобы дать машине топливо, ремонт и огневую мощь."
                }[index];
                game.Tutorial = "Сдвигайте поле свайпом, стрелками или WASD. Слияния дают энергию. Выберите плитку 4 или выше и нажмите «Призвать» или пробел. Нежить вступит в бой, а уничтоженные враги вернут энергию. Проклятые клетки временно блокируют сдвиги и появление плиток.";
                game.Scene = name;
                game.Layout = layout;
                game.Available = index == 0;
                game.TutorialLevel = level;
                game.Levels = level != null ? new LevelDefinition[] { level } : Array.Empty<LevelDefinition>();
                game.Preview = cover;
                game.Icon = icon;
                game.Accent = new[] { new Color(.66f, .86f, .88f), new Color(.44f, .85f, .60f),
                    new Color(.95f, .71f, .47f), new Color(.52f, .71f, 1) }[index];
                if (index == 0)
                {
                    game.VitalityUpgradeName = "Здоровье некроманта";
                    game.PowerUpgradeName = "Урон нежити";
                }
                game.Currency = new[] { "Души", "Детали", "Золото", "Запчасти" }[index];
            });
            if (level != null)
            {
                var levels = new[] { SetupVillage(level), SetupForest(level), SetupMonastery(level), SetupFortress(level) };
                foreach (var next in levels)
                {
                    if (definition.Levels.Any(item => item != null && item.Id == next.Id)) continue;
                    definition.Levels = definition.Levels.Append(next).ToArray();
                    EditorUtility.SetDirty(definition);
                }
            }
            var catalog = AssetDatabase.LoadAssetAtPath<MinigameCatalog>(CatalogPath);
            catalog.Games ??= Array.Empty<MinigameDefinition>();
            if (!catalog.Games.Contains(definition))
            {
                catalog.Games = catalog.Games.Append(definition).ToArray();
                EditorUtility.SetDirty(catalog);
            }
            string scenePath = ScenePath(name);
            if (index == 1)
            {
                ConfigureSnakeSurvivor(definition, scenePath);
                return;
            }
            if (index == 2)
            {
                var duel = Asset<BladeLevel>(folder + "/Configs/FirstDuel.asset", item =>
                {
                    item.Id = "first-duel";
                    item.Title = "Первый поединок";
                    item.Description = "Отбейте атаки Багряного рыцаря и избавьтесь от карт или победите его в поединке.";
                    item.Reward = 35;
                });
                definition.Available = true;
                definition.TutorialLevel = duel;
                var second = Asset<BladeLevel>(folder + "/Configs/SecondDuel.asset", item =>
                {
                    item.Id = "raven-duel";
                    item.Title = "Поединок с Вороном";
                    item.Description = "Победите второго соперника на ристалище.";
                    item.Reward = 40;
                    item.EnemyName = "Рыцарь Ворон";
                    item.EnemyPack = "Raven";
                });
                definition.Levels = new LevelDefinition[] { duel, second }
                    .Concat(AssetDatabase.FindAssets("t:BladeLevel", new[] { folder + "/Configs" })
                        .Select(guid => AssetDatabase.LoadAssetAtPath<BladeLevel>(AssetDatabase.GUIDToAssetPath(guid)))
                        .Where(item => item != duel && item != second)
                        .OrderBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal))
                    .ToArray();
                definition.Tutorial = "Светлые карты можно сыграть. Защищайтесь старшей картой той же масти или козырем. Если отбиться нечем, нажмите «Взять».";
                EditorUtility.SetDirty(definition);
                var backdrop = ImportSprite(folder + "/Art/TournamentLists.png");
                definition.Preview = backdrop;
                Scene<FoolsBladeScreen>(scenePath, screen =>
                {
                    Reference(screen, "_Backdrop", backdrop);
                    Reference(screen, "_Knight", ImportSprite(folder + "/Art/FalconKnight.png"));
                    Reference(screen, "_Rival", ImportSprite(folder + "/Art/CrimsonKnight.png"));
                });
                return;
            }
            if (index != 0)
            {
                Scene<DevelopmentScreen>(scenePath);
                return;
            }
            Scene<SoulMergeScreen>(scenePath, screen =>
            {
                Reference(screen, "_Backdrop", ImportSprite(Soul + "/Art/Graveyard.png"));
                Reference(screen, "_Mage", ImportSprite(Soul + "/Art/Necromancer.png"));
                Reference(screen, "_Undead", ImportSprite(Soul + "/Art/Skeleton.png"));
                Reference(screen, "_Enemy", ImportSprite(Soul + "/Art/Hunter.png"));
                Reference(screen, "_Boss", ImportSprite(Soul + "/Art/Paladin.png"));
                foreach (string cue in new[] { "Music", "Merge", "Summon", "Hit", "Victory", "Defeat" })
                    Reference(screen, "_" + cue, AssetDatabase.LoadAssetAtPath<AudioClip>(Soul + "/Audio/" + cue + ".wav"));
            });
        }

        private static void ConfigureSnakeSurvivor(MinigameDefinition game, string scenePath)
        {
            string folder = GamePath("SnakeSurvivor");
            var arena = Asset<SurvivorLevel>(folder + "/Configs/AbandonedYard.asset", level =>
            {
                level.Id = "abandoned-yard";
                level.Title = "Заброшенный двор";
                level.Description = "Доставляйте патроны и продержитесь до эвакуации 34 секунды.";
                level.Reward = 35;
                level.Backdrop = ImportSprite(folder + "/Art/AbandonedYard.png");
                level.Survivor = ImportSprite(folder + "/Art/Survivor.png");
                level.Walker = ImportSprite(folder + "/Art/Walker.png");
                level.Runner = ImportSprite(folder + "/Art/Runner.png");
                level.Jammer = ImportSprite(folder + "/Art/Jammer.png");
                level.Brute = ImportSprite(folder + "/Art/Brute.png");
                level.Supplies = new[]
                {
                    new SupplyRules { Kind = Supply.Ammo, Amount = 6, Growth = 1 },
                    new SupplyRules { Kind = Supply.Medkit, Amount = 4 },
                    new SupplyRules { Kind = Supply.Shield, Amount = 5 },
                    new SupplyRules { Kind = Supply.Grenade, Amount = 5 }
                };
                level.Waves = new[]
                {
                    new SurvivorWave { Title = "Первые заражённые", StartsAt = 2.6f, Enemies = new[]
                        { Zombie(ZombieKind.Walker, 4, 1, .105f), Zombie(ZombieKind.Walker, 4, 1, .10f) } },
                    new SurvivorWave { Title = "Мутант-помеха", StartsAt = 10f, Enemies = new[]
                        { Zombie(ZombieKind.Jammer, 8, 1, .083f, 4.2f), Zombie(ZombieKind.Runner, 4, 1, .19f),
                          Zombie(ZombieKind.Walker, 4, 1, .105f) } },
                    new SurvivorWave { Title = "Прорыв ограждения", StartsAt = 21f, Enemies = new[]
                        { Zombie(ZombieKind.Brute, 12, 2, .095f), Zombie(ZombieKind.Runner, 4, 1, .17f),
                          Zombie(ZombieKind.Walker, 5, 1, .115f), Zombie(ZombieKind.Jammer, 8, 1, .085f, 4.8f) } }
                };
            });

            if (!game.Available)
            {
                game.Available = true;
                game.TutorialLevel = arena;
                game.Levels = new LevelDefinition[] { arena };
                game.Description = "Собирайте припасы змейкой, чтобы выживший мог отбиться от зомби. Продержитесь до эвакуации.";
                game.Tutorial = "Нажмите вправо, чтобы взять первый ящик. Герой стреляет автоматически. Фиолетовые клетки временно закрыты.";
                game.VitalityUpgradeName = "Здоровье выжившего";
                game.PowerUpgradeName = "Урон пистолета";
                var cover = ImportSprite(folder + "/Art/YardCover.png");
                if (cover != null) game.Preview = cover;
                var icon = ImportSprite(folder + "/Art/SurvivorIcon.png");
                if (icon != null) game.Icon = icon;
                EditorUtility.SetDirty(game);
            }

            if (!arena.TeachesBasics)
            {
                arena.TeachesBasics = true;
                EditorUtility.SetDirty(arena);
            }
            foreach (var stage in SetupSurvivorCampaign(folder, arena))
            {
                if (game.Levels.Any(level => level != null && level.Id == stage.Id)) continue;
                game.Levels = game.Levels.Append(stage).ToArray();
                EditorUtility.SetDirty(game);
            }

            if (!File.Exists(scenePath))
            {
                Scene<SnakeSurvivorScreen>(scenePath);
                return;
            }

            var scene = SceneManager.GetSceneByPath(scenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            foreach (var root in scene.GetRootGameObjects())
            {
                var placeholder = root.GetComponent<DevelopmentScreen>();
                if (placeholder == null) continue;
                UnityEngine.Object.DestroyImmediate(placeholder);
                root.name = "SnakeSurvivorScreen";
                root.AddComponent<SnakeSurvivorScreen>();
                EditorSceneManager.SaveScene(scene);
                break;
            }
            if (opened) EditorSceneManager.CloseScene(scene, true);

            static ZombieRules Zombie(ZombieKind kind, int health, int damage, float speed, float jam = 0) => new()
            {
                Kind = kind, Health = health, Damage = damage, Speed = speed, JamInterval = jam
            };
        }

        private static SurvivorLevel[] SetupSurvivorCampaign(string folder, SurvivorLevel yard)
        {
            return new[]
            {
                Stage("Parking", "parking", "Парковка", "На узком поле поворачивайте раньше. Бегуны быстро добираются до героя.", 50, level =>
                {
                    level.Columns = 10;
                    level.Rows = 13;
                    level.StepSeconds = .29f;
                    level.DurationSeconds = 36;
                    level.Waves = new[]
                    {
                        Wave(2, "Бегуны с пандуса", Zombie(ZombieKind.Runner, 4, .19f), Zombie(ZombieKind.Walker, 4, .11f)),
                        Wave(11, "Заражённые у въезда", Zombie(ZombieKind.Jammer, 7, .09f, jam: 4.1f),
                            Zombie(ZombieKind.Runner, 4, .20f), Zombie(ZombieKind.Runner, 4, .18f)),
                        Wave(23, "Последний пандус", Zombie(ZombieKind.Brute, 10, .09f, damage: 2),
                            Zombie(ZombieKind.Runner, 6, .18f), Zombie(ZombieKind.Walker, 5, .12f))
                    };
                    Trial(level, SurvivorTrial.Pickups, 7, "Собрать семь припасов", "Сигнальный янтарь", new Color(1, .74f, .39f));
                }),
                Stage("Warehouse", "warehouse", "Промышленный склад", "Обходите серые ящики. Дробовик задевает до двух целей рядом.", 65, level =>
                {
                    level.StepSeconds = .32f;
                    level.DurationSeconds = 40;
                    level.Weapon = "Дробовик";
                    level.ShotDamage = 3;
                    level.ShotTargets = 2;
                    level.ShotRange = .46f;
                    level.ShotSeconds = .52f;
                    level.Crates = new[]
                    {
                        new Vector2Int(5, 5), new Vector2Int(5, 6), new Vector2Int(5, 10),
                        new Vector2Int(8, 7), new Vector2Int(8, 8), new Vector2Int(8, 9)
                    };
                    level.Waves = new[]
                    {
                        Wave(2.8f, "Между стеллажами", Zombie(ZombieKind.Walker, 6, .12f), Zombie(ZombieKind.Walker, 6, .105f)),
                        Wave(13, "Разбитый склад", Zombie(ZombieKind.Jammer, 8, .085f, jam: 4.8f),
                            Zombie(ZombieKind.Runner, 5, .175f), Zombie(ZombieKind.Brute, 10, .10f, damage: 2)),
                        Wave(26, "Погрузочная рампа", Zombie(ZombieKind.Brute, 13, .095f, damage: 2),
                            Zombie(ZombieKind.Walker, 6, .13f), Zombie(ZombieKind.Runner, 6, .18f))
                    };
                    Trial(level, SurvivorTrial.LowCrashes, 2, "Допустить не более двух столкновений", "Складская сталь", new Color(.47f, .84f, 1));
                }),
                Stage("MilitaryBase", "military-base", "Военная база", "Плевуны атакуют издалека. Щит защищает от их попаданий.", 85, level =>
                {
                    level.Rows = 15;
                    level.StepSeconds = .30f;
                    level.DurationSeconds = 43;
                    level.Weapon = "Автомат";
                    level.ShotSeconds = .29f;
                    level.ShotRange = .74f;
                    level.OpeningAmmo = 8;
                    level.Waves = new[]
                    {
                        Wave(2.5f, "Прорыв на КПП", Zombie(ZombieKind.Spitter, 6, .10f, reach: .25f),
                            Zombie(ZombieKind.Runner, 5, .18f)),
                        Wave(12, "Плевуны у бункера", Zombie(ZombieKind.Spitter, 7, .10f, reach: .28f),
                            Zombie(ZombieKind.Jammer, 7, .09f, jam: 4.5f), Zombie(ZombieKind.Walker, 6, .12f)),
                        Wave(25, "Выход из ангара", Zombie(ZombieKind.Brute, 13, .095f, damage: 2),
                            Zombie(ZombieKind.Runner, 5, .20f), Zombie(ZombieKind.Spitter, 8, .095f, reach: .28f)),
                        Wave(34, "Коридор эвакуации", Zombie(ZombieKind.Runner, 6, .18f), Zombie(ZombieKind.Spitter, 7, .10f, reach: .25f))
                    };
                    Trial(level, SurvivorTrial.ShieldPickups, 2, "Собрать два щита", "Полевой камуфляж", new Color(.68f, .95f, .51f));
                }),
                Stage("Quarantine", "quarantine", "Карантинная зона", "Продержитесь 44 секунды и уничтожьте Мутанта-носителя.", 110, level =>
                {
                    level.Rows = 14;
                    level.StepSeconds = .30f;
                    level.DurationSeconds = 44;
                    level.RequiresBoss = true;
                    level.Weapon = "Карабин";
                    level.OpeningAmmo = 10;
                    level.ShotDamage = 3;
                    level.ShotSeconds = .32f;
                    level.ShotRange = .74f;
                    level.BlockSeconds = 7;
                    level.Crates = new[] { new Vector2Int(6, 4), new Vector2Int(7, 4), new Vector2Int(7, 9) };
                    level.Boss = ImportSprite(folder + "/Art/CarrierBoss.png");
                    level.Waves = new[]
                    {
                        Wave(3, "Контрольный шлюз", Zombie(ZombieKind.Runner, 6, .19f),
                            Zombie(ZombieKind.Walker, 6, .12f), Zombie(ZombieKind.Spitter, 6, .10f, reach: .24f)),
                        Wave(14, "Разгерметизация", Zombie(ZombieKind.Jammer, 9, .09f, jam: 4.2f),
                            Zombie(ZombieKind.Brute, 13, .10f, damage: 2), Zombie(ZombieKind.Runner, 6, .19f)),
                        Wave(29, "Мутант-носитель", Zombie(ZombieKind.Boss, 39, .087f, damage: 2, jam: 4.6f),
                            Zombie(ZombieKind.Spitter, 7, .10f, reach: .24f), Zombie(ZombieKind.Walker, 6, .11f))
                    };
                    Trial(level, SurvivorTrial.JammedPickups, 2, "Собрать два припаса при действующей блокировке", "Карантинный сигнал", new Color(.87f, .58f, 1));
                })
            };

            SurvivorLevel Stage(string file, string id, string title, string description, int reward, Action<SurvivorLevel> setup) =>
                Asset<SurvivorLevel>(folder + "/Configs/" + file + ".asset", level =>
                {
                    level.Id = id;
                    level.Title = title;
                    level.Description = description;
                    level.Reward = reward;
                    level.Health = 17;
                    level.OpeningAmmo = 5;
                    level.Backdrop = ImportSprite(folder + "/Art/" + file + ".png");
                    level.Survivor = yard.Survivor;
                    level.Walker = yard.Walker;
                    level.Runner = yard.Runner;
                    level.Jammer = yard.Jammer;
                    level.Brute = yard.Brute;
                    level.Supplies = new[]
                    {
                        new SupplyRules { Kind = Supply.Ammo, Amount = 7, Growth = 1 },
                        new SupplyRules { Kind = Supply.Medkit, Amount = 5 },
                        new SupplyRules { Kind = Supply.Shield, Amount = 5 },
                        new SupplyRules { Kind = Supply.Grenade, Amount = 6 }
                    };
                    setup(level);
                });

            static SurvivorWave Wave(float at, string title, params ZombieRules[] enemies) =>
                new() { StartsAt = at, Title = title, Enemies = enemies };

            static ZombieRules Zombie(ZombieKind kind, int health, float speed, int damage = 1, float jam = 0, float reach = .07f) =>
                new() { Kind = kind, Health = health, Speed = speed, Damage = damage, JamInterval = jam, Reach = reach };

            static void Trial(SurvivorLevel level, SurvivorTrial rule, int target, string goal, string reward, Color tint)
            {
                level.Trial = rule;
                level.TrialTarget = target;
                level.TrialGoal = goal;
                level.TrialReward = reward;
                level.TrialTint = tint;
            }
        }

        private static SoulLevel SetupFirstLevel()
        {
            var skeleton = ImportSprite(Soul + "/Art/Skeleton.png");
            var hunter = ImportSprite(Soul + "/Art/Hunter.png");
            var paladin = ImportSprite(Soul + "/Art/Paladin.png");
            var undeadPrefab = Prefab(Soul + "/Prefabs/Skeleton.prefab", skeleton);
            var enemyPrefab = Prefab(Soul + "/Prefabs/Hunter.prefab", hunter);
            var bossPrefab = Prefab(Soul + "/Prefabs/Paladin.prefab", paladin);
            return Asset<SoulLevel>(Soul + "/Configs/OldGraveyard.asset", level =>
            {
                level.Id = "old-graveyard";
                level.Title = "Старое кладбище";
                level.Description = "Отбейте три волны и победите паладина.";
                level.Reward = 30;
                level.TeachFirstSummon = true;
                level.Summons = new[]
                {
                    Unit(4, 2, "Скелет", 12, 3, .9f),
                    Unit(8, 4, "Скелет-мечник", 21, 5, .8f),
                    Unit(16, 8, "Скелет-лучник", 24, 6, 1f, .27f),
                    Unit(32, 15, "Бронированный скелет", 41, 8, .85f, armor: 2),
                    Unit(64, 27, "Некроголем", 65, 12, 1f, armor: 3, splash: true),
                    Unit(128, 52, "Лич", 80, 17, .9f, .29f, splash: true),
                    Unit(256, 99, "Рыцарь смерти", 130, 26, .8f, armor: 4),
                    Unit(512, 190, "Костяной дракон", 172, 34, .9f, .22f, splash: true),
                    Unit(1024, 360, "Архилич", 224, 45, .75f, .34f, splash: true),
                    Unit(2048, 710, "Владыка мёртвых", 330, 72, .7f, .3f, 5, true)
                };
                level.Waves = new[]
                {
                    new EnemyWave { Title = "Дозор", Enemies = new[] { Enemy("Крестьянин", 7, 2, .085f) } },
                    new EnemyWave { Title = "Охотники", Enemies = new[] { Enemy("Мечник", 13, 3, .095f),
                        Enemy("Охотник на нежить", 10, 2, .075f, .18f) } },
                    new EnemyWave { Title = "Паладин", Enemies = new[] { Enemy("Паладин", 36, 4, .055f, .075f, 2.8f, 1),
                        Enemy("Мечник", 12, 3, .09f) } }
                };
            });

            SummonDefinition Unit(int tile, int cost, string title, int health, int damage, float interval,
                float range = .075f, int armor = 0, bool splash = false) => new()
            {
                Tile = tile, Cost = cost, Fighter = new FighterStats
                {
                    Title = title, Health = health, Damage = damage, Interval = interval, Range = range, Armor = armor,
                    Speed = .13f, Splash = splash, Sprite = skeleton, VisualPrefab = undeadPrefab
                }
            };
            FighterStats Enemy(string title, int health, int damage, float speed, float range = .065f,
                float curse = 0, int armor = 0) => new()
            {
                Title = title, Health = health, Damage = damage, Speed = speed, Range = range, Interval = 1.05f,
                EnergyOnDeath = 2 + health / 8, CurseInterval = curse, Armor = armor,
                Sprite = curse > 0 ? paladin : hunter, VisualPrefab = curse > 0 ? bossPrefab : enemyPrefab
            };
        }

        private static SoulLevel SetupVillage(SoulLevel graveyard)
        {
            var backdrop = ImportSprite(Soul + "/Art/AbandonedVillage.png");
            return Asset<SoulLevel>(Soul + "/Configs/AbandonedVillage.asset", level =>
            {
                level.Id = "abandoned-village";
                level.Title = "Заброшенная деревня";
                level.Description = "Начните с двух плиток 4. Выберите быструю защиту или более стойкого мечника.";
                level.Reward = 45;
                level.StartingEnergy = 4;
                level.OpeningSeconds = 2.5f;
                level.WaveBreak = 3.5f;
                level.CurseSeconds = 7;
                level.Backdrop = backdrop;
                level.OpeningTiles = new int[] { 0, 4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
                level.Summons = graveyard.Summons;
                level.Waves = new[]
                {
                    new EnemyWave { Title = "Деревенский дозор", Enemies = new[]
                        { CampaignEnemy(graveyard, "Мечник дозора", 13, 3, .11f), CampaignEnemy(graveyard, "Дозорный", 9, 2, .09f) } },
                    new EnemyWave { Title = "Засада лучников", Enemies = new[]
                        { CampaignEnemy(graveyard, "Дозорный", 11, 3, .11f), CampaignEnemy(graveyard, "Лучник", 15, 3, .07f, .22f) } },
                    new EnemyWave { Title = "Проклятие капеллана", Enemies = new[]
                        { CampaignEnemy(graveyard, "Капеллан", 43, 4, .065f, .16f, 3.2f, 1), CampaignEnemy(graveyard, "Страж", 19, 4, .11f) } }
                };
            });

        }

        private static SoulLevel SetupForest(SoulLevel graveyard)
        {
            var backdrop = ImportSprite(Soul + "/Art/CursedForest.png");
            return Asset<SoulLevel>(Soul + "/Configs/CursedForest.asset", level =>
            {
                level.Id = "cursed-forest";
                level.Title = "Проклятый лес";
                level.Description = "Начните с проклятой клетки. Призывайте бойцов, чтобы сохранять место для слияний.";
                level.Reward = 60;
                level.StartingEnergy = 5;
                level.OpeningSeconds = 3;
                level.WaveBreak = 3;
                level.CurseSeconds = 8;
                level.OpeningCurseCell = 1;
                level.OpeningCurseSeconds = 7;
                level.Backdrop = backdrop;
                level.OpeningTiles = new int[] { 4, 0, 2, 2, 0, 4, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0 };
                level.Summons = graveyard.Summons;
                level.Waves = new[]
                {
                    new EnemyWave { Title = "Метки на тропе", Enemies = new[]
                        { CampaignEnemy(graveyard, "Лесной охотник", 16, 3, .12f),
                          CampaignEnemy(graveyard, "Проклинатель", 15, 2, .072f, .20f, 3.5f) } },
                    new EnemyWave { Title = "Засада в чаще", Enemies = new[]
                        { CampaignEnemy(graveyard, "Лесной охотник", 16, 3, .12f),
                          CampaignEnemy(graveyard, "Лесной лучник", 16, 3, .08f, .23f),
                          CampaignEnemy(graveyard, "Проклинатель", 16, 2, .083f, .17f, 3.4f) } },
                    new EnemyWave { Title = "Хозяин чащи", Enemies = new[]
                        { CampaignEnemy(graveyard, "Хозяин чащи", 55, 4, .065f, .17f, 2.7f, 1),
                          CampaignEnemy(graveyard, "Часовой чащи", 22, 4, .10f) } }
                };
            });
        }

        private static SoulLevel SetupMonastery(SoulLevel graveyard)
        {
            var backdrop = ImportSprite(Soul + "/Art/MonasteryRuins.png");
            return Asset<SoulLevel>(Soul + "/Configs/MonasteryRuins.asset", level =>
            {
                level.Id = "monastery-ruins";
                level.Title = "Руины монастыря";
                level.Description = "Жрецы повышают цену призыва, пока живы. Подготовьте отряд между волнами.";
                level.Reward = 75;
                level.StartingEnergy = 6;
                level.OpeningSeconds = 3.5f;
                level.WaveBreak = 4;
                level.CurseSeconds = 6;
                level.Backdrop = backdrop;
                level.OpeningTiles = new int[] { 0, 4, 0, 0, 2, 2, 0, 0, 0, 0, 8, 0, 0, 0, 0, 0 };
                level.Summons = graveyard.Summons;
                level.Waves = new[]
                {
                    new EnemyWave { Title = "Первый обет", Enemies = new[]
                        { CampaignEnemy(graveyard, "Монастырский страж", 20, 3, .105f),
                          CampaignEnemy(graveyard, "Послушник", 15, 2, .08f, .18f, surcharge: 1) } },
                    new EnemyWave { Title = "Хранители алтаря", Enemies = new[]
                        { CampaignEnemy(graveyard, "Монастырский страж", 22, 4, .10f, armor: 1),
                          CampaignEnemy(graveyard, "Жрец обета", 25, 3, .073f, .20f, surcharge: 2) } },
                    new EnemyWave { Title = "Последняя служба", Enemies = new[]
                        { CampaignEnemy(graveyard, "Багровый настоятель", 63, 4, .065f, .19f, 4, 1, 2),
                          CampaignEnemy(graveyard, "Хранитель врат", 22, 4, .095f, armor: 1) } }
                };
            });
        }

        private static SoulLevel SetupFortress(SoulLevel graveyard)
        {
            var backdrop = ImportSprite(Soul + "/Art/Refresh/PaladinFortress.png");
            return Asset<SoulLevel>(Soul + "/Configs/PaladinFortress.asset", level =>
            {
                level.Id = "paladin-fortress";
                level.Title = "Крепость паладина";
                level.Description = "Переживите четыре волны. На половине здоровья паладин ускоряет атаки и проклятия.";
                level.Reward = 100;
                level.StartingEnergy = 8;
                level.OpeningSeconds = 4;
                level.WaveBreak = 4;
                level.CurseSeconds = 7;
                level.Backdrop = backdrop;
                level.OpeningTiles = new int[] { 0, 4, 4, 0, 2, 0, 0, 2, 0, 8, 0, 0, 0, 0, 0, 0 };
                level.Summons = graveyard.Summons;
                var boss = CampaignEnemy(graveyard, "Паладин крепости", 104, 5, .067f, .15f, 3.2f, 1, 2);
                boss.EnrageThreshold = .5f;
                boss.EnrageDamageBonus = 2;
                level.Waves = new[]
                {
                    new EnemyWave { Title = "Дозор у ворот", Enemies = new[]
                        { CampaignEnemy(graveyard, "Крепостной страж", 22, 4, .105f, armor: 1),
                          CampaignEnemy(graveyard, "Арбалетчик", 17, 3, .08f, .22f) } },
                    new EnemyWave { Title = "Обет гарнизона", Enemies = new[]
                        { CampaignEnemy(graveyard, "Жрец гарнизона", 24, 3, .076f, .20f, surcharge: 2),
                          CampaignEnemy(graveyard, "Тяжёлый страж", 26, 4, .096f, armor: 1) } },
                    new EnemyWave { Title = "Проклятые врата", Enemies = new[]
                        { CampaignEnemy(graveyard, "Проклинатель врат", 26, 3, .080f, .17f, 3.1f),
                          CampaignEnemy(graveyard, "Арбалетчик", 20, 4, .08f, .22f),
                          CampaignEnemy(graveyard, "Крепостной страж", 20, 4, .10f, armor: 1) } },
                    new EnemyWave { Title = "Тронный зал", Enemies = new[]
                        { boss, CampaignEnemy(graveyard, "Королевский страж", 26, 4, .10f, armor: 1) } }
                };
            });
        }

        public static void FinishSoulMerge()
        {
            SetupPrototype();
            const string art = Soul + "/Art/Refresh/";
            var definition = AssetDatabase.LoadAssetAtPath<MinigameDefinition>(DefinitionPath("SoulMerge"));
            var cover = ImportSprite(art + "SoulCover.png");
            if (cover != null)
            {
                definition.Preview = cover;
                EditorUtility.SetDirty(definition);
            }
            var icon = ImportSprite(art + "SoulIcon.png");
            if (icon != null)
            {
                definition.Icon = icon;
                EditorUtility.SetDirty(definition);
            }

            string[] locations = { "Graveyard", "Village", "Forest", "Monastery", "PaladinFortress" };
            for (int i = 0; i < locations.Length; i++)
            {
                var level = (SoulLevel)definition.Levels[i];
                var sprite = ImportSprite(art + locations[i] + ".png");
                if (sprite == null) continue;
                level.Backdrop = sprite;
                EditorUtility.SetDirty(level);
            }

            var mage = ImportSprite(art + "Necromancer.png");
            var scene = EditorSceneManager.OpenScene(ScenePath("SoulMerge"));
            var screen = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SoulMergeScreen>(true)).Single();
            if (mage != null) Reference(screen, "_Mage", mage);
            foreach (string fighter in new[] { "Skeleton", "Hunter", "Paladin" })
            {
                var sprite = ImportSprite(art + fighter + ".png");
                if (sprite == null) continue;
                string path = Soul + "/Prefabs/" + fighter + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    root.GetComponent<SpriteRenderer>().sprite = sprite;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Genre Mashup/Apply Soul Merge Roster", priority = 18)]
        public static void ApplySoulRoster()
        {
            var game = AssetDatabase.LoadAssetAtPath<MinigameDefinition>(DefinitionPath("SoulMerge"));
            if (game == null) throw new InvalidOperationException("Каталог Soul Merge отсутствует.");
            string[] names =
            {
                "Swordsman", "Archer", "ArmoredSkeleton", "Necrogolem", "Lich",
                "DeathKnight", "BoneDragon", "Archlich", "LordOfTheDead"
            };
            var roster = names.Select(name => ImportSprite(Soul + "/Art/Summons/" + name + ".png")).ToArray();
            if (roster.Any(sprite => sprite == null)) throw new InvalidOperationException("В наборе нежити отсутствуют спрайты.");
            var skeleton = ImportSprite(Soul + "/Art/Refresh/Skeleton.png");
            int[] tiles = { 8, 16, 32, 64, 128, 256, 512, 1024, 2048 };
            foreach (var level in game.Levels.OfType<SoulLevel>())
            {
                foreach (var summon in level.Summons)
                {
                    if (summon.Tile == 4 && skeleton != null)
                    {
                        summon.Fighter.Sprite = skeleton;
                        continue;
                    }
                    int index = Array.IndexOf(tiles, summon.Tile);
                    if (index < 0) continue;
                    summon.Fighter.Sprite = roster[index];
                    summon.Fighter.VisualPrefab = null;
                }
                EditorUtility.SetDirty(level);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Genre Mashup/Apply Soul Merge Trials", priority = 19)]
        public static void ApplySoulRolesAndTrials()
        {
            var game = AssetDatabase.LoadAssetAtPath<MinigameDefinition>(DefinitionPath("SoulMerge"));
            if (game == null) throw new InvalidOperationException("Каталог Soul Merge отсутствует.");
            foreach (var level in game.Levels.OfType<SoulLevel>())
            {
                foreach (var summon in level.Summons)
                {
                    switch (summon.Tile)
                    {
                        case 8: summon.Fighter.Role = FighterRole.Duelist; break;
                        case 16: summon.Fighter.Role = FighterRole.Archer; break;
                        case 32: summon.Fighter.Role = FighterRole.Guardian; break;
                    }
                }

                var trial = level.Id switch
                {
                    "old-graveyard" => (SoulTrialRule.SummonDuelist, 1, "Призвать мечника из плитки 8", "Лунный клинок",
                        new Color(.48f, .77f, 1f)),
                    "abandoned-village" => (SoulTrialRule.SurvivingArcher, 1, "Победить с выжившим лучником, который хотя бы раз выстрелил", "Янтарный дозор",
                        new Color(1f, .66f, .27f)),
                    "cursed-forest" => (SoulTrialRule.SummonUnderCurse, 2, "Сделать два призыва, пока на поле есть проклятая клетка", "Лесное пламя",
                        new Color(.38f, 1f, .61f)),
                    "monastery-ruins" => (SoulTrialRule.SummonUnderVow, 1, "Призвать бойца по повышенной цене под обетом", "Пепел обета",
                        new Color(.91f, .56f, .99f)),
                    "paladin-fortress" => (SoulTrialRule.GuardInterceptions, 3, "Перехватить три удара бронированным скелетом", "Багровая стража",
                        new Color(1f, .42f, .49f)),
                    _ => (SoulTrialRule.None, 0, "", "", Color.white)
                };
                if (trial.Item1 != SoulTrialRule.None)
                {
                    (level.TrialRule, level.TrialTarget, level.TrialGoal, level.TrialReward, level.TrialTint) = trial;
                }
                EditorUtility.SetDirty(level);
            }
            AssetDatabase.SaveAssets();
        }

        private static FighterStats CampaignEnemy(SoulLevel graveyard, string title, int health, int damage,
            float speed, float range = .065f, float curse = 0, int armor = 0, int surcharge = 0)
        {
            var skin = curse > 0 || surcharge > 0 ? graveyard.Waves[^1].Enemies[0] : graveyard.Waves[0].Enemies[0];
            return new FighterStats
            {
                Title = title, Health = health, Damage = damage, Speed = speed, Range = range, Interval = 1.05f,
                EnergyOnDeath = 2 + health / 8, CurseInterval = curse, Armor = armor, SummonSurcharge = surcharge,
                Sprite = skin.Sprite, VisualPrefab = skin.VisualPrefab
            };
        }

        private static void SetupActions()
        {
            string path = Root + "/Core/Bootstrap/Resources/PrototypeActions.inputactions";
            if (File.Exists(path)) return;
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var ui = asset.AddActionMap("Общий интерфейс");
            ui.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            var soul = asset.AddActionMap("Soul Merge");
            soul.AddAction("Left", InputActionType.Button, "<Keyboard>/leftArrow").AddBinding("<Keyboard>/a");
            soul.AddAction("Right", InputActionType.Button, "<Keyboard>/rightArrow").AddBinding("<Keyboard>/d");
            soul.AddAction("Up", InputActionType.Button, "<Keyboard>/upArrow").AddBinding("<Keyboard>/w");
            soul.AddAction("Down", InputActionType.Button, "<Keyboard>/downArrow").AddBinding("<Keyboard>/s");
            soul.AddAction("Summon", InputActionType.Button, "<Keyboard>/space");
            foreach (string scene in SceneNames.Skip(1)) asset.AddActionMap(scene);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, asset.ToJson());
            UnityEngine.Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(path);
        }

        private static void ConfigureBuildScenes(MinigameCatalog catalog)
        {
            var prototype = new[] { Root + "/Scenes/Bootstrap.unity", Root + "/Scenes/MainMenu.unity" }
                .Concat((catalog.Games ?? Array.Empty<MinigameDefinition>()).Where(game => game != null)
                    .Select(game => AssetDatabase.GetAllAssetPaths().FirstOrDefault(path =>
                        path.EndsWith("/" + game.Scene + ".unity", StringComparison.Ordinal))))
                .Where(path => !string.IsNullOrEmpty(path)).Distinct().ToArray();
            var existing = EditorBuildSettings.scenes;
            EditorBuildSettings.scenes = prototype.Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(existing.Where(scene => !prototype.Contains(scene.path) && scene.path != "Assets/Scenes/SampleScene.unity"))
                .ToArray();
        }

        [MenuItem("Genre Mashup/Validate Project", priority = 30)]
        public static void ValidateProject()
        {
            var errors = new List<string>();
            var catalog = AssetDatabase.LoadAssetAtPath<MinigameCatalog>(CatalogPath);
            if (catalog == null || catalog.Games == null || catalog.Games.Length == 0) errors.Add("Пустой каталог.");
            else
            {
                var ids = new HashSet<string>();
                var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();
                if (enabled.Length == 0 || Path.GetFileNameWithoutExtension(enabled[0].path) != "Bootstrap")
                    errors.Add("Первой сценой сборки должна быть Bootstrap.");
                foreach (var game in catalog.Games)
                {
                    if (game == null) { errors.Add("Пустая ссылка в каталоге."); continue; }
                    if (string.IsNullOrWhiteSpace(game.Id) || !ids.Add(game.Id)) errors.Add($"Некорректный ID игры: {game.Id}");
                    if (game.Layout == null || game.Preview == null || game.Icon == null) errors.Add($"Отсутствуют ресурсы: {game.Title}");
                    if (!enabled.Any(scene => Path.GetFileNameWithoutExtension(scene.path) == game.Scene &&
                        AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path) != null)) errors.Add($"Сцена отсутствует в сборке: {game.Scene}");
                    if (game.Available && (game.Levels == null || game.Levels.Length == 0))
                        errors.Add($"Нет уровней: {game.Title}");
                    var levels = new HashSet<string>();
                    foreach (var level in game.Levels ?? Array.Empty<LevelDefinition>())
                    {
                        if (level == null || string.IsNullOrWhiteSpace(level.Id) || !levels.Add(level.Id) || level.Reward < 0)
                            errors.Add($"Некорректный уровень: {game.Title}");
                        if (level is SoulLevel soul && (soul.Waves == null || soul.Waves.Length == 0 ||
                            soul.Waves.Any(wave => wave?.Enemies == null || wave.Enemies.Length == 0 ||
                                wave.Enemies.Any(enemy => enemy == null || enemy.Health <= 0)) ||
                            soul.Summons == null || soul.Summons.Length == 0 ||
                            soul.Summons.Any(unit => unit?.Fighter == null || unit.Tile < 4 || unit.Cost < 0) ||
                            soul.EnergyDivisor < 1)) errors.Add($"Некорректная конфигурация боя: {level.Title}");
                    }
                }
                ValidateRoot<Bootstrap>(Root + "/Scenes/Bootstrap.unity", errors);
                ValidateRoot<MainMenu>(Root + "/Scenes/MainMenu.unity", errors);
                ValidateRoot<SoulMergeScreen>(ScenePath("SoulMerge"), errors);
                if (catalog.Games.Any(game => game != null && game.Id == "snake-survivor" && game.Available))
                    ValidateRoot<SnakeSurvivorScreen>(ScenePath("SnakeSurvivor"), errors);
            }
            if (errors.Count == 0) Debug.Log("Genre Mashup: каталог, конфигурации и сцены проверены.");
            else
            {
                foreach (string error in errors) Debug.LogError(error);
                if (Application.isBatchMode) throw new InvalidOperationException("Ошибки в проекте Genre Mashup.");
            }
        }

        private static void ValidateRoot<T>(string path, List<string> errors) where T : MonoBehaviour
        {
            if (!File.Exists(path)) { errors.Add($"Сцена отсутствует: {path}"); return; }
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            if (!scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<T>(true) != null))
                errors.Add($"Компонент {typeof(T).Name} отсутствует: {path}");
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }

        private static string GamePath(string name) => Root + "/Minigames/" + name;
        private static string DefinitionPath(string name) => GamePath(name) + "/Configs/Definition.asset";
        private static string ScenePath(string name) => GamePath(name) + "/Scenes/" + name + ".unity";

        private static T Asset<T>(string path, Action<T> setup) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Scene<T>(string path, Action<T> setup = null) where T : MonoBehaviour
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(typeof(T).Name);
            var component = root.AddComponent<T>();
            setup?.Invoke(component);
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
        }

        private static Sprite ImportSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            if (AssetImporter.GetAtPath(path) is not TextureImporter texture) return null;
            texture.textureType = TextureImporterType.Sprite;
            texture.spriteImportMode = SpriteImportMode.Single;
            texture.filterMode = FilterMode.Point;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.mipmapEnabled = false;
            texture.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject Prefab(string path, Sprite sprite)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static void Reference(UnityEngine.Object owner, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(owner);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
