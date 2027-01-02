namespace TrackAndTrace.UserControls
{
    partial class DeviceConnectionControl
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.pnSts = new Guna.UI2.WinForms.Guna2Panel();
            this.lblStatus = new System.Windows.Forms.Label();
            this.pnSts.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnSts
            // 
            this.pnSts.BackColor = System.Drawing.Color.Transparent;
            this.pnSts.BorderColor = System.Drawing.Color.Transparent;
            this.pnSts.Controls.Add(this.lblStatus);
            this.pnSts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnSts.FillColor = System.Drawing.Color.Transparent;
            this.pnSts.Font = new System.Drawing.Font("Courier New", 15.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.pnSts.Location = new System.Drawing.Point(0, 0);
            this.pnSts.Margin = new System.Windows.Forms.Padding(20, 10, 20, 5);
            this.pnSts.Name = "pnSts";
            this.pnSts.Padding = new System.Windows.Forms.Padding(2);
            this.pnSts.ShadowDecoration.BorderRadius = 3;
            this.pnSts.ShadowDecoration.Color = System.Drawing.Color.Transparent;
            this.pnSts.ShadowDecoration.Parent = this.pnSts;
            this.pnSts.Size = new System.Drawing.Size(150, 38);
            this.pnSts.TabIndex = 43;
            // 
            // lblStatus
            // 
            this.lblStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblStatus.Font = new System.Drawing.Font("Courier New", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatus.ForeColor = System.Drawing.Color.DarkCyan;
            this.lblStatus.Location = new System.Drawing.Point(2, 2);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(146, 34);
            this.lblStatus.TabIndex = 0;
            this.lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // DeviceConnectionControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.Transparent;
            this.Controls.Add(this.pnSts);
            this.Name = "DeviceConnectionControl";
            this.Size = new System.Drawing.Size(150, 38);
            this.pnSts.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Guna.UI2.WinForms.Guna2Panel pnSts;
        private System.Windows.Forms.Label lblStatus;
    }
}
