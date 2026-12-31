using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Ports;
using System.Reflection;
using System.Xml;
using Newtonsoft.Json;

namespace TrackAndTrace.Models
{
    
    public class S7PLCTagIn
    {
        public bool ActiveCamera { get; set; }
        public bool ActivePrinter { get; set; }
        public bool ActiveReject { get; set; }
        public bool DMR_Ready { get; set; }
        public bool NorwixReady { get; set; }
        public bool NorwixConnected { get; set; }
        public bool DMRConnected { get; set; }
        public bool ReqData { get; set; }
        public bool SetData_Ack { get; set; }
        public bool Finish { get; set; }
        public bool Tracking_Ack { get; set; }
        public bool[] Reserved { get; set; } = new bool[5];
        public int TrackingID { get; set; }
        public ushort Result { get; set; }
        public char[] ResultData { get; set; } = new char[64];
        public int TriggerDelay { get; set; }
        public int RejectDelay { get; set; }
        public int RejectTiming { get; set; }
        public char[] QRCode { get; set; } = new char[64];
        public char[] NSX { get; set; } = new char[32];
        public char[] HSD { get; set; } = new char[32];
        public char[] Item { get; set; } = new char[32];
        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int NR { get; set; }
        public int WR { get; set; }

    }
    public class S7PLCTagOut
    {
        public bool btnTrigger { get; set; }
        public bool btnPrinter { get; set; }
        public bool btnReject { get; set; }
        public bool SetTime { get; set; }
        public bool Req_DataAck { get; set; }
        public bool RstCounter { get; set; }
        public bool SetData { get; set; }
        public bool Finish_Ack { get; set; }
        public bool Tracking { get; set; }
        public bool SetUserData_Ack { get; set; }
        public bool[] Reserved { get; set; } = new bool[6];
        public ushort JobID { get; set; }
        public ushort Result { get; set; }
        public int TriggerDelay { get; set; }
        public int RejectDelay { get; set; }
        public int RejectTiming { get; set; }
        public char[] QRCode { get; set; } = new char[64];
        public char[] NSX { get; set; } = new char[32];
        public char[] HSD { get; set; } = new char[32];
        public char[] Item { get; set; } = new char[32];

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
