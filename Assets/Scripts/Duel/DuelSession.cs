using System;
using System.IO;
using UnityEngine;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// Glue: builds an OcgDuel, starts the loopback host, launches WindBot, and surfaces events to the duel UI.
    /// Card data comes from an ICardSource (e.g. a reader over a ProjectIgnis cards.cdb) and scripts from
    /// an IScriptSource (a folder of c&lt;code&gt;.lua files plus the core's constant.lua / utility.lua).
    /// </summary>
    public sealed class DuelSession : IDisposable
    {
        readonly OcgDuel _duel;
        readonly YgoProLoopbackHost _host;
        readonly WindBotLauncher _bot = new();

        public event Action<byte[]> Message { add => _host.HumanMessage += value; remove => _host.HumanMessage -= value; }
        public event Action<byte[]> Prompt { add => _host.HumanPrompt += value; remove => _host.HumanPrompt -= value; }
        public event Action<int> Finished { add => _host.DuelFinished += value; remove => _host.DuelFinished -= value; }
        public event Action<Exception> Failed { add => _host.Failed += value; remove => _host.Failed -= value; }

        public DuelSession(ICardSource cards, IScriptSource scripts, (uint[] main, uint[] extra) playerDeck, bool humanFirst = true)
        {
            _duel = new OcgDuel(cards, scripts);
            _host = new YgoProLoopbackHost(_duel, cards, () => playerDeck, humanFirst: humanFirst);
        }

        public void Start(string botName, string botDeck, string botDeckFile = null)
        {
            int port = _host.Listen();
            _host.RunAsync();
            var dir = LocalDuelPaths.WindBotDir;
            _bot.Start(dir, botName, botDeck, port, LocalDuelPaths.CardsCdb, botDeckFile);
        }

        public void Respond(byte[] response) => _host.SubmitHumanResponse(response);

        public void Dispose()
        {
            _host.Dispose();
            _bot.Dispose();
            _duel.Dispose();
        }
    }
}
