using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TrackAndTrace
{
    public partial class VirtualKeyboardForm : Form
    {

        public VirtualKeyboard KeyboardControl { get; private set; }

        public VirtualKeyboardForm()
        {
            InitializeComponent();

            this.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            KeyboardControl = new VirtualKeyboard();
            KeyboardControl.Dock = DockStyle.Fill;
            this.Controls.Add(KeyboardControl);

            // QUAN TRỌNG: Tắt autosize, đặt kích thước cố định
            this.AutoSize = false;
            //this.Size = new Size(800, 300); // Điều chỉnh kích thước phù hợp
        }

        public Control TargetControl
        {
            get => KeyboardControl.TargetControl;
            set
            {
                KeyboardControl.TargetControl = value;
                KeyboardControl.ResetKeyState();
            }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            this.TargetControl = null;
        }
        protected override bool ShowWithoutActivation => true;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }
    }

}
