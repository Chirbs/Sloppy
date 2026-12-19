using UnityEngine;

namespace OrchardShift
{
    [DefaultExecutionOrder(-1000)]
    public sealed class OrchardBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (FindAnyObjectByType<FarmGame>() != null) return;
            var game = new GameObject("Golden Field Game Manager");
            game.AddComponent<FarmGame>().StartGame();
        }
    }
}
