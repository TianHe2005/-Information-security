using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Odbc;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Mail;
using System.Net;
using System.Threading;
using System.Net.Http;
using System.Net.Sockets;


namespace 信息安全
{
    public partial class forget : Form
    {
        private CommunicationHelper communicationHelper;
        private const string ServerIP = "127.0.0.1"; // 服务器IP地址
        private const int ServerPort = 8889; // 服务器端口
        // 添加数据库实时更新功能所需的成员变量
        private System.Threading.Timer refreshTimer;
        private const int RefreshInterval = 30000; // 30秒刷新一次
        // 数据库连接字符串
        private string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        
        // 存储验证码
        private string verificationCode;
        // 验证码有效期（分钟）
        private int codeExpiryMinutes = 5;
        // 记录验证码发送时间
        private DateTime codeSendTime;
        // 倒计时秒数
        private int countdownSeconds = 60;
        // 倒计时计时器
        private System.Windows.Forms.Timer countdownTimer;
        
        public forget()
        {

            InitializeComponent();
            communicationHelper = new CommunicationHelper(UpdateStatus);
            // 绑定按钮点击事件
            button2.Click += new EventHandler(button2_Click);
            button1.Click += new EventHandler(button1_Click);
            
            // 初始化计时器
            countdownTimer = new System.Windows.Forms.Timer();
            countdownTimer.Interval = 1000; // 1秒
            countdownTimer.Tick += CountdownTimer_Tick;
        }

        // 检查用户是否未审核
        private bool IsUserUnapproved(string userId)
        {
            try
            {
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    string query = "SELECT audit_status FROM UserInfo WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", userId);
                        object result = cmd.ExecuteScalar();
                        
                        if (result != null && result != DBNull.Value)
                        {
                            string auditStatus = result.ToString();
                            return auditStatus == "未审核";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"检查用户审核状态时出错: {ex.Message}");
            }
            return false;
        }

        // 确认按钮点击事件
        private void button2_Click(object sender, EventArgs e)
        {
            string userId = textBox1.Text.Trim();
            string email = textBox3.Text.Trim();
            string inputCode = textBox2.Text.Trim(); // 验证码输入框
            string newPassword = textBox5.Text.Trim(); // 新密码输入框
            string confirmPassword = textBox4.Text.Trim(); // 确认新密码输入框
            
            // 检查是否输入了用户ID
            if (string.IsNullOrEmpty(userId))
            {
                MessageBox.Show("请输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查用户ID合规性
            string idComplianceError = CheckUserIdCompliance(userId);
            if (!string.IsNullOrEmpty(idComplianceError))
            {
                MessageBox.Show($"用户ID不合规：{idComplianceError}", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查用户是否未审核
            if (IsUserUnapproved(userId))
            {
                MessageBox.Show("状态为未审核，无法操作", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            
            // 检查是否输入了验证码
            if (string.IsNullOrEmpty(inputCode))
            {
                MessageBox.Show("请输入验证码！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查验证码是否有效
            if (!IsVerificationCodeValid(inputCode))
            {
                MessageBox.Show("验证码错误或已过期，请重新获取！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查密码输入
            if (string.IsNullOrEmpty(newPassword))
            {
                MessageBox.Show("请输入新密码！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (string.IsNullOrEmpty(confirmPassword))
            {
                MessageBox.Show("请确认新密码！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查两次密码是否一致
            if (newPassword != confirmPassword)
            {
                MessageBox.Show("两次输入的密码不一致！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 验证密码强度
            string complexityError;
            if (!CheckPasswordComplexity(newPassword, out complexityError))
            {
                MessageBox.Show(complexityError, "密码复杂度不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 更新密码
            if (UpdateUserPassword(userId, newPassword))
            {
                MessageBox.Show("密码重置成功！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close(); // 关闭窗口
            }
            else
            {
                MessageBox.Show("密码重置失败，请稍后重试！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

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

        private string GenerateRandomString(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            Random random = new Random();
            StringBuilder result = new StringBuilder(length);
            
            for (int i = 0; i < length; i++)
            {
                result.Append(chars[random.Next(chars.Length)]);
            }
            
            return result.ToString();
        }
        private void UpdateStatus(string message)
        {
            string timestampedMessage = $"[{DateTime.Now:HH:mm:ss}] {message}";
            Console.WriteLine(timestampedMessage);
        }
        private string CalculateChallengeResponse(string password, string randomR, string challengeN)
        {
            try
            {
                // 密码联结随机数
                string input = password + randomR;
                
                // 第一次哈希
                string hashResult = HashPassword(input);
                
                // 使用N值进行哈希计算（N次），总共执行N+1次哈希
                int nValue = int.Parse(challengeN);
                for (int i = 0; i <= nValue; i++)
                {
                    hashResult = HashPassword(hashResult);
                }
                int currentN = nValue - 1;
                // 更新当前N值为服务器发送的N值减1，保持与服务器同步

                
                // 检查是否需要重置N值（当N减到2时重置为32）
                if (currentN <= 2)
                {
                    currentN = 32;

                }
                

                return hashResult;
            }
            catch (Exception ex)
            {

                return "";
            }
        }
        // 更新用户密码
        private bool UpdateUserPassword(string userId, string newPassword)
        {
            try
            {
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    // 从服务器请求挑战值
                    UpdateStatus("请求忘记密码挑战值...");
                    string challengeResponse3 = communicationHelper.SendMessageToServer("操作:请求修改密码挑战");
                    string nValueStr2;
                    string rValue2;


                    string[] challengeParts = challengeResponse3.Split(';');

                    nValueStr2 = challengeParts[0].Replace("修改密码挑战:", "").Trim();
                    rValue2 = challengeParts[1].Replace("R:", "").Trim();




                    string newPwd = textBox5.Text.Trim();
                    string passwordHash = CalculateChallengeResponse(newPwd, rValue2, nValueStr2);
                    //string passwordHash = HashPassword(passwordHash1);
                    string query = "UPDATE UserInfo SET password_hash = ?, N = ? ,R = ? WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        // 记录密码复杂度检查通过的日志
                        Console.WriteLine($"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}] 用户{userId}密码复杂度检查通过，准备更新密码");
                        
                        // 这里简单存储密码，实际应用中应该进行加密处理

                        cmd.Parameters.AddWithValue("?", passwordHash); 
                        cmd.Parameters.AddWithValue("?", nValueStr2);
                        cmd.Parameters.AddWithValue("?", rValue2);
                        cmd.Parameters.AddWithValue("?", userId);
                        
                        int rowsAffected = cmd.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"更新密码时出错: {ex.Message}");
                return false;
            }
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
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[!@#$%^&*(),.?\\[\\]{}|<>]", System.Text.RegularExpressions.RegexOptions.None))
            {
                errorMessage = "密码必须包含至少一个特殊字符！";
                return false;
            }
            
            return true;
        }

        // 简单的哈希计算方法（实际应用中应使用更安全的哈希算法）
        private string ComputeHash(string input)
        {
            using (System.Security.Cryptography.SHA256 sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hash = sha256.ComputeHash(bytes);
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void label3_Click_1(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        // 生成随机验证码
        private string GenerateVerificationCode()
        {
            Random random = new Random();
            return random.Next(100000, 999999).ToString(); // 生成6位数字验证码
        }
        
        // 发送邮件验证码
        private bool SendVerificationCode(string email, string code)
        {
            try
            {
                // 从输入框获取QQ邮箱作为发件人邮箱
                string senderEmail = "1748596142@qq.com"; 
                string senderPassword = "lhbusnasdwpdbhcg"; // SMTP授权码
                
                MailMessage mail = new MailMessage();
                mail.From = new MailAddress(senderEmail);
                mail.To.Add(email);
                mail.Subject = "密码重置验证码";
                mail.Body = $"您的验证码是：{code}，有效期为{codeExpiryMinutes}分钟，请尽快使用。";
                mail.IsBodyHtml = false;
                
                SmtpClient smtp = new SmtpClient();
                smtp.Host = "smtp.qq.com";
                smtp.Port = 587; // QQ邮箱SMTP端口，587或465
                smtp.EnableSsl = true;
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential(senderEmail, senderPassword);
                smtp.Timeout = 10000; // 设置10秒超时
                
                smtp.Send(mail);
                return true;
            }
            catch (SmtpException smtpEx)
            {
                // 捕获SMTP特定异常，提供更详细的错误信息
                Console.WriteLine($"SMTP错误: {smtpEx.StatusCode} - {smtpEx.Message}");
                if (smtpEx.InnerException != null)
                {
                    Console.WriteLine($"内部错误: {smtpEx.InnerException.Message}");
                }
                // 显示详细错误信息给用户
                MessageBox.Show($"发送验证码失败: {GetSMTPErrorDescription(smtpEx.StatusCode)}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (Exception ex)
            {
                // 捕获其他类型的异常
                Console.WriteLine($"发送验证码时发生未知错误: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"内部错误: {ex.InnerException.Message}");
                }
                MessageBox.Show($"发送验证码失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
        
        // 获取SMTP错误的中文描述
        private string GetSMTPErrorDescription(SmtpStatusCode statusCode)
        {
            // 简化错误处理，避免使用可能不存在的枚举成员
            string statusCodeStr = statusCode.ToString();
            
            if (statusCodeStr.Contains("Failure") || statusCodeStr.Contains("Error"))
            {
                return "邮箱认证失败，请检查邮箱地址和授权码是否正确";
            }
            else if (statusCodeStr.Contains("Unavailable"))
            {
                return "服务不可用，请稍后重试";
            }
            else if (statusCodeStr.Contains("NotPermitted"))
            {
                return "客户端未被允许发送邮件";
            }
            else if (statusCodeStr.Contains("Exceeded"))
            {
                return "超出存储配额";
            }
            else
            {
                return $"SMTP错误: {statusCode}";
            }
        }
        
        // 检查用户ID合规性
        private string CheckUserIdCompliance(string userId)
        {
            // 检查长度：6-20位
            if (userId.Length < 6 || userId.Length > 20)
            {
                return "用户ID长度必须在6-20位之间";
            }
            
            
           
            
            return null; // ID合规
        }
        
        // 检查验证码是否有效
        private bool IsVerificationCodeValid(string inputCode)
        {
            // 检查验证码是否匹配且未过期
            return inputCode == verificationCode && 
                   (DateTime.Now - codeSendTime).TotalMinutes < codeExpiryMinutes;
        }
        
        // 获取验证码按钮点击事件
        private void button1_Click(object sender, EventArgs e)
        {
            string userId = textBox1.Text.Trim();
            string email = textBox3.Text.Trim();
            
            // 检查是否输入了用户ID和邮箱
            if (string.IsNullOrEmpty(userId))
            {
                MessageBox.Show("请输入用户ID！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查用户ID合规性
            string idComplianceError = CheckUserIdCompliance(userId);
            if (!string.IsNullOrEmpty(idComplianceError))
            {
                MessageBox.Show($"用户ID不合规：{idComplianceError}", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (string.IsNullOrEmpty(email))
            {
                MessageBox.Show("请输入QQ邮箱！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 验证邮箱格式
            if (!IsValidEmail(email))
            {
                MessageBox.Show("请输入有效的QQ邮箱地址！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查用户是否未审核
            if (IsUserUnapproved(userId))
            {
                MessageBox.Show("状态为未审核，无法操作", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            
            // 检查邮箱是否与用户信息匹配
            if (!IsEmailMatchedWithUser(userId, email))
            {
                MessageBox.Show("邮箱与用户信息不匹配！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            try
            {
                // 生成验证码
                verificationCode = GenerateVerificationCode();
                codeSendTime = DateTime.Now;
                
                // 发送验证码
                // 注意：SendVerificationCode方法内部已经处理了异常并显示了详细错误信息
                if (SendVerificationCode(email, verificationCode))
                {
                    MessageBox.Show($"验证码已发送至您的邮箱 {email}，请查收！\n验证码有效期：{codeExpiryMinutes}分钟", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    // 启动倒计时
                    StartCountdown();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取验证码过程中发生错误: {ex.Message}");
                MessageBox.Show("系统发生错误，请稍后重试！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // 检查邮箱格式是否有效
        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                // 检查是否为QQ邮箱
                return addr.Host.EndsWith("qq.com");
            }
            catch
            {
                return false;
            }
        }
        
        // 检查邮箱是否与用户信息匹配，如果不匹配则更新数据库中的邮箱
        private bool IsEmailMatchedWithUser(string userId, string email)
        {
            try
            {
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    string query = "SELECT email FROM UserInfo WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", userId);
                        object result = cmd.ExecuteScalar();
                        
                        if (result != null && result != DBNull.Value)
                        {
                            string userEmail = result.ToString();
                            if (userEmail.Equals(email, StringComparison.OrdinalIgnoreCase))
                            {
                                return true; // 邮箱匹配
                            }
                            else
                            {
                                // 邮箱不匹配，更新数据库中的邮箱
                                UpdateUserEmail(userId, email);
                                return true; // 更新后认为匹配
                            }
                        }
                        else
                        {
                            // 用户存在但邮箱为空，更新邮箱
                            UpdateUserEmail(userId, email);
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"检查邮箱匹配时出错: {ex.Message}");
            }
            return false;
        }
        
        // 更新用户邮箱
        private void UpdateUserEmail(string userId, string email)
        {
            try
            {
                using (OdbcConnection conn = new OdbcConnection(connStr))
                {
                    conn.Open();
                    string query = "UPDATE UserInfo SET email = ? WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", email);
                        cmd.Parameters.AddWithValue("?", userId);
                        cmd.ExecuteNonQuery();
                        Console.WriteLine($"用户 {userId} 的邮箱已更新为 {email}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"更新用户邮箱时出错: {ex.Message}");
            }
        }
        
        // 启动倒计时
        private void StartCountdown()
        {
            countdownSeconds = 60; // 60秒倒计时
            button1.Enabled = false;
            button1.Text = $"{countdownSeconds}秒后重试";
            countdownTimer.Start();
        }
        
        // 倒计时计时器事件
        private void CountdownTimer_Tick(object sender, EventArgs e)
        {
            countdownSeconds--;
            button1.Text = $"{countdownSeconds}秒后重试";
            
            if (countdownSeconds <= 0)
            {
                countdownTimer.Stop();
                button1.Enabled = true;
                button1.Text = "获取验证码";
            }
        }
        
        private void forget_Load(object sender, EventArgs e)
        {

        }

        private void button2_Click_1(object sender, EventArgs e)
        {

        }
    }
}
