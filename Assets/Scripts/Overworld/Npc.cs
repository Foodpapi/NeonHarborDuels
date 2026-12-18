using NeonHarbor.Dialogue;
using UnityEngine;

namespace NeonHarbor.Overworld
{
    /// <summary>Talk-to NPC. The dialogue file decides whether it leads to a shop or a duel via action tags.</summary>
    public class Npc : MonoBehaviour, IInteractable
    {
        [SerializeField] TextAsset dialogueJson;
        [SerializeField] string startNode = "start";

        public void Interact(GridPlayerController who)
        {
            DialogueRunner.Instance.Begin(DialogueGraph.Parse(dialogueJson.text), startNode);
        }
    }

    /// <summary>Walks the player to another map. Maps are scenes; spawn is a named marker in the target.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class MapExit : MonoBehaviour
    {
        [SerializeField] string targetScene;
        [SerializeField] string spawnId = "default";
        public static string PendingSpawn;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.GetComponent<GridPlayerController>()) return;
            PendingSpawn = spawnId;
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
        }
    }
}
