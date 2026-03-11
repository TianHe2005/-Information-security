using System;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using static MongoDB.Driver.WriteConcern;

namespace 信息安全
{
    public partial class Form4 : Form
    {
        // 数据库连接字符串
        private string connectionString = "Data Source=localhost;Initial Catalog=UserDB;Integrated Security=True;Encrypt=False;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False";

        public Form4()
        {
            InitializeComponent();
        }
        
        // SHA256哈希计算方法
        private string CalculateSHA256(string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private void btnAddUser_Click(object sender, EventArgs e)
        {
            try
            {
                // 验证输入
                if (string.IsNullOrEmpty(txtUsername.Text.Trim()))
                {
                    MessageBox.Show("用户名不能为空！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtUsername.Focus();
                    return;
                }
                
                // 检查用户ID合规性
                string idComplianceError = CheckUserIdCompliance(txtUsername.Text.Trim());
                if (!string.IsNullOrEmpty(idComplianceError))
                {
                    MessageBox.Show($"用户ID不合规：{idComplianceError}", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtUsername.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtEmail.Text.Trim()))
                {
                    MessageBox.Show("邮箱不能为空！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtEmail.Focus();
                    return;
                }

                if (cmbUserType.SelectedIndex == -1)
                {
                    MessageBox.Show("请选择用户类型！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cmbUserType.Focus();
                    return;
                }

                // 检查用户名是否已存在
                if (IsUsernameExists(txtUsername.Text.Trim()))
                {
                    MessageBox.Show("用户名已存在！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtUsername.Focus();
                    return;
                }

                // 新增用户
                AddUser();
                
                // 关闭窗口
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("添加用户失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private bool IsUsernameExists(string username)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT COUNT(*) FROM UserInfo WHERE username = @username";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0;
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
        private void AddUser()
        {
            string username = txtUsername.Text.Trim();
            string userType = cmbUserType.Text;
            string email = txtEmail.Text.Trim();
            string defaultPassword = "123456Zjr.";
            string registerTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string iterativeHash = "";
            
            // 注意：N和R值应由服务器生成，而不是客户端
            
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string challengeN = "32";
                    string randomR = GenerateRandomString(8);
                    string passwordHash = CalculateChallengeResponse(defaultPassword, randomR, challengeN);

                    string query = "UPDATE UserInfo SET password_hash = ?, N = ? ,R = ? WHERE username = ?";

            
                    
                    // 插入用户信息并设置认证值
                    string insertQuery = "INSERT INTO UserInfo (username, password, password_hash, email, user_type, audit_status, register_time, N, R, lock_time, first_fail_time, attempt_count) " +
                                          "VALUES (@username, '', @password_hash, @email, @user_type, @audit_status, @register_time, @n, @r, NULL, NULL, 0)";
                    
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", ""); // 设置空字符串作为密码
                        cmd.Parameters.AddWithValue("@password_hash", passwordHash);
                        cmd.Parameters.AddWithValue("@email", email);
                        cmd.Parameters.AddWithValue("@user_type", userType);
                        cmd.Parameters.AddWithValue("@audit_status", "已审核");
                        cmd.Parameters.AddWithValue("@register_time", registerTime);
                        cmd.Parameters.AddWithValue("@n", challengeN.ToString());
                        cmd.Parameters.AddWithValue("@r", randomR);
                        UpdateStatus($"新增用户 - N:{challengeN}, R:{randomR}，H：{passwordHash}");
                        cmd.ExecuteNonQuery();
                    }
                    
                    // 然后更新其他用户信息
                        using (SqlCommand cmd = new SqlCommand("UPDATE UserInfo SET email = @email, user_type = @user_type, audit_status = @audit_status, register_time = @register_time WHERE username = @username", conn))
                        {
                            cmd.Parameters.AddWithValue("@username", username);
                            cmd.Parameters.AddWithValue("@email", email);
                            cmd.Parameters.AddWithValue("@user_type", userType);
                            cmd.Parameters.AddWithValue("@audit_status", "已审核");
                            cmd.Parameters.AddWithValue("@register_time", registerTime);
                            
                            cmd.ExecuteNonQuery();
                        }
                }
               
                MessageBox.Show("用户添加成功！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                // 添加详细的错误日志
                string errorMsg = $"添加用户时出错: {ex.Message}\n\n";
                errorMsg += $"用户名: {username}\n";
                errorMsg += $"用户类型: {userType}\n";
                errorMsg += $"邮箱: {email}\n";
                errorMsg += $"密码: {defaultPassword}\n";
                // 注意：哈希密码、N值和R值由服务器生成并存储
                errorMsg += $"注册时间: {registerTime}";
                
                MessageBox.Show(errorMsg, "错误详情", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw; // 重新抛出异常以便上层捕获
            }
        }

        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }
        
        // 检查用户ID合规性
        private string CheckUserIdCompliance(string userId)
        {
            // 简化验证：仅检查长度为6位
            if (userId.Length != 6)
            {
                return "用户ID长度必须为6位";
            }
            
            return null; // ID合规
        }

        private void Form4_Load(object sender, EventArgs e)
        {

        }
    }
}
