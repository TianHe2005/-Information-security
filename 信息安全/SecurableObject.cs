// SecurableObject.cs
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace 信息安全
{
    // 使用 SecurableObject 避免与 C# 的 Object 关键字冲突
    public class SecurableObject
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonElement("name")]
        public string Name { get; set; } // 对应你的 selectedFile

        [BsonElement("label")]
        public SecurityLabel AccessClass { get; set; } // 对应你的 AccessClass
    }
}