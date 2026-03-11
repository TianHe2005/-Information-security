using System;
using System.Collections.Generic;
using System.Data.Odbc;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;

namespace 服务器
{
   
    public partial class Form1 : Form
    {
        // 数据库相关常量
        private const string ConnectionString = @"Driver={ODBC Driver 17 for SQL Server};Server=localhost;Database=UserDB;Uid=sa;Pwd=200411;";

        // 网络通信相关变量
        private TcpListener serverListener;
        private Thread listenThread;
        private bool isListening = false;
        private const int ListenPort = 8889; // 监听端口
        
        // 临时存储注册挑战的N和R值和时间戳（N值，R值，时间戳）
        private static readonly object _cacheLock = new object(); // 缓存线程安全锁
        private static Dictionary<string, Tuple<int, string, long>> registrationChallengeCache = new Dictionary<string, Tuple<int, string, long>>();
        // 注册挑战缓存过期时间（毫秒）
        private const int ChallengeExpiryTime = 300000; // 5分钟

        public Form1()
        {
            InitializeComponent();
            CheckForIllegalCrossThreadCalls = false; // 允许跨线程访问UI
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                // 启动服务器监听客户端
                StartServerListening();
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"初始化失败：{ex.Message}\n");
            }
        }

        #region 服务器监听与通信
        // 启动服务器监听
        private void StartServerListening()
        {
            richTextBox1.AppendText("\n===== 服务器通信 =====\n");
            try
            {
                // 监听所有可用IP的8889端口
                serverListener = new TcpListener(IPAddress.Any, ListenPort);
                serverListener.Start();
                isListening = true;

                richTextBox1.AppendText("服务器已启动，正在监听 " + ListenPort + " 端口...\n");
                richTextBox1.AppendText("等待客户端连接...\n");

                // 开启独立线程监听客户端连接（避免阻塞UI）
                listenThread = new Thread(ListenForClients);
                listenThread.IsBackground = true;
                listenThread.Start();
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"服务器启动失败：{ex.Message}\n");
            }
        }

        // 监听客户端连接
        private void ListenForClients()
        {
            while (isListening)
            {
                try
                {
                    // 阻塞等待客户端连接
                    TcpClient client = serverListener.AcceptTcpClient();
                    string clientIp = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();
                    richTextBox1.AppendText($"客户端 {clientIp} 已连接\n");

                    // 为每个客户端开启独立线程处理通信
                    Thread clientThread = new Thread(HandleClientCommunication);
                    clientThread.IsBackground = true;
                    clientThread.Start(client);
                }
                catch (Exception ex)
                {
                    if (isListening) // 非主动停止时显示错误
                    {
                        richTextBox1.AppendText($"监听错误：{ex.Message}\n");
                    }
                }
            }
        }

        // 处理与客户端的通信（核心优化：按行读取消息，解决边界问题）
        private void HandleClientCommunication(object clientObj)
        {
            TcpClient client = (TcpClient)clientObj;
            string clientIp = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();
            NetworkStream stream = null;
            StreamReader reader = null; // 按行读取消息，解决边界歧义

            try
            {
                stream = client.GetStream();
                // 设置合理的超时
                stream.ReadTimeout = 30000; // 30秒读取超时
                stream.WriteTimeout = 8000;  // 8秒写入超时
                client.ReceiveTimeout = 35000;
                client.SendTimeout = 10000;

                // 初始化按行读取器（自动识别\n结束符）
                reader = new StreamReader(stream, Encoding.UTF8);
                string completeMessage;

                // 持续接收客户端消息（按行读取，确保完整）
                while (isListening && client.Connected)
                {
                    try
                    {
                        // 阻塞读取一行（直到收到\n或超时），直接获取完整消息
                        completeMessage = reader.ReadLine();
                        if (string.IsNullOrEmpty(completeMessage))
                        {
                            richTextBox1.AppendText($"客户端 {clientIp} 断开连接（空消息）\n");
                            break;
                        }

                        richTextBox1.AppendText($"收到来自 {clientIp} 的完整消息：{completeMessage.Trim()}\n");

                        // 解析消息
                        Dictionary<string, string> msgDict = ParseClientMessage(completeMessage);

                        // 处理不同类型的操作
                        if (msgDict.ContainsKey("操作"))
                        {
                            string operation = msgDict["操作"];
                            UpdateStatus(operation);

                            // 处理注册
                            if (operation == "注册")
                            {
                                // 验证必要参数
                                if (msgDict.ContainsKey("ID") && msgDict.ContainsKey("密码") &&
                                    msgDict.ContainsKey("用户类型") && msgDict.ContainsKey("邮箱") &&
                                    msgDict.ContainsKey("challengeN") && 
                                    msgDict.ContainsKey("rValue") )
                                {
                                    string id = msgDict["ID"];
                                    string receivedHash = msgDict["密码"];
                                    string userType = msgDict["用户类型"];
                                    string email = msgDict["邮箱"];
                                    string tempId = msgDict.ContainsKey("临时ID") ? msgDict["临时ID"] : "";

                                    // 检查用户是否已存在
                                    if (IsUserExists(id))
                                    {
                                        string reply2 = "注册失败：用户ID已存在;\n";
                                        SendReply(stream, reply2);
                                        continue;
                                    }

                                    // 从注册挑战缓存中获取客户端使用的N和R值
                                    int nValue = int.Parse(msgDict["challengeN"]);
                                    string rValue = msgDict["rValue"];

                                    // 清理过期的挑战缓存
                                    CleanupExpiredChallenges();

                                    // 尝试从缓存中获取N和R值（加锁）
                                    if (!string.IsNullOrEmpty(tempId))
                                    {
                                        Tuple<int, string, long> cachedData;
                                        lock (_cacheLock)
                                        {
                                            registrationChallengeCache.TryGetValue(tempId, out cachedData);
                                        }
                                        if (cachedData != null)
                                        {
                                            nValue = cachedData.Item1;
                                            rValue = cachedData.Item2;
                                            // 从缓存中移除已使用的挑战值（加锁）
                                            lock (_cacheLock)
                                            {
                                                registrationChallengeCache.Remove(tempId);
                                            }
                                            richTextBox1.AppendText($"使用注册挑战缓存的N和R值 - 临时ID: {tempId}, N: {nValue}, R: {rValue}\n");
                                        }
                                        else
                                        {
                                            richTextBox1.AppendText($"未找到注册挑战缓存，为注册生成新的N和R值 - ID: {id}, N: {nValue}, R: {rValue}\n");
                                        }
                                    }
                                    else
                                    {
                                        richTextBox1.AppendText($"未提供临时ID，为注册生成新的N和R值 - ID: {id}, N: {nValue}, R: {rValue}\n");
                                    }
                                    // 保存注册信息到数据库
                                    SaveRegistrationToDB(id, receivedHash, "", userType, email, nValue, rValue);

                                    // 回复客户端
                                    string reply = "注册请求已接收，等待审核;\n";
                                    SendReply(stream, reply);
                                    richTextBox1.AppendText($"注册成功 - ID: {id} 已保存客户端提供的哈希值\n");
                                }
                                else
                                {
                                    SendReply(stream, "注册失败：参数不完整，需要ID、密码、用户类型、邮箱、challengeN和rValue;\n");
                                }
                            }
                            // 处理请求注册挑战
                            else if (operation == "请求注册挑战")
                            {
                                // 生成唯一临时ID（使用Guid确保不重复）
                                string tempId = "temp_" + Guid.NewGuid().ToString("N");

                                // 生成N和R值（N=32，R=8位随机字符串）
                                int nValue = 32;
                                string rValue = GenerateRandomString(8);

                                // 清理过期的挑战缓存
                                CleanupExpiredChallenges();

                                // 保存N和R值到临时缓存（加锁）
                                lock (_cacheLock)
                                {
                                    registrationChallengeCache[tempId] = new Tuple<int, string, long>(nValue, rValue, DateTime.Now.Ticks);
                                }

                                // 记录日志
                                richTextBox1.AppendText($"生成注册挑战 - 临时ID: {tempId}, N: {nValue}, R: {rValue}\n");

                                // 返回N和R值给客户端（加结束符）
                                string reply = $"注册挑战:{nValue};R:{rValue};临时ID:{tempId};\n";
                                richTextBox1.AppendText($"准备发送注册挑战响应: {reply.Trim()}\n");
                                SendReply(stream, reply);
                                richTextBox1.AppendText($"已发送注册挑战响应 - 临时ID: {tempId}\n");
                            }
                            else if (operation == "请求重置密码挑战")
                            {
                                // 生成唯一临时ID（使用Guid确保不重复）
                                string tempId = "temp_" + Guid.NewGuid().ToString("N");

                                // 生成N和R值（N=32，R=8位随机字符串）
                                int nValue = 32;
                                string rValue = GenerateRandomString(8);

                                // 清理过期的挑战缓存
                                CleanupExpiredChallenges();

                                // 保存N和R值到临时缓存（加锁）
                                lock (_cacheLock)
                                {
                                    registrationChallengeCache[tempId] = new Tuple<int, string, long>(nValue, rValue, DateTime.Now.Ticks);
                                }

                                // 记录日志
                                richTextBox1.AppendText($"生成重置密码挑战 - 临时ID: {tempId}, N: {nValue}, R: {rValue}\n");

                                // 返回N和R值给客户端（加结束符）
                                string reply = $"重置密码挑战:{nValue};R:{rValue};临时ID:{tempId};\n";
                                richTextBox1.AppendText($"准备发送重置密码挑战响应: {reply.Trim()}\n");
                                SendReply(stream, reply);
                                richTextBox1.AppendText($"已发送重置密码挑战响应 - 临时ID: {tempId}\n");
                            }
                            else if (operation == "请求修改密码挑战")
                            {
                                // 生成唯一临时ID（使用Guid确保不重复）
                                string tempId = "temp_" + Guid.NewGuid().ToString("N");

                                // 生成N和R值（N=32，R=8位随机字符串）
                                int nValue = 32;
                                string rValue = GenerateRandomString(8);

                                // 清理过期的挑战缓存
                                CleanupExpiredChallenges();

                                // 保存N和R值到临时缓存（加锁）
                                lock (_cacheLock)
                                {
                                    registrationChallengeCache[tempId] = new Tuple<int, string, long>(nValue, rValue, DateTime.Now.Ticks);
                                }

                                // 记录日志
                                richTextBox1.AppendText($"生成修改密码挑战 - N: {nValue}, R: {rValue}\n");

                                // 返回N和R值给客户端（加结束符）
                                string reply = $"修改密码挑战:{nValue};R:{rValue};\n";
                                richTextBox1.AppendText($"准备发送修改密码挑战响应: {reply.Trim()}\n");
                                SendReply(stream, reply);
                                richTextBox1.AppendText($"已发送修改密码挑战响应 \n");
                            }
                            else if (operation == "请求忘记密码挑战")
                            {
                                // 生成唯一临时ID（使用Guid确保不重复）
                                string tempId = "temp_" + Guid.NewGuid().ToString("N");

                                // 生成N和R值（N=32，R=8位随机字符串）
                                int nValue = 32;
                                string rValue = GenerateRandomString(8);

                                // 清理过期的挑战缓存
                                CleanupExpiredChallenges();

                                // 保存N和R值到临时缓存（加锁）
                                lock (_cacheLock)
                                {
                                    registrationChallengeCache[tempId] = new Tuple<int, string, long>(nValue, rValue, DateTime.Now.Ticks);
                                }

                                // 记录日志
                                richTextBox1.AppendText($"生成忘记密码挑战 -  N: {nValue}, R: {rValue}\n");

                                // 返回N和R值给客户端（加结束符）
                                string reply = $"忘记密码挑战:{nValue};R:{rValue};\n";
                                richTextBox1.AppendText($"准备发送忘记密码挑战响应: {reply.Trim()}\n");
                                SendReply(stream, reply);
                                richTextBox1.AppendText($"已发送忘记密码挑战响应 \n");
                            }
                            // 处理请求登录挑战（核心优化：增加审核状态校验）
                            else if (operation == "请求登录挑战")
                            {
                                if (msgDict.ContainsKey("ID"))
                                {
                                    string id = msgDict["ID"];

                                    // 获取用户的N、R值和审核状态
                                    using (OdbcConnection conn = new OdbcConnection(ConnectionString))
                                    {
                                        conn.Open();
                                        string query = "SELECT N, R, audit_status FROM UserInfo WHERE username = ?";
                                        using (OdbcCommand cmd = new OdbcCommand(query, conn))
                                        {
                                            cmd.Parameters.AddWithValue("@p1", id);
                                            using (OdbcDataReader readerDb = cmd.ExecuteReader())
                                            {
                                                if (readerDb.Read())
                                                {
                                                    string auditStatus = readerDb["audit_status"].ToString();
                                                    // 校验审核状态
                                                    if (auditStatus != "已审核")
                                                    {
                                                        SendReply(stream, "登录挑战:错误 - 账号未审核;\n");
                                                        richTextBox1.AppendText($"登录挑战失败 - 用户 {id}: 账号未审核\n");
                                                        continue;
                                                    }

                                                    int nValue = Convert.ToInt32(readerDb["N"]);
                                                    string rValue = readerDb["R"].ToString();

                                                    // 发送登录挑战给客户端（加结束符）
                                                    string reply = $"登录挑战:{nValue};R:{rValue};\n";
                                                    richTextBox1.AppendText($"已发送登录挑战给客户端 - ID: {id}, N: {nValue}, R: {rValue}\n");
                                                    SendReply(stream, reply);
                                                }
                                                else
                                                {
                                                    // 用户不存在，发送失败结果
                                                    SendReply(stream, "登录挑战:错误 - 用户不存在;\n");
                                                    richTextBox1.AppendText($"登录挑战失败 - 用户 {id}: 用户不存在\n");
                                                }
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    SendReply(stream, "登录挑战:错误 - 参数不完整;\n");
                                }
                            }
                            // 处理登录请求
                            else if (operation == "登录")
                            {
                                SendReply(stream, "登录挑战:错误 - 请先请求登录挑战;\n");
                            }
                            // 处理认证响应
                            else if (operation == "认证响应")
                            {
                                if (msgDict.ContainsKey("ID") && msgDict.ContainsKey("H") && msgDict.ContainsKey("N"))
                                {
                                    string id = msgDict["ID"];
                                    string clientH = msgDict["H"];
                                    int clientN = Convert.ToInt32(msgDict["N"]);

                                    // 验证认证响应
                                    string plainPassword = msgDict["密码"];
                                    string loginResult = HandleLoginAuthentication(id, clientH, clientN, plainPassword);
                                    SendReply(stream, loginResult + ";\n");
                                }
                                else
                                {
                                    string missingFields = "";
                                    if (!msgDict.ContainsKey("ID")) missingFields += "ID, ";
                                    if (!msgDict.ContainsKey("H")) missingFields += "H, ";
                                    if (!msgDict.ContainsKey("N")) missingFields += "N, ";
                                    SendReply(stream, $"登录结果:参数不完整（缺少{missingFields}）;\n");
                                }
                            }
                            // 处理请求新挑战（N值重置时请求新R值）
                            else if (operation == "请求新挑战")
                            {
                                if (msgDict.ContainsKey("ID"))
                                {
                                    string id = msgDict["ID"];

                                    using (OdbcConnection conn = new OdbcConnection(ConnectionString))
                                    {
                                        conn.Open();
                                        string query = "SELECT username FROM UserInfo WHERE username = ?";
                                        using (OdbcCommand cmd = new OdbcCommand(query, conn))
                                        {
                                            cmd.Parameters.AddWithValue("?", id);
                                            OdbcDataReader dbReader = cmd.ExecuteReader();
                                            
                                            if (dbReader.Read())
                                            {
                                                // 生成新的N和R值（N=32，R=8位随机字符串）
                                                int newNValue = 32;
                                                string newRValue = GenerateRandomString(8);
                                                
                                                // 更新用户的N和R值
                                                string updateQuery = "UPDATE UserInfo SET N = ?, R = ? WHERE username = ?";
                                                using (OdbcCommand updateCmd = new OdbcCommand(updateQuery, conn))
                                                {
                                                    updateCmd.Parameters.AddWithValue("?", newNValue);
                                                    updateCmd.Parameters.AddWithValue("?", newRValue);
                                                    updateCmd.Parameters.AddWithValue("?", id);
                                                    updateCmd.ExecuteNonQuery();
                                                }
                                                
                                                // 返回新的N和R值给客户端
                                                string reply = $"认证挑战:{newNValue};R:{newRValue};\n";
                                                SendReply(stream, reply);
                                                richTextBox1.AppendText($"已发送新挑战给客户端 - ID: {id}, N: {newNValue}, R: {newRValue}\n");
                                            }
                                            else
                                            {
                                                // 用户不存在
                                                SendReply(stream, "认证挑战:错误 - 用户不存在;\n");
                                                richTextBox1.AppendText($"请求新挑战失败 - 用户 {id}: 用户不存在\n");
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    SendReply(stream, "认证挑战:错误 - 参数不完整;\n");
                                }
                            }
                            // 处理检查ID
                            else if (operation == "检查ID")
                            {
                                if (msgDict.ContainsKey("ID"))
                                {
                                    string id = msgDict["ID"];
                                    var (isUnique, nValue, rValue) = CheckIdUnique(id);

                                    if (isUnique)
                                    {
                                        // 清理过期的挑战缓存
                                        CleanupExpiredChallenges();

                                        // 保存N和R值到临时缓存（加锁）
                                        lock (_cacheLock)
                                        {
                                            registrationChallengeCache[id] = new Tuple<int, string, long>(nValue, rValue, DateTime.Now.Ticks);
                                        }
                                        richTextBox1.AppendText($"保存检查ID时的N、R值 - ID: {id}, N: {nValue}, R: {rValue}\n");

                                        // 后端处理N、R值，不返回给客户端
                                        string reply = "ID检查结果:唯一;\n";
                                        SendReply(stream, reply);
                                        richTextBox1.AppendText($"ID检查完成 - ID: {id} 可用，N、R值已在后端处理\n");
                                    }
                                    else
                                    {
                                        string reply = "ID检查结果:已存在;\n";
                                        SendReply(stream, reply);
                                        richTextBox1.AppendText($"ID检查完成 - ID: {id} 已存在\n");
                                    }
                                }
                                else
                                {
                                    SendReply(stream, "ID检查失败：缺少ID参数;\n");
                                }
                            }
                            // 处理注册确认
                            else if (operation == "注册确认")
                            {
                                if (msgDict.ContainsKey("ID") && msgDict.ContainsKey("密码哈希") && msgDict.ContainsKey("原始密码") &&
                                    msgDict.ContainsKey("用户类型") && msgDict.ContainsKey("邮箱"))
                                {
                                    string id = msgDict["ID"];
                                    string receivedHash = msgDict["密码哈希"];
                                    string originalPassword = msgDict["原始密码"];
                                    string userType = msgDict["用户类型"];
                                    string email = msgDict["邮箱"];
                                    // 获取存储的N和R值
                                    var (nValue, rValue) = GetStoredNRValues(id);

                                    if (nValue == 0 || string.IsNullOrEmpty(rValue))
                                    {
                                        SendReply(stream, "注册确认失败：未找到对应的N、R值，请先检查ID;\n");
                                        richTextBox1.AppendText($"注册确认失败 - ID: {id} 未找到N、R值\n");
                                    }
                                    else
                                    {
                                        // 验证客户端发送的哈希是否正确
                                        bool isHashValid = VerifyHashedPasswordNPlus1(receivedHash, id, originalPassword, nValue);

                                        if (isHashValid)
                                        {
                                            // 保存N、R值和哈希结果到数据库
                                            SaveRegistrationToDB(id, receivedHash, "", userType, email, nValue, rValue);
                                            SendReply(stream, "注册确认成功;\n");
                                            richTextBox1.AppendText($"注册确认成功 - ID: {id} 已保存N、R值和哈希结果\n");
                                        }
                                        else
                                        {
                                            SendReply(stream, "注册确认失败：哈希验证失败;\n");
                                            richTextBox1.AppendText($"注册确认失败 - ID: {id} 哈希验证失败\n");
                                        }
                                    }
                                }
                                else
                                {
                                    SendReply(stream, "注册确认失败：参数不完整;\n");
                                }
                            }
                            // 处理重置密码
                            else if (operation == "重置密码")
                            {
                                if (msgDict.ContainsKey("ID") && msgDict.ContainsKey("密码哈希") && msgDict.ContainsKey("原始密码"))
                                {
                                    string id = msgDict["ID"];
                                    string receivedHash = msgDict["密码哈希"];
                                    string originalPassword = msgDict["原始密码"];
                                    string userType = msgDict["用户类型"];
                                    string email = msgDict["邮箱"];
                                    // 获取存储的N和R值
                                    var (nValue, rValue) = GetStoredNRValues(id);

                                    if (nValue == 0 || string.IsNullOrEmpty(rValue))
                                    {
                                        SendReply(stream, "重置密码失败：未找到对应的N、R值;\n");
                                        richTextBox1.AppendText($"重置密码失败 - ID: {id} 未找到N、R值\n");
                                    }
                                    else
                                    {
                                        // 验证客户端发送的哈希是否正确
                                        bool isHashValid = VerifyHashedPasswordNPlus1(receivedHash, id, originalPassword, nValue);

                                        if (isHashValid)
                                        {
                                            // 保存新的哈希、N、R到数据库
                                    SaveRegistrationToDB(id, receivedHash, "", userType, email, nValue, rValue);
                                    SendReply(stream, "重置密码成功;\n");
                                    richTextBox1.AppendText($"重置密码成功 - ID: {id} 已保存新的N、R值和哈希结果\n");
                                        }
                                        else
                                        {
                                            SendReply(stream, "重置密码失败：哈希验证失败;\n");
                                            richTextBox1.AppendText($"重置密码失败 - ID: {id} 哈希验证失败\n");
                                        }
                                    }
                                }
                                else
                                {
                                    SendReply(stream, "重置密码失败：参数不完整;\n");
                                }
                            }
                            // 处理认证初始化
                            else if (operation == "认证初始化")
                            {
                                if (msgDict.ContainsKey("ID"))
                                {
                                    string id = msgDict["ID"];

                                    // 生成新的N、R值
                                    int nValue = 32;
                                    string rValue = GenerateRandomString(8);
                                    int hashIterations = nValue + 1; // N+1次哈希

                                    // 保存N、R值到数据库
                                    bool saveSuccess = SaveNRToDB(id, nValue, rValue);

                                    if (saveSuccess)
                                    {
                                        // 返回N、R值给客户端（加结束符）
                                        string response = $"N:{nValue},R:{rValue};\n";
                                        SendReply(stream, response);
                                        richTextBox1.AppendText($"认证初始化成功 - ID: {id}, N: {nValue}, R: {rValue}\n");
                                    }
                                    else
                                    {
                                        SendReply(stream, "认证初始化失败：数据库保存失败;\n");
                                        richTextBox1.AppendText($"认证初始化失败 - ID: {id} 数据库保存失败\n");
                                    }
                                }
                                else
                                {
                                    SendReply(stream, "认证初始化失败：缺少ID参数;\n");
                                }
                            }
                            // 处理认证确认
                            else if (operation == "认证确认")
                            {
                                if (msgDict.ContainsKey("ID") && msgDict.ContainsKey("密码哈希") && msgDict.ContainsKey("原始密码"))
                                {
                                    string id = msgDict["ID"];
                                    string receivedHash = msgDict["密码哈希"];
                                    string originalPassword = msgDict["原始密码"];

                                    // 获取存储的N和R值
                                    var (nValue, rValue) = GetStoredNRValues(id);

                                    if (nValue == 0 || string.IsNullOrEmpty(rValue))
                                    {
                                        SendReply(stream, "认证确认失败：未找到对应的N、R值;\n");
                                        richTextBox1.AppendText($"认证确认失败 - ID: {id} 未找到N、R值\n");
                                    }
                                    else
                                    {
                                        // 验证客户端发送的哈希值
                                        bool isHashValid = VerifyAuthenticationHash(receivedHash, originalPassword + rValue, nValue);

                                        if (isHashValid)
                                        {
                                            SendReply(stream, "认证成功;\n");
                                            richTextBox1.AppendText($"认证确认成功 - ID: {id} 验证通过\n");
                                        }
                                        else
                                        {
                                            SendReply(stream, "认证确认失败：哈希验证失败;\n");
                                            richTextBox1.AppendText($"认证确认失败 - ID: {id} 哈希验证失败\n");
                                        }
                                    }
                                }
                                else
                                {
                                    SendReply(stream, "认证确认失败：参数不完整;\n");
                                }
                            }
                            else
                            {
                                richTextBox1.AppendText($"收到未知操作类型: {operation}\n");
                                SendReply(stream, "未知操作类型;\n");
                            }
                        }
                        // 处理旧格式消息
                        else if (msgDict.ContainsKey("操作类型"))
                        {
                            richTextBox1.AppendText($"收到旧格式消息，尝试兼容处理\n");
                            string operationType = msgDict["操作类型"];

                            // 创建新的字典结构以兼容现有处理逻辑
                            Dictionary<string, string> newMsgDict = new Dictionary<string, string>();
                            newMsgDict["操作"] = operationType;

                            // 转换字段名
                            if (msgDict.ContainsKey("用户名"))
                                newMsgDict["ID"] = msgDict["用户名"];
                            if (msgDict.ContainsKey("密码"))
                                newMsgDict["密码"] = msgDict["密码"];
                            if (msgDict.ContainsKey("用户类型"))
                                newMsgDict["用户类型"] = msgDict["用户类型"];
                            if (msgDict.ContainsKey("邮箱"))
                                newMsgDict["邮箱"] = msgDict["邮箱"];
                            if (msgDict.ContainsKey("密码哈希"))
                                newMsgDict["密码哈希"] = msgDict["密码哈希"];
                            if (msgDict.ContainsKey("原始密码"))
                                newMsgDict["原始密码"] = msgDict["原始密码"];

                            // 处理登录请求（旧格式）
                            if (operationType == "登录" && newMsgDict.ContainsKey("ID") && newMsgDict.ContainsKey("密码"))
                            {
                                string id = newMsgDict["ID"];
                                string loginResult = HandleLoginWithNR(newMsgDict, 0, "", false);
                                SendReply(stream, loginResult + ";\n");
                                richTextBox1.AppendText($"已发送登录结果给客户端（旧格式） - ID: {id}\n");
                            }
                            // 处理登录请求（旧格式-用户名）
                            else if (operationType == "登录" && newMsgDict.ContainsKey("用户名") && newMsgDict.ContainsKey("密码"))
                            {
                                string id = newMsgDict["用户名"];
                                string loginResult = HandleLoginWithNR(newMsgDict, 0, "", false);
                                SendReply(stream, loginResult + ";\n");
                                richTextBox1.AppendText($"已发送登录结果给客户端（旧格式-用户名） - ID: {id}\n");
                            }
                            // 处理注册确认请求（旧格式）
                            else if (operationType == "注册确认" &&
                                     newMsgDict.ContainsKey("ID") &&
                                     newMsgDict.ContainsKey("密码哈希") &&
                                     newMsgDict.ContainsKey("原始密码") &&
                                     msgDict.ContainsKey("用户类型") &&
                                     msgDict.ContainsKey("邮箱"))
                            {
                                string id = newMsgDict["ID"];
                                string receivedHash = newMsgDict["密码哈希"];
                                string originalPassword = newMsgDict["原始密码"];
                                string userType = msgDict["用户类型"];
                                string email = msgDict["邮箱"];

                                // 获取存储的N和R值
                                var (nValue, rValue) = GetStoredNRValues(id);

                                if (nValue == 0 || string.IsNullOrEmpty(rValue))
                                {
                                    SendReply(stream, "注册确认失败：未找到对应的N、R值，请先检查ID;\n");
                                    richTextBox1.AppendText($"注册确认失败 - ID: {id} 未找到N、R值\n");
                                }
                                else
                                {
                                    // 验证客户端发送的哈希是否正确
                                    bool isHashValid = VerifyHashedPasswordNPlus1(receivedHash, id, originalPassword, nValue);

                                    if (isHashValid)
                                    {
                                        // 保存N、R值和哈希结果到数据库
                                SaveRegistrationToDB(id, receivedHash, "", userType, email, nValue, rValue);
                                SendReply(stream, "注册确认成功;\n");
                                richTextBox1.AppendText($"注册确认成功 - ID: {id} 已保存N、R值和哈希结果\n");
                                    }
                                    else
                                    {
                                        SendReply(stream, "注册确认失败：哈希验证失败;\n");
                                        richTextBox1.AppendText($"注册确认失败 - ID: {id} 哈希验证失败\n");
                                    }
                                }
                            }
                            // 处理ID检查请求（旧格式）
                            else if (operationType == "检查ID" && newMsgDict.ContainsKey("ID"))
                            {
                                string id = newMsgDict["ID"];
                                var (isUnique, nValue, rValue) = CheckIdUnique(id);

                                if (isUnique)
                                {
                                    // 清理过期的挑战缓存
                                    CleanupExpiredChallenges();

                                    // 保存N和R值到临时缓存（加锁）
                                    lock (_cacheLock)
                                    {
                                        registrationChallengeCache[id] = new Tuple<int, string, long>(nValue, rValue, DateTime.Now.Ticks);
                                    }
                                    richTextBox1.AppendText($"保存检查ID时的N、R值 - ID: {id}, N: {nValue}, R: {rValue}\n");

                                    // 返回结果（旧格式）
                                    string reply = $"ID检查结果:唯一;N:{nValue};R:{rValue};临时ID:{id};\n";
                                    SendReply(stream, reply);
                                    richTextBox1.AppendText($"ID检查完成 - ID: {id} 可用\n");
                                }
                                else
                                {
                                    string reply = "ID检查结果:已存在;\n";
                                    SendReply(stream, reply);
                                    richTextBox1.AppendText($"ID检查完成 - ID: {id} 已存在\n");
                                }
                            }
                            // 处理注册请求（统一格式）
                            else if (operationType == "注册" &&
                                     newMsgDict.ContainsKey("ID") &&
                                     newMsgDict.ContainsKey("密码") &&
                                     newMsgDict.ContainsKey("用户类型") &&
                                     newMsgDict.ContainsKey("邮箱") &&
                                     newMsgDict.ContainsKey("challengeN") &&
                                     newMsgDict.ContainsKey("rValue"))
                            {
                                string id = newMsgDict["ID"];
                                string receivedHash = newMsgDict["密码"];
                                string userType = newMsgDict["用户类型"];
                                string email = newMsgDict["邮箱"];
                                int nValue = int.Parse(newMsgDict["challengeN"]);
                                string rValue = newMsgDict["rValue"];
                                UpdateStatus($"收到注册请求 - ID: {id}, N: {nValue}, R: {rValue}");
                                
                                if (IsUserExists(id))
                                {
                                    SendReply(stream, "注册失败：用户ID已存在;\n");
                                    continue;
                                }

                                // 保存注册信息到数据库
                                SaveRegistrationToDB(id, receivedHash, receivedHash, userType, email, nValue, rValue);

                                SendReply(stream, "注册请求已接收，等待审核;\n");
                            }
                            else
                            {
                                SendReply(stream, "不支持的消息格式或参数不完整;\n");
                            }
                        }
                        else
                        {
                            SendReply(stream, "无法解析的消息格式;\n");
                        }
                    }
                    catch (Exception ex)
                    {
                        richTextBox1.AppendText($"处理消息时发生异常: {ex.Message}\n");
                        SendReply(stream, "服务器处理请求时发生错误;\n");
                    }
                }
            }
            catch (TimeoutException)
            {
                richTextBox1.AppendText($"与 {clientIp} 的读取操作超时\n");
            }
            catch (IOException ex)
            {
                // 检查是否是连接关闭导致的异常
                if (ex.InnerException is SocketException socketEx &&
                    (socketEx.SocketErrorCode == SocketError.ConnectionReset ||
                     socketEx.SocketErrorCode == SocketError.Disconnecting))
                {
                    richTextBox1.AppendText($"客户端 {clientIp} 主动断开连接: {socketEx.Message}\n");
                }
                else
                {
                    richTextBox1.AppendText($"与 {clientIp} 通信错误：{ex.Message}\n");
                }
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"与 {clientIp} 通信异常：{ex.Message}\n");
            }
            finally
            {
                // 关键：及时释放所有资源，避免泄漏
                reader?.Dispose();
                stream?.Dispose();
                client?.Close();
                richTextBox1.AppendText($"客户端 {clientIp} 连接已释放\n");
            }
        }

        // 更新状态日志
        private void UpdateStatus(string message)
        {
            string timestampedMessage = $"[{DateTime.Now:HH:mm:ss}] {message}";
            Console.WriteLine(timestampedMessage);
        }

        // 解析客户端消息（优化：忽略空片段，去重键）
        private Dictionary<string, string> ParseClientMessage(string message)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>();
            string[] parts = message.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string[] keyValue = part.Split(new[] { ':' }, 2);
                if (keyValue.Length == 2)
                {
                    string key = keyValue[0].Trim();
                    string value = keyValue[1].Trim();
                    if (!dict.ContainsKey(key))
                        dict[key] = value;
                }
            }
            return dict;
        }

        // 从数据库查询用户审核状态
        private string GetAuditStatusFromDB(string id)
        {
            string status = "未审核";
            string sql = "SELECT audit_status FROM UserInfo WHERE username = ?";
            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", id);
                        OdbcDataReader reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            status = reader["audit_status"].ToString();
                        }
                        reader.Close();
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"查询审核状态失败：{ex.Message}\n");
                }
            }
            return status;
        }

        // 验证密码哈希
        private bool VerifyPasswordHash(string id, string inputPw)
        {
            string storedHash = "";
            string sql = "SELECT password_hash FROM UserInfo WHERE username = ?";
            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", id);
                        OdbcDataReader reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            storedHash = reader["password_hash"].ToString();
                        }
                        reader.Close();
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"查询密码哈希失败：{ex.Message}\n");
                    return false;
                }
            }
            if (string.IsNullOrEmpty(storedHash))
            {
                return false;
            }
            return VerifyHashedPasswordNPlus1(storedHash, id, inputPw, 32);
        }

        // 检查用户是否存在
        private bool IsUserExists(string id)
        {
            string sql = "SELECT COUNT(*) FROM UserInfo WHERE username = ?";
            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", id);
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        return count > 0;
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"检查用户是否存在失败：{ex.Message}\n");
                    return false;
                }
            }
        }
        #endregion

        #region 数据库操作
        // 计算SHA-256哈希
        private string ComputeSHA256Hash(string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    sb.Append(hashBytes[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        // 存储注册信息到数据库
        private void SaveRegistrationToDB(string id, string hashedPw, string pw, string userType, string email, int nValue, string rValue)
        {
            string passwordHash = hashedPw;
            
            string insertSql = @"INSERT INTO UserInfo 
                         (username, password_hash, password, user_type, email, audit_status, register_time, N, R) 
                         VALUES (?, ?, ?, ?, ?, '未审核', CONVERT(varchar(16), GETDATE(), 120), ?, ?)";

            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@p1", id);
                            // 为password_hash参数明确指定类型和长度，避免截断
                            OdbcParameter hashParam = cmd.Parameters.Add("@p2", OdbcType.VarChar, 128);
                            hashParam.Value = passwordHash;
                            cmd.Parameters.AddWithValue("@p3", ""); // password字段为空
                            cmd.Parameters.AddWithValue("@p4", userType);
                            cmd.Parameters.AddWithValue("@p5", email);
                        cmd.Parameters.AddWithValue("@p6", nValue.ToString());
                        cmd.Parameters.AddWithValue("@p7", rValue);
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"数据库存储失败：{ex.Message}\n");
                    return;
                }
            }
            
            richTextBox1.AppendText($"注册信息已保存到数据库：ID={id}, 审核态=未审核, N={nValue}, R={rValue}\n");
        }
        #endregion

        // 清理过期的注册挑战缓存（线程安全）
        private void CleanupExpiredChallenges()
        {
            lock (_cacheLock)
            {
                long currentTicks = DateTime.Now.Ticks;
                long expiryTicks = (long)ChallengeExpiryTime * 10000; // 转换为ticks（1ms=10000ticks）

                List<string> keysToRemove = new List<string>();
                foreach (var kvp in registrationChallengeCache)
                {
                    if (currentTicks - kvp.Value.Item3 > expiryTicks)
                    {
                        keysToRemove.Add(kvp.Key);
                    }
                }

                foreach (string key in keysToRemove)
                {
                    registrationChallengeCache.Remove(key);
                    richTextBox1.AppendText($"已清理过期注册挑战 - ID: {key}\n");
                }
            }
        }

        // 窗口关闭时停止服务
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            isListening = false;
            serverListener?.Stop();
            try
            {
                if (listenThread != null && listenThread.IsAlive)
                {
                    listenThread.Join(1000); // 等待线程结束
                }
            }
            catch (Exception)
            {
                // 忽略线程结束异常
            }
        }
       

        // 处理登录验证（带N/R值）
        private string HandleLoginWithNR(Dictionary<string, string> msgDict, int nValue, string rValue, bool needsReset)
        {
            string id = msgDict["ID"];
            string password = msgDict["密码"];
            UpdateStatus(password);
            string clientUserType = msgDict.ContainsKey("用户类型") ? msgDict["用户类型"] : "";

            try
            {
                string sql = "SELECT password_hash, audit_status, user_type FROM UserInfo WHERE username = ?";
                string dbPasswordHash = "";
                string auditStatus = "";
                string dbUserType = "";

                using (OdbcConnection conn = new OdbcConnection(ConnectionString))
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", id);
                        OdbcDataReader reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            dbPasswordHash = reader["password_hash"] != DBNull.Value ? reader["password_hash"].ToString() : "";
                            auditStatus = reader["audit_status"].ToString();
                            dbUserType = reader["user_type"].ToString();
                        }
                        else
                        {
                            richTextBox1.AppendText($"登录失败 - 用户 {id}: 用户不存在\n");
                            return "登录结果:失败";
                        }
                        reader.Close();
                    }
                }

                if (auditStatus == "未审核")
                {
                    richTextBox1.AppendText($"登录失败 - 用户 {id}: 账号未审核\n");
                    return "登录结果:未审核";
                }

                if (!string.IsNullOrEmpty(clientUserType) && !string.Equals(clientUserType, dbUserType, StringComparison.OrdinalIgnoreCase))
                {
                    richTextBox1.AppendText($"登录失败 - 用户 {id}: 用户类型错误\n");
                    return "登录结果:用户类型错误";
                }

                string passwordHash = ComputeSHA256Hash(password);
                UpdateStatus(passwordHash);

                if (!string.IsNullOrEmpty(dbPasswordHash) && passwordHash.Equals(dbPasswordHash, StringComparison.OrdinalIgnoreCase))
                {
                    richTextBox1.AppendText($"登录成功 - 用户 {id}: 类型 {dbUserType}\n");
                    return "登录结果:成功";
                }
                else
                {
                    richTextBox1.AppendText($"登录失败 - 用户 {id}: 密码错误\n");
                    return "登录结果:失败";
                }

            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"登录处理失败：{ex.Message}\n");
                return "登录结果:失败";
            }
        }

        // 从数据库查询用户类型
        private string GetUserTypeFromDB(string id)
        {
            string userType = "普通用户";
            string sql = "SELECT user_type FROM UserInfo WHERE username = ?";

            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", id);
                        OdbcDataReader reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            object userTypeObj = reader["user_type"];
                            if (userTypeObj != null && userTypeObj != DBNull.Value)
                            {
                                userType = userTypeObj.ToString().Trim();
                                if (string.IsNullOrEmpty(userType))
                                {
                                    userType = "普通用户";
                                    richTextBox1.AppendText($"用户 {id}: 数据库中用户类型为空，使用默认值\n");
                                }
                                else
                                {
                                    richTextBox1.AppendText($"用户 {id}: 查询到用户类型 - {userType}\n");
                                }
                            }
                            else
                            {
                                richTextBox1.AppendText($"用户 {id}: 数据库中用户类型为NULL，使用默认值\n");
                            }
                        }
                        else
                        {
                            richTextBox1.AppendText($"用户 {id}: 未查询到用户记录，使用默认用户类型\n");
                        }
                        reader.Close();
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"查询用户类型失败：{ex.Message}\n");
                    userType = "普通用户";
                }
            }
            return userType;
        }

        // 检查ID唯一性并生成N、R值
        private (bool isUnique, int nValue, string rValue) CheckIdUnique(string id)
        {
            bool isUnique = !IsUserExists(id);
            int nValue = 32;
            string rValue = "";

            if (isUnique)
            {
                rValue = GenerateRandomString(8);
            }

            return (isUnique, nValue, rValue);
        }

        // 处理N值递减和重置逻辑
        private (int nValue, string rValue, bool needsReset) ProcessNValueDecrement(string id)
        {
            var (currentNValue, currentRValue) = GetStoredNRValues(id);
            
            int newNValue = currentNValue;
            string newRValue = currentRValue;
            bool needsReset = false;

            newNValue--;

            if (newNValue <= 2)
            {
                newNValue = 32;
                newRValue = GenerateRandomString(8);
                needsReset = true;
                richTextBox1.AppendText($"N值递减到2，执行重置 - ID: {id}, 新N值: {newNValue}, 新R值: {newRValue}\n");
            }
            else
            {
                richTextBox1.AppendText($"N值递减 - ID: {id}, 当前N值: {newNValue}\n");
            }

            bool saveSuccess = SaveNRToDB(id, newNValue, newRValue);
            if (!saveSuccess)
            {
                richTextBox1.AppendText($"保存N、R值失败 - ID: {id}\n");
                return (currentNValue, currentRValue, false);
            }

            return (newNValue, newRValue, needsReset);
        }

        // 生成随机字符串（8位）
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

        // 获取存储的R值
        private string GetStoredRValue(string userId)
        {
            string rValue = "";
            string sql = "SELECT R FROM UserInfo WHERE username = ?";
            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", userId);
                        OdbcDataReader reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            rValue = reader["R"].ToString();
                        }
                        reader.Close();
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"获取R值失败：{ex.Message}\n");
                }
            }
            return rValue;
        }

        // 验证哈希N+1次方
        private bool VerifyHashedPasswordNPlus1(string storedHash, string userId, string inputPassword, int nValue)
        {
            try
            {
                string rValue = GetStoredRValue(userId);
                string combinedInput = inputPassword + rValue;
                string currentHash = ComputeSHA256Hash(combinedInput);
                
                // 执行N+1次哈希计算
                for (int i = 0; i < nValue; i++)
                {
                    currentHash = ComputeSHA256Hash(currentHash);
                }
                
                return storedHash.Equals(currentHash, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"验证哈希N+1次方失败：{ex.Message}\n");
                return false;
            }
        }

        // 验证认证哈希
        private bool VerifyAuthenticationHash(string receivedHash, string passwordPlusR, int nValue)
        {
            try
            {
                string currentHash = passwordPlusR;
                for (int i = 0; i < nValue; i++)
                {
                    currentHash = ComputeSHA256Hash(currentHash);
                }
                
                currentHash = ComputeSHA256Hash(currentHash);
                
                return currentHash.Equals(receivedHash, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"验证认证哈希失败：{ex.Message}\n");
                return false;
            }
        }

        // 处理登录认证
        private string HandleLoginAuthentication(string id, string clientH, int clientN, string plainPassword)
        {
            try
            {
                using (OdbcConnection conn = new OdbcConnection(ConnectionString))
                {
                    conn.Open();

                    string query = "SELECT N, R, password_hash, audit_status, user_type FROM UserInfo WHERE username = ?";
                    using (OdbcCommand cmd = new OdbcCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", id);
                        using (OdbcDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int storedN = Convert.ToInt32(reader["N"]);
                                string storedR = reader["R"].ToString();
                                string storedHash = reader["password_hash"].ToString();
                                string auditStatus = reader["audit_status"].ToString();
                                string userType = reader["user_type"].ToString();

                                if (auditStatus == "未审核")
                                {
                                    return "登录结果:未审核";
                                }
                        
                              if (clientN != storedN)
                                {
                                    richTextBox1.AppendText($"{DateTime.Now}: 登录验证失败 - N值不匹配\n");
                                    return "登录结果:失败";
                                }

                                
                                string currentHash = ComputeSHA256Hash(clientH);
                                richTextBox1.AppendText($"{DateTime.Now}:服务器存储哈希: {{storedHash}}\n");
                               UpdateStatus($"服务器哈希: {currentHash}");
                                bool hashMatch = storedHash.Equals(currentHash, StringComparison.OrdinalIgnoreCase);
                               richTextBox1.AppendText($"{DateTime.Now}: 登录验证详情 - 用户:{id}, 客户端N:{clientN}, 服务器N:{storedN}" +
                                  $"\n客户端H: {clientH}\n服务器存储哈希: {currentHash}\n");
                                richTextBox1.AppendText($"{DateTime.Now}: 哈希比较结果: {hashMatch}\n");
                                if (hashMatch)
                                {
                                    int newN = storedN - 1;
                                    string newR = storedR;
                                    bool needsReset = false;
                                    string newPasswordHash = clientH;

                                    if (newN <= 2)
                                     {
                                        newN = 32;
                                        newR = GenerateRandomString(8);
                                        needsReset = true;

                                        // 然后进行新的N+1次哈希计算
                                        string inputForReset = plainPassword + newR;
                                        newPasswordHash = ComputeSHA256Hash(inputForReset);
                                        
                                        // 进行N次额外的哈希计算（总共N+1次）
                                        for (int i = 0; i < newN; i++)
                                        {
                                            newPasswordHash = ComputeSHA256Hash(newPasswordHash);
                                        }
                                    }
                                    // 数据库更新逻辑（修复ODBC参数绑定问题）
                                    string updateQuery = "UPDATE UserInfo SET N = ?, R = ?, password_hash = ? WHERE username = ?";
                                    using (OdbcCommand updateCmd = new OdbcCommand(updateQuery, conn))
                                    {
                                        // 关键：ODBC仅按位置绑定，必须与SQL中的?顺序完全一致，且显式指定类型和长度
                                        // 1. 绑定N（整数）
                                        updateCmd.Parameters.Add("@N", OdbcType.Int).Value = newN;
                                        // 2. 绑定R（随机字符串，长度8，显式指定类型）
                                        updateCmd.Parameters.Add("@R", OdbcType.VarChar, 8).Value = newR;
                                        // 3. 绑定password_hash（SHA256哈希固定64位，显式指定长度避免截断）
                                        updateCmd.Parameters.Add("@PasswordHash", OdbcType.VarChar, 64).Value = newPasswordHash;
                                        // 4. 绑定username（用户ID，显式指定类型，长度根据你的表结构调整）
                                        updateCmd.Parameters.Add("@Username", OdbcType.VarChar, 50).Value = id;

                                        try
                                        {
                                            // 执行更新并检查影响行数
                                            int affectedRows = updateCmd.ExecuteNonQuery();
                                            if (affectedRows == 0)
                                            {
                                                // 无数据更新（比如用户名不存在），抛出异常或记录日志
                                                throw new Exception($"未找到用户【{id}】，更新失败");
                                            }
                                            Console.WriteLine($"用户【{id}】认证参数更新成功，影响行数：{affectedRows}");
                                        }
                                        catch (OdbcException ex)
                                        {
                                            // 捕获数据库异常（比如字段长度不足、连接失败）
                                            throw new Exception($"数据库更新失败：{ex.Message}", ex);
                                        }
                                    }
                                    if (needsReset)
                                    {
                                        Console.WriteLine("触发N值重置，新哈希值：" + newPasswordHash);
                                        Console.WriteLine("新哈希长度：" + newPasswordHash.Length); // 必须等于64
                                    }

                                    // 数据库更新前添加
                                    Console.WriteLine("最终存入数据库的哈希：" + newPasswordHash);

                                    // 登录成功，返回结果并通知是否需要新的挑战值，包含用户类型
                                    if (needsReset)
                                    {
                                        return "登录结果:成功;用户类型:" + userType + ";需要新挑战:True";
                                    }
                                    else
                                    {
                                        return "登录结果:成功;用户类型:" + userType + ";需要新挑战:False";
                                    }
                                }
                                else
                                {
                                    return "登录结果:失败";
                                }
                            }
                            else
                            {
                                // 用户不存在的情况
                                richTextBox1.AppendText($"{DateTime.Now}: 登录验证失败 - 用户不存在\n");
                                return "登录结果:失败";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"登录认证处理失败：{ex.Message}\n");
                return "登录结果:失败";
            }
        }
        
        // 验证客户端认证响应
        private string VerifyClientAuthResponse(string id, string clientH, int clientN, bool needNewR)
        {
            try
            {
                using (OdbcConnection connection = new OdbcConnection(ConnectionString))
                {
                    connection.Open();
                    string query = "SELECT N, R, password_hash FROM UserInfo WHERE username = ?";
                    OdbcCommand cmd = new OdbcCommand(query, connection);
                    cmd.Parameters.AddWithValue("@p1", id);
                    
                    using (OdbcDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int storedN = Convert.ToInt32(reader["N"]);
                            string storedR = reader["R"].ToString();
                            string storedHash = reader["password_hash"].ToString();
                            
                            richTextBox1.AppendText($"{DateTime.Now}: 登录验证 - 用户:{id}, 客户端N:{clientN}, 服务器N:{storedN}\n");
                            richTextBox1.AppendText($"{DateTime.Now}: 客户端H:{clientH}, 服务器存储哈希:{storedHash}\n");
                            
                            if (clientN != storedN)
                            {
                                richTextBox1.AppendText($"{DateTime.Now}: 登录失败 - N值不匹配\n");
                                return "登录结果:失败";
                            }
                            
                            // 客户端已经完成了N+1次哈希计算，直接比较客户端H值和存储的哈希值
                            richTextBox1.AppendText($"{DateTime.Now}: 客户端H值:{clientH}\n");
                            
                            bool hashMatch = clientH.Equals(storedHash, StringComparison.OrdinalIgnoreCase);
                            richTextBox1.AppendText($"{DateTime.Now}: 哈希比较结果:{hashMatch}\n");
                            
                            if (hashMatch)
                            {
                                string newR = storedR;
                                if (clientN <= 2 || needNewR)
                                {
                                    newR = GenerateRandomString(8);
                                    string updateQuery = "UPDATE UserInfo SET N = 32, R = ? WHERE username = ?";
                                    using (OdbcCommand updateCmd = new OdbcCommand(updateQuery, connection))
                                    {
                                        updateCmd.Parameters.AddWithValue("@p1", newR);
                                        updateCmd.Parameters.AddWithValue("@p2", id);
                                        updateCmd.ExecuteNonQuery();
                                    }
                                } else {
                                    string updateQuery = "UPDATE UserInfo SET N = ?, password_hash = ? WHERE username = ?";
                                    using (OdbcCommand updateCmd = new OdbcCommand(updateQuery, connection))
                                    {
                                        updateCmd.Parameters.AddWithValue("@p1", storedN - 1);
                                        updateCmd.Parameters.AddWithValue("@p2", clientH);
                                        updateCmd.Parameters.AddWithValue("@p3", id);
                                        updateCmd.ExecuteNonQuery();
                                    }
                                }
                                
                                return "登录结果:成功";
                            }
                            else
                            {
                                return "登录结果:失败";
                            }
                        }
                        else
                        {
                            return "登录失败:用户不存在";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"验证客户端认证响应失败：{ex.Message}\n");
                return "登录失败:系统错误";
            }
        }

        // 保存N、R值和哈希结果到数据库
        private bool SaveNRAndHashToDB(string id, string password_hash, string userType,
                                  string email, int nValue, string rValue)
        {
            string sql = @"UPDATE UserInfo 
                          SET N = ?, R = ?, password_hash = ?, 
                              register_time = CONVERT(varchar(16), GETDATE(), 120)
                          WHERE username = ?";
            
            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ChallengeN", nValue);
                        cmd.Parameters.AddWithValue("@RValue", rValue);
                        cmd.Parameters.AddWithValue("@PasswordHash", password_hash); // 存储哈希值
                        cmd.Parameters.AddWithValue("@ID", id);

                        cmd.ExecuteNonQuery();
                        richTextBox1.AppendText($"数据库已保存哈希值 - ID: {id}\n");
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"保存N、R值到数据库失败：{ex.Message}\n");
                    return false;
                }
            }
        }

        // 保存N、R值到数据库
        private bool SaveNRToDB(string id, int nValue, string rValue)
        {
            string sql = @"UPDATE UserInfo 
                          SET N = ?, R = ?, 
                              register_time = CONVERT(varchar(16), GETDATE(), 120)
                          WHERE username = ?";
            
            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", nValue.ToString());
                        cmd.Parameters.AddWithValue("@p2", rValue);
                        cmd.Parameters.AddWithValue("@p3", id);
                        
                        int rowsAffected = cmd.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"保存N、R值失败：{ex.Message}\n");
                    return false;
                }
            }
        }



        // 获取存储的N和R值
        private (int nValue, string rValue) GetStoredNRValues(string id)
        {
            int nValue = 32;
            string rValue = "";
            
            string sql = "SELECT N, R FROM UserInfo WHERE username = ?";
            using (OdbcConnection conn = new OdbcConnection(ConnectionString))
            {
                try
                {
                    conn.Open();
                    using (OdbcCommand cmd = new OdbcCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p1", id);
                        OdbcDataReader reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            if (reader["N"] != DBNull.Value)
                            {
                                int.TryParse(reader["N"].ToString(), out nValue);
                            }
                            rValue = reader["R"].ToString();

                        }
                        reader.Close();
                    }
                }
                catch (Exception ex)
                {
                    richTextBox1.AppendText($"获取N、R值失败：{ex.Message}\n");
                }
            }
            return (nValue, rValue);
        }

        // 向客户端发送回复（强制加结束符）
        private void SendReply(NetworkStream stream, string reply)
        {
            try
            {
                if (!stream.CanWrite)
                {
                    richTextBox1.AppendText($"发送回复失败：流不可写 - 消息: {reply.Trim()}\n");
                    return;
                }
                // 确保回复以\n结尾，客户端按行读取
                reply = reply.TrimEnd('\n') + "\n";
                byte[] replyData = Encoding.UTF8.GetBytes(reply);
                stream.Write(replyData, 0, replyData.Length);
                stream.Flush();
                richTextBox1.AppendText($"已回复客户端：{reply.Trim()}\n");
            }
            catch (IOException ex)
            {
                richTextBox1.AppendText($"发送回复失败：网络错误 - {ex.Message}\n");
            }
            catch (Exception ex)
            {
                richTextBox1.AppendText($"发送回复失败：未知错误 - {ex.Message}\n");
            }
        }
    }
}