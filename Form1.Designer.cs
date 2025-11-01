using System.Windows.Forms;
using System.Drawing;

namespace FaceRecognitionApp
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private PictureBox pictureBox1;
        private TextBox txtAd;
        private Button btnKaydet;
        private Button btnEgit;
        private Button btnTani;
        private Label lblDurum;
        private ComboBox cmbKamera;
        private Button btnKamera;
        private Button btnYenile;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pictureBox1 = new PictureBox();
            this.txtAd = new TextBox();
            this.btnKaydet = new Button();
            this.btnEgit = new Button();
            this.btnTani = new Button();
            this.lblDurum = new Label();
            this.cmbKamera = new ComboBox();
            this.btnKamera = new Button();
            this.btnYenile = new Button();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.SuspendLayout();
            // 
            // pictureBox1
            // 
            this.pictureBox1.Location = new Point(12, 12);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new Size(640, 480);
            this.pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
            this.pictureBox1.TabIndex = 0;
            this.pictureBox1.TabStop = false;
            // 
            // txtAd
            // 
            this.txtAd.Location = new Point(12, 504);
            this.txtAd.Name = "txtAd";
            this.txtAd.Size = new Size(200, 23);
            this.txtAd.TabIndex = 1;
            // 
            // btnKaydet
            // 
            this.btnKaydet.Location = new Point(218, 503);
            this.btnKaydet.Name = "btnKaydet";
            this.btnKaydet.Size = new Size(100, 25);
            this.btnKaydet.TabIndex = 2;
            this.btnKaydet.Text = "Kaydet";
            this.btnKaydet.UseVisualStyleBackColor = true;
            this.btnKaydet.Click += new System.EventHandler(this.btnKaydet_Click);
            // 
            // btnEgit
            // 
            this.btnEgit.Location = new Point(324, 503);
            this.btnEgit.Name = "btnEgit";
            this.btnEgit.Size = new Size(100, 25);
            this.btnEgit.TabIndex = 3;
            this.btnEgit.Text = "Eğit";
            this.btnEgit.UseVisualStyleBackColor = true;
            this.btnEgit.Click += new System.EventHandler(this.btnEgit_Click);
            // 
            // btnTani
            // 
            this.btnTani.Location = new Point(430, 503);
            this.btnTani.Name = "btnTani";
            this.btnTani.Size = new Size(100, 25);
            this.btnTani.TabIndex = 4;
            this.btnTani.Text = "Tanı";
            this.btnTani.UseVisualStyleBackColor = true;
            this.btnTani.Click += new System.EventHandler(this.btnTani_Click);
            // 
            // lblDurum
            // 
            this.lblDurum.AutoSize = true;
            this.lblDurum.Location = new Point(12, 536);
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.Size = new Size(38, 15);
            this.lblDurum.TabIndex = 5;
            this.lblDurum.Text = "Durum";
            // 
            // cmbKamera
            // 
            this.cmbKamera.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbKamera.Location = new Point(540, 503);
            this.cmbKamera.Name = "cmbKamera";
            this.cmbKamera.Size = new Size(112, 23);
            this.cmbKamera.TabIndex = 6;
            // 
            // btnKamera
            // 
            this.btnKamera.Location = new Point(540, 530);
            this.btnKamera.Name = "btnKamera";
            this.btnKamera.Size = new Size(112, 25);
            this.btnKamera.TabIndex = 7;
            this.btnKamera.Text = "Kamerayı Aç";
            this.btnKamera.UseVisualStyleBackColor = true;
            this.btnKamera.Click += new System.EventHandler(this.btnKamera_Click);
            // 
            // btnYenile
            // 
            this.btnYenile.Location = new Point(430, 530);
            this.btnYenile.Name = "btnYenile";
            this.btnYenile.Size = new Size(100, 25);
            this.btnYenile.TabIndex = 8;
            this.btnYenile.Text = "Yenile";
            this.btnYenile.UseVisualStyleBackColor = true;
            this.btnYenile.Click += new System.EventHandler(this.btnYenile_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(664, 561);
            this.Controls.Add(this.btnYenile);
            this.Controls.Add(this.btnKamera);
            this.Controls.Add(this.cmbKamera);
            this.Controls.Add(this.lblDurum);
            this.Controls.Add(this.btnTani);
            this.Controls.Add(this.btnEgit);
            this.Controls.Add(this.btnKaydet);
            this.Controls.Add(this.txtAd);
            this.Controls.Add(this.pictureBox1);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "Form1";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "FaceRecognitionApp";
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
