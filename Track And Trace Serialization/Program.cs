using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Velopack;

namespace TrackAndTrace
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]

        //// Các API cần thiết để bật DPI Aware bằng code (phòng trường hợp manifest không hoạt động)
        //[DllImport("user32.dll")]
        //private static extern bool SetProcessDpiAwarenessContext(int dpiFlag);

        //[DllImport("user32.dll")]
        //private static extern bool SetProcessDPIAware();

        //private const int DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4;
        static void Main()
        {
            VelopackApp.Build().Run();
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "TrackAndTraceSerializationApp", out createdNew))
            {
                if (!createdNew)
                {
                    // Đã có instance đang chạy
                    //MessageBox.Show("Ứng dụng đã được mở!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return; // thoát luôn
                }
                //// Bật Per-Monitor V2 DPI Awareness bằng code (an toàn nhất)
                //try
                //{
                //    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
                //}
                //catch
                //{
                //    // Win cũ hơn thì fallback
                //    SetProcessDPIAware();
                //}
                
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // Thêm 2 dòng này cực kỳ quan trọng để tránh giật khi ShowDialog
                
                Application.Run(new frmMain());
            }
            
        }
    }
}
