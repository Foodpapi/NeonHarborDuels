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
        string scriptError;
        bool loadingLibraries;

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
            _logDel = (p, s, t) =>
            {
                string message = Marshal.PtrToStringAnsi(s);
                if (t == (int)OcgNative.LogType.Error) scriptError ??= message;
                Log?.Invoke(message);
            };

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

            // OCG_CreateDuel installs the Lua reader. The host must execute the
            // shared definitions before OCG_DuelNewCard calls initial_effect.
            loadingLibraries = true;
            try
            {
                RequireLibrary("constant.lua");
                RequireLibrary("utility.lua");
            }
            finally { loadingLibraries = false; }
        }

        void RequireLibrary(string name)
        {
            if (!LoadScript(name) || scriptError != null)
                throw new InvalidDataException("Cannot initialize ocgcore " + name + ". " +
                    (scriptError ?? "Check the ProjectIgnis CardScripts folder and version."));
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
            string name = Marshal.PtrToStringAnsi(namePtr);
            try
            {
                var bytes = _scripts.Load(name);
                if (bytes == null || bytes.Length == 0)
                {
                    if (loadingLibraries) scriptError ??= "Missing Lua dependency " + name;
                    return 0;
                }
                return OcgNative.OCG_LoadScript(duel,bytes,(uint)bytes.Length,name);
            }
            catch (Exception ex)
            {
                // Never unwind a managed file error through the native callback.
                scriptError ??= "Reading " + name + " failed: " + ex.Message;
                return 0;
            }
        }

        public bool LoadScript(string name)
        {
            var b = _scripts.Load(name);
            return b != null && b.Length > 0 && OcgNative.OCG_LoadScript(_duel, b, (uint)b.Length, name) != 0;
        }

        public void AddCard(byte team, uint code, uint loc, uint seq = 0, uint pos = PosFaceDownDefense)
        {
            var info = new OcgNative.NewCardInfo { team = team, duelist = 0, code = code, con = team, loc = loc, seq = seq, pos = pos };
            OcgNative.OCG_DuelNewCard(_duel, ref info);
            if (scriptError != null)
                throw new InvalidDataException("ocgcore failed while adding card " + code + ": " + scriptError);
        }

        // Queue the private hand after all moves in this batch. Never publish a partial
        // snapshot or let a later core position overwrite a flight still on screen.
        internal void PublishHand(byte seat,Action<byte[]> publish)
        {
            if (publish==null) return;
            uint count=OcgNative.OCG_DuelQueryCount(_duel,seat,LocHand);
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            writer.Write(Msg.ShuffleHand);
            writer.Write(seat);
            writer.Write(count);
            for (uint i=0;i<count;i++)
            {
                var query=new OcgNative.QueryInfo { flags=1, con=seat, loc=LocHand, seq=i };
                var ptr=OcgNative.OCG_DuelQuery(_duel,out uint length,ref query);
                // QUERY_CODE is a u16 length followed by the u32 flag and u32 card ID.
                if (ptr==IntPtr.Zero || length<10 || Marshal.ReadInt16(ptr)!=8 ||
                    Marshal.ReadInt32(ptr,2)!=1) return;
                writer.Write(Marshal.ReadInt32(ptr,6));
            }
            publish(stream.ToArray());
        }

        // Query on the duel thread while the core is waiting for a response.
        internal void PublishMonsterStats(Action<byte[]> publish)
        {
            if (publish==null) return;
            for (byte seat=0;seat<2;seat++)
            for (byte slot=0;slot<DuelState.MonsterSlots;slot++)
            {
                // POSITION, TYPE, ATTACK, DEFENSE. Each field is u16 length, u32 tag, u32 value.
                var query=new OcgNative.QueryInfo { flags=0x30a, con=seat, loc=LocMzone, seq=slot };
                var ptr=OcgNative.OCG_DuelQuery(_duel,out uint length,ref query);
                if (ptr==IntPtr.Zero || length<40 || (Marshal.ReadInt32(ptr,6)&5)==0) continue;
                if (Marshal.ReadInt32(ptr,2)!=2 || Marshal.ReadInt32(ptr,12)!=8 ||
                    Marshal.ReadInt32(ptr,22)!=0x100 || Marshal.ReadInt32(ptr,32)!=0x200) continue;
                var packet=new byte[15];
                packet[0]=DuelState.StatsMessage; packet[1]=seat; packet[2]=slot;
                for (int i=0;i<3;i++) Marshal.Copy(IntPtr.Add(ptr,16+i*10),packet,3+i*4,4);
                publish(packet);
            }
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
                if (scriptError != null)
                    throw new InvalidDataException("ocgcore script error: " + scriptError);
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
