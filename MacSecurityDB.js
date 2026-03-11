/*
 Navicat Premium Dump Script

 Source Server         : Access_Control
 Source Server Type    : MongoDB
 Source Server Version : 80202 (8.2.2)
 Source Host           : localhost:27017
 Source Schema         : MacSecurityDB

 Target Server Type    : MongoDB
 Target Server Version : 80202 (8.2.2)
 File Encoding         : 65001

 Date: 03/01/2026 19:36:17
*/


// ----------------------------
// Collection structure for objects
// ----------------------------
db.getCollection("objects").drop();
db.createCollection("objects");

// ----------------------------
// Documents of objects
// ----------------------------
db.getCollection("objects").insert([ {
    _id: ObjectId("695518228e469d0c711fe379"),
    name: "成绩系统",
    label: {
        rank: Int32("2"),
        categories: [
            "a"
        ]
    }
} ]);
db.getCollection("objects").insert([ {
    _id: ObjectId("695518228e469d0c711fe37a"),
    name: "学生名单",
    label: {
        rank: Int32("2"),
        categories: [
            "b"
        ]
    }
} ]);
db.getCollection("objects").insert([ {
    _id: ObjectId("695518228e469d0c711fe37b"),
    name: "课程信息",
    label: {
        rank: Int32("3"),
        categories: [
            "c"
        ]
    }
} ]);
db.getCollection("objects").insert([ {
    _id: ObjectId("695518228e469d0c711fe37c"),
    name: "公开资料",
    label: {
        rank: Int32("4"),
        categories: [ ]
    }
} ]);

// ----------------------------
// Collection structure for subjects
// ----------------------------
db.getCollection("subjects").drop();
db.createCollection("subjects");

// ----------------------------
// Documents of subjects
// ----------------------------
db.getCollection("subjects").insert([ {
    _id: ObjectId("695518228e469d0c711fe375"),
    name: "admin",
    label: {
        rank: Int32("4"),
        categories: [
            "a",
            "b",
            "c"
        ]
    }
} ]);
db.getCollection("subjects").insert([ {
    _id: ObjectId("695518228e469d0c711fe376"),
    name: "teacher",
    label: {
        rank: Int32("3"),
        categories: [
            "a",
            "b",
            "c",
            "d"
        ]
    }
} ]);
db.getCollection("subjects").insert([ {
    _id: ObjectId("695518228e469d0c711fe377"),
    name: "student",
    label: {
        rank: Int32("2"),
        categories: [
            "a"
        ]
    }
} ]);
db.getCollection("subjects").insert([ {
    _id: ObjectId("695518228e469d0c711fe378"),
    name: "guest",
    label: {
        rank: Int32("1"),
        categories: [ ]
    }
} ]);
