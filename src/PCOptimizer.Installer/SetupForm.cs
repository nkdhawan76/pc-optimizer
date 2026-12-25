using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PCOptimizer.Installer
{
    public sealed class SetupForm : Form
    {
        private TextBox _txtInstallDir;
        private CheckBox _chkDesktop;
        private CheckBox _chkStartMenu;
        private CheckBox _chkLaunch;
        private Button _btnInstall;
        private Button _btnBrowse;
        private Label _lblStatus;
        private ProgressBar _progress;

        public SetupForm()
        {
            Text = "PC Optimizer Setup (" + (Environment.Is64BitProcess ? "x64" : "x86") + ")";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 340);
            BackColor = Color.FromArgb(0xF5, 0xF8, 0xFD);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Ignore if icon cannot be extracted.
            }

            BuildUi();
        }

        private void BuildUi()
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.White };
            Panel headerBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(0xE5, 0xEA, 0xF2) };

            Label lblTitle = new Label
            {
                Text = "Install PC Optimizer",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x17, 0x20, 0x33),
                AutoSize = true,
                Location = new Point(20, 12)
            };
            Label lblSub = new Label
            {
                Text = "v0.1.0 (" + (Environment.Is64BitProcess ? "64-bit x64" : "32-bit x86") + ")  •  Safe Windows Maintenance & Monitoring",
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Color.FromArgb(0x71, 0x80, 0x96),
                AutoSize = true,
                Location = new Point(22, 40)
            };
            header.Controls.Add(headerBorder);
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            Label lblPath = new Label
            {
                Text = "Installation Folder (C: Drive User Path):",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x17, 0x20, 0x33),
                AutoSize = true,
                Location = new Point(22, 90)
            };

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "PC Optimizer");

            _txtInstallDir = new TextBox
            {
                Text = defaultDir,
                Location = new Point(22, 114),
                Size = new Size(388, 26),
                BorderStyle = BorderStyle.FixedSingle
            };

            _btnBrowse = new Button
            {
                Text = "Browse...",
                Location = new Point(418, 113),
                Size = new Size(80, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(0xE5, 0xEA, 0xF2);
            _btnBrowse.Click += delegate { BrowseFolder(); };

            _chkStartMenu = new CheckBox { Text = "Create Start Menu shortcut", Checked = true, AutoSize = true, Location = new Point(22, 154) };
            _chkDesktop = new CheckBox { Text = "Create Desktop shortcut", Checked = true, AutoSize = true, Location = new Point(22, 180) };
            _chkLaunch = new CheckBox { Text = "Launch PC Optimizer after installation", Checked = true, AutoSize = true, Location = new Point(22, 206) };

            _progress = new ProgressBar { Location = new Point(22, 242), Size = new Size(476, 14), Visible = false };
            _lblStatus = new Label
            {
                Text = "Ready to install PC Optimizer. Personal data and settings will be preserved.",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(0x71, 0x80, 0x96),
                Location = new Point(22, 262),
                Size = new Size(476, 20)
            };

            _btnInstall = new Button
            {
                Text = "Install Now",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(0x16, 0x77, 0xF8),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(124, 34),
                Location = new Point(268, 292),
                Cursor = Cursors.Hand
            };
            _btnInstall.FlatAppearance.BorderSize = 0;
            _btnInstall.Click += delegate { PerformInstall(); };

            Button btnCancel = new Button
            {
                Text = "Cancel",
                BackColor = Color.White,
                ForeColor = Color.FromArgb(0x17, 0x20, 0x33),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(96, 34),
                Location = new Point(402, 292),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(0xE5, 0xEA, 0xF2);
            btnCancel.Click += delegate { Close(); };

            Controls.Add(header);
            Controls.Add(lblPath);
            Controls.Add(_txtInstallDir);
            Controls.Add(_btnBrowse);
            Controls.Add(_chkStartMenu);
            Controls.Add(_chkDesktop);
            Controls.Add(_chkLaunch);
            Controls.Add(_progress);
            Controls.Add(_lblStatus);
            Controls.Add(_btnInstall);
            Controls.Add(btnCancel);
        }

        private void BrowseFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.SelectedPath = _txtInstallDir.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _txtInstallDir.Text = Path.Combine(dlg.SelectedPath, "PC Optimizer");
                }
            }
        }

        private void PerformInstall()
        {
            if (Environment.Is64BitProcess && !Environment.Is64BitOperatingSystem)
            {
                MessageBox.Show("This 64-bit installer cannot run on 32-bit Windows. Please use the x86 installer.", "Incompatible Architecture", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string targetDir = (_txtInstallDir.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show("Please choose an installation folder.", "PC Optimizer Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _btnInstall.Enabled = false;
            _btnBrowse.Enabled = false;
            _progress.Visible = true;
            _progress.Value = 10;
            _lblStatus.Text = "Installing application files...";
            Application.DoEvents();

            try
            {
                if (!Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                }

                string[] payloadFiles =
                {
                    "PCOptimizer.exe",
                    "PCOptimizer.exe.config",
                    "PCOptimizer.Core.dll",
                    "PCOptimizer.System.dll",
                    "PCOptimizer.Infrastructure.dll"
                };

                Assembly asm = Assembly.GetExecutingAssembly();
                for (int i = 0; i < payloadFiles.Length; i++)
                {
                    string fileName = payloadFiles[i];
                    string resName = "PCOptimizer.Installer.Payload." + fileName;
                    using (Stream resStream = asm.GetManifestResourceStream(resName))
                    {
                        if (resStream == null)
                        {
                            throw new InvalidOperationException("Missing embedded payload resource: " + resName);
                        }

                        string destPath = Path.Combine(targetDir, fileName);
                        using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            resStream.CopyTo(fs);
                        }
                    }

                    _progress.Value = 20 + (i + 1) * 12;
                    Application.DoEvents();
                }

                string installedExe = Path.Combine(targetDir, "PCOptimizer.exe");

                if (_chkStartMenu.Checked)
                {
                    string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "PC Optimizer");
                    if (!Directory.Exists(startMenuDir)) Directory.CreateDirectory(startMenuDir);
                    CreateShortcut(Path.Combine(startMenuDir, "PC Optimizer.lnk"), installedExe, targetDir, "PC Optimizer");
                    CreateShortcut(Path.Combine(startMenuDir, "Uninstall PC Optimizer.lnk"), installedExe, targetDir, "Uninstall PC Optimizer", "--uninstall");
                }

                if (_chkDesktop.Checked)
                {
                    string desktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PC Optimizer.lnk");
                    CreateShortcut(desktopLink, installedExe, targetDir, "PC Optimizer");
                }

                RegisterUninstallEntry(targetDir, installedExe);

                _progress.Value = 100;
                _lblStatus.Text = "Installation complete!";

                if (_chkLaunch.Checked)
                {
                    Process.Start(installedExe);
                }
                else
                {
                    MessageBox.Show("PC Optimizer was installed to:\r\n" + targetDir, "Installation Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                Close();
            }
            catch (Exception ex)
            {
                _btnInstall.Enabled = true;
                _btnBrowse.Enabled = true;
                _lblStatus.Text = "Installation failed: " + ex.Message;
                MessageBox.Show("Installation failed:\r\n" + ex.Message, "PC Optimizer Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string arguments = null)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
            if (!string.IsNullOrEmpty(arguments))
            {
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
            }
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        private static void RegisterUninstallEntry(string installDir, string exePath)
        {
            using (RegistryKey uninstallRoot = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PCOptimizer"))
            {
                if (uninstallRoot == null) return;
                uninstallRoot.SetValue("DisplayName", "PC Optimizer");
                uninstallRoot.SetValue("DisplayVersion", "0.1.0");
                uninstallRoot.SetValue("Publisher", "DevSparks India");
                uninstallRoot.SetValue("DisplayIcon", exePath);
                uninstallRoot.SetValue("InstallLocation", installDir);
                uninstallRoot.SetValue("UninstallString", "\"" + exePath + "\" --uninstall");
                uninstallRoot.SetValue("NoModify", 1, RegistryValueKind.DWord);
                uninstallRoot.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }
    }
}
