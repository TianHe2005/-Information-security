// Subject.cs
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace 信息安全
{
    public class Subject
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonElement("name")]
        public string Name { get; set; } // 对应你的 _userName

        [BsonElement("label")]
        public SecurityLabel AccessClass { get; set; } // 对应你的 AccessClass
    }
}