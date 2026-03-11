// MACSecurityPolicy.cs
using MongoDB.Driver;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Odbc;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 信息安全
{
    // 使用单例模式，确保整个应用中只有一个策略库实例
    public sealed class MACSecurityPolicy
    {
        // 1. 单例实例
        private static readonly Lazy<MACSecurityPolicy> lazy =
            new Lazy<MACSecurityPolicy>(() => new MACSecurityPolicy());
        private string ConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection Conn = null;

        public static MACSecurityPolicy Instance { get { return lazy.Value; } }

        // 2. MongoDB 连接信息
        public string GetConnectionString() => _connectionString;
        public string GetDatabaseName() => _databaseName;
        
        private readonly string _connectionString = "mongodb://localhost:27017"; // 替换为你的连接字符串
        private readonly string _databaseName = "MacSecurityDB"; // 数据库名
        private readonly IMongoCollection<Subject> _subjectsCollection;
        private readonly IMongoCollection<SecurableObject> _objectsCollection;

        // 3. 私有构造函数，防止外部实例化
        private MACSecurityPolicy()
        {
            try
            {
                var client = new MongoClient(_connectionString);
                var database = client.GetDatabase(_databaseName);
                _subjectsCollection = database.GetCollection<Subject>("subjects");
                _objectsCollection = database.GetCollection<SecurableObject>("objects");
                Console.WriteLine("MACSecurityPolicy: 成功连接到 MongoDB。");
            }
            catch (Exception ex)
            {
                // 在实际应用中，这里应该记录日志而不是简单地打印
                Console.WriteLine($"MACSecurityPolicy: 连接 MongoDB 失败: {ex.Message}");
                throw; // 抛出异常，使应用启动失败，因为安全策略库是核心组件
            }
        }

        // --- 主体(Subject)管理 ---
        public Subject GetSubject(string subjectName)
        {
            // 同步查询
            return _subjectsCollection.Find(s => s.Name == subjectName).FirstOrDefault();
        }

        public async Task AddOrUpdateSubjectAsync(Subject subject)
        {
            var filter = Builders<Subject>.Filter.Eq(s => s.Name, subject.Name);
            await _subjectsCollection.ReplaceOneAsync(filter, subject, new ReplaceOptions { IsUpsert = true });
        }

        // --- 客体(Object)管理 ---
        public SecurableObject GetObject(string objectName)
        {
            // 同步查询
            return _objectsCollection.Find(o => o.Name == objectName).FirstOrDefault();
        }

        public List<SecurableObject> GetAllObjects()
        {
            // 同步查询所有客体
            return _objectsCollection.Find(_ => true).ToList();
        }

        public async Task AddOrUpdateObjectAsync(SecurableObject securableObject)
        {
            var filter = Builders<SecurableObject>.Filter.Eq(o => o.Name, securableObject.Name);
            await _objectsCollection.ReplaceOneAsync(filter, securableObject, new ReplaceOptions { IsUpsert = true });
        }
        public string Rolevalue(string subjectName)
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
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        string role;
                        role = result.ToString();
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
        // --- 核心访问决策方法 ---
        public bool CanAccess(string subjectName, string objectName, string requestedRight,int objrank, HashSet<string> objcategories)
        {

            //var subject = GetSubject(subjectName);
            //var obj = GetObject(objectName);
            //int objectAccessRank = _accessControlQuery.GetObjectAccessRank(subjectName, objectName);
            string role = Rolevalue(subjectName);
            var subject = MACSecurityPolicy.Instance.GetSubject(role);


                        // Bell-LaPadula模型：No Read Up, No Write Down
                        switch (requestedRight.ToLower())
                        {
                            case "r":  // 只读 - 不能向上读取 (No Read Up)
                                return CanRead(subject, objrank, objcategories);

                            case "w":  // 只写 - 不能向下写入 (No Write Down)
                                return CanWrite(subject, objrank, objcategories);

                            case "rw": // 读写 - 同时遵守两个规则
                                return CanRead(subject, objrank, objcategories) && CanWrite(subject, objrank, objcategories);

                            case "x":  // 执行
                                return CanExecute(subject, objrank, objcategories);

                            default:
                                return false;
                        }
        }


        private bool CanRead(Subject subject, int objrank, HashSet<string> objcategories)
        {
            // 级别检查：主体的许可级别 >= 客体的机密级别
            // 1=绝密 > 2=机密 > 3=秘密 > 4=无密
            
            if (objrank != 0) {
                bool levelCheck = subject.AccessClass.R <= objrank;

                // 类别检查：主体需要知道客体所属的全部信息项
                bool categoryCheck = subject.AccessClass.C.IsSupersetOf(objcategories);
                return levelCheck && categoryCheck;
            }
            else
            {
                return false;
            }

               
        }

        private bool CanWrite(Subject subject, int objrank, HashSet<string> objcategories)
        {
            // 级别检查：主体的安全级别 <= 客体的安全级别
            // 数字比较：S.R >= O.R（因为1=绝密 > 2=机密 > 3=秘密 > 4=无密）
            if (objrank != 0)
            {
                bool levelCheck = subject.AccessClass.R >= objrank;

                // 类别检查：主体的范畴集是客体范畴集的子集
                // 即O的范畴集包含S的范畴集的所有元素
                bool categoryCheck = subject.AccessClass.C.IsSupersetOf(objcategories);

                return levelCheck && categoryCheck;
            }
            else
            {
                return false;
            }
        }


        private bool CanExecute(Subject subject, int objrank, HashSet<string> objcategories)
        {
            // 执行权限类似于读取权限
            return CanRead(subject, objrank, objcategories);
        }


        private bool IsSubset(string subSet, string superSet)
        {
            if (string.IsNullOrEmpty(subSet))
            {
                return true; // 空集是任何集合的子集
            }

            if (string.IsNullOrEmpty(superSet))
            {
                return false; // 非空集不是空集的子集
            }

            foreach (char c in subSet)
            {
                if (!superSet.Contains(c))
                {
                    return false;
                }
            }

            return true;
        }





    }
}