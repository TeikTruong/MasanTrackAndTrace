using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Ports;
using System.Reflection;
using System.Xml;
using Newtonsoft.Json;

namespace TrackAndTrace
{
    
    public class S7PLCTagIn
    {
        public bool ActiveCamera { get; set; }
        public bool ActivePrinter { get; set; }
        public bool Online { get; set; }
        public bool Ux2Ready { get; set; }
        public bool ISConnected { get; set; }
        public bool ReqData { get; set; }
        public bool Finish { get; set; }
        public bool[] Reserved { get; set; } = new bool[9];
        public ushort JobID { get; set; }
        public ushort Result { get; set; }
        public int CameraDelay { get; set; }
        public int PrinterDelay { get; set; }
        public char[] QRCode { get; set; } = new char[16];
        public char[] ReadString { get; set; } = new char[64];
        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int NR { get; set; }
        public int WR { get; set; }

    }
    public class S7PLCTagOut
    {
        public bool btnTrigger { get; set; }
        public bool btnReject { get; set; }
        public bool SetTime { get; set; }
        public bool btnPrint { get; set; }
        public bool RstCounter { get; set; }
        public bool SetData { get; set; }
        public bool finish { get; set; }
        public bool setjob { get; set; }
        public bool[] Reserved { get; set; } = new bool[8];
        public ushort JobID { get; set; }
        public ushort result { get; set; }
        public int CameraDelay { get; set; }
        public int PrinterDelay { get; set; }
        public char[] Item1 { get; set; } = new char[16];
        public char[] Item2 { get; set; } = new char[16];
        public char[] Item3 { get; set; } = new char[16];
        public char[] Item4 { get; set; } = new char[16];

    }
    public class Fx5uTagIn
    {
        public bool ActiveCamera { get; set; }
        public bool ActiveReject { get; set; }
        public bool Online { get; set; }
        public bool Ready { get; set; }
        public bool ISConnected { get; set; }
        public bool ReqData { get; set; }
        public bool ResultValid { get; set; }
        public bool[] Reserved { get; set; } = new bool[9];
        public ushort JobID { get; set; }
        public ushort Result { get; set; }
        public int CameraDelay { get; set; }
        public int RejetDelay { get; set; }
        public int RejectTiming { get; set; }
        public ushort[] RefString { get; set; } = new ushort[33];
        public ushort[] ReadString { get; set; } = new ushort[33];
        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int NR { get; set; }
        public int WR { get; set; }

    }
    public class Fx5uTagOut
    {
        public bool btnTrigger { get; set; }
        public bool btnReject { get; set; }
        public bool SetTime { get; set; }
        public bool btnPrint { get; set; }
        public bool RstCounter { get; set; }
        public bool SetUserData { get; set; }
        public bool ResultValidAck { get; set; }
        public bool SetJob { get; set; }
        public bool[] Reserved { get; set; } = new bool[8];
        public ushort JobID { get; set; }
        public ushort result { get; set; }
        public int CameraDelay { get; set; }
        public int RejectDelay { get; set; }
        public int RejectTiming { get; set; }
        public ushort[] RefString { get; set; } = new ushort[33];
        public ushort[] UserData { get; set; } = new ushort[33];


    }
    /// <summary>
    /// Provides mapping utilities between byte arrays and tag data objects.
    /// </summary>
    public static class DataMapper
    {
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropertyCache = new ConcurrentDictionary<Type, PropertyInfo[]>();

        /// <summary>
        /// Maps a byte array to the target object's properties by bit order.
        /// </summary>
        /// <param name="target">The target object to populate.</param>
        /// <param name="sourceData">The source byte array.</param>
        public static void ArrayByteToTarget(object target, byte[] sourceData, bool bigEndian = true)
        {
            if (target == null || sourceData == null)
                throw new ArgumentNullException();

            // ===== Convert byte → bit =====
            bool[] bitArray = ToBitArray(sourceData);

            PropertyInfo[] properties = GetCachedProperties(target.GetType());
            int readBitIndex = 0;

            foreach (PropertyInfo property in properties)
            {
                Type type = property.PropertyType;

                // ================= BOOL =================
                if (type == typeof(bool))
                {
                    if (readBitIndex < bitArray.Length)
                        property.SetValue(target, bitArray[readBitIndex++]);
                }
                else if (type == typeof(bool[]))
                {
                    bool[] arr = (bool[])property.GetValue(target);
                    int len = arr.Length;

                    if (readBitIndex + len <= bitArray.Length)
                    {
                        Array.Copy(bitArray, readBitIndex, arr, 0, len);
                        readBitIndex += len;
                    }
                }

                // ================= BYTE =================
                else if (type == typeof(byte))
                {
                    property.SetValue(target, ReadByte(bitArray, ref readBitIndex));
                }
                else if (type == typeof(byte[]))
                {
                    byte[] arr = (byte[])property.GetValue(target);

                    for (int i = 0; i < arr.Length; i++)
                        arr[i] = ReadByte(bitArray, ref readBitIndex);
                }

                // ================= USHORT =================
                else if (type == typeof(ushort))
                {
                    byte[] bytes = ReadBytes(bitArray, ref readBitIndex, 2);

                    if (bigEndian)
                        Array.Reverse(bytes);

                    property.SetValue(target, BitConverter.ToUInt16(bytes, 0));
                }
                else if (type == typeof(ushort[]))
                {
                    ushort[] arr = (ushort[])property.GetValue(target);

                    for (int i = 0; i < arr.Length; i++)
                    {
                        byte[] bytes = ReadBytes(bitArray, ref readBitIndex, 2);

                        if (bigEndian)
                            Array.Reverse(bytes);

                        arr[i] = BitConverter.ToUInt16(bytes, 0);
                    }
                }

                // ================= INT =================
                else if (type == typeof(int))
                {
                    byte[] bytes = ReadBytes(bitArray, ref readBitIndex, 4);

                    if (bigEndian)
                        Array.Reverse(bytes);

                    property.SetValue(target, BitConverter.ToInt32(bytes, 0));
                }
                else if (type == typeof(int[]))
                {
                    int[] arr = (int[])property.GetValue(target);

                    for (int i = 0; i < arr.Length; i++)
                    {
                        byte[] bytes = ReadBytes(bitArray, ref readBitIndex, 4);

                        if (bigEndian)
                            Array.Reverse(bytes);

                        arr[i] = BitConverter.ToInt32(bytes, 0);
                    }
                }

                // ================= CHAR =================
                else if (type == typeof(char))
                {
                    byte value = ReadByte(bitArray, ref readBitIndex);
                    property.SetValue(target, (char)value);
                }
                else if (type == typeof(char[]))
                {
                    char[] arr = (char[])property.GetValue(target);

                    for (int i = 0; i < arr.Length; i++)
                    {
                        byte value = ReadByte(bitArray, ref readBitIndex);
                        arr[i] = (char)value;
                    }
                }
            }
        }

        /// <summary>
        /// Converts an object's properties to a byte array by bit order.
        /// </summary>
        /// <param name="source">The source object to convert.</param>
        /// <param name="ByteLength">The length of the resulting byte array.</param>
        /// <returns>A byte array representing the object's properties.</returns>
        public static byte[] TargetToArrayByte(object source, int ByteLength)
        {
            if (source == null)
                throw new ArgumentNullException();

            // Tối đa số bit có thể lưu vào mảng byte
            int totalBits = ByteLength * 8;
            bool[] bitArray = new bool[totalBits];
            int writeBitIndex = 0;

            PropertyInfo[] properties = GetCachedProperties(source.GetType());

            foreach (PropertyInfo property in properties)
            {
                Type type = property.PropertyType;

                if (type == typeof(bool))
                {
                    if (writeBitIndex < totalBits)
                    {
                        bool value = (bool)property.GetValue(source);
                        bitArray[writeBitIndex++] = value;
                    }
                }
                else if (type == typeof(bool[]))
                {
                    bool[] arr = (bool[])property.GetValue(source);
                    foreach (bool b in arr)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = b;
                    }
                }
                else if (type == typeof(byte))
                {
                    byte value = (byte)property.GetValue(source);
                    for (int b = 0; b < 8; b++)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = (value & (1 << b)) != 0;
                    }
                }
                else if (type == typeof(byte[]))
                {
                    byte[] arr = (byte[])property.GetValue(source);
                    foreach (byte val in arr)
                    {
                        for (int b = 0; b < 8; b++)
                        {
                            if (writeBitIndex < totalBits)
                                bitArray[writeBitIndex++] = (val & (1 << b)) != 0;
                        }
                    }
                }
                else if (type == typeof(ushort))
                {
                    ushort value = (ushort)property.GetValue(source);

                    byte[] bytes = BitConverter.GetBytes(value);

                    // PLC cần Big Endian → đảo
                    Array.Reverse(bytes);

                    WriteBytesToBits(bytes, bitArray, ref writeBitIndex, totalBits);
                }
                else if (type == typeof(ushort[]))
                {
                    ushort[] arr = (ushort[])property.GetValue(source);

                    foreach (ushort val in arr)
                    {
                        byte[] bytes = BitConverter.GetBytes(val);
                        Array.Reverse(bytes);

                        WriteBytesToBits(bytes, bitArray, ref writeBitIndex, totalBits);
                    }
                }
                else if (type == typeof(char))
                {
                    char value = (char)property.GetValue(source);
                    for (int b = 0; b < 8; b++)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = (value & (1 << b)) != 0;
                    }
                }
                else if (type == typeof(char[]))
                {
                    char[] arr = (char[])property.GetValue(source);
                    foreach (char val in arr)
                    {
                        for (int b = 0; b < 8; b++)
                        {
                            if (writeBitIndex < totalBits)
                                bitArray[writeBitIndex++] = (val & (1 << b)) != 0;
                        }
                    }
                }
                else if (type == typeof(int))
                {
                    int value = (int)property.GetValue(source);

                    byte[] bytes = BitConverter.GetBytes(value);
                    Array.Reverse(bytes);

                    WriteBytesToBits(bytes, bitArray, ref writeBitIndex, totalBits);
                }
                else if (type == typeof(int[]))
                {
                    int[] arr = (int[])property.GetValue(source);

                    foreach (int val in arr)
                    {
                        byte[] bytes = BitConverter.GetBytes(val);
                        Array.Reverse(bytes);

                        WriteBytesToBits(bytes, bitArray, ref writeBitIndex, totalBits);
                    }
                }
            }

            // Chuyển bitArray về mảng byte[]
            byte[] result = new byte[ByteLength];
            for (int i = 0; i < ByteLength; i++)
            {
                byte value = 0;
                for (int b = 0; b < 8; b++)
                {
                    int bitPos = i * 8 + b;
                    if (bitPos < bitArray.Length && bitArray[bitPos])
                    {
                        value |= (byte)(1 << b);
                    }
                }
                result[i] = value;
            }

            return result;
        }
        public static void ArrayUshortToTarget(object target, ushort[] sourceData)
        {
            if (target == null || sourceData == null)
                throw new ArgumentNullException();

            // Bước 1: Chuyển ushort[] thành bool[] (bit array)
            bool[] bitArray = ToBitArray(sourceData);

            // Bước 2: Gán dữ liệu từ bitArray theo thứ tự
            PropertyInfo[] properties = GetCachedProperties(target.GetType());
            int readBitIndex = 0;

            foreach (PropertyInfo property in properties)
            {
                Type type = property.PropertyType;

                if (type == typeof(bool))
                {
                    if (readBitIndex < bitArray.Length)
                        property.SetValue(target, bitArray[readBitIndex++]);
                }
                else if (type == typeof(bool[]))
                {
                    bool[] arr = (bool[])property.GetValue(target);
                    int len = arr.Length;
                    if (readBitIndex + len <= bitArray.Length)
                    {
                        Array.Copy(bitArray, readBitIndex, arr, 0, len);
                        readBitIndex += len;
                    }
                }
                else if (type == typeof(byte))
                {
                    if (readBitIndex + 8 <= bitArray.Length)
                    {
                        byte value = 0;
                        for (int b = 0; b < 8; b++)
                            if (bitArray[readBitIndex + b])
                                value |= (byte)(1 << b);
                        property.SetValue(target, value);
                        readBitIndex += 8;
                    }
                }
                else if (type == typeof(byte[]))
                {
                    byte[] arr = (byte[])property.GetValue(target);
                    int len = arr.Length;

                    for (int i = 0; i < len; i++)
                    {
                        if (readBitIndex + 8 <= bitArray.Length)
                        {
                            byte value = 0;
                            for (int b = 0; b < 8; b++)
                                if (bitArray[readBitIndex + b])
                                    value |= (byte)(1 << b);
                            arr[i] = value;
                            readBitIndex += 8;
                        }
                    }
                }
                else if (type == typeof(ushort))
                {
                    if (readBitIndex + 16 <= bitArray.Length)
                    {
                        ushort value = 0;
                        for (int b = 0; b < 16; b++)
                            if (bitArray[readBitIndex + b])
                                value |= (ushort)(1 << b);
                        property.SetValue(target, value);
                        readBitIndex += 16;
                    }
                }
                else if (type == typeof(ushort[]))
                {
                    ushort[] arr = (ushort[])property.GetValue(target);
                    int len = arr.Length;

                    for (int i = 0; i < len; i++)
                    {
                        if (readBitIndex + 16 <= bitArray.Length)
                        {
                            ushort value = 0;
                            for (int b = 0; b < 16; b++)
                                if (bitArray[readBitIndex + b])
                                    value |= (ushort)(1 << b);
                            arr[i] = value;
                            readBitIndex += 16;
                        }
                    }
                }
                else if (type == typeof(uint))
                {
                    if (readBitIndex + 32 <= bitArray.Length)
                    {
                        uint value = 0;
                        for (int b = 0; b < 32; b++)
                            if (bitArray[readBitIndex + b])
                                value |= (uint)(1 << b);
                        property.SetValue(target, value);
                        readBitIndex += 32;
                    }
                }
                else if (type == typeof(int))
                {
                    if (readBitIndex + 32 <= bitArray.Length)
                    {
                        int value = 0;
                        for (int b = 0; b < 32; b++)
                            if (bitArray[readBitIndex + b])
                                value |= (int)(1 << b);
                        property.SetValue(target, value);
                        readBitIndex += 32;
                    }
                }
            }
        }
        public static ushort[] TargetToArrayUshort(object source, int WordLength)
        {
            if (source == null)
                throw new ArgumentNullException();

            // Tối đa số bit có thể lưu vào mảng byte
            int totalBits = WordLength * 16;
            bool[] bitArray = new bool[totalBits];
            int writeBitIndex = 0;

            PropertyInfo[] properties = GetCachedProperties(source.GetType());

            foreach (PropertyInfo property in properties)
            {
                Type type = property.PropertyType;

                if (type == typeof(bool))
                {
                    if (writeBitIndex < totalBits)
                    {
                        bool value = (bool)property.GetValue(source);
                        bitArray[writeBitIndex++] = value;
                    }
                }
                else if (type == typeof(bool[]))
                {
                    bool[] arr = (bool[])property.GetValue(source);
                    foreach (bool b in arr)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = b;
                    }
                }
                else if (type == typeof(byte))
                {
                    byte value = (byte)property.GetValue(source);
                    for (int b = 0; b < 8; b++)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = (value & (1 << b)) != 0;
                    }
                }
                else if (type == typeof(byte[]))
                {
                    byte[] arr = (byte[])property.GetValue(source);
                    foreach (byte val in arr)
                    {
                        for (int b = 0; b < 8; b++)
                        {
                            if (writeBitIndex < totalBits)
                                bitArray[writeBitIndex++] = (val & (1 << b)) != 0;
                        }
                    }
                }
                else if (type == typeof(ushort))
                {
                    ushort value = (ushort)property.GetValue(source);
                    for (int b = 0; b < 16; b++)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = (value & (1 << b)) != 0;
                    }
                }
                else if (type == typeof(ushort[]))
                {
                    ushort[] arr = (ushort[])property.GetValue(source);
                    foreach (ushort val in arr)
                    {
                        for (int b = 0; b < 16; b++)
                        {
                            if (writeBitIndex < totalBits)
                                bitArray[writeBitIndex++] = (val & (1 << b)) != 0;
                        }
                    }
                }
                else if (type == typeof(int))
                {
                    int value = (int)property.GetValue(source);
                    for (int b = 0; b < 32; b++)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = (value & (1 << b)) != 0;
                    }
                }
            }

            // Chuyển bitArray về mảng byte[]
            ushort[] result = new ushort[WordLength];
            for (int i = 0; i < WordLength; i++)
            {
                ushort value = 0;
                for (int b = 0; b < 16; b++)
                {
                    int bitPos = i * 16 + b;
                    if (bitPos < bitArray.Length && bitArray[bitPos])
                    {
                        value |= (ushort)(1 << b);
                    }
                }
                result[i] = value;
            }

            return result;
        }
        public static bool[] TargetToArrayBool(object source, int totalBits)
        {
            if (source == null)
                throw new ArgumentNullException();


            bool[] bitArray = new bool[totalBits];
            int writeBitIndex = 0;

            PropertyInfo[] properties = GetCachedProperties(source.GetType());

            foreach (PropertyInfo property in properties)
            {
                Type type = property.PropertyType;

                if (type == typeof(bool))
                {
                    if (writeBitIndex < totalBits)
                    {
                        bool value = (bool)property.GetValue(source);
                        bitArray[writeBitIndex++] = value;
                    }
                }
                else if (type == typeof(bool[]))
                {
                    bool[] arr = (bool[])property.GetValue(source);
                    foreach (bool b in arr)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = b;
                    }
                }
                else if (type == typeof(byte))
                {
                    byte value = (byte)property.GetValue(source);
                    for (int b = 0; b < 8; b++)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = (value & (1 << b)) != 0;
                    }
                }
                else if (type == typeof(byte[]))
                {
                    byte[] arr = (byte[])property.GetValue(source);
                    foreach (byte val in arr)
                    {
                        for (int b = 0; b < 8; b++)
                        {
                            if (writeBitIndex < totalBits)
                                bitArray[writeBitIndex++] = (val & (1 << b)) != 0;
                        }
                    }
                }
                else if (type == typeof(ushort))
                {
                    ushort value = (ushort)property.GetValue(source);
                    for (int b = 0; b < 16; b++)
                    {
                        if (writeBitIndex < totalBits)
                            bitArray[writeBitIndex++] = (value & (1 << b)) != 0;
                    }
                }
                else if (type == typeof(ushort[]))
                {
                    ushort[] arr = (ushort[])property.GetValue(source);
                    foreach (ushort val in arr)
                    {
                        for (int b = 0; b < 16; b++)
                        {
                            if (writeBitIndex < totalBits)
                                bitArray[writeBitIndex++] = (val & (1 << b)) != 0;
                        }
                    }
                }
            }

            // If you want to trim the array to the actual number of bits written:
            // return bitArray.Take(writeBitIndex).ToArray();

            return bitArray;
        }
        public static void ArrayBoolToTarget(object target, bool[] bitArray)
        {
            if (target == null || bitArray == null)
                throw new ArgumentNullException();

            PropertyInfo[] properties = GetCachedProperties(target.GetType());
            int readBitIndex = 0;

            foreach (PropertyInfo property in properties)
            {
                Type type = property.PropertyType;

                if (type == typeof(bool))
                {
                    if (readBitIndex < bitArray.Length)
                        property.SetValue(target, bitArray[readBitIndex++]);
                }
                else if (type == typeof(bool[]))
                {
                    bool[] arr = (bool[])property.GetValue(target);
                    int len = arr.Length;
                    if (readBitIndex + len <= bitArray.Length)
                    {
                        Array.Copy(bitArray, readBitIndex, arr, 0, len);
                        readBitIndex += len;
                    }
                }
                else if (type == typeof(byte))
                {
                    if (readBitIndex + 8 <= bitArray.Length)
                    {
                        byte value = 0;
                        for (int b = 0; b < 8; b++)
                            if (bitArray[readBitIndex + b])
                                value |= (byte)(1 << b);
                        property.SetValue(target, value);
                        readBitIndex += 8;
                    }
                }
                else if (type == typeof(byte[]))
                {
                    byte[] arr = (byte[])property.GetValue(target);
                    int len = arr.Length;

                    for (int i = 0; i < len; i++)
                    {
                        if (readBitIndex + 8 <= bitArray.Length)
                        {
                            byte value = 0;
                            for (int b = 0; b < 8; b++)
                                if (bitArray[readBitIndex + b])
                                    value |= (byte)(1 << b);
                            arr[i] = value;
                            readBitIndex += 8;
                        }
                    }
                }
                else if (type == typeof(ushort))
                {
                    if (readBitIndex + 16 <= bitArray.Length)
                    {
                        ushort value = 0;
                        for (int b = 0; b < 16; b++)
                            if (bitArray[readBitIndex + b])
                                value |= (ushort)(1 << b);
                        property.SetValue(target, value);
                        readBitIndex += 16;
                    }
                }
                else if (type == typeof(ushort[]))
                {
                    ushort[] arr = (ushort[])property.GetValue(target);
                    int len = arr.Length;

                    for (int i = 0; i < len; i++)
                    {
                        if (readBitIndex + 16 <= bitArray.Length)
                        {
                            ushort value = 0;
                            for (int b = 0; b < 16; b++)
                                if (bitArray[readBitIndex + b])
                                    value |= (ushort)(1 << b);
                            arr[i] = value;
                            readBitIndex += 16;
                        }
                    }
                }
            }
        }
        /// <summary>
        /// Caches the properties of a type for performance.
        /// </summary>
        /// <param name="type">The type to cache properties for.</param>
        /// <returns>An array of PropertyInfo objects.</returns>
        private static PropertyInfo[] GetCachedProperties(Type type)
        {
            return PropertyCache.GetOrAdd(type, t => t.GetProperties());
        }
        private static void WriteBytesToBits(byte[] bytes, bool[] bitArray, ref int writeBitIndex, int totalBits)
        {
            foreach (byte val in bytes)
            {
                for (int b = 0; b < 8; b++)
                {
                    if (writeBitIndex < totalBits)
                        bitArray[writeBitIndex++] = (val & (1 << b)) != 0;
                }
            }
        }
        private static byte ReadByte(bool[] bitArray, ref int readBitIndex)
        {
            byte value = 0;

            for (int b = 0; b < 8; b++)
            {
                if (readBitIndex < bitArray.Length && bitArray[readBitIndex++])
                    value |= (byte)(1 << b);
            }

            return value;
        }

        private static byte[] ReadBytes(bool[] bitArray, ref int readBitIndex, int byteCount)
        {
            byte[] result = new byte[byteCount];

            for (int i = 0; i < byteCount; i++)
                result[i] = ReadByte(bitArray, ref readBitIndex);

            return result;
        }
        private static bool[] ToBitArray(byte[] data)
        {
            var bitArray = new bool[data.Length * 8];
            int bitIndex = 0;
            for (int i = 0; i < data.Length; i++)
                for (int b = 0; b < 8; b++)
                    bitArray[bitIndex++] = (data[i] & (1 << b)) != 0;
            return bitArray;
        }

        private static bool[] ToBitArray(ushort[] data)
        {
            var bitArray = new bool[data.Length * 16];
            int bitIndex = 0;
            for (int i = 0; i < data.Length; i++)
                for (int b = 0; b < 16; b++)
                    bitArray[bitIndex++] = (data[i] & (1 << b)) != 0;
            return bitArray;
        }
    }
    public static class ConfigLoader
    {
        private static readonly string ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        public static Config Load()
        {
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    throw new FileNotFoundException($"File {ConfigPath} doesn't exist.");
                }

                string jsonContent = File.ReadAllText(ConfigPath);
                Config config = JsonConvert.DeserializeObject<Config>(jsonContent);

                if (config == null)
                {
                    throw new InvalidOperationException("Failed to deserialize the config file.");
                }

                return config;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading config: {ex.Message}");
                throw;
            }
        }
        public static void Save(Config config)
        {
            try
            {
                string jsonContent = JsonConvert.SerializeObject(config, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(ConfigPath, jsonContent);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving config: {ex.Message}");
                throw;
            }
        }
        public static void CreateDefault()
        {
            if (File.Exists(ConfigPath)) return;

            var defaults = new Config
            {
                LineName = "E",
                LocalDB = "Data Source=localhost;Initial Catalog=Yakult;Integrated Security=True",
                IpPLC = "192.168.0.10",
                PLC_Port = 4000,
                IP_Camera = "192.168.0.5",
                SheftLife =  40
            };

            Save(defaults);
            Console.WriteLine($"Default config created at: {ConfigPath}");
        }
    }
    
    public class Config
    {
        public string LineName { get; set; }
        public string LocalDB { get; set; }
        public string IpPLC { get; set; }
        public int PLC_Port { get; set; }
        public string IP_Camera { get; set; }
        public double SheftLife { get; set; } = 40;
        public string ImagePath { get; set; } = "D:\\FTPImage";
    }
   
    public static class userinfor
    {   public static string Username { get; set; } = "Operator";
        public static int UserID { get; set; } = 5;
        public static string Fullname { get; set; } = "System";
        public static string Role { get; set; } = "Operator";
    }
    public class RunningInfor
    {
        public string prodCode { get; set; }
        public string prodName { get; set; }
        public int jobID { get; set; }
    }
}
