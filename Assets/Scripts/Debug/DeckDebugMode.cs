using UnityEngine;

namespace NeonHarbor.DebugTools
{
    /// <summary>
    /// Lives only in Assets/Scenes/MainDebug.unity. Switches on <see cref="DeckDebugAccess"/> so the
    /// F8 deck editor can grant any card. The normal Main scene never contains this component.
    /// </summary>
    public sealed class DeckDebugMode : MonoBehaviour
    {
        private void OnEnable()
        {
            DeckDebugAccess.Enabled = true;
            Debug.Log("[NeonHarborDuels] DECK DEBUG MODE ON - the F8 deck editor can grant any card.");
        }

        // Clear the static flag on exit so it cannot leak into the next play session
        // when the editor is set up without domain reload.
        private void OnDisable()
        {
            DeckDebugAccess.Enabled = false;
        }
    }
}
