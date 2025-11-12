using System.Windows.Forms;
using System.Drawing;

namespace FileStitcher
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtFolder;
        private Button btnChooseFolder;
        private TextBox txtDpi;
        private TextBox txtPerImageWidthInches;
        private ComboBox cmbPageWidth;
        private TextBox txtSpacingInches;
        private TextBox txtMaxLenInches;
        private TextBox txtMaxImgHeightInches;
        private Button btnRun;
        private Label lblFolder;
        private Label lblDpi;
        private Label lblTargetWidth;
        private Label lblPageWidth;
        private Label lblSpacing;
        private Label lblMaxLen;
        private Label lblMaxImgH;
        private TextBox txtLog;
        private FlowLayoutPanel flpGallery;
        private Label lblVersion;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.txtFolder = new TextBox();
            this.btnChooseFolder = new Button();
            this.txtDpi = new TextBox();
            this.txtPerImageWidthInches = new TextBox();
            this.cmbPageWidth = new ComboBox();
            this.txtSpacingInches = new TextBox();
            this.txtMaxLenInches = new TextBox();
            this.txtMaxImgHeightInches = new TextBox();
            this.btnRun = new Button();
            this.lblFolder = new Label();
            this.lblDpi = new Label();
            this.lblTargetWidth = new Label();
            this.lblPageWidth = new Label();
            this.lblSpacing = new Label();
            this.lblMaxLen = new Label();
            this.lblMaxImgH = new Label();
            this.txtLog = new TextBox();
            this.flpGallery = new FlowLayoutPanel();
            this.lblVersion = new Label();

            this.SuspendLayout();

            // txtFolder
            this.txtFolder.Left = 16;
            this.txtFolder.Top = 32;
            this.txtFolder.Width = 560;
            this.txtFolder.ReadOnly = true;

            // btnChooseFolder
            this.btnChooseFolder.Left = 584;
            this.btnChooseFolder.Top = 30;
            this.btnChooseFolder.Width = 96;
            this.btnChooseFolder.Height = 28;
            this.btnChooseFolder.Text = "Browse...";
            this.btnChooseFolder.Click += new System.EventHandler(this.btnChooseFolder_Click);

            // lblFolder
            this.lblFolder.Left = 16;
            this.lblFolder.Top = 12;
            this.lblFolder.Width = 220;
            this.lblFolder.Text = "Source folder (PNGs):";

            // DPI
            this.lblDpi.Left = 16;
            this.lblDpi.Top = 72;
            this.lblDpi.Width = 80;
            this.lblDpi.Text = "DPI:";

            this.txtDpi.Left = 96;
            this.txtDpi.Top = 68;
            this.txtDpi.Width = 60;
            this.txtDpi.Text = "300";

            // Per-image width
            this.lblTargetWidth.Left = 164;
            this.lblTargetWidth.Top = 72;
            this.lblTargetWidth.Width = 150;
            this.lblTargetWidth.Text = "Per-image width (in):";

            this.txtPerImageWidthInches.Left = 314;
            this.txtPerImageWidthInches.Top = 68;
            this.txtPerImageWidthInches.Width = 70;
            this.txtPerImageWidthInches.Text = "10.87";

            // Page width ComboBox
            this.lblPageWidth.Left = 392;
            this.lblPageWidth.Top = 72;
            this.lblPageWidth.Width = 110;
            this.lblPageWidth.Text = "Page width (in):";

            this.cmbPageWidth.Left = 504;
            this.cmbPageWidth.Top = 68;
            this.cmbPageWidth.Width = 60;
            this.cmbPageWidth.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbPageWidth.Items.AddRange(new object[] { "22", "11" });
            this.cmbPageWidth.SelectedIndex = 0; // default 22"

            // Spacing
            this.lblSpacing.Left = 570;
            this.lblSpacing.Top = 72;
            this.lblSpacing.Width = 100;
            this.lblSpacing.Text = "Spacing (in):";

            this.txtSpacingInches.Left = 670;
            this.txtSpacingInches.Top = 68;
            this.txtSpacingInches.Width = 50;
            this.txtSpacingInches.Text = "0.25";

            // Max sheet length
            this.lblMaxLen.Left = 726;
            this.lblMaxLen.Top = 72;
            this.lblMaxLen.Width = 100;
            this.lblMaxLen.Text = "Max len (in):";

            this.txtMaxLenInches.Left = 826;
            this.txtMaxLenInches.Top = 68;
            this.txtMaxLenInches.Width = 50;
            this.txtMaxLenInches.Text = "60";

            // Max image height
            this.lblMaxImgH.Left = 882;
            this.lblMaxImgH.Top = 72;
            this.lblMaxImgH.Width = 130;
            this.lblMaxImgH.Text = "Max img H (in):";

            this.txtMaxImgHeightInches.Left = 1012;
            this.txtMaxImgHeightInches.Top = 68;
            this.txtMaxImgHeightInches.Width = 50;
            this.txtMaxImgHeightInches.Text = "17";

            // Run
            this.btnRun.Left = 16;
            this.btnRun.Top = 108;
            this.btnRun.Width = 140;
            this.btnRun.Height = 32;
            this.btnRun.Text = "Build Sheets";
            this.btnRun.Click += new System.EventHandler(this.btnRun_Click);

            // Log
            this.txtLog.Left = 16;
            this.txtLog.Top = 148;
            this.txtLog.Width = 1046;
            this.txtLog.Height = 180;
            this.txtLog.Multiline = true;
            this.txtLog.ReadOnly = true;
            this.txtLog.ScrollBars = ScrollBars.Vertical;

            // Gallery
            this.flpGallery.Left = 16;
            this.flpGallery.Top = 336;
            this.flpGallery.Width = 1046;
            this.flpGallery.Height = 160;
            this.flpGallery.AutoScroll = true;
            this.flpGallery.WrapContents = false;
            this.flpGallery.FlowDirection = FlowDirection.LeftToRight;
            this.flpGallery.BorderStyle = BorderStyle.FixedSingle;

            // Version label
            this.lblVersion.Left = 820;
            this.lblVersion.Top = 504;
            this.lblVersion.Width = 242;
            this.lblVersion.TextAlign = ContentAlignment.MiddleRight;
            this.lblVersion.Font = new Font("Segoe UI", 8, FontStyle.Italic);

            // Form
            this.Text = "FileStitcher";
            this.ClientSize = new Size(1080, 540);
            this.Controls.Add(this.txtFolder);
            this.Controls.Add(this.btnChooseFolder);
            this.Controls.Add(this.lblFolder);
            this.Controls.Add(this.lblDpi);
            this.Controls.Add(this.txtDpi);
            this.Controls.Add(this.lblTargetWidth);
            this.Controls.Add(this.txtPerImageWidthInches);
            this.Controls.Add(this.lblPageWidth);
            this.Controls.Add(this.cmbPageWidth);
            this.Controls.Add(this.lblSpacing);
            this.Controls.Add(this.txtSpacingInches);
            this.Controls.Add(this.lblMaxLen);
            this.Controls.Add(this.txtMaxLenInches);
            this.Controls.Add(this.lblMaxImgH);
            this.Controls.Add(this.txtMaxImgHeightInches);
            this.Controls.Add(this.btnRun);
            this.Controls.Add(this.txtLog);
            this.Controls.Add(this.flpGallery);
            this.Controls.Add(this.lblVersion);

            this.ResumeLayout(false);
        }
    }
}
