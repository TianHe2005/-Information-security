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
-- Table structure for UserInfo
-- ----------------------------
IF EXISTS (SELECT * FROM sys.all_objects WHERE object_id = OBJECT_ID(N'[dbo].[UserInfo]') AND type IN ('U'))
	DROP TABLE [dbo].[UserInfo]
GO

CREATE TABLE [dbo].[UserInfo] (
  [username] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [password_hash] varchar(128) COLLATE Chinese_PRC_CI_AS  NULL, -- 存放哈希迭代值（密码与r的及联进行n+1次哈希后的值）
  [password] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [email] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [user_type] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [audit_status] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  [register_time] varchar(100) COLLATE Chinese_PRC_CI_AS  NOT NULL,
  -- 锁定时间，使用北京时间格式 yyyy-MM-dd HH:mm:ss，账户将被强制锁定3分钟，修改此字段将被系统检测并视为可疑操作
[lock_time] varchar(100) COLLATE Chinese_PRC_CI_AS  NULL,
  -- 首次失败时间，使用'yyyy-MM-dd HH:mm:ss'格式的北京时间
  [first_fail_time] varchar(100) COLLATE Chinese_PRC_CI_AS  NULL,
  [attempt_count] int DEFAULT 0 NULL,
  -- 重置密码申请状态
  [reset_password] varchar(10) COLLATE Chinese_PRC_CI_AS  DEFAULT '否' NULL,
  -- 挑战值，用于身份认证
  [N] varchar(64) COLLATE Chinese_PRC_CI_AS  NULL, -- 存放挑战值n
  -- 随机数，用于增强安全性
  [R] varchar(64) COLLATE Chinese_PRC_CI_AS  NULL, -- 存放随机值r
  -- 添加触发器确保密码和哈希值始终一致
  CONSTRAINT DF_UserInfo_Password DEFAULT ('') FOR [password],
  CONSTRAINT DF_UserInfo_PasswordHash DEFAULT (NULL) FOR [password_hash]
)
GO

ALTER TABLE [dbo].[UserInfo] SET (LOCK_ESCALATION = TABLE)
GO


-- ----------------------------
-- Primary Key structure for table UserInfo
-- ----------------------------
ALTER TABLE [dbo].[UserInfo] ADD CONSTRAINT [PK__UserInfo__3214EC276E113A64] PRIMARY KEY CLUSTERED ([username] DESC)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON)  
ON [PRIMARY]
GO

-- 插入安全管理员用户
INSERT INTO [dbo].[UserInfo] ([username], [password], [email], [user_type], [audit_status], [register_time])
VALUES ('212311', '123456Zjr.', 'admin@example.com', '安全管理员', '已审核', CONVERT(VARCHAR(100), GETDATE(), 120))
GO

-- 插入新的安全管理员用户 202511
INSERT INTO [dbo].[UserInfo] ([username], [password], [email], [user_type], [audit_status], [register_time])
VALUES ('202511', '123456Zjr.', 'admin2025@example.com', '安全管理员', '已审核', CONVERT(VARCHAR(100), GETDATE(), 120))
GO

-- 为新用户生成认证值（N、R、password_hash）
EXEC sp_UpdateUserAuthValues '202511', '123456Zjr.'
GO

-- 更新所有用户的密码为固定值123456Zjr.，并生成对应的password_hash
-- 注意：实际应用中应使用参数化查询或ORM框架处理密码哈希
UPDATE [dbo].[UserInfo]
SET 
    [password] = '123456Zjr.',
    [password_hash] = CONVERT(VARCHAR(100), HASHBYTES('SHA2_256', '123456Zjr.'), 2)
GO

-- 创建触发器确保在插入或更新时自动更新N、R、password_hash认证值
CREATE TRIGGER trg_UserInfo_SetPassword
ON [dbo].[UserInfo]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    
    -- 只有当插入新记录且password为空时，才设置默认密码
    UPDATE u
    SET 
        u.[password] = ISNULL(i.[password], '')
    FROM [dbo].[UserInfo] u
    INNER JOIN inserted i ON u.[username] = i.[username];
    
    -- 更新N、R、password_hash认证值
    DECLARE @username VARCHAR(100);
    DECLARE @password VARCHAR(100);
    
    SELECT @username = username, @password = ISNULL(password, '') 
    FROM inserted;
    
    -- 调用存储过程更新认证值
    EXEC sp_UpdateUserAuthValues @username, @password;
END
GO

-- 插入触发器：确保保存明文密码（使用空字符串作为默认值）
CREATE TRIGGER trg_UserInfo_InsertPassword
ON [dbo].[UserInfo]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    
    -- 检查插入的记录是否没有提供password值或password为空
    UPDATE u
    SET u.password = '' -- 设置默认明文密码为空字符串
    FROM [dbo].[UserInfo] u
    INNER JOIN inserted i ON u.username = i.username
    WHERE u.password IS NULL;
END
GO

-- 初始化现有用户的N、R、H值
-- 为所有已存在的用户生成认证值
DECLARE @username VARCHAR(100);
DECLARE @password VARCHAR(100);
DECLARE user_cursor CURSOR FOR
SELECT username, password FROM [dbo].[UserInfo] WHERE N IS NULL OR R IS NULL OR H IS NULL;

OPEN user_cursor;
FETCH NEXT FROM user_cursor INTO @username, @password;

WHILE @@FETCH_STATUS = 0
BEGIN
    -- 为每个用户生成认证值
    EXEC sp_UpdateUserAuthValues @username, @password;
    
    FETCH NEXT FROM user_cursor INTO @username, @password;
END

CLOSE user_cursor;
DEALLOCATE user_cursor;
GO

-- 创建存储过程用于验证用户身份（基于N、R、password_hash值）
CREATE PROCEDURE sp_VerifyUserIdentity
    @username VARCHAR(100),
    @input_hash VARCHAR(128),
    @update_hash BIT = 0,
    @new_hash VARCHAR(128) OUTPUT,
    @current_n INT OUTPUT,
    @current_r VARCHAR(64) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    -- 获取用户的N、R、password_hash值
    DECLARE @N VARCHAR(64), @R VARCHAR(64), @stored_hash VARCHAR(128);
    
    SELECT @N = N, @R = R, @stored_hash = password_hash
    FROM [dbo].[UserInfo]
    WHERE [username] = @username;
    
    -- 检查是否找到了认证值
    IF @N IS NULL OR @R IS NULL OR @stored_hash IS NULL
    BEGIN
        SET @current_n = 0;
        SET @current_r = '';
        SET @new_hash = '';
        RETURN 0; -- 认证失败
    END
    
    SET @current_n = CONVERT(INT, @N);
    SET @current_r = @R;
    
    -- 计算期望的哈希值（对输入哈希再进行1次哈希）
    DECLARE @expected_hash VARCHAR(128);
    SET @expected_hash = CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', @input_hash), 2);
    
    -- 比较计算结果与存储的password_hash值
    IF @expected_hash = @stored_hash
    BEGIN
        -- 如果需要更新哈希值
        IF @update_hash = 1
        BEGIN
            -- 更新哈希值为客户端提供的输入哈希
            UPDATE [dbo].[UserInfo]
            SET password_hash = @input_hash
            WHERE [username] = @username;
            
            SET @new_hash = @input_hash;
        END
        RETURN 1; -- 认证成功
    END
    ELSE
    BEGIN
        SET @new_hash = '';
        RETURN 0; -- 认证失败
    END
END
GO



-- 移除僵尸账号相关存储过程

-- 创建存储过程用于生成和更新N、R、password_hash值
CREATE PROCEDURE sp_UpdateUserAuthValues
    @username VARCHAR(100),
    @new_password VARCHAR(100) = NULL,
    @n_value INT = NULL,
    @r_value VARCHAR(64) = NULL,
    @hash_value VARCHAR(128) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    -- 生成随机挑战值N (默认10-32之间的随机数)
    DECLARE @N INT = CASE WHEN @n_value IS NULL THEN FLOOR(RAND() * 23) + 10 ELSE @n_value END;
    
    -- 生成随机数R (32位随机字符串)
    DECLARE @R VARCHAR(64) = CASE WHEN @r_value IS NULL THEN CONVERT(VARCHAR(64), NEWID()) ELSE @r_value END;
    
    -- 计算哈希迭代值：对密码联结随机数进行哈希N+1次方
    DECLARE @hashed_password VARCHAR(128);
    
    -- 如果提供了哈希值，则直接使用
    IF @hash_value IS NOT NULL
    BEGIN
        SET @hashed_password = @hash_value;
    END
    -- 否则根据密码和随机数计算
    ELSE IF @new_password IS NOT NULL
    BEGIN
        DECLARE @input VARCHAR(200) = @new_password + @R;
        DECLARE @i INT = 1;
        
        -- 第一次哈希
        SET @hashed_password = CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', @input), 2);
        
        -- 进行N次额外哈希（总共N+1次）
        WHILE @i <= @N
        BEGIN
            SET @hashed_password = CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', @hashed_password), 2);
            SET @i = @i + 1;
        END;
    END
    -- 如果没有提供密码或哈希值，则保持现有password_hash值
    ELSE
    BEGIN
        SELECT @hashed_password = password_hash
        FROM [dbo].[UserInfo]
        WHERE [username] = @username;
        
        -- 如果password_hash值为空，则使用默认值
        IF @hashed_password IS NULL
        BEGIN
            SET @hashed_password = CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', ''), 2);
        END;
    END;
    
    -- 更新用户信息
    IF @new_password IS NOT NULL
    BEGIN
        UPDATE [dbo].[UserInfo]
        SET 
            [N] = CONVERT(VARCHAR(64), @N),
            [R] = @R,
            [password_hash] = @hashed_password,
            [password] = @new_password
        WHERE [username] = @username;
    END
    ELSE
    BEGIN
        UPDATE [dbo].[UserInfo]
        SET 
            [N] = CONVERT(VARCHAR(64), @N),
            [R] = @R,
            [password_hash] = @hashed_password
        WHERE [username] = @username;
    END;
    
    -- 返回生成的值
    SELECT @N AS N, @R AS R, @hashed_password AS password_hash;
END
GO

-- 创建存储过程用于递减N值
CREATE PROCEDURE sp_DecrementNValue
    @username VARCHAR(100),
    @reset_if_needed BIT = 1,
    @reset_n INT = 32,
    @new_n INT OUTPUT,
    @new_r VARCHAR(64) OUTPUT,
    @reset_performed BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @current_n INT;
    DECLARE @current_r VARCHAR(64);
    
    -- 获取当前N值
    SELECT @current_n = CONVERT(INT, N), @current_r = R
    FROM [dbo].[UserInfo]
    WHERE [username] = @username;
    
    SET @reset_performed = 0;
    
    -- 检查N值是否有效
    IF @current_n IS NULL
    BEGIN
        -- 如果N值无效，重置为默认值
        SET @new_n = @reset_n;
        SET @new_r = CONVERT(VARCHAR(64), NEWID());
        SET @reset_performed = 1;
    END
    ELSE
    BEGIN
        -- 递减N值
        SET @new_n = @current_n - 1;
        SET @new_r = @current_r;
        
        -- 如果N值小于等于2且需要重置
        IF @reset_if_needed = 1 AND @new_n <= 2
        BEGIN
            SET @new_n = @reset_n;
            SET @new_r = CONVERT(VARCHAR(64), NEWID());
            SET @reset_performed = 1;
        END
    END;
    
    -- 更新数据库中的N和R值
    UPDATE [dbo].[UserInfo]
    SET 
        N = CONVERT(VARCHAR(64), @new_n),
        R = @new_r
    WHERE [username] = @username;
END
GO