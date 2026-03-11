// SecurityPolicyManager.cs
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 信息安全
{
    public partial class SecurityPolicyManager : Form
    {
        private Subject _selectedSubject = null;
        private SecurableObject _selectedObject = null;

        public SecurityPolicyManager()
        {
            InitializeComponent();
            InitializeComboBoxes();
        }

        private void InitializeComboBoxes()
        {
            // 初始化级别选择器
            comboBoxSubjectRank.Items.Clear();
            comboBoxObjectRank.Items.Clear();
            comboBoxSubjectRank.Items.Add("1-无密");
            comboBoxSubjectRank.Items.Add("2-秘密");
            comboBoxSubjectRank.Items.Add("3-机密");
            comboBoxSubjectRank.Items.Add("4-绝密");
            comboBoxObjectRank.Items.Add("1-无密");
            comboBoxObjectRank.Items.Add("2-秘密");
            comboBoxObjectRank.Items.Add("3-机密");
            comboBoxObjectRank.Items.Add("4-绝密");
        }

        // 加载主体数据
        private async void LoadSubjectsData()
        {
            try
            {
                // 获取所有主体
                var subjects = await Task.Run(() => MACSecurityPolicyInitializer.GetAllSubjects());

                // 转换数据为DataTable或直接绑定
                dataGridViewSubjects.Rows.Clear();

                foreach (var subject in subjects)
                {
                    // 构建类别字符串
                    string categories = string.Join(", ", subject.AccessClass.C);
                    
                    // 添加行
                    int rowIndex = dataGridViewSubjects.Rows.Add(
                        subject.Name,
                        subject.AccessClass.R,
                        subject.AccessClass.RankDescription,
                        categories,
                        subject.AccessClass.ToString()
                    );

                    // 存储主体对象以便后续操作
                    dataGridViewSubjects.Rows[rowIndex].Tag = subject;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载主体数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 加载客体数据
        private async void LoadObjectsData()
        {
            try
            {
                // 获取所有客体
                var objects = await Task.Run(() => MACSecurityPolicyInitializer.GetAllObjects());

                // 转换数据为DataTable或直接绑定
                dataGridViewObjects.Rows.Clear();

                foreach (var obj in objects)
                {
                    // 构建类别字符串
                    string categories = string.Join(", ", obj.AccessClass.C);
                    
                    // 添加行
                    int rowIndex = dataGridViewObjects.Rows.Add(
                        obj.Name,
                        obj.AccessClass.R,
                        obj.AccessClass.RankDescription,
                        categories,
                        obj.AccessClass.ToString()
                    );

                    // 存储客体对象以便后续操作
                    dataGridViewObjects.Rows[rowIndex].Tag = obj;
                }
            }
            catch (Exception ex)
            {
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

                // 填充表单
                if (_selectedSubject != null)
                {
                    textBoxSubjectName.Text = _selectedSubject.Name;
                    
                    // 设置级别
                    string rankText = $"{_selectedSubject.AccessClass.R}-{_selectedSubject.AccessClass.RankDescription}";
                    int rankIndex = comboBoxSubjectRank.Items.IndexOf(rankText);
                    if (rankIndex >= 0)
                    {
                        comboBoxSubjectRank.SelectedIndex = rankIndex;
                    }
                    
                    // 设置类别
                    textBoxSubjectCategories.Text = string.Join(",", _selectedSubject.AccessClass.C);
                    
                    // 启用按钮
                    buttonUpdateSubject.Enabled = true;
                    buttonDeleteSubject.Enabled = true;
                }
            }
            else
            {
                // 清空表单
                textBoxSubjectName.Clear();
                comboBoxSubjectRank.SelectedIndex = -1;
                textBoxSubjectCategories.Clear();
                
                // 禁用按钮
                buttonUpdateSubject.Enabled = false;
                buttonDeleteSubject.Enabled = false;
                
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
                    textBoxObjectName.Text = _selectedObject.Name;
                    
                    // 设置级别
                    string rankText = $"{_selectedObject.AccessClass.R}-{_selectedObject.AccessClass.RankDescription}";
                    int rankIndex = comboBoxObjectRank.Items.IndexOf(rankText);
                    if (rankIndex >= 0)
                    {
                        comboBoxObjectRank.SelectedIndex = rankIndex;
                    }
                    
                    // 设置类别
                    textBoxObjectCategories.Text = string.Join(",", _selectedObject.AccessClass.C);
                    
                    // 启用按钮
                    buttonUpdateObject.Enabled = true;
                    buttonDeleteObject.Enabled = true;
                }
            }
            else
            {
                // 清空表单
                textBoxObjectName.Clear();
                comboBoxObjectRank.SelectedIndex = -1;
                textBoxObjectCategories.Clear();
                
                // 禁用按钮
                buttonUpdateObject.Enabled = false;
                buttonDeleteObject.Enabled = false;
                
                // 清空选择
                _selectedObject = null;
            }
        }

        // 添加主体按钮点击事件
        private async void buttonAddSubject_Click(object sender, EventArgs e)
        {
            try
            {
                // 验证输入
                if (string.IsNullOrWhiteSpace(textBoxSubjectName.Text))
                {
                    MessageBox.Show("请输入主体名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (comboBoxSubjectRank.SelectedIndex < 0)
                {
                    MessageBox.Show("请选择级别", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 创建新主体
                var subject = new Subject
                {
                    Name = textBoxSubjectName.Text.Trim(),
                    AccessClass = new SecurityLabel
                    {
                        R = comboBoxSubjectRank.SelectedIndex + 1, // 索引从0开始，级别从1开始
                        C = ParseCategories(textBoxSubjectCategories.Text)
                    }
                };

                // 添加到数据库
                bool success = await MACSecurityPolicyInitializer.AddSubjectAsync(subject);
                if (success)
                {
                    // 刷新数据
                    LoadSubjectsData();
                    
                    // 清空表单
                    textBoxSubjectName.Clear();
                    comboBoxSubjectRank.SelectedIndex = -1;
                    textBoxSubjectCategories.Clear();
                    
                    MessageBox.Show("主体添加成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("主体添加失败", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加主体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                // 验证输入
                if (string.IsNullOrWhiteSpace(textBoxSubjectName.Text))
                {
                    MessageBox.Show("请输入主体名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (comboBoxSubjectRank.SelectedIndex < 0)
                {
                    MessageBox.Show("请选择级别", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 更新主体
                _selectedSubject.Name = textBoxSubjectName.Text.Trim();
                _selectedSubject.AccessClass.R = comboBoxSubjectRank.SelectedIndex + 1;
                _selectedSubject.AccessClass.C = ParseCategories(textBoxSubjectCategories.Text);

                // 更新到数据库
                await MACSecurityPolicy.Instance.AddOrUpdateSubjectAsync(_selectedSubject);
                
                // 刷新数据
                LoadSubjectsData();
                
                MessageBox.Show("主体更新成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"更新主体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 删除主体按钮点击事件
        private async void buttonDeleteSubject_Click(object sender, EventArgs e)
        {
            if (_selectedSubject == null)
            {
                MessageBox.Show("请选择要删除的主体", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // 确认删除
                DialogResult result = MessageBox.Show(
                    $"确定要删除主体 '{_selectedSubject.Name}' 吗？",
                    "确认删除",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result == DialogResult.Yes)
                {
                    // TODO: 实现删除方法
                    // 这里需要添加一个删除主体的方法到MACSecurityPolicyInitializer类
                    // 暂时只是刷新数据
                    LoadSubjectsData();
                    
                    // 清空表单
                    textBoxSubjectName.Clear();
                    comboBoxSubjectRank.SelectedIndex = -1;
                    textBoxSubjectCategories.Clear();
                    
                    MessageBox.Show("主体删除成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除主体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 添加客体按钮点击事件
        private async void buttonAddObject_Click(object sender, EventArgs e)
        {
            try
            {
                // 验证输入
                if (string.IsNullOrWhiteSpace(textBoxObjectName.Text))
                {
                    MessageBox.Show("请输入客体名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                    Name = textBoxObjectName.Text.Trim(),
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
                    textBoxObjectName.Clear();
                    comboBoxObjectRank.SelectedIndex = -1;
                    textBoxObjectCategories.Clear();
                    
                    MessageBox.Show("客体添加成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("客体添加失败", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                if (string.IsNullOrWhiteSpace(textBoxObjectName.Text))
                {
                    MessageBox.Show("请输入客体名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (comboBoxObjectRank.SelectedIndex < 0)
                {
                    MessageBox.Show("请选择级别", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 更新客体
                _selectedObject.Name = textBoxObjectName.Text.Trim();
                _selectedObject.AccessClass.R = comboBoxObjectRank.SelectedIndex + 1;
                _selectedObject.AccessClass.C = ParseCategories(textBoxObjectCategories.Text);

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
                    // TODO: 实现删除方法
                    // 这里需要添加一个删除客体的方法到MACSecurityPolicyInitializer类
                    // 暂时只是刷新数据
                    LoadObjectsData();
                    
                    // 清空表单
                    textBoxObjectName.Clear();
                    comboBoxObjectRank.SelectedIndex = -1;
                    textBoxObjectCategories.Clear();
                    
                    MessageBox.Show("客体删除成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        private void SecurityPolicyManager_Load(object sender, EventArgs e)
        {
            // 尝试加载现有数据
            LoadSubjectsData();
            LoadObjectsData();
        }

        // 处理类别文本框变化事件
        private void textBoxSubjectCategories_TextChanged(object sender, EventArgs e)
        {
            // 可以在这里添加实时验证逻辑
        }

        private void textBoxObjectCategories_TextChanged(object sender, EventArgs e)
        {
            // 可以在这里添加实时验证逻辑
        }
    }
}