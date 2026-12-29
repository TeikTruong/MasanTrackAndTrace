using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using System.Runtime.InteropServices;
namespace TrackAndTrace
{
    public partial class ReferenceInput : Form
    {
        
        private frmMain frm;
        public string InputText
        {
            get => txtReferenceInput.Text;
            set => txtReferenceInput.Text = value;
        }
        public ReferenceInput()
        {
            InitializeComponent();
        }

        private void pictureBoxClose_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }


        private void UserModuleForm_Load(object sender, EventArgs e)
        {
            frm = (frmMain)Application.OpenForms["frmMain"];
        }

        private void txtProdCode_Enter(object sender, EventArgs e)
        {
            frm.ShowKeyboardForControl(sender as Control);
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
