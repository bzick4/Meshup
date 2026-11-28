# Разработка Genre Mashup

Исходный проект использует Unity 6000.3.9f1, URP 2D 17.3.0, Input System 1.18.0, UGUI 2.0.0 и Test Framework 1.6.0. До разработки были только сцена и настройки шаблона Unity, проектный набор действий и референсы. В каталоге проекта отсутствует репозиторий Git.

1. Создать Core, каталог, меню, настройки, сохранения и адаптивную компоновку.
2. Собрать первое кладбище Soul Merge и проверить оба направления связи.
3. Проверить правила, переходы, сохранения и компоновку. Зафиксировать ограничения.
4. После первого уровня расширить кампанию, затем последовательно реализовать остальные режимы.

## Состояние прототипа

Завершены анализ проекта, общая инфраструктура и все пять уровней Soul Merge. У десяти призывов отдельные силуэты и портреты. Арена сохраняет размер бойцов в толпе и показывает замахи, выстрелы и попадания. Главное меню читает четыре карточки из ScriptableObject. Настройки, статистика и прогресс сохраняются. Пауза останавливает 2048 и арену. В Старом кладбище есть три волны, паладин, два постоянных улучшения, коллекция призванной нежити и награды за победу. Заброшенная деревня открывается после кладбища, запускается с двух плиток 4 и проверяет выбор между ранним скелетом и накоплением 8. Проклятый лес открывается после деревни. Он начинается с заблокированной клетки и вводит проклинателей с первой волны. Руины монастыря открываются после леса и вводят надбавку к призыву, пока жив источник обета. Крепость паладина завершает кампанию четырьмя волнами и второй фазой босса. Для Soul Merge обновлены обложка, арены, бойцы, плитки и боевой интерфейс. Мечник совершает рывок, лучник держит дистанцию, бронированный скелет перехватывает удары. У каждого уровня есть испытание с отдельной палитрой отряда. Победа с выполненным испытанием дополнительно приносит 10% душ.

Кампания Snake Survivor включает Заброшенный двор, Парковку, Промышленный склад, Военную базу и Карантинную зону. В финале действует отдельное условие победы над Мутантом-носителем. Fool’s Blade и Block & Drive остаются на стадии заглушек. Платформенные сборки за пределами macOS, физическое сенсорное управление и запуск внутри Telegram Mini Apps остаются отдельными этапами. Интерфейс на русском, полноценные таблицы локализации пока не подключены. Собственные ассеты, фон арены и эффекты программных анимаций рассчитаны на замену при расширении.

## Проверки

- Unity 6000.3.9f1, EditMode: **63 из 63**. Покрыты правила 2048, слияние и призыв, проклятие и гибель, прохождение всех пяти уровней и смену фазы финального босса, оба первых призыва в Заброшенной деревне и наложение проклятий в первой волне леса, пауза, независимость сохранений, повреждённый JSON, улучшения и три варианта привязок. Определение ориентации проверено для девяти соотношений сторон из ТЗ.
- Unity 6000.3.9f1, PlayMode: **2 из 2**. Проверены Bootstrap, каталог, выбор уровня, пауза, перестановка панелей и изменение доли поля с сохранением состояния, рестарт и возврат в меню без дубликатов EventSystem. Симуляция полного боя в PlayMode также проверила экран победы, последовательное открытие всех уровней и экран завершения кампании. Отдельный прогон проверил запуск Snake Survivor, передачу патронов, препятствие от мутанта, паузу, выплату деталей и последовательное прохождение всех пяти арен.
- **Validate Project** выполнен в редакторе на отдельной копии проекта. Повторный Setup сохранил существующие сцены и конфигурации.
- Сборка StandaloneOSX завершилась успешно. Контрольный запуск без графики дошёл до инициализации приложения без исключений. При остановке Unity записала предупреждение об освобождении ComputeBuffer.
- С контрольного macOS-плеера сняты кадры каталога и боя Soul Merge, а также обучения, второй волны и финального босса Snake Survivor при 1280×720. Кадры проверены визуально. Полноценного прогона на Windows, Android, iOS, WebGL и в Telegram не было.

## Справочные материалы

При разработке использованы разделы Unity Skills `using-unity`, `craft-game-floors` (Playable Loop, Game Shell, Game Feel, Game Audio, Placeholder Assets, Visual Scorecard) и `unity-cli` (Run, test & build). В Unity Manual сверены [масштабирование UGUI](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/HOWTO-UIMultiResolution.html) и [аргументы редактора](https://docs.unity3d.com/6000.3/Documentation/Manual/EditorCommandLineArguments.html).

## Файлы

Изменены `ProjectSettings/EditorBuildSettings.asset` и `ProjectSettings/ProjectSettings.asset`. Созданы пять Markdown-документов в корне, добавлены Unity TMP Essentials в `Assets/TextMesh Pro` и сопутствующие файлы `.meta`. В списке ниже приведены новые исходники и игровые ресурсы проекта без автоматически созданных файлов `.meta`.

<details>
<summary>Файлы Assets/GenreMashup</summary>

```text
Assets/GenreMashup/Core/Audio/AudioService.cs
Assets/GenreMashup/Core/Audio/Resources/ArcadeTheme.wav
Assets/GenreMashup/Core/Audio/Resources/ButtonClick.wav
Assets/GenreMashup/Core/Audio/Resources/GenreMixer.mixer
Assets/GenreMashup/Core/Bootstrap/Bootstrap.cs
Assets/GenreMashup/Core/Bootstrap/Flow.cs
Assets/GenreMashup/Core/Bootstrap/Resources/PrototypeActions.inputactions
Assets/GenreMashup/Core/Catalog/LevelDefinition.cs
Assets/GenreMashup/Core/Catalog/MinigameCatalog.cs
Assets/GenreMashup/Core/Catalog/MinigameDefinition.cs
Assets/GenreMashup/Core/Catalog/Resources/MinigameCatalog.asset
Assets/GenreMashup/Core/GenreMashup.Core.asmdef
Assets/GenreMashup/Core/Layout/AdaptiveLayoutController.cs
Assets/GenreMashup/Core/Layout/LayoutConfiguration.cs
Assets/GenreMashup/Core/Save/SaveService.cs
Assets/GenreMashup/Core/UI/DevelopmentScreen.cs
Assets/GenreMashup/Core/UI/GameScreen.cs
Assets/GenreMashup/Core/UI/MainMenu.cs
Assets/GenreMashup/Core/UI/ScreenView.cs
Assets/GenreMashup/Core/UI/Ui.cs
Assets/GenreMashup/Editor/GenreMashup.Editor.asmdef
Assets/GenreMashup/Editor/MixerSetup.cs
Assets/GenreMashup/Editor/PrototypeSetup.cs
Assets/GenreMashup/Minigames/BlockAndDrive/Configs/Definition.asset
Assets/GenreMashup/Minigames/BlockAndDrive/Configs/Layout.asset
Assets/GenreMashup/Minigames/BlockAndDrive/Scenes/BlockAndDrive.unity
Assets/GenreMashup/Minigames/FoolsBlade/Configs/Definition.asset
Assets/GenreMashup/Minigames/FoolsBlade/Configs/Layout.asset
Assets/GenreMashup/Minigames/FoolsBlade/Scenes/FoolsBlade.unity
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/AbandonedYard.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Brute.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/CarrierBoss.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Jammer.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/MilitaryBase.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Parking.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Quarantine.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Runner.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Survivor.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/SurvivorIcon.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Walker.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/Warehouse.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Art/YardCover.png
Assets/GenreMashup/Minigames/SnakeSurvivor/Audio/Resources/Snake/Crash.wav
Assets/GenreMashup/Minigames/SnakeSurvivor/Audio/Resources/Snake/Jam.wav
Assets/GenreMashup/Minigames/SnakeSurvivor/Audio/Resources/Snake/Pickup.wav
Assets/GenreMashup/Minigames/SnakeSurvivor/Audio/Resources/Snake/Shot.wav
Assets/GenreMashup/Minigames/SnakeSurvivor/Configs/AbandonedYard.asset
Assets/GenreMashup/Minigames/SnakeSurvivor/Configs/Definition.asset
Assets/GenreMashup/Minigames/SnakeSurvivor/Configs/Layout.asset
Assets/GenreMashup/Minigames/SnakeSurvivor/Configs/MilitaryBase.asset
Assets/GenreMashup/Minigames/SnakeSurvivor/Configs/Parking.asset
Assets/GenreMashup/Minigames/SnakeSurvivor/Configs/Quarantine.asset
Assets/GenreMashup/Minigames/SnakeSurvivor/Configs/Warehouse.asset
Assets/GenreMashup/Minigames/SnakeSurvivor/GenreMashup.SnakeSurvivor.asmdef
Assets/GenreMashup/Minigames/SnakeSurvivor/Scenes/SnakeSurvivor.unity
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/Mechanics/SnakeBoard.cs
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/Presentation/SnakeBoardView.cs
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/Presentation/SnakeSurvivorScreen.cs
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/Presentation/SurvivorArenaView.cs
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/Presentation/SurvivorSwipe.cs
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/Session/SurvivorLevel.cs
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/Session/SurvivorSession.cs
Assets/GenreMashup/Minigames/SnakeSurvivor/Scripts/World/SurvivorArena.cs
Assets/GenreMashup/Minigames/SoulMerge/Art/AbandonedVillage.png
Assets/GenreMashup/Minigames/SoulMerge/Art/CursedForest.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Graveyard.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Hunter.png
Assets/GenreMashup/Minigames/SoulMerge/Art/MonasteryRuins.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Necromancer.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Paladin.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Forest.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Graveyard.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Hunter.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Monastery.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Necromancer.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Paladin.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/PaladinFortress.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Skeleton.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/SoulCover.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/SoulIcon.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Refresh/Village.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Skeleton.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/Archer.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/Archlich.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/ArmoredSkeleton.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/BoneDragon.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/DeathKnight.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/Lich.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/LordOfTheDead.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/Necrogolem.png
Assets/GenreMashup/Minigames/SoulMerge/Art/Summons/Swordsman.png
Assets/GenreMashup/Minigames/SoulMerge/Audio/Defeat.wav
Assets/GenreMashup/Minigames/SoulMerge/Audio/Hit.wav
Assets/GenreMashup/Minigames/SoulMerge/Audio/Merge.wav
Assets/GenreMashup/Minigames/SoulMerge/Audio/Music.wav
Assets/GenreMashup/Minigames/SoulMerge/Audio/Summon.wav
Assets/GenreMashup/Minigames/SoulMerge/Audio/Victory.wav
Assets/GenreMashup/Minigames/SoulMerge/Configs/AbandonedVillage.asset
Assets/GenreMashup/Minigames/SoulMerge/Configs/CursedForest.asset
Assets/GenreMashup/Minigames/SoulMerge/Configs/Definition.asset
Assets/GenreMashup/Minigames/SoulMerge/Configs/Layout.asset
Assets/GenreMashup/Minigames/SoulMerge/Configs/MonasteryRuins.asset
Assets/GenreMashup/Minigames/SoulMerge/Configs/OldGraveyard.asset
Assets/GenreMashup/Minigames/SoulMerge/Configs/PaladinFortress.asset
Assets/GenreMashup/Minigames/SoulMerge/GenreMashup.SoulMerge.asmdef
Assets/GenreMashup/Minigames/SoulMerge/Prefabs/Hunter.prefab
Assets/GenreMashup/Minigames/SoulMerge/Prefabs/Paladin.prefab
Assets/GenreMashup/Minigames/SoulMerge/Prefabs/Skeleton.prefab
Assets/GenreMashup/Minigames/SoulMerge/Scenes/SoulMerge.unity
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Bridge/SoulBridge.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Mechanics/Board.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Presentation/ArenaFormation.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Presentation/ArenaView.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Presentation/BoardGesture.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Presentation/BoardView.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Presentation/SoulMergeScreen.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Session/SoulLevel.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/Session/SoulSession.cs
Assets/GenreMashup/Minigames/SoulMerge/Scripts/World/Arena.cs
Assets/GenreMashup/Scenes/Bootstrap.unity
Assets/GenreMashup/Scenes/MainMenu.unity
Assets/GenreMashup/Shared/Art/BlockAndDrive.png
Assets/GenreMashup/Shared/Art/BlockAndDriveIcon.png
Assets/GenreMashup/Shared/Art/FoolsBlade.png
Assets/GenreMashup/Shared/Art/FoolsBladeIcon.png
Assets/GenreMashup/Shared/Art/SnakeSurvivor.png
Assets/GenreMashup/Shared/Art/SnakeSurvivorIcon.png
Assets/GenreMashup/Shared/Art/SoulMerge.png
Assets/GenreMashup/Shared/Art/SoulMergeIcon.png
Assets/GenreMashup/Shared/Resources/ArcadeFont.ttf
Assets/GenreMashup/Tests/EditMode/GenreMashup.EditModeTests.asmdef
Assets/GenreMashup/Tests/EditMode/PrototypeTests.cs
Assets/GenreMashup/Tests/EditMode/SnakeSurvivorTests.cs
Assets/GenreMashup/Tests/PlayMode/GenreMashup.PlayModeTests.asmdef
Assets/GenreMashup/Tests/PlayMode/NavigationTests.cs
```

</details>
