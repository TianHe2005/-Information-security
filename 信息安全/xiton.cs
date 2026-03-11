using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 信息安全
{
    public partial class xiton : Form
    {
        private AccessControlQuery _accessControlQuery;
        private string _currentUser; // 添加当前用户字段

        // 修改构造函数，接收当前用户名
        public xiton(string currentUser)
        {
            InitializeComponent();
            _accessControlQuery = new AccessControlQuery();
            _currentUser = currentUser;
        }

        // 添加shenji_access_Load方法，处理Form的Load事件
        private void shenji_access_Load(object sender, EventArgs e)
        {
            // 加载数据到DataGridView
            LoadDataToDataGridView();
        }

        // 加载数据到DataGridView
        private void LoadDataToDataGridView()
        {
            try
            {
                // 使用AccessControlQuery获取所有权限数据
                var allAccessControls = _accessControlQuery.GetAllAccessControls();
                
                // 1. 获取当前用户有的object列表
                List<string> currentUserObjects = new List<string>();
                var currentUserAccessControl = allAccessControls.FirstOrDefault(ac => ac.subject == _currentUser);
                if (currentUserAccessControl != null && currentUserAccessControl.Objects != null)
                {
                    foreach (var obj in currentUserAccessControl.Objects)
                    {
                        if (!string.IsNullOrEmpty(obj.@object) && !currentUserObjects.Contains(obj.@object))
                        {
                            currentUserObjects.Add(obj.@object);
                        }
                    }
                }
                
                // 2. 只获取普通用户用户名，使用AccessControlQuery的GetNormalUsers方法
                List<string> allUsers = _accessControlQuery.GetNormalUsers();
                
                // 3. 创建DataTable
                DataTable dt = new DataTable();
                
                // 4. 添加列：选择 -> 用户名 -> 当前用户有的object列
                dt.Columns.Add("选择", typeof(bool));
                dt.Columns.Add("用户名", typeof(string));
                
                // 5. 添加当前用户有的object作为列
                foreach (var obj in currentUserObjects)
                {
                    if (!dt.Columns.Contains(obj))
                    {
                        dt.Columns.Add(obj, typeof(string));
                    }
                }
                
                // 6. 填充数据行
                foreach (var user in allUsers)
                {
                    var row = dt.NewRow();
                    row["选择"] = false;
                    row["用户名"] = user;
                    
                    // 7. 查询该用户对每个当前用户object的权限Right值
                    foreach (var obj in currentUserObjects)
                    {
                        string right = string.Empty;
                        
                        // 查找该用户对应的AccessControl记录
                        var userAccessControl = allAccessControls.FirstOrDefault(ac => ac.subject == user);
                        if (userAccessControl != null && userAccessControl.Objects != null)
                        {
                            // 查找该object对应的权限记录
                            var objPermission = userAccessControl.Objects.FirstOrDefault(o => o.@object == obj);
                            if (objPermission != null)
                            {
                                right = objPermission.Right;
                            }
                        }
                        
                        row[obj] = right;
                    }
                    
                    dt.Rows.Add(row);
                }
                
                // 8. 设置DataSource
                dataGridView1.DataSource = null;
                dataGridView1.DataSource = dt;
                
                // 9. 设置列属性
                if (dataGridView1.Columns["选择"] != null)
                {
                    dataGridView1.Columns["选择"].DisplayIndex = 0;
                    dataGridView1.Columns["选择"].ReadOnly = false;
                    dataGridView1.Columns["选择"].Width = 50;
                }
                
                if (dataGridView1.Columns["用户名"] != null)
                {
                    dataGridView1.Columns["用户名"].DisplayIndex = 1;
                    dataGridView1.Columns["用户名"].Width = 100;
                }
                
                // 10. 设置资源列的显示顺序和宽度
                int displayIndex = 2;
                foreach (var obj in currentUserObjects)
                {
                    if (dataGridView1.Columns[obj] != null)
                    {
                        dataGridView1.Columns[obj].DisplayIndex = displayIndex++;
                        dataGridView1.Columns[obj].Width = 80;
                        dataGridView1.Columns[obj].ReadOnly = true;
                    }
                }
                
                // 11. 设置所有列（除了选择列）为只读
                foreach (DataGridViewColumn col in dataGridView1.Columns)
                {
                    if (col.Name != "选择")
                    {
                        col.ReadOnly = true;
                    }
                }
            }
            catch (Exception ex)
            {
                string errorMsg = $"加载数据失败：\n\n错误消息：{ex.Message}\n\n详细信息：{ex.StackTrace}";
                if (ex.InnerException != null)
                {
                    errorMsg += $"\n\n内部异常：{ex.InnerException.Message}";
                }
                MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // 打开shenji_add窗口并传递当前用户名
            xiton_add addForm = new xiton_add(_currentUser);
            
            // 只添加一次事件处理器，避免重复触发
            addForm.ResourceAdded += (s, args) => {
                try
                {
                    // 直接将新添加的资源信息添加到DataGridView中
                    AddNewResourceToDataGridView(args.Username, args.ResourceName, args.Right);
                    
                    // 只刷新显示，不重新加载整个数据表
                    dataGridView1.Refresh();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"更新数据视图失败: {ex.Message}", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            
            addForm.ShowDialog();
        }

        // 直接将新添加的资源信息添加到DataGridView中
        private void AddNewResourceToDataGridView(string username, string resourceName, string right)
        {
            try
            {
                // 刷新整个数据，确保数据一致性
                LoadDataToDataGridView();
            }
            catch (Exception ex)
            {
                string errorMsg = $"添加新资源到列表失败：\n\n错误消息：{ex.Message}\n\n详细信息：{ex.StackTrace}";
                if (ex.InnerException != null)
                {
                    errorMsg += $"\n\n内部异常：{ex.InnerException.Message}";
                }
                MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable dt = dataGridView1.DataSource as DataTable;
                if (dt == null)
                    return;

                // 获取当前用户拥有的所有资源列（跳过"选择"和"用户名"列）
                List<string> resourceColumns = new List<string>();
                foreach (DataColumn col in dt.Columns)
                {
                    if (col.ColumnName != "选择" && col.ColumnName != "用户名")
                    {
                        resourceColumns.Add(col.ColumnName);
                    }
                }

                if (resourceColumns.Count == 0)
                {
                    MessageBox.Show("当前没有可删除的资源", "提示", 
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // 显示资源选择对话框
                using (var selectForm = new Form())
                {
                    selectForm.Text = "选择要删除的资源";
                    selectForm.Size = new Size(400, 300);
                    selectForm.StartPosition = FormStartPosition.CenterParent;

                    // 添加列表框
                    var listBox = new ListBox();
                    listBox.Dock = DockStyle.Fill;
                    listBox.SelectionMode = SelectionMode.MultiExtended;
                    foreach (var resource in resourceColumns)
                    {
                        listBox.Items.Add(resource);
                    }
                    selectForm.Controls.Add(listBox);

                    // 添加按钮
                    var buttonPanel = new Panel();
                    buttonPanel.Dock = DockStyle.Bottom;
                    buttonPanel.Height = 40;
                    buttonPanel.BackColor = Color.LightGray;

                    var okButton = new Button();
                    okButton.Text = "确定删除";
                    okButton.Dock = DockStyle.Right;
                    okButton.Height = 30;
                    okButton.Click += (s, args) => selectForm.DialogResult = DialogResult.OK;
                    buttonPanel.Controls.Add(okButton);

                    var cancelButton = new Button();
                    cancelButton.Text = "取消";
                    cancelButton.Dock = DockStyle.Right;
                    cancelButton.Height = 30;
                    cancelButton.Margin = new Padding(0, 0, 10, 0);
                    cancelButton.Click += (s, args) => selectForm.DialogResult = DialogResult.Cancel;
                    buttonPanel.Controls.Add(cancelButton);

                    selectForm.Controls.Add(buttonPanel);

                    // 显示对话框
                    if (selectForm.ShowDialog(this) == DialogResult.OK && listBox.SelectedItems.Count > 0)
                    {
                        // 收集选中的资源
                        List<string> selectedResources = new List<string>();
                        foreach (var item in listBox.SelectedItems)
                        {
                            selectedResources.Add(item.ToString());
                        }

                        // 显示确认对话框
                        var result = MessageBox.Show($"确定要删除选中的 {selectedResources.Count} 个资源吗？\n\n这将删除所有用户对这些资源的权限。", 
                            "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        
                        if (result == DialogResult.Yes)
                        {
                            int deletedCount = 0;
                            
                            // 删除每个选中的资源
                            foreach (var resource in selectedResources)
                            {
                                try
                                {
                                    // 使用AccessControlQuery删除该资源的所有权限记录
                                    // 该方法会删除所有用户对该资源的权限
                                    _accessControlQuery.DeleteResourcePermissions(resource);
                                    deletedCount++;
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show($"删除资源 '{resource}' 失败: {ex.Message}", "错误",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }
                            
                            // 刷新数据
                            LoadDataToDataGridView();
                            
                            MessageBox.Show($"成功删除 {deletedCount} 个资源", "提示", 
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除资源失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void xiton_Load(object sender, EventArgs e)
        {
            LoadDataToDataGridView();
        }
    }
}