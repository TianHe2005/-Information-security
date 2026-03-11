using System;
using System.Data;
using System.Data.Odbc;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

using System.Collections.Generic;
using System.ComponentModel;

using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;

using System.Threading.Tasks;

namespace 信息安全
{
    public partial class Form5 : Form
    {
        private CommunicationHelper communicationHelper;
        private const string ServerIP = "127.0.0.1"; // 服务器IP地址
        private const int ServerPort = 8889; // 服务器端口
        // 添加数据库实时更新功能所需的成员变量
        private System.Threading.Timer refreshTimer;
        private const int RefreshInterval = 30000; // 30秒刷新一次
        private string connStr = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";
        private OdbcConnection conn;
        public Form5()
        {
            InitializeComponent();


            // 初始化通信助手
            communicationHelper = new CommunicationHelper(UpdateStatus);
            conn = new OdbcConnection(connStr);
            // 绑定事件处理程序
            this.button1.Click += new System.EventHandler(this.button1_Click);
        }



        // 检查用户是否未审核
        private bool IsUserUnapproved(string userId)
        {
            try
            {
                if (conn.State != ConnectionState.Open)
                {
                    conn.Open();
                }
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
            catch (Exception ex)
            {
                Console.WriteLine($"检查用户审核状态时出错: {ex.Message}");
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
     
        // "确认修改"按钮点击事件
        private void button1_Click(object sender, EventArgs e)
        {
            string userId = textBox1.Text.Trim();
            string oldPwd = txtOldPwd.Text.Trim();
            string newPwd = txtNewPwd.Text.Trim();

            // 校验输入不为空
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(oldPwd) || string.IsNullOrEmpty(newPwd))
            {
                MessageBox.Show("ID、旧密码和新密码不能为空！");
                return;
            }
            
            // 检查用户ID合规性
            string idComplianceError;
            if (!CheckUserIdCompliance(userId, out idComplianceError))
            {
                MessageBox.Show(idComplianceError, "用户ID不合规", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // 检查新密码复杂度
            string complexityError;
            if (!CheckPasswordComplexity(newPwd, out complexityError))
            {
                MessageBox.Show(complexityError, "密码复杂度不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 检查用户是否未审核
            if (IsUserUnapproved(userId))
            {
                MessageBox.Show("状态为未审核，无法操作", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                // 1. 打开数据库连接
                if (conn.State != ConnectionState.Open)
                {
                    conn.Open();
                }
              
                 
                // 2. 校验ID和旧密码是否匹配
                string N = null;
                string R = null;
                string selectSql = "SELECT N, R FROM UserInfo WHERE username = ?";
                OdbcCommand selectCmd = new OdbcCommand(selectSql, conn);
                selectCmd.Parameters.AddWithValue("?", userId);
                using (OdbcDataReader reader = selectCmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        N = reader["N"].ToString();
                        R = reader["R"].ToString();
                    }
                    else
                    {
                        MessageBox.Show("用户不存在！");
                        return;
                    }
                }

                string oldPwd1 = CalculateChallengeResponse(oldPwd, R, N);
                
                UpdateStatus($"旧密码哈希值: {oldPwd1}");
                string checkSql = "SELECT COUNT(*) FROM UserInfo WHERE username = ? AND password_hash = ?";
                OdbcCommand checkCmd = new OdbcCommand(checkSql, conn);

                checkCmd.Parameters.AddWithValue("?", userId);
                checkCmd.Parameters.AddWithValue("?", oldPwd1);
                int matchCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (matchCount == 0)
                {
                    MessageBox.Show("ID或旧密码不正确！");
                    return;
                }
                // 从服务器请求挑战值
                UpdateStatus("请求修改密码挑战值...");
                string challengeResponse3 = communicationHelper.SendMessageToServer("操作:请求修改密码挑战");
                string nValueStr2;
                string rValue2;


                string[] challengeParts = challengeResponse3.Split(';');

                nValueStr2 = challengeParts[0].Replace("修改密码挑战:", "").Trim();
                rValue2 = challengeParts[1].Replace("R:", "").Trim();
                UpdateStatus($"{nValueStr2},{rValue2},{newPwd}");


                        



                string passwordHash = CalculateChallengeResponse(newPwd, rValue2, nValueStr2);
                //string passwordHash = HashPassword(passwordHash1);
                string query = "UPDATE UserInfo SET password_hash = ?, N = ? ,R = ? WHERE username = ?";
                UpdateStatus($"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}] 用户{userId}密码复杂度检查通过，准备更新密码");
                

                // 4. 修改密码（同时更新password_hash字段）
             
                OdbcCommand updateCmd = new OdbcCommand(query, conn);
                // 明确指定参数类型和长度，避免password_hash字段被截断
                updateCmd.Parameters.Add(new OdbcParameter("?", OdbcType.VarChar, 128) { Value = passwordHash });
                updateCmd.Parameters.AddWithValue("?", nValueStr2);
                updateCmd.Parameters.AddWithValue("?", rValue2);
                updateCmd.Parameters.AddWithValue("?", userId);
                int affectedRows = updateCmd.ExecuteNonQuery();

                if (affectedRows > 0)
                {
                    MessageBox.Show("密码修改成功！");
                    // 修改成功后清空输入框
                    textBox1.Clear();
                    txtOldPwd.Clear();
                    txtNewPwd.Clear();
                }
                else
                {
                    MessageBox.Show("密码修改失败，请重试！");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("数据库操作失败：" + ex.Message);
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }
        }
        private string CalculateChallengeResponse(string password, string randomR, string challengeN)
        {
            try
            {
                // 密码联结随机数
                string input = password + randomR;

                // 第一次哈希
                string hashResult = HashPassword(input);

                // 使用服务器发送的N值进行哈希计算（N次），总共执行N+1次哈希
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
        // 密码哈希函数
        // 更新状态的辅助方法
        private void UpdateStatus(string status)
        {
            Console.WriteLine(status);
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
        private void Form5_FormClosing(object sender, FormClosingEventArgs e)
        {
            // 关闭窗体时释放数据库连接
            if (conn != null)
            {
                conn.Close();
                conn.Dispose();
            }
        }
        
        private void Form5_Load(object sender, EventArgs e)
        {
            // 窗体加载时的初始化代码
        }

        private void button1_Click_1(object sender, EventArgs e)
        {

        }
    }
}