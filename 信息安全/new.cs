using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.Odbc;
namespace 信息安全
{
    public partial class @new : Form
    {
        private string _userName;
        private string ConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection Conn = null;
        public @new()
        {
            InitializeComponent();
        }

        public @new(string userName)
        {
            _userName = userName;
            InitializeComponent();
        }

        private void new_Load(object sender, EventArgs e)
        {
            // 页面加载时初始化comboBox1
            LoadComboBox1Items();
        }
        public string Rolevalue2(string subjectName)
        {
            using (OdbcConnection conn = new OdbcConnection(ConnStr))
            {
                conn.Open();
                string query = "SELECT role FROM UserInfo WHERE username = ?";
                using (OdbcCommand cmd = new OdbcCommand(query, conn))
                {
                    // 修复ODBC参数使用问题：使用AddWithValue方法添加参数
                    cmd.Parameters.AddWithValue("?", subjectName);

                    // 检查查询结果是否为空
                    string result = cmd.ExecuteScalar()?.ToString();
                    if (result != null)
                    {
                        string role;
                        role = result;
                        // 调试打印 role 信息
                        System.Diagnostics.Debug.WriteLine($"=== Role 调试信息 ===");
                        System.Diagnostics.Debug.WriteLine($"User: {subjectName}");
                        System.Diagnostics.Debug.WriteLine($"Role 值: {role}");
                        System.Diagnostics.Debug.WriteLine($"Role 类型: {role?.GetType()?.Name ?? "null"}");
                        System.Diagnostics.Debug.WriteLine($"数据库原始结果类型: {result?.GetType()?.Name ?? "null"}");
                        System.Diagnostics.Debug.WriteLine($"数据库原始结果值: {result}");
                        System.Diagnostics.Debug.WriteLine($"===================");
                        return role;
                    }
                    return null;
                }
            }
        }
        private void LoadComboBox1Items()
        {
            // 清空comboBox1
            comboBox1.Items.Clear();

            try
            {
                System.Diagnostics.Debug.WriteLine("=== 开始获取comboBox1客体列表 ===");
                System.Diagnostics.Debug.WriteLine($"当前用户名: {_userName}");

                // 检查用户名是否为空
                if (string.IsNullOrWhiteSpace(_userName))
                {
                    string errorMsg = "当前用户名为空，无法获取角色信息";
                    System.Diagnostics.Debug.WriteLine(errorMsg);
                    MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                
                // 获取当前用户角色
                string role = Rolevalue2(_userName);
                System.Diagnostics.Debug.WriteLine($"获取到的角色: '{role}'");
                
                if (string.IsNullOrWhiteSpace(role))
                {
                    string errorMsg = $"无法获取用户 '{_userName}' 的角色信息";
                    System.Diagnostics.Debug.WriteLine(errorMsg);
                    MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 获取当前用户主体信息
                Subject currentUser = MACSecurityPolicy.Instance.GetSubject(role);
                System.Diagnostics.Debug.WriteLine($"获取到的主体信息: {(currentUser == null ? "null" : $"名称: {currentUser.Name}, R: {currentUser.AccessClass.R}, C: {string.Join(",", currentUser.AccessClass.C)}")}");
                
                if (currentUser == null)
                {
                    string errorMsg = $"无法获取角色 '{role}' 的安全信息";
                    System.Diagnostics.Debug.WriteLine(errorMsg);
                    MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 使用AccessControlQuery的ParseMydbJsFile函数从MongoDB获取数据
                AccessControlQuery accessControlQuery = new AccessControlQuery();
                var objectsFromFile = accessControlQuery.ParseMydbJsFile();
                System.Diagnostics.Debug.WriteLine($"从ParseMydbJsFile获取到的客体数量: {objectsFromFile.Count}");
                
                // 将获取到的数据转换为Object类型的列表
                List<Object> allObjects = new List<Object>();
                foreach (var objData in objectsFromFile)
                {
                    allObjects.Add(new Object
                    {
                        @object = objData["object"],
                        AccessRank = int.Parse(objData["AccessRank"]),
                        AccessCategories = objData["AccessCategories"]
                    });
                }
                System.Diagnostics.Debug.WriteLine($"转换后的客体数量: {allObjects.Count}");

                // 筛选符合条件的客体
                List<string> accessibleObjectNames = new List<string>();
                foreach (var obj in allObjects)
                {
                    System.Diagnostics.Debug.WriteLine($"检查客体: 名称: {obj.@object}, AccessRank: {obj.AccessRank}, AccessCategories: {obj.AccessCategories}");
                    
                    // 级别检查：主体的许可级别 >= 客体的机密级别
                    // 注意：级别数值越小，权限越高（1=绝密，2=机密，3=秘密，4=无密）
                    bool levelCheck = currentUser.AccessClass.R <= obj.AccessRank;
                    System.Diagnostics.Debug.WriteLine($"级别检查: 主体R={currentUser.AccessClass.R}, 客体AccessRank={obj.AccessRank}, 结果: {levelCheck}");

                    // 类别检查：主体需要知道客体所属的全部信息项
                    HashSet<string> objCategories = new HashSet<string>();
                    if (!string.IsNullOrWhiteSpace(obj.AccessCategories))
                    {
                        objCategories = new HashSet<string>(obj.AccessCategories.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    }
                    bool categoryCheck = objCategories.IsSubsetOf(currentUser.AccessClass.C);
                    System.Diagnostics.Debug.WriteLine($"类别检查: 主体C={string.Join(",", currentUser.AccessClass.C)}, 客体C={string.Join(",", objCategories)}, 结果: {categoryCheck}");

                    // 如果两个检查都通过，则添加到可访问列表
                    if (levelCheck && categoryCheck)
                    {
                        accessibleObjectNames.Add(obj.@object);
                        System.Diagnostics.Debug.WriteLine($"添加到可访问列表: {obj.@object}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"符合条件的客体数量: {accessibleObjectNames.Count}");
                
                // 将符合条件的客体添加到comboBox1中
                foreach (var objName in accessibleObjectNames)
                {
                    comboBox1.Items.Add(objName);
                    System.Diagnostics.Debug.WriteLine($"添加到comboBox1: {objName}");
                }

                // 如果有符合条件的客体，默认选择第一个
                if (accessibleObjectNames.Count > 0)
                {
                    comboBox1.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                string errorMsg = $"获取客体列表失败: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"异常: {ex}");
                MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                System.Diagnostics.Debug.WriteLine("=== 结束获取comboBox1客体列表 ===");
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 当comboBox1选中项变化时，重新加载comboBox2的内容
            LoadComboBox2Items();
        }

        private void LoadComboBox2Items()
        {
            // 清空comboBox2
            comboBox2.Items.Clear();

            try
            {
                System.Diagnostics.Debug.WriteLine("=== 开始获取comboBox2客体列表 ===");

                // 获取comboBox1中选中的客体1名称
                string selectedObjectName = comboBox1.SelectedItem?.ToString();
                System.Diagnostics.Debug.WriteLine($"comboBox1选中的客体1名称: '{selectedObjectName}'");
                
                if (string.IsNullOrWhiteSpace(selectedObjectName))
                {
                    string errorMsg = "请先从左侧选择一个客体";
                    System.Diagnostics.Debug.WriteLine(errorMsg);
                    MessageBox.Show(errorMsg, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 使用AccessControlQuery从mydb数据库获取所有Access_Control文档
                AccessControlQuery accessControlQuery = new AccessControlQuery();
                List<Access_Control> allAccessControls = accessControlQuery.GetAllAccessControls();
                System.Diagnostics.Debug.WriteLine($"从数据库获取到的Access_Control文档数量: {allAccessControls.Count}");

                // 从所有Access_Control文档中提取并筛选出客体1的信息
                var object1Info = allAccessControls
                    .Where(ac => ac.Objects != null && ac.Objects.Count > 0)
                    .SelectMany(ac => ac.Objects)
                    .FirstOrDefault(obj => obj.@object == selectedObjectName);
                System.Diagnostics.Debug.WriteLine($"从数据库获取到的客体1信息: {(object1Info == null ? "null" : $"名称: {object1Info.@object}, AccessRank: {object1Info.AccessRank}, AccessCategories: {object1Info.AccessCategories}")}");
                
                if (object1Info == null)
                {
                    string errorMsg = $"无法从数据库获取客体 '{selectedObjectName}' 的信息";
                    System.Diagnostics.Debug.WriteLine(errorMsg);
                    MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 从所有Access_Control文档中提取并筛选出所有唯一客体
                var allObjects = allAccessControls
                    .Where(ac => ac.Objects != null && ac.Objects.Count > 0)
                    .SelectMany(ac => ac.Objects)
                    .GroupBy(obj => obj.@object) // 按客体名称分组
                    .Select(g => g.First()) // 每组取第一个，获取唯一客体
                    .ToList();
                System.Diagnostics.Debug.WriteLine($"从数据库提取到的唯一客体数量: {allObjects.Count}");

                // 筛选符合条件的客体2
                List<string> accessibleObjectNames = new List<string>();
                foreach (var object2Info in allObjects)
                {
                    System.Diagnostics.Debug.WriteLine($"检查客体2: 名称: {object2Info.@object}, AccessRank: {object2Info.AccessRank}, AccessCategories: {object2Info.AccessCategories}");
                    
                    // 跳过自身比较
                    if (object2Info.@object == selectedObjectName)
                    {
                        System.Diagnostics.Debug.WriteLine($"跳过自身比较: {object2Info.@object}");
                        continue;
                    }

                    // 级别检查：客体1的许可级别 >= 客体2的机密级别
                    // 注意：级别数值越小，权限越高（1=绝密，2=机密，3=秘密，4=无密）
                    bool levelCheck = object1Info.AccessRank <= object2Info.AccessRank;
                    System.Diagnostics.Debug.WriteLine($"级别检查: 客体1AccessRank={object1Info.AccessRank}, 客体2AccessRank={object2Info.AccessRank}, 结果: {levelCheck}");

                    // 类别检查：客体1需要知道客体2所属的全部信息项
                    // 即客体2的AccessCategories必须是客体1的AccessCategories的子集
                    HashSet<string> object1Categories = new HashSet<string>();
                    if (!string.IsNullOrWhiteSpace(object1Info.AccessCategories))
                    {
                        object1Categories = new HashSet<string>(object1Info.AccessCategories.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    }
                    
                    HashSet<string> object2Categories = new HashSet<string>();
                    if (!string.IsNullOrWhiteSpace(object2Info.AccessCategories))
                    {
                        object2Categories = new HashSet<string>(object2Info.AccessCategories.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    }
                    
                    bool categoryCheck = object2Categories.IsSubsetOf(object1Categories);
                    System.Diagnostics.Debug.WriteLine($"类别检查: 客体1C={string.Join(",", object1Categories)}, 客体2C={string.Join(",", object2Categories)}, 结果: {categoryCheck}");

                    // 如果两个检查都通过，则添加到可访问列表
                    if (levelCheck && categoryCheck)
                    {
                        accessibleObjectNames.Add(object2Info.@object);
                        System.Diagnostics.Debug.WriteLine($"添加到可访问列表: {object2Info.@object}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"符合条件的客体2数量: {accessibleObjectNames.Count}");
                
                // 将符合条件的客体2添加到comboBox2中
                foreach (var objName in accessibleObjectNames)
                {
                    comboBox2.Items.Add(objName);
                    System.Diagnostics.Debug.WriteLine($"添加到comboBox2: {objName}");
                }

                // 如果有符合条件的客体2，默认选择第一个
                if (accessibleObjectNames.Count > 0)
                {
                    comboBox2.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                string errorMsg = $"获取客体列表失败: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"异常: {ex}");
                MessageBox.Show(errorMsg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                System.Diagnostics.Debug.WriteLine("=== 结束获取comboBox2客体列表 ===");
            }
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 当comboBox2选中项变化时，无需重新加载，只处理后续逻辑
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // 对comboBox1中客体采取读权限，无需判断权限访问类，直接打开文件
            try
            {
                // 获取comboBox1中选中的客体名称
                string selectedObjectName = comboBox1.SelectedItem?.ToString();
                if (string.IsNullOrWhiteSpace(selectedObjectName))
                {
                    MessageBox.Show("请先从左侧选择一个客体", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 获取客体的文件路径
                string resourcePath = $@"C:\Users\zjr\Desktop\cs\资源池\{selectedObjectName}.txt";

                // 检查文件是否存在
                if (System.IO.File.Exists(resourcePath))
                {
                    // 直接打开文件
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = resourcePath,
                        UseShellExecute = true
                    });
                    MessageBox.Show($"成功打开客体 '{selectedObjectName}' 的文件", "打开成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"客体 '{selectedObjectName}' 的文件不存在", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开客体文件失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            // 对comboBox2中采取写权限，打开文本框让用户手动输入内容
            // 验证输入内容是否与comboBox1的客体中人为写入的内容一致
            try
            {
                // 获取comboBox1和comboBox2中选中的客体名称
                string selectedObject1Name = comboBox1.SelectedItem?.ToString();
                string selectedObject2Name = comboBox2.SelectedItem?.ToString();
                
                if (string.IsNullOrWhiteSpace(selectedObject1Name))
                {
                    MessageBox.Show("请先从左侧选择一个客体1", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                if (string.IsNullOrWhiteSpace(selectedObject2Name))
                {
                    MessageBox.Show("请先从右侧选择一个客体2", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 读取comboBox1选中的客体文件内容
                string resourcePath1 = $@"C:\Users\zjr\Desktop\cs\资源池\{selectedObject1Name}.txt";
                if (!System.IO.File.Exists(resourcePath1))
                {
                    MessageBox.Show($"客体1 '{selectedObject1Name}' 的文件不存在", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                
                // 提取文件中人为写入的内容（假设整个文件内容都是人为写入的）
                // 如果需要区分创建时的信息和人为写入的内容，可以在这里添加解析逻辑
                string humanWrittenContent = System.IO.File.ReadAllText(resourcePath1);

                // 创建一个新的表单用于用户输入
                Form inputForm = new Form();
                inputForm.Text = "输入内容";
                inputForm.Size = new Size(500, 400);
                
                // 添加文本框控件
                TextBox textBox = new TextBox();
                textBox.Multiline = true;
                textBox.Dock = DockStyle.Fill;
                textBox.ScrollBars = ScrollBars.Vertical;
                textBox.Font = new Font("Arial", 12);
                
                // 添加保存按钮
                Button saveButton = new Button();
                saveButton.Text = "保存";
                saveButton.Dock = DockStyle.Bottom;
                saveButton.Click += (s, args) => 
                {
                    // 获取用户输入的内容
                    string userContent = textBox.Text;
                    
                    // 验证输入内容是否与客体1中人为写入的内容一致
                    if (userContent == humanWrittenContent)
                    {
                        // 保存到客体2的文件
                        string resourcePath2 = $@"C:\Users\zjr\Desktop\cs\资源池\{selectedObject2Name}.txt";
                        System.IO.File.WriteAllText(resourcePath2, userContent);
                        
                        MessageBox.Show($"成功将内容保存到客体 '{selectedObject2Name}'", "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        inputForm.Close();
                    }
                    else
                    {
                        // 内容不一致，显示错误信息
                        MessageBox.Show("输入内容与客体1中人为写入的内容不一致，保存失败", "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                
                // 添加取消按钮
                Button cancelButton = new Button();
                cancelButton.Text = "取消";
                cancelButton.Dock = DockStyle.Bottom;
                cancelButton.Click += (s, args) => inputForm.Close();
                
                // 设置按钮顺序
                saveButton.BringToFront();
                
                // 将控件添加到表单
                inputForm.Controls.Add(textBox);
                inputForm.Controls.Add(saveButton);
                inputForm.Controls.Add(cancelButton);
                
                // 显示表单
                inputForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"写入客体内容失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}