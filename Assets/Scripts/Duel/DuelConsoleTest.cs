using System;
using System.IO;
using NeonHarbor.Duel;
using UnityEngine;

namespace NeonHarbor
{
    /// <summary>
    /// Smoke test: attach to an empty GameObject, set the paths, press Play. Starts a duel against WindBot and
    /// logs every message. The human side just ends its turn (idle command 7) and declines optional prompts,
    /// so you can watch the bot play. Replace with a real duel UI later.
    /// </summary>
    public class DuelConsoleTest : MonoBehaviour
    {
        [SerializeField] string scriptsFolder = Path.Combine(Application.streamingAssetsPath, "CardScripts");
        [SerializeField] string botName = "Harbor Bot";
        [SerializeField] string botDeck = "Blue-Eyes"; // any deck name that exists in WindBot's Decks folder
        [SerializeField] uint[] playerMain;           // card codes for the human deck
        [SerializeField] uint[] playerExtra;

        DuelSession _session;

        void Start()
        {
            var dir = Path.Combine(Application.streamingAssetsPath, "WindBot");
            var cards = new CdbCardSource(Path.Combine(dir, "cards.cdb"));
            var scripts = new FolderScriptSource(scriptsFolder, Path.Combine(scriptsFolder, "official"));

            _session = new DuelSession(cards, scripts, (playerMain, playerExtra));
            _session.Message += m => Debug.Log($"[core->you] id={m[0]} len={m.Length}");
            _session.Failed += e => Debug.LogError(e);
            _session.Finished += w => Debug.Log(w == 0 ? "You win" : w == 1 ? "Bot wins" : "Draw");
            _session.Prompt += OnPrompt;
            _session.Start(botName, botDeck);
        }

        void OnPrompt(byte[] msg)
        {
            const int SelectIdleCmd = 11;
            Debug.Log($"[prompt] id={msg[0]}");
            // Responses are little-endian int32s for most prompts; -1 cancels where the core allows it.
            _session.Respond(BitConverter.GetBytes(msg[0] == SelectIdleCmd ? 7 : -1));
        }

        void OnDestroy() => _session?.Dispose();
    }
}
