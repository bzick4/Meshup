using UnityEngine;

namespace GenreMashup.Core
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] private MinigameCatalog _Catalog;
        private void Start() => Flow.Get(_Catalog).Menu(false);
    }
}
