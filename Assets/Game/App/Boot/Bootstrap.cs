using Game.Core;
using Unity.Entities;
using UnityEngine;

namespace Game.App.Boot
{
    // Temporary explicit entry for legacy composition fixtures until WLD-011.
    internal static class Bootstrap
    {
        internal const string WorldName = "Default World";

        /// <summary>Step 0: domain reload is off, so statics are reset here.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { GameRoot.Instance = null; }

        internal static void Boot() => throw new System.NotSupportedException("Retired ship fixture");
    }
}
