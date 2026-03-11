/*
 Navicat Premium Dump Script

 Source Server         : Access_Control
 Source Server Type    : MongoDB
 Source Server Version : 80202 (8.2.2)
 Source Host           : localhost:27017
 Source Schema         : mydb

 Target Server Type    : MongoDB
 Target Server Version : 80202 (8.2.2)
 File Encoding         : 65001

 Date: 09/01/2026 12:08:46
*/


// ----------------------------
// Collection structure for Directory_Access
// ----------------------------
db.getCollection("Directory_Access").drop();
db.createCollection("Directory_Access");

// ----------------------------
// Documents of Directory_Access
// ----------------------------
db.getCollection("Directory_Access").insert([ {
    _id: ObjectId("695fa078d37d5a13e3cea23d"),
    subject: "201111",
    Objects: [
        {
            object: "File1",
            subject: "201111",
            Right: "r",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File1.txt",
            AccessRank: Int32("4"),
            AccessCategories: "a,b,c"
        },
        {
            object: "File2",
            subject: "201111",
            Right: "w",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File2.txt",
            AccessRank: Int32("4"),
            AccessCategories: "a,b,c"
        },
        {
            object: "File3",
            subject: "201111",
            Right: "rw",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File3.txt",
            AccessRank: Int32("4"),
            AccessCategories: "a,b,c"
        },
        {
            object: "File4",
            subject: "201111",
            Right: "x",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File4.txt",
            AccessRank: Int32("4"),
            AccessCategories: "a,b,c"
        }
    ],
    Right: "r",
    resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池"
} ]);
db.getCollection("Directory_Access").insert([ {
    _id: ObjectId("695fa43c6e49c99b3f1a4617"),
    subject: "200511",
    Objects: [ ],
    Right: null,
    resourcePath: null
} ]);
db.getCollection("Directory_Access").insert([ {
    _id: ObjectId("695fa4c9127fc0739106a5b4"),
    subject: "202611",
    Objects: [ ],
    Right: null,
    resourcePath: null
} ]);
db.getCollection("Directory_Access").insert([ {
    _id: ObjectId("695fb187eb76e5bd7ccd184b"),
    subject: "202811",
    Objects: [
        {
            object: "File1",
            subject: "202811",
            Right: "r",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File1.txt",
            AccessRank: Int32("4"),
            AccessCategories: "a,b,c",
            Owner: null,
            IsOwner: false
        },
        {
            object: "File3",
            subject: "202811",
            Right: "r",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File3.txt",
            AccessRank: Int32("0"),
            AccessCategories: null,
            Owner: null,
            IsOwner: false
        },
        {
            object: "File7",
            subject: "202811",
            Right: "r",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File7.txt",
            AccessRank: Int32("3"),
            AccessCategories: "a,b,c,d",
            Owner: "202211",
            IsOwner: false
        }
    ],
    Right: "r",
    resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池"
} ]);
db.getCollection("Directory_Access").insert([ {
    _id: ObjectId("696071e959546d0b8fe13033"),
    subject: "202711",
    Objects: [
        {
            object: "File1",
            subject: "202711",
            Right: "r",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File1.txt",
            AccessRank: Int32("4"),
            AccessCategories: "a,b,c"
        }
    ],
    Right: "r",
    resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池"
} ]);
db.getCollection("Directory_Access").insert([ {
    _id: ObjectId("6960793b7442e2763293aeed"),
    subject: "202211",
    Objects: [
        {
            object: "File7",
            subject: "202211",
            Right: "r",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File7.txt",
            AccessRank: Int32("3"),
            AccessCategories: "a,b,c,d",
            Owner: "202211",
            IsOwner: true
        },
        {
            object: "File8",
            subject: "202211",
            Right: "w",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File8.txt",
            AccessRank: Int32("3"),
            AccessCategories: "a,b,c,d",
            Owner: "202211",
            IsOwner: true
        },
        {
            object: "File9",
            subject: "202211",
            Right: "rw",
            resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池\\File9.txt",
            AccessRank: Int32("3"),
            AccessCategories: "a,b,c,d",
            Owner: "202211",
            IsOwner: true
        }
    ],
    Right: "rw",
    resourcePath: "C:\\Users\\zjr\\Desktop\\cs\\资源池"
} ]);
