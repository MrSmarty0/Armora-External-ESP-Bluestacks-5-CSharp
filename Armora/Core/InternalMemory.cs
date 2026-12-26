using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using BluestacksRpmWpm;

namespace AotForms
{
    internal static class InternalMemory
    {
        static nint pVMAddr;
        internal static ConcurrentDictionary<ulong, ulong> Cache = new();

        internal static nint VmPointer => pVMAddr;
        internal static bool IsReady => BluestacksMemory.IsReady;

        internal static void Initialize(nint pVM)
        {
            pVMAddr = pVM;
            Cache = new ConcurrentDictionary<ulong, ulong>();
        }

        internal static bool InitializeExternal(string packageName = "auto")
        {
            Cache = new ConcurrentDictionary<ulong, ulong>();
            return BluestacksMemory.Setup(packageName);
        }

        internal static void ClearCache()
        {
            Cache = new ConcurrentDictionary<ulong, ulong>();
            BluestacksMemory.ClearCaches();
        }

        internal static bool Convert(ulong address, out ulong phys)
        {
            if (!BluestacksMemory.IsReady)
            {
                phys = 0;
                return false;
            }

            phys = address;
            return true;
        }

        internal static unsafe bool Read<T>(ulong address, out T data) where T : struct
        {
            data = default;
            if (!BluestacksMemory.IsReady || address <= 0x1000)
                return false;

            int size = Marshal.SizeOf<T>();
            byte[] raw = BluestacksMemory.RawRead(address, size);
            if (raw == null || raw.Length < size)
                return false;

            T buffer = default;
            var bufferReference = __makeref(buffer);
            fixed (byte* p = raw)
            {
                Buffer.MemoryCopy(p, (void*)*(nint*)&bufferReference, size, size);
            }

            data = buffer;
            return true;
        }

        internal static unsafe bool ReadArray<T>(ulong address, ref T[] array) where T : struct
        {
            if (!BluestacksMemory.IsReady || address <= 0x1000 || array == null || array.Length == 0)
                return false;

            int elemSize = Marshal.SizeOf<T>();
            int size = elemSize * array.Length;
            byte[] raw = BluestacksMemory.RawRead(address, size);
            if (raw == null || raw.Length < size)
                return false;

            var typedReference = __makeref(array[0]);
            fixed (byte* p = raw)
            {
                Buffer.MemoryCopy(p, (void*)*(nint*)&typedReference, size, size);
            }

            return true;
        }

        internal static string ReadString(ulong address, int size, bool unicode = true)
        {
            if (size <= 0)
                return "";

            var stringBytes = new byte[size];
            var read = ReadArray(address, ref stringBytes);
            if (!read)
                return "";

            var readString = unicode ? Encoding.Unicode.GetString(stringBytes) : Encoding.Default.GetString(stringBytes);
            int nul = readString.IndexOf('\0');
            if (nul >= 0)
                readString = readString.Substring(0, nul);

            return readString;
        }

        internal static unsafe void Write<T>(ulong address, T value) where T : struct
        {
            if (!BluestacksMemory.IsReady || address <= 0x1000)
                return;

            int size = Marshal.SizeOf<T>();
            byte[] bytes = new byte[size];
            var bufferReference = __makeref(value);
            fixed (byte* p = bytes)
            {
                Buffer.MemoryCopy((void*)*(nint*)&bufferReference, p, size, size);
            }

            BluestacksMemory.RawWrite(address, bytes);
        }

        internal static void WriteBytes(ulong address, byte[] bytes)
        {
            if (!BluestacksMemory.IsReady || address <= 0x1000 || bytes == null || bytes.Length == 0)
                return;

            BluestacksMemory.RawWrite(address, bytes);
        }
    }
}
