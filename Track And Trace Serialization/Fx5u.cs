using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
namespace Communication.Plc
{
    public class Fx5U_Enet
    {
        public Slmp_Enet Client;
        public Fx5U_Enet()
        {
            Client = new Slmp_Enet();
        }
        public bool Connect(string IP, int Port)
        {
            return Client.Connect(IP, Port);
        }
        public bool IsConnected
        {
            get { return Client.IsConnected; }
        }
        public void Close()
        {
            Client.Close();
        }
        public bool MemoryAreaRead(MemoryArea Area, ushort Address, ushort Size, out ushort[] values)
        {
            values = new ushort[Size];
            try
            {
                if (!Client.MemoryAreaRead(Area, Address, Size)) return false;
                for (int x = 0; x < Size; x++) values[x] = Client.ByteToUshort(Client.Response[(x * 2)], Client.Response[(x * 2) + 1]);
                return true;
            }
            catch (Exception)
            {
                values = null;
                return false;
            }
        }
        public bool MemoryAreaRead(MemoryArea Area, ushort Address, out ushort values)
        {
            try
            {
                if (!Client.MemoryAreaRead(Area, Address, 1))
                {
                    values = 0;
                    return false;
                }
                values = Client.ByteToUshort(Client.Response[0], Client.Response[1]);
                return true;
            }
            catch (Exception)
            {
                values = 0;
                return false;
            }
        }
        public bool MemoryAreaRead(MemoryArea Area, ushort Address, ushort Size, out string values)////////////
        {
            try
            {
                ushort[] DeviceMemory = new ushort[Size];
                if (!Client.MemoryAreaRead(Area, Address, Size))
                {
                    values = "";
                    return false;
                }
                for (int x = 0; x < Size; x++) DeviceMemory[x] = Client.ByteToUshort(Client.Response[(x * 2)], Client.Response[(x * 2) + 1]);
                values = ByteTool.ConvertToString(DeviceMemory, (int)(Size));
                return true;
            }
            catch (Exception)
            {
                values = "";
                return false;
            }
        }

        public bool MemoryAreaWrite(MemoryArea Area, ushort Address, ushort Size, ushort[] values)
        {
            try
            {
                if (!Client.MemoryAreaWrite(Area, Address, Size, values)) return false;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        public bool MemoryAreaWrite(MemoryArea Area, ushort Address, ushort values)
        {
            try
            {
                if (!Client.MemoryAreaWrite(Area, Address, 1, new ushort[] { values })) return false;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public bool MemoryAreaWrite(MemoryArea Area, ushort Address, string values)
        {
            try
            {
                ushort len = (ushort)(((values.Length % 2) == 0) ? (values.Length / 2) : (values.Length == 1 ? 0 : values.Length / 2) + 1);
                ushort[] GetUshort = new ushort[len];
                GetUshort = ByteTool.OutUshort(values);
                if (!Client.MemoryAreaWrite(MemoryArea.D, Address, (ushort)(GetUshort.Length), GetUshort)) return false;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        public bool BitsAreaRead(MemoryArea Area, ushort Address, ushort Count, out bool[] values)
        {
            try
            {
                values = new bool[Count];
                if (!Client.GetBitDevice(Area, Address, Count))
                {
                    values = null;
                    return false;
                }
                for (int i = 0; i < Count; i++)
                {
                    values[i] = (i % 2 == 0) ? ((Client.Response[i / 2] >> 4) == 1 ? true : false) : ((Client.Response[i / 2] & 0x0F) == 1 ? true : false);
                }
                return true;
            }
            catch (Exception)
            {
                values = null;
                return false;
            }
        }
        public bool BitsAreaRead(MemoryArea Area, ushort Address, out bool values)
        {
            try
            {
                if (!Client.GetBitDevice(Area, Address, 1))
                {
                    values = false;
                    return false;
                }
                values = (Client.Response[0] >> 4) == 1 ? true : false;
                return true;
            }
            catch (Exception)
            {
                values = false;
                return false;
            }
        }
        public bool BitsAreaWrite(MemoryArea Area, ushort Address, ushort Count, bool[] values)
        {
            try
            {
                if (!Client.SetBitDevice(Area, Address, Count, values))
                {
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        public bool BitsAreaWrite(MemoryArea Area, ushort Address, bool values)
        {
            try
            {
                if (!Client.SetBitDevice(Area, Address, 1, new bool[] { values }))
                {
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
    public class Slmp_Enet
    {
        public TcpClient Client { get; set; }
        public NetworkStream Stream { get; set; }
        public ushort FinsDataResponseLength = 0;
        public byte[] FinsCommandDataResponse = new byte[2048];
        public byte[] FrameSendErrorNotification = new byte[]
            {
                0x00, 0x00,
                0x00, 0x00,
                0x00, 0x00,
                0x00,
                0x00, 0x00,
                0x00, 0x00
            };
        public byte[] Response
        {
            get { return FinsCommandDataResponse; }
        }
        public Slmp_Enet()
        {
            Client = null;
            Stream = null;
        }
        public bool IsConnected
        {
            get { return (Client == null) ? false : Client.Connected; }
        }
        public bool Connect(string IP, int PortNumber)
        {
            try
            {
                Client = new TcpClient();
                if (Client.Connected) return Client.Connected;
                Client.ReceiveTimeout = 2000;
                Client.SendTimeout = 2000;
                Client.Connect(IP, PortNumber);
                Stream = Client.GetStream();
            }
            catch (ArgumentNullException)
            {
                return false;
            }
            catch (SocketException)
            {
                return false;
            }
            return Client.Connected;
        }
        public void Close()
        {
            if (Client != null)
            {
                if (Client.Connected)
                {
                    Stream.Close();
                    Client.Close();
                }
                Client = null;
            }
        }
        public bool MemoryAreaRead(MemoryArea iType, ushort iAddress, ushort iSize)
        {
            try
            {
                MemoryArea type = iType;
                ushort addr = iAddress;
                var MainCommand = new List<byte>(6)
                    {
                        (byte) addr
                        , (byte) (addr >> 8)
                        , (byte) (addr >> 16)
                        , (byte) type
                        , (byte) iSize
                        , (byte) (iSize >> 8)
                    };
                byte[] SendCommand = SetCommand(0x0401, 0x0000, MainCommand.ToArray());
                return SendFrame(SendCommand);
            }
            catch (Exception)
            {
                return false;
            }
        }
        public bool MemoryAreaWrite(MemoryArea iType, ushort iAddress, ushort iSize, ushort[] iData)
        {
            try
            {
                MemoryArea type = iType;
                ushort addr = iAddress;
                var Data = new List<byte>(6)
                    {
                        (byte) addr
                      , (byte) (addr >> 8)
                      , (byte) (addr >> 16)
                      , (byte) type
                      , (byte) iSize
                      , (byte) (iSize >> 8)
                    };
                for (ushort i = 0; i < iSize; i++)
                {
                    Data.Add((byte)iData[i]);
                    Data.Add((byte)(iData[i] >> 8));
                }
                byte[] SendCommand = SetCommand(0x1401, 0x0000, Data.ToArray());
                return SendFrame(SendCommand);
            }
            catch (Exception)
            {
                return false;
            }
        }
        public bool SetBitDevice(MemoryArea Area, ushort iAddress, ushort iSize, bool[] iSetBit)
        {
            try
            {
                bool[] values = null;
                if (iSetBit.Length % 2 != 0) values = new bool[iSetBit.Length + 1];
                else values = new bool[iSetBit.Length];
                Array.Copy(iSetBit, values, iSetBit.Length);
                int lenbuff = values.Length >> 1;
                List<byte> Command = new List<byte>(6 + lenbuff)
                    {
                        (byte) iAddress
                        , (byte) (iAddress >> 8)
                        , (byte) (iAddress >> 16)
                        , (byte) Area
                        , (byte) iSize
                        , (byte) (iSize >> 8)
                    };
                for (int i = 0; i < lenbuff; i++)
                {
                    Command.Add((byte)((values[2 * i] ? 1 : 0) << 4 | (values[2 * i + 1] ? 1 : 0)));
                }
                byte[] SendCommand = SetCommand(0x1401, 0x0001, Command.ToArray());
                return SendFrame(SendCommand);
            }
            catch (Exception)
            {
                return false;
            }
        }
        public bool GetBitDevice(MemoryArea Area, ushort iAddress, ushort iSize)
        {
            try
            {
                List<byte> Command = new List<byte>(6)
                    {
                        (byte) iAddress
                        , (byte) (iAddress >> 8)
                        , (byte) (iAddress >> 16)
                        , (byte) Area
                        , (byte) iSize
                        , (byte) (iSize >> 8)
                    };
                byte[] SendCommand = SetCommand(0x0401, 0x0001, Command.ToArray());
                return SendFrame(SendCommand);
            }
            catch (Exception)
            {
                return false;
            }
        }
        public ushort ByteToUshort(byte byteLow, byte byteHigh)
        {
            ushort values = byteHigh;
            values <<= 8;
            values += Convert.ToUInt16(byteLow);
            return values;
        }
        private bool SendFrame(byte[] data) // iCommand = true ->>> Read PLC, iCommand = false ->>> Write PLC
        {
            try
            {
                Stream.Write(data, 0, data.Length);
                Stream.Flush();
                int Size = Stream.Read(FrameSendErrorNotification, 0, FrameSendErrorNotification.Length);
                if (Size < 11) return false;
                if (FrameSendErrorNotification[9] != 0 || FrameSendErrorNotification[10] != 0) return false;// Error Code
                FinsDataResponseLength = (byte)(FrameSendErrorNotification[7] | FrameSendErrorNotification[8] << 8);
                if (FinsDataResponseLength > 2)
                {
                    Stream.Read(FinsCommandDataResponse, 0, FinsDataResponseLength - 2);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        public byte[] SetCommand(uint iMainCommand, uint iSubCommand, byte[] iData)
        {
            var dataLength = (uint)(iData.Length + 6);
            var SubCommand = new List<byte>(iData.Length + 20);
            SubCommand.Add(0x50);
            SubCommand.Add(0x00);
            SubCommand.Add(0x00);
            SubCommand.Add(0xff);
            SubCommand.Add(0xff);
            SubCommand.Add(0x03);
            SubCommand.Add(0x00);
            SubCommand.Add((byte)dataLength);
            SubCommand.Add((byte)(dataLength >> 8));
            SubCommand.Add(0x10);
            SubCommand.Add(0x00);
            SubCommand.Add((byte)iMainCommand);
            SubCommand.Add((byte)(iMainCommand >> 8));
            SubCommand.Add((byte)iSubCommand);
            SubCommand.Add((byte)(iSubCommand >> 8));
            SubCommand.AddRange(iData);
            return SubCommand.ToArray();
        }
    }
    public static class ByteTool
    {
        public static ushort[] OutUshort(string s)
        {
            s += ((s.Length % 2) == 0) ? "" : "\0";
            ushort[] Ushort = new ushort[s.Length / 2];

            int index = 0;
            for (int i = 0; i < (s.Length / 2); i++)
            {
                Ushort[i] = StringToUshort(s.Substring(index, 2));
                index += 2;
            }
            return Ushort;
        }
        private static ushort StringToUshort(string s)
        {
            byte[] bytes = new byte[2];
            bytes = Encoding.ASCII.GetBytes(s);
            return (ushort)((s.Length < 2) ? (bytes[1] << 8 | 0) : (bytes[1] << 8 | bytes[0]));
        }
        private static ushort ByteToUshort(byte byteLow, byte byteHigh)
        {
            try
            {
                ushort values = byteHigh;
                values <<= 8;
                values |= byteLow;
                return values;
            }
            catch (Exception)
            {
                return 0;
            }
        }
        private static string UshortToString(ushort Ushort)
        {
            try
            {
                string pString = string.Empty;
                byte[] values = new byte[2];
                values[1] = (byte)((Ushort >> 8) & 0xFF);
                values[0] = (byte)(Ushort & 0xFF);
                return Encoding.ASCII.GetString(values).ToString();
            }
            catch (Exception)
            {
                return null;
            }
        }
        public static string ConvertToString(ushort[] Ushort, int Memory_End)
        {
            try
            {
                string result = string.Empty;
                for (int i = 0; i < Memory_End; i++)
                {
                    result += UshortToString(Ushort[i]);
                }
                return SubString(result);
            }
            catch (Exception)
            {
                return null;
            }
        }
        private static string SubString(string sz)
        {
            try
            {
                string result = string.Empty;
                for (int i = 0; i < sz.Length; i++)
                {
                    string Sub = sz.Substring(i, 1);
                    if (Sub == " " || Sub == "\0") break;
                    else result += Sub;
                }
                return result;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
    public enum MemoryArea : byte
    {
        X = 0x9C,
        Y = 0x9D,
        M = 0x90,
        D = 0xA8,
        W = 0xB4,
        L = 0x92,
        F = 0x93,
        V = 0x94,
        B = 0xA0,
        R = 0xAF
    };
}
