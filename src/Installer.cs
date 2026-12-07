using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace BenLiTieInstaller
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            try
            {
                string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "BenLiTie");
                string appPath = Path.Combine(installDir, "BenLiTie.exe");
                string tempPath = appPath + ".installing";
                Directory.CreateDirectory(installDir);

                using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream("BenLiTie.Payload.exe"))
                using (FileStream output = File.Create(tempPath)) input.CopyTo(output);

                try
                {
                    if (File.Exists(appPath)) File.Delete(appPath);
                    File.Move(tempPath, appPath);
                }
                catch (IOException)
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                    MessageBox.Show("笨利贴仍在运行。请先从任务栏右下角退出笨利贴，再重新打开安装包。", "笨利贴安装", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string shortcutPath = Path.Combine(desktop, "笨利贴.lnk");
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = appPath;
                shortcut.WorkingDirectory = installDir;
                shortcut.IconLocation = appPath + ",0";
                shortcut.Description = "笨利贴：桌面便利贴";
                shortcut.Save();

                MessageBox.Show("安装完成。笨利贴已经放到桌面。", "笨利贴安装", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Process.Start(appPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("安装失败：" + ex.Message, "笨利贴安装", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
