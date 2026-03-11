-- 为UserInfo表添加重置密码相关字段 - 使用GO分隔批处理确保列创建成功后再操作

-- 第一批次：添加字段
ALTER TABLE UserInfo
ADD reset_password_token NVARCHAR(255) NULL;
GO

ALTER TABLE UserInfo
ADD reset_password_expiry DATETIME NULL;
GO

ALTER TABLE UserInfo
ADD last_password_changed DATETIME NULL;
GO

-- 第二批次：添加索引
CREATE INDEX IX_UserInfo_ResetToken ON UserInfo(reset_password_token);
GO

-- 第三批次：更新现有记录的默认值
-- 首先验证字段是否已成功添加
IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'UserInfo' AND column_name = 'last_password_changed')
BEGIN
    -- 检查表中是否存在register_time字段，如果存在则使用它，否则使用当前时间
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'UserInfo' AND column_name = 'register_time')
    BEGIN
        UPDATE UserInfo
        SET last_password_changed = register_time
        WHERE last_password_changed IS NULL;
    END
    ELSE
    BEGIN
        UPDATE UserInfo
        SET last_password_changed = GETDATE()
        WHERE last_password_changed IS NULL;
    END
END
ELSE
BEGIN
    PRINT '错误：last_password_changed字段未成功创建';
END
GO

-- 第四批次：查看表结构确认字段添加成功
SELECT column_name, data_type, character_maximum_length
FROM information_schema.columns
WHERE table_name = 'UserInfo';