namespace Prj_USB_CDC_DFU_Monitor
{
    partial class Form1
    {
        /// <summary>
        /// 필수 디자이너 변수입니다.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 사용 중인 모든 리소스를 정리합니다.
        /// </summary>
        /// <param name="disposing">관리되는 리소스를 삭제해야 하면 true이고, 그렇지 않으면 false입니다.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form 디자이너에서 생성한 코드

        /// <summary>
        /// 디자이너 지원에 필요한 메서드입니다. 
        /// 이 메서드의 내용을 코드 편집기로 수정하지 마세요.
        /// </summary>
        private void InitializeComponent()
        {
            this.GBox_COMPORT_Setting = new System.Windows.Forms.GroupBox();
            this.Btn_Refresh = new System.Windows.Forms.Button();
            this.label5 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.cBoxParityBits = new System.Windows.Forms.ComboBox();
            this.cBoxStopBits = new System.Windows.Forms.ComboBox();
            this.cBoxDataBits = new System.Windows.Forms.ComboBox();
            this.cBoxBaudRate = new System.Windows.Forms.ComboBox();
            this.cBoxCOMPORT = new System.Windows.Forms.ComboBox();
            this.pictureBox1 = new System.Windows.Forms.PictureBox();
            this.Btn_COM_CLOSE = new System.Windows.Forms.Button();
            this.Btn_COM_OPEN = new System.Windows.Forms.Button();
            this.GBox_LogViewer = new System.Windows.Forms.GroupBox();
            this.Btn_Clear_Ethernetlog = new System.Windows.Forms.Button();
            this.Tbox_Comport_ReceivedLog = new System.Windows.Forms.TextBox();
            this.Btn_FW_Update = new System.Windows.Forms.Button();
            this.Btn_StatusView = new System.Windows.Forms.Button();
            this.Btn_ChangeCDC = new System.Windows.Forms.Button();
            this.GBox_FW = new System.Windows.Forms.GroupBox();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.tsStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.tsProgress = new System.Windows.Forms.ToolStripProgressBar();
            this.Btn_loadhex = new System.Windows.Forms.Button();
            this.label6 = new System.Windows.Forms.Label();
            this.Tbox_FileLoaction1 = new System.Windows.Forms.TextBox();
            this.Btn_ChangeDFU = new System.Windows.Forms.Button();
            this.Btn_Func01 = new System.Windows.Forms.Button();
            this.Btn_Func02 = new System.Windows.Forms.Button();
            this.GBox_COMPORT_Setting.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.GBox_LogViewer.SuspendLayout();
            this.GBox_FW.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // GBox_COMPORT_Setting
            // 
            this.GBox_COMPORT_Setting.Controls.Add(this.Btn_Refresh);
            this.GBox_COMPORT_Setting.Controls.Add(this.label5);
            this.GBox_COMPORT_Setting.Controls.Add(this.label4);
            this.GBox_COMPORT_Setting.Controls.Add(this.label3);
            this.GBox_COMPORT_Setting.Controls.Add(this.label2);
            this.GBox_COMPORT_Setting.Controls.Add(this.label1);
            this.GBox_COMPORT_Setting.Controls.Add(this.cBoxParityBits);
            this.GBox_COMPORT_Setting.Controls.Add(this.cBoxStopBits);
            this.GBox_COMPORT_Setting.Controls.Add(this.cBoxDataBits);
            this.GBox_COMPORT_Setting.Controls.Add(this.cBoxBaudRate);
            this.GBox_COMPORT_Setting.Controls.Add(this.cBoxCOMPORT);
            this.GBox_COMPORT_Setting.Controls.Add(this.pictureBox1);
            this.GBox_COMPORT_Setting.Controls.Add(this.Btn_COM_CLOSE);
            this.GBox_COMPORT_Setting.Controls.Add(this.Btn_COM_OPEN);
            this.GBox_COMPORT_Setting.Font = new System.Drawing.Font("굴림", 9F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Underline))), System.Drawing.GraphicsUnit.Point, ((byte)(129)));
            this.GBox_COMPORT_Setting.Location = new System.Drawing.Point(12, 12);
            this.GBox_COMPORT_Setting.Name = "GBox_COMPORT_Setting";
            this.GBox_COMPORT_Setting.Size = new System.Drawing.Size(180, 252);
            this.GBox_COMPORT_Setting.TabIndex = 50;
            this.GBox_COMPORT_Setting.TabStop = false;
            this.GBox_COMPORT_Setting.Text = ">> COM Port Setting <<";
            // 
            // Btn_Refresh
            // 
            this.Btn_Refresh.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.Btn_Refresh.Location = new System.Drawing.Point(13, 43);
            this.Btn_Refresh.Name = "Btn_Refresh";
            this.Btn_Refresh.Size = new System.Drawing.Size(161, 23);
            this.Btn_Refresh.TabIndex = 60;
            this.Btn_Refresh.Text = "Refresh";
            this.Btn_Refresh.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.Btn_Refresh.UseVisualStyleBackColor = true;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.label5.Location = new System.Drawing.Point(14, 194);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(72, 16);
            this.label5.TabIndex = 59;
            this.label5.Text = "PARITY BITS";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.label4.Location = new System.Drawing.Point(14, 154);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(62, 16);
            this.label4.TabIndex = 58;
            this.label4.Text = "STOP BITS";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.label3.Location = new System.Drawing.Point(14, 116);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(64, 16);
            this.label3.TabIndex = 57;
            this.label3.Text = "DATA BITS";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.label2.Location = new System.Drawing.Point(14, 78);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(69, 16);
            this.label2.TabIndex = 56;
            this.label2.Text = "BAUD RATE";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.label1.Location = new System.Drawing.Point(10, 22);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(68, 16);
            this.label1.TabIndex = 54;
            this.label1.Text = "COM PORT";
            // 
            // cBoxParityBits
            // 
            this.cBoxParityBits.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.cBoxParityBits.FormattingEnabled = true;
            this.cBoxParityBits.Items.AddRange(new object[] {
            "None",
            "Odd",
            "Even"});
            this.cBoxParityBits.Location = new System.Drawing.Point(87, 189);
            this.cBoxParityBits.Name = "cBoxParityBits";
            this.cBoxParityBits.Size = new System.Drawing.Size(87, 24);
            this.cBoxParityBits.TabIndex = 55;
            this.cBoxParityBits.Text = "None";
            // 
            // cBoxStopBits
            // 
            this.cBoxStopBits.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.cBoxStopBits.FormattingEnabled = true;
            this.cBoxStopBits.Items.AddRange(new object[] {
            "One",
            "Two"});
            this.cBoxStopBits.Location = new System.Drawing.Point(87, 151);
            this.cBoxStopBits.Name = "cBoxStopBits";
            this.cBoxStopBits.Size = new System.Drawing.Size(87, 24);
            this.cBoxStopBits.TabIndex = 53;
            this.cBoxStopBits.Text = "One";
            // 
            // cBoxDataBits
            // 
            this.cBoxDataBits.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.cBoxDataBits.FormattingEnabled = true;
            this.cBoxDataBits.Items.AddRange(new object[] {
            "6",
            "7",
            "8"});
            this.cBoxDataBits.Location = new System.Drawing.Point(87, 113);
            this.cBoxDataBits.Name = "cBoxDataBits";
            this.cBoxDataBits.Size = new System.Drawing.Size(87, 24);
            this.cBoxDataBits.TabIndex = 52;
            this.cBoxDataBits.Text = "8";
            // 
            // cBoxBaudRate
            // 
            this.cBoxBaudRate.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.cBoxBaudRate.FormattingEnabled = true;
            this.cBoxBaudRate.Items.AddRange(new object[] {
            "2400",
            "4800",
            "9600"});
            this.cBoxBaudRate.Location = new System.Drawing.Point(87, 75);
            this.cBoxBaudRate.Name = "cBoxBaudRate";
            this.cBoxBaudRate.Size = new System.Drawing.Size(87, 24);
            this.cBoxBaudRate.TabIndex = 51;
            this.cBoxBaudRate.Text = "9600";
            // 
            // cBoxCOMPORT
            // 
            this.cBoxCOMPORT.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.cBoxCOMPORT.FormattingEnabled = true;
            this.cBoxCOMPORT.Location = new System.Drawing.Point(87, 18);
            this.cBoxCOMPORT.Name = "cBoxCOMPORT";
            this.cBoxCOMPORT.Size = new System.Drawing.Size(87, 24);
            this.cBoxCOMPORT.TabIndex = 50;
            // 
            // pictureBox1
            // 
            this.pictureBox1.Image = global::Prj_USB_CDC_DFU_Monitor.Properties.Resources.LedTransparent;
            this.pictureBox1.Location = new System.Drawing.Point(157, 225);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(16, 16);
            this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.AutoSize;
            this.pictureBox1.TabIndex = 49;
            this.pictureBox1.TabStop = false;
            // 
            // Btn_COM_CLOSE
            // 
            this.Btn_COM_CLOSE.Enabled = false;
            this.Btn_COM_CLOSE.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.Btn_COM_CLOSE.Location = new System.Drawing.Point(85, 220);
            this.Btn_COM_CLOSE.Name = "Btn_COM_CLOSE";
            this.Btn_COM_CLOSE.Size = new System.Drawing.Size(61, 26);
            this.Btn_COM_CLOSE.TabIndex = 10;
            this.Btn_COM_CLOSE.Text = "CLOSE";
            this.Btn_COM_CLOSE.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.Btn_COM_CLOSE.UseVisualStyleBackColor = true;
            // 
            // Btn_COM_OPEN
            // 
            this.Btn_COM_OPEN.Font = new System.Drawing.Font("Segoe UI Emoji", 9F);
            this.Btn_COM_OPEN.Location = new System.Drawing.Point(13, 221);
            this.Btn_COM_OPEN.Name = "Btn_COM_OPEN";
            this.Btn_COM_OPEN.Size = new System.Drawing.Size(61, 25);
            this.Btn_COM_OPEN.TabIndex = 9;
            this.Btn_COM_OPEN.Text = "OPEN";
            this.Btn_COM_OPEN.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.Btn_COM_OPEN.UseVisualStyleBackColor = true;
            // 
            // GBox_LogViewer
            // 
            this.GBox_LogViewer.Controls.Add(this.Btn_Clear_Ethernetlog);
            this.GBox_LogViewer.Controls.Add(this.Tbox_Comport_ReceivedLog);
            this.GBox_LogViewer.Font = new System.Drawing.Font("굴림", 9F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Underline))));
            this.GBox_LogViewer.Location = new System.Drawing.Point(201, 12);
            this.GBox_LogViewer.Name = "GBox_LogViewer";
            this.GBox_LogViewer.Size = new System.Drawing.Size(376, 342);
            this.GBox_LogViewer.TabIndex = 51;
            this.GBox_LogViewer.TabStop = false;
            this.GBox_LogViewer.Text = ">> Received Viewer <<";
            // 
            // Btn_Clear_Ethernetlog
            // 
            this.Btn_Clear_Ethernetlog.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.Btn_Clear_Ethernetlog.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F);
            this.Btn_Clear_Ethernetlog.Location = new System.Drawing.Point(6, 313);
            this.Btn_Clear_Ethernetlog.Name = "Btn_Clear_Ethernetlog";
            this.Btn_Clear_Ethernetlog.Size = new System.Drawing.Size(364, 23);
            this.Btn_Clear_Ethernetlog.TabIndex = 31;
            this.Btn_Clear_Ethernetlog.Text = "Clear";
            this.Btn_Clear_Ethernetlog.UseVisualStyleBackColor = true;
            // 
            // Tbox_Comport_ReceivedLog
            // 
            this.Tbox_Comport_ReceivedLog.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.Tbox_Comport_ReceivedLog.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F);
            this.Tbox_Comport_ReceivedLog.Location = new System.Drawing.Point(6, 20);
            this.Tbox_Comport_ReceivedLog.Multiline = true;
            this.Tbox_Comport_ReceivedLog.Name = "Tbox_Comport_ReceivedLog";
            this.Tbox_Comport_ReceivedLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.Tbox_Comport_ReceivedLog.Size = new System.Drawing.Size(364, 290);
            this.Tbox_Comport_ReceivedLog.TabIndex = 27;
            // 
            // Btn_FW_Update
            // 
            this.Btn_FW_Update.Font = new System.Drawing.Font("Segoe UI Emoji", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_FW_Update.Location = new System.Drawing.Point(11, 45);
            this.Btn_FW_Update.Name = "Btn_FW_Update";
            this.Btn_FW_Update.Size = new System.Drawing.Size(548, 23);
            this.Btn_FW_Update.TabIndex = 52;
            this.Btn_FW_Update.Text = "F/W Update";
            this.Btn_FW_Update.UseVisualStyleBackColor = true;
            // 
            // Btn_StatusView
            // 
            this.Btn_StatusView.Location = new System.Drawing.Point(12, 273);
            this.Btn_StatusView.Name = "Btn_StatusView";
            this.Btn_StatusView.Size = new System.Drawing.Size(180, 23);
            this.Btn_StatusView.TabIndex = 53;
            this.Btn_StatusView.Text = "Status View";
            this.Btn_StatusView.UseVisualStyleBackColor = true;
            // 
            // Btn_ChangeCDC
            // 
            this.Btn_ChangeCDC.Location = new System.Drawing.Point(12, 302);
            this.Btn_ChangeCDC.Name = "Btn_ChangeCDC";
            this.Btn_ChangeCDC.Size = new System.Drawing.Size(88, 23);
            this.Btn_ChangeCDC.TabIndex = 54;
            this.Btn_ChangeCDC.Text = "Change CDC";
            this.Btn_ChangeCDC.UseVisualStyleBackColor = true;
            // 
            // GBox_FW
            // 
            this.GBox_FW.Controls.Add(this.Btn_loadhex);
            this.GBox_FW.Controls.Add(this.label6);
            this.GBox_FW.Controls.Add(this.Tbox_FileLoaction1);
            this.GBox_FW.Controls.Add(this.Btn_FW_Update);
            this.GBox_FW.Font = new System.Drawing.Font("굴림", 9F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Underline))));
            this.GBox_FW.Location = new System.Drawing.Point(12, 360);
            this.GBox_FW.Name = "GBox_FW";
            this.GBox_FW.Size = new System.Drawing.Size(565, 73);
            this.GBox_FW.TabIndex = 52;
            this.GBox_FW.TabStop = false;
            this.GBox_FW.Text = ">> Firmware Update <<";
            //
            // statusStrip1
            //
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsStatus,
            this.tsProgress});
            this.statusStrip1.Location = new System.Drawing.Point(0, 438);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Padding = new System.Windows.Forms.Padding(1, 0, 16, 0);
            this.statusStrip1.Size = new System.Drawing.Size(588, 22);
            this.statusStrip1.SizingGrip = false;
            this.statusStrip1.TabIndex = 100;
            //
            // tsStatus
            //
            this.tsStatus.Name = "tsStatus";
            this.tsStatus.Size = new System.Drawing.Size(369, 17);
            this.tsStatus.Spring = true;
            this.tsStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // tsProgress
            //
            this.tsProgress.Name = "tsProgress";
            this.tsProgress.Size = new System.Drawing.Size(200, 16);
            //
            // Btn_loadhex
            //
            this.Btn_loadhex.Font = new System.Drawing.Font("Segoe UI Emoji", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Btn_loadhex.Location = new System.Drawing.Point(533, 19);
            this.Btn_loadhex.Name = "Btn_loadhex";
            this.Btn_loadhex.Size = new System.Drawing.Size(26, 23);
            this.Btn_loadhex.TabIndex = 61;
            this.Btn_loadhex.Text = "...";
            this.Btn_loadhex.UseVisualStyleBackColor = true;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label6.Location = new System.Drawing.Point(8, 22);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(30, 15);
            this.label6.TabIndex = 60;
            this.label6.Text = ".hex";
            // 
            // Tbox_FileLoaction1
            // 
            this.Tbox_FileLoaction1.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.Tbox_FileLoaction1.Enabled = false;
            this.Tbox_FileLoaction1.Location = new System.Drawing.Point(44, 19);
            this.Tbox_FileLoaction1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.Tbox_FileLoaction1.Name = "Tbox_FileLoaction1";
            this.Tbox_FileLoaction1.Size = new System.Drawing.Size(483, 21);
            this.Tbox_FileLoaction1.TabIndex = 45;
            this.Tbox_FileLoaction1.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            // 
            // Btn_ChangeDFU
            // 
            this.Btn_ChangeDFU.Location = new System.Drawing.Point(106, 302);
            this.Btn_ChangeDFU.Name = "Btn_ChangeDFU";
            this.Btn_ChangeDFU.Size = new System.Drawing.Size(88, 23);
            this.Btn_ChangeDFU.TabIndex = 55;
            this.Btn_ChangeDFU.Text = "Change DFU";
            this.Btn_ChangeDFU.UseVisualStyleBackColor = true;
            // 
            // Btn_Func01
            // 
            this.Btn_Func01.Location = new System.Drawing.Point(12, 331);
            this.Btn_Func01.Name = "Btn_Func01";
            this.Btn_Func01.Size = new System.Drawing.Size(88, 23);
            this.Btn_Func01.TabIndex = 56;
            this.Btn_Func01.Text = "Function 01";
            this.Btn_Func01.UseVisualStyleBackColor = true;
            // 
            // Btn_Func02
            // 
            this.Btn_Func02.Location = new System.Drawing.Point(106, 331);
            this.Btn_Func02.Name = "Btn_Func02";
            this.Btn_Func02.Size = new System.Drawing.Size(88, 23);
            this.Btn_Func02.TabIndex = 57;
            this.Btn_Func02.Text = "Function 02";
            this.Btn_Func02.UseVisualStyleBackColor = true;
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(588, 460);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.Btn_Func02);
            this.Controls.Add(this.Btn_Func01);
            this.Controls.Add(this.Btn_ChangeDFU);
            this.Controls.Add(this.GBox_FW);
            this.Controls.Add(this.Btn_ChangeCDC);
            this.Controls.Add(this.Btn_StatusView);
            this.Controls.Add(this.GBox_LogViewer);
            this.Controls.Add(this.GBox_COMPORT_Setting);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "Form1";
            this.ShowIcon = false;
            this.Text = "ATmega32u2_CDC/DFU";
            this.GBox_COMPORT_Setting.ResumeLayout(false);
            this.GBox_COMPORT_Setting.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.GBox_LogViewer.ResumeLayout(false);
            this.GBox_LogViewer.PerformLayout();
            this.GBox_FW.ResumeLayout(false);
            this.GBox_FW.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.GroupBox GBox_COMPORT_Setting;
        private System.Windows.Forms.PictureBox pictureBox1;
        private System.Windows.Forms.Button Btn_COM_CLOSE;
        private System.Windows.Forms.Button Btn_COM_OPEN;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ComboBox cBoxParityBits;
        private System.Windows.Forms.ComboBox cBoxStopBits;
        private System.Windows.Forms.ComboBox cBoxDataBits;
        private System.Windows.Forms.ComboBox cBoxBaudRate;
        private System.Windows.Forms.ComboBox cBoxCOMPORT;
        private System.Windows.Forms.GroupBox GBox_LogViewer;
        private System.Windows.Forms.Button Btn_Clear_Ethernetlog;
        private System.Windows.Forms.TextBox Tbox_Comport_ReceivedLog;
        private System.Windows.Forms.Button Btn_FW_Update;
        private System.Windows.Forms.Button Btn_StatusView;
        private System.Windows.Forms.Button Btn_ChangeCDC;
        private System.Windows.Forms.GroupBox GBox_FW;
        private System.Windows.Forms.TextBox Tbox_FileLoaction1;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Button Btn_loadhex;
        private System.Windows.Forms.Button Btn_ChangeDFU;
        private System.Windows.Forms.Button Btn_Func01;
        private System.Windows.Forms.Button Btn_Func02;
        private System.Windows.Forms.Button Btn_Refresh;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel tsStatus;
        private System.Windows.Forms.ToolStripProgressBar tsProgress;
    }
}

