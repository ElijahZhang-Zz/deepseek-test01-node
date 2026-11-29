using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Moji
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            Options options = Options.Parse(args);
            if (options.ShowHelp)
            {
                MessageBox.Show(Options.HelpText, "墨记", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string dataDir = options.DataDir;
            string attempted = "";
            if (string.IsNullOrEmpty(dataDir))
            {
                dataDir = ResolveDefaultDataDir(out attempted);
                if (string.IsNullOrEmpty(dataDir))
                {
                    MessageBox.Show("无法创建数据目录。已尝试以下位置：\r\n\r\n" + attempted +
                        "\r\n\r\n请用 --data-dir 指定一个可写目录。",
                        "墨记", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            try
            {
                dataDir = Path.GetFullPath(dataDir);
                Directory.CreateDirectory(dataDir);
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法创建数据目录：\r\n" + dataDir + "\r\n\r\n" + ex.Message +
                    "\r\n\r\n请换一个可写目录，或用 --data-dir 指定。",
                    "墨记", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (options.SelfTest)
            {
                string logPath = Path.Combine(dataDir, "selftest.log");
                bool passed = SelfTest.Run(dataDir, logPath);
                Environment.ExitCode = passed ? 0 : 1;
                return;
            }

            bool createdNew = true;
            Mutex mutex = new Mutex(true, "MojiNotes-" + dataDir.ToLowerInvariant().GetHashCode().ToString(), out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("墨记已经在运行中。", "墨记", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    ShowCrash(dataDir, e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Exception exception = e.ExceptionObject as Exception;
                    if (exception != null)
                    {
                        WriteCrashLog(dataDir, exception);
                    }
                };

                NoteStore store = new NoteStore(dataDir);
                store.Load();
                if (!string.IsNullOrEmpty(options.Theme))
                {
                    store.Settings.Theme = options.Theme;
                    try
                    {
                        store.SaveSettings();
                    }
                    catch
                    {
                    }
                }
                if (options.Demo)
                {
                    DemoData.Populate(store);
                }

                Application.Run(new MainForm(store));
            }
            catch (Exception ex)
            {
                ShowCrash(dataDir, ex);
            }
            finally
            {
                if (mutex != null)
                {
                    try
                    {
                        mutex.ReleaseMutex();
                    }
                    catch
                    {
                    }
                    mutex.Dispose();
                }
            }
        }

        private static string ResolveDefaultDataDir(out string attempted)
        {
            List<string> candidates = new List<string>();
            AddCandidate(candidates, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            AddCandidate(candidates, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            AddCandidate(candidates, AppDomain.CurrentDomain.BaseDirectory);
            AddCandidate(candidates, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            AddCandidate(candidates, Path.GetTempPath());

            for (int i = 0; i < candidates.Count; i++)
            {
                if (CanWriteTo(candidates[i]))
                {
                    attempted = string.Join("\r\n", candidates.ToArray());
                    return candidates[i];
                }
            }

            attempted = string.Join("\r\n", candidates.ToArray());
            return "";
        }

        private static void AddCandidate(List<string> candidates, string root)
        {
            if (string.IsNullOrEmpty(root))
            {
                return;
            }

            string path;
            try
            {
                path = Path.Combine(root, "MojiNotes");
            }
            catch
            {
                return;
            }

            if (!candidates.Contains(path))
            {
                candidates.Add(path);
            }
        }

        private static bool CanWriteTo(string directory)
        {
            try
            {
                Directory.CreateDirectory(directory);
                string probe = Path.Combine(directory, ".write-test-" + Guid.NewGuid().ToString("N"));
                using (FileStream stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.WriteByte(65);
                }
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ShowCrash(string dataDir, Exception exception)
        {
            WriteCrashLog(dataDir, exception);
            MessageBox.Show("墨记遇到了一个问题：\r\n\r\n" + exception.Message +
                "\r\n\r\n详细信息已写入数据目录的 crash.log。",
                "墨记", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void WriteCrashLog(string dataDir, Exception exception)
        {
            try
            {
                string path = Path.Combine(dataDir, "crash.log");
                StringBuilder builder = new StringBuilder();
                builder.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                builder.AppendLine(exception.ToString());
                File.AppendAllText(path, builder.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }

    internal sealed class Options
    {
        public string DataDir = "";
        public bool Demo;
        public bool SelfTest;
        public bool ShowHelp;
        public string Theme = "";

        public static readonly string HelpText =
            "墨记 — 本地备忘录\r\n\r\n" +
            "用法：Moji.exe [选项]\r\n\r\n" +
            "  --data-dir <目录>   指定数据保存目录\r\n" +
            "  --theme light|dark  指定启动主题\r\n" +
            "  --demo              载入演示内容（仅用于预览）\r\n" +
            "  --selftest          运行数据层自检并写入 selftest.log\r\n" +
            "  --help              显示这段说明\r\n\r\n" +
            "不添加任何选项时，优先保存在：\r\n" +
            "%APPDATA%\\MojiNotes\r\n" +
            "如果该位置不可写，会自动改用程序所在目录的 MojiNotes。";

        public static Options Parse(string[] args)
        {
            Options options = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i] ?? "";
                if (string.Equals(arg, "--demo", StringComparison.OrdinalIgnoreCase))
                {
                    options.Demo = true;
                }
                else if (string.Equals(arg, "--selftest", StringComparison.OrdinalIgnoreCase))
                {
                    options.SelfTest = true;
                }
                else if (string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "/?", StringComparison.OrdinalIgnoreCase))
                {
                    options.ShowHelp = true;
                }
                else if (string.Equals(arg, "--data-dir", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        options.DataDir = args[++i];
                    }
                }
                else if (arg.StartsWith("--data-dir=", StringComparison.OrdinalIgnoreCase))
                {
                    options.DataDir = arg.Substring("--data-dir=".Length);
                }
                else if (string.Equals(arg, "--theme", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        options.Theme = NormalizeTheme(args[++i]);
                    }
                }
                else if (arg.StartsWith("--theme=", StringComparison.OrdinalIgnoreCase))
                {
                    options.Theme = NormalizeTheme(arg.Substring("--theme=".Length));
                }
            }
            return options;
        }

        private static string NormalizeTheme(string value)
        {
            if (string.Equals(value, "dark", StringComparison.OrdinalIgnoreCase))
            {
                return "dark";
            }
            if (string.Equals(value, "light", StringComparison.OrdinalIgnoreCase))
            {
                return "light";
            }
            return "";
        }
    }
}
