using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using MongoDB.Driver;

namespace 信息安全
{
    /// <summary>
    /// 通信助手类，处理与服务器的Socket通信
    /// </summary>
    internal class CommunicationHelper
    {
        // 服务器连接信息
        private const string ServerIP = "127.0.0.1";
        private const int ServerPort = 8889;
        
        private TcpClient client;
        private NetworkStream stream;
        private Action<string> statusUpdateCallback;

        /// <summary>
        /// 初始化通信助手
        /// </summary>
        /// <param name="statusCallback">状态更新回调函数</param>
        public CommunicationHelper(Action<string> statusCallback)
        {
            this.statusUpdateCallback = statusCallback;
        }

        /// <summary>
        /// 连接到服务器
        /// </summary>
        /// <returns>连接是否成功</returns>
        public bool ConnectToServer()
        {
            try
            {
                client = new TcpClient();
                client.Connect(ServerIP, ServerPort);
                stream = client.GetStream();
                stream.ReadTimeout = 10000;
                stream.WriteTimeout = 6000;
                
                UpdateStatus($"已连接到服务器 {ServerIP}:{ServerPort}");
                return true;
            }
            catch (Exception ex)
            {
                UpdateStatus($"连接服务器失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 发送消息到服务器
        /// </summary>
        /// <param name="message">要发送的消息</param>
        /// <returns>服务器响应</returns>
        public string SendMessageToServer(string message)
        {
            UpdateStatus("开始发送消息...");
         
            // 检查连接状态
            if (client == null || !client.Connected || stream == null)
            {
                UpdateStatus("尝试重新连接到服务器...");
                if (!ConnectToServer())
                {
                    return "连接服务器失败";
                }
            }

            // 重试机制
            int maxRetries = 3;
            int retryCount = 0;
            string response = string.Empty;

            while (retryCount < maxRetries)
            {
                try
                {
                    // 确保流可写
                    if (!stream.CanWrite)
                    {
                        UpdateStatus("网络流不可写，尝试重新连接...");
                        if (!ConnectToServer())
                        {
                            return "连接服务器失败";
                        }
                    }

                    // 发送消息（确保末尾有换行符，与服务器reader.ReadLine()匹配）
                    string messageWithNewline = message.TrimEnd('\n') + "\n";
                    byte[] data = Encoding.UTF8.GetBytes(messageWithNewline);
                    stream.Write(data, 0, data.Length);
                    stream.Flush(); // 确保数据被发送
                    UpdateStatus($"消息已发送({retryCount + 1}/{maxRetries}): {message.Substring(0, Math.Min(30, message.Length))}...");

                    // 使用StringBuilder接收完整响应
                    StringBuilder sb = new StringBuilder();
                    byte[] buffer = new byte[2048]; // 更大的缓冲区
                    DateTime startTime = DateTime.Now;
                    bool responseComplete = false;
                    const int maxWaitTime = 8000; // 最大等待时间8秒

                    // 循环读取直到收到完整响应或超时
                    while (!responseComplete && (DateTime.Now - startTime).TotalMilliseconds < maxWaitTime)
                    {
                        if (stream.DataAvailable)
                        {
                            int bytesRead = stream.Read(buffer, 0, buffer.Length);
                            if (bytesRead > 0)
                            {
                                string chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                                sb.Append(chunk);
                                UpdateStatus($"接收到响应片段: {chunk.Trim()}");

                                // 检查响应是否完成 - 基于服务器响应格式
                                string currentResponse = sb.ToString();
                                UpdateStatus($"检查响应完整性: [{currentResponse}]");
                                
                                // 增强响应完成检测，确保能正确识别各种响应格式
                                // 注意：避免单独使用"失败"作为结束标记，因为完整响应可能是"登录结果:失败;..."
                                if (currentResponse.Contains("登录结果:") || 
                                    currentResponse.Contains("注册请求已接收") ||
                                    currentResponse.Contains("注册失败") ||
                                    currentResponse.Contains("注册挑战:") ||
                                    currentResponse.Contains("ID检查结果:") ||
                                    currentResponse.Contains("认证挑战:") ||
                                    currentResponse.Contains("登录挑战:") ||
                                    // 添加超时前的完整响应检查
                                    ((DateTime.Now - startTime).TotalMilliseconds > maxWaitTime * 0.8 && currentResponse.Length > 5))
                                {
                                    // 等待一小段时间确保完整响应被接收
                                    System.Threading.Thread.Sleep(100);
                                    
                                    // 检查是否还有更多数据
                                    while (stream.DataAvailable)
                                    {
                                        int additionalBytesRead = stream.Read(buffer, 0, buffer.Length);
                                        if (additionalBytesRead > 0)
                                        {
                                            string additionalChunk = Encoding.UTF8.GetString(buffer, 0, additionalBytesRead);
                                            sb.Append(additionalChunk);
                                            UpdateStatus($"接收到额外响应片段: {additionalChunk.Trim()}");
                                        }
                                    }
                                    
                                    responseComplete = true;
                                    UpdateStatus("检测到完整响应标记，设置responseComplete=true");
                                }
                            }
                        }
                        else
                        {
                            // 短暂休眠避免CPU占用过高
                            System.Threading.Thread.Sleep(50);
                        }
                    }
                    
                    // 获取完整响应并移除首尾空白
                    response = sb.ToString().Trim();
                    UpdateStatus($"已收到完整响应({retryCount + 1}/{maxRetries}): [{response}]");
                    
                    // 如果响应为空，重试
                    if (string.IsNullOrEmpty(response))
                    {
                        retryCount++;
                        UpdateStatus($"响应为空，正在重试... ({retryCount}/{maxRetries})");
                        continue;
                    }
                    
                    // 如果收到了响应或响应已完成标记为true，就不再重试
                    if (responseComplete || !string.IsNullOrEmpty(response)) 
                    {
                        // 确保即使响应为空也返回，以便客户端可以处理
                        UpdateStatus($"响应已完成，返回内容: [{response}]");
                        return response;
                    }
                }
                catch (SocketException ex)
                {
                    retryCount++;
                    UpdateStatus($"网络错误({retryCount}/{maxRetries}): {ex.Message}");
                    if (retryCount >= maxRetries)
                    {
                        return $"通信错误: 网络问题({ex.SocketErrorCode})";
                    }
                }
                catch (Exception ex)
                {
                    retryCount++;
                    UpdateStatus($"错误({retryCount}/{maxRetries}): {ex.Message}");
                    if (retryCount >= maxRetries)
                    {
                        return $"通信错误: {ex.Message}";
                    }
                }
            }

            UpdateStatus("尝试多次后仍未收到有效响应");
            return "通信错误: 未收到有效响应";
        }

        /// <summary>
        /// 关闭连接
        /// </summary>
        public void CloseConnection()
        {
            try
            {
                if (stream != null)
                {
                    stream.Close();
                    stream = null;
                }
                if (client != null)
                {
                    client.Close();
                    client = null;
                }
                UpdateStatus("已关闭与服务器的连接");
            }
            catch (Exception ex)
            {
                UpdateStatus($"关闭连接时发生错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新状态
        /// </summary>
        /// <param name="status">状态信息</param>
        private void UpdateStatus(string status)
        {
            if (statusUpdateCallback != null)
            {
                statusUpdateCallback.Invoke(status);
            }
        }

        /// <summary>
        /// 获取当前连接状态
        /// </summary>
        public bool IsConnected
        {
            get { return client != null && client.Connected && stream != null; }
        }
    }
}
