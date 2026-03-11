﻿using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 信息安全
{
    public partial class shenji_add : Form
    {
        private AccessControlQuery _accessControlQuery;
        private string _currentUser; // 记录当前用户名

        // 定义事件参数类，用于传递新添加的资源信息
        public class ResourceAddedEventArgs : EventArgs
        {
            public string Username { get; set; }
            public string ResourceName { get; set; }
            public string Right { get; set; }
        }

        // 定义事件，当添加资源时触发
        public event EventHandler<ResourceAddedEventArgs> ResourceAdded;

        // 修改构造函数，接收当前用户名
        public shenji_add(string currentUser = "")
        {
            InitializeComponent();
            _accessControlQuery = new AccessControlQuery();
            _currentUser = currentUser;
        }

        private void shenji_add_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // 验证textBox1是否为空
                if (string.IsNullOrEmpty(textBox1.Text))
                {
                    MessageBox.Show("请输入要添加的资源", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 验证当前用户是否为空
                if (string.IsNullOrEmpty(_currentUser))
                {
                    MessageBox.Show("当前用户信息为空", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 获取资源名称
                string resourceName = textBox1.Text;
                string right = null; // 默认权限为"O"（所有者）

                // 将资源存入MongoDB
                _accessControlQuery.AddPermission(_currentUser, resourceName, right);

                // 清空textBox1
                textBox1.Text = string.Empty;

                // 触发事件，传递新添加的资源信息
                OnResourceAdded(new ResourceAddedEventArgs { 
                    Username = null, 
                    ResourceName = resourceName, 
                    Right = null
                });

                MessageBox.Show("资源添加成功", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加资源失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // 事件触发方法
        protected virtual void OnResourceAdded(ResourceAddedEventArgs e)
        {
            ResourceAdded?.Invoke(this, e);
        }
    }

}