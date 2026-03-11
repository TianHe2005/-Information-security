using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 信息安全
{
    public partial class safe_shouquan : Form
    {
        // 定义事件
        public event EventHandler PermissionAdded;
        
        private List<string> _currentObjects1; // 保存comboBox1的当前Object列表，用于比较是否有变化
        private List<string> _currentObjects2; // 保存comboBox2的当前Object列表，用于比较是否有变化
        private List<string> _currentSubjects; // 保存当前Subject列表，用于比较是否有变化
        private AccessControlQuery _accessControlQuery;
        public safe_shouquan()
        {
            InitializeComponent();
            _accessControlQuery = new AccessControlQuery();
        }

        private void safe_shouquan_Load(object sender, EventArgs e)
        {
            // 加载所有Object到comboBox1
            UpdateComboBox1();
            //加载所有sbject到comboBox2
            UpdateComboBox2();
            // 移除加载MongoDB数据到dataGridView1的调用
        }
        // 移除加载MongoDB数据到dataGridView1的方法
        /*
        private void LoadDataToDataGridView()
        {
            try
            {
                // 添加空引用检查，确保dataGridView1已经初始化
                if (dataGridView1 == null)
                {
                    MessageBox.Show("DataGridView控件尚未初始化", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                
                // 获取所有权限记录
                var allPermissions = _accessControlQuery.GetAllPermissions();
                
                // 创建DataTable
                DataTable dt = new DataTable();
                dt.Columns.Add("Subject", typeof(string));
                dt.Columns.Add("Object", typeof(string));
                dt.Columns.Add("Right", typeof(string));
                
                // 将数据添加到DataTable
                foreach (var permission in allPermissions)
                {
                    dt.Rows.Add(permission["Subject"], permission["Object"], permission["Right"]);
                }
                
                // 绑定到DataGridView
                dataGridView1.DataSource = dt;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        */
        private void UpdateComboBox1()
        {
            try
            {
                var allObjects = _accessControlQuery.GetAllObjects();

                // 检查Object列表是否有变化
                bool hasChanges = false;
                if (_currentObjects1 == null || _currentObjects1.Count != allObjects.Count)
                {
                    hasChanges = true;
                }
                else
                {
                    // 比较列表内容是否相同
                    for (int i = 0; i < allObjects.Count; i++)
                    {
                        if (_currentObjects1[i] != allObjects[i])
                        {
                            hasChanges = true;
                            break;
                        }
                    }
                }

                if (hasChanges)
                {
                    // 保存当前选中的Object
                    string selectedObject = comboBox1.SelectedItem?.ToString();

                    // 更新数据源
                    comboBox1.DataSource = allObjects;

                    // 恢复之前的选择
                    if (!string.IsNullOrEmpty(selectedObject) && allObjects.Contains(selectedObject))
                    {
                        comboBox1.SelectedItem = selectedObject;
                    }
                    else
                    {
                        comboBox1.Text = "Object";
                    }

                    // 更新当前Object列表
                    _currentObjects1 = new List<string>(allObjects);
                }
            }
            catch (Exception ex)
            {
                // 忽略定时器更新时的错误，避免影响用户体验
            }
        }
        private void UpdateComboBox2()
        {
            try
            {
                // 获取所有主体
                var allSubjects = _accessControlQuery.GetAllSubjects();
                
                // 调试：输出获取到的主体数量和内容
                System.Diagnostics.Debug.WriteLine($"UpdateComboBox2 - 获取到的主体数量: {allSubjects.Count}");
                System.Diagnostics.Debug.WriteLine($"UpdateComboBox2 - 获取到的主体: {string.Join(", ", allSubjects)}");
                
                // 检查是否真的获取到主体
                if (allSubjects.Count == 0)
                {
                    // 直接设置数据源，即使列表为空
                    comboBox2.DataSource = new List<string>(allSubjects);
                    comboBox2.Text = "Subject";
                    _currentSubjects = new List<string>(allSubjects);
                    MessageBox.Show("UpdateComboBox2 - 未获取到任何主体", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 检查Subject列表是否有变化
                bool hasChanges = false;
                if (_currentSubjects == null || _currentSubjects.Count != allSubjects.Count)
                {
                    hasChanges = true;
                    System.Diagnostics.Debug.WriteLine("UpdateComboBox2 - 主体数量变化");
                }
                else
                {
                    // 改进比较逻辑：使用Except方法检查两个列表是否包含相同的元素，不考虑顺序
                    bool listsEqual = !_currentSubjects.Except(allSubjects).Any() && !allSubjects.Except(_currentSubjects).Any();
                    if (!listsEqual)
                    {
                        hasChanges = true;
                        System.Diagnostics.Debug.WriteLine("UpdateComboBox2 - 主体内容变化");
                    }
                }

                if (hasChanges)
                {
                    // 保存当前选中的Subject
                    string selectedSubject = comboBox2.SelectedItem?.ToString();
                    System.Diagnostics.Debug.WriteLine($"UpdateComboBox2 - 当前选中的主体: {selectedSubject}");

                    // 更新数据源
                    comboBox2.DataSource = new List<string>(allSubjects);
                    System.Diagnostics.Debug.WriteLine("UpdateComboBox2 - 已设置comboBox2.DataSource");

                    // 恢复之前的选择
                    if (!string.IsNullOrEmpty(selectedSubject) && allSubjects.Contains(selectedSubject))
                    {
                        comboBox2.SelectedItem = selectedSubject;
                        System.Diagnostics.Debug.WriteLine($"UpdateComboBox2 - 恢复选中的主体: {selectedSubject}");
                    }
                    else
                    {
                        comboBox2.Text = "Subject";
                        System.Diagnostics.Debug.WriteLine("UpdateComboBox2 - 未恢复选择，设置默认文本");
                    }

                    // 更新当前Subject列表
                    _currentSubjects = new List<string>(allSubjects);
                    System.Diagnostics.Debug.WriteLine("UpdateComboBox2 - 已更新_currentSubjects列表");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("UpdateComboBox2 - 主体列表无变化");
                }
            }
            catch (Exception ex)
            {
                // 显示错误信息，帮助调试
                MessageBox.Show($"UpdateComboBox2 失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"UpdateComboBox2 异常: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"异常堆栈: {ex.StackTrace}");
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

        // 触发权限添加事件的方法
        protected virtual void OnPermissionAdded(EventArgs e)
        {
            PermissionAdded?.Invoke(this, e);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // 获取comboBox1、2、3的选中值
                string selectedObject = comboBox1.SelectedItem?.ToString();
                string selectedSubject = comboBox2.SelectedItem?.ToString();
                string selectedRight = comboBox3.SelectedItem?.ToString();
                
                // 验证输入是否完整
                if (string.IsNullOrEmpty(selectedObject))
                {
                    MessageBox.Show("请选择Object", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                if (string.IsNullOrEmpty(selectedSubject))
                {
                    MessageBox.Show("请选择Subject", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                if (string.IsNullOrEmpty(selectedRight))
                {
                    MessageBox.Show("请选择权限", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                // 将数据存入MongoDB
                _accessControlQuery.AddPermission(selectedSubject, selectedObject, selectedRight);
                
                // 显示成功提示
                MessageBox.Show("权限添加成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                // 移除重新加载数据到dataGridView1的调用
                // LoadDataToDataGridView();
                
                // 触发权限添加成功事件
                OnPermissionAdded(EventArgs.Empty);
                
                // 可以选择重置或更新界面
                // comboBox1.Text = "Object";
                // comboBox2.Text = "Subject";
                // comboBox3.Text = "权限";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加权限失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                // 获取所有客体
                var allObjects = _accessControlQuery.GetAllObjects();
                
                // 可以在此处使用 allObjects 变量执行其他操作
                // 例如：更新其他控件、存储到变量中等
                
                // 示例：将所有客体列表记录到调试日志
                System.Diagnostics.Debug.WriteLine($"所有客体: {string.Join(", ", allObjects)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"获取所有客体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}