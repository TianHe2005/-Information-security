using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.Odbc;

namespace 信息安全
{

    public partial class Form1 : Form
    {
        // 通信助手类实例
        private CommunicationHelper communicationHelper;
        // 服务器连接信息
        private const string ServerIP = "127.0.0.1"; // 服务器IP地址
        private const int ServerPort = 8889; // 服务器端口
        // 添加数据库实时更新功能所需的成员变量
        private System.Threading.Timer refreshTimer;
        private const int RefreshInterval = 30000; // 30秒刷新一次
        
        // 数据库连接字符串，用于记录审计日志
        private string logConnStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection logConn = null;
        
        // 挑战响应中的N值跟踪变量
        private int currentN = 32; // N从32开始递减
        private string currentR = ""; // 当前R值

        public Form1()
        {
            InitializeComponent();
            // 初始化通信助手
            communicationHelper = new CommunicationHelper(UpdateStatus);
            // 初始化定时器用于定期刷新数据
            refreshTimer = new System.Threading.Timer(RefreshDataCallback, null, RefreshInterval, RefreshInterval);
            // 设置默认用户类型为普通用户
            comboBox1.SelectedIndex = 0;
            
            // 设置窗体样式
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            
           
        }

        private void Form1_Load(object sender, EventArgs e) 
        {
            // 尝试连接服务器
            try
            {
                bool connected = communicationHelper.ConnectToServer();
                if (connected)
                {
                    Console.WriteLine("服务器连接成功");
                }
                else
                {
                    throw new Exception("无法建立连接");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("服务器连接失败: " + ex.Message);
                MessageBox.Show("无法连接到服务器，请确保服务器已启动！\n错误: " + ex.Message);
            }
        }

        // 连接到服务器
        private void ConnectToServer()
        {
            try
            {
                // 关闭现有连接
                communicationHelper.CloseConnection();

                bool connected = communicationHelper.ConnectToServer();
                if (!connected)
                {
                    throw new Exception("无法连接到服务器");
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"连接服务器失败: {ex.Message}");
                communicationHelper.CloseConnection();
                throw;
            }
        }


        // 关闭现有连接的辅助方法
        private void CloseConnection()
        {
            try
            {
                communicationHelper.CloseConnection();
            }
            catch (Exception ex)
            {
                UpdateStatus($"关闭连接时出错: {ex.Message}");
                Console.WriteLine($"关闭连接时出错: {ex.Message}");
            }
        }

        // 更新状态显示
        private void UpdateStatus(string message)
        {
            string timestampedMessage = $"[{DateTime.Now:HH:mm:ss}] {message}";
            Console.WriteLine(timestampedMessage);
            
            
        }



        // 登录按钮鼠标离开效果
        private void button1_MouseLeave(object sender, EventArgs e)
        {
            button1.BackColor = Color.FromArgb(0, 120, 215); // 恢复原始颜色
            button1.ForeColor = Color.White;
        }

        // 单选按钮点击事件
        private void radioButton_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton radioButton = sender as RadioButton;
            if (radioButton != null && radioButton.Checked)
            {
                UpdateStatus($"已选择: {radioButton.Text}");
                
                // QQ邮箱输入框始终显示，不根据选项隐藏
                
                // 处理忘记密码
                if (radioButton.Text == "忘记密码")
                {
                    string userId = textBox1.Text.Trim();
                    
                    // 检查是否输入了用户ID
                    if (string.IsNullOrEmpty(userId))
                    {
                        MessageBox.Show("请先输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        radioButton1.Checked = true;
                        return;
                    }
                    
                    // 检查用户是否未审核
                    if (IsUserUnapproved(userId))
                    {
                        MessageBox.Show("未审核，拒绝请求", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        radioButton1.Checked = true;
                        return;
                    }
                    
                    try
                    {
                        // 跳转到忘记密码页面
                        forget forgetForm = new forget();
                        forgetForm.Show();
                        this.Hide();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"打开忘记密码页面失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                
                // 处理修改密码
                if (radioButton.Text == "修改密码")
                {
                    string userId = textBox1.Text.Trim();
                    
                    // 检查是否输入了用户ID
                    if (string.IsNullOrEmpty(userId))
                    {
                        MessageBox.Show("请先输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        radioButton1.Checked = true;
                        return;
                    }
                    
                    // 检查用户是否未审核
                    if (IsUserUnapproved(userId))
                    {
                        MessageBox.Show("未审核，拒绝请求", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        radioButton1.Checked = true;
                        return;
                    }
                    
                    try
                    {
                        // 跳转到修改密码页面
                        Form5 xiugaiForm = new Form5();
                        xiugaiForm.Show();
                        this.Hide();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"打开修改密码页面失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                
                // 处理重置密码
                if (radioButton.Text == "重置密码")
                {
                    string userId = textBox1.Text.Trim();
                    
                    // 检查是否输入了用户ID
                    if (string.IsNullOrEmpty(userId))
                    {
                        MessageBox.Show("请先输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        radioButton1.Checked = true;
                        return;
                    }
                    
                    // 检查用户是否未审核
                    if (IsUserUnapproved(userId))
                    {
                        MessageBox.Show("未审核，拒绝请求", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        radioButton1.Checked = true;
                        return;
                    }
                    

                    try
                    {


                            // 弹出提示
                            MessageBox.Show("已向管理员申请重置密码，等待通过", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            
                            // 更新数据库中的重置密码字段为"是"
                            UpdateResetPasswordField(userId, "是");

                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"申请重置密码时出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // 定时器回调方法，需要通过Invoke确保在UI线程执行
        private void RefreshDataCallback(object state)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => RefreshData()));
            }
            else
            {
                RefreshData();
            }
        }

        // 数据刷新方法 - 修改为通过网络获取数据
        private void RefreshData()
        {
            try
            {
                // 检查服务器连接状态
                if (!communicationHelper.IsConnected)
                {
                    UpdateStatus("数据刷新时发现连接断开，尝试重新连接...");
                    try
                    {
                        bool connected = communicationHelper.ConnectToServer();
                        if (connected)
                        {
                            UpdateStatus("数据刷新时重新连接成功");
                        }
                        else
                        {
                            UpdateStatus("数据刷新时重新连接失败");
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        UpdateStatus($"数据刷新时重新连接失败: {ex.Message}");
                        return;
                    }
                }
                
                // 这里可以添加通过网络获取最新数据的逻辑
                // 例如请求用户类型列表等
                UpdateStatus("定期数据刷新完成");
            }
            catch (Exception ex)
            {
                UpdateStatus("数据刷新失败: " + ex.Message);
            }
        }
        
        // 向服务器发送消息并获取响应
        
        // 记录审计日志到数据库
        private void LogAuditEvent(string userId, string userType, string passwordHash, string eventType, string result)
        {
            try
            {
                // 初始化数据库连接
                if (logConn == null || logConn.State != ConnectionState.Open)
                {
                    logConn = new OdbcConnection(logConnStr);
                    logConn.Open();
                }
                
                // 准备SQL插入语句
                string sql = "INSERT INTO Login (ID, user_type, password, event, result, log_time) VALUES (?, ?, ?, ?, ?, GETDATE())";
                
                // 创建命令对象
                using (OdbcCommand cmd = new OdbcCommand(sql, logConn))
                {
                    // 添加参数
                    cmd.Parameters.AddWithValue("@ID", userId);
                    cmd.Parameters.AddWithValue("@user_type", userType);
                    cmd.Parameters.AddWithValue("@password", passwordHash == null ? DBNull.Value : (object)passwordHash);
                    cmd.Parameters.AddWithValue("@event", eventType);
                    cmd.Parameters.AddWithValue("@result", result);
                    
                    // 执行插入
                    cmd.ExecuteNonQuery();
                    Console.WriteLine($"审计日志记录成功: {eventType} - {result}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"记录审计日志失败: {ex.Message}");
                // 审计日志记录失败不应影响主功能
            }
        }
        
        // 关闭日志数据库连接
        private void CloseLogConnection()
        {
            try
            {
                if (logConn != null)
                {
                    logConn.Close();
                    logConn.Dispose();
                    logConn = null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"关闭日志数据库连接失败: {ex.Message}");
            }
        }
        
        // 更新重置密码字段
        private void UpdateResetPasswordField(string userId, string resetValue)
        {
            try
            {
                // 初始化数据库连接
                if (logConn == null || logConn.State != ConnectionState.Open)
                {
                    logConn = new OdbcConnection(logConnStr);
                    logConn.Open();
                }
                
                // 准备SQL更新语句
                string sql = "UPDATE UserInfo SET reset_password_token = ? WHERE username = ?";
                
                // 创建命令对象
                using (OdbcCommand cmd = new OdbcCommand(sql, logConn))
                {
                    // 添加参数
                    cmd.Parameters.AddWithValue("@reset_password_token", resetValue);
                    cmd.Parameters.AddWithValue("@username", userId);
                    
                    // 执行更新
                    int rowsAffected = cmd.ExecuteNonQuery();
                    Console.WriteLine($"重置密码字段更新成功，影响行数: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"更新重置密码字段失败: {ex.Message}");
                throw ex;
            }
        }
        

        



        // 计算挑战响应 - 对密码联结随机数进行N+1次哈希，实现N递减和重置逻辑
        private string CalculateChallengeResponse(string password, string randomR, string challengeN)
        {
            try
            {
                // 密码联结随机数
                string input = password + randomR;
                
                // 第一次哈希
                string hashResult = HashPassword(input);
                
                // 使用服务器发送的N值进行哈希计算（N次），总共执行N次哈希
                int nValue = int.Parse(challengeN);
                for (int i = 0; i < nValue-1; i++)
                {
                    hashResult = HashPassword(hashResult);
                }
                
                // 更新当前N值为服务器发送的N值减1，保持与服务器同步
                currentN = nValue - 1;
                
                // 检查是否需要重置N值（当N减到2时重置为32）
                if (currentN <= 2)
                {
                    currentN = 32;
                    UpdateStatus($"N值已重置为32，需要服务器发送新的R值");
                }
                
                UpdateStatus($"挑战响应计算完成 - N:{nValue}, 哈希次数:{nValue + 1}, 下一个N值:{currentN}");
                return hashResult;
            }
            catch (Exception ex)
            {
                UpdateStatus($"计算挑战响应时出错: {ex.Message}");
                return "";
            }
        }

        // 获取标准北京时间
        private DateTime GetBeijingTime()
        {
            try
            {
                // 使用HttpClient调用公共API获取准确的北京时间
                using (HttpClient client = new HttpClient())
                {
                    // 设置较短的超时时间，避免影响登录体验
                    client.Timeout = TimeSpan.FromSeconds(3);
                    
                    // 使用京东云API获取北京时间（稳定可靠）
                    HttpResponseMessage response = client.GetAsync("http://quan.suning.com/getSysTime.do").Result;
                    response.EnsureSuccessStatusCode();
                    string responseBody = response.Content.ReadAsStringAsync().Result;
                    
                    // 解析JSON响应，格式示例: {"sysTime2":"2023-01-01 12:00:00","sysTime1":"20230101120000"}
                    // 使用简单的字符串处理获取时间
                    int startIndex = responseBody.IndexOf("sysTime2\":\"") + 10;
                    int endIndex = responseBody.IndexOf("\"", startIndex);
                    if (startIndex > 9 && endIndex > startIndex)
                    {
                        string beijingTimeStr = responseBody.Substring(startIndex, endIndex - startIndex);
                        if (DateTime.TryParseExact(beijingTimeStr, "yyyy-MM-dd HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out DateTime beijingTime))
                        {
                            UpdateStatus($"成功从API获取北京时间: {beijingTime}");
                            return beijingTime;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // API调用失败时记录日志并回退到UTC+8方式
                UpdateStatus($"获取北京时间API失败: {ex.Message}，回退到UTC+8计算");
            }
            
            // 降级方案：使用UTC时间+8小时作为备选
            DateTime fallbackTime = DateTime.UtcNow.AddHours(8);
            UpdateStatus($"使用UTC+8计算北京时间: {fallbackTime}");
            return fallbackTime;
        }

        /// <summary>
        /// 检查账户是否被锁定 - 强制锁定机制，防止数据库字段被篡改
        /// </summary>
        /// <param name="userId">用户名</param>
        /// <returns>true表示账户被锁定，false表示未锁定</returns>
        private bool CheckAccountLockStatus(string userId)
        {
            try
            {
                // 获取当前北京时间
                DateTime currentBeijingTime = GetBeijingTime();
                
                // 使用ODBC连接数据库检查锁定状态
                string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    // 查询锁定时间、首次失败时间和失败次数
                    string query = "SELECT lock_time, first_fail_time, attempt_count FROM UserInfo WHERE username = ?";
                    using (OdbcCommand selectCmd = new OdbcCommand(query, conn))
                    {
                        selectCmd.Parameters.AddWithValue("@username", userId);
                        using (OdbcDataReader reader = selectCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // 获取尝试次数
                                int attemptCount = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                                bool hasFirstFailTime = !reader.IsDBNull(1);
                                string firstFailTimeStr = hasFirstFailTime ? reader.GetString(1) : string.Empty;
                                
                                UpdateStatus($"[{currentBeijingTime}] 检查锁定状态: 尝试次数={attemptCount}, 有首次失败时间={hasFirstFailTime}");
                                
                                // 强制锁定检查：即使锁定时间被修改或删除，只要有失败次数>=3且存在首次失败时间，就视为锁定
                                if (attemptCount >= 3 && hasFirstFailTime)
                                {
                                    // 检测到锁定时间可能被篡改的情况
                                    if (reader.IsDBNull(0))
                                    {
                                        // 锁定时间被删除
                                        UpdateStatus($"[{currentBeijingTime}] 检测到锁定时间缺失但失败次数>=3，锁定时间可能被删除: {userId}");
                                        LogAuditEvent(userId, "未知", string.Empty, "锁定时间篡改检测", "锁定时间可能被删除");
                                        
                                        // 恢复锁定状态
                                        string restoreQuery = "UPDATE UserInfo SET lock_time = ? WHERE username = ?";
                                        using (OdbcCommand restoreCmd = new OdbcCommand(restoreQuery, conn))
                                        {
                                            restoreCmd.Parameters.AddWithValue("@lock_time", currentBeijingTime.ToString("yyyy-MM-dd HH:mm:ss"));
                                            restoreCmd.Parameters.AddWithValue("@username", userId);
                                            restoreCmd.ExecuteNonQuery();
                                        }
                                        
                                        MessageBox.Show("检测到可疑操作，账户锁定状态已恢复，请联系管理员！", "安全警告", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        return true;
                                    }
                                    
                                    // 有锁定时间记录
                                    string lockTimeStr = reader.GetString(0);
                                    DateTime lockTime;
                                    
                                    // 尝试解析锁定时间
                                    if (DateTime.TryParseExact(lockTimeStr, "yyyy-MM-dd HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out lockTime))
                                    {
                                        // 计算锁定结束时间（锁定时间 + 3分钟）
                                        DateTime lockEndTime = lockTime.AddMinutes(3);
                                         
                                        UpdateStatus($"[{currentBeijingTime}] 检查锁定状态: 锁定时间={lockTime}, 锁定结束时间={lockEndTime}");
                                         
                                        // 检查锁定时间是否异常（可能被篡改）
                                        if (lockTime > currentBeijingTime)
                                        {
                                            // 锁定时间设置为未来，可能被篡改
                                            UpdateStatus($"[{currentBeijingTime}] 检测到锁定时间被设置为未来时间，可能被篡改: {userId}");
                                            LogAuditEvent(userId, "未知", string.Empty, "锁定时间篡改检测", "锁定时间被设置为未来");
                                            MessageBox.Show("检测到可疑操作，账户锁定状态保持中，请联系管理员！", "安全警告", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                            return true;
                                        }
                                        
                                        // 即使锁定时间显示已过，但高失败次数表明这可能是被篡改的锁定时间
                                        if (currentBeijingTime >= lockEndTime)
                                        {
                                            UpdateStatus($"[{currentBeijingTime}] 检测到锁定时间已过但失败次数>=3，锁定时间可能被篡改: {userId}");
                                            LogAuditEvent(userId, "未知", string.Empty, "锁定时间篡改检测", "锁定时间可能被篡改");
                                            // 仍然保持锁定状态
                                            MessageBox.Show("检测到可疑操作，账户锁定状态保持中，请联系管理员！", "安全警告", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                            return true;
                                        }
                                        
                                        // 正常锁定中
                                        TimeSpan remainingTime = lockEndTime - currentBeijingTime;
                                        string message = $"账户已被锁定，请在{(int)remainingTime.TotalMinutes}分{remainingTime.Seconds}秒后重试！";
                                        UpdateStatus($"[{currentBeijingTime}] 账户仍在锁定中，剩余{remainingTime.TotalSeconds}秒");
                                        MessageBox.Show(message, "账户锁定", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                        LogAuditEvent(userId, "未知", string.Empty, "登录", "锁定中");
                                        return true;
                                    }
                                    else
                                    {
                                        // 锁定时间格式异常，视为锁定时间被篡改
                                        UpdateStatus($"[{currentBeijingTime}] 检测到锁定时间格式异常，可能被篡改: {userId}");
                                        LogAuditEvent(userId, "未知", string.Empty, "锁定记录异常", "锁定时间格式错误");
                                        MessageBox.Show("检测到账户锁定记录异常，请联系管理员！", "安全警告", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        return true;
                                    }
                                }
                                // 有锁定时间但失败次数<3，可能被篡改
                                else if (!reader.IsDBNull(0))
                                {
                                    UpdateStatus($"[{currentBeijingTime}] 检测到锁定时间存在但失败次数<3，可能被篡改: {userId}");
                                    LogAuditEvent(userId, "未知", string.Empty, "锁定记录异常", "锁定时间与失败次数不匹配");
                                    // 重置异常的锁定状态
                                    ResetLockStatus(userId, conn);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"[{GetBeijingTime()}] 检查账户锁定状态时出错: {ex.Message}");
                // 安全策略：出现异常时默认认为账户可能被锁定
                return true;
            }
            return false;
        }

        /// <summary>
        /// 检查用户ID合规性
        /// </summary>
        /// <param name="userId">待检查的用户ID</param>
        /// <param name="errorMessage">错误消息（如果不合规）</param>
        /// <returns>用户ID是否满足合规性要求</returns>
        private bool CheckUserIdCompliance(string userId, out string errorMessage)
        {
            errorMessage = "";
            
            // 检查长度
            if (userId.Length < 6)
            {
                errorMessage = "用户ID长度至少需要6位！";
                return false;
            }
            
            if (userId.Length > 20)
            {
                errorMessage = "用户ID长度不能超过20位！";
                return false;
            }
            
            // 检查是否只包含字母、数字和下划线
            if (!System.Text.RegularExpressions.Regex.IsMatch(userId, "^[a-zA-Z0-9_]+$"))
            {
                errorMessage = "用户ID只能包含字母、数字和下划线！";
                return false;
            }
            
           
            
            return true;
        }

        /// <summary>
        /// 检查密码复杂度
        /// </summary>
        /// <param name="password">待检查的密码</param>
        /// <param name="errorMessage">错误消息（如果复杂度不够）</param>
        /// <returns>密码是否满足复杂度要求</returns>
        private bool CheckPasswordComplexity(string password, out string errorMessage)
        {
            errorMessage = "";
            
            // 检查长度
            if (password.Length < 8)
            {
                errorMessage = "密码长度至少需要8位！";
                return false;
            }
            
            // 检查是否包含大写字母
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[A-Z]"))
            {
                errorMessage = "密码必须包含至少一个大写字母！";
                return false;
            }
            
            // 检查是否包含小写字母
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[a-z]"))
            {
                errorMessage = "密码必须包含至少一个小写字母！";
                return false;
            }
            
            // 检查是否包含数字
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[0-9]"))
            {
                errorMessage = "密码必须包含至少一个数字！";
                return false;
            }
            
            // 检查是否包含特殊字符
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[!@#$%^&*(),.?\":{}|<>]", System.Text.RegularExpressions.RegexOptions.None))
            {
                errorMessage = "密码必须包含至少一个特殊字符！";
                return false;
            }
            
            return true;
        }
        
        /// <summary>
        /// 对密码进行哈希处理
        /// </summary>
        /// <param name="password">原始密码</param>
        /// <returns>哈希后的密码字符串</returns>
        private string HashPassword(string password)
        {
            using (System.Security.Cryptography.SHA256 sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < hashedBytes.Length; i++)
                {
                    builder.Append(hashedBytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        // 用于重置密码的用户认证方法
        private bool AuthenticateUserForReset(string userId, string password)
        {
            try
            {
                string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM UserInfo WHERE username = ? AND (password_hash = ? OR password = ?)";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        // 计算密码哈希
                        string hashedPassword = HashPassword(password);
                        
                        cmd.Parameters.AddWithValue("?", userId);
                        cmd.Parameters.AddWithValue("?", hashedPassword);
                        cmd.Parameters.AddWithValue("?", password); // 兼容旧密码方式
                        
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"用户认证时出错: {ex.Message}");
                return false;
            }
        }
        
        // 更新重置密码状态
        private bool UpdateResetPasswordStatus(string userId, string status)
        {
            try
            {
                //string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
                using (OdbcConnection conn = new OdbcConnection(logConnStr))
                {
                    conn.Open();
                    string query = "UPDATE UserInfo SET reset_password_token = ? WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", status);
                        cmd.Parameters.AddWithValue("?", userId);
                        
                        int rowsAffected = cmd.ExecuteNonQuery();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"更新重置密码状态时出错: {ex.Message}");
                return false;
            }
        }
        
        // 重置锁定状态
        private void ResetLockStatus(string userId, OdbcConnection conn)
        {
            try
            {
                string updateQuery = "UPDATE UserInfo SET attempt_count = 0, first_fail_time = NULL, lock_time = NULL WHERE username = ?";
                using (OdbcCommand cmd = new OdbcCommand(updateQuery, conn))
                {
                    cmd.Parameters.AddWithValue("?", userId);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"重置锁定状态时出错: {ex.Message}");
            }
        }
        
        // 移除IsZombieAccount方法

        // 检查用户是否未审核
        private bool IsUserUnapproved(string userId)
        {
            try
            {
                string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    UpdateStatus($"[数据库连接成功] 开始检查用户{userId}的审核状态");
                    
                    // 首先检查用户是否存在
                    string checkUserQuery = "SELECT COUNT(*) FROM UserInfo WHERE username = ?";
                    using (OdbcCommand checkUserCmd = new OdbcCommand(checkUserQuery, conn))
                    {
                        checkUserCmd.Parameters.AddWithValue("?", userId);
                        int userCount = Convert.ToInt32(checkUserCmd.ExecuteScalar());
                        UpdateStatus($"用户{userId}存在性检查结果: {userCount}条记录");
                        
                        if (userCount == 0)
                        {
                            UpdateStatus($"用户{userId}不存在于数据库中");
                            return false; // 用户不存在，自然不是未审核状态
                        }
                    }
                    
                    // 查询用户的审核状态
                    string query = "SELECT audit_status FROM UserInfo WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", userId);
                        object result = cmd.ExecuteScalar();
                        
                        if (result != null && result != DBNull.Value)
                        {
                            string auditStatus = result.ToString().Trim(); // 去除前后空格
                            UpdateStatus($"用户{userId}的审核状态为: '{auditStatus}'");
                            // 检查审核状态是否为"已审核"
                            if (auditStatus.Equals("已审核", StringComparison.OrdinalIgnoreCase))
                            {
                                return false; // 已审核，返回false表示不是未审核状态
                            }
                            else
                            {
                                return true; // 未审核，返回true表示是未审核状态
                            }
                        }
                        else
                        {
                            UpdateStatus($"用户{userId}的审核状态为NULL或DBNull");
                            return true; // 审核状态为NULL或DBNull视为未审核
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"检查用户审核状态时出错: {ex.Message} - 异常类型: {ex.GetType().Name}");
                UpdateStatus($"异常堆栈: {ex.StackTrace}");
                return false; // 异常情况下默认允许登录，避免因数据库问题导致所有用户无法登录
            }
        }

        // 更新登录失败信息
        private void UpdateLoginFailure(string username)
        {
            try
            {
                string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    
                    // 获取当前北京时间
                    DateTime currentBeijingTime = GetBeijingTime();
                    
                    // 先检查并重置过期的锁定状态
                    string checkLockQuery = "SELECT lock_time FROM UserInfo WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(checkLockQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        object lockTimeObj = cmd.ExecuteScalar();
                        
                        if (lockTimeObj != null && lockTimeObj != DBNull.Value)
                            {
                                // 强制策略：只要存在锁定时间记录，就不在这里重置
                                // 锁定状态完全由CheckAccountLockStatus方法管理
                                UpdateStatus($"[{currentBeijingTime}] 检测到锁定记录，保持锁定状态: {username}");
                            }
                    }
                    
                    // 获取当前失败次数和第一次失败时间
                    string query = "SELECT attempt_count, first_fail_time FROM UserInfo WHERE username = ?";
                    int attemptCount = 0;
                    DateTime? firstFailTime = null;
                    string firstFailTimeStr = null;
                    
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        using (OdbcDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                if (reader["attempt_count"] != DBNull.Value)
                                {
                                    attemptCount = Convert.ToInt32(reader["attempt_count"]);
                                }
                                if (reader["first_fail_time"] != DBNull.Value)
                                {
                                    firstFailTimeStr = reader["first_fail_time"].ToString();
                                    // 使用精确的时间格式解析
                                    if (DateTime.TryParseExact(firstFailTimeStr, "yyyy-MM-dd HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out DateTime parsedTime))
                                    {
                                        firstFailTime = parsedTime;
                                    }
                                    else
                                    {
                                        // 如果解析失败，记录错误并重置为当前时间
                                        UpdateStatus($"[{currentBeijingTime}] 解析首次失败时间失败，重置为当前时间: {firstFailTimeStr}");
                                        firstFailTime = currentBeijingTime;
                                    }
                                }
                            }
                        }
                    }
                    // 检查是否需要重置失败计数（超过3分钟）
                    if (firstFailTime.HasValue && (currentBeijingTime - firstFailTime.Value).TotalMinutes > 3)
                    {
                        // 重置为第一次失败
                        attemptCount = 1;
                        firstFailTime = currentBeijingTime;
                        UpdateStatus($"[{currentBeijingTime}] 重置失败计数，超过3分钟");
                    }
                    else if (!firstFailTime.HasValue)
                    {
                        // 第一次失败
                        attemptCount = 1;
                        firstFailTime = currentBeijingTime;
                    }
                    else
                    {
                        // 增加失败计数
                        attemptCount++;
                    }
                    
                    // 使用明确的北京时间字符串格式
                    string beijingTimeStr = currentBeijingTime.ToString("yyyy-MM-dd HH:mm:ss");
                    // 确保firstFailTime有值（在上面的逻辑中已经保证）
                    if (!firstFailTime.HasValue)
                    {
                        firstFailTime = currentBeijingTime;
                    }
                    // 赋值firstFailTimeStr以确保使用最新的时间
                    firstFailTimeStr = firstFailTime.Value.ToString("yyyy-MM-dd HH:mm:ss");
                    
                    if (attemptCount >= 3)
                    {
                        // 锁定账户3分钟 - 确保使用当前北京时间作为锁定时间，不使用任何偏移
                        string updateQuery = "UPDATE UserInfo SET attempt_count = ?, first_fail_time = ?, lock_time = ? WHERE username = ?";
                        using (OdbcCommand lockCmd = new OdbcCommand(updateQuery, conn))
                        {
                            lockCmd.Parameters.AddWithValue("@attempt_count", attemptCount);
                            lockCmd.Parameters.AddWithValue("@first_fail_time", firstFailTimeStr);
                            lockCmd.Parameters.AddWithValue("@lock_time", beijingTimeStr);
                            lockCmd.Parameters.AddWithValue("@username", username);
                            lockCmd.ExecuteNonQuery();
                              
                            UpdateStatus($"[{currentBeijingTime}] 锁定账户{username}，锁定时间：{beijingTimeStr}，强制锁定状态已设置");
                            
                            // 额外的安全措施：记录锁定事件到审计日志
                            LogAuditEvent(username, "未知", string.Empty, "账户锁定", "锁定成功");
                        }
                        MessageBox.Show("连续登录失败3次，账户已被锁定3分钟！", "账户锁定", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    else
                    {
                        // 更新失败计数和时间
                        string updateQuery = "UPDATE UserInfo SET attempt_count = ?, first_fail_time = ? WHERE username = ?";
                        using (OdbcCommand updateCmd = new OdbcCommand(updateQuery, conn))
                        {
                            updateCmd.Parameters.AddWithValue("@attempt_count", attemptCount);
                            updateCmd.Parameters.AddWithValue("@first_fail_time", firstFailTimeStr);
                            updateCmd.Parameters.AddWithValue("@username", username);
                            updateCmd.ExecuteNonQuery();
                             
                            UpdateStatus($"[{currentBeijingTime}] 更新失败计数: 用户{username}，第{attemptCount}次失败，首次失败时间：{firstFailTimeStr}");
                        }
                        MessageBox.Show($"登录失败！还有{3 - attemptCount}次尝试机会。", "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"更新登录失败信息时出错: {ex.Message}");
                // 出错时仍然显示标准的登录失败消息
                MessageBox.Show("登录失败，请检查用户名和密码！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                string userId = textBox1.Text.Trim();
                string password = textBox2.Text.Trim();

                // 验证输入
            if (string.IsNullOrEmpty(userId))
            {
                MessageBox.Show("请输入用户ID！");
                return;
            }
            
            // 检查用户ID合规性（适用于所有操作）
            string idComplianceError;
            if (!CheckUserIdCompliance(userId, out idComplianceError))
            {
                MessageBox.Show(idComplianceError, "用户ID不合规", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 注意：密码长度检查已在复杂度检查方法中处理
                
                // 检查账户是否被锁定（无论是登录、注册还是其他操作）
                if (CheckAccountLockStatus(userId))
                {
                    return; // 账户被锁定，拒绝所有操作
                }
                
                // 检查用户是否已通过审核
                if (IsUserUnapproved(userId))
                {
                    MessageBox.Show("用户未通过审核，无法登录！", "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    // 记录未审核用户登录尝试日志
                    string selectedUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                    LogAuditEvent(userId, selectedUserType, password, "登录", "失败 - 用户未通过审核");
                    return;
                }

                // 根据单选按钮决定是登录还是注册
                if (radioButton1.Checked) // 登录
                {
                    // 构建登录消息 - 确保与服务器端期望格式一致
                    string userType = comboBox1.Visible && comboBox1.SelectedItem != null ? comboBox1.SelectedItem.ToString() : "";
                    
                    // 获取QQ邮箱（登录时不强制，有则发送）
                    string qqEmail = textBox3.Text.Trim();
                    
                    // 构建登录消息：先请求挑战值（与服务器端格式一致）
                    string loginMessage = $"操作:请求登录挑战;ID:{userId};用户类型:{userType}";
                    if (!string.IsNullOrEmpty(qqEmail))
                    {
                        loginMessage += $";邮箱:{qqEmail}";
                    }
                    
                    UpdateStatus("请求登录挑战值...");
                    string response = communicationHelper.SendMessageToServer(loginMessage);
                    
                    // 处理挑战-响应认证流程
                    if (response.StartsWith("登录挑战:"))
                    {
                        // 解析服务器返回的N、R值
                        string[] challengeParts = response.Split(';');
                        if (challengeParts.Length >= 2)
                        {
                            string nValue = challengeParts[0].Replace("登录挑战:", "").Trim();
                            string rValue = challengeParts[1].Replace("R:", "").Trim();
                            
                            UpdateStatus($"收到登录挑战 - N:{nValue}, R:{rValue}");
                            currentR = rValue;
                            
                            // 计算H值：对密码联结随机数进行N次哈希
                            string calculatedH = CalculateChallengeResponse(password, rValue, nValue);
                            UpdateStatus($"计算H值: {calculatedH}");
                            // 发送认证响应（与服务器端格式一致）
                            string authResponseMessage = $"操作:认证响应;ID:{userId};H:{calculatedH};N:{nValue};密码:{password}";
                            response = communicationHelper.SendMessageToServer(authResponseMessage);
                            
                            UpdateStatus($"收到认证结果: {response}");
                        }
                    }
                    
                    // 处理服务器响应 - 增强的响应处理逻辑
                    if (string.IsNullOrEmpty(response))
                    {
                        UpdateStatus("未收到服务器响应");
                        MessageBox.Show("未收到服务器响应，请检查网络连接！", "通信错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else if (response.StartsWith("登录结果:成功"))
                    {
                        // 添加成功响应调试信息
                        Console.WriteLine($"=== 登录成功调试信息 ===");
                        Console.WriteLine($"成功响应: '{response}'");
                        Console.WriteLine("======================");
                        
                        // 提取响应部分
                        string[] parts = response.Split(';');
                        string dbUserType = "用户";
                        bool needsNewChallenge = false;
                        
                        // 解析响应部分
                        foreach (string part in parts)
                        {
                            if (part.Contains("需要新挑战:"))
                            {
                                needsNewChallenge = bool.Parse(part.Split(':')[1]);
                            }
                            else if (part.Contains("用户类型:"))
                            {
                                dbUserType = part.Split(':')[1].Trim();
                            }
                        }
                        
                        UpdateStatus($"登录成功 - 用户类型: {dbUserType}");
                        
                        // 处理新挑战请求
                        if (needsNewChallenge)
                        {
                            UpdateStatus("服务器通知需要新的挑战值，准备请求...");
                            string newChallengeResponse = communicationHelper.SendMessageToServer($"操作:请求新挑战;ID:{userId}");
                            
                            if (newChallengeResponse.StartsWith("认证挑战:"))
                            {
                                // 解析新的N、R值
                                string[] newChallengeParts = newChallengeResponse.Split(';');
                                if (newChallengeParts.Length >= 3)
                                {
                                    string newNValue = newChallengeParts[0].Replace("认证挑战:", "").Trim();
                                    string newRValue = newChallengeParts[1].Replace("R:", "").Trim();
                                    
                                    UpdateStatus($"收到新的认证挑战 - N:{newNValue}, R:{newRValue}");
                                    // 不需要保存新R值，因为登录成功后会重置N值
                                }
                            }
                        }
                        
                        // 登录成功后重置N值，为下次登录做准备
                        currentN = 32;
                        currentR = "";
                        UpdateStatus("N值已重置为32，准备下次登录挑战");
                        
                        // 清空密码框
                        textBox2.Clear();
                        
                        // 记录登录成功日志
                        LogAuditEvent(userId, dbUserType, password, "登录", "成功");
                        
                        // 登录成功后重置失败计数、锁定状态，并更新最后登录时间
                        try
                        {
                            string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
                            using (OdbcConnection conn = new OdbcConnection(connStr))
                            {
                                conn.Open();
                                ResetLockStatus(userId, conn);
                                
                                // 更新用户状态（仅保留实际存在的列）
                                DateTime currentBeijingTime = GetBeijingTime();
                                // 注意：UserInfo表中不存在last_login_time和is_zombie列，移除这些引用
                                UpdateStatus($"[{currentBeijingTime}] 用户{userId}登录成功");
                            }
                        }
                        catch (Exception ex)
                        {
                            UpdateStatus($"重置失败计数或更新登录时间时出错: {ex.Message}");
                            // 不影响登录流程
                        }
                        
                        // 根据用户选择的类型打开相应的窗体
                        try
                        {
                            string selectedUserType = comboBox1.SelectedItem?.ToString() ?? "普通用户";
                            
                            // 验证用户选择的类型与数据库中存储的类型是否一致
                            if (!string.Equals(selectedUserType, dbUserType, StringComparison.OrdinalIgnoreCase))
                            {
                                MessageBox.Show("用户类型错误", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                // 记录用户类型错误日志
                                LogAuditEvent(userId, selectedUserType, password, "登录", "失败 - 用户类型错误");
                                return;
                            }
                             
                            if (selectedUserType.Contains("安全管理员"))
                            {
                                // 安全管理员跳转到Form3
                                Form3 form3 = new Form3(userId);
                                form3.Show();
                            }
                            else if (selectedUserType.Contains("审计管理员"))
                            {
                                // 审计管理员跳转到Form6，并传递当前用户名
                                Form6 form6 = new Form6(userId);
                                form6.Show();
                            }
                            else if (selectedUserType.Contains("系统管理员"))
                            {
                                // 系统管理员跳转到xiton.cs窗口
                                xiton xitonForm = new xiton(userId);
                                xitonForm.Show();
                            }
                            else if (selectedUserType.Contains("管理员"))
                            {
                                // 其他管理员跳转到Form3
                                Form3 form3 = new Form3(userId);
                                form3.Show();
                            }
                            else
                            {
                                // 普通用户跳转到Form2
                                Form2 form2 = new Form2(userId);
                                form2.Show();
                            }
                            this.Hide();
                        }
                        catch (Exception ex)
                        {
                            UpdateStatus($"打开主窗体失败: {ex.Message}");
                            MessageBox.Show($"打开主窗体失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    else if (response.Contains("连接"))
                    {
                        UpdateStatus($"连接错误: {response}");
                        // 记录登录失败日志
                        string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                        LogAuditEvent(userId, eventUserType, password, "登录", "失败");
                        
                        // 网络错误不更新失败计数，直接显示错误消息
                        MessageBox.Show(response, "连接错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else if (response.Contains("用户类型错误"))
                    {
                        UpdateStatus($"用户类型错误: {response}");
                        MessageBox.Show("用户类型错误，请检查用户类型设置！", "用户类型错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        // 记录登录失败日志
                        string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                        LogAuditEvent(userId, eventUserType, password, "登录", "失败 - 用户类型错误");
                        
                        // 用户类型错误不更新失败计数，避免锁定账户
                        // UpdateLoginFailure(userId);
                    }
                    else if (response.Contains("类型不匹配") || response.Contains("用户类型不匹配"))
                    {
                        UpdateStatus($"用户类型不匹配: {response}");
                        MessageBox.Show("用户类型不匹配，请检查用户类型设置！", "用户类型错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        // 记录登录失败日志
                        string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                        LogAuditEvent(userId, eventUserType, password, "登录", "失败 - 用户类型不匹配");
                    }
                    else if (response.Contains("密码错误") || response.Contains("密码不匹配"))
                    {
                        UpdateStatus($"密码错误: {response}");
                        MessageBox.Show("密码错误，请重新输入！", "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        // 记录登录失败日志
                        string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                        LogAuditEvent(userId, eventUserType, password, "登录", "失败 - 密码错误");
                        
                        // 只有密码错误时才更新登录失败信息，可能锁定账户
                        UpdateLoginFailure(userId);
                    }
                   
                    else if (response.Contains("用户不存在") || response.Contains("用户名错误"))
                    {
                        UpdateStatus($"用户不存在: {response}");
                        MessageBox.Show("用户不存在，请检查用户名！", "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        // 记录登录失败日志
                        string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                        LogAuditEvent(userId, eventUserType, password, "登录", "失败 - 用户不存在");
                        
                        // 用户不存在也不更新失败计数，避免恶意枚举用户名导致锁定
                        // UpdateLoginFailure(userId);
                    }
                    else
                    {
                        // 添加调试信息，显示原始响应内容
                        Console.WriteLine($"=== 登录失败调试信息 ===");
                        Console.WriteLine($"原始响应: '{response}'");
                        Console.WriteLine($"响应长度: {response.Length}");
                        Console.WriteLine($"是否包含'错误': {response.Contains("错误")}");
                        Console.WriteLine($"是否包含'失败': {response.Contains("失败")}");
                        Console.WriteLine($"是否包含'类型': {response.Contains("类型")}");
                        Console.WriteLine($"是否包含'密码': {response.Contains("密码")}");
                        Console.WriteLine($"是否包含'用户': {response.Contains("用户")}");
                        Console.WriteLine($"是否包含'不存在': {response.Contains("不存在")}");
                        Console.WriteLine($"是否包含'不匹配': {response.Contains("不匹配")}");
                        Console.WriteLine("======================");
                        
                        UpdateStatus($"未知登录响应: {response}");
                        MessageBox.Show($"登录失败: {response}", "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        // 记录登录失败日志
                        string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                        LogAuditEvent(userId, eventUserType, password, "登录", "失败");
                        
                        // 其他未知错误不更新失败计数，避免误锁定账户
                        // UpdateLoginFailure(userId);
                    }
                }
                else if (radioButton2.Checked) // 注册
                {
                    // 检查基本参数完整性
                    if (string.IsNullOrEmpty(userId))
                    {
                        MessageBox.Show("注册时必须填写用户ID！", "参数不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    
                    if (string.IsNullOrEmpty(password))
                    {
                        MessageBox.Show("注册时必须填写密码！", "参数不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    
                    // 检查密码复杂度
                    string complexityError;
                    if (!CheckPasswordComplexity(password, out complexityError))
                    {
                        MessageBox.Show(complexityError, "密码复杂度不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    
                    // 检查QQ邮箱
                    string qqEmail = textBox3.Text.Trim();
                    if (string.IsNullOrEmpty(qqEmail) || !qqEmail.EndsWith("@qq.com"))
                    {
                        MessageBox.Show("请输入正确的QQ邮箱格式（以@qq.com结尾）！", "参数格式错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    
                    // 获取用户类型
                    string userType = comboBox1.SelectedItem?.ToString() ?? "普通用户";
                    if (string.IsNullOrEmpty(userType))
                    {
                        MessageBox.Show("注册时必须选择用户类型！", "参数不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    
                    // 检查用户名是否已存在
                    if (IsUserExists(userId))
                    {
                        MessageBox.Show("用户名已存在！", "注册失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        UpdateStatus("注册失败：用户名已存在");
                        return;
                    }
                    
                    // 从服务器请求注册挑战值
                    UpdateStatus("请求注册挑战值...");
                    string challengeResponse = communicationHelper.SendMessageToServer("操作:请求注册挑战");
                    
                    if (challengeResponse.StartsWith("注册挑战:"))
                    {
                        string[] challengeParts = challengeResponse.Split(';');
                        if (challengeParts.Length >= 2)
                        {
                            string nValueStr = challengeParts[0].Replace("注册挑战:", "").Trim();
                            string rValue = challengeParts[1].Replace("R:", "").Trim();
                            
                            if (int.TryParse(nValueStr, out int challengeN))
                            {
                                UpdateStatus($"收到注册挑战值 - N:{challengeN}, R:{rValue}");
                                
                                // 对密码与随机数R的联结进行N+1次连续哈希运算
                                string inputForHash = password + rValue;
                                string hashResult = HashPassword(inputForHash);
                                int n_value_1 = challengeN;
                                // 进行N次额外哈希（总共N次）
                                for (int i = 0; i < n_value_1; i++)
                                {
                                    hashResult = HashPassword(hashResult);
                                }
                                
                                // 构建注册消息
                                string registerMessage = $"操作:注册;ID:{userId};密码:{hashResult};用户类型:{userType};邮箱:{qqEmail};challengeN:{challengeN};rValue:{rValue}";
                                
                                UpdateStatus($"准备发送注册消息...");
                                // 发送到服务器并获取响应
                                string response = communicationHelper.SendMessageToServer(registerMessage);
                                UpdateStatus($"收到注册响应: {response}");
                                Console.WriteLine("服务器响应: " + response);
                    
                                // 处理服务器响应
                                if (response.Contains("注册请求已接收"))
                                {
                                    MessageBox.Show("注册成功，请等待管理员审核！");
                                    // 记录注册成功日志
                                    LogAuditEvent(userId, userType, password, "注册", "成功");
                                    // 注册成功后保留ID和密码，不清空输入框
                                }
                                else if (response.Contains("注册失败"))
                                {
                                    MessageBox.Show(response, "注册失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    // 记录注册失败日志
                                    LogAuditEvent(userId, userType, password, "注册", "失败");
                                }
                                else
                                {
                                    MessageBox.Show(response, "注册响应错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }
                        }
                    }
                    else
                    {
                        MessageBox.Show("无法获取注册挑战值，请检查网络连接！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        UpdateStatus("注册失败：无法获取挑战值");
                    }

                }
                // 移除radioButton5的方法
                // 其他功能在各自的CheckedChanged事件中处理
                // 不再在button1_Click中处理radioButton3和radioButton4的逻辑
                
            }
            catch (Exception ex)
            {
                UpdateStatus($"操作失败: {ex.Message}");
                MessageBox.Show($"操作失败: {ex.Message}");
                Console.WriteLine($"操作错误: {ex.Message}");
            }
        }

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {
            // 注册时显示用户类型下拉框
            comboBox1.Visible = radioButton2.Checked;
            label4.Visible = radioButton2.Checked;
            // 刷新用户类型数据
            if (radioButton2.Checked)
            {
                // 确保comboBox1有默认选项
                if (comboBox1.Items.Count == 0)
                {
                    // 添加默认的用户类型选项，包括新增的系统管理员
                    comboBox1.Items.AddRange(new string[] { "普通用户", "安全管理员", "审计管理员", "系统管理员" });
                }
                comboBox1.SelectedIndex = 0; // 默认选择普通用户
                UpdateStatus("注册模式已启用，用户类型选择框已显示");
            }
        }



        // 移除button2_Click事件处理程序（重新验证按钮）

        // 检查用户是否存在
        private bool IsUserExists(string userId)
        {
            try
            {
                string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM UserInfo WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", userId);
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"检查用户是否存在时出错: {ex.Message}");
                return false;
            }
        }

        // 移除SubmitZombieVerification方法

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            // 清理资源
            try
            {
                communicationHelper.CloseConnection();
            }
            catch (Exception ex)
            {
                Console.WriteLine("关闭连接时出错: " + ex.Message);
                // 忽略关闭时的错误
            }
            
            // 取消定时器
            if (refreshTimer != null)
            {
                try
                {
                    refreshTimer.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
                    refreshTimer.Dispose();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("处理定时器时出错: " + ex.Message);
                }
            }
            
            // 关闭数据库连接
            CloseLogConnection();
        }
        


        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            // 可以在这里添加实时验证逻辑
        }

        // 确保事件处理程序与Designer文件中的引用完全匹配
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 处理用户类型选择变化
            if (comboBox1.SelectedItem != null)
            {
                UpdateStatus($"用户类型: {comboBox1.SelectedItem}");
            }
        }

        // 移除label3_Click事件处理程序

        private void radioButton4_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton4.Checked)
            {
                string userId = textBox1.Text.Trim();
                
                // 检查是否输入了用户ID
                if (string.IsNullOrEmpty(userId))
                {
                    MessageBox.Show("请先输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 检查用户是否未审核
                if (IsUserUnapproved(userId))
                {
                    MessageBox.Show("未审核，拒绝请求", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 记录忘记密码操作的开始
                string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                LogAuditEvent(string.Empty, eventUserType, string.Empty, "忘记密码", "开始");
                
                // 直接跳转到忘记密码窗体
                forget forgetForm = new forget();
                forgetForm.Show();
                
                // 注意：不需要保持radioButton4选中状态，因为我们已经完成了跳转
                // 恢复到默认选中项
                radioButton1.Checked = true;
            }
        }
        
        private void radioButton5_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton5.Checked)
            {
                string userId = textBox1.Text.Trim();
                
                // 检查是否输入了用户ID
                if (string.IsNullOrEmpty(userId))
                {
                    MessageBox.Show("请先输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 检查用户是否未审核
                if (IsUserUnapproved(userId))
                {
                    MessageBox.Show("未审核，拒绝请求", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 检查是否输入了QQ邮箱
                string qqEmail = textBox3.Text.Trim();
                if (string.IsNullOrEmpty(qqEmail))
                {
                    MessageBox.Show("重置密码需要输入QQ邮箱！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 验证QQ邮箱格式
                if (!qqEmail.EndsWith("@qq.com"))
                {
                    MessageBox.Show("请输入正确的QQ邮箱格式（以@qq.com结尾）！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 记录重置密码操作
                string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                LogAuditEvent(userId, eventUserType, string.Empty, "重置密码", "开始");
                
                // 发送重置密码消息到服务器
                string resetMessage = $"操作:重置密码;ID:{userId};QQ邮箱:{qqEmail}";
                string response = communicationHelper.SendMessageToServer(resetMessage);
                
                if (response.Contains("成功"))
                {
                    MessageBox.Show("重置密码请求已发送，请检查您的QQ邮箱！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    // 更新数据库中的重置密码字段
                    UpdateResetPasswordField(userId, qqEmail);
                    
                    // 记录重置密码成功日志
                    LogAuditEvent(userId, eventUserType, string.Empty, "重置密码", "成功");
                }
                else
                {
                    MessageBox.Show($"重置密码失败: {response}", "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    
                    // 记录重置密码失败日志
                    LogAuditEvent(userId, eventUserType, string.Empty, "重置密码", "失败");
                }
                
                // 恢复到默认选中项
                radioButton1.Checked = true;
            }
        }
        
        // 添加ExecuteResetPassword方法（已在radioButton5_CheckedChanged中实现）

        private void radioButton3_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton3.Checked)
            {
                string userId = textBox1.Text.Trim();
                
                // 检查是否输入了用户ID
                if (string.IsNullOrEmpty(userId))
                {
                    MessageBox.Show("请先输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 检查用户是否未审核
                if (IsUserUnapproved(userId))
                {
                    MessageBox.Show("未审核，拒绝请求", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    radioButton1.Checked = true;
                    return;
                }
                
                // 记录修改密码操作的开始
                string eventUserType = comboBox1.SelectedItem?.ToString() ?? "未知";
                LogAuditEvent(string.Empty, eventUserType, string.Empty, "修改密码", "开始");
                
                // 直接跳转到修改密码窗体
                Form5 xiugaiForm = new Form5();
                xiugaiForm.Show();
                
                // 注意：不需要保持radioButton3选中状态，因为我们已经完成了跳转
                // 恢复到默认选中项
                radioButton1.Checked = true;
            }
        }
        
        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            // 实时检查密码强度
            CheckAndDisplayPasswordStrength();
        }
        

        
        private void CheckAndDisplayPasswordStrength()
        {
            string password = textBox2.Text;
            if (string.IsNullOrEmpty(password))
            {
                // 密码为空，不显示强度提示
                return;
            }
            
            string errorMessage;
            CheckPasswordComplexity(password, out errorMessage);
            // 可以在这里添加密码强度提示的逻辑
            // 由于没有UI元素显示密码强度，我们将在用户点击按钮时通过MessageBox提示
        }
        


    }
}