using UnityEngine;

namespace Nexo.Core
{
    /// <summary>
    /// Lightweight entry point for NEXO scenes. Attach to one scene object.
    /// Keep scene-specific systems in their own components.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NexoGameBootstrap : MonoBehaviour
    {
        [SerializeField] private bool targetThirtyFramesPerSecond = true;

        private void Awake()
        {
            Application.targetFrameRate = targetThirtyFramesPerSecond ? 30 : -1;
            Application.runInBackground = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
        }
    }
}
