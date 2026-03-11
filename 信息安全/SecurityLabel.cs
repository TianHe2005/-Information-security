// SecurityLabel.cs
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;

namespace 信息安全
{
    // 这个类将作为嵌套对象存储在 Subject 和 SecurableObject 中
    public class SecurityLabel
    {
        [BsonElement("rank")]
        public int R { get; set; } // R级别 (1-4: 1=无密, 2=秘密, 3=机密, 4=绝密)
        
        [BsonElement("categories")]
        public HashSet<string> C { get; set; } = new HashSet<string>(); // 类别 (如 {'a', 'b'}，表示成绩、学生名单等)

        // 无参构造函数
        public SecurityLabel()
        {
            R = 1;
            C = new HashSet<string>();
        }

        // 安全的数据转换方法，防止格式异常
        public static int ParseRankSafe(dynamic rankValue)
        {
            try
            {
                if (rankValue == null) return 1;
                
                // 如果已经是int类型，直接返回
                if (rankValue is int intValue)
                    return intValue;
                
                // 如果是字符串，尝试解析
                if (rankValue is string stringValue)
                {
                    if (int.TryParse(stringValue, out int result))
                        return result;
                    return 1; // 默认值
                }
                
                // 其他类型尝试转换
                return Convert.ToInt32(rankValue);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"解析Rank失败: {rankValue}, 错误: {ex.Message}");
                return 1; // 返回默认值
            }
        }
        
        // 安全构造函数，接受可能的数据格式异常
        public static SecurityLabel CreateSafe(dynamic rankValue, dynamic categoriesValue)
        {
            try
            {
                var label = new SecurityLabel();
                label.R = ParseRankSafe(rankValue);
                
                // 安全处理categories
                if (categoriesValue != null)
                {
                    if (categoriesValue is HashSet<string> hashSet)
                    {
                        label.C = hashSet;
                    }
                    else if (categoriesValue is IEnumerable<object> enumerable)
                    {
                        label.C = new HashSet<string>(enumerable.Select(x => x.ToString()));
                    }
                    else if (categoriesValue is string str)
                    {
                        // 如果是字符串，按逗号分割
                        label.C = new HashSet<string>(str.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    }
                }
                
                return label;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"创建SecurityLabel失败: {ex.Message}");
                return new SecurityLabel(); // 返回默认标签
            }
        }
        
        // 访问级别描述，用于显示
        public string RankDescription
        {
            get
            {
                switch (R)
                {
                    case 1: return "无密";
                    case 2: return "秘密";
                    case 3: return "机密";
                    case 4: return "绝密";
                    default: return "未知";
                }
            }
        }

        // 为了方便在界面上显示，重写 ToString 方法
        public override string ToString()
        {
            return $"R{R}({RankDescription}), C{{{string.Join(",", C)}}}";
        }
    }
}