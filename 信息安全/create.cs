using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Odbc;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;
using 信息安全; // 添加对MAC安全策略类的引用
namespace 信息安全
{
    public partial class create : Form
    {
        private string _userName;
        private string ConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection Conn = null;
        public create( Access_Control model,String name)
        {
            InitializeComponent();
            _userName = name;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void create_Load(object sender, EventArgs e)
        {

        }

        private async void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // 检查资源名是否为空
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    MessageBox.Show("请输入资源名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string resourceName = textBox1.Text.Trim();

                // 检查权限类型是否为空
                if (string.IsNullOrWhiteSpace(comboBox1.Text))
                {
                    MessageBox.Show("请选择权限类型", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 检查文件名是否已存在
                string defaultResourcePath = @"C:\Users\zjr\Desktop\cs\资源池";
                string resourceFilePath = System.IO.Path.Combine(defaultResourcePath, $"{resourceName}.txt");

                if (System.IO.File.Exists(resourceFilePath))
                {
                    MessageBox.Show($"资源名称 '{resourceName}' 已存在，请使用其他名称", "重复检查",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MongoClient client = new MongoClient("mongodb://127.0.0.1:27017");
                IMongoDatabase mydb = client.GetDatabase("mydb");
                var collection = mydb.GetCollection<Access_Control>("Directory_Access");

                // 检查用户是否已存在权限文档
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, _userName);
                var existingAccessControl = collection.Find(filter).FirstOrDefault();
                using (OdbcConnection conn = new OdbcConnection(ConnStr))
                {
                    conn.Open();
                    string query = "SELECT role FROM UserInfo WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", _userName);

                        // 检查查询结果是否为空
                        object result = cmd.ExecuteScalar();
                        System.Diagnostics.Debug.WriteLine($"查询用户角色结果: '{result}'");
                        // 检查result是否为null，或者是否为空白字符串
                        bool isNullOrEmpty = result == null || string.IsNullOrWhiteSpace(result.ToString());
                        if (!isNullOrEmpty)
                        {
                            string role;

                            try
                            {
                                // 安全的方式处理不同数据类型
                                if (result is int || result is long)
                                {
                                    role = result.ToString();
                                }
                                else if (result is string strResult)
                                {
                                    // 如果是字符串，尝试解析为整数，失败则保持原字符串
                                    if (int.TryParse(strResult, out int intValue))
                                    {
                                        role = intValue.ToString();
                                    }
                                    else
                                    {
                                        role = strResult; // 保持原始字符串格式
                                    }
                                }
                                else
                                {
                                    role = result.ToString(); // 兜底方案
                                }
                            }
                            catch (Exception convertEx)
                            {
                                // 记录转换错误，但不影响程序继续执行
                                System.Diagnostics.Debug.WriteLine($"Role转换失败: {convertEx.Message}");
                                role = "未知"; // 设置默认值
                            }

                            // 获取当前用户的访问类信息（R, C）
                            Subject currentUser = MACSecurityPolicy.Instance.GetSubject(role);

                            if (currentUser == null)
                            {
                                MessageBox.Show("无法获取用户安全信息", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }

                            int userRank = currentUser.AccessClass.R;
                            HashSet<string> userCategories = currentUser.AccessClass.C;

                            // 验证安全标签完整性
                            if (userRank < 1 || userRank > 4)
                            {
                                MessageBox.Show($"用户安全级别无效: R{userRank}，应在1-4范围内", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }

                            if (userCategories == null || userCategories.Count == 0)
                            {
                                MessageBox.Show("用户安全类别为空", "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }

                            // 确保资源池目录存在
                            if (!System.IO.Directory.Exists(defaultResourcePath))
                            {
                                System.IO.Directory.CreateDirectory(defaultResourcePath);
                            }

                            // 创建实际的资源文件
                            using (System.IO.StreamWriter writer = System.IO.File.CreateText(resourceFilePath))
                            {
                              
                            }

                            string newRight = comboBox1.Text;

                            if (existingAccessControl != null)
                            {
                                // 确保Objects列表不为空
                                if (existingAccessControl.Objects == null)
                                {
                                    existingAccessControl.Objects = new List<Object>();
                                }

                                // 查找该用户对该资源是否已有权限记录
                                var existingObjectIndex = existingAccessControl.Objects.FindIndex(obj =>
                                    obj.subject == _userName && obj.@object == resourceName);

                                var newObject = new Object
                                {
                                    @object = resourceName,
                                    subject = _userName,
                                    Right = newRight,
                                    resourcePath = resourceFilePath,
                                    // 添加安全标签信息
                                    AccessRank = userRank,
                                    AccessCategories = string.Join(",", userCategories),
                                    // 添加属主标记
                                    Owner = _userName,
                                    IsOwner = true
                                };

                                if (existingObjectIndex >= 0)
                                {
                                    // 覆盖原数据：替换现有记录
                                    existingAccessControl.Objects[existingObjectIndex] = newObject;
                                }
                                else
                                {
                                    // 添加新权限记录
                                    existingAccessControl.Objects.Add(newObject);
                                }

                                // 更新主文档的权限值
                                existingAccessControl.Right = newRight;
                                existingAccessControl.resourcePath = defaultResourcePath;

                                // 更新文档
                                var updateResult = collection.ReplaceOne(filter, existingAccessControl);
                            }
                            else
                            {
                                // 如果不存在，创建新文档
                                Access_Control model = new Access_Control();
                                model.subject = _userName;
                                model.Objects = new List<Object>
                        {
                            new Object
                            {
                                @object = resourceName,
                                subject = _userName,
                                Right = newRight,
                                resourcePath = resourceFilePath,
                                // 添加安全标签信息
                                AccessRank = userRank,
                                AccessCategories = string.Join(",", userCategories),
                                // 添加属主标记
                                Owner = _userName,
                                IsOwner = true
                            }
                        };
                                model.Right = newRight;
                                model.resourcePath = defaultResourcePath;

                                // 插入新文档
                                collection.InsertOne(model);
                            }

                            // 创建MAC客体并存储到MongoDB
                            // 记录安全标签继承日志
                           

                            // 添加到MAC安全策略
                            // 创建SecurableObject对象并设置安全标签
                            var securableObject = new SecurableObject
                            {
                                Name = resourceName,
                                AccessClass = new SecurityLabel
                                {
                                    R = userRank,
                                    C = userCategories
                                }
                            };

                            // 异步添加或更新客体
                            await MACSecurityPolicy.Instance.AddOrUpdateObjectAsync(securableObject);

                            // 验证资源创建成功并安全标签正确继承
                            VerifyResourceSecurityCreation(resourceName, userRank, userCategories);

                            MessageBox.Show($"资源 '{resourceName}' 创建成功！\n安全级别: R{userRank}\n安全类别: {string.Join(",", userCategories)}\n已继承自用户 {_userName} 的安全策略", "创建成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            this.DialogResult = DialogResult.OK;
                        }


                        else
                        {
                            // 当result为空时，使用默认安全级别5和空类别继续创建
                            int defaultRank = 0;
                            HashSet<string> defaultCategories = new HashSet<string>();

                            // 确保资源池目录存在
                            if (!System.IO.Directory.Exists(defaultResourcePath))
                            {
                                System.IO.Directory.CreateDirectory(defaultResourcePath);
                            }

                            // 创建实际的资源文件
                            using (System.IO.StreamWriter writer = System.IO.File.CreateText(resourceFilePath))
                            {
                                
                            }

                            string newRight = comboBox1.Text;

                            if (existingAccessControl != null)
                            {
                                // 确保Objects列表不为空
                                if (existingAccessControl.Objects == null)
                                {
                                    existingAccessControl.Objects = new List<Object>();
                                }

                                // 查找该用户对该资源是否已有权限记录
                                var existingObjectIndex = existingAccessControl.Objects.FindIndex(obj =>
                                    obj.subject == _userName && obj.@object == resourceName);

                                var newObject = new Object
                                {
                                    @object = resourceName,
                                    subject = _userName,
                                    Right = newRight,
                                    resourcePath = resourceFilePath,
                                    // 添加安全标签信息，使用默认值
                                    AccessRank = defaultRank,
                                    AccessCategories = string.Join(",", defaultCategories),
                                    // 添加属主标记
                                    Owner = _userName,
                                    IsOwner = true
                                };

                                if (existingObjectIndex >= 0)
                                {
                                    // 覆盖原数据：替换现有记录
                                    existingAccessControl.Objects[existingObjectIndex] = newObject;
                                }
                                else
                                {
                                    // 添加新权限记录
                                    existingAccessControl.Objects.Add(newObject);
                                }

                                // 更新主文档的权限值
                                existingAccessControl.Right = newRight;
                                existingAccessControl.resourcePath = defaultResourcePath;

                                // 更新文档
                                var updateResult = collection.ReplaceOne(filter, existingAccessControl);
                            }
                            else
                            {
                                // 如果不存在，创建新文档
                                Access_Control model = new Access_Control();
                                model.subject = _userName;
                                model.Objects = new List<Object>
                            {
                                new Object
                                {
                                    @object = resourceName,
                                    subject = _userName,
                                    Right = newRight,
                                    resourcePath = resourceFilePath,
                                    // 添加安全标签信息，使用默认值
                                    AccessRank = defaultRank,
                                    AccessCategories = string.Join(",", defaultCategories),
                                    // 添加属主标记
                                    Owner = _userName,
                                    IsOwner = true
                                }
                            };

                                model.Right = newRight;
                                model.resourcePath = defaultResourcePath;

                                // 插入新文档
                                collection.InsertOne(model);
                            }

                            MessageBox.Show($"资源 '{resourceName}' 创建成功！\n安全级别: R{defaultRank}\n安全类别: {string.Join(",", defaultCategories)}\n使用默认安全设置", "创建成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            this.DialogResult = DialogResult.OK;
                        }
                    }
                }
            }




            catch (Exception ex)
            {
                // MessageBox.Show($"创建失败: {ex.Message}", "错误",
                //   MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // 验证资源创建后的安全标签继承
        private void VerifyResourceSecurityCreation(string resourceName, int expectedRank, HashSet<string> expectedCategories)
        {
            try 
            {
                // 验证MAC客体是否正确创建
                var createdObject = MACSecurityPolicy.Instance.GetObject(resourceName);
                if (createdObject != null)
                {
                    // 验证安全标签继承
                    bool rankMatches = createdObject.AccessClass.R == expectedRank;
                    bool categoriesMatch = createdObject.AccessClass.C.SequenceEqual(expectedCategories);
                    
                    if (!rankMatches || !categoriesMatch)
                    {
                        System.Diagnostics.Debug.WriteLine($"安全标签继承验证失败:");
                        System.Diagnostics.Debug.WriteLine($"期望级别: R{expectedRank}, 实际级别: R{createdObject.AccessClass.R}");
                        System.Diagnostics.Debug.WriteLine($"期望类别: {string.Join(",", expectedCategories)}, 实际类别: {string.Join(",", createdObject.AccessClass.C)}");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"资源 '{resourceName}' 安全标签继承验证通过");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"警告: 找不到创建的MAC客体 '{resourceName}'");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"验证资源安全创建失败: {ex.Message}");
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}