using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.VisualBasic.ApplicationServices;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace TrackAndTrace
{
    public partial class UserModuleForm : Form
    {
        string sqlName;
        SqlConnection con = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        frmMain frm;
   
        public UserModuleForm()
        {
            InitializeComponent();
        }

        private void pictureBoxClose_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (MessageBox.Show("Do you wanna add new user", "AddUser",MessageBoxButtons.OKCancel) == DialogResult.OK) {
                
                    string selectvalue = cbbRole.SelectedItem?.ToString();
                    if (selectvalue == "") return;
                    var value = selectvalue.Split(new[] { " - " }, StringSplitOptions.None);
                    int userid = int.Parse(value[0].Trim());
                    string rolename = value[1].Trim();
                    string query = @"INSERT INTO Users (UserID, Username, Password, FullName, Role)
                                    VALUES (@UserID, @Username, @Password, @FullName, @Role)";
                    using (SqlConnection con = new SqlConnection(sqlName))
                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        // Gán giá trị cho các tham số
                        cmd.Parameters.AddWithValue("@UserID", userid);
                        cmd.Parameters.AddWithValue("@Username", txtUsername.Text);
                        cmd.Parameters.AddWithValue("@Password", txtPass.Text); // Nên hash mật khẩu trong thực tế
                        cmd.Parameters.AddWithValue("@FullName", txtFullname.Text);
                        cmd.Parameters.AddWithValue("@Role", rolename);

                        try
                        {
                            con.Open();
                            int rowsAffected = cmd.ExecuteNonQuery();

                            if (rowsAffected > 0)
                            {
                                lblStatus.Text = "Add User Succeess"; lblStatus.ForeColor = Color.Green;
                                frm.AddLog($"Add New User success: {txtUsername.Text}", "Add User", false);
                            }
                            else
                            {
                                lblStatus.Text = "Add User fail"; lblStatus.ForeColor = Color.Crimson;
                                frm.AddLog($"Add New User fail", "Add User", false);
                            }    
                        }
                        catch (Exception ex)
                        {
                            lblStatus.Text = "Add User fail:" + ex.Message; lblStatus.ForeColor = Color.Crimson;
                            frm.AddLog($"Add New User fail: " + ex.Message, "Add User", false);
                        }
                    }

                    Clear();
                }
                
                frm.LoadUser();
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message);
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            Clear();
            btnSave.Enabled = true;
            btnUpdate.Enabled = false;
        }

        public void Clear()
        {
            txtUsername.Clear();
            txtPass.Clear();
            txtFullname.Clear();
            cbbRole.Text = string.Empty;
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
              
                if (MessageBox.Show("Do you Update Infor this user", "Update User",MessageBoxButtons.OKCancel) == DialogResult.OK)
                {
                    string selectvalue = cbbRole.SelectedItem?.ToString();
                    if (selectvalue == "") return;
                    var value = selectvalue.Split(new[] { " - " }, StringSplitOptions.None);
                    string userid = value[0].Trim();
                    string rolename = value[1].Trim();
                    string query = @"UPDATE Users 
                     SET Password = @Password, 
                         FullName = @FullName, 
                         UserID = @UserID, 
                         Role = @Role 
                     WHERE Username = @Username";
                    using (SqlConnection con = new SqlConnection(sqlName))
                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        // Gán giá trị cho các tham số
                        cmd.Parameters.AddWithValue("@Username", txtUsername.Text);
                        cmd.Parameters.AddWithValue("@Password", txtPass.Text); // Nên hash mật khẩu trong thực tế
                        cmd.Parameters.AddWithValue("@FullName", txtFullname.Text);
                        cmd.Parameters.AddWithValue("@UserID", userid);
                        cmd.Parameters.AddWithValue("@Role", rolename);

                        try
                        {
                            con.Open();
                            int rowsAffected = cmd.ExecuteNonQuery();

                            if (rowsAffected > 0)
                            {
                                lblStatus.Text = "Update Succeess"; lblStatus.ForeColor = Color.Green;
                                frm.AddLog($"Update Infor User success: {txtUsername.Text}", "Update User", false);
                            }    
                            else
                            {
                                lblStatus.Text = "Update user fail"; lblStatus.ForeColor = Color.Crimson;
                                frm.AddLog($"Update Infor User fail: {txtUsername.Text}", "Update User", false);
                            }                                
                            
                        }
                        catch (Exception ex)
                        {
                            frm.AddLog($"Update Infor User fail: {ex.Message}", "Update User", false);
                        }
                    }

                    this.Dispose();
                }
                
                frm.LoadUser();
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message);
            }
        }

        private void UserModuleForm_Load(object sender, EventArgs e)
        {
            frm = (frmMain)Application.OpenForms["frmMain"];
            sqlName = frm.sqlName;
        }

        private void txtUsername_MouseDown(object sender, MouseEventArgs e)
        {
            if (frm.keyboardForm.Visible)
            {
                frm = (frmMain)Application.OpenForms["frmMain"];
                frm.ShowKeyboardForControl((Control)sender);
            }
        }

        private void txtUsername_Enter(object sender, EventArgs e)
        {
            frm.ShowKeyboardForControl((Control)sender);
        }
    }
}
