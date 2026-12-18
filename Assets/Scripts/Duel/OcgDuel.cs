using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace NeonHarbor.Duel
{
    public interface ICardSource
    {
        /// <summary>Fill card stats for the core. Return false if unknown.</summary>
        bool TryGet(uint code, out OcgNative.CardData data, out ushort[] setcodes);
    }

    public interface IScriptSource
    {
        /// <summary>Return Lua source for a script name like "c12345.lua" or "constant.lua", or null.</summary>
        byte[] Load(string name);
    }

    /// <summary>One ocgcore duel. Not thread-safe: drive it from a single thread.</summary>
    public sealed unsafe class OcgDuel : IDisposable
    {
        public const uint LocDeck = 0x01, LocHand = 0x02, LocMzone = 0x04, LocSzone = 0x08,
                          LocGrave = 0x10, LocRemoved = 0x20, LocExtra = 0x40;
        public const uint PosFaceDownDefense = 0x8;

        // Rule flags from ocgapi_constants.h.
        public const ulong DuelPzone = 0x800, DuelEmzone = 0x2000, DuelFsxMmzone = 0x4000,
                           DuelTrapMonstersNotUseZone = 0x8000, DuelTriggerOnlyInLocation = 0x20000;
        /// <summary>DUEL_MODE_MR5: current Master Rule.</summary>
        public const ulong DuelModeMr5 = DuelPzone | DuelEmzone | DuelFsxMmzone | DuelTrapMonstersNotUseZone | DuelTriggerOnlyInLocation;

        readonly ICardSource _cards;
        readonly IScriptSource _scripts;
        readonly List<GCHandle> _pins = new();
        readonly List<IntPtr> _unmanaged = new();
        // Keep delegates alive for the duel's lifetime.
        OcgNative.DataReader _readerDel;
        OcgNative.ScriptReader _scriptDel;
        OcgNative.LogHandler _logDel;
        OcgNative.DataReaderDone _doneDel;
        IntPtr _duel;

        public event Action<string> Log;

        public OcgDuel(ICardSource cards, IScriptSource scripts)
        {
            _cards = cards;
            _scripts = scripts;
        }

        public void Create(ulong flags, uint lp = 8000, uint startHand = 5, uint drawPerTurn = 1, ulong? seed = null)
        {
            OcgNative.OCG_GetVersion(out var major, out _);
            if (major != OcgNative.VersionMajor)
                throw new InvalidOperationException($"ocgcore API v{major} loaded, expected v{OcgNative.VersionMajor}.");

            _readerDel = ReadCard;
            _doneDel = (p, d) => { /* setcode buffers are freed in Dispose */ };
            _scriptDel = ReadScript;
            _logDel = (p, s, t) => Log?.Invoke(Marshal.PtrToStringAnsi(s));

            var rng = seed ?? (ulong)DateTime.UtcNow.Ticks;
            var opt = new OcgNative.DuelOptions
            {
                seed0 = rng, seed1 = rng * 6364136223846793005UL + 1, seed2 = rng ^ 0x9E3779B97F4A7C15UL, seed3 = ~rng,
                flags = flags,
                team1 = new OcgNative.Player { startingLP = lp, startingDrawCount = startHand, drawCountPerTurn = drawPerTurn },
                team2 = new OcgNative.Player { startingLP = lp, startingDrawCount = startHand, drawCountPerTurn = drawPerTurn },
                cardReader = Marshal.GetFunctionPointerForDelegate(_readerDel),
                scriptReader = Marshal.GetFunctionPointerForDelegate(_scriptDel),
                logHandler = Marshal.GetFunctionPointerForDelegate(_logDel),
                cardReaderDone = Marshal.GetFunctionPointerForDelegate(_doneDel),
            };
            var status = (OcgNative.DuelCreationStatus)OcgNative.OCG_CreateDuel(out _duel, ref opt);
            if (status != OcgNative.DuelCreationStatus.Success)
                throw new InvalidOperationException("OCG_CreateDuel failed: " + status);
        }

        void ReadCard(IntPtr payload, uint code, OcgNative.CardData* data)
        {
            if (!_cards.TryGet(code, out var cd, out var setcodes)) { *data = default; data->code = code; return; }
            // Setcode array must outlive the call; allocate and free on Dispose.
            var mem = (ushort*)Marshal.AllocHGlobal((setcodes.Length + 1) * sizeof(ushort));
            for (int i = 0; i < setcodes.Length; i++) mem[i] = setcodes[i];
            mem[setcodes.Length] = 0;
            _unmanaged.Add((IntPtr)mem);
            cd.setcodes = mem;
            *data = cd;
        }

        int ReadScript(IntPtr payload, IntPtr duel, IntPtr namePtr)
        {
            var name = Marshal.PtrToStringAnsi(namePtr);
            var bytes = _scripts.Load(name);
            if (bytes == null) return 0;
            return OcgNative.OCG_LoadScript(duel, bytes, (uint)bytes.Length, name);
        }

        public bool LoadScript(string name)
        {
            var b = _scripts.Load(name);
            return b != null && OcgNative.OCG_LoadScript(_duel, b, (uint)b.Length, name) != 0;
        }

        public void AddCard(byte team, uint code, uint loc, uint seq = 0, uint pos = PosFaceDownDefense)
        {
            var info = new OcgNative.NewCardInfo { team = team, duelist = 0, code = code, con = team, loc = loc, seq = seq, pos = pos };
            OcgNative.OCG_DuelNewCard(_duel, ref info);
        }

        public void Start() => OcgNative.OCG_StartDuel(_duel);

        /// <summary>Run until the core wants a response or the duel ends. Returns the raw message list.</summary>
        public OcgNative.DuelStatus Process(List<byte[]> messages)
        {
            OcgNative.DuelStatus status;
            do
            {
                status = (OcgNative.DuelStatus)OcgNative.OCG_DuelProcess(_duel);
                Drain(messages);
            } while (status == OcgNative.DuelStatus.Continue);
            return status;
        }

        void Drain(List<byte[]> messages)
        {
            var ptr = OcgNative.OCG_DuelGetMessage(_duel, out var len);
            if (len == 0) return;
            var buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, (int)len);
            // Framing: [u32 size][size bytes, first byte = message id] repeated.
            for (int off = 0; off + 4 <= buf.Length;)
            {
                int size = BitConverter.ToInt32(buf, off); off += 4;
                var msg = new byte[size];
                Buffer.BlockCopy(buf, off, msg, 0, size); off += size;
                messages.Add(msg);
            }
        }

        public void SetResponse(byte[] response) => OcgNative.OCG_DuelSetResponse(_duel, response, (uint)response.Length);

        public void Dispose()
        {
            if (_duel != IntPtr.Zero) { OcgNative.OCG_DestroyDuel(_duel); _duel = IntPtr.Zero; }
            foreach (var p in _unmanaged) Marshal.FreeHGlobal(p);
            _unmanaged.Clear();
        }
    }
}
