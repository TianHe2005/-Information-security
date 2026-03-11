using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace 信息安全
{
    
    public partial class safe_access : Form
    {
       
        private AccessControlQuery _accessControlQuery;
        private string _currentUser;
        public safe_access(string currentUser = "")
        {
            InitializeComponent();
            _accessControlQuery = new AccessControlQuery();
            _currentUser = currentUser;
        }
        
        
        private void safe_access_Load(object sender, EventArgs e)
        {

            // 加载数据到DataGridView

            LoadDataToDataGridView();

        }

        // 加载数据到DataGridView的方法
        private void LoadDataToDataGridView()
        {
            try
            {
                // 1. 获取所有普通用户列表
                var normalUsers = _accessControlQuery.GetNormalUsers();
                
                // 2. 获取所有对象列表
                var allObjectsList = _accessControlQuery.GetAllObjects();
                // 处理对象名，替换非法字符
                var allObjects = allObjectsList
                    .Select(objName =>
                    {
                        // 空值处理 + 替换列名不支持的特殊字符（避免列名无效/重复）
                        string processedObjName = objName ?? "未知对象";
                        return Regex.Replace(processedObjName, @"[\\/:*?""<>|]", "_"); // 替换非法字符为下划线
                    })
                    .Distinct() // 严格去重
                    .ToList();

                // 3. 获取所有权限记录并做基础空值校验
                var allPermissions = _accessControlQuery.GetAllPermissions();
                // 过滤掉空记录或关键字段为空的记录，且只保留普通用户的记录
                var validPermissions = allPermissions
                    .Where(p => p != null
                        && !string.IsNullOrEmpty(p["Subject"]?.ToString())
                        && !string.IsNullOrEmpty(p["Object"]?.ToString())
                        && normalUsers.Contains(p["Subject"].ToString())) // 只保留普通用户
                    .ToList();

                // 4. 按用户名分组，处理同一用户下重复对象的情况（保留最后一条/合并权限）
                var groupedByUser = validPermissions
                    .GroupBy(p => p["Subject"].ToString())
                    .ToDictionary(
                        g => g.Key,
                        // 内层字典：对象名→权限值，重复对象保留最后一条的权限（可根据需求改为合并）
                        g => g.GroupBy(p =>
                            {
                                // 处理对象名，替换非法字符
                                string objName = p["Object"]?.ToString() ?? "未知对象";
                                return Regex.Replace(objName, @"[\\/:*?""<>|]", "_");
                            })
                              .ToDictionary(
                                  og => og.Key,
                                  og => og.Last()["Right"]?.ToString() ?? string.Empty // 取最后一条的权限
                                                                                       // 若需合并权限：og => string.Join(",", og.Select(x => x["Right"]?.ToString() ?? ""))
                              )
                    );

                // 4. 创建DataTable并初始化列（先检查列名是否已存在，避免重复添加）
                DataTable dt = new DataTable();

                // 添加选择框列（先检查是否已存在）
                if (!dt.Columns.Contains("选择"))
                {
                    dt.Columns.Add("选择", typeof(bool));
                }

                // 添加用户名列（先检查是否已存在）
                if (!dt.Columns.Contains("用户名"))
                {
                    dt.Columns.Add("用户名", typeof(string));
                }

                // 按所有唯一对象名添加列（第三列及以后，严格检查列名重复）
                foreach (var obj in allObjects)
                {
                    if (!dt.Columns.Contains(obj)) // 关键：添加前检查列名是否已存在
                    {
                        dt.Columns.Add(obj, typeof(string));
                    }
                }

                // 5. 确保所有普通用户都在groupedByUser中，即使他们没有任何权限记录
                foreach (var user in normalUsers)
                {
                    if (!groupedByUser.ContainsKey(user))
                    {
                        // 添加空的权限记录
                        groupedByUser[user] = new Dictionary<string, string>();
                    }
                }

                // 6. 填充数据行
                if (groupedByUser.Count == 0)
                {
                    // 无数据时添加空行
                    var emptyRow = dt.NewRow();
                    emptyRow["选择"] = false;
                    emptyRow["用户名"] = string.Empty;
                    // 所有对象列填充空值
                    foreach (var obj in allObjects)
                    {
                        emptyRow[obj] = string.Empty;
                    }
                    dt.Rows.Add(emptyRow);
                }
                else
                {
                    // 遍历每个用户，生成一行数据
                    foreach (var userGroup in groupedByUser)
                    {
                        var row = dt.NewRow();
                        // 选择框默认未选
                        row["选择"] = false;
                        // 填充用户名（空值校验）
                        row["用户名"] = string.IsNullOrEmpty(userGroup.Key) ? string.Empty : userGroup.Key;

                        // 填充该用户各对象的权限值
                        foreach (var obj in allObjects)
                        {
                            // 有该对象的权限则填值，无则填空（空值校验）
                            string rightValue = userGroup.Value.TryGetValue(obj, out var val)
                                ? (val ?? string.Empty)
                                : string.Empty;
                            row[obj] = rightValue;
                        }

                        dt.Rows.Add(row);
                    }
                }

                // 6. 绑定数据到DataGridView并设置样式
                // 先解绑再绑定，避免重复绑定导致的异常
                dataGridView1.DataSource = null;
                dataGridView1.DataSource = dt;

                // 设置选择框列属性
                if (dataGridView1.Columns["选择"] != null)
                {
                    dataGridView1.Columns["选择"].ReadOnly = false;
                    dataGridView1.Columns["选择"].Width = 50;
                }

                // 设置用户名列宽度
                if (dataGridView1.Columns["用户名"] != null)
                {
                    dataGridView1.Columns["用户名"].Width = 100;
                }

                // 自动调整对象列宽度（可选）
                foreach (var obj in allObjects)
                {
                    if (dataGridView1.Columns[obj] != null)
                    {
                        dataGridView1.Columns[obj].Width = 80;
                    }
                }

                // 可选：设置DataGridView只读（除选择框外）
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
                // 捕获完整的异常信息，方便定位问题
                string errorMsg = $"加载数据失败：\n\n错误消息：{ex.Message}\n\n详细信息：{ex.StackTrace}";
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
                    // 获取用户名
                    string subject = row["用户名"].ToString();
                    
                    // 删除该用户的所有权限记录和Access_Control文档
                    _accessControlQuery.DeleteSubject(subject);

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

        private void button3_Click(object sender, EventArgs e)
        {
            safe_shouquan frm = new safe_shouquan();
            // 订阅事件
            frm.PermissionAdded += (s, args) => {
                // 更新DataGridView中的数据
                LoadDataToDataGridView();
            };
            frm.ShowDialog();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}