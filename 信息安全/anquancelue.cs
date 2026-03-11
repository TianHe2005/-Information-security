using Microsoft.VisualBasic.ApplicationServices;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Odbc;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
namespace 信息安全
{
    public partial class anquancelue : Form
    {
        private Subject _selectedSubject = null;
        private SecurableObject _selectedObject = null;
        private string ConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection Conn = null;
        public anquancelue()
        {
            InitializeComponent();
            InitializeComboBoxes();
        }

        private void InitializeComboBoxes()
        {
            // 初始化级别选择器
            

        }

        // 加载主体数据
        private void LoadSubjectsData()
        {
            try
            {
                // 从 MongoDB 获取所有主体(角色)映射
                var allSubjects = MACSecurityPolicyInitializer.GetAllSubjects();
                var roleMappings = new Dictionary<string, Tuple<int, List<string>>>();
                
                foreach (var subject in allSubjects)
                {
                    var categoriesList = subject.AccessClass.C.ToList();
                    roleMappings.Add(subject.Name, new Tuple<int, List<string>>(subject.AccessClass.R, categoriesList));
                }
                
                using (OdbcConnection conn = new OdbcConnection(ConnStr))
                {
                    conn.Open();
                    // 获取所有普通用户的 username 和 role
                    string query = "SELECT username, role FROM UserInfo WHERE user_type = '普通用户'";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        using (OdbcDataReader reader = cmd.ExecuteReader())
                        {
                            // 清空现有数据
                            dataGridViewSubjects.Rows.Clear();
                            
                            while (reader.Read())
                            {
                                string username = reader["username"].ToString();
                                object roleObj = reader["role"];
                                string role = string.Empty;
                                
                                // 安全处理 role 数据类型
                                if (roleObj != DBNull.Value)
                                {
                                    if (roleObj is int || roleObj is long)
                                    {
                                        role = roleObj.ToString();
                                    }
                                    else if (roleObj is string strRole)
                                    {
                                        role = strRole;
                                    }
                                    else
                                    {
                                        role = roleObj.ToString();
                                    }
                                }
                                
                                // 根据 role 获取对应的 R 和 C 值
                                int r = 0;
                                List<string> c = new List<string>();
                                
                                if (roleMappings.ContainsKey(role))
                                {
                                    var mapping = roleMappings[role];
                                    r = mapping.Item1;
                                    c = mapping.Item2;
                                }
                                
                                // 构建类别字符串，用逗号分隔
                                string categoriesStr = string.Join(", ", c);
                                
                                // 添加到 dataGridView
                                dataGridViewSubjects.Rows.Add(
                                    username,  // 用户
                                    r,         // R 值
                                    categoriesStr  // C 值，用逗号分隔
                                );
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载用户数据失败: {ex.Message}");
                MessageBox.Show($"加载用户数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 加载客体数据
        private void LoadObjectsData()
        {
            try
            {
                // 使用 AccessControlQuery 类从 MongoDB 查询数据
                AccessControlQuery query = new AccessControlQuery();
                
                // 查询所有权限记录
                var allAccessControls = query.GetAllAccessControls();
                
                // 清空现有数据
                dataGridViewObjects.Rows.Clear();
                
                // 使用字典存储唯一客体，键为客体名，值为包含 R 和 C 值的元组
                Dictionary<string, Tuple<int, string>> uniqueObjects = new Dictionary<string, Tuple<int, string>>();
                
                // 遍历所有权限记录，收集唯一客体
                foreach (var accessControl in allAccessControls)
                {
                    if (accessControl.Objects != null)
                    {
                        foreach (var obj in accessControl.Objects)
                        {
                            string objName = obj.@object;
                            int r = obj.AccessRank;
                            string categoriesStr = obj.AccessCategories;
                            
                            // 构建类别字符串，用逗号分隔
                            string categoriesDisplay = string.Empty;
                            if (!string.IsNullOrEmpty(categoriesStr))
                            {
                                List<string> c = categoriesStr.Split(',').ToList();
                                categoriesDisplay = string.Join(", ", c);
                            }
                            
                            // 只添加不存在的客体，确保唯一性
                            if (!uniqueObjects.ContainsKey(objName))
                            {
                                uniqueObjects.Add(objName, new Tuple<int, string>(r, categoriesDisplay));
                            }
                        }
                    }
                }
                
                // 将唯一客体添加到 dataGridView
                foreach (var uniqueObj in uniqueObjects)
                {
                    dataGridViewObjects.Rows.Add(
                        uniqueObj.Key,  // object 名
                        uniqueObj.Value.Item1,  // R 值
                        uniqueObj.Value.Item2  // C 值，用逗号分隔
                    );
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载客体数据失败: {ex.Message}");
                MessageBox.Show($"加载客体数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 初始化数据库按钮点击事件
        private async void buttonInitializeDB_Click(object sender, EventArgs e)
        {
            try
            {
                buttonInitializeDB.Enabled = false;
                buttonInitializeDB.Text = "初始化中...";

                // 初始化数据库
                await MACSecurityPolicyInitializer.InitializeDatabaseAsync();

                // 加载数据
                LoadSubjectsData();
                LoadObjectsData();

                buttonInitializeDB.Text = "初始化数据库";
                MessageBox.Show("数据库初始化成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"数据库初始化失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                buttonInitializeDB.Enabled = true;
            }
        }

        // 主体选择变化事件
        private void dataGridViewSubjects_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridViewSubjects.SelectedRows.Count > 0)
            {
                // 获取选中的主体
                _selectedSubject = dataGridViewSubjects.SelectedRows[0].Tag as Subject;

                // 填充表单 - 移除对不存在的textBoxSubjectName的引用
                if (_selectedSubject != null)
                {
                    // 设置级别
                    string rankText = $"{_selectedSubject.AccessClass.R}-{_selectedSubject.AccessClass.RankDescription}";
                }
            }
            else
            {
                // 清空选择
                _selectedSubject = null;
            }
        }

        // 客体选择变化事件
        private void dataGridViewObjects_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridViewObjects.SelectedRows.Count > 0)
            {
                // 获取选中的客体
                _selectedObject = dataGridViewObjects.SelectedRows[0].Tag as SecurableObject;

                // 填充表单
                if (_selectedObject != null)
                {
                    comboBoxObjectName.SelectedItem = _selectedObject.Name;
                    
                    // 设置级别
                    string rankText = $"{_selectedObject.AccessClass.R}-{_selectedObject.AccessClass.RankDescription}";
                    int rankIndex = comboBoxObjectRank.Items.IndexOf(rankText);
                    if (rankIndex >= 0)
                    {
                        comboBoxObjectRank.SelectedIndex = rankIndex;
                    }
                    
                    // 设置类别
                    textBoxObjectCategories.Text = string.Join(",", _selectedObject.AccessClass.C);
                    

                }
            }
            else
            {
                // 清空表单
                comboBoxObjectName.SelectedIndex = -1;
                comboBoxObjectRank.SelectedIndex = -1;
                textBoxObjectCategories.Clear();
                
                // 禁用按钮

                
                // 清空选择
                _selectedObject = null;
            }
        }


        // 更新主体按钮点击事件
        private async void buttonUpdateSubject_Click(object sender, EventArgs e)
        {
            if (_selectedSubject == null)
            {
                MessageBox.Show("请选择要更新的主体", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // 使用选中的主体名称，而不是尝试从可能不存在的textBoxSubjectName获取
                string username = _selectedSubject.Name;
                string _selectedrole = comboBox1role.Text.Trim();
                
                // 验证角色选择
                if (string.IsNullOrWhiteSpace(_selectedrole))
                {
                    MessageBox.Show("请选择角色", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (OdbcConnection conn = new OdbcConnection(ConnStr))
                {
                    conn.Open();
                    string query = "UPDATE UserInfo SET role = ? WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        // 添加参数，注意顺序：role在前，username在后
                        cmd.Parameters.AddWithValue("?", _selectedrole);
                        cmd.Parameters.AddWithValue("?", username);
                        
                        // 执行更新操作
                        int rowsAffected = cmd.ExecuteNonQuery();
                        
                        if (rowsAffected > 0)
                        {
                            // 刷新数据
                            LoadSubjectsData();
                            MessageBox.Show("主体更新成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("未找到匹配的主体，更新失败", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"更新主体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        // 添加客体按钮点击事件
        private async void buttonAddObject_Click(object sender, EventArgs e)
        {
            try
            {
                // 验证输入
                if (comboBoxObjectName.SelectedIndex == -1)
                {
                    MessageBox.Show("请从下拉框中选择客体名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (comboBoxObjectRank.SelectedIndex < 0)
                {
                    MessageBox.Show("请选择级别", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 创建新客体
                var obj = new SecurableObject
                {
                    Name = comboBoxObjectName.SelectedItem.ToString().Trim(),
                    AccessClass = new SecurityLabel
                    {
                        R = comboBoxObjectRank.SelectedIndex + 1, // 索引从0开始，级别从1开始
                        C = ParseCategories(textBoxObjectCategories.Text)
                    }
                };

                // 添加到数据库
                bool success = await MACSecurityPolicyInitializer.AddObjectAsync(obj);
                if (success)
                {
                    // 刷新数据
                    LoadObjectsData();
                    
                    // 清空表单
                    comboBoxObjectName.SelectedIndex = -1;
                    comboBoxObjectRank.SelectedIndex = -1;
                    textBoxObjectCategories.Clear();
                    
                    MessageBox.Show("客体添加成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("客体添加失败，可能已存在同名客体", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加客体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 更新客体按钮点击事件
        private async void buttonUpdateObject_Click(object sender, EventArgs e)
        {
            if (_selectedObject == null)
            {
                MessageBox.Show("请选择要更新的客体", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // 验证输入
                if (comboBoxObjectName.SelectedIndex == -1)
                {
                    MessageBox.Show("请从下拉框中选择客体名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (comboBoxObjectRank.SelectedIndex < 0)
                {
                    MessageBox.Show("请选择级别", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 更新客体
                _selectedObject.Name = comboBoxObjectName.SelectedItem.ToString().Trim();
                _selectedObject.AccessClass.R = comboBoxObjectRank.SelectedIndex + 1;
                _selectedObject.AccessClass.C = ParseCategories(textBoxObjectCategories.Text);

                // 检查是否有名称冲突
                var allObjects = MACSecurityPolicyInitializer.GetAllObjects();
                bool nameExists = allObjects.Any(o => o.Name == _selectedObject.Name && o != _selectedObject);
                
                if (nameExists)
                {
                    MessageBox.Show("客体名称已存在，请使用其他名称", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 更新到数据库
                await MACSecurityPolicy.Instance.AddOrUpdateObjectAsync(_selectedObject);
                
                // 刷新数据
                LoadObjectsData();
                
                MessageBox.Show("客体更新成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"更新客体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 删除客体按钮点击事件
        private async void buttonDeleteObject_Click(object sender, EventArgs e)
        {
            if (_selectedObject == null)
            {
                MessageBox.Show("请选择要删除的客体", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // 确认删除
                DialogResult result = MessageBox.Show(
                    $"确定要删除客体 '{_selectedObject.Name}' 吗？",
                    "确认删除",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result == DialogResult.Yes)
                {
                    // 调用删除方法
                    bool success = await MACSecurityPolicyInitializer.DeleteObjectAsync(_selectedObject.Name);
                    
                    if (success)
                    {
                        // 刷新数据
                        LoadObjectsData();
                        
                        // 清空表单
                        comboBoxObjectName.SelectedIndex = -1;
                        comboBoxObjectRank.SelectedIndex = -1;
                        textBoxObjectCategories.Clear();
                        
                        MessageBox.Show("客体删除成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("客体删除失败", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除客体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 解析类别文本框输入
        private HashSet<string> ParseCategories(string categoriesText)
        {
            var categories = new HashSet<string>();
            
            if (!string.IsNullOrWhiteSpace(categoriesText))
            {
                // 按逗号分割，去除空白
                var parts = categoriesText.Split(',')
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s));
                
                foreach (var part in parts)
                {
                    categories.Add(part);
                }
            }
            
            return categories;
        }

        // 表单加载事件
        private void anquancelue_Load(object sender, EventArgs e)
        {
            // 尝试加载现有数据
            LoadSubjectsData();
            LoadObjectsData();
            
            // 初始化comboBox1，显示所有普通用户
            LoadNormalUsersToComboBox();
            
            // 初始化comboBoxObjectName，显示所有客体
            LoadObjectsToComboBox();
        }
        
        // 加载所有客体到comboBoxObjectName
        private void LoadObjectsToComboBox()
        {
            try
            {
                // 使用 AccessControlQuery 类从 MongoDB 查询所有客体
                AccessControlQuery query = new AccessControlQuery();
                var allObjects = query.GetAllObjects();
                
                // 清空现有项
                comboBoxObjectName.Items.Clear();
                
                // 添加所有客体到comboBox
                foreach (var objName in allObjects)
                {
                    comboBoxObjectName.Items.Add(objName);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载客体到comboBoxObjectName失败: {ex.Message}");
                MessageBox.Show($"加载客体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // 加载所有普通用户到comboBox1
        private void LoadNormalUsersToComboBox()
        {
            try
            {
                using (OdbcConnection conn = new OdbcConnection(ConnStr))
                {
                    conn.Open();
                    string query = "SELECT username FROM UserInfo WHERE user_type = '普通用户'";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        // 清空现有项
                        comboBox1.Items.Clear();
                        
                        using (OdbcDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string username = reader["username"].ToString();
                                comboBox1.Items.Add(username);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载普通用户到comboBox1失败: {ex.Message}");
                MessageBox.Show($"加载普通用户失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 处理类别文本框变化事件
        

        private void textBoxObjectCategories_TextChanged(object sender, EventArgs e)
        {
            // 可以在这里添加实时验证逻辑
        }
        
        #region Windows Form Designer generated code
        


        #endregion

        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabPageSubjects;
        private System.Windows.Forms.GroupBox groupBoxSubjectDetail;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.DataGridView dataGridViewSubjects;
        private System.Windows.Forms.TabPage tabPageObjects;
        private System.Windows.Forms.GroupBox groupBoxObjectDetail;
        private System.Windows.Forms.TextBox textBoxObjectCategories;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.ComboBox comboBoxObjectRank;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.ComboBox comboBoxObjectName;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.DataGridView dataGridViewObjects;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button buttonInitializeDB;

        private void textBoxSubjectName_TextChanged(object sender, EventArgs e)
        {

        }

        private void dataGridViewSubjects_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                // 从 MongoDB 获取所有主体(角色)映射
                var allSubjects = MACSecurityPolicyInitializer.GetAllSubjects();
                var roleMappings = new Dictionary<string, Tuple<int, List<string>>>();
                
                foreach (var subject in allSubjects)
                {
                    var categoriesList = subject.AccessClass.C.ToList();
                    roleMappings.Add(subject.Name, new Tuple<int, List<string>>(subject.AccessClass.R, categoriesList));
                }
                
                using (OdbcConnection conn = new OdbcConnection(ConnStr))
                {
                    conn.Open();
                    // 获取所有用户的 username 和 role
                    string query = "SELECT username, role FROM UserInfo";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        using (OdbcDataReader reader = cmd.ExecuteReader())
                        {
                            // 清空现有数据
                            dataGridViewSubjects.Rows.Clear();
                            
                            while (reader.Read())
                            {
                                string username = reader["username"].ToString();
                                object roleObj = reader["role"];
                                string role = string.Empty;
                                
                                // 安全处理 role 数据类型
                                if (roleObj != DBNull.Value)
                                {
                                    if (roleObj is int || roleObj is long)
                                    {
                                        role = roleObj.ToString();
                                    }
                                    else if (roleObj is string strRole)
                                    {
                                        role = strRole;
                                    }
                                    else
                                    {
                                        role = roleObj.ToString();
                                    }
                                }
                                
                                // 根据 role 获取对应的 R 和 C 值
                                int r = 0;
                                List<string> c = new List<string>();
                                
                                if (roleMappings.ContainsKey(role))
                                {
                                    var mapping = roleMappings[role];
                                    r = mapping.Item1;
                                    c = mapping.Item2;
                                }
                                
                                // 构建类别字符串，用逗号分隔
                                string categoriesStr = string.Join(", ", c);
                                
                                // 添加到 dataGridView
                                dataGridViewSubjects.Rows.Add(
                                    username,  // 用户
                                    r,         // R 值
                                    categoriesStr  // C 值，用逗号分隔
                                );
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载用户数据失败: {ex.Message}");
                MessageBox.Show($"加载用户数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void tabPageSubjects_Click(object sender, EventArgs e)
        {

        }

        private void dataGridViewObjects_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                // 使用 AccessControlQuery 类从 MongoDB 查询数据
                AccessControlQuery query = new AccessControlQuery();
                
                // 查询所有权限记录
                var allAccessControls = query.GetAllAccessControls();
                
                // 清空现有数据
                dataGridViewObjects.Rows.Clear();
                
                foreach (var accessControl in allAccessControls)
                {
                    if (accessControl.Objects != null)
                    {
                        foreach (var obj in accessControl.Objects)
                        {
                            string objName = obj.@object;
                            int r = obj.AccessRank;
                            string categoriesStr = obj.AccessCategories;
                            
                            // 解析 C 值，用逗号分隔
                            List<string> c = new List<string>();
                            if (!string.IsNullOrEmpty(categoriesStr))
                            {
                                c = categoriesStr.Split(',').ToList();
                            }
                            
                            // 构建类别字符串，用逗号分隔
                            string categoriesDisplay = string.Join(", ", c);
                            
                            // 添加到 dataGridView
                            dataGridViewObjects.Rows.Add(
                                objName,  // object
                                r,         // R 值
                                categoriesDisplay  // C 值，用逗号分隔
                            );
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载客体数据失败: {ex.Message}");
                MessageBox.Show($"加载客体数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 验证输入
                if (comboBox1.SelectedIndex == -1)
                {
                    MessageBox.Show("请从comboBox1中选择要更新的主体", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                if (string.IsNullOrWhiteSpace(comboBox1role.Text))
                {
                    MessageBox.Show("请选择角色", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 2. 获取输入值
                string username = comboBox1.SelectedItem.ToString();
                string selectedRole = comboBox1role.Text.Trim();
                
                // 3. 执行数据库更新
                using (OdbcConnection conn = new OdbcConnection(ConnStr))
                {
                    conn.Open();
                    string query = "UPDATE UserInfo SET role = ? WHERE username = ?";
                    
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        // 添加参数，注意顺序：role在前，username在后
                        cmd.Parameters.AddWithValue("?", selectedRole);
                        cmd.Parameters.AddWithValue("?", username);
                        
                        // 执行更新操作
                        int rowsAffected = cmd.ExecuteNonQuery();
                        
                        if (rowsAffected > 0)
                        {
                            // 4. 刷新数据
                            LoadSubjectsData();
                            
                            // 5. 显示成功消息
                            MessageBox.Show($"用户 '{username}' 的角色已成功更新为 '{selectedRole}'", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            
                            // 6. 记录更新日志
                            System.Diagnostics.Debug.WriteLine($"[{DateTime.Now}] 用户 {username} 的角色已更新为 {selectedRole}");
                        }
                        else
                        {
                            // 未找到匹配的用户
                            MessageBox.Show($"未找到用户 '{username}'，更新失败", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 7. 处理异常
                MessageBox.Show($"更新主体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"更新主体失败: {ex.Message}");
            }
        }

        private void groupBoxSubjectDetail_Enter(object sender, EventArgs e)
        {

        }

        private void button4_Click(object sender, EventArgs e)
        {
            try
            {
                // 验证输入
                if (comboBoxObjectName.SelectedIndex == -1)
                {
                    MessageBox.Show("请从下拉框中选择客体名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 获取输入值
                String objectname2 = comboBoxObjectName.SelectedItem.ToString().Trim();
                String ObjectRank = comboBoxObjectRank.Text.Trim();
                String Categories = textBoxObjectCategories.Text.Trim();
                
                // 解析AccessRank
                int accessRank = 1; // 默认值
                if (!string.IsNullOrEmpty(ObjectRank))
                {
                    // 尝试从字符串中提取数字
                    if (int.TryParse(ObjectRank.Split('-')[0], out int rank))
                    {
                        accessRank = rank;
                    }
                }
                
                // 处理Categories格式，确保使用逗号分隔
                string accessCategories = Categories.Replace(", ", ",");
                
                // 使用AccessControlQuery类更新MongoDB数据
                AccessControlQuery query = new AccessControlQuery();
                query.UpdateObjectAccessInfo(objectname2, accessRank, accessCategories);
                
                // 刷新数据
                LoadObjectsData();

                MessageBox.Show("客体更新成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"更新客体失败: {ex.Message}");
                MessageBox.Show($"更新客体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void groupBoxObjectDetail_Enter(object sender, EventArgs e)
        {

        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }
}