using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace TrackAndTrace.Helpers
{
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
}
