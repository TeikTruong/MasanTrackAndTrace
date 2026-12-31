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
    public partial class frmLogin : Form
    {
        private frmMain frmmain;
        private string sqlName = "";
        private SqlConnection Con;
        public bool IsUnlock = false;
        public frmLogin()
        {
            InitializeComponent();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            string s_Username = txtUsername.Text.Trim();
            string s_Password = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(s_Username) || string.IsNullOrEmpty(s_Password))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string query = "SELECT * FROM Users WHERE username = @Username AND password = @Password";

            try
            {
                using (SqlConnection con = new SqlConnection(sqlName))
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Username", s_Username);
                    cmd.Parameters.AddWithValue("@Password", s_Password); // Nên hash mật khẩu trong thực tế

                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            //userinfor.Username = reader.GetString(reader.GetOrdinal("username"));
                            //userinfor.UserID = reader.GetInt32(reader.GetOrdinal("userid"));
                            //userinfor.Fullname = reader.GetString(reader.GetOrdinal("fullname"));
                            //userinfor.Role = reader.GetString(reader.GetOrdinal("role"));
                            //frmmain.lblUser.Text = userinfor.Role + " - " + userinfor.Fullname;
                            //if (IsUnlock)
                            //{
                            //    if (userinfor.UserID >= 3) // Chỉ có admin và manager mới được mở khóa
                            //    {
                            //        this.DialogResult = DialogResult.OK;
                            //        this.Close();
                            //    }
                            //    else
                            //    {
                            //        lblMessage.Text = "You do not have permission to unlock.";
                            //        return;
                            //    }
                                
                            //} else
                            //{
                                
                            //    this.Close();
                            //}    
                            
                        }
                        else
                        {
                            lblMessage.Text = "Username or password is incorrect.";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblMessage.Text = "Login Fail";
                txtUsername.Clear();
                txtPassword.Clear();
            }

            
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
            frmmain = (frmMain)Application.OpenForms["frmMain"];
            frmmain.ShowKeyboardForControl((Control)sender);

        }

        private void txtUsername_Enter(object sender, EventArgs e)
        {
            
                frmmain = (frmMain)Application.OpenForms["frmMain"];
                frmmain.ShowKeyboardForControl((Control)sender);
            
        }

        private void txtUsername_KeyPress(object sender, KeyPressEventArgs e)
        {
            if(e.KeyChar.Equals(Convert.ToChar(13)))
            {
           
                btnOK_Click(sender, e);
            }
        }

        private void txtUsername_MouseDown(object sender, MouseEventArgs e)
        {
            if (frmmain.keyboardForm.Visible)
            {
                this.BeginInvoke((MethodInvoker)(() =>
                {
                    frmmain.ShowKeyboardForControl(sender as Control);
                }));
            }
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
