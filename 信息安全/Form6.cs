using System;
using System.Data;
using System.Data.Odbc;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace 信息安全
{
    public partial class Form6 : Form
    {
        // 数据库连接字符串，连接到UserDB数据库
        private string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";

        private OdbcConnection conn;
        private OdbcDataAdapter adapter;
        private DataTable dt;
        private string _currentUser; // 添加当前用户字段

        // 修改构造函数，接收当前用户名
        public Form6(string currentUser = "")
        {
            InitializeComponent();
            conn = new OdbcConnection(connStr);
            _currentUser = currentUser;
        }

        private void Form6_Load(object sender, EventArgs e)
        {
            try
            {
                // 确保DataGridView为完全只读模式，不允许任何修改操作
                dataGridView1.ReadOnly = true;
                dataGridView1.AllowUserToAddRows = false;
                dataGridView1.AllowUserToDeleteRows = false;
                dataGridView1.AllowUserToOrderColumns = false;
                dataGridView1.AllowUserToResizeColumns = false;
                dataGridView1.AllowUserToResizeRows = false;
                dataGridView1.EditMode = DataGridViewEditMode.EditProgrammatically;
                
                // 设置列的数据绑定，完全对应Login表的字段结构
                Column1.DataPropertyName = "ID";     // 用户ID
                Column2.DataPropertyName = "password";     // 密码
                Column3.DataPropertyName = "user_type";   // 用户类型
                Column4.DataPropertyName = "event";       // 事件
                Column5.DataPropertyName = "result";      // 结果
                Column6.DataPropertyName = "log_time";    // 日志时间

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载数据失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadData()
        {
            try
            {
                // 检查连接状态
                if (conn.State != ConnectionState.Closed)
                {
                    conn.Close();
                }
                
                // 打开连接并显示连接成功消息
                conn.Open();
                Debug.WriteLine("数据库连接成功");
                
                // 从Login表查询数据，获取审计日志信息，包含所有关键字段
                string sql = "SELECT ID, password, user_type, event, result, log_time FROM Login";
                adapter = new OdbcDataAdapter(sql, conn);
                dt = new DataTable();
                
                // 填充数据并显示查询结果数量
                int rowsCount = adapter.Fill(dt);
                Debug.WriteLine($"查询结果行数: {rowsCount}");
                
                // 对密码列进行哈希加密处理
                foreach (DataRow row in dt.Rows)
                {
                    if (row["password"] != DBNull.Value && row["password"] != null)
                    {
                        string originalPassword = row["password"].ToString();
                        row["password"] = HashPassword(originalPassword);
                    }
                }
                
                // 绑定数据源
                dataGridView1.DataSource = dt;
                
                // 如果没有数据，显示提示
                if (rowsCount == 0)
                {
                    MessageBox.Show("当前没有审计日志数据", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"数据库错误: {ex.Message}");
                Debug.WriteLine($"错误源: {ex.Source}");
                Debug.WriteLine($"错误堆栈: {ex.StackTrace}");
                MessageBox.Show($"查询日志数据失败：{ex.Message}\n\n错误源: {ex.Source}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (conn.State != ConnectionState.Closed)
                {
                    conn.Close();
                }
            }
        }

        private void Form6_FormClosing(object sender, FormClosingEventArgs e)
        {
            conn?.Close();
            conn?.Dispose();
        }

        /// <summary>
        /// 对密码进行哈希加密处理
        /// </summary>
        /// <param name="password">原始密码</param>
        /// <returns>哈希后的密码字符串</returns>
        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            try
            {
                // 先隐藏当前表单，确保它不会在显示Form1之前被关闭
                this.Hide();
                
                // 创建并显示Form1登录界面
                Form1 form1 = new Form1();
                // 设置Form1的FormClosed事件，当Form1关闭时也关闭当前表单
                form1.FormClosed += (s, args) => this.Close();
                form1.Show();
            }
            catch (Exception ex)
            {
                // 捕获异常并显示错误信息
                MessageBox.Show($"返回登录界面时出错：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // 显示当前表单（如果它被隐藏了）
                this.Show();
                
                // 再次尝试创建Form1
                try
                {
                    Form1 backupForm1 = new Form1();
                    backupForm1.FormClosed += (s, args) => this.Close();
                    backupForm1.Show();
                    this.Hide();
                }
                catch (Exception innerEx)
                {
                    MessageBox.Show($"重试失败：{innerEx.Message}\n\n请手动重启程序", "严重错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Show();
                }
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // 在打开shenji_access时传递当前用户名
            xiton frm = new xiton(_currentUser);
            frm.ShowDialog();
        }
    }
}