using System;
using System.Windows.Forms;

namespace 服务器
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1()); // 启动 Form1 窗口
        }
    }
}