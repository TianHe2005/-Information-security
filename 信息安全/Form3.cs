using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Text;

namespace 信息安全
{
    public partial class Form3 : Form
    {
        // 数据库连接字符串 - 确保整个类中都使用这个变量名
        private string connectionString = "Data Source=localhost;Initial Catalog=UserDB;Integrated Security=True;Encrypt=False;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False";
        
        // 挑战响应中的N值跟踪变量
        private int currentN = 32;
        private string currentUserID = string.Empty;

        // 新增：当前用户名
        private string _currentUser;

        // 修改构造函数，接收当前用户名
        public Form3(string currentUser = "")
        {
            InitializeComponent();
            _currentUser = currentUser;
            
            // 绑定事件处理程序，确保每个事件只绑定一次
            if (dataGridView1 != null)
            {
                dataGridView1.CellContentClick -= dataGridView1_CellContentClick;
                dataGridView1.CellContentClick += dataGridView1_CellContentClick;
                
                dataGridView1.CellValueChanged -= dataGridView1_CellValueChanged;
                dataGridView1.CellValueChanged += dataGridView1_CellValueChanged;
                
                dataGridView1.CurrentCellDirtyStateChanged -= dataGridView1_CurrentCellDirtyStateChanged;
                dataGridView1.CurrentCellDirtyStateChanged += dataGridView1_CurrentCellDirtyStateChanged;
            }
            
            if (button3 != null)
            {
                button3.Click -= button3_Click;
                button3.Click += button3_Click;
            }
            
            if (button4 != null)
            {
                button4.Click -= button4_Click;
                button4.Click += button4_Click;
            }
            
            if (button5 != null)
            {
                button5.Click -= button5_Click;
                button5.Click += button5_Click;
            }
            
            if (buttonExit != null)
            {
                buttonExit.Click -= buttonExit_Click;
                buttonExit.Click += buttonExit_Click;
            }
            

            
            if (button2 != null)
            {
                button2.Click -= button2_Click;
                button2.Click += button2_Click;
            }
        }
        // 加载数据后更新按钮
        private void Form3_Load(object sender, EventArgs e)
        {
            LoadUserData();
            // 加载数据后更新按钮状态
            UpdateButton5Status();
        }

        private void LoadUserData()
        {
            if (base.IsDisposed) return;
            
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT username, user_type, email, audit_status, password_hash, register_time, reset_password_token FROM UserInfo";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            dataGridView1.Rows.Clear();
                            while (reader.Read())
                            {
                                dataGridView1.Rows.Add(
                                    false, // 选择框
                                    reader["username"],
                                    reader["user_type"],
                                    reader["email"],
                                    reader["audit_status"],
                                    reader["password_hash"],
                                    reader["register_time"],
                                    reader["reset_password_token"]
                                );
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"加载用户数据失败: {ex.Message}");
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            LoadUserData();
            MessageBox.Show("刷新成功", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.Cells["colCheck"].Value != null && (bool)row.Cells["colCheck"].Value)
                    {
                        string username = row.Cells["Column1"].Value.ToString();
                        DeleteUser(username);
                    }
                }
                LoadUserData();
                // 加载数据后更新按钮状态
                UpdateButton5Status();
            }
            catch (Exception ex)
            {
                LogDebug($"删除用户失败: {ex.Message}");
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                LogDebug("开始新增用户操作");
                
                
                    Form4 form4 = new Form4();
                    form4.StartPosition = FormStartPosition.CenterParent;
                    DialogResult result = form4.ShowDialog();
                    if (result == DialogResult.OK || result == DialogResult.Cancel)
                    {
                        // 无论用户是否成功添加，都重新加载数据
                        LoadUserData();
                        LogDebug("用户列表已刷新");
                    }
                
            }
            catch (Exception ex)
            {
                LogDebug($"新增用户操作失败: {ex.Message}");
                MessageBox.Show("操作失败: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // 执行挑战认证
     
        // 提示用户输入密码
      
        // 计算挑战响应 - 对密码联结随机数进行N+1次哈希
        private string CalculateChallengeResponse(string password, string randomR, string challengeN)
        {
            try
            {
                // 密码联结随机数
                string input = password + randomR;
                
                // 第一次哈希
                string hashResult = HashPassword(input);
                
                // 使用当前N值进行哈希计算（N+1次）
                int nValue = int.Parse(challengeN);
                for (int i = 0; i < nValue; i++)
                {
                    hashResult = HashPassword(hashResult);
                }
                
                LogDebug($"挑战响应计算完成 - N:{nValue}, 哈希次数:{nValue + 1}");
                return hashResult;
            }
            catch (Exception ex)
            {
                LogDebug($"计算挑战响应时出错: {ex.Message}");
                return string.Empty;
            }
        }
        
        // 验证挑战响应
        private bool VerifyChallengeResponse(string userId, string responseH)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT COUNT(1) FROM UserInfo WHERE username = @username AND password_hash = @responseH";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", userId);
                        cmd.Parameters.AddWithValue("@responseH", responseH);
                        
                        int count = (int)cmd.ExecuteScalar();
                        bool isVerified = count > 0;
                        
                        LogDebug($"挑战响应验证结果: {isVerified}");
                        return isVerified;
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"验证挑战响应时出错: {ex.Message}");
                return false;
            }
        }
        
        // 哈希密码方法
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
  
        private void button4_Click(object sender, EventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                LogDebug("开始审核用户");
                int updatedCount = 0;
                
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.Cells["colCheck"].Value != null && (bool)row.Cells["colCheck"].Value)
                    {
                        string username = row.Cells["Column1"].Value?.ToString();
                        if (string.IsNullOrEmpty(username))
                        {
                            LogDebug("用户名不能为空");
                            continue;
                        }
                        
                        string status = row.Cells["Column4"].Value?.ToString();
                        // 只审核未审核的用户
                        if (status != "已审核")
                        {
                            using (SqlConnection conn = new SqlConnection(connectionString))
                            {
                                conn.Open();
                                using (SqlTransaction transaction = conn.BeginTransaction())
                                {
                                    try
                                    {
                                        string sql = "UPDATE UserInfo SET audit_status = '已审核' WHERE username = @username";
                                        using (SqlCommand cmd = new SqlCommand(sql, conn, transaction))
                                        {
                                            cmd.Parameters.AddWithValue("@username", username);
                                            int rowsAffected = cmd.ExecuteNonQuery();
                                            if (rowsAffected > 0)
                                            {
                                                // 更新DataGridView中的审核状态
                                                row.Cells["Column4"].Value = "已审核";
                                                transaction.Commit();
                                                LogDebug($"用户 {username} 审核成功");
                                                updatedCount++;
                                            }
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        transaction.Rollback();
                                        LogDebug($"审核用户 {username} 失败: {ex.Message}");
                                    }
                                }
                            }
                        }
                        else
                        {
                            LogDebug($"用户 {username} 已经处于已审核状态，无需重复审核");
                        }
                    }
                }
                
                if (updatedCount > 0)
                {
                    LogDebug($"审核完成，共更新 {updatedCount} 条记录");
                    MessageBox.Show($"审核成功，共更新 {updatedCount} 条记录！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    // 审核成功后重新加载数据并更新按钮状态
                    LoadUserData();
                }
                else
                {
                    LogDebug("没有记录被更新");
                    MessageBox.Show("请先选择需要审核的用户！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                LogDebug($"审核用户操作失败: {ex.Message}");
                MessageBox.Show($"审核操作失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                bool hasResetPasswordRow = false;
                
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.Cells["colCheck"].Value != null && (bool)row.Cells["colCheck"].Value)
                    {
                        string username = row.Cells["Column1"].Value?.ToString();
                        string resetPasswordStatus = row.Cells["Column7"].Value?.ToString();
                        
                        // 只处理申请了重置密码的用户
                        if (resetPasswordStatus == "是")
                        {
                            ResetPassword(username);
                            hasResetPasswordRow = true;
                        }
                        else
                        {
                            LogDebug($"用户 {username} 未申请重置密码，跳过处理");
                        }
                    }
                }
                
                if (!hasResetPasswordRow)
                {
                    LogDebug("没有找到需要重置密码的用户");
                    MessageBox.Show("请先选择申请了重置密码的用户！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                
                // 重置密码后重新加载数据
                LoadUserData();
            }
            catch (Exception ex)
            {
                LogDebug($"重置密码失败: {ex.Message}");
                MessageBox.Show($"重置密码失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonExit_Click(object sender, EventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                // 关闭当前窗口
                this.Close();
                
                // 显示Form1
                Form1 form1 = new Form1();
                form1.Show();
            }
            catch (Exception ex)
            {
                LogDebug($"退出操作失败: {ex.Message}");
                // 即使出错也要确保窗口能关闭
                this.Close();
            }
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                if (e.ColumnIndex == dataGridView1.Columns["colCheck"].Index && e.RowIndex >= 0)
                {
                    DataGridViewRow clickedRow = dataGridView1.Rows[e.RowIndex];
                    string resetPasswordStatus = clickedRow.Cells["Column7"].Value?.ToString();
                    string auditStatus = clickedRow.Cells["Column4"].Value?.ToString();
                    bool currentChecked = clickedRow.Cells["colCheck"].Value != null && (bool)clickedRow.Cells["colCheck"].Value;
                    
                    // 提交当前编辑以获取最新的选中状态
                    dataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit);
                    
                    // 如果用户取消选中，允许取消
                    if (!(bool)clickedRow.Cells["colCheck"].Value && currentChecked)
                    {
                        LogDebug("取消选中行");
                    }
                    // 如果用户选中行
                    else if ((bool)clickedRow.Cells["colCheck"].Value && !currentChecked)
                    {
                        // 检查当前选中的行类型，根据不同操作设置不同的选择限制
                        if (auditStatus != "已审核")
                        {
                            // 如果选中的是"未审核"的行（用于审核操作），只允许选中未审核的行
                            foreach (DataGridViewRow row in dataGridView1.Rows)
                            {
                                if (row.Index != e.RowIndex)
                                {
                                    row.Cells["colCheck"].Value = false;
                                }
                            }
                            LogDebug("选中未审核行，已取消其他行的选中状态");
                        }
                        else if (resetPasswordStatus == "是")
                        {
                            // 如果选中的是可重置密码的行（reset_password_token为"是"），只允许选中可重置的行
                            foreach (DataGridViewRow row in dataGridView1.Rows)
                            {
                                if (row.Index != e.RowIndex)
                                {
                                    row.Cells["colCheck"].Value = false;
                                }
                            }
                            LogDebug("选中可重置密码行，已取消其他行的选中状态");
                        }
                        else
                        {
                            // 对于其他情况（如删除操作），允许选中任何行
                            // 取消其他所有行的选中状态，保持单选功能
                            foreach (DataGridViewRow row in dataGridView1.Rows)
                            {
                                if (row.Index != e.RowIndex)
                                {
                                    row.Cells["colCheck"].Value = false;
                                }
                            }
                            LogDebug("选中行，已取消其他行的选中状态");
                        }
                    }
                    
                    // 检查选择状态后更新按钮状态
                    UpdateButton5Status();
                }
            }
            catch (Exception ex)
            {
                LogDebug($"单元格点击事件失败: {ex.Message}");
            }
        }
        
        private void UpdateButton5Status()
        {
            // 检查是否有选中的行
            bool hasAnyRowSelected = false;
            // 检查是否有选中的行，并且选中行的reset_password_token字段为"是"
            bool hasResetPasswordRowSelected = false;
            // 检查是否有选中的行，并且选中行的审核状态为非"已审核"
            bool hasUnapprovedRowSelected = false;
            
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["colCheck"].Value != null && (bool)row.Cells["colCheck"].Value)
                {
                    hasAnyRowSelected = true;
                    string resetPasswordStatus = row.Cells["Column7"].Value?.ToString();
                    string auditStatus = row.Cells["Column4"].Value?.ToString();
                    
                    if (resetPasswordStatus == "是")
                    {
                        hasResetPasswordRowSelected = true;
                    }
                    
                    if (auditStatus != "已审核")
                    {
                        hasUnapprovedRowSelected = true;
                    }
                }
            }
            
            // 启用或禁用button2（删除用户按钮）- 只要有行选中就启用，没有条件约束
            if (button2 != null)
            {
                button2.Enabled = hasAnyRowSelected;
            }
            
            // 根据检查结果启用或禁用button5（重置密码按钮）- 只有选中可重置密码的行才启用
            if (button5 != null)
            {
                button5.Enabled = hasResetPasswordRowSelected;
            }
            
            // 根据检查结果启用或禁用button4（审核按钮）- 只有选中未审核的行才启用
            if (button4 != null)
            {
                button4.Enabled = hasUnapprovedRowSelected;
            }
        }

        private void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
                {
                    DataGridViewRow row = dataGridView1.Rows[e.RowIndex];
                    if (row.Cells["Column1"].Value == null)
                    {
                        return;
                    }
                    
                    string username = row.Cells["Column1"].Value.ToString();
                    string columnName = dataGridView1.Columns[e.ColumnIndex].Name;
                    object value = row.Cells[e.ColumnIndex].Value;
                    
                    // 如果是重置密码列或选择列的值发生变化，更新按钮5状态
                    if (columnName == "Column7" || columnName == "colCheck")
                    {
                        UpdateButton5Status();
                    }
                    
                    // 检查用户类型是否合法
                    if (columnName == "Column2") // 用户类型列
                    {
                        string userType = value?.ToString();
                        // 根据数据库结构调整用户类型验证
                        if (userType != "普通用户" && userType != "安全管理员" && userType != "审计管理员")
                        {
                            LogDebug("用户类型必须是：普通用户、安全管理员或审计管理员");
                            row.Cells[e.ColumnIndex].Value = "普通用户";
                            return;
                        }
                    }
                    
                    // 记录修改但不立即保存
                    LogDebug($"用户 {username} 的 {GetColumnDisplayName(columnName)} 被修改为 {value}");
                }
            }
            catch (Exception ex)
            {
                LogDebug($"单元格值变更事件失败: {ex.Message}");
            }
        }

        private void dataGridView1_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (base.IsDisposed) return;
            
            try
            {
                if (dataGridView1.IsCurrentCellDirty && dataGridView1.CurrentCell is DataGridViewCheckBoxCell)
                {
                    dataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            }
            catch (Exception ex)
            {
                LogDebug($"单元格状态变更事件失败: {ex.Message}");
            }
        }

        private void Form3_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                // 可以在这里添加清理逻辑
            }
            catch (Exception ex)
            {
                LogDebug($"关闭窗口时出错: {ex.Message}");
            }
        }

        

        private void DeleteUser(string username)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM UserInfo WHERE username = @username";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.ExecuteNonQuery();
                }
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

 
        private void ResetPassword(string username)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string defaultPassword = "123456Zjr.";
                 string challengeN = "32";
                string randomR = GenerateRandomString(8);
                string passwordHash = CalculateChallengeResponse(defaultPassword, randomR, challengeN);
               
                string sql = "UPDATE UserInfo SET password_hash = @password_hash, reset_password_token = @reset_password_token , N = @N ,R = @R WHERE username = @username";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@password_hash", passwordHash);
                    cmd.Parameters.AddWithValue("@reset_password_token", "否");
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@N", challengeN);
                    cmd.Parameters.AddWithValue("@R", randomR);
                    cmd.ExecuteNonQuery();
                      

                }
                LogDebug($"用户 {username} 密码已重置为默认值，重置密码状态已清除");
                MessageBox.Show($"用户 {username} 密码已成功重置为默认值 123456Zjr.", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // HashPassword方法已在上方实现

        private void LogDebug(string message)
        {
            if (base.IsDisposed || debugLog == null) return;
            
            try
            {
                string logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\r\n";
                debugLog.AppendText(logMessage);
                // 滚动到底部
                debugLog.SelectionStart = debugLog.Text.Length;
                debugLog.ScrollToCaret();
            }
            catch (Exception ex)
            {
                // 避免日志记录失败导致主程序崩溃
                Console.WriteLine($"日志记录失败: {ex.Message}");
            }
        }

        private string GetColumnDisplayName(string columnName)
        {
            switch (columnName)
            {
                case "Column1": return "username";
                case "Column2": return "user_type";
                case "Column3": return "email";
                case "Column4": return "audit_status";
                default: return columnName;
            }
        }



        private bool HasEventHandler(object obj, string eventName, string handlerName)
        {
            // 简单的事件处理器检查，实际应用中可能需要更复杂的反射逻辑
            return false; // 简化处理，总是返回false以确保事件被绑定
        }

        private void debugLog_TextChanged(object sender, EventArgs e)
        {

        }

        private void button3_Click_1(object sender, EventArgs e)
        {

        }

        private void dataGridView1_CellContentClick_1(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void button6_Click(object sender, EventArgs e)
        {
            safe_access frm = new safe_access(_currentUser);
            frm.ShowDialog();
        }

        private void button7_Click(object sender, EventArgs e)
        {
            anquancelue frm = new anquancelue ();
            frm.ShowDialog();
        }
    }
}