using GenreMashup.Core;
using UnityEngine;

namespace GenreMashup.FoolsBlade
{
    public enum BladeEnemyStyle { Standard, Samurai, Ninja, Mage }

    [CreateAssetMenu(menuName = "Genre Mashup/Fool’s Blade/Поединок")]
    public sealed class BladeLevel : LevelDefinition
    {
        public string EnemyName = "Багряный рыцарь";
        [Tooltip("Папка спрайт-листов соперника внутри Resources/TournamentKnights.")]
        public string EnemyPack = "Crimson";
        [Min(1)] public int EnemyFrameHeight = 86;
        [Range(0, 1)] public float EnemyPivotX = .25f;
        public bool EnemyRanged;
        public BladeEnemyStyle EnemyStyle;
    }
}
