using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TrackAndTrace
{
    public class HiddenTabControl:TabControl
    {
        protected override void WndProc(ref Message m)
        {
            // Ẩn thanh tab header
            if (m.Msg == 0x1328 && !DesignMode)
            {
                m.Result = (IntPtr)1;
                return;
            }
            base.WndProc(ref m);
        }
    }
}
