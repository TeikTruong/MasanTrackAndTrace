using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using Cognex.DataMan.SDK;
using Cognex.DataMan.SDK.Utils;
using HslCommunication.Algorithms.ConnectPool;
using TrackAndTrace.Helpers;
using static Guna.UI2.HtmlRenderer.Adapters.RGraphicsPath;

namespace TrackAndTrace
{
    public partial class frmDataman : Form
    {
        #region initialize DataMan SDK
        private CancellationTokenSource cts = new CancellationTokenSource();
        private DataManSystem _system;
        private ISystemConnector _connector;
        private ResultCollector _results;
        private SynchronizationContext _syncContext = null;
        private object _currentResultInfoSyncLock = new object();
        #endregion
        public frmDataman()
        {
            InitializeComponent();
        }
        #region Connect DataMan SDK
        private bool _DMRisConnected = false;
        private async Task ConnectDataManSDK()
        {
            while (!_DMRisConnected)
            {
                try
                {
                    IPAddress ip = IPAddress.Parse(ConfigLoader.Load().IP_Camera);
                    int port = 23;
                    EthSystemConnector conn = new EthSystemConnector(ip, port);
                    conn.UserName = "admin"; // Replace with your username
                    conn.Password = ""; // Replace with your password
                    _connector = conn;

                    _system = new DataManSystem(_connector);
                    _system.DefaultTimeout = 5000;
                    // Subscribe to events that are signalled when the system is connected / disconnected.
                    _system.SystemConnected += new SystemConnectedHandler(OnSystemConnected);
                    _system.SystemDisconnected += new SystemDisconnectedHandler(OnSystemDisconnected);
                    _system.SystemWentOnline += new SystemWentOnlineHandler(OnSystemWentOnline);
                    _system.SystemWentOffline += new SystemWentOfflineHandler(OnSystemWentOffline);
                    _system.KeepAliveResponseMissed += new KeepAliveResponseMissedHandler(OnKeepAliveResponseMissed);
                    _system.BinaryDataTransferProgress += new BinaryDataTransferProgressHandler(OnBinaryDataTransferProgress);
                    _system.OffProtocolByteReceived += new OffProtocolByteReceivedHandler(OffProtocolByteReceived);
                    _system.AutomaticResponseArrived += new AutomaticResponseArrivedHandler(AutomaticResponseArrived);

                    // Subscribe to events that are signalled when the device sends auto-responses.
                    ResultTypes requested_result_types = ResultTypes.ReadXml | ResultTypes.Image | ResultTypes.ImageGraphics;
                    _results = new ResultCollector(_system, requested_result_types);
                    _results.ComplexResultCompleted += Results_ComplexResultCompleted;
                    _results.SimpleResultDropped += Results_SimpleResultDropped;

                    //_system.SetKeepAliveOptions(cbEnableKeepAlive.Checked, 3000, 1000);

                    _system.Connect();
                    _DMRisConnected = true;
                    try
                    {
                        _system.SetResultTypes(requested_result_types);
                        _system.SetKeepAliveOptions(true, 3000, 1000);
                    }
                    catch
                    { }
                }
                catch (Exception ex)
                {
                    CleanupConnection();
                  
                    await Task.Delay(500); // Wait before retrying connection
                }
            }
        }
        private void Results_ComplexResultCompleted(object sender, ComplexResult e)
        {
            _syncContext.Post(
                delegate
                {
                    ShowResult(e);
                },
                null);
        }

        private void Results_SimpleResultDropped(object sender, SimpleResult e)
        {
            _syncContext.Post(
                delegate
                {
                    //ReportDroppedResult(e);
                },
                null);
        }
        #region Device Events

        private void OnSystemConnected(object sender, EventArgs args)
        {
            _syncContext.Post(
                delegate
                {
                    //stsDMR.FillColor = Color.FromArgb(106, 176, 35);
                    //lblStsDMR.Text = "DMR is connected";
                    //Do something with the system nnected event
                },
                null);
            _DMRisConnected = true;
            //Update_ControlPanel();
        }

        private async void OnSystemDisconnected(object sender, EventArgs args)
        {
            // Update UI synchronously on the UI thread
            _syncContext.Post(_ =>
            {
                //stsDMR.FillColor = Color.FromArgb(215, 0, 0);
                //lblStsDMR.Text = "DMR is disconnected";
                //AddListItem("System disconnected");
            }, null);
            _DMRisConnected = false;
            //Update_ControlPanel();
            // Perform async reconnect outside the UI update
            CleanupConnection();
            await ConnectDataManSDK();
            // Additional logic for reconnecting can go here
        }

        private async void OnKeepAliveResponseMissed(object sender, EventArgs args)
        {
            _syncContext.Post(
                delegate
                {
                    //AddLog("KeepAliveResponseMissed", "Keep alive response missed, system may be offline or unreachable.", false);
                    //stsDMR.FillColor = Color.FromArgb(215, 0, 0);
                    //lblStsDMR.Text = "DMR is disconnected";
                },
                null);
            _DMRisConnected = false;
            //Update_ControlPanel();
            // Perform async reconnect outside the UI update
            CleanupConnection();
            await ConnectDataManSDK();
        }

        private void OnSystemWentOnline(object sender, EventArgs args)
        {
            _syncContext.Post(
                delegate
                {
                    //AddListItem("System went online");
                },
                null);
        }

        private void OnSystemWentOffline(object sender, EventArgs args)
        {
            _syncContext.Post(
                delegate
                {
                    //AddListItem("System went offline");
                },
                null);
        }

        private void OnBinaryDataTransferProgress(object sender, BinaryDataTransferProgressEventArgs args)
        {
            //Log("OnBinaryDataTransferProgress", string.Format("{0}: {1}% of {2} bytes (Type={3}, Id={4})", args.Direction == TransferDirection.Incoming ? "Receiving" : "Sending", args.TotalDataSize > 0 ? (int)(100 * (args.BytesTransferred / (double)args.TotalDataSize)) : -1, args.TotalDataSize, args.ResultType.ToString(), args.ResponseId));
        }

        private void OffProtocolByteReceived(object sender, OffProtocolByteReceivedEventArgs args)
        {
            //Log("OffProtocolByteReceived", string.Format("{0}", (char)args.Byte));
        }

        private void AutomaticResponseArrived(object sender, AutomaticResponseArrivedEventArgs args)
        {
            //Log("AutomaticResponseArrived", string.Format("Type={0}, Id={1}, Data={2} bytes", args.DataType.ToString(), args.ResponseId, args.Data != null ? args.Data.Length : 0));
            _syncContext.Post(delegate
            {


            }, null);
        }
        private void Log(string function, string message)
        {
            
        }

        #endregion
        #region Auxiliary Methods

        private void CleanupConnection()
        {
            if (null != _system)
            {
                _system.SystemConnected -= OnSystemConnected;
                _system.SystemDisconnected -= OnSystemDisconnected;
                _system.SystemWentOnline -= OnSystemWentOnline;
                _system.SystemWentOffline -= OnSystemWentOffline;
                _system.KeepAliveResponseMissed -= OnKeepAliveResponseMissed;
                _system.BinaryDataTransferProgress -= OnBinaryDataTransferProgress;
                _system.OffProtocolByteReceived -= OffProtocolByteReceived;
                _system.AutomaticResponseArrived -= AutomaticResponseArrived;
            }

            _connector = null;
            _system = null;
        }

        private void OnLiveImageArrived(IAsyncResult result)
        {
            try
            {
                Image image = _system.EndGetLiveImage(result);

                _syncContext.Post(
                    delegate
                    {
                        //    Size image_size = Gui.FitImageInControl(image.Size, pictureBox3.Size);
                        //    Image fitted_image = Gui.ResizeImageToBitmap(image, image_size);
                        //    pictureBox3.Image = fitted_image;
                        //    pictureBox3.Invalidate();
                        //    //if (cbLiveDisplay.Checked)
                        //    //{
                        //    _system.BeginGetLiveImage(
                        //        ImageFormat.jpeg,
                        //        ImageSize.Sixteenth,
                        //        ImageQuality.Medium,
                        //        OnLiveImageArrived,
                        //        null);
                        //    //}
                    },
                null);
            }
            catch
            {
            }
        }

        private string GetReadStringFromResultXml(string resultXml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();

                doc.LoadXml(resultXml);

                XmlNode full_string_node = doc.SelectSingleNode("result/general/full_string");

                if (full_string_node != null && _system != null && _system.State == Cognex.DataMan.SDK.ConnectionState.Connected)
                {
                    XmlAttribute encoding = full_string_node.Attributes["encoding"];
                    if (encoding != null && encoding.InnerText == "base64")
                    {
                        if (!string.IsNullOrEmpty(full_string_node.InnerText))
                        {
                            byte[] code = Convert.FromBase64String(full_string_node.InnerText);
                            return _system.Encoding.GetString(code, 0, code.Length);
                        }
                        else
                        {
                            return "";
                        }
                    }

                    return full_string_node.InnerText;
                }
            }
            catch
            {
            }

            return "";
        }

        private void ShowResult(ComplexResult complexResult)
        {
            List<Image> images = new List<Image>();
            List<string> image_graphics = new List<string>();
            string read_result = null;
            int result_id = -1;
            ResultTypes collected_results = ResultTypes.None;

            // Take a reference or copy values from the locked result info object. This is done
            // so that the lock is used only for a short period of time.
            lock (_currentResultInfoSyncLock)
            {
                foreach (var simple_result in complexResult.SimpleResults)
                {
                    collected_results |= simple_result.Id.Type;

                    switch (simple_result.Id.Type)
                    {
                        case ResultTypes.Image:
                            Image image = ImageArrivedEventArgs.GetImageFromImageBytes(simple_result.Data);
                            if (image != null)
                                images.Add(image);
                            break;

                        case ResultTypes.ImageGraphics:
                            image_graphics.Add(simple_result.GetDataAsString());
                            break;

                        case ResultTypes.ReadXml:
                            read_result = GetReadStringFromResultXml(simple_result.GetDataAsString());
                            result_id = simple_result.Id.Id;
                            break;

                        case ResultTypes.ReadString:
                            read_result = simple_result.GetDataAsString();
                            result_id = simple_result.Id.Id;
                            break;

                    }
                }
            }

            //AddListItem(string.Format("Complex result arrived: resultId = {0}, read result = {1}", result_id, read_result));
            //Log("Complex result contains", string.Format("{0}", collected_results.ToString()));

            if (images.Count > 0)
            {
                Image first_image = images[0];

                Size image_size = Gui.FitImageInControl(first_image.Size, picResultImage.Size);
                Image fitted_image = Gui.ResizeImageToBitmap(first_image, image_size);

                if (image_graphics.Count > 0)
                {
                    using (Graphics g = Graphics.FromImage(fitted_image))
                    {
                        Rectangle codeBounds = new Rectangle(0, 0, image_size.Width, image_size.Height);
                        foreach (var graphics in image_graphics)
                        {
                            ResultGraphics rg = GraphicsResultParser.Parse(graphics, codeBounds);
                            ResultGraphicsRenderer.PaintResults(g, rg);

                        }
                    }
                }

                // Marshal về UI thread và gán
                if (picResultImage.Image != null)
                {
                    var image = picResultImage.Image;
                    picResultImage.Image = null;
                    image.Dispose();
                }

                picResultImage.Image = fitted_image;
                picResultImage.Invalidate();

            }

            if (read_result == null) return;

        }

        #endregion

        #endregion

        private void frmDataman_Load(object sender, EventArgs e)
        {
            _syncContext = SynchronizationContext.Current;
            Task.Run(() => ConnectDataManSDK());
        }
    }
}
