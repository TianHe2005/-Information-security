using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Driver;
using System.Windows.Forms;

namespace 信息安全
{
    internal class MACSecurityPolicyInitializer
    {
        // 初始化数据库连接
        public static async Task<bool> InitializeDatabaseAsync()
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                
                // 检查是否已初始化
                var subjectsCollection = database.GetCollection<Subject>("subjects");
                var objectsCollection = database.GetCollection<SecurableObject>("objects");
                
                var subjectCount = subjectsCollection.CountDocuments(_ => true);
                var objectCount = objectsCollection.CountDocuments(_ => true);
                
                // 如果数据库为空，初始化默认数据
                if (subjectCount == 0)
                {
                    await InitializeDefaultSubjectsAsync();
                }
                
                if (objectCount == 0)
                {
                    await InitializeDefaultObjectsAsync();
                }
                
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 初始化数据库失败: {ex.Message}");
                return false;
            }
        }

        // 初始化默认主体
        private static async Task InitializeDefaultSubjectsAsync()
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<Subject>("subjects");
                
                // 创建默认主体
                var defaultSubjects = new List<Subject>
                {
                    new Subject
                    {
                        Name = "admin",
                        AccessClass = new SecurityLabel
                        {
                            R = 1,
                            C = new HashSet<string> { "a", "b", "c" }
                        }
                    },
                    new Subject
                    {
                        Name = "teacher",
                        AccessClass = new SecurityLabel
                        {
                            R = 2,
                            C = new HashSet<string> { "a", "b" }
                        }
                    },
                    new Subject
                    {
                        Name = "student",
                        AccessClass = new SecurityLabel
                        {
                            R = 3,
                            C = new HashSet<string> { "a" }
                        }
                    },
                    new Subject
                    {
                        Name = "guest",
                        AccessClass = new SecurityLabel
                        {
                            R = 4,
                            C = new HashSet<string>()
                        }
                    }
                };
                
                await collection.InsertManyAsync(defaultSubjects);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 初始化默认主体失败: {ex.Message}");
            }
        }

        // 初始化默认客体
        private static async Task InitializeDefaultObjectsAsync()
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<SecurableObject>("objects");
                
                // 创建默认客体
                var defaultObjects = new List<SecurableObject>
                {
                    new SecurableObject
                    {
                        Name = "成绩系统",
                        AccessClass = new SecurityLabel
                        {
                            R = 2,
                            C = new HashSet<string> { "a" }
                        }
                    },
                    new SecurableObject
                    {
                        Name = "学生名单",
                        AccessClass = new SecurityLabel
                        {
                            R = 2,
                            C = new HashSet<string> { "b" }
                        }
                    },
                    new SecurableObject
                    {
                        Name = "课程信息",
                        AccessClass = new SecurityLabel
                        {
                            R = 3,
                            C = new HashSet<string> { "c" }
                        }
                    },
                    new SecurableObject
                    {
                        Name = "公开资料",
                        AccessClass = new SecurityLabel
                        {
                            R = 4,
                            C = new HashSet<string>()
                        }
                    }
                };
                
                await collection.InsertManyAsync(defaultObjects);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 初始化默认客体失败: {ex.Message}");
            }
        }

        // 获取所有主体
        public static List<Subject> GetAllSubjects()
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<Subject>("subjects");
                
                return collection.Find(_ => true).ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 获取主体列表失败: {ex.Message}");
                return new List<Subject>();
            }
        }

        // 获取所有客体
        public static List<SecurableObject> GetAllObjects()
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<SecurableObject>("objects");
                
                return collection.Find(_ => true).ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 获取客体列表失败: {ex.Message}");
                return new List<SecurableObject>();
            }
        }

        // 删除主体
        public static async Task<bool> DeleteSubjectAsync(string subjectName)
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<Subject>("subjects");
                
                var filter = Builders<Subject>.Filter.Eq(s => s.Name, subjectName);
                var result = await collection.DeleteOneAsync(filter);
                
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 删除主体失败: {ex.Message}");
                return false;
            }
        }

        // 删除客体
        public static async Task<bool> DeleteObjectAsync(string objectName)
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<SecurableObject>("objects");
                
                var filter = Builders<SecurableObject>.Filter.Eq(o => o.Name, objectName);
                var result = await collection.DeleteOneAsync(filter);
                
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 删除客体失败: {ex.Message}");
                return false;
            }
        }

        // 添加新主体
        public static async Task<bool> AddSubjectAsync(Subject subject)
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<Subject>("subjects");
                
                // 检查是否存在同名主体
                var existingSubject = await collection.Find(s => s.Name == subject.Name).FirstOrDefaultAsync();
                if (existingSubject != null)
                {
                    Console.WriteLine($"MACSecurityPolicyInitializer: 主体 '{subject.Name}' 已存在");
                    return false;
                }
                
                await collection.InsertOneAsync(subject);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 添加主体失败: {ex.Message}");
                return false;
            }
        }

        // 添加新客体
        public static async Task<bool> AddObjectAsync(SecurableObject securableObject)
        {
            try
            {
                var client = new MongoClient(MACSecurityPolicy.Instance.GetConnectionString());
                var database = client.GetDatabase(MACSecurityPolicy.Instance.GetDatabaseName());
                var collection = database.GetCollection<SecurableObject>("objects");
                
                // 检查是否存在同名客体
                var existingObject = await collection.Find(o => o.Name == securableObject.Name).FirstOrDefaultAsync();
                if (existingObject != null)
                {
                    Console.WriteLine($"MACSecurityPolicyInitializer: 客体 '{securableObject.Name}' 已存在");
                    return false;
                }
                
                await collection.InsertOneAsync(securableObject);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MACSecurityPolicyInitializer: 添加客体失败: {ex.Message}");
                return false;
            }
        }
    }
}