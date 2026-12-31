using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using HslCommunication;
using HslCommunication.ModBus;
using HslCommunication.Profinet.Melsec;
using HslCommunication.Profinet.Siemens;
using TrackAndTrace.Helpers;
using TrackAndTrace.Models;


namespace TrackAndTrace
{
    public partial class frmMain : Form
    {
        public string sqlName;
        public Config config = new Config();
        private int _startTicks;
        private bool ws_isConnected = false, IS_Connected = false, b_fistcycle = true, b_ChangeRef = false, b_UpdateResult = false, b_SetJob = false, last_Req = false;
        private bool ws_isReconnecting = false, s7_IsConnect = false;
        private bool b_ChangeTime = false;
        private SiemensS7Net plc;

        private Task _worker;
        private S7PLCTagIn s7_Status = new S7PLCTagIn();
        private S7PLCTagOut s7_Control = new S7PLCTagOut();
        private CancellationTokenSource cts = new CancellationTokenSource();
        public VirtualKeyboardForm keyboardForm = new VirtualKeyboardForm();
        private readonly object _lock = new object();
        private Stopwatch Stopwatch = new Stopwatch();
        private readonly ConcurrentQueue<(DateTime Timestamp, string RefStr, string ReadStr, string inspectname)> resultQueue = new ConcurrentQueue<(DateTime, string, string,  string)>();
        private RunningInfor infor = new RunningInfor();
        public frmMain()
        {
            ConfigLoader.CreateDefault();
            InitializeComponent();
            config = ConfigLoader.Load();
            InitializeTabs();
            InitializaDMR();
        }

        #region Tabcontrol
        private void InitializeTabs()
        {

            List<Guna2Button> buttons = new List<Guna2Button> { btnHome, btnMain, btnFIlmStrip, btnMasterData, btnAlarmView };
            //home page
            btnHome.Click += (s, e) => SwitchTabAndUpdateButton(tabControl1, tabPage1, buttons, btnHome);
            //main page
            btnMain.Click += (s, e) => SwitchTabAndUpdateButton(tabControl1, tabPage2, buttons, btnMain);
            //setting page
            btnFIlmStrip.Click += (s, e) => { SwitchTabAndUpdateButton(tabControl1, tabPage6, buttons, btnFIlmStrip); };
            // config camera page
            btnMasterData.Click += (s, e) => { SwitchTabAndUpdateButton(tabControl1, tabPage4, buttons, btnMasterData); LoadMasterData(); };
            btnAlarmView.Click += (s, e) => SwitchTabAndUpdateButton(tabControl1, tabPage5, buttons, btnAlarmView);
            btnMain.PerformClick();
        }
        private void SwitchTabAndUpdateButton(TabControl tabControl, TabPage targetTab, List<Guna2Button> buttons, Guna2Button clickedButton)
        {
            // Chuyển TabPage
            tabControl.SelectedTab = targetTab;

            foreach (var btn in buttons)
            {
                if (btn == clickedButton)
                {
                    lblTitle.Text = btn.Text + " Page"; // Update the title label with the button text
                    btn.Checked = true; // Set the clicked button as checked
                }
                else
                {
                    btn.Checked = false; // Uncheck all other buttons
                }

            }
        }
        #endregion

        private async void frmMain_Load(object sender, EventArgs e)
        {
            
            CleanupHelper.DeleteOldItems(config.ImagePath, 7);
            sqlName = config.LocalDB;
            lblUser.Text = "Operator - System";
            //AddLog("Start up", "Application is Start Up");
            _ = ConnectS7();
            _ = S7WorkerLoop(cts.Token);
            _ = UpdateUI(cts.Token);
            //ccbProdName_DropDown(sender, e);
            //ccbProdName.SelectedIndex = 0;
        }
        #region Page Main
        private void InitializaDMR()
        {
            var frm = new frmDataman()
            {
                TopLevel = false,
                Dock = DockStyle.Fill,
            };
            pnPicImage.Controls.Add(frm);
            frm.Show();
        }
       
        
        private async Task UpdateUI(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                if (!this.IsHandleCreated || this.IsDisposed)
                    break;
                this.BeginInvoke(new Action(() =>
                {
                    
                    SetConnectUI(icPLC, lblStsPLC, s7_IsConnect, "PLC is connected", "PLC is disconnected");
                    //icOnline.IconLeft = CogInput.Online ? circlegreen : circleorange;
                    //icOnline.Text = CogInput.Online ? "Vision is Online" : "Vision is Offline";
                    ChangeStatusButton(btnActiveCamera, s7_Status.ActiveCamera);
                    //ChangeStatusButton(btnActiveReject, s7_Status.ActiveReject);
                   

                    lblTotal.Text = s7_Status.Total.ToString(); lblPass.Text = s7_Status.Pass.ToString(); lblFailures.Text = s7_Status.Fail.ToString();
                   // string refstr = ConvertUshortToString(s7_Status.RefString);
                    //txtRefData.Text = refstr;
                    lblprocesstime.Text = processtime.ToString("0.00") + " ms";
                    if (s7_Status.Total > 0)
                    { 
                        var ratio = (double)s7_Status.Pass / s7_Status.Total * 100;
                        lblRatio.Text = ratio.ToString("0.00") + " %";
                    }else lblRatio.Text = "0.00 %";
                    if (!b_ChangeTime)
                    {
                        txtDelayCamera.Text = s7_Status.TriggerDelay.ToString();
                        //txtRejectDelay.Text = s7_Status.RejetDelay.ToString();
                        //txtTimingReject.Text = s7_Status.RejectTiming.ToString();
                    }

                    while (resultQueue.TryDequeue(out var result))
                    {
                        lblStsResult.Text = result.inspectname; lblStsResult.ForeColor = result.inspectname == "Pass" ? Color.FromArgb(106, 176, 35) : Color.FromArgb(220, 20, 60);
                        picStsResult.Image = result.inspectname == "Pass" ? Properties.Resources.check_circle : Properties.Resources.circle_xmark;
                        lblResultData.Text = result.ReadStr;
                        pnStsResult.BorderColor = (result.inspectname == "Pass" ? Color.FromArgb(106, 176, 35) : Color.FromArgb(220, 20, 60));
                        // Lưu kết quả vào database
                        //using (var con = new SqlConnection(config.LocalDB))
                        //using (var cmd = new SqlCommand("INSERT INTO RecorData (dateTime, productCode, productName, jobId, referenceData, resultData, resultStatus) VALUES (@datetime, @proCode, @prodName, @jobid, @ref_data, @res_data, @status)", con))
                        //{
                        //    cmd.Parameters.AddWithValue("@datetime", result.Timestamp);
                        //    cmd.Parameters.AddWithValue("@prodCode", infor.prodCode); // Thay bằng tên sản phẩm thực tế nếu có
                        //    cmd.Parameters.AddWithValue("@prodName", infor.prodName); // Thay bằng form thực tế nếu có
                        //    cmd.Parameters.AddWithValue("@jobid", fx5_Status.JobID);
                        //    cmd.Parameters.AddWithValue("@ref_data", result.RefStr);
                        //    cmd.Parameters.AddWithValue("@res_data", result.ReadStr);
                        //    cmd.Parameters.AddWithValue("@status", result.inspectname);
                        //    try
                        //    {
                        //        con.Open();
                        //        cmd.ExecuteNonQuery();
                        //    }
                        //    catch (Exception ex)
                        //    {
                        //        AddLog(refstr, "Failed to save record: " + ex.Message, false);
                        //    }
                        //}
                        //if (result.inspectname != "Pass") AddLog("Result: " + result.inspectname, $"Ref: {result.RefStr} - Read: {result.ReadStr}", false);
                    }
                }));
                await Task.Delay(100, token);
            }
        }

        private OperateResult ConnectS7()
        {
            plc?.ConnectClose();
            plc = new SiemensS7Net(SiemensPLCS.S1200, config.IpPLC);
            var result = plc.ConnectServer();
            if (result.IsSuccess) s7_IsConnect = true;
            else s7_IsConnect = false;
            return result;
        }
        private async Task S7WorkerLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                processtime = Stopwatch.Elapsed.TotalMilliseconds;
                Stopwatch.Restart();
                try
                {
                    if (!s7_IsConnect)
                    {
                        var result = ConnectS7();
                        if (!result.IsSuccess)
                        {
                            s7_IsConnect = false;
                            await Task.Delay(3000, token).ConfigureAwait(false);
                            Stopwatch.Stop();
                            continue;
                        }
                        await Task.Delay(1000, token).ConfigureAwait(false);
                    }

                    byte[] wr_data;
                    lock(_lock)
                    {
                        wr_data = DataMapper.TargetToArrayByte(s7_Control, 178);
                    }
                    var wr = plc.Write("DB2.DBB264", wr_data);
                    if (wr.IsSuccess) s7_IsConnect = true;
                    else if (wr.ErrorCode < 0) s7_IsConnect = false;
                    var rd_data = plc.Read("DB2.DBB0", 264);
                    if (rd_data.IsSuccess)
                    {
                        DataMapper.ArrayByteToTarget(s7_Status, rd_data.Content);
                        s7_IsConnect = true;
                    }
                    else if (rd_data.ErrorCode < 0) s7_IsConnect = false;
                    //if (s7_Status.ResultValid && !b_UpdateResult)
                    //{
                    //    string ReadString = ConvertUshortToString(s7_Status.ReadString);
                    //    string RefString = ConvertUshortToString(s7_Status.RefString);
                        
                    //    string inspecname = "Unk";
                    //    switch (s7_Status.Result)
                    //    {
                    //        case 1:
                    //            inspecname = "Pass";
                    //            break;
                    //        case 2:
                    //            inspecname = "Fail";
                    //            break;
                    //        case 4:
                    //            inspecname = "Fail";
                    //            break;
                    //        default:
                    //            inspecname = "Unk";
                    //            break;
                    //    }
                    //    resultQueue.Enqueue((DateTime.Now, RefString, ReadString, inspecname));
                    //}
                    //b_UpdateResult = s7_Status.ResultValid;
                    //s7_Control.ResultValidAck = s7_Status.ResultValid;

                }
                catch (Exception ex)
                {
                    s7_IsConnect = false;
                }

                await Task.Delay(10, token).ConfigureAwait(false);
                Stopwatch.Stop();
                
            }
        }
        private double processtime = 0;
        private void ChangeStatusButton(object sender, bool status)
        {
            if (sender is Guna2Button button)
            {
                button.FillColor = status ? Color.FromArgb(106, 176, 35) : Color.Crimson;
                button.Text = status ? "ON" : "OFF";
            }
        }
        private void SetConnectUI(Guna2CircleButton ic, Label Text, bool status, string onStatus, string offStatus)
        {
            ic.FillColor = status ? Color.FromArgb(106, 176, 35) : Color.FromArgb(215, 0, 0);
            Text.Text = status ? onStatus : offStatus;
            //Update_ControlPanel();
        }

        private async void btnActiveCamera_Click(object sender, EventArgs e)
        {
            s7_Control.btnTrigger = true;
            await Task.Delay(100); // Đợi một chút để đảm bảo TriggerEnable được gửi đi
            s7_Control.btnTrigger = false;
        }
        private async void btnActiveReject_Click(object sender, EventArgs e)
        {
            s7_Control.btnReject = true;
            await Task.Delay(100); // Đợi một chút để đảm bảo ActiveReject được gửi đi
            s7_Control.btnReject = false;
        }

        private async void btnReset_Click(object sender, EventArgs e)
        {
            s7_Control.RstCounter = true;
            await Task.Delay(100); // Đợi một chút để đảm bảo RstCounter được gửi đi
            s7_Control.RstCounter = false;
        }


        private void btnExit_Click(object sender, EventArgs e)
        {
            if (!(MessageBox.Show("Are you sure you want to exit?", "Exit Confirmation", MessageBoxButtons.OKCancel) == DialogResult.OK))
            {
                return;
            }
            //if (!(CusMessagaBox.Show("Are you sure you want to exit?", "Exit Confirmation") == DialogResult.OK))
            //{
            //    return;
            //}
            AddLog("Shutdown", "Application is Shutdown");
            cts.Cancel();
            Application.Exit();
        }


        private void txtDelayCamera_KeyPress(object sender, KeyPressEventArgs e)
        {
            b_ChangeTime = true;
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && (e.KeyChar != '.'))
            {
                e.Handled = true;
            }

            if ((e.KeyChar == '.') && ((sender as TextBox).Text.IndexOf('.') > -1))
            {
                e.Handled = true;
            }
        }
        private async void btnApply_Click(object sender, EventArgs e)
        {
            int delayTrigger, delayReject, timingPusher;
            if (!int.TryParse(txtDelayCamera.Text, out delayTrigger) || !int.TryParse(txtRejectDelay.Text, out delayReject) || !int.TryParse(txtTimingReject.Text, out timingPusher)) return;
            s7_Control.TriggerDelay = delayTrigger;
            s7_Control.RejectDelay = delayReject;
            s7_Control.RejectTiming = timingPusher;
            s7_Control.SetTime = true;
            await Task.Delay(100);
            s7_Control.SetTime = false;
            b_ChangeTime = false;
        }
        private void txtDelayCamera_Enter(object sender, EventArgs e)
        {
            ShowKeyboardForControl(sender as Control);
        }
        #endregion
       

        private Thread t1;
        private void btnReport_Click(object sender, EventArgs e)
        {
            t1 = new Thread(() =>
            {
                try
                {
                    Application.Run(new frmReport());
                }
                catch (Exception ex)
                {
                    AddLog("Error", "Failed to open report form: " + ex.Message, false);
                }
            });
            t1.ApartmentState = ApartmentState.STA; // Set the thread to single-threaded apartment state
            t1.Start();
        }
        #region //Setup Virtual Keyboard
        private void TextBox_DoubleClick(object sender, EventArgs e)
        {
            ShowKeyboardForControl(sender as Control);
        }


        public void ShowKeyboardForControl(Control control)
        {
            if (control == null) return;

            // Recreate the keyboard form if it was disposed
            if (keyboardForm == null || keyboardForm.IsDisposed)
                keyboardForm = new VirtualKeyboardForm();
            if (keyboardForm.TargetControl != null && keyboardForm.TargetControl != control)
            {
                keyboardForm.TargetControl = null;
            }
            keyboardForm.TargetControl = control;

            control.Focus();
            var form = this.FindForm();
            int x = form.Left + (form.Width - keyboardForm.Width) / 2;
            int y = form.Top + (form.Height - keyboardForm.Height);

            // Hiện keyboard nếu chưa hiện
            if (!keyboardForm.Visible)
            {
                keyboardForm.StartPosition = FormStartPosition.Manual;
                keyboardForm.Location = new Point(
                    x, y
                );
                keyboardForm.Show(this);
            }
        }
        #endregion
        #region Page Master Data
        public void LoadMasterData()
        {
            dgvMasterData.Rows.Clear();
            using (var con = new SqlConnection(config.LocalDB))
            using (var cm = new SqlCommand("SELECT * FROM MasterData", con))
            {
                try
                {
                    con.Open();
                    using (SqlDataReader dr = cm.ExecuteReader())
                    {
                        if (!dr.HasRows) return;
                        int i = 1;
                        while (dr.Read())
                        {

                            int rowIndex = dgvMasterData.Rows.Add();
                            DataGridViewRow row = dgvMasterData.Rows[rowIndex];

                            // Gán dữ liệu từ cột 2 trở đi, bỏ qua cột 0 và 1 (ảnh + icon)
                            row.Cells[0].Value = i;
                            row.Cells[1].Value = dr["productCode"] as string ?? "";
                            row.Cells[2].Value = dr["productName"] as string ?? "";
                            row.Cells[3].Value = dr["jobId"] != DBNull.Value ? Convert.ToInt32(dr["jobId"]) : 0;
                            row.Cells[4].Value = dr["jobName"] as string ?? "";
                           
                            i++;
                        }
                    }
                }
                catch (Exception ex)
                {

                }
            }
        }
        private void dgvMasterData_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return; // Ignore header clicks
            var row = dgvMasterData.Rows[e.RowIndex];
            txtMDProdCode.Text = dgvMasterData.Rows[e.RowIndex].Cells[1].Value?.ToString();
            txtMDProdName.Text = dgvMasterData.Rows[e.RowIndex].Cells[2].Value?.ToString();
            txtMDJobID.Text = dgvMasterData.Rows[e.RowIndex].Cells[3].Value?.ToString();
            txtMDJobname.Text = dgvMasterData.Rows[e.RowIndex].Cells[4].Value?.ToString();
        }
    
        private void btnMDAdd_Click(object sender, EventArgs e)
        {
            try
            {
                // Kiểm tra dữ liệu đầu vào
                if (string.IsNullOrWhiteSpace(txtMDProdCode.Text))
                {
                    MessageBox.Show("Vui lòng nhập tên sản phẩm.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (SqlConnection con = new SqlConnection(sqlName))
                using (SqlCommand cm = new SqlCommand("INSERT INTO MasterData (productCode, productName, jobId, jobName) VALUES (@prodCode,@prodName, @jobid, @jobname)", con))
                {
                    cm.Parameters.AddWithValue("@prodCode", txtMDProdCode.Text.Trim());
                    cm.Parameters.AddWithValue("@prodName", txtMDProdName.Text.Trim());
                    cm.Parameters.AddWithValue("@jobid", int.TryParse(txtMDJobID.Text.Trim(), out int jobId) ? jobId : (object)DBNull.Value);
                    cm.Parameters.AddWithValue("@jobname", txtMDJobname.Text.Trim());
                   
                    con.Open();
                    int rowsInserted = cm.ExecuteNonQuery();

                    if (rowsInserted > 0)
                    {
                        MessageBox.Show("Thêm dữ liệu thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadMasterData();
                        //UpdateCCB();
                    }
                    else
                    {
                        MessageBox.Show("Thêm dữ liệu thất bại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch(Exception ex)
            {
                MessageBox.Show("Error adding data: " + ex.Message);
            }
        }

        private void btnMDEdit_Click(object sender, EventArgs e)
        {
            if (txtMDProdCode.Text == "") return;
            if (MessageBox.Show("Bạn có muốn cập nhật thông số không?", "Chỉnh sữa thông số!", MessageBoxButtons.YesNo,MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    int jobId = int.TryParse(txtMDJobID.Text.Trim(), out int jid) ? jid : 0;
                    
                    using (SqlConnection con = new SqlConnection(sqlName))
                    using (SqlCommand cm = new SqlCommand("UPDATE MasterData SET productName=@prodName, jobId=@jobid, jobName=@jobname WHERE productCode=@prodCode", con))
                    {
                        cm.Parameters.AddWithValue("@prodName", txtMDProdName.Text.Trim());
                        cm.Parameters.AddWithValue("@prodCode", txtMDProdCode.Text.Trim());
                        cm.Parameters.AddWithValue("@jobid", jobId);
                        cm.Parameters.AddWithValue("@jobname", txtMDJobname.Text.Trim());

                        con.Open();
                        int rowsUpdated = cm.ExecuteNonQuery();
                        if (rowsUpdated > 0)
                        {
                            MessageBox.Show("Cập nhật dữ liệu thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadMasterData();
                            ClearAll();
                            //UpdateCCB();
                        }
                        else
                        {
                            MessageBox.Show("Cập nhật dữ liệu thất bại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error updating data: " + ex.Message);
                }
            }    
        }

        private void txtMDDelete_Click(object sender, EventArgs e)
        {
            if (txtMDProdCode.Text == "") return;
            if (MessageBox.Show("Bạn có muốn xóa sản phẩm này không?", "Xóa sản phẩm!", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection con = new SqlConnection(sqlName))
                    using (SqlCommand cm = new SqlCommand("DELETE FROM MasterData WHERE productCode=@productName", con))
                    {
                        cm.Parameters.AddWithValue("@productName", txtMDProdCode.Text.Trim());
                        con.Open();
                        int rowsDeleted = cm.ExecuteNonQuery();
                        if (rowsDeleted > 0)
                        {
                            MessageBox.Show("Xóa dữ liệu thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadMasterData();
                            ClearAll();
                            //UpdateCCB();
                        }
                        else
                        {
                            MessageBox.Show("Xóa dữ liệu thất bại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error deleting data: " + ex.Message);
                }
            }
        }
        private void ClearAll()
        {
            txtMDProdCode.Clear();
            txtMDProdName.Clear();
            txtMDJobID.Clear();
            txtMDJobname.Clear();

        }
        private void UpdateCCB()
        {
            using (SqlConnection con = new SqlConnection(sqlName))
            using (SqlCommand cm = new SqlCommand("Select Distinct productCode from MasterData", con))
            {
                try
                {
                    con.Open();
                    using (SqlDataReader dr = cm.ExecuteReader())
                    {
                        if (!dr.HasRows) return;
                        List<string> products = new List<string>();
                        while (dr.Read())
                        {
                            products.Add(dr["productCode"].ToString());
                        }
                        ccbProdName.Items.Clear();
                        ccbProdName.Items.AddRange(products.ToArray());
                        //module.cbbRole.Items.Clear();
                        //module.cbbRole.Items.AddRange(products.ToArray());
                    }
                }
                catch (Exception ex)
                {
                }
            }
        }
        private DataTable CreateDataTableFromDataGridView(Guna2DataGridView dataGridView)
        {
            DataTable dataTable = new DataTable();

            // Thêm các cột vào DataTable
            foreach (DataGridViewColumn column in dataGridView.Columns)
            {
                if (column.Visible) // Chỉ thêm cột hiển thị
                {
                    dataTable.Columns.Add(column.Name, column.ValueType ?? typeof(string));
                }
            }

            // Thêm các hàng vào DataTable
            foreach (DataGridViewRow row in dataGridView.Rows)
            {
                if (!row.IsNewRow) // Bỏ qua dòng trống
                {
                    DataRow dataRow = dataTable.NewRow();
                    foreach (DataGridViewColumn column in dataGridView.Columns)
                    {
                        if (column.Visible) // Chỉ lấy dữ liệu từ các cột hiển thị
                        {
                            dataRow[column.Name] = row.Cells[column.Index].Value ?? DBNull.Value;
                        }
                    }
                    dataTable.Rows.Add(dataRow);
                }
            }

            return dataTable;
        }
        #endregion
        #region Page User Manager
        public void LoadUser()
        {
            dgvUser.Rows.Clear();
            //using (SqlConnection con = new SqlConnection(sqlName))
            //using (SqlCommand cm = new SqlCommand("SELECT * FROM Users where role != 'admin'", con))
            //{
            //    try
            //    {
            //        con.Open();
            //        using (SqlDataReader dr = cm.ExecuteReader())
            //        {
            //            if (!dr.HasRows) return;
            //            int i = 1;
            //            while (dr.Read())
            //            {

            //                int rowIndex = dgvUser.Rows.Add();
            //                DataGridViewRow row = dgvUser.Rows[rowIndex];

            //                // Gán dữ liệu từ cột 2 trở đi, bỏ qua cột 0 và 1 (ảnh + icon)
            //                row.Cells[2].Value = i;
            //                row.Cells[3].Value = dr["username"].ToString();
            //                row.Cells[4].Value = dr["password"].ToString();
            //                row.Cells[5].Value = dr["fullname"].ToString();
            //                row.Cells[6].Value = dr["userid"].ToString();
            //                row.Cells[7].Value = dr["role"].ToString();
            //                i++;
            //            }
            //        }
            //    }
            //    catch (Exception ex)
            //    {

            //    }
            //}
        }
        private void dgvUser_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string colName = dgvUser.Columns[e.ColumnIndex].HeaderText;
            if (colName == "Edit")
            {
                UserModuleForm module = new UserModuleForm();
                module.txtUsername.Text = dgvUser.Rows[e.RowIndex].Cells[3].Value.ToString();
                module.txtPass.Text = dgvUser.Rows[e.RowIndex].Cells[4].Value.ToString();
                module.txtFullname.Text = dgvUser.Rows[e.RowIndex].Cells[5].Value.ToString();
                var userid = dgvUser.Rows[e.RowIndex].Cells[6].Value.ToString();
                //if (module.cbbRole.Items.Contains(userid))
                //    module.cbbRole.SelectedIndex = module.cbbRole.Items.IndexOf(userid);
                module.cbbRole.SelectedItem = dgvUser.Rows[e.RowIndex].Cells[6].Value.ToString() + " - " + dgvUser.Rows[e.RowIndex].Cells[7].Value.ToString();
                module.btnSave.Enabled = false;
                module.btnUpdate.Enabled = true;
                module.btnDelete.Enabled = false;
                module.txtUsername.Enabled = false;
                module.Show(this);
            }
            else if (colName == "Delete")
            {
                if (MessageBox.Show("Do you wanna delete this record", "Delete Comfirm", MessageBoxButtons.OKCancel) == DialogResult.OK)
                {
                    //string username = dgvUser.Rows[e.RowIndex].Cells[3].Value.ToString();
                    //using (SqlConnection con = new SqlConnection(sqlName))
                    //using (SqlCommand cm = new SqlCommand("DELETE FROM Users WHERE username = @username", con))
                    //{
                    //    cm.Parameters.AddWithValue("@username", username);
                    //    try
                    //    {
                    //        con.Open();
                    //        cm.ExecuteNonQuery();
                    //        LoadUser();
                    //        //AddLog("Delete User", $"Deleted Username: {username}");
                    //    }
                    //    catch (Exception ex)
                    //    {
                    //        MessageBox.Show("Error deleting data: " + ex.Message);
                    //    }
                    //}
                }
            }
        }
        private void btnAddUser_Click(object sender, EventArgs e)
        {
            UserModuleForm module = new UserModuleForm();
            module.btnSave.Enabled = true;
            module.btnUpdate.Enabled = false;
            module.Show(this);
        }
        private void btnRefreshUser_Click(object sender, EventArgs e)
        {
            LoadUser();
        }
        #endregion
        private void btnKeyboard_Click(object sender, EventArgs e)
        {
            var active = this.ActiveControl;
            ShowKeyboardForControl(active);
        }
        public void AddLog(string action, string message, bool addlog = false)
        {
            if (listViewLog.InvokeRequired)
            {
                listViewLog.BeginInvoke(new Action(() => AddLog(action, message, false)));
                return;
            }

            //AuditTrail.Log("AuditTrail", action, message, userinfor.Fullname, sqlName);

            var item = new ListViewItem(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy"));
            item.SubItems.Add(action);
            item.SubItems.Add(message);
            
            //item.ForeColor = color;
            listViewLog.Items.Insert(0,item);

            // Giới hạn số lượng log (ví dụ 1000 dòng)
            if (listViewLog.Items.Count > 50)
                listViewLog.Items.RemoveAt(50);
            // Tự động scroll xuống dòng cuối
            listViewLog.EnsureVisible(listViewLog.Items.Count - 1);
            SaveLogToFile(action, message);
        }
        private void SaveLogToFile(string action, string message)
        {
            string folderPath = Path.Combine(Application.StartupPath, "Logs");
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string filePath = Path.Combine(folderPath, $"{DateTime.Now:yyyy-MM-dd}.log");
            string fullMessage = $"[{DateTime.Now:HH:mm:ss dd.MM.yyyy}] Action: {action}  Message: {message} by {lblUser.Text}";
            File.AppendAllText(filePath, fullMessage + Environment.NewLine);
        }



        public static string ConvertUshortToString(ushort[] data, bool bigEndian = false)
        {
            if (data == null || data.Length == 0)
                return string.Empty;

            byte[] bytes = new byte[data.Length * 2];

            int index = 0;

            for (int i = 0; i < data.Length; i++)
            {
                ushort value = data[i];

                byte highByte = (byte)(value >> 8);
                byte lowByte = (byte)(value & 0xFF);

                if (bigEndian)
                {
                    // Gặp NULL thì dừng
                    if (highByte == 0) break;
                    bytes[index++] = highByte;

                    if (lowByte == 0) break;
                    bytes[index++] = lowByte;
                }
                else
                {
                    // Gặp NULL thì dừng
                    if (lowByte == 0) break;
                    bytes[index++] = lowByte;

                    if (highByte == 0) break;
                    bytes[index++] = highByte;
                }
            }

            return Encoding.ASCII.GetString(bytes, 0, index);
        }

        public static ushort[] WriteDatatoPLC(string code, bool bigEndian = false)
        {
            if (string.IsNullOrEmpty(code))
                return new ushort[0];

            // Nếu lẻ ký tự thì thêm \0
            if ((code.Length % 2) != 0)
                code += '\0';

            ushort[] result = new ushort[code.Length / 2];

            for (int i = 0; i < result.Length; i++)
            {
                byte b1 = (byte)code[i * 2];
                byte b2 = (byte)code[i * 2 + 1];

                if (bigEndian)
                {
                    // Byte cao trước
                    result[i] = (ushort)((b1 << 8) | b2);
                }
                else
                {
                    // Byte thấp trước
                    result[i] = (ushort)((b2 << 8) | b1);
                }
            }

            return result;
        }
        frmLogin frm;
        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (frm == null || frm.IsDisposed)
            {
                frm = new frmLogin();
                frm.FormClosed += (s, args) => { frm = null; }; // Set frm to null when closed
            }
            if (!frm.Visible)
            {
                frm.Show(this);
            }
            else
            {
                frm.BringToFront();
            }
        }
        private void lblUser_TextChanged(object sender, EventArgs e)
        {
            foreach (Control ctl in pnNav.Controls)
            {
                if (ctl is Guna2Button)
                {
                    Guna2Button btn = (Guna2Button)ctl;
                    int tag = int.TryParse(btn.Tag.ToString(), out int tagvalue) ? tagvalue : 0;
                    if (userinfor.UserID >= tag)
                    {
                        btn.Visible = true;
                        btn.Enabled = true;
                    }
                    else { btn.Visible = false; }
                }
            }

        }



        private void txtJobID_KeyPress(object sender, KeyPressEventArgs e)
        {
            b_SetJob = true;

            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && (e.KeyChar != '.'))
            {
                e.Handled = true;
            }

            if ((e.KeyChar == '.') && ((sender as TextBox).Text.IndexOf('.') > -1))
            {
                e.Handled = true;
            }
        }

        private void txtJobID_Enter(object sender, EventArgs e)
        {
            ShowKeyboardForControl(sender as Control);
        }

        private async void btnSetJob_Click(object sender, EventArgs e)
        {
           
        }

        int jobid = 0, delaycamera =0, delayreject = 0;

        private void btnAbout_Click(object sender, EventArgs e)
        {
            frmAbout frm = new frmAbout();
            frm.ShowDialog(this);
        }

        private async void ccbProdName_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ccbProdName.SelectedIndex == -1) return;
            string prodname = ccbProdName.SelectedItem.ToString();
            using (SqlConnection con = new SqlConnection(sqlName))
            using ( var cmd = new SqlCommand("SELECT * FROM MasterData where productCode = @prodname", con))
            {
                try
                {
                    con.Open();
                    cmd.Parameters.AddWithValue("prodname", prodname);
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (!dr.HasRows) return;
                        
                        while (dr.Read())
                        {
                            lblProductName.Text = dr["productName"] as string ?? "";
                            jobid = (dr["jobId"] != DBNull.Value ? Convert.ToInt32(dr["jobId"]) : 0);
                           
                        }
                    }
                    await Applypara();
                }
                catch (Exception ex)
                {

                }

            }    
        }
        private async Task Applypara()
        {
      
        }
        private void ccbProdName_DropDown(object sender, EventArgs e)
        {
            UpdateCCB();
        }

        private async Task SendRef(string value)
        {
            
        }

      

        private void timer1_Tick(object sender, EventArgs e)
        {
            string folderPath = config.ImagePath + $"\\{DateTime.Now.ToString("ddMMyy")}";
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);
            var sheflife = config.SheftLife;
            lblRealTime.Text = DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy");
            var refString = config.LineName + DateTime.Now.ToString("HH") + "NSX" + DateTime.Now.ToString("ddMMyy") + "\n" + DateTime.Now.ToString("mm") + "HSD" + DateTime.Now.AddDays(sheflife).ToString("ddMMyy");
            
            
        }


        private void txtRef3_Enter(object sender, EventArgs e)
        {
            ShowKeyboardForControl(sender as Control);
        }
        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                cts?.Cancel();
                plc?.ConnectClose();
                plc?.Dispose();
            }
            catch (Exception)
            {
            }
        }

        
       
    }
}
