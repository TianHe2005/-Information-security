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

namespace 信息安全
{
    public partial class xiton_add : Form
    {
        private AccessControlQuery _accessControlQuery;
        private string _currentUser; // 记录当前用户名
        private string ConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection Conn = null;
        // 定义事件参数类，用于传递新添加的资源信息
        public class ResourceAddedEventArgs : EventArgs
        {
            public string Username { get; set; }
            public string ResourceName { get; set; }
            public string Right { get; set; }
        }

        // 定义事件，当添加资源时触发
        public event EventHandler<ResourceAddedEventArgs> ResourceAdded;

        // 修改构造函数，接收当前用户名
        public xiton_add(string currentUser = "")
        {
            InitializeComponent();
            _accessControlQuery = new AccessControlQuery();
            _currentUser = currentUser;
        }

        private void shenji_add_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // 验证textBox1是否为空
                if (string.IsNullOrEmpty(textBox1.Text))
                {
                    MessageBox.Show("请输入要添加的资源", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 验证当前用户是否为空
                if (string.IsNullOrEmpty(_currentUser))
                {
                    MessageBox.Show("当前用户信息为空", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 获取资源名称
                string resourceName = textBox1.Text;
                
                // 1. 为当前用户添加资源记录（所有者），不设置权限
                _accessControlQuery.AddPermission(_currentUser, resourceName, "");
                
                // 2. 只对普通用户设置权限
                using (OdbcConnection conn = new OdbcConnection(ConnStr))
                {
                    conn.Open();
                    // 只获取普通用户
                    string query = "SELECT username FROM UserInfo WHERE role = '普通用户'";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        using (OdbcDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string currentUser = reader["username"].ToString();
                                
                                // 为普通用户设置默认空权限
                                string right = "";
                                
                                // 将资源存入MongoDB，只对普通用户设置权限
                                _accessControlQuery.AddPermission(currentUser, resourceName, right);
                            }
                        }
                    }
                }

                // 在资源池目录下创建实际文件
                string resourcePath = System.IO.Path.Combine(@"C:\Users\zjr\Desktop\cs\资源池", $"{resourceName}.txt");
                try
                {
                    // 检查目录是否存在，如果不存在则创建
                    string directoryPath = System.IO.Path.GetDirectoryName(resourcePath);
                    if (!System.IO.Directory.Exists(directoryPath))
                    {
                        System.IO.Directory.CreateDirectory(directoryPath);
                    }

                    // 创建文件
                    System.IO.File.Create(resourcePath).Dispose();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"创建文件失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 清空textBox1
                textBox1.Text = string.Empty;

                // 触发事件，传递新添加的资源信息
                OnResourceAdded(new ResourceAddedEventArgs { 
                    Username = _currentUser, 
                    ResourceName = resourceName, 
                    Right = "" // 当前用户不设置权限
                });

                MessageBox.Show("资源添加成功", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加资源失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // 事件触发方法
        protected virtual void OnResourceAdded(ResourceAddedEventArgs e)
        {
            ResourceAdded?.Invoke(this, e);
        }
    }

}