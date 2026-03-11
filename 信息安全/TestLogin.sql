-- 测试添加用户功能
INSERT INTO UserInfo (username, password, password_hash, email, user_type, audit_status, register_time, N, R, lock_time, first_fail_time, attempt_count)
VALUES ('testuser1', '', 'test_hash', 'test@example.com', '普通用户', '已审核', '2025-10-16 22:00:00', '32', 'test_r', NULL, NULL, 0);

-- 测试用户类型验证
INSERT INTO UserInfo (username, password, password_hash, email, user_type, audit_status, register_time, N, R, lock_time, first_fail_time, attempt_count)
VALUES ('testuser2', '', 'test_hash', 'test2@example.com', '安全管理员', '已审核', '2025-10-16 22:00:00', '32', 'test_r', NULL, NULL, 0);

-- 测试未审核用户
INSERT INTO UserInfo (username, password, password_hash, email, user_type, audit_status, register_time, N, R, lock_time, first_fail_time, attempt_count)
VALUES ('testuser3', '', 'test_hash', 'test3@example.com', '普通用户', '待审核', '2025-10-16 22:00:00', '32', 'test_r', NULL, NULL, 0);

-- 查看用户信息
SELECT username, user_type, audit_status FROM UserInfo;

-- 清理测试数据
-- DELETE FROM UserInfo WHERE username IN ('testuser1', 'testuser2', 'testuser3');