using UnityEngine;

namespace GenreMashup.Core
{
    [CreateAssetMenu(menuName = "Genre Mashup/Игра")]
    public sealed class MinigameDefinition : ScriptableObject
    {
        public string Id;
        public string Title;
        public string Subtitle;
        [TextArea] public string Description;
        [TextArea] public string Tutorial;
        public string Scene;
        public Sprite Icon;
        public Sprite Preview;
        public Color Accent = Color.white;
        public LayoutConfiguration Layout;
        public LevelDefinition[] Levels;
        public LevelDefinition TutorialLevel;
        public bool Available;
        public string Currency;
        public string VitalityUpgradeName = "Здоровье";
        public string PowerUpgradeName = "Урон";
    }
}
