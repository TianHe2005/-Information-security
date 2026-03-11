namespace 信息安全
{
    partial class SecurityPolicyManager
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
            this.buttonDeleteSubject = new System.Windows.Forms.Button();
            this.buttonUpdateSubject = new System.Windows.Forms.Button();
            this.buttonAddSubject = new System.Windows.Forms.Button();
            this.textBoxSubjectCategories = new System.Windows.Forms.TextBox();
            this.label5 = new System.Windows.Forms.Label();
            this.comboBoxSubjectRank = new System.Windows.Forms.ComboBox();
            this.label4 = new System.Windows.Forms.Label();
            this.textBoxSubjectName = new System.Windows.Forms.TextBox();
            this.label3 = new System.Windows.Forms.Label();
            this.dataGridViewSubjects = new System.Windows.Forms.DataGridView();
            this.label2 = new System.Windows.Forms.Label();
            this.tabPageObjects = new System.Windows.Forms.TabPage();
            this.groupBoxObjectDetail = new System.Windows.Forms.GroupBox();
            this.buttonDeleteObject = new System.Windows.Forms.Button();
            this.buttonUpdateObject = new System.Windows.Forms.Button();
            this.buttonAddObject = new System.Windows.Forms.Button();
            this.textBoxObjectCategories = new System.Windows.Forms.TextBox();
            this.label8 = new System.Windows.Forms.Label();
            this.comboBoxObjectRank = new System.Windows.Forms.ComboBox();
            this.label7 = new System.Windows.Forms.Label();
            this.textBoxObjectName = new System.Windows.Forms.TextBox();
            this.label6 = new System.Windows.Forms.Label();
            this.dataGridViewObjects = new System.Windows.Forms.DataGridView();
            this.label1 = new System.Windows.Forms.Label();
            this.buttonInitializeDB = new System.Windows.Forms.Button();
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
            this.tabControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl1.Location = new System.Drawing.Point(0, 35);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.Size = new System.Drawing.Size(800, 565);
            this.tabControl1.TabIndex = 0;
            // 
            // tabPageSubjects
            // 
            this.tabPageSubjects.Controls.Add(this.groupBoxSubjectDetail);
            this.tabPageSubjects.Controls.Add(this.dataGridViewSubjects);
            this.tabPageSubjects.Controls.Add(this.label2);
            this.tabPageSubjects.Location = new System.Drawing.Point(4, 24);
            this.tabPageSubjects.Name = "tabPageSubjects";
            this.tabPageSubjects.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageSubjects.Size = new System.Drawing.Size(792, 537);
            this.tabPageSubjects.TabIndex = 0;
            this.tabPageSubjects.Text = "主体管理";
            this.tabPageSubjects.UseVisualStyleBackColor = true;
            // 
            // groupBoxSubjectDetail
            // 
            this.groupBoxSubjectDetail.Controls.Add(this.buttonDeleteSubject);
            this.groupBoxSubjectDetail.Controls.Add(this.buttonUpdateSubject);
            this.groupBoxSubjectDetail.Controls.Add(this.buttonAddSubject);
            this.groupBoxSubjectDetail.Controls.Add(this.textBoxSubjectCategories);
            this.groupBoxSubjectDetail.Controls.Add(this.label5);
            this.groupBoxSubjectDetail.Controls.Add(this.comboBoxSubjectRank);
            this.groupBoxSubjectDetail.Controls.Add(this.label4);
            this.groupBoxSubjectDetail.Controls.Add(this.textBoxSubjectName);
            this.groupBoxSubjectDetail.Controls.Add(this.label3);
            this.groupBoxSubjectDetail.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.groupBoxSubjectDetail.Location = new System.Drawing.Point(0, 357);
            this.groupBoxSubjectDetail.Name = "groupBoxSubjectDetail";
            this.groupBoxSubjectDetail.Size = new System.Drawing.Size(792, 180);
            this.groupBoxSubjectDetail.TabIndex = 2;
            this.groupBoxSubjectDetail.TabStop = false;
            this.groupBoxSubjectDetail.Text = "主体详情";
            // 
            // buttonDeleteSubject
            // 
            this.buttonDeleteSubject.Enabled = false;
            this.buttonDeleteSubject.Location = new System.Drawing.Point(600, 130);
            this.buttonDeleteSubject.Name = "buttonDeleteSubject";
            this.buttonDeleteSubject.Size = new System.Drawing.Size(75, 23);
            this.buttonDeleteSubject.TabIndex = 8;
            this.buttonDeleteSubject.Text = "删除";
            this.buttonDeleteSubject.UseVisualStyleBackColor = true;
            this.buttonDeleteSubject.Click += new System.EventHandler(this.buttonDeleteSubject_Click);
            // 
            // buttonUpdateSubject
            // 
            this.buttonUpdateSubject.Enabled = false;
            this.buttonUpdateSubject.Location = new System.Drawing.Point(510, 130);
            this.buttonUpdateSubject.Name = "buttonUpdateSubject";
            this.buttonUpdateSubject.Size = new System.Drawing.Size(75, 23);
            this.buttonUpdateSubject.TabIndex = 7;
            this.buttonUpdateSubject.Text = "更新";
            this.buttonUpdateSubject.UseVisualStyleBackColor = true;
            this.buttonUpdateSubject.Click += new System.EventHandler(this.buttonUpdateSubject_Click);
            // 
            // buttonAddSubject
            // 
            this.buttonAddSubject.Location = new System.Drawing.Point(420, 130);
            this.buttonAddSubject.Name = "buttonAddSubject";
            this.buttonAddSubject.Size = new System.Drawing.Size(75, 23);
            this.buttonAddSubject.TabIndex = 6;
            this.buttonAddSubject.Text = "添加";
            this.buttonAddSubject.UseVisualStyleBackColor = true;
            this.buttonAddSubject.Click += new System.EventHandler(this.buttonAddSubject_Click);
            // 
            // textBoxSubjectCategories
            // 
            this.textBoxSubjectCategories.Location = new System.Drawing.Point(150, 75);
            this.textBoxSubjectCategories.Name = "textBoxSubjectCategories";
            this.textBoxSubjectCategories.Size = new System.Drawing.Size(300, 23);
            this.textBoxSubjectCategories.TabIndex = 5;
            this.textBoxSubjectCategories.TextChanged += new System.EventHandler(this.textBoxSubjectCategories_TextChanged);
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(30, 78);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(53, 15);
            this.label5.TabIndex = 4;
            this.label5.Text = "类别(C):";
            // 
            // comboBoxSubjectRank
            // 
            this.comboBoxSubjectRank.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxSubjectRank.FormattingEnabled = true;
            this.comboBoxSubjectRank.Items.AddRange(new object[] {
            "1-无密",
            "2-秘密",
            "3-机密",
            "4-绝密"});
            this.comboBoxSubjectRank.Location = new System.Drawing.Point(150, 45);
            this.comboBoxSubjectRank.Name = "comboBoxSubjectRank";
            this.comboBoxSubjectRank.Size = new System.Drawing.Size(121, 23);
            this.comboBoxSubjectRank.TabIndex = 3;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(30, 48);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(53, 15);
            this.label4.TabIndex = 2;
            this.label4.Text = "级别(R):";
            // 
            // textBoxSubjectName
            // 
            this.textBoxSubjectName.Location = new System.Drawing.Point(150, 15);
            this.textBoxSubjectName.Name = "textBoxSubjectName";
            this.textBoxSubjectName.Size = new System.Drawing.Size(300, 23);
            this.textBoxSubjectName.TabIndex = 1;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(30, 18);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(65, 15);
            this.label3.TabIndex = 0;
            this.label3.Text = "主体名称:";
            // 
            // dataGridViewSubjects
            // 
            this.dataGridViewSubjects.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewSubjects.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewSubjects.Location = new System.Drawing.Point(3, 18);
            this.dataGridViewSubjects.MultiSelect = false;
            this.dataGridViewSubjects.Name = "dataGridViewSubjects";
            this.dataGridViewSubjects.ReadOnly = true;
            this.dataGridViewSubjects.RowHeadersWidth = 51;
            this.dataGridViewSubjects.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewSubjects.Size = new System.Drawing.Size(786, 336);
            this.dataGridViewSubjects.TabIndex = 1;
            this.dataGridViewSubjects.SelectionChanged += new System.EventHandler(this.dataGridViewSubjects_SelectionChanged);
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Dock = System.Windows.Forms.DockStyle.Top;
            this.label2.Location = new System.Drawing.Point(3, 3);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(53, 15);
            this.label2.TabIndex = 0;
            this.label2.Text = "主体列表";
            // 
            // tabPageObjects
            // 
            this.tabPageObjects.Controls.Add(this.groupBoxObjectDetail);
            this.tabPageObjects.Controls.Add(this.dataGridViewObjects);
            this.tabPageObjects.Controls.Add(this.label6);
            this.tabPageObjects.Location = new System.Drawing.Point(4, 24);
            this.tabPageObjects.Name = "tabPageObjects";
            this.tabPageObjects.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageObjects.Size = new System.Drawing.Size(792, 537);
            this.tabPageObjects.TabIndex = 1;
            this.tabPageObjects.Text = "客体管理";
            this.tabPageObjects.UseVisualStyleBackColor = true;
            // 
            // groupBoxObjectDetail
            // 
            this.groupBoxObjectDetail.Controls.Add(this.buttonDeleteObject);
            this.groupBoxObjectDetail.Controls.Add(this.buttonUpdateObject);
            this.groupBoxObjectDetail.Controls.Add(this.buttonAddObject);
            this.groupBoxObjectDetail.Controls.Add(this.textBoxObjectCategories);
            this.groupBoxObjectDetail.Controls.Add(this.label8);
            this.groupBoxObjectDetail.Controls.Add(this.comboBoxObjectRank);
            this.groupBoxObjectDetail.Controls.Add(this.label7);
            this.groupBoxObjectDetail.Controls.Add(this.textBoxObjectName);
            this.groupBoxObjectDetail.Controls.Add(this.label6);
            this.groupBoxObjectDetail.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.groupBoxObjectDetail.Location = new System.Drawing.Point(0, 357);
            this.groupBoxObjectDetail.Name = "groupBoxObjectDetail";
            this.groupBoxObjectDetail.Size = new System.Drawing.Size(792, 180);
            this.groupBoxObjectDetail.TabIndex = 2;
            this.groupBoxObjectDetail.TabStop = false;
            this.groupBoxObjectDetail.Text = "客体详情";
            // 
            // buttonDeleteObject
            // 
            this.buttonDeleteObject.Enabled = false;
            this.buttonDeleteObject.Location = new System.Drawing.Point(600, 130);
            this.buttonDeleteObject.Name = "buttonDeleteObject";
            this.buttonDeleteObject.Size = new System.Drawing.Size(75, 23);
            this.buttonDeleteObject.TabIndex = 8;
            this.buttonDeleteObject.Text = "删除";
            this.buttonDeleteObject.UseVisualStyleBackColor = true;
            this.buttonDeleteObject.Click += new System.EventHandler(this.buttonDeleteObject_Click);
            // 
            // buttonUpdateObject
            // 
            this.buttonUpdateObject.Enabled = false;
            this.buttonUpdateObject.Location = new System.Drawing.Point(510, 130);
            this.buttonUpdateObject.Name = "buttonUpdateObject";
            this.buttonUpdateObject.Size = new System.Drawing.Size(75, 23);
            this.buttonUpdateObject.TabIndex = 7;
            this.buttonUpdateObject.Text = "更新";
            this.buttonUpdateObject.UseVisualStyleBackColor = true;
            this.buttonUpdateObject.Click += new System.EventHandler(this.buttonUpdateObject_Click);
            // 
            // buttonAddObject
            // 
            this.buttonAddObject.Location = new System.Drawing.Point(420, 130);
            this.buttonAddObject.Name = "buttonAddObject";
            this.buttonAddObject.Size = new System.Drawing.Size(75, 23);
            this.buttonAddObject.TabIndex = 6;
            this.buttonAddObject.Text = "添加";
            this.buttonAddObject.UseVisualStyleBackColor = true;
            this.buttonAddObject.Click += new System.EventHandler(this.buttonAddObject_Click);
            // 
            // textBoxObjectCategories
            // 
            this.textBoxObjectCategories.Location = new System.Drawing.Point(150, 75);
            this.textBoxObjectCategories.Name = "textBoxObjectCategories";
            this.textBoxObjectCategories.Size = new System.Drawing.Size(300, 23);
            this.textBoxObjectCategories.TabIndex = 5;
            this.textBoxObjectCategories.TextChanged += new System.EventHandler(this.textBoxObjectCategories_TextChanged);
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(30, 78);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(53, 15);
            this.label8.TabIndex = 4;
            this.label8.Text = "类别(C):";
            // 
            // comboBoxObjectRank
            // 
            this.comboBoxObjectRank.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxObjectRank.FormattingEnabled = true;
            this.comboBoxObjectRank.Items.AddRange(new object[] {
            "1-无密",
            "2-秘密",
            "3-机密",
            "4-绝密"});
            this.comboBoxObjectRank.Location = new System.Drawing.Point(150, 45);
            this.comboBoxObjectRank.Name = "comboBoxObjectRank";
            this.comboBoxObjectRank.Size = new System.Drawing.Size(121, 23);
            this.comboBoxObjectRank.TabIndex = 3;
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(30, 48);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(53, 15);
            this.label7.TabIndex = 2;
            this.label7.Text = "级别(R):";
            // 
            // textBoxObjectName
            // 
            this.textBoxObjectName.Location = new System.Drawing.Point(150, 15);
            this.textBoxObjectName.Name = "textBoxObjectName";
            this.textBoxObjectName.Size = new System.Drawing.Size(300, 23);
            this.textBoxObjectName.TabIndex = 1;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(30, 18);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(65, 15);
            this.label6.TabIndex = 0;
            this.label6.Text = "客体名称:";
            // 
            // dataGridViewObjects
            // 
            this.dataGridViewObjects.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewObjects.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewObjects.Location = new System.Drawing.Point(3, 18);
            this.dataGridViewObjects.MultiSelect = false;
            this.dataGridViewObjects.Name = "dataGridViewObjects";
            this.dataGridViewObjects.ReadOnly = true;
            this.dataGridViewObjects.RowHeadersWidth = 51;
            this.dataGridViewObjects.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewObjects.Size = new System.Drawing.Size(786, 336);
            this.dataGridViewObjects.TabIndex = 1;
            this.dataGridViewObjects.SelectionChanged += new System.EventHandler(this.dataGridViewObjects_SelectionChanged);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Dock = System.Windows.Forms.DockStyle.Top;
            this.label1.Location = new System.Drawing.Point(3, 3);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(53, 15);
            this.label1.TabIndex = 0;
            this.label1.Text = "客体列表";
            // 
            // buttonInitializeDB
            // 
            this.buttonInitializeDB.Location = new System.Drawing.Point(12, 7);
            this.buttonInitializeDB.Name = "buttonInitializeDB";
            this.buttonInitializeDB.Size = new System.Drawing.Size(75, 23);
            this.buttonInitializeDB.TabIndex = 1;
            this.buttonInitializeDB.Text = "初始化数据库";
            this.buttonInitializeDB.UseVisualStyleBackColor = true;
            this.buttonInitializeDB.Click += new System.EventHandler(this.buttonInitializeDB_Click);
            // 
            // SecurityPolicyManager
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 600);
            this.Controls.Add(this.tabControl1);
            this.Controls.Add(this.buttonInitializeDB);
            this.Name = "SecurityPolicyManager";
            this.Text = "安全策略管理";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.tabControl1.ResumeLayout(false);
            this.tabPageSubjects.ResumeLayout(false);
            this.tabPageSubjects.PerformLayout();
            this.groupBoxSubjectDetail.ResumeLayout(false);
            this.groupBoxSubjectDetail.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewSubjects)).EndInit();
            this.tabPageObjects.ResumeLayout(false);
            this.tabPageObjects.PerformLayout();
            this.groupBoxObjectDetail.ResumeLayout(false);
            this.groupBoxObjectDetail.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewObjects)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabPageSubjects;
        private System.Windows.Forms.TabPage tabPageObjects;
        private System.Windows.Forms.DataGridView dataGridViewSubjects;
        private System.Windows.Forms.DataGridView dataGridViewObjects;
        private System.Windows.Forms.GroupBox groupBoxSubjectDetail;
        private System.Windows.Forms.Button buttonDeleteSubject;
        private System.Windows.Forms.Button buttonUpdateSubject;
        private System.Windows.Forms.Button buttonAddSubject;
        private System.Windows.Forms.TextBox textBoxSubjectCategories;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.ComboBox comboBoxSubjectRank;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.TextBox textBoxSubjectName;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.GroupBox groupBoxObjectDetail;
        private System.Windows.Forms.Button buttonDeleteObject;
        private System.Windows.Forms.Button buttonUpdateObject;
        private System.Windows.Forms.Button buttonAddObject;
        private System.Windows.Forms.TextBox textBoxObjectCategories;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.ComboBox comboBoxObjectRank;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox textBoxObjectName;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button buttonInitializeDB;
    }
}