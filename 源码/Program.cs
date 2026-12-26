using System;
using System.Threading;
using System.Windows.Forms;

namespace Cs2BindTool
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length > 0 &&
                string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                Environment.ExitCode = SelfTest.Run();
                return;
            }

            bool ownsMutex;
            using (Mutex mutex = new Mutex(true, "Local\\Cs2BindTool_SingleInstance",
                out ownsMutex))
            {
                if (!ownsMutex)
                {
                    MessageBox.Show("Counter-Strike 2一键绑键工具·CS老墨制作 已经在运行。",
                        "Counter-Strike 2一键绑键工具·CS老墨制作", MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                Application.ThreadException += delegate(object sender,
                System.Threading.ThreadExceptionEventArgs e)
                {
                    PortableLog.Write(AppPaths.ForExecutable(), "界面未处理错误",
                        e.Exception.ToString());
                    MessageBox.Show("程序发生错误：" + e.Exception.Message,
                        "Counter-Strike 2一键绑键工具·CS老墨制作", MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender,
                    UnhandledExceptionEventArgs e)
                {
                    Exception exception = e.ExceptionObject as Exception;
                    if (exception != null)
                    {
                        PortableLog.Write(AppPaths.ForExecutable(), "未处理错误",
                            exception.ToString());
                    }
                };

                Application.Run(new MainForm());
                GC.KeepAlive(mutex);
            }
        }

    }
}
