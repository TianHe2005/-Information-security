using Microsoft.VisualBasic.ApplicationServices;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Odbc;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static MongoDB.Driver.WriteConcern;

namespace 信息安全
{
    public partial class safe_add : Form
    {
        private AccessControlQuery _accessControlQuery;
        
        // 定义事件，用于通知safe_access.cs更新数据
        public event EventHandler UserAdded;
        // 数据库连接字符串，用于记录审计日志
        private string logConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection logConn = null;
        public safe_add()
        {
            InitializeComponent();
            _accessControlQuery = new AccessControlQuery();
        }

        private void safe_add_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {

            
                // 验证textBox1是否为空
                if (string.IsNullOrEmpty(textBox1.Text))
                {
                    MessageBox.Show("请输入要添加的用户", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                // 获取输入的用户名
                string username = textBox1.Text;
                string role = comboBox1.Text;

                // 检查用户是否是数据库中存在的普通用户
                List<string> normalUsers = _accessControlQuery.GetNormalUsers();
                if (!normalUsers.Contains(username))
                {
                    MessageBox.Show("输入的用户不是数据库中存在的普通用户", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                // 初始化数据库连接
                if (logConn == null || logConn.State != ConnectionState.Open)
                {
                    logConn = new OdbcConnection(logConnStr);
                    logConn.Open();
                }

                // 准备SQL插入语句
                string query = "UPDATE UserInfo SET role = ? WHERE username = ?";

                using (OdbcCommand cmd = new OdbcCommand(query, logConn))
                {
                    // 记录密码复杂度检查通过的日志
                    Console.WriteLine($"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}] 用户{username}密码复杂度检查通过，准备更新密码");

                    // 这里简单存储密码，实际应用中应该进行加密处理

                    cmd.Parameters.AddWithValue("?", role);
                    cmd.Parameters.AddWithValue("?", username);
                    int rowsAffected = cmd.ExecuteNonQuery();
                    //MessageBox.Show("用户添加成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);



                }
                // 将用户作为主题添加到MongoDB
                _accessControlQuery.AddSubject(username);
                
                // 显示成功提示
               //MessageBox.Show("用户添加成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                // 清空textBox1
                textBox1.Text = string.Empty;
                
                // 触发事件，通知safe_access.cs更新数据
                OnUserAdded(EventArgs.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加用户失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // 事件触发方法
        protected virtual void OnUserAdded(EventArgs e)
        {
            UserAdded?.Invoke(this, e);
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }
    }
}