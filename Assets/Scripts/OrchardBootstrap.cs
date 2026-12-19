using UnityEngine;

namespace OrchardShift
{
    [DefaultExecutionOrder(-1000)]
    public sealed class OrchardBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (FindObjectOfType<FarmGame>() != null) return;
            var game = new GameObject("Orchard Shift Game Manager");
            game.AddComponent<FarmGame>().StartGame();
        }
    }
}
