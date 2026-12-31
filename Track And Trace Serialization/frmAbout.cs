using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Velopack;
using Velopack.Sources;

namespace TrackAndTrace
{
    public partial class frmAbout : Form
    {
        private const string RepoUrl = "https://github.com/TeikTruong/MasanTrackAndTrace";
        public frmAbout()
        {
            InitializeComponent();
            ShowAppInfo();
        }
        private void ShowAppInfo()
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            var version = asm.GetName().Version.ToString(3);
            var buildTime = System.IO.File.GetLastWriteTime(asm.Location);
            var updateTime = System.IO.Directory.GetCreationTime(AppDomain.CurrentDomain.BaseDirectory);

            lblVersion.Text = "v" + version;
            lblbuildtime.Text = buildTime.ToString("dd/MM/yyyy");
            lblupdatetime.Text = updateTime.ToString("dd/MM/yyyy");
        }
        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }


        private void frmLogin_Load(object sender, EventArgs e)
        {

        }


        private async void btnCheck_Click(object sender, EventArgs e)
        {
            await CheckUpdateAsync();
        }
        private async Task CheckUpdateAsync()
        {
            btnCheck.Enabled = false;
            try
            {
                lblStatus.Text = "Checking...";
                await Task.Delay(1000); // Giả lập chờ 1 giây để thấy status
                var mgr = new UpdateManager(new GithubSource(RepoUrl, null, false));
                if (!mgr.IsInstalled)
                {
                    lblStatus.Text = "Chưa cài bằng Setup.exe nên không cập nhật.";
                    return;
                }

                lblStatus.Text = "Đang kiểm tra...";
                var update = await mgr.CheckForUpdatesAsync();
                if (update == null)
                {
                    lblStatus.Text = "Bạn đang dùng bản mới nhất.";
                    return;
                }

                await mgr.DownloadUpdatesAsync(update,
                    p => BeginInvoke((Action)(() => lblStatus.Text = "Đang tải... " + p + "%")));

                lblStatus.Text = "Đã tải bản " + update.TargetFullRelease.Version;
                if (MessageBox.Show(this, "Cập nhật và khởi động lại ngay?", "Có bản mới",
                        MessageBoxButtons.YesNo) == DialogResult.Yes)
                    mgr.ApplyUpdatesAndRestart(update);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Lỗi cập nhật: " + ex.Message;
            }
            finally
            {
                btnCheck.Enabled = true;
            }
        }
    }
}
