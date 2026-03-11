-- 修改触发器，避免覆盖已有的密码哈希值
ALTER TRIGGER trg_UserInfo_SetPassword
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
    
    -- 只有当password_hash为空或者没有提供时，才更新N、R、password_hash认证值
    DECLARE @username VARCHAR(100);
    DECLARE @password VARCHAR(100);
    DECLARE @password_hash VARCHAR(128);
    
    SELECT @username = username, @password = ISNULL(password, ''), @password_hash = password_hash
    FROM inserted;
    
    -- 只有当password_hash为空或者没有提供时，才调用存储过程更新认证值
    IF ISNULL(@password_hash, '') = ''
    BEGIN
        EXEC sp_UpdateUserAuthValues @username, @password;
    END
END
GO

-- 修复存储过程，确保它不会在已经有哈希值的情况下重新计算
ALTER PROCEDURE sp_UpdateUserAuthValues
    @username VARCHAR(100),
    @new_password VARCHAR(100) = NULL,
    @n_value INT = NULL,
    @r_value VARCHAR(64) = NULL,
    @hash_value VARCHAR(128) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    -- 如果已经有哈希值，则直接返回，不做任何更改
    IF @hash_value IS NOT NULL
    BEGIN
        RETURN;
    END
    
    -- 否则继续执行原来的逻辑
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
END
GO
