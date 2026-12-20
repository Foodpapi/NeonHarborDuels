using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// A tiny single-room YGOPro-protocol host on 127.0.0.1. An unmodified WindBot joins it as player 1
    /// in the lobby. Core seats are assigned separately based on the opening choice.
    ///
    /// Wire format (both directions): [u16 LE length][u8 message id][payload], length counts the id byte.
    /// Ids and the lobby sequence follow WindBot's GameBehavior (StocMessage / CtosMessage enums).
    /// </summary>
    public sealed class YgoProLoopbackHost : IDisposable
    {
        // STOC
        const byte StocGameMsg = 0x01, StocJoinGame = 0x12, StocTypeChange = 0x13, StocDuelStart = 0x15,
                   StocDuelEnd = 0x16, StocHsPlayerEnter = 0x20;
        // CTOS
        const byte CtosResponse = 0x01, CtosUpdateDeck = 0x02, CtosPlayerInfo = 0x10, CtosJoinGame = 0x12;

        const uint ServerHandshake = 4043399681u; // must match WindBot's SERVER_HANDSHAKE
        const int MsgStart = 4, MsgWin = 5, MsgRetry = 1, MsgDraw = 90;

        static readonly HashSet<int> SelectMessages = new()
        {
            10, 11, 12, 13, 14, 15, 16, 18, 19, 20, 21, 22, 23, 24, 25, 26, 132, 140, 141, 142, 143
        };

        const uint ExtraTypes = 0x40 | 0x2000 | 0x800000 | 0x4000000; // fusion, synchro, xyz, link

        readonly OcgDuel _duel;
        readonly ICardSource _cards;
        readonly Func<(uint[] main, uint[] extra)> _humanDeck;
        readonly ulong _ruleFlags;
        TcpListener _listener;
        TcpClient _bot;
        NetworkStream _stream;
        Thread _thread, _reader;
        readonly byte _humanSeat, _botSeat;
        volatile bool _stop, _finished;

        readonly BlockingCollection<byte[]> _botResponses = new();
        readonly BlockingCollection<byte[]> _humanResponses = new();
        (uint[] main, uint[] extra) _botDeck;

        public int Port { get; private set; }

        /// <summary>Raised on the duel thread with each core message the human player's UI should render.</summary>
        public event Action<byte[]> HumanMessage;
        /// <summary>Raised when the core needs a response from the human. Reply with SubmitHumanResponse.</summary>
        public event Action<byte[]> HumanPrompt;
        public event Action<int> DuelFinished; // winning player (0 = human, 1 = bot, 2 = draw)
        public event Action<Exception> Failed;

        public YgoProLoopbackHost(OcgDuel duel, ICardSource cards, Func<(uint[] main, uint[] extra)> humanDeck, ulong ruleFlags = OcgDuel.DuelModeMr5, bool humanFirst = true)
        {
            _humanSeat = (byte)(humanFirst ? 0 : 1);
            _botSeat = (byte)(1-_humanSeat);
            _duel = duel; _cards = cards; _humanDeck = humanDeck; _ruleFlags = ruleFlags;
        }

        public int Listen()
        {
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            return Port;
        }

        /// <summary>Waits for WindBot, runs the lobby handshake, then drives the duel on a background thread.</summary>
        public void RunAsync()
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "YgoProLoopbackHost" };
            _thread.Start();
        }

        public void SubmitHumanResponse(byte[] response)
        {
            if (_stop || _humanResponses.IsAddingCompleted) return;
            try { _humanResponses.TryAdd(response); }
            catch (InvalidOperationException) when (_stop || _humanResponses.IsAddingCompleted) { }
        }

        void Run()
        {
            try
            {
                _bot = _listener.AcceptTcpClient();
                if (_stop) { _bot.Close(); return; }
                _bot.NoDelay = true;
                _stream = _bot.GetStream();
                Lobby();
                StartBotReader();
                _duel.Create(_ruleFlags);
                LoadDecks();
                SendToBot(StocDuelStart);
                _duel.Start();
                // The core itself never emits MSG_START - in YGOPro the server synthesizes it.
                // WindBot reads its seat, both LP values and the deck/extra counts from it.
                HumanMessage?.Invoke(BuildStart(_humanSeat));
                SendToBot(StocGameMsg, BuildStart(_botSeat));
                DuelLoop();
            }
            catch (Exception e) { if (!_stop) Failed?.Invoke(e); }
        }

        // ---- lobby -------------------------------------------------------------------------

        void Lobby()
        {
            bool joined = false, deckIn = false;
            while (!(joined && deckIn))
            {
                var (id, body) = ReadPacket();
                switch (id)
                {
                    case CtosPlayerInfo: break; // bot name (UTF-16, 20 chars); not needed
                    case CtosJoinGame:
                        joined = true;
                        SendToBot(StocJoinGame, BuildHostInfo());
                        SendToBot(StocHsPlayerEnter, Utf16Fixed("Human", 20), new byte[] { 0, 0 });
                        SendToBot(StocHsPlayerEnter, Utf16Fixed("WindBot", 20), new byte[] { 1, 0 });
                        SendToBot(StocTypeChange, new byte[] { 0x01 }); // seat 1, not host
                        break;
                    case CtosUpdateDeck:
                        _botDeck = SplitExtra(ParseDeck(body).main);
                        deckIn = true;
                        break;
                    // HsReady (0x22) is sent by the bot after TypeChange; we start by ourselves, so ignore it.
                }
            }
        }

        byte[] BuildHostInfo()
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write(0u);                 // lflist hash (no banlist)
            w.Write((byte)0);            // rule
            w.Write((byte)0);            // mode: single
            w.Write((byte)5);            // duel_rule: MR5
            w.Write((byte)1);            // no deck check
            w.Write((byte)0);            // no shuffle = false
            w.Write(new byte[3]);        // alignment
            w.Write(8000u);              // start LP
            w.Write((byte)5);            // start hand
            w.Write((byte)1);            // draw count
            w.Write((ushort)0);          // time limit (0 = none)
            w.Write(new byte[4]);        // alignment
            w.Write(ServerHandshake);
            w.Write(0u);                 // version
            w.Write(1); w.Write(1);      // team1 / team2 sizes
            w.Write(1);                  // best of
            w.Write((int)(_ruleFlags & 0xFFFFFFFF)); // WindBot only reads the low 32 flag bits
            w.Write(0);                  // forbidden types
            w.Write(0);                  // extra rules
            return ms.ToArray();
        }

        static (uint[] main, uint[] extra) ParseDeck(byte[] body)
        {
            var r = new BinaryReader(new MemoryStream(body));
            int mainAndExtra = r.ReadInt32();
            int side = r.ReadInt32();
            var all = new uint[mainAndExtra];
            for (int i = 0; i < mainAndExtra; i++) all[i] = r.ReadUInt32();
            // WindBot sends main then extra concatenated; SplitExtra separates them by card type.
            return (all, Array.Empty<uint>());
        }

        (uint[] main, uint[] extra) SplitExtra(uint[] all)
        {
            var main = new List<uint>(); var extra = new List<uint>();
            foreach (var c in all)
                (_cards.TryGet(c, out var d, out _) && (d.type & ExtraTypes) != 0 ? extra : main).Add(c);
            return (main.ToArray(), extra.ToArray());
        }

        void LoadDecks()
        {
            var human = _humanDeck();
            var random = OpeningShuffle.FreshRandom();
            AddDeck(_humanSeat, OpeningShuffle.MainDeck(human.main,random), human.extra);
            AddDeck(_botSeat, OpeningShuffle.MainDeck(_botDeck.main,random), _botDeck.extra);
            _humanMain = (uint)human.main.Length; _humanExtra = (uint)human.extra.Length;
            _botMain = (uint)_botDeck.main.Length; _botExtra = (uint)_botDeck.extra.Length;
        }

        uint _humanMain, _humanExtra, _botMain, _botExtra;

        /// <summary>MSG_START as the YGOPro server sends it: [id][seat][LP0][LP1][deck0][extra0][deck1][extra1].</summary>
        byte[] BuildStart(int seat)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write((byte)MsgStart);
            w.Write((byte)seat);          // receiver's seat; WindBot derives IsFirst from it
            w.Write(8000u); w.Write(8000u); // both starting LP
            for (int i=0;i<2;i++)
            {
                w.Write((ushort)(i==_humanSeat ? _humanMain : _botMain));
                w.Write((ushort)(i==_humanSeat ? _humanExtra : _botExtra));
            }
            return ms.ToArray();
        }

        void AddDeck(byte team, uint[] main, uint[] extra)
        {
            // Placement order matters: seq increments as cards are added to the same location.
            foreach (var c in main) _duel.AddCard(team, c, OcgDuel.LocDeck);
            foreach (var c in extra) _duel.AddCard(team, c, OcgDuel.LocExtra);
        }

        // ---- duel --------------------------------------------------------------------------

        void DuelLoop()
        {
            var msgs = new List<byte[]>();
            while (!_stop)
            {
                msgs.Clear();
                var status = _duel.Process(msgs);

                byte[] pending = null;
                foreach (var m in msgs)
                {
                    int type = m[0];
                    HumanMessage?.Invoke(MaskForPlayer(m, _humanSeat));
                    // Prompt messages are addressed to one seat (player byte at index 1).
                    // WindBot answers every select message it receives, so never forward
                    // the human's prompts to it or its response queue desyncs.
                    bool select = SelectMessages.Contains(type);
                    if (!select || m[1] == _botSeat) SendGameMsgToBot(MaskForPlayer(m, _botSeat));

                    if (type == MsgWin) { Finish(m[1] > 1 ? 2 : m[1] == _humanSeat ? 0 : 1); return; }
                    if (select) pending = m;
                }

                if (status == OcgNative.DuelStatus.End) { Finish(2); return; }
                if (_stop) return;
                if (pending == null) continue;

                _duel.PublishMonsterStats(HumanMessage);
                byte player = pending[1];
                bool human = player == _humanSeat;
                if (human) HumanPrompt?.Invoke(pending);
                var queue = human ? _humanResponses : _botResponses;
                if (!queue.TryTake(out var response,Timeout.Infinite) || _stop) return;
                _duel.SetResponse(response);
            }
        }

        /// <summary>
        /// Hide information the given seat must not see. Currently masks opposing draws; extend as you add
        /// more hidden-information messages (shuffle hand, move to hand, etc).
        /// </summary>
        static byte[] MaskForPlayer(byte[] m, int seat)
        {
            if (m[0] != MsgDraw || m[1] == seat) return m;
            var copy = (byte[])m.Clone();
            int count = BitConverter.ToInt32(copy, 2);      // MSG_DRAW: u8 player, u32 count, then (u32 code, u32 pos) each
            for (int i = 0; i < count; i++)
            {
                int off = 6 + i * 8;
                copy[off] = copy[off + 1] = copy[off + 2] = copy[off + 3] = 0;
            }
            return copy;
        }

        void SendGameMsgToBot(byte[] msg)
        {
            // WindBot works out whether it is first from MSG_START; seat 1 means "second".
            if (msg[0] == MsgStart) { msg = (byte[])msg.Clone(); msg[1] = _botSeat; }
            SendToBot(StocGameMsg, msg);
        }

        void Finish(int winner)
        {
            _finished = true;
            SendToBot(StocDuelEnd);
            DuelFinished?.Invoke(winner);
        }

        // ---- transport ---------------------------------------------------------------------

        (byte id, byte[] body) ReadPacket()
        {
            var lenBuf = ReadExact(2);
            int len = lenBuf[0] | (lenBuf[1] << 8);
            var all = ReadExact(len);
            var body = new byte[len - 1];
            Buffer.BlockCopy(all, 1, body, 0, body.Length);
            return (all[0], body);
        }

        byte[] ReadExact(int n)
        {
            var buf = new byte[n];
            int got = 0;
            while (got < n)
            {
                int r = _stream.Read(buf, got, n - got);
                if (r <= 0) throw new IOException("WindBot disconnected.");
                got += r;
            }
            return buf;
        }

        void SendToBot(byte id, params byte[][] parts)
        {
            int len = 1; foreach (var p in parts) len += p.Length;
            var packet = new byte[2 + len];
            packet[0] = (byte)(len & 0xFF); packet[1] = (byte)(len >> 8); packet[2] = id;
            int off = 3; foreach (var p in parts) { Buffer.BlockCopy(p, 0, packet, off, p.Length); off += p.Length; }
            lock (_stream) _stream.Write(packet, 0, packet.Length);
        }

        static byte[] Utf16Fixed(string s, int chars)
        {
            var b = new byte[chars * 2];
            Encoding.Unicode.GetBytes(s.Length > chars - 1 ? s[..(chars - 1)] : s).CopyTo(b, 0);
            return b;
        }

        /// <summary>Starts the background reader that turns bot CtosResponse packets into core responses.</summary>
        public void StartBotReader()
        {
            _reader = new Thread(() =>
            {
                try
                {
                    while (!_stop)
                    {
                        var (id, body) = ReadPacket();
                        if (id == CtosResponse) _botResponses.Add(body);
                    }
                }
                catch (Exception e)
                {
                    if (!_stop && !_botResponses.IsAddingCompleted)
                        _botResponses.CompleteAdding();
                    if (!_stop && !_humanResponses.IsAddingCompleted)
                        _humanResponses.CompleteAdding();
                    if (!_stop && !_finished) Failed?.Invoke(e);
                }
            }) { IsBackground = true, Name = "BotReader" };
            _reader.Start();
        }

        public void Dispose()
        {
            _stop = true;
            _listener?.Stop();
            _bot?.Close();
            _humanResponses.CompleteAdding();
            _botResponses.CompleteAdding();
            if (_thread != null && _thread != Thread.CurrentThread) _thread.Join();
            if (_reader != null && _reader != Thread.CurrentThread) _reader.Join();
        }
    }
}
