namespace Seminar_Management
{
    partial class Dashboard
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
            panel1 = new Panel();
            label2 = new Label();
            button4 = new Button();
            button3 = new Button();
            button2 = new Button();
            button1 = new Button();
            pageContent = new Panel();
            panel4 = new Panel();
            label7 = new Label();
            label8 = new Label();
            panel3 = new Panel();
            label5 = new Label();
            label6 = new Label();
            panel2 = new Panel();
            label4 = new Label();
            label3 = new Label();
            panel1.SuspendLayout();
            pageContent.SuspendLayout();
            panel4.SuspendLayout();
            panel3.SuspendLayout();
            panel2.SuspendLayout();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.BackColor = Color.White;
            panel1.Controls.Add(label2);
            panel1.Controls.Add(button4);
            panel1.Controls.Add(button3);
            panel1.Controls.Add(button2);
            panel1.Controls.Add(button1);
            panel1.Location = new Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new Size(276, 721);
            panel1.TabIndex = 1;
            panel1.Paint += panel1_Paint;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            label2.Location = new Point(12, 117);
            label2.Name = "label2";
            label2.Size = new Size(62, 28);
            label2.TabIndex = 5;
            label2.Text = "Menu";
            // 
            // button4
            // 
            button4.Location = new Point(12, 592);
            button4.Name = "button4";
            button4.Size = new Size(250, 48);
            button4.TabIndex = 4;
            button4.Text = "Logout";
            button4.UseVisualStyleBackColor = true;
            button4.Click += button4_Click;
            // 
            // button3
            // 
            button3.Location = new Point(12, 308);
            button3.Name = "button3";
            button3.Size = new Size(250, 48);
            button3.TabIndex = 3;
            button3.Text = "Seminars";
            button3.UseVisualStyleBackColor = true;
            // 
            // button2
            // 
            button2.Location = new Point(12, 234);
            button2.Name = "button2";
            button2.Size = new Size(250, 48);
            button2.TabIndex = 2;
            button2.Text = "Attendance";
            button2.UseVisualStyleBackColor = true;
            button2.Click += button2_Click;
            // 
            // button1
            // 
            button1.Location = new Point(12, 161);
            button1.Name = "button1";
            button1.Size = new Size(250, 48);
            button1.TabIndex = 1;
            button1.Text = "Dashboard";
            button1.UseVisualStyleBackColor = true;
            // 
            // pageContent
            // 
            pageContent.BackColor = Color.WhiteSmoke;
            pageContent.Controls.Add(panel4);
            pageContent.Controls.Add(panel3);
            pageContent.Controls.Add(panel2);
            pageContent.Location = new Point(282, 0);
            pageContent.Name = "pageContent";
            pageContent.Size = new Size(1066, 721);
            pageContent.TabIndex = 2;
            pageContent.Paint += pageContent_Paint;
            // 
            // panel4
            // 
            panel4.BackColor = Color.Gainsboro;
            panel4.Controls.Add(label7);
            panel4.Controls.Add(label8);
            panel4.Location = new Point(742, 117);
            panel4.Name = "panel4";
            panel4.Size = new Size(250, 125);
            panel4.TabIndex = 3;
            panel4.Paint += panel4_Paint;
            // 
            // label7
            // 
            label7.AutoSize = true;
            label7.Font = new Font("Segoe UI", 25.8000011F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label7.Location = new Point(85, 13);
            label7.Name = "label7";
            label7.Size = new Size(75, 60);
            label7.TabIndex = 1;
            label7.Text = "94";
            // 
            // label8
            // 
            label8.AutoSize = true;
            label8.Font = new Font("Segoe UI", 13.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
            label8.Location = new Point(62, 73);
            label8.Name = "label8";
            label8.Size = new Size(123, 31);
            label8.TabIndex = 0;
            label8.Text = "Categories";
            // 
            // panel3
            // 
            panel3.BackColor = Color.Gainsboro;
            panel3.Controls.Add(label5);
            panel3.Controls.Add(label6);
            panel3.Location = new Point(405, 117);
            panel3.Name = "panel3";
            panel3.Size = new Size(250, 125);
            panel3.TabIndex = 2;
            panel3.Paint += panel3_Paint;
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Font = new Font("Segoe UI", 25.8000011F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label5.Location = new Point(85, 13);
            label5.Name = "label5";
            label5.Size = new Size(75, 60);
            label5.TabIndex = 1;
            label5.Text = "94";
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Font = new Font("Segoe UI", 13.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
            label6.Location = new Point(59, 73);
            label6.Name = "label6";
            label6.Size = new Size(132, 31);
            label6.TabIndex = 0;
            label6.Text = "Attendance";
            // 
            // panel2
            // 
            panel2.BackColor = Color.Gainsboro;
            panel2.Controls.Add(label4);
            panel2.Controls.Add(label3);
            panel2.Location = new Point(64, 117);
            panel2.Name = "panel2";
            panel2.Size = new Size(250, 125);
            panel2.TabIndex = 0;
            panel2.Paint += panel2_Paint;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Font = new Font("Segoe UI", 25.8000011F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label4.Location = new Point(85, 13);
            label4.Name = "label4";
            label4.Size = new Size(75, 60);
            label4.TabIndex = 1;
            label4.Text = "94";
            label4.Click += label4_Click;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Font = new Font("Segoe UI", 13.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
            label3.Location = new Point(71, 73);
            label3.Name = "label3";
            label3.Size = new Size(107, 31);
            label3.TabIndex = 0;
            label3.Text = "Seminars";
            // 
            // Dashboard
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1348, 670);
            Controls.Add(pageContent);
            Controls.Add(panel1);
            Name = "Dashboard";
            Text = "Dashboard";
            Load += Dashboard_Load;
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            pageContent.ResumeLayout(false);
            panel4.ResumeLayout(false);
            panel4.PerformLayout();
            panel3.ResumeLayout(false);
            panel3.PerformLayout();
            panel2.ResumeLayout(false);
            panel2.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel panel1;
        private Label label2;
        private Button button4;
        private Button button3;
        private Button button2;
        private Button button1;
        private Panel pageContent;
        private Panel panel2;
        private Panel panel4;
        private Label label7;
        private Label label8;
        private Panel panel3;
        private Label label5;
        private Label label6;
        private Label label4;
        private Label label3;
        private DataGridView events_table;
    }
}