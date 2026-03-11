namespace 信息安全
{
    partial class anquancelue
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
            this.tabControl1 = new System.Windows.Forms.TabControl();
            this.tabPageSubjects = new System.Windows.Forms.TabPage();
            this.groupBoxSubjectDetail = new System.Windows.Forms.GroupBox();
            this.button3 = new System.Windows.Forms.Button();
            this.comboBox1role = new System.Windows.Forms.ComboBox();
            this.label4 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.dataGridViewSubjects = new System.Windows.Forms.DataGridView();
            this.username23 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.R = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.C = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabPageObjects = new System.Windows.Forms.TabPage();
            this.groupBoxObjectDetail = new System.Windows.Forms.GroupBox();
            this.button4 = new System.Windows.Forms.Button();
            this.textBoxObjectCategories = new System.Windows.Forms.TextBox();
            this.label8 = new System.Windows.Forms.Label();
            this.comboBoxObjectRank = new System.Windows.Forms.ComboBox();
            this.label7 = new System.Windows.Forms.Label();
            this.comboBoxObjectName = new System.Windows.Forms.ComboBox();
            this.label6 = new System.Windows.Forms.Label();
            this.dataGridViewObjects = new System.Windows.Forms.DataGridView();
            this.object23 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.R1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.C1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.label1 = new System.Windows.Forms.Label();
            this.buttonInitializeDB = new System.Windows.Forms.Button();
            this.comboBox1 = new System.Windows.Forms.ComboBox();
            this.tabControl1.SuspendLayout();
            this.tabPageSubjects.SuspendLayout();
            this.groupBoxSubjectDetail.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewSubjects)).BeginInit();
            this.tabPageObjects.SuspendLayout();
            this.groupBoxObjectDetail.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewObjects)).BeginInit();
            this.SuspendLayout();
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabPageSubjects);
            this.tabControl1.Controls.Add(this.tabPageObjects);
            this.tabControl1.Location = new System.Drawing.Point(12, 54);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.Size = new System.Drawing.Size(789, 384);
            this.tabControl1.TabIndex = 0;
            // 
            // tabPageSubjects
            // 
            this.tabPageSubjects.Controls.Add(this.groupBoxSubjectDetail);
            this.tabPageSubjects.Controls.Add(this.dataGridViewSubjects);
            this.tabPageSubjects.Location = new System.Drawing.Point(4, 22);
            this.tabPageSubjects.Name = "tabPageSubjects";
            this.tabPageSubjects.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageSubjects.Size = new System.Drawing.Size(781, 358);
            this.tabPageSubjects.TabIndex = 0;
            this.tabPageSubjects.Text = "主体管理";
            this.tabPageSubjects.UseVisualStyleBackColor = true;
            this.tabPageSubjects.Click += new System.EventHandler(this.tabPageSubjects_Click);
            // 
            // groupBoxSubjectDetail
            // 
            this.groupBoxSubjectDetail.Controls.Add(this.comboBox1);
            this.groupBoxSubjectDetail.Controls.Add(this.button3);
            this.groupBoxSubjectDetail.Controls.Add(this.comboBox1role);
            this.groupBoxSubjectDetail.Controls.Add(this.label4);
            this.groupBoxSubjectDetail.Controls.Add(this.label3);
            this.groupBoxSubjectDetail.Location = new System.Drawing.Point(364, 12);
            this.groupBoxSubjectDetail.Name = "groupBoxSubjectDetail";
            this.groupBoxSubjectDetail.Size = new System.Drawing.Size(244, 334);
            this.groupBoxSubjectDetail.TabIndex = 0;
            this.groupBoxSubjectDetail.TabStop = false;
            this.groupBoxSubjectDetail.Text = "主体详情";
            this.groupBoxSubjectDetail.Enter += new System.EventHandler(this.groupBoxSubjectDetail_Enter);
            // 
            // button3
            // 
            this.button3.Location = new System.Drawing.Point(136, 204);
            this.button3.Name = "button3";
            this.button3.Size = new System.Drawing.Size(75, 23);
            this.button3.TabIndex = 9;
            this.button3.Text = "更新";
            this.button3.UseVisualStyleBackColor = true;
            this.button3.Click += new System.EventHandler(this.button3_Click);
            // 
            // comboBox1role
            // 
            this.comboBox1role.FormattingEnabled = true;
            this.comboBox1role.Items.AddRange(new object[] {
            "teacher",
            "student",
            "guest",
            "admin"});
            this.comboBox1role.Location = new System.Drawing.Point(20, 153);
            this.comboBox1role.Name = "comboBox1role";
            this.comboBox1role.Size = new System.Drawing.Size(121, 20);
            this.comboBox1role.TabIndex = 8;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(18, 116);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(35, 12);
            this.label4.TabIndex = 2;
            this.label4.Text = "role:";
            this.label4.Click += new System.EventHandler(this.label4_Click);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(18, 70);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(59, 12);
            this.label3.TabIndex = 0;
            this.label3.Text = "主体名称:";
            // 
            // dataGridViewSubjects
            // 
            this.dataGridViewSubjects.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewSubjects.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.username23,
            this.R,
            this.C});
            this.dataGridViewSubjects.Location = new System.Drawing.Point(6, 12);
            this.dataGridViewSubjects.Name = "dataGridViewSubjects";
            this.dataGridViewSubjects.RowTemplate.Height = 23;
            this.dataGridViewSubjects.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewSubjects.Size = new System.Drawing.Size(352, 334);
            this.dataGridViewSubjects.TabIndex = 1;
            this.dataGridViewSubjects.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dataGridViewSubjects_CellContentClick);
            this.dataGridViewSubjects.SelectionChanged += new System.EventHandler(this.dataGridViewSubjects_SelectionChanged);
            // 
            // username23
            // 
            this.username23.HeaderText = "username";
            this.username23.Name = "username23";
            // 
            // R
            // 
            this.R.HeaderText = "R";
            this.R.Name = "R";
            // 
            // C
            // 
            this.C.HeaderText = "C";
            this.C.Name = "C";
            // 
            // tabPageObjects
            // 
            this.tabPageObjects.Controls.Add(this.groupBoxObjectDetail);
            this.tabPageObjects.Controls.Add(this.dataGridViewObjects);
            this.tabPageObjects.Location = new System.Drawing.Point(4, 22);
            this.tabPageObjects.Name = "tabPageObjects";
            this.tabPageObjects.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageObjects.Size = new System.Drawing.Size(781, 358);
            this.tabPageObjects.TabIndex = 1;
            this.tabPageObjects.Text = "客体管理";
            this.tabPageObjects.UseVisualStyleBackColor = true;
            // 
            // groupBoxObjectDetail
            // 
            this.groupBoxObjectDetail.Controls.Add(this.button4);
            this.groupBoxObjectDetail.Controls.Add(this.textBoxObjectCategories);
            this.groupBoxObjectDetail.Controls.Add(this.label8);
            this.groupBoxObjectDetail.Controls.Add(this.comboBoxObjectRank);
            this.groupBoxObjectDetail.Controls.Add(this.label7);
            this.groupBoxObjectDetail.Controls.Add(this.comboBoxObjectName);
            this.groupBoxObjectDetail.Controls.Add(this.label6);
            this.groupBoxObjectDetail.Location = new System.Drawing.Point(447, 12);
            this.groupBoxObjectDetail.Name = "groupBoxObjectDetail";
            this.groupBoxObjectDetail.Size = new System.Drawing.Size(244, 334);
            this.groupBoxObjectDetail.TabIndex = 0;
            this.groupBoxObjectDetail.TabStop = false;
            this.groupBoxObjectDetail.Text = "客体详情";
            this.groupBoxObjectDetail.Enter += new System.EventHandler(this.groupBoxObjectDetail_Enter);
            // 
            // button4
            // 
            this.button4.Location = new System.Drawing.Point(136, 250);
            this.button4.Name = "button4";
            this.button4.Size = new System.Drawing.Size(75, 23);
            this.button4.TabIndex = 8;
            this.button4.Text = "更新";
            this.button4.UseVisualStyleBackColor = true;
            this.button4.Click += new System.EventHandler(this.button4_Click);
            // 
            // textBoxObjectCategories
            // 
            this.textBoxObjectCategories.Location = new System.Drawing.Point(18, 178);
            this.textBoxObjectCategories.Name = "textBoxObjectCategories";
            this.textBoxObjectCategories.Size = new System.Drawing.Size(193, 21);
            this.textBoxObjectCategories.TabIndex = 5;
            this.textBoxObjectCategories.TextChanged += new System.EventHandler(this.textBoxObjectCategories_TextChanged);
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(18, 162);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(59, 12);
            this.label8.TabIndex = 4;
            this.label8.Text = "类别 (C):";
            // 
            // comboBoxObjectRank
            // 
            this.comboBoxObjectRank.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxObjectRank.FormattingEnabled = true;
            this.comboBoxObjectRank.Items.AddRange(new object[] {
            "1",
            "2",
            "3",
            "4"});
            this.comboBoxObjectRank.Location = new System.Drawing.Point(18, 132);
            this.comboBoxObjectRank.Name = "comboBoxObjectRank";
            this.comboBoxObjectRank.Size = new System.Drawing.Size(193, 20);
            this.comboBoxObjectRank.TabIndex = 3;
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(18, 116);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(35, 12);
            this.label7.TabIndex = 2;
            this.label7.Text = "级别:";
            // 
            // comboBoxObjectName
            // 
            this.comboBoxObjectName.FormattingEnabled = true;
            this.comboBoxObjectName.Location = new System.Drawing.Point(18, 86);
            this.comboBoxObjectName.Name = "comboBoxObjectName";
            this.comboBoxObjectName.Size = new System.Drawing.Size(193, 20);
            this.comboBoxObjectName.TabIndex = 1;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(18, 70);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(59, 12);
            this.label6.TabIndex = 0;
            this.label6.Text = "客体名称:";
            // 
            // dataGridViewObjects
            // 
            this.dataGridViewObjects.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewObjects.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.object23,
            this.R1,
            this.C1});
            this.dataGridViewObjects.Location = new System.Drawing.Point(6, 12);
            this.dataGridViewObjects.Name = "dataGridViewObjects";
            this.dataGridViewObjects.RowTemplate.Height = 23;
            this.dataGridViewObjects.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewObjects.Size = new System.Drawing.Size(435, 334);
            this.dataGridViewObjects.TabIndex = 1;
            this.dataGridViewObjects.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dataGridViewObjects_CellContentClick);
            this.dataGridViewObjects.SelectionChanged += new System.EventHandler(this.dataGridViewObjects_SelectionChanged);
            // 
            // object23
            // 
            this.object23.HeaderText = "object";
            this.object23.Name = "object23";
            // 
            // R1
            // 
            this.R1.HeaderText = "R";
            this.R1.Name = "R1";
            // 
            // C1
            // 
            this.C1.HeaderText = "C";
            this.C1.Name = "C1";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(12, 9);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(59, 12);
            this.label1.TabIndex = 1;
            this.label1.Text = "客体列表:";
            // 
            // buttonInitializeDB
            // 
            this.buttonInitializeDB.Location = new System.Drawing.Point(12, 24);
            this.buttonInitializeDB.Name = "buttonInitializeDB";
            this.buttonInitializeDB.Size = new System.Drawing.Size(112, 23);
            this.buttonInitializeDB.TabIndex = 2;
            this.buttonInitializeDB.Text = "初始化数据库";
            this.buttonInitializeDB.UseVisualStyleBackColor = true;
            this.buttonInitializeDB.Click += new System.EventHandler(this.buttonInitializeDB_Click);
            // 
            // comboBox1
            // 
            this.comboBox1.FormattingEnabled = true;
            this.comboBox1.Location = new System.Drawing.Point(20, 93);
            this.comboBox1.Name = "comboBox1";
            this.comboBox1.Size = new System.Drawing.Size(121, 20);
            this.comboBox1.TabIndex = 10;
            this.comboBox1.SelectedIndexChanged += new System.EventHandler(this.comboBox1_SelectedIndexChanged);
            // 
            // anquancelue
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(863, 450);
            this.Controls.Add(this.buttonInitializeDB);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.tabControl1);
            this.Name = "anquancelue";
            this.Text = "安全策略管理";
            this.Load += new System.EventHandler(this.anquancelue_Load);
            this.tabControl1.ResumeLayout(false);
            this.tabPageSubjects.ResumeLayout(false);
            this.groupBoxSubjectDetail.ResumeLayout(false);
            this.groupBoxSubjectDetail.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewSubjects)).EndInit();
            this.tabPageObjects.ResumeLayout(false);
            this.groupBoxObjectDetail.ResumeLayout(false);
            this.groupBoxObjectDetail.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewObjects)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.DataGridViewTextBoxColumn username23;
        private System.Windows.Forms.DataGridViewTextBoxColumn R;
        private System.Windows.Forms.DataGridViewTextBoxColumn C;
        private System.Windows.Forms.DataGridViewTextBoxColumn object23;
        private System.Windows.Forms.DataGridViewTextBoxColumn R1;
        private System.Windows.Forms.DataGridViewTextBoxColumn C1;
        private System.Windows.Forms.ComboBox comboBox1role;
        private System.Windows.Forms.Button button3;
        private System.Windows.Forms.Button button4;
        private System.Windows.Forms.ComboBox comboBox1;
    }
}