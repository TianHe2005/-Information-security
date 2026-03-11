/*
 Navicat Premium Dump SQL

 Source Server         : MyLoginDB
 Source Server Type    : SQL Server
 Source Server Version : 16001150 (16.00.1150)
 Source Host           : .:1433
 Source Catalog        : UserDB
 Source Schema         : dbo

 Target Server Type    : SQL Server
 Target Server Version : 16001150 (16.00.1150)
 File Encoding         : 65001

 Date: 16/10/2025 21:41:08
*/


-- ----------------------------
-- Table structure for log
-- ----------------------------
IF EXISTS (SELECT * FROM sys.all_objects WHERE object_id = OBJECT_ID(N'[dbo].[log]') AND type IN ('U'))
	DROP TABLE [dbo].[log]
GO

CREATE TABLE [dbo].[log] (
  [log_id] int IDENTITY(1,1) NOT NULL,
  [user_id] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [password] varchar(100) COLLATE Chinese_PRC_CI_AS  NULL,
  [user_type] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [event] varchar(200) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [result] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [log_time] datetime DEFAULT GETDATE() NULL
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[log] SET (LOCK_ESCALATION = TABLE)
GO


-- ----------------------------
-- Primary Key structure for table log
-- ----------------------------
ALTER TABLE [dbo].[log] ADD CONSTRAINT [PK__log__5E54861E12345678] PRIMARY KEY CLUSTERED ([log_id] ASC)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON)  
ON [PRIMARY]
GO

-- ----------------------------
-- Foreign Key structure for table log
-- ----------------------------
ALTER TABLE [dbo].[log] ADD CONSTRAINT [FK_log_UserInfo] FOREIGN KEY ([user_id]) REFERENCES [dbo].[UserInfo] ([username]) ON DELETE CASCADE ON UPDATE CASCADE
GO