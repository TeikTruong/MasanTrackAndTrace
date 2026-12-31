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

namespace TrackAndTrace
{
    public partial class frmAbout : Form
    {
        private frmMain frmmain;
        private string sqlName = "";
        private SqlConnection Con;
        public bool IsUnlock = false;
        public frmAbout()
        {
            InitializeComponent();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            
            
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void frmLogin_Load(object sender, EventArgs e)
        {
            frmmain = (frmMain)Application.OpenForms["frmMain"];
            sqlName = frmmain.sqlName;
            Con = new SqlConnection(sqlName);
        }

        private void txtPassword_Enter(object sender, EventArgs e)
        {
           

        }

        private void txtUsername_Enter(object sender, EventArgs e)
        {
            
        }

        private void txtUsername_KeyPress(object sender, KeyPressEventArgs e)
        {
           
        }

      

        private void txtPassword_MouseDown(object sender, MouseEventArgs e)
        {
            if (frmmain.keyboardForm.Visible)
            {
                this.BeginInvoke((MethodInvoker)(() =>
                {
                    frmmain.ShowKeyboardForControl(sender as Control);
                }));
            }
        }
    }
}
