using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 信息安全
{
    public class Access_Control
    {
        public MongoDB.Bson.ObjectId Id { get; set; }
        public string subject { get; set; }
        public List<Object> Objects { get; set; }
        public string Right { get; set; }
        public string resourcePath { get; set; }
    }

    public class Object
    {
        public string @object { get; set; }
        public string subject { get; set; }
        public string Right { get; set; }
        public string resourcePath { get; set; }
        public int AccessRank { get; set; }  // 访问级别 (R)
        public string AccessCategories { get; set; }  // 访问类别 (C)
        public string Owner { get; set; }  // 属主标记，使用用户名作为属主标识
        public bool IsOwner { get; set; }  // 是否是属主的标记，true表示是属主
    }

    public class AccessControlQuery
    {
        private MongoClient _client;
        private IMongoDatabase _database;
        private IMongoCollection<Access_Control> _accessControlCollection;

        // SQL Server连接字符串
        private string _sqlConnectionString = "Data Source=localhost;Initial Catalog=UserDB;User ID=sa;Password=200411";

        public AccessControlQuery()
        {
            // 初始化 MongoDB 连接
            _client = new MongoClient("mongodb://127.0.0.1:27017");
            _database = _client.GetDatabase("mydb");
            _accessControlCollection = _database.GetCollection<Access_Control>("Directory_Access");
        }

        // 根据主题获取对象列表
        public List<string> GetObjectsBySubject(string subject)
        {
            var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
            var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

            if (accessControl != null && accessControl.Objects != null)
            {
                // 返回@object字段数据
                return accessControl.Objects.Select(obj => obj.@object).ToList();
            }

            return new List<string>();
        }

        // 获取用户的权限列表
        public List<string> GetUserRights(string username)
        {
            var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, username);
            var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

            if (accessControl != null && accessControl.Objects != null)
            {
                return accessControl.Objects.Select(obj => obj.Right).ToList();
            }

            return new List<string>();
        }
        public string GetobjectUserRights(string username, string objectname)
        {
            var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, username);
            var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

            if (accessControl != null && accessControl.Objects != null)
            {
                // 查找匹配的对象权限
                var obj = accessControl.Objects.FirstOrDefault(o => o.@object == objectname);
                if (obj != null)
                {
                    return obj.Right; // 返回单个权限值，如 "r", "w" 或 "rw"
                }
            }

            return string.Empty; // 如果没有找到权限，返回空字符串
        }
        // 获取所有普通用户列表
        public List<string> GetNormalUsers()
        {
            List<string> normalUsers = new List<string>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_sqlConnectionString))
                {
                    conn.Open();
                    string sql = "SELECT username FROM UserInfo WHERE user_type = '普通用户'";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                normalUsers.Add(reader.GetString(0));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查询普通用户失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return normalUsers;
        }

        // 根据主题和对象名称删除权限
        public void DeleteAccessControlBySubjectAndObject(string subject, string objectName)
        {
            try
            {
                // 查找用户的权限文档
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
                var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

                if (accessControl != null && accessControl.Objects != null)
                {
                    // 删除指定的对象
                    accessControl.Objects.RemoveAll(obj => obj.@object == objectName);

                    // 更新文档
                    _accessControlCollection.ReplaceOne(filter, accessControl);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("删除权限失败: " + ex.Message);
            }
        }

        public List<string> GetAllSubjects()
        {
            // 直接返回所有普通用户，而不仅仅是从MongoDB中获取已分配权限的用户
            try
            {
                return GetNormalUsers();
            }
            catch (Exception ex)
            {
                throw new Exception("查询所有subject失败: " + ex.Message);
            }
        }
        // 获取MongoDB中所有的Object
        public List<string> GetAllObjects()
        {
            List<string> allObjects = new List<string>();

            try
            {
                // 查询所有文档
                var allAccessControls = _accessControlCollection.Find(_ => true).ToList();

                // 提取所有唯一的Object名称
                foreach (var accessControl in allAccessControls)
                {
                    if (accessControl.Objects != null)
                    {
                        foreach (var obj in accessControl.Objects)
                        {
                            if (!string.IsNullOrEmpty(obj.@object) && !allObjects.Contains(obj.@object))
                            {
                                allObjects.Add(obj.@object);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("查询所有Object失败: " + ex.Message);
            }

            return allObjects;
        }

        // 检查用户对特定文件是否有特定权限
        public bool HasPermission(string username, string objectName, string requestedRight)
        {
            try
            {
                // 查找用户的权限文档
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, username);
                var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

                if (accessControl != null && accessControl.Objects != null)
                {
                    // 查找特定对象的权限
                    var obj = accessControl.Objects.FirstOrDefault(o => o.@object == objectName);
                    if (obj != null)
                    {
                        // 检查权限
                        string userRight = obj.Right;

                        // 处理各种权限情况
                        if (requestedRight == "r")
                        {
                            // 请求读权限，用户有r或rw权限即可
                            return userRight.Contains("r");
                        }
                        else if (requestedRight == "w")
                        {
                            // 请求写权限，用户有w或rw权限即可
                            return userRight.Contains("w");
                        }
                        else if (requestedRight == "rw")
                        {
                            // 请求读写权限，用户必须有rw权限
                            return userRight == "rw";
                        }
                        else if (requestedRight == "x")
                        {
                            // 请求执行权限，用户必须有x权限
                            return userRight == "x";
                        }
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                throw new Exception("检查权限失败: " + ex.Message);
            }
        }

        // 获取所有普通用户的权限信息
        public Dictionary<string, Dictionary<string, List<string>>> GetAllNormalUsersRightsAndObjects()
        {
            Dictionary<string, Dictionary<string, List<string>>> result = new Dictionary<string, Dictionary<string, List<string>>>();

            try
            {
                // 获取所有普通用户列表
                List<string> normalUsers = GetNormalUsers();

                // 遍历每个普通用户
                foreach (string username in normalUsers)
                {
                    // 获取用户的Objects列表
                    List<string> objects = GetObjectsBySubject(username);
                    // 获取用户的Rights列表
                    List<string> rights = GetUserRights(username);

                    // 存储该用户的权限信息
                    Dictionary<string, List<string>> userInfo = new Dictionary<string, List<string>>();
                    userInfo.Add("Objects", objects);
                    userInfo.Add("Rights", rights);

                    result.Add(username, userInfo);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("获取所有普通用户权限信息失败: " + ex.Message);
            }

            return result;
        }
        
        // 获取指定用户作为属主的客体列表
        public List<string> GetObjectsByOwner(string ownerName)
        {
            List<string> ownerObjects = new List<string>();

            try
            {
                // 查询所有文档
                var allAccessControls = _accessControlCollection.Find(_ => true).ToList();

                // 提取所有唯一的Object名称，其中Owner字段为指定的ownerName
                foreach (var accessControl in allAccessControls)
                {
                    if (accessControl.Objects != null)
                    {
                        foreach (var obj in accessControl.Objects)
                        {
                            // 检查该客体的属主是否是指定用户
                            // 只返回Owner字段明确为指定用户名的客体，忽略Owner为null或空字符串的情况
                            if (!string.IsNullOrEmpty(obj.Owner) && obj.Owner == ownerName && !ownerObjects.Contains(obj.@object))
                            {
                                ownerObjects.Add(obj.@object);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("获取属主客体列表失败: " + ex.Message);
            }

            return ownerObjects;
        }

        // 添加新的主题到MongoDB
        public void AddSubject(string subject)
        {
            try
            {
                // 检查是否已存在该主题
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
                var existingAccessControl = _accessControlCollection.Find(filter).FirstOrDefault();

                if (existingAccessControl == null)
                {
                    // 创建新的Access_Control对象
                    Access_Control newAccessControl = new Access_Control()
                    {
                        subject = subject,
                        Objects = new List<Object>()
                    };

                    // 插入到MongoDB
                    _accessControlCollection.InsertOne(newAccessControl);
                }
                else
                {
                    // 主题已存在，不做任何操作
                    MessageBox.Show("该主题已存在", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("添加主题失败: " + ex.Message);
            }
        }

        // 为指定主题添加权限
        public void AddPermission(string subject, string objectName, string right)
        {
            try
            {
                // 检查是否已存在该主题
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
                var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

                if (accessControl == null)
                {
                    // 创建新的Access_Control对象
                    accessControl = new Access_Control()
                    {
                        subject = subject,
                        Objects = new List<Object>()
                    };
                }

                // 获取客体的原始信息（包括访问类和属主信息）
                int accessRank = 0; // 默认访问级别为空（0表示未设置）
                string accessCategories = ""; // 默认访问类别为空字符串
                string owner = string.Empty; // 默认属主为空
                bool isOwner = false; // 默认不是属主
                
                // 查找客体的原始信息
                var allAccessControls = _accessControlCollection.Find(_ => true).ToList();
                var allObjectRecords = allAccessControls
                    .Where(ac => ac.Objects != null)
                    .SelectMany(ac => ac.Objects)
                    .ToList();
                var originalObject = allObjectRecords.FirstOrDefault(obj => obj.@object == objectName);
                
                if (originalObject != null)
                {
                    // 使用客体的原始信息
                    accessRank = originalObject.AccessRank;
                    accessCategories = originalObject.AccessCategories;
                    owner = originalObject.Owner; // 获取原始属主
                    // 注意：对于被授权用户，isOwner始终为false，只有创建者才是属主
                }

                // 检查是否已存在该对象的权限
                var existingObject = accessControl.Objects.FirstOrDefault(obj => obj.@object == objectName);
                if (existingObject != null)
                {
                    // 更新现有权限，保留访问类和属主信息
                    existingObject.Right = right;
                    // 保留原始访问类信息
                    existingObject.AccessRank = accessRank;
                    existingObject.AccessCategories = accessCategories;
                    // 保留原始属主信息，不更改
                    existingObject.Owner = owner;
                    // 被授权用户不是属主，设置为false
                    existingObject.IsOwner = false;
                }
                else
                {
                    // 添加新的对象权限，设置默认路径为资源池目录
                    string resourcePath = System.IO.Path.Combine(@"C:\Users\zjr\Desktop\cs\资源池", $"{objectName}.txt");
                    accessControl.Objects.Add(new Object()
                    {
                        @object = objectName,
                        subject = subject,
                        Right = right,
                        resourcePath = resourcePath,
                        AccessRank = accessRank, // 保存客体的原始访问级别
                        AccessCategories = accessCategories, // 保存客体的原始访问类别
                        Owner = owner, // 保存客体的原始属主，不更改
                        IsOwner = false // 被授权用户不是属主，设置为false
                    });
                }

                // 保存更新
                if (accessControl.Id == MongoDB.Bson.ObjectId.Empty)
                {
                    // 新对象，插入
                    _accessControlCollection.InsertOne(accessControl);
                }
                else
                {
                    // 现有对象，更新
                    _accessControlCollection.ReplaceOne(filter, accessControl);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("添加权限失败: " + ex.Message);
            }
        }
        // 获取特定对象的完整路径
        public string GetObjectFilePath(string subject, string objectName)
        {
            try
            {
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
                var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

                if (accessControl != null && accessControl.Objects != null)
                {
                    // 查找特定对象
                    var obj = accessControl.Objects.FirstOrDefault(o => o.@object == objectName);
                    if (obj != null && !string.IsNullOrEmpty(obj.resourcePath))
                    {
                        return obj.resourcePath;
                    }
                }

                // 如果找不到对象或路径，尝试使用默认路径
                string defaultResourcePath = @"C:\Users\zjr\Desktop\cs\资源池";
                return System.IO.Path.Combine(defaultResourcePath, $"{objectName}.txt");
            }
            catch (Exception ex)
            {
                throw new Exception("获取对象路径失败: " + ex.Message);
            }
        }
        
        // 获取所有权限记录
        public List<Dictionary<string, string>> GetAllPermissions()
        {
            List<Dictionary<string, string>> allPermissions = new List<Dictionary<string, string>>();
            
            try
            {
                // 查询所有权限文档
                var allAccessControls = _accessControlCollection.Find(_ => true).ToList();
                
                // 遍历每个权限文档
                foreach (var accessControl in allAccessControls)
                {
                    if (accessControl.Objects != null)
                    {
                        // 遍历每个对象权限
                        foreach (var obj in accessControl.Objects)
                        {
                            Dictionary<string, string> permission = new Dictionary<string, string>();
                            permission.Add("Subject", accessControl.subject);
                            permission.Add("Object", obj.@object);
                            permission.Add("Right", obj.Right);
                            allPermissions.Add(permission);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("获取所有权限记录失败: " + ex.Message);
            }
            
            return allPermissions;
        }
        
        // 获取所有 Access_Control 文档
        public List<Access_Control> GetAllAccessControls()
        {
            try
            {
                return _accessControlCollection.Find(_ => true).ToList();
            }
            catch (Exception ex)
            {
                throw new Exception("获取所有 Access_Control 文档失败: " + ex.Message);
            }
        }

        // 获取指定对象的AccessRank
        public int GetObjectAccessRank(string subject, string objectName)
        {
            try
            {
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
                var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

                if (accessControl != null && accessControl.Objects != null)
                {
                    // 查找特定对象
                    var obj = accessControl.Objects.FirstOrDefault(o => o.@object == objectName);
                    if (obj != null)
                    {
                        return obj.AccessRank;
                    }
                }

                // 如果找不到对象，返回默认级别1
                return 1;
            }
            catch (Exception ex)
            {
                throw new Exception("获取对象访问级别失败: " + ex.Message);
            }
        }

        // 获取指定主题和对象的访问类别
        public HashSet<string> GetObjectAccessCategories(string subject, string objectName)
        {
            try
            {
                // 查找用户的权限文档
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
                var accessControl = _accessControlCollection.Find(filter).FirstOrDefault();

                if (accessControl != null && accessControl.Objects != null)
                {
                    // 查找匹配的对象权限
                    var obj = accessControl.Objects.FirstOrDefault(o => o.@object == objectName);
                    if (obj != null && !string.IsNullOrEmpty(obj.AccessCategories))
                    {
                        // 解析AccessCategories字符串为HashSet<string>
                        return new HashSet<string>(obj.AccessCategories.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    }
                }

                return new HashSet<string>();
            }
            catch (Exception ex)
            {
                throw new Exception("获取对象访问类别失败: " + ex.Message);
            }
        }

        // 删除指定资源的所有权限记录
        public void DeleteResourcePermissions(string resource)
        {
            try
            {
                // 获取所有Access_Control文档
                var allAccessControls = _accessControlCollection.Find(_ => true).ToList();

                // 遍历每个文档，删除包含该资源的所有Object条目
                foreach (var accessControl in allAccessControls)
                {
                    if (accessControl.Objects != null && accessControl.Objects.Count > 0)
                    {
                        // 记录删除前的数量
                        int beforeCount = accessControl.Objects.Count;
                        
                        // 删除所有包含该资源的Object条目
                        accessControl.Objects.RemoveAll(obj => obj.@object == resource);
                        
                        // 如果有删除操作，更新文档
                        if (accessControl.Objects.Count < beforeCount)
                        {
                            var filter = Builders<Access_Control>.Filter.Eq(ac => ac.Id, accessControl.Id);
                            _accessControlCollection.ReplaceOne(filter, accessControl);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("删除资源权限失败: " + ex.Message);
            }
        }

        // 更新指定对象的访问信息
        public void UpdateObjectAccessInfo(string objectName, int accessRank, string accessCategories)
        {
            try
            {
                // 获取所有Access_Control文档
                var allAccessControls = _accessControlCollection.Find(_ => true).ToList();

                // 遍历每个文档，更新包含该对象的所有Object条目
                foreach (var accessControl in allAccessControls)
                {
                    if (accessControl.Objects != null && accessControl.Objects.Count > 0)
                    {
                        bool hasChanges = false;
                        
                        // 更新所有包含该对象的Object条目
                        foreach (var obj in accessControl.Objects)
                        {
                            if (obj.@object == objectName)
                            {
                                obj.AccessRank = accessRank;
                                obj.AccessCategories = accessCategories;
                                hasChanges = true;
                            }
                        }
                        
                        // 如果有更新操作，更新文档
                        if (hasChanges)
                        {
                            var filter = Builders<Access_Control>.Filter.Eq(ac => ac.Id, accessControl.Id);
                            _accessControlCollection.ReplaceOne(filter, accessControl);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("更新对象访问信息失败: " + ex.Message);
            }
        }

        // 删除指定主题的整个Access_Control文档
        public void DeleteSubject(string subject)
        {
            try
            {
                // 构建过滤条件，匹配指定主题
                var filter = Builders<Access_Control>.Filter.Eq(ac => ac.subject, subject);
                
                // 删除匹配的文档
                _accessControlCollection.DeleteOne(filter);
            }
            catch (Exception ex)
            {
                throw new Exception("删除主题失败: " + ex.Message);
            }
        }

                // 解析mydb.js文件，获取特定数据
        public List<Dictionary<string, string>> ParseMydbJsFile()
        {
            try
            {
                // 存储解析出的对象数据，用于去重
                Dictionary<string, Dictionary<string, string>> objectsMap = new Dictionary<string, Dictionary<string, string>>();
                
                // 从MongoDB获取所有Access_Control文档
                var allDocuments = _accessControlCollection.Find(_ => true).ToList();
                
                // 遍历所有文档
                foreach (var doc in allDocuments)
                {
                    if (doc.Objects != null && doc.Objects.Count > 0)
                    {
                        // 遍历Objects列表
                        foreach (var obj in doc.Objects)
                        {
                            // 使用对象名作为键进行去重
                            if (!objectsMap.ContainsKey(obj.@object))
                            {
                                var objectData = new Dictionary<string, string>
                                {
                                    { "object", obj.@object },
                                    { "AccessRank", obj.AccessRank.ToString() },
                                    { "AccessCategories", obj.AccessCategories }
                                };
                                objectsMap[obj.@object] = objectData;
                            }
                        }
                    }
                }
                
                // 构建最终结果列表
                List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();
                
                // 遍历去重后的对象，提取需要的字段
                foreach (var obj in objectsMap.Values)
                {
                    result.Add(obj);
                }
                
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"从MongoDB获取数据失败: {ex.Message}");
                return new List<Dictionary<string, string>>();
            }
        }
    }
}