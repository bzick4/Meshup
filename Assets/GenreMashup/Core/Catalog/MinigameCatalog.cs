using UnityEngine;

namespace GenreMashup.Core
{
    [CreateAssetMenu(menuName = "Genre Mashup/Каталог")]
    public sealed class MinigameCatalog : ScriptableObject
    {
        public string Title = "GENRE MASHUP";
        public MinigameDefinition[] Games;
    }
}
