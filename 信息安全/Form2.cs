using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 信息安全
{
    public partial class Form2 : Form
    {
        private string _userName;
        private AccessControlQuery _accessControlQuery;
        
        public Form2(String name)
        {
            InitializeComponent();
            _userName = name;
            _accessControlQuery = new AccessControlQuery();
        }

        private void radioButton1_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {
            fangwen frm = new fangwen(_userName);
            frm.ShowDialog();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                AccessControlQuery accessControlQuery = new AccessControlQuery();
                
                MongoClient client = new MongoClient("mongodb://127.0.0.1:27017");
                IMongoDatabase mydb = client.GetDatabase("mydb");
                var collection = mydb.GetCollection<Access_Control>("Directory_Access");

                // 获取客体名称
                string objectName = comboBox1.Text;
                // 获取主体名称
                string subjectName = comboBox2.Text;
                // 获取权限
                string newRight = comboBox3.Text;
                
                // 获取客体的原始信息（包括访问类和属主信息）
                int accessRank = 4; // 默认访问级别
                string accessCategories = ""; // 默认访问类别
                string owner = string.Empty; // 默认属主为空
                bool isOwner = false; // 默认不是属主
                
                // 尝试从所有权限记录中查找客体的原始信息
                try
                {
                    // 获取所有Access_Control文档
                    var allAccessControls = collection.Find(_ => true).ToList();
                    
                    // 查找包含该客体的所有Object记录
                    var allObjectRecords = allAccessControls
                        .Where(ac => ac.Objects != null)
                        .SelectMany(ac => ac.Objects)
                        .ToList();
                    
                    // 查找该客体的第一条记录，获取其原始信息
                    var originalObject = allObjectRecords.FirstOrDefault(obj => obj.@object == objectName);
                    
                    if (originalObject != null)
                    {
                        // 使用客体的原始信息
                        accessRank = originalObject.AccessRank;
                        accessCategories = originalObject.AccessCategories;
                        owner = originalObject.Owner; // 获取原始属主
                        // 注意：对于被授权用户，isOwner始终为false，只有创建者才是属主
                    }
                }
                catch (Exception ex)
                {
                    // 如果获取失败，使用默认值
                    System.Diagnostics.Debug.WriteLine($"获取客体信息失败: {ex.Message}");
                }

                // 检查用户是否已存在权限文档
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subjectName);
                var existingAccessControl = collection.Find(filter).FirstOrDefault();

                // 使用新的资源池路径
                string defaultResourcePath = @"C:\Users\zjr\Desktop\cs\资源池";
                
                // 确保资源池目录存在
                if (!System.IO.Directory.Exists(defaultResourcePath))
                {
                    System.IO.Directory.CreateDirectory(defaultResourcePath);
                }
                
                // 创建资源文件的完整路径
                string resourceFilePath = System.IO.Path.Combine(defaultResourcePath, $"{objectName}.txt");
                
                // 创建实际的资源文件
                using (System.IO.StreamWriter writer = System.IO.File.CreateText(resourceFilePath))
                {
                    writer.WriteLine($"资源名称: {objectName}");
                    writer.WriteLine($"所有者: {subjectName}");
                    writer.WriteLine($"权限: {newRight}");
                    writer.WriteLine($"创建时间: {DateTime.Now}");
                    writer.WriteLine($"访问级别: R{accessRank}");
                    writer.WriteLine($"访问类别: {accessCategories}");
                }

                // 创建带访问类和属主信息的Object对象
                var newObject = new Object
                {
                    @object = objectName,
                    subject = subjectName,
                    Right = newRight,
                    resourcePath = resourceFilePath,
                    AccessRank = accessRank,
                    AccessCategories = accessCategories,
                    Owner = owner, // 保存客体的原始属主，不更改
                    IsOwner = false // 被授权用户不是属主，设置为false
                };

                if (existingAccessControl != null)
                {
                    // 确保Objects列表不为空
                    if (existingAccessControl.Objects == null)
                    {
                        existingAccessControl.Objects = new List<Object>();
                    }

                    // 查找该用户对该资源是否已有权限记录
                    var existingObjectIndex = existingAccessControl.Objects.FindIndex(obj => 
                        obj.subject == subjectName && obj.@object == objectName);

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
                    model.subject = subjectName;
                    model.Objects = new List<Object>
                    {
                        newObject
                    };
                    model.Right = newRight;
                    model.resourcePath = defaultResourcePath;

                    // 插入新文档
                    collection.InsertOne(model);
                }

                MessageBox.Show("授权成功");
                this.DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"授权失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            // 自动加载数据，填充comboBox1和comboBox2
            LoadComboBoxData();
        }
        
        // 加载comboBox数据的方法
        private void LoadComboBoxData()
        {
            try
            {
                // 填充comboBox1：当前用户作为属主的客体列表
                var ownerObjects = _accessControlQuery.GetObjectsByOwner(_userName);
                
                // 清空原有绑定
                comboBox1.DataSource = null;
                comboBox1.Items.Clear();
                
                if (ownerObjects == null || ownerObjects.Count == 0)
                {
                    comboBox1.Text = "请选择客体";
                    System.Diagnostics.Debug.WriteLine($"未查询到 {_userName} 作为属主的客体数据！");
                }
                else
                {
                    comboBox1.DataSource = ownerObjects;
                    System.Diagnostics.Debug.WriteLine($"成功查询到 {ownerObjects.Count} 个作为属主的客体！");
                }
                
                // 填充comboBox2：所有普通用户列表
                var normalUsers = _accessControlQuery.GetNormalUsers();
                
                // 清空原有绑定
                comboBox2.DataSource = null;
                comboBox2.Items.Clear();
                
                if (normalUsers == null || normalUsers.Count == 0)
                {
                    comboBox2.Text = "请选择用户";
                    System.Diagnostics.Debug.WriteLine("未查询到普通用户数据！");
                }
                else
                {
                    comboBox2.DataSource = normalUsers;
                    System.Diagnostics.Debug.WriteLine($"成功查询到 {normalUsers.Count} 个普通用户！");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载comboBox数据失败: {ex.Message}");
                MessageBox.Show($"加载数据失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // 使用AccessControlQuery类来获取对象列表
        public List<string> GetObjectsBySubject(string targetSubject)
        {
            // 只返回当前用户作为属主的客体列表，而不是targetSubject有访问权限的客体列表
            return _accessControlQuery.GetObjectsByOwner(_userName);
        }
        
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 移除不必要的消息框，提高用户体验
            // 可以在这里添加其他需要的处理逻辑
        }

        private void button3_Click(object sender, EventArgs e)
        {
            // 跳转到new.cs表单，并传递当前用户名
            @new newForm = new @new(_userName);
            newForm.Show();
        }

        private void comboBox4_SelectedIndexChanged(object sender, EventArgs e)
        {
            
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            // 重新加载comboBox数据
            LoadComboBoxData();
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

      
    }
}