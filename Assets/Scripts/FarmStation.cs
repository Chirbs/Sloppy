using UnityEngine;

namespace OrchardShift
{
    public enum FarmStationKind { Intake, Thresher, Cleaner, Market }

    public sealed class FarmStation : MonoBehaviour
    {
        public FarmStationKind Kind { get; private set; }
        public string DisplayName { get; private set; }

        public void Configure(FarmStationKind kind, string displayName)
        {
            Kind = kind;
            DisplayName = displayName;
        }
    }

    /// <summary>Trigger volume where the combine auto-unloads its bunker.</summary>
    public sealed class UnloadZone : MonoBehaviour
    {
    }
}
