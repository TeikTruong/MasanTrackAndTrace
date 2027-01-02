using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TrackAndTrace.Models;
using static System.Windows.Forms.AxHost;

namespace TrackAndTrace.UserControls
{
    public partial class DeviceConnectionControl : UserControl
    {
        private DeviceStatus _deviceStatus = DeviceStatus.Disconnected;
        private string _deviceName = string.Empty;
        public DeviceConnectionControl()
        {
            InitializeComponent();
        }
        public DeviceStatus DeviceStatus
        {
            get { return _deviceStatus; }
            set
            {
                _deviceStatus = value;
                UpdateUI();
            }
        }
        public string DeviceName
        {
            get { return _deviceName; }
            set
            {
                _deviceName = value;
                UpdateUI();
            }
        }
        private void UpdateUI()
        {
            switch (DeviceStatus)
            {
                case DeviceStatus.Disconnected:
                    lblStatus.Text = $"🔴 {DeviceName} IS DISCONNECTED";
                    lblStatus.ForeColor = Color.Crimson;
                    pnSts.BorderColor = Color.Crimson;
                    //pnSts.ShadowDecoration.Color = Color.Green;
                    break;
                case DeviceStatus.Connected:
                    lblStatus.Text = $"🔴 {DeviceName} IS CONNECTED";
                    lblStatus.ForeColor = Color.FromArgb(106, 176, 35);
                    pnSts.BorderColor = Color.Green;
                    //pnSts.ShadowDecoration.Color = Color.Crimson;
                    break;
                
            }
            Invalidate();
        }

    }
}
