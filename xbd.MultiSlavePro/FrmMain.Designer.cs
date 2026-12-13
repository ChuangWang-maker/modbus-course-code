namespace xbd.MultiSlavePro
{
    partial class FrmMain
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.gb_Slave1 = new System.Windows.Forms.GroupBox();
            this.label5 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.gb_Slave2 = new System.Windows.Forms.GroupBox();
            this.label6 = new System.Windows.Forms.Label();
            this.lbl_Humidity = new System.Windows.Forms.Label();
            this.label8 = new System.Windows.Forms.Label();
            this.label9 = new System.Windows.Forms.Label();
            this.lbl_Temp = new System.Windows.Forms.Label();
            this.label11 = new System.Windows.Forms.Label();
            this.gb_Slave3 = new System.Windows.Forms.GroupBox();
            this.label12 = new System.Windows.Forms.Label();
            this.lbl_PreIn = new System.Windows.Forms.Label();
            this.label14 = new System.Windows.Forms.Label();
            this.label15 = new System.Windows.Forms.Label();
            this.lbl_PreOut = new System.Windows.Forms.Label();
            this.label17 = new System.Windows.Forms.Label();
            this.label18 = new System.Windows.Forms.Label();
            this.lbl_TempIn1 = new System.Windows.Forms.Label();
            this.label20 = new System.Windows.Forms.Label();
            this.label21 = new System.Windows.Forms.Label();
            this.lbl_TempIn2 = new System.Windows.Forms.Label();
            this.label23 = new System.Windows.Forms.Label();
            this.gb_Slave1.SuspendLayout();
            this.gb_Slave2.SuspendLayout();
            this.gb_Slave3.SuspendLayout();
            this.SuspendLayout();
            //
            // gb_Slave1：从站1 IO采集卡
            //
            this.gb_Slave1.Controls.Add(this.label5);
            this.gb_Slave1.Controls.Add(this.label4);
            this.gb_Slave1.Controls.Add(this.label3);
            this.gb_Slave1.Controls.Add(this.label2);
            this.gb_Slave1.Controls.Add(this.label1);
            this.gb_Slave1.Location = new System.Drawing.Point(12, 10);
            this.gb_Slave1.Name = "gb_Slave1";
            this.gb_Slave1.Size = new System.Drawing.Size(500, 65);
            this.gb_Slave1.TabIndex = 0;
            this.gb_Slave1.TabStop = false;
            this.gb_Slave1.Text = "从站1：IO采集卡";
            //
            // label1~label5：5 个 IO 通道指示灯，Tag 记着自己是第几路（0~4），轮询代码按 Tag 找结果里的第几个值
            //
            this.label1.BackColor = System.Drawing.Color.Red;
            this.label1.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.label1.Location = new System.Drawing.Point(40, 28);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(47, 33);
            this.label1.TabIndex = 0;
            this.label1.Tag = "0";
            this.label1.Click += new System.EventHandler(this.Common_Label_Click);
            this.label2.BackColor = System.Drawing.Color.Red;
            this.label2.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.label2.Location = new System.Drawing.Point(110, 28);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(47, 33);
            this.label2.TabIndex = 1;
            this.label2.Tag = "1";
            this.label2.Click += new System.EventHandler(this.Common_Label_Click);
            this.label3.BackColor = System.Drawing.Color.Red;
            this.label3.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.label3.Location = new System.Drawing.Point(180, 28);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(47, 33);
            this.label3.TabIndex = 2;
            this.label3.Tag = "2";
            this.label3.Click += new System.EventHandler(this.Common_Label_Click);
            this.label4.BackColor = System.Drawing.Color.Red;
            this.label4.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.label4.Location = new System.Drawing.Point(250, 28);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(47, 33);
            this.label4.TabIndex = 3;
            this.label4.Tag = "3";
            this.label4.Click += new System.EventHandler(this.Common_Label_Click);
            this.label5.BackColor = System.Drawing.Color.Red;
            this.label5.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.label5.Location = new System.Drawing.Point(320, 28);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(47, 33);
            this.label5.TabIndex = 4;
            this.label5.Tag = "4";
            this.label5.Click += new System.EventHandler(this.Common_Label_Click);
            //
            // gb_Slave2：从站2 温湿度变送器
            //
            this.gb_Slave2.Controls.Add(this.label11);
            this.gb_Slave2.Controls.Add(this.lbl_Temp);
            this.gb_Slave2.Controls.Add(this.label9);
            this.gb_Slave2.Controls.Add(this.label8);
            this.gb_Slave2.Controls.Add(this.lbl_Humidity);
            this.gb_Slave2.Controls.Add(this.label6);
            this.gb_Slave2.Location = new System.Drawing.Point(12, 82);
            this.gb_Slave2.Name = "gb_Slave2";
            this.gb_Slave2.Size = new System.Drawing.Size(500, 65);
            this.gb_Slave2.TabIndex = 1;
            this.gb_Slave2.TabStop = false;
            this.gb_Slave2.Text = "从站2：温湿度变送器";
            //
            // label6：湿度值文字
            //
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(20, 30);
            this.label6.Name = "label6";
            this.label6.TabIndex = 0;
            this.label6.Text = "湿度值：";
            //
            // lbl_Humidity：湿度值数值框
            //
            this.lbl_Humidity.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lbl_Humidity.Location = new System.Drawing.Point(85, 26);
            this.lbl_Humidity.Name = "lbl_Humidity";
            this.lbl_Humidity.Size = new System.Drawing.Size(50, 24);
            this.lbl_Humidity.TabIndex = 1;
            this.lbl_Humidity.Text = "0.0";
            this.lbl_Humidity.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label8：湿度单位 %
            //
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(140, 30);
            this.label8.Name = "label8";
            this.label8.TabIndex = 2;
            this.label8.Text = "%";
            //
            // label9：温度值文字
            //
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(200, 30);
            this.label9.Name = "label9";
            this.label9.TabIndex = 3;
            this.label9.Text = "温度值：";
            //
            // lbl_Temp：温度值数值框
            //
            this.lbl_Temp.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lbl_Temp.Location = new System.Drawing.Point(265, 26);
            this.lbl_Temp.Name = "lbl_Temp";
            this.lbl_Temp.Size = new System.Drawing.Size(50, 24);
            this.lbl_Temp.TabIndex = 4;
            this.lbl_Temp.Text = "0.0";
            this.lbl_Temp.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label11：温度单位 ℃
            //
            this.label11.AutoSize = true;
            this.label11.Location = new System.Drawing.Point(320, 30);
            this.label11.Name = "label11";
            this.label11.TabIndex = 5;
            this.label11.Text = "℃";
            //
            // gb_Slave3：从站3 200smart PLC
            //
            this.gb_Slave3.Controls.Add(this.label23);
            this.gb_Slave3.Controls.Add(this.lbl_TempIn2);
            this.gb_Slave3.Controls.Add(this.label21);
            this.gb_Slave3.Controls.Add(this.label20);
            this.gb_Slave3.Controls.Add(this.lbl_TempIn1);
            this.gb_Slave3.Controls.Add(this.label18);
            this.gb_Slave3.Controls.Add(this.label17);
            this.gb_Slave3.Controls.Add(this.lbl_PreOut);
            this.gb_Slave3.Controls.Add(this.label15);
            this.gb_Slave3.Controls.Add(this.label14);
            this.gb_Slave3.Controls.Add(this.lbl_PreIn);
            this.gb_Slave3.Controls.Add(this.label12);
            this.gb_Slave3.Location = new System.Drawing.Point(12, 154);
            this.gb_Slave3.Name = "gb_Slave3";
            this.gb_Slave3.Size = new System.Drawing.Size(500, 100);
            this.gb_Slave3.TabIndex = 2;
            this.gb_Slave3.TabStop = false;
            this.gb_Slave3.Text = "从站3：200smart PLC";
            //
            // label12：进口压力文字
            //
            this.label12.AutoSize = true;
            this.label12.Location = new System.Drawing.Point(20, 28);
            this.label12.Name = "label12";
            this.label12.TabIndex = 0;
            this.label12.Text = "进口压力：";
            //
            // lbl_PreIn：进口压力数值框
            //
            this.lbl_PreIn.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lbl_PreIn.Location = new System.Drawing.Point(95, 24);
            this.lbl_PreIn.Name = "lbl_PreIn";
            this.lbl_PreIn.Size = new System.Drawing.Size(50, 24);
            this.lbl_PreIn.TabIndex = 1;
            this.lbl_PreIn.Text = "0.0";
            this.lbl_PreIn.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label14：进口压力单位 bar
            //
            this.label14.AutoSize = true;
            this.label14.Location = new System.Drawing.Point(150, 28);
            this.label14.Name = "label14";
            this.label14.TabIndex = 2;
            this.label14.Text = "bar";
            //
            // label15：出口压力文字
            //
            this.label15.AutoSize = true;
            this.label15.Location = new System.Drawing.Point(220, 28);
            this.label15.Name = "label15";
            this.label15.TabIndex = 3;
            this.label15.Text = "出口压力：";
            //
            // lbl_PreOut：出口压力数值框
            //
            this.lbl_PreOut.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lbl_PreOut.Location = new System.Drawing.Point(295, 24);
            this.lbl_PreOut.Name = "lbl_PreOut";
            this.lbl_PreOut.Size = new System.Drawing.Size(50, 24);
            this.lbl_PreOut.TabIndex = 4;
            this.lbl_PreOut.Text = "0.0";
            this.lbl_PreOut.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label17：出口压力单位 bar
            //
            this.label17.AutoSize = true;
            this.label17.Location = new System.Drawing.Point(350, 28);
            this.label17.Name = "label17";
            this.label17.TabIndex = 5;
            this.label17.Text = "bar";
            //
            // label18：进口温度1文字
            //
            this.label18.AutoSize = true;
            this.label18.Location = new System.Drawing.Point(20, 65);
            this.label18.Name = "label18";
            this.label18.TabIndex = 6;
            this.label18.Text = "进口温度1：";
            //
            // lbl_TempIn1：进口温度1数值框
            //
            this.lbl_TempIn1.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lbl_TempIn1.Location = new System.Drawing.Point(95, 61);
            this.lbl_TempIn1.Name = "lbl_TempIn1";
            this.lbl_TempIn1.Size = new System.Drawing.Size(50, 24);
            this.lbl_TempIn1.TabIndex = 7;
            this.lbl_TempIn1.Text = "0.0";
            this.lbl_TempIn1.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label20：进口温度1单位 ℃
            //
            this.label20.AutoSize = true;
            this.label20.Location = new System.Drawing.Point(150, 65);
            this.label20.Name = "label20";
            this.label20.TabIndex = 8;
            this.label20.Text = "℃";
            //
            // label21：进口温度2文字
            //
            this.label21.AutoSize = true;
            this.label21.Location = new System.Drawing.Point(220, 65);
            this.label21.Name = "label21";
            this.label21.TabIndex = 9;
            this.label21.Text = "进口温度2：";
            //
            // lbl_TempIn2：进口温度2数值框
            //
            this.lbl_TempIn2.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lbl_TempIn2.Location = new System.Drawing.Point(295, 61);
            this.lbl_TempIn2.Name = "lbl_TempIn2";
            this.lbl_TempIn2.Size = new System.Drawing.Size(50, 24);
            this.lbl_TempIn2.TabIndex = 10;
            this.lbl_TempIn2.Text = "0.0";
            this.lbl_TempIn2.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label23：进口温度2单位 ℃
            //
            this.label23.AutoSize = true;
            this.label23.Location = new System.Drawing.Point(350, 65);
            this.label23.Name = "label23";
            this.label23.TabIndex = 11;
            this.label23.Text = "℃";
            //
            // FrmMain
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(524, 265);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
            this.MaximizeBox = false;
            this.Name = "FrmMain";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Modbus——一主多从项目案例";
            this.Controls.Add(this.gb_Slave1);
            this.Controls.Add(this.gb_Slave2);
            this.Controls.Add(this.gb_Slave3);
            this.gb_Slave1.ResumeLayout(false);
            this.gb_Slave1.PerformLayout();
            this.gb_Slave2.ResumeLayout(false);
            this.gb_Slave2.PerformLayout();
            this.gb_Slave3.ResumeLayout(false);
            this.gb_Slave3.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.GroupBox gb_Slave1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.GroupBox gb_Slave2;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Label lbl_Humidity;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Label lbl_Temp;
        private System.Windows.Forms.Label label11;
        private System.Windows.Forms.GroupBox gb_Slave3;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.Label lbl_PreIn;
        private System.Windows.Forms.Label label14;
        private System.Windows.Forms.Label label15;
        private System.Windows.Forms.Label lbl_PreOut;
        private System.Windows.Forms.Label label17;
        private System.Windows.Forms.Label label18;
        private System.Windows.Forms.Label lbl_TempIn1;
        private System.Windows.Forms.Label label20;
        private System.Windows.Forms.Label label21;
        private System.Windows.Forms.Label lbl_TempIn2;
        private System.Windows.Forms.Label label23;
    }
}
