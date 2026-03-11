using Microsoft.VisualBasic.ApplicationServices;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Odbc;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace 信息安全
{
    public partial class fangwen : Form
    {
        private string _userName;
        private AccessControlQuery _accessControlQuery;
        private Timer _updateTimer; // 定时器，用于实时更新资源列表
        private List<string> _currentObjects; // 保存当前资源列表，用于比较是否有变化
        private Label securityInfoLabel; // 安全信息显示标签
        private string ConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection Conn = null;

        public fangwen(String name)
        {
            InitializeComponent();
            _userName = name;
            _accessControlQuery = new AccessControlQuery();
            InitializeTimer();
        }

        private void fangwen_Load(object sender, EventArgs e)
        {
            LoadUserData();
            
            // 加载所有Object到comboBox1
            UpdateComboBox1();
        }
        
        // 初始化定时器
        private void InitializeTimer()
        {
            _updateTimer = new Timer();
            _updateTimer.Interval = 5000; // 设置更新间隔为5秒
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start(); // 启动定时器
        }
        
        // 定时器事件处理方法，定期更新comboBox1
        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateComboBox1();
        }
        
        private void UpdateComboBox1()
        {
            try
            {
                // 从MAC安全策略库获取所有客体（资源）
                var objects = _accessControlQuery.GetAllObjects();

                // 保存当前列表用于比较

                
                // 如果列表有变化，更新comboBox1
                if (_currentObjects == null || !_currentObjects.SequenceEqual(objects))
                {
                    _currentObjects = objects;
                    
                    // 清空并重新填充comboBox1
                    comboBox1.Items.Clear();

                        for (int i = 0; i < objects.Count; i++)
                        {
                            string obj = i < objects.Count ? objects[i] : string.Empty;

                            comboBox1.Items.Add(obj);
                        }
                        
                    
                    
                    // 如果有项目，选择第一个
                    if (comboBox1.Items.Count > 0)
                    {
                        comboBox1.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                // 静默处理错误，避免频繁弹出
                System.Diagnostics.Debug.WriteLine($"更新资源列表失败: {ex.Message}");
            }
        }
        
        // 加载用户的Objects和Right数据
        private void LoadUserData()
        {
            try
            {
                // 查询用户的对象列表
                var objects = _accessControlQuery.GetObjectsBySubject(_userName);
                // 查询用户的权限列表
                var rights = _accessControlQuery.GetUserRights(_userName);
                
                // 创建数据表格
                DataTable dt = new DataTable();
                
                // 添加选择框列（不可修改）
                dt.Columns.Add("选择", typeof(bool));
                
                dt.Columns.Add("对象", typeof(string));
                dt.Columns.Add("权限", typeof(string));
                
                // 填充数据
                for (int i = 0; i < Math.Max(objects.Count, rights.Count); i++)
                {
                    string obj = i < objects.Count ? objects[i] : string.Empty;
                    string right = i < rights.Count ? rights[i] : string.Empty;
                    dt.Rows.Add(false, obj, right);
                }
                
                // 绑定数据到DataGridView
                dataGridView1.DataSource = dt;
                
                // 设置选择框列为可编辑
                dataGridView1.Columns["选择"].ReadOnly = false;
                // 设置选择框列的宽度
                dataGridView1.Columns["选择"].Width = 50;
                
                // 更新安全信息标签
                UpdateSecurityInfoLabel();
                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载数据失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // 更新安全信息标签
        private void UpdateSecurityInfoLabel()
        {
            try
            {
                var securitySubject = MACSecurityPolicy.Instance.GetSubject(_userName);
                if (securitySubject != null)
                {
                    securityInfoLabel.Text = $"安全策略: DAC → MAC | 用户: {_userName} | 级别: {securitySubject.AccessClass}";
                    securityInfoLabel.ForeColor = Color.Blue;
                }
                else
                {
                    securityInfoLabel.Text = "安全策略: DAC → MAC | 用户信息未找到";
                    securityInfoLabel.ForeColor = Color.Red;
                }
            }
            catch (Exception ex)
            {
                securityInfoLabel.Text = $"安全策略加载错误: {ex.Message}";
                securityInfoLabel.ForeColor = Color.Red;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            create frm = new create( null, _userName);
            frm.ShowDialog();
            // 创建表单后重新加载数据
            LoadUserData();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            // 处理单元格点击事件，目前主要用于触发数据更新
            // 当用户点击单元格时，可以在这里添加额外的处理逻辑
        }

        private void button3_Click_1(object sender, EventArgs e)
        {
            try
            {
                DataTable dt = dataGridView1.DataSource as DataTable;
                if (dt == null)
                    return;

                // 获取所有选择框被选中的行
                List<DataRow> rowsToDelete = new List<DataRow>();
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    bool isSelected = (bool)dt.Rows[i]["选择"];
                    if (isSelected)
                    {
                        rowsToDelete.Add(dt.Rows[i]);
                    }
                }

                // 删除选中的行
                foreach (DataRow row in rowsToDelete)
                {
                    // 获取对象名称
                    string objectName = row["对象"].ToString();
                    
                    // 从数据库中删除权限记录
                    _accessControlQuery.DeleteAccessControlBySubjectAndObject(_userName, objectName);
                    
                    // 从DataTable中删除行
                    dt.Rows.Remove(row);
                }

                // 刷新DataGridView
                dataGridView1.DataSource = dt;
                
                MessageBox.Show("删除成功", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除数据失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 获取选中的Object
            string selectedObject = comboBox1.SelectedItem?.ToString();
            
            if (!string.IsNullOrEmpty(selectedObject))
            {
                // 可以在这里添加选择Object后的处理逻辑，例如显示该Object的详细信息或权限
            }
        }
        
        // 当表单关闭时，停止并释放定时器资源
        private void fangwen_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_updateTimer != null)
            {
                _updateTimer.Stop();
                _updateTimer.Dispose();
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {            
            try
            {
                // 获取comboBox1中选择的文件
                string selectedFile = comboBox1.SelectedItem?.ToString();
                // 获取comboBox2中选择的权限
                string requestedRight = comboBox2.SelectedItem?.ToString();
                
                // 验证输入
                if (string.IsNullOrEmpty(selectedFile))
                {
                    MessageBox.Show("请选择要访问的文件", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                if (string.IsNullOrEmpty(requestedRight))
                {
                    MessageBox.Show("请选择要执行的操作权限", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 构建文件路径
                // 获取资源路径的代码需要从数据库查询
                string fullFilePath = @"C:\Users\zjr\Desktop\cs\资源池\" +
                                  $"{selectedFile}.txt";
                System.Diagnostics.Debug.WriteLine($"数据库原始结果值: {fullFilePath}");


                // 确保文件存在
                if (!System.IO.File.Exists(fullFilePath))
                {
                    MessageBox.Show("文件不存在，请先创建文件", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                
                // 第一步：DAC访问控制检查（基于用户-资源权限矩阵）
                string dacPermission = _accessControlQuery.GetobjectUserRights(_userName , selectedFile);
                bool hasDACPermission = false;

                // 检查用户是否有对选定资源的DAC权限
                // 当客体权限为空时，禁止所有权限执行
                if (!string.IsNullOrEmpty(dacPermission) && dacPermission == requestedRight)
                {
                    hasDACPermission = true;
                }
                
                if (!hasDACPermission)
                {
                    MessageBox.Show($"DAC访问控制：用户 {_userName} 对资源 {selectedFile} 没有 {requestedRight} 权限",
                        "DAC权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }





                
                // 第二步：MAC访问控制检查（基于Bell-LaPadula模型）
                bool hasMACPermission = false;
                string macErrorMessage = "";
                int objectAccessRank = _accessControlQuery.GetObjectAccessRank(_userName, selectedFile);
                HashSet<string> objAccessCategories = _accessControlQuery.GetObjectAccessCategories(_userName, selectedFile);
                try
                {
                    hasMACPermission = MACSecurityPolicy.Instance.CanAccess(_userName, selectedFile, requestedRight, objectAccessRank, objAccessCategories);

                    if (!hasMACPermission)
                    {
                        MessageBox.Show($"MAC访问检查失败: 请检查R，C是否符合要求", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                }
                catch (Exception macEx)
                {
                    macErrorMessage = macEx.Message;
                    hasMACPermission = false;
                    Console.WriteLine($"MAC访问检查失败: {macEx.Message}");
                }

                
                // DAC和MAC检查都通过，执行访问操作
                try
                {
                    // 根据请求的权限类型执行相应操作
                    switch (requestedRight)
                    {
                        case "r": // 只读
                            using (System.IO.StreamReader reader = new System.IO.StreamReader(fullFilePath))
                            {
                                string readContent = reader.ReadToEnd();
                                // 创建只读文本框窗口
                                Form readForm = new Form();
                                readForm.Text = $"查看文件: {selectedFile} [MAC控制]";
                                readForm.Size = new Size(500, 400);
                                
                                TextBox readTextBox = new TextBox();
                                readTextBox.Dock = DockStyle.Fill;
                                readTextBox.Multiline = true;
                                readTextBox.ReadOnly = true;
                                readTextBox.ScrollBars = ScrollBars.Vertical;
                                readTextBox.Text = readContent;
                                
                                // 添加MAC信息显示
                                var readSubject = MACSecurityPolicy.Instance.GetSubject(_userName);
                                int readObjectAccessRank = _accessControlQuery.GetObjectAccessRank(_userName, selectedFile);
                                if (readSubject != null)
                                {
                                    Label macInfo = new Label();
                                    macInfo.Text = $"主体: {readSubject.Name} ({readSubject.AccessClass}) -> 客体: {selectedFile} (R{readObjectAccessRank})";
                                    macInfo.Dock = DockStyle.Top;
                                    macInfo.ForeColor = Color.Blue;
                                    readForm.Controls.Add(macInfo);
                                }
                                
                                readForm.Controls.Add(readTextBox);
                                readForm.ShowDialog();
                            }
                            break;
                            
                        case "w": // 只写
                            // 创建只写文本框窗口
                            Form writeForm = new Form();
                            writeForm.Text = $"写入文件: {selectedFile} [MAC控制]";
                            writeForm.Size = new Size(500, 400);
                            
                            // 添加提示标签
                            Label hintLabel = new Label();
                            hintLabel.Text = "请输入要写入的内容...";
                            hintLabel.Dock = DockStyle.Top;
                            hintLabel.TextAlign = ContentAlignment.MiddleLeft;
                            hintLabel.Padding = new Padding(5);
                            hintLabel.ForeColor = Color.Gray;
                            
                            // 添加MAC信息显示
                            var writeSubject = MACSecurityPolicy.Instance.GetSubject(_userName);
                            int writeObjectAccessRank = _accessControlQuery.GetObjectAccessRank(_userName, selectedFile);
                            if (writeSubject != null)
                            {
                                Label macInfo = new Label();
                                macInfo.Text = $"主体: {writeSubject.Name} ({writeSubject.AccessClass}) -> 客体: {selectedFile} (R{writeObjectAccessRank})";
                                macInfo.Dock = DockStyle.Top;
                                macInfo.ForeColor = Color.Blue;
                                writeForm.Controls.Add(macInfo);
                            }
                            
                            TextBox textBox = new TextBox();
                            textBox.Dock = DockStyle.Fill;
                            textBox.Multiline = true;
                            textBox.ScrollBars = ScrollBars.Vertical;
                            
                            // 文本框获得焦点时的事件处理
                            textBox.GotFocus += (s, args) => {
                                hintLabel.Visible = false;
                            };
                            
                            // 文本框失去焦点时的事件处理
                            textBox.LostFocus += (s, args) => {
                                if (string.IsNullOrEmpty(textBox.Text))
                                {
                                    hintLabel.Visible = true;
                                }
                            };
                            
                            Button saveWriteButton = new Button();
                            saveWriteButton.Text = "保存";
                            saveWriteButton.Dock = DockStyle.Bottom;
                            saveWriteButton.Click += (s, args) => 
                            {
                                try
                                {
                                    // MAC再次检查权限
                                    if (MACSecurityPolicy.Instance.CanAccess(_userName, selectedFile, "w", objectAccessRank, objAccessCategories))
                                    {
                                        using (System.IO.StreamWriter writer = new System.IO.StreamWriter(fullFilePath))
                                        {
                                            writer.Write(textBox.Text);
                                        }
                                        MessageBox.Show("文件写入成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                        writeForm.Close();
                                    }
                                    else
                                    {
                                        MessageBox.Show("权限验证失败，无法写入文件", "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show($"保存文件失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            };
                            
                            // 添加控件到窗口
                            writeForm.Controls.Add(saveWriteButton);
                            writeForm.Controls.Add(textBox);
                            writeForm.Controls.Add(hintLabel);
                            writeForm.ShowDialog();
                            break;
                            
                        case "rw": // 读写
                            string content;
                            // 先读取文件内容
                            using (System.IO.StreamReader reader = new System.IO.StreamReader(fullFilePath))
                            {
                                content = reader.ReadToEnd();
                            } // 这里确保文件被正确关闭
                            
                            // 创建读写文本框窗口
                            Form editForm = new Form();
                            editForm.Text = $"编辑文件: {selectedFile} [MAC控制]";
                            editForm.Size = new Size(500, 400);
                            
                            // 添加MAC信息显示
                            var readWriteSubject = MACSecurityPolicy.Instance.GetSubject(_userName);
                            int readWriteObjectAccessRank = _accessControlQuery.GetObjectAccessRank(_userName, selectedFile);
                            if (readWriteSubject != null)
                            {
                                Label macInfo = new Label();
                                macInfo.Text = $"主体: {readWriteSubject.Name} ({readWriteSubject.AccessClass}) -> 客体: {selectedFile} (R{readWriteObjectAccessRank})";
                                macInfo.Dock = DockStyle.Top;
                                macInfo.ForeColor = Color.Blue;
                                editForm.Controls.Add(macInfo);
                            }
                            
                            TextBox readWriteTextBox = new TextBox();
                            readWriteTextBox.Dock = DockStyle.Fill;
                            readWriteTextBox.Multiline = true;
                            readWriteTextBox.ScrollBars = ScrollBars.Vertical;
                            readWriteTextBox.Text = content;
                            
                            Button saveReadWriteButton = new Button();
                            saveReadWriteButton.Text = "保存";
                            saveReadWriteButton.Dock = DockStyle.Bottom;
                            saveReadWriteButton.Click += (s, args) => 
                            {
                                try
                                {
                                    // MAC再次检查权限
                                    if (MACSecurityPolicy.Instance.CanAccess(_userName, selectedFile, "rw", objectAccessRank, objAccessCategories))
                                    {
                                        // 使用独占模式写入文件
                                        using (System.IO.FileStream fileStream = new System.IO.FileStream(fullFilePath, 
                                            System.IO.FileMode.Truncate, System.IO.FileAccess.Write, System.IO.FileShare.None))
                                        using (System.IO.StreamWriter writer = new System.IO.StreamWriter(fileStream))
                                        {
                                            writer.Write(readWriteTextBox.Text);
                                        }
                                        MessageBox.Show("文件保存成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                        editForm.Close();
                                    }
                                    else
                                    {
                                        MessageBox.Show("权限验证失败，无法保存文件", "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show($"保存文件失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            };
                            
                            editForm.Controls.Add(readWriteTextBox);
                            editForm.Controls.Add(saveReadWriteButton);
                            editForm.ShowDialog();
                            break;
                            
                        case "x": // 执行
                            // MAC执行权限检查
                            if (MACSecurityPolicy.Instance.CanAccess(_userName, selectedFile, "x", objectAccessRank, objAccessCategories))
                            {
                                var execSubject = MACSecurityPolicy.Instance.GetSubject(_userName);
                                int execObjectAccessRank = _accessControlQuery.GetObjectAccessRank(_userName, selectedFile);
                                MessageBox.Show($"执行文件 '{selectedFile}'\n\n" +
                                    $"MAC验证通过:\n主体: {execSubject?.Name} ({execSubject?.AccessClass})\n" +
                                    $"客体: {selectedFile} (R{execObjectAccessRank})", 
                                    "执行", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                            else
                            {
                                MessageBox.Show("MAC权限验证失败，无法执行该文件", "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"文件访问失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"MAC访问检查失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 获取当前用户的前缀（用于文件名）
        /// </summary>
        private string GetUserPrefix()
        {
            return _userName;
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }
}