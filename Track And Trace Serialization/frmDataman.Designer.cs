namespace TrackAndTrace
{
    partial class frmDataman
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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.picResultImage = new System.Windows.Forms.PictureBox();
            ((System.ComponentModel.ISupportInitialize)(this.picResultImage)).BeginInit();
            this.SuspendLayout();
            // 
            // picResultImage
            // 
            this.picResultImage.Dock = System.Windows.Forms.DockStyle.Fill;
            this.picResultImage.Location = new System.Drawing.Point(0, 0);
            this.picResultImage.Name = "picResultImage";
            this.picResultImage.Size = new System.Drawing.Size(251, 234);
            this.picResultImage.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picResultImage.TabIndex = 0;
            this.picResultImage.TabStop = false;
            // 
            // frmDataman
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(251, 234);
            this.Controls.Add(this.picResultImage);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "frmDataman";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "frmDataman";
            this.Load += new System.EventHandler(this.frmDataman_Load);
            ((System.ComponentModel.ISupportInitialize)(this.picResultImage)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.PictureBox picResultImage;
    }
}