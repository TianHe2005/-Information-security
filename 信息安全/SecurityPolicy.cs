using System;
using System.Collections.Generic;
using System.Linq;

namespace 信息安全
{
    /// <summary>
    /// 访问类属性 - MAC的核心概念
    /// R: 绝密级别 (1=绝密, 2=机密, 3=秘密, 4=无密)
    /// C: 信息主体集合 (用小写字母表示，如 a=成绩, b=学生名单)
    /// </summary>
    public class AccessClass
    {
        /// <summary>
        /// 绝密级别 (1-4, 数字越大越机密)
        /// </summary>
        public int R { get; set; }
        
        /// <summary>
        /// 信息主体集合 (用小写字母表示)
        /// </summary>
        public string C { get; set; }

        public AccessClass(int r, string c)
        {
            R = r;
            C = c ?? string.Empty;
        }

        public override string ToString()
        {
            return $"R{R}({C})";
        }
    }

    /// <summary>
    /// MAC主体 (用户)
    /// </summary>
    public class Subject
    {
        public string Name { get; set; }
        public AccessClass AccessClass { get; set; }

        public Subject(string name, int r, string c)
        {
            Name = name;
            AccessClass = new AccessClass(r, c);
        }
    }

    /// <summary>
    /// MAC客体 (资源文件)
    /// </summary>
    public class Object
    {
        public string Name { get; set; }
        public AccessClass AccessClass { get; set; }

        public Object(string name, int r, string c)
        {
            Name = name;
            AccessClass = new AccessClass(r, c);
        }
    }

    /// <summary>
    /// MAC安全策略 - 基于Bell-LaPadula模型
    /// </summary>
    public class MACSecurityPolicy
    {
        private static MACSecurityPolicy _instance;
        private Dictionary<string, Subject> _subjects;
        private Dictionary<string, Object> _objects;

        public static MACSecurityPolicy Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new MACSecurityPolicy();
                }
                return _instance;
            }
        }

        private MACSecurityPolicy()
        {
            _subjects = new Dictionary<string, Subject>();
            _objects = new Dictionary<string, Object>();
            InitializeDefaultSubjects();
            InitializeDefaultObjects();
        }

        /// <summary>
        /// 初始化默认主体 (用户)
        /// </summary>
        private void InitializeDefaultSubjects()
        {
            // 添加默认用户及其访问类属性
            AddSubject("admin", 1, "ab");      // 系统管理员，绝密级别1，可访问所有类型
            AddSubject("teacher", 2, "ab");   // 教师，机密级别2，可访问成绩和学生名单
            AddSubject("student", 3, "a");    // 学生，秘密级别3，只能访问成绩
            AddSubject("guest", 4, "");       // 访客，无密级别4，无特殊访问权限
        }

        /// <summary>
        /// 初始化默认客体 (资源)
        /// </summary>
        private void InitializeDefaultObjects()
        {
            // 添加默认资源及其访问类属性
            AddObject("成绩", 1, "a");      // 成绩文件，绝密级别1，类型a
            AddObject("学生名单", 1, "b");   // 学生名单，绝密级别1，类型b
            AddObject("课程信息", 2, "c");   // 课程信息，机密级别2，类型c
            AddObject("公告", 4, "");        // 公告，无密级别4，无特殊类型
        }

        /// <summary>
        /// 添加主体 (用户)
        /// </summary>
        public void AddSubject(string name, int r, string c)
        {
            if (!_subjects.ContainsKey(name))
            {
                _subjects[name] = new Subject(name, r, c);
            }
        }

        /// <summary>
        /// 添加或更新客体 (资源)
        /// </summary>
        public void AddObject(string name, int r, string c)
        {
            // 如果对象已存在则更新，不存在则创建
            _objects[name] = new Object(name, r, c);
        }
        
        /// <summary>
        /// 仅添加客体（如果已存在则不更新）
        /// </summary>
        public void AddObjectIfNotExists(string name, int r, string c)
        {
            if (!_objects.ContainsKey(name))
            {
                _objects[name] = new Object(name, r, c);
            }
        }

        /// <summary>
        /// 获取主体信息
        /// </summary>
        public Subject GetSubject(string name)
        {
            _subjects.TryGetValue(name, out Subject subject);
            return subject;
        }

        /// <summary>
        /// 获取客体信息
        /// </summary>
        public Object GetObject(string name)
        {
            _objects.TryGetValue(name, out Object obj);
            return obj;
        }

        /// <summary>
        /// MAC访问控制检查
        /// 主体可以访问客体，当且仅当：
        /// 1. 主体许可级别 >= 客体机密级别 (数字比较，数字越小级别越高)
        /// 2. 主体需要知道客体所属的全部信息项
        /// </summary>
        public bool CanAccess(string subjectName, string objectName, string operation)
        {
            var subject = GetSubject(subjectName);
            var obj = GetObject(objectName);

            if (subject == null || obj == null)
            {
                return false;
            }

            // Bell-LaPadula模型：No Read Up, No Write Down
            switch (operation.ToLower())
            {
                case "r":  // 只读 - 不能向上读取 (No Read Up)
                    return CanRead(subject, obj);
                    
                case "w":  // 只写 - 不能向下写入 (No Write Down)
                    return CanWrite(subject, obj);
                    
                case "rw": // 读写 - 同时遵守两个规则
                    return CanRead(subject, obj) && CanWrite(subject, obj);
                    
                case "x":  // 执行
                    return CanExecute(subject, obj);
                    
                default:
                    return false;
            }
        }

        /// <summary>
        /// 读取权限检查 - 不能向上读取机密级别更高的文件
        /// </summary>
        private bool CanRead(Subject subject, Object obj)
        {
            // 级别检查：主体的许可级别 >= 客体的机密级别
            // 1=绝密 > 2=机密 > 3=秘密 > 4=无密
            bool levelCheck = subject.AccessClass.R <= obj.AccessClass.R;

            // 类别检查：主体需要知道客体所属的全部信息项
            bool categoryCheck = IsSubset(obj.AccessClass.C, subject.AccessClass.C);

            return levelCheck && categoryCheck;
        }

        /// <summary>
        /// 写入权限检查 - 只能写入访问类大于或等于自身的客体
        /// 规则：若主体 S 要写入客体 O，则必须满足
        /// 1. S的安全级别 ≤ O的安全级别 （数字比较：S.R >= O.R，因为数字越小级别越高）
        /// 2. S的范畴集 ⊆ O的范畴集 （O的范畴集包含S的范畴集的所有元素）
        /// </summary>
        private bool CanWrite(Subject subject, Object obj)
        {
            // 级别检查：主体的安全级别 <= 客体的安全级别
            // 数字比较：S.R >= O.R（因为1=绝密 > 2=机密 > 3=秘密 > 4=无密）
            bool levelCheck = subject.AccessClass.R >= obj.AccessClass.R;

            // 类别检查：主体的范畴集是客体范畴集的子集
            // 即O的范畴集包含S的范畴集的所有元素
            bool categoryCheck = IsSubset(subject.AccessClass.C, obj.AccessClass.C);

            return levelCheck && categoryCheck;
        }

        /// <summary>
        /// 执行权限检查 - 类似于读取权限
        /// </summary>
        private bool CanExecute(Subject subject, Object obj)
        {
            // 执行权限类似于读取权限
            return CanRead(subject, obj);
        }

        /// <summary>
        /// 检查subSet是否为superSet的子集
        /// 例如：subSet="ab", superSet="abc" -> true
        ///       subSet="bc", superSet="ab" -> false
        /// </summary>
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

        /// <summary>
        /// 获取所有主体列表
        /// </summary>
        public List<Subject> GetAllSubjects()
        {
            return _subjects.Values.ToList();
        }

        /// <summary>
        /// 获取所有客体列表
        /// </summary>
        public List<Object> GetAllObjects()
        {
            return _objects.Values.ToList();
        }

        /// <summary>
        /// 显示安全策略信息
        /// </summary>
        public void DisplayPolicyInfo()
        {
            Console.WriteLine("=== MAC安全策略库 ===");
            Console.WriteLine("主体列表：");
            foreach (var subject in _subjects.Values)
            {
                Console.WriteLine($"  {subject.Name}: {subject.AccessClass}");
            }

            Console.WriteLine("\n客体列表：");
            foreach (var obj in _objects.Values)
            {
                Console.WriteLine($"  {obj.Name}: {obj.AccessClass}");
            }

            Console.WriteLine("\n安全级别说明：");
            Console.WriteLine("  R1=绝密 > R2=机密 > R3=秘密 > R4=无密");
            Console.WriteLine("  类型说明：a=成绩, b=学生名单, c=课程信息");
        }
    }
}