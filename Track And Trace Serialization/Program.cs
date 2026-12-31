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

        static void Main()
        {
            VelopackApp.Build().Run();
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "TrackAndTraceSerializationApp", out createdNew))
            {
                if (!createdNew)
                {
                  
                    return; // thoát luôn
                }
         
                
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // Thêm 2 dòng này cực kỳ quan trọng để tránh giật khi ShowDialog
                
                Application.Run(new frmMain());
            }
            
        }
    }
}
