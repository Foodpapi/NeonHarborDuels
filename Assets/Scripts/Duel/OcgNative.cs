using System;
using System.Runtime.InteropServices;

namespace NeonHarbor.Duel
{
    /// <summary>
    /// P/Invoke bindings for EDOPro's ocgcore (ygopro-core, API v11).
    /// Layouts mirror ocgapi_types.h. Place the built library at
    /// Assets/Plugins/x86_64/ocgcore.dll (Windows) / libocgcore.so / libocgcore.dylib.
    /// </summary>
    public static unsafe class OcgNative
    {
        const string Lib = "ocgcore";

        public const int VersionMajor = 11;

        public enum DuelCreationStatus { Success, NoOutput, NotCreated, NullDataReader, NullScriptReader, IncompatibleLuaApi, NullRngSeed }
        public enum DuelStatus { End, Awaiting, Continue }
        public enum LogType { Error, FromScript, ForDebug, Undefined }

        [StructLayout(LayoutKind.Sequential)]
        public struct CardData
        {
            public uint code;
            public uint alias;
            public ushort* setcodes;   // zero-terminated
            public uint type;
            public uint level;
            public uint attribute;
            public ulong race;
            public int attack;
            public int defense;
            public uint lscale;
            public uint rscale;
            public uint link_marker;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Player
        {
            public uint startingLP;
            public uint startingDrawCount;
            public uint drawCountPerTurn;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void DataReader(IntPtr payload, uint code, CardData* data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void DataReaderDone(IntPtr payload, CardData* data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int ScriptReader(IntPtr payload, IntPtr duel, IntPtr name);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void LogHandler(IntPtr payload, IntPtr str, int type);

        [StructLayout(LayoutKind.Sequential)]
        public struct DuelOptions
        {
            public ulong seed0, seed1, seed2, seed3;
            public ulong flags;
            public Player team1;
            public Player team2;
            public IntPtr cardReader;
            public IntPtr payload1;
            public IntPtr scriptReader;
            public IntPtr payload2;
            public IntPtr logHandler;
            public IntPtr payload3;
            public IntPtr cardReaderDone;
            public IntPtr payload4;
            public byte enableUnsafeLibraries;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NewCardInfo
        {
            public byte team;
            public byte duelist;
            public uint code;
            public byte con;
            public uint loc;
            public uint seq;
            public uint pos;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct QueryInfo
        {
            public uint flags;
            public byte con;
            public uint loc;
            public uint seq;
            public uint overlay_seq;
        }

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void OCG_GetVersion(out int major, out int minor);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int OCG_CreateDuel(out IntPtr duel, ref DuelOptions options);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void OCG_DestroyDuel(IntPtr duel);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void OCG_DuelNewCard(IntPtr duel, ref NewCardInfo info);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void OCG_StartDuel(IntPtr duel);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int OCG_DuelProcess(IntPtr duel);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr OCG_DuelGetMessage(IntPtr duel, out uint length);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern void OCG_DuelSetResponse(IntPtr duel, byte[] buffer, uint length);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern int OCG_LoadScript(IntPtr duel, byte[] buffer, uint length, [MarshalAs(UnmanagedType.LPStr)] string name);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern uint OCG_DuelQueryCount(IntPtr duel, byte team, uint loc);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr OCG_DuelQuery(IntPtr duel, out uint length, ref QueryInfo info);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr OCG_DuelQueryLocation(IntPtr duel, out uint length, ref QueryInfo info);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr OCG_DuelQueryField(IntPtr duel, out uint length);
    }
}
