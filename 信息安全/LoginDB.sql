-- 使用UserDB数据库
USE UserDB;
GO

-- 创建Login表，字段与Form6.Designer.cs保持一致
CREATE TABLE Login (
    ID NVARCHAR(50) NOT NULL,          -- 用户ID
    user_type NVARCHAR(20) NOT NULL,   -- 用户类型
    password NVARCHAR(255) NULL,       -- 密码哈希（可为空，因为有些事件可能不需要密码）
    event NVARCHAR(50) NOT NULL,       -- 事件类型：登录、注册、忘记密码、修改密码、重置密码
    result NVARCHAR(20) NOT NULL,      -- 结果：成功或失败
    log_time DATETIME DEFAULT GETDATE() -- 日志时间，自动记录
);
GO

-- 创建索引以提高查询性能
CREATE INDEX IX_Login_time ON Login(log_time);
CREATE INDEX IX_Login_id ON Login(ID);
GO

-- 插入示例数据（可选）
INSERT INTO Login (ID, user_type, password, event, result)
VALUES ('admin001', '审计管理员', 'hash_value', '登录', '成功'),
       ('user001', '普通用户', 'hash_value', '登录', '失败'),
       ('user002', '普通用户', 'hash_value', '注册', '成功');
GO