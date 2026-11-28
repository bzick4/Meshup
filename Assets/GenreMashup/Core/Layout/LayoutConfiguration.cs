using UnityEngine;

namespace GenreMashup.Core
{
    [CreateAssetMenu(menuName = "Genre Mashup/Компоновка")]
    public sealed class LayoutConfiguration : ScriptableObject
    {
        [Range(.4f, .6f)] public float Portrait = .5f;
        [Range(.4f, .6f)] public float Landscape = .45f;
    }
}
