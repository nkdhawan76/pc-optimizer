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
        private int _stepIndex;
        private Panel _stepWelcome;
        private Panel _stepLicense;
        private Panel _stepDirectory;
        private Panel _stepShortcuts;
        private Panel _stepProgress;
        private Panel _stepComplete;

        private CheckBox _chkAcceptEula;
        private TextBox _txtInstallDir;
        private CheckBox _chkDesktop;
        private CheckBox _chkStartMenu;
        private CheckBox _chkLaunch;
        private ProgressBar _progress;
        private Label _lblProgressStatus;

        private Button _btnBack;
        private Button _btnNext;
        private Button _btnCancel;

        public SetupForm()
        {
            Text = "PC Optimizer Setup (" + (Environment.Is64BitProcess ? "x64" : "x86") + ")";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(540, 380);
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

            BuildShell();
            ShowStep(0);
        }

        private void BuildShell()
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Color.White };
            Panel headerBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(0xE5, 0xEA, 0xF2) };
            Label lblTitle = new Label
            {
                Text = "PC Optimizer Setup Wizard",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x17, 0x20, 0x33),
                AutoSize = true,
                Location = new Point(20, 10)
            };
            Label lblSub = new Label
            {
                Text = "v0.1.0 (" + (Environment.Is64BitProcess ? "64-bit x64" : "32-bit x86") + ")  •  DevSparks India",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(0x71, 0x80, 0x96),
                AutoSize = true,
                Location = new Point(22, 38)
            };
            header.Controls.Add(headerBorder);
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.White };
            Panel footerBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(0xE5, 0xEA, 0xF2) };

            _btnBack = CreateButton("< Back", Color.White, Color.FromArgb(0x17, 0x20, 0x33), new Point(220, 12), 90);
            _btnBack.Click += delegate { if (_stepIndex > 0) ShowStep(_stepIndex - 1); };

            _btnNext = CreateButton("Next >", Color.FromArgb(0x16, 0x77, 0xF8), Color.White, new Point(318, 12), 104);
            _btnNext.Click += delegate { OnNextClicked(); };

            _btnCancel = CreateButton("Cancel", Color.White, Color.FromArgb(0x17, 0x20, 0x33), new Point(430, 12), 90);
            _btnCancel.Click += delegate { Close(); };

            footer.Controls.Add(footerBorder);
            footer.Controls.Add(_btnBack);
            footer.Controls.Add(_btnNext);
            footer.Controls.Add(_btnCancel);

            Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(22) };
            _stepWelcome = BuildWelcomeStep();
            _stepLicense = BuildLicenseStep();
            _stepDirectory = BuildDirectoryStep();
            _stepShortcuts = BuildShortcutsStep();
            _stepProgress = BuildProgressStep();
            _stepComplete = BuildCompleteStep();

            body.Controls.Add(_stepWelcome);
            body.Controls.Add(_stepLicense);
            body.Controls.Add(_stepDirectory);
            body.Controls.Add(_stepShortcuts);
            body.Controls.Add(_stepProgress);
            body.Controls.Add(_stepComplete);

            Controls.Add(body);
            Controls.Add(footer);
            Controls.Add(header);
        }

        private Panel BuildWelcomeStep()
        {
            Panel p = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Welcome to PC Optimizer Setup", Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Color.FromArgb(0x17, 0x20, 0x33), AutoSize = true, Location = new Point(0, 8) };
            Label d = new Label
            {
                Text = "This wizard will install PC Optimizer (" + (Environment.Is64BitProcess ? "64-bit" : "32-bit") + ") on your computer.\r\n\r\n" +
                       "• Native Windows Desktop Utility (.NET Framework 4.8)\r\n" +
                       "• Safe junk cleanup, system monitoring, RAM, startup & disk tools\r\n" +
                       "• User settings and logs are stored safely in %LOCALAPPDATA%\\PCOptimizer\r\n\r\n" +
                       "Click Next to continue.",
                Font = new Font("Segoe UI", 9.3f),
                ForeColor = Color.FromArgb(0x17, 0x20, 0x33),
                Location = new Point(0, 44),
                Size = new Size(490, 180)
            };
            p.Controls.Add(h);
            p.Controls.Add(d);
            return p;
        }

        private Panel BuildLicenseStep()
        {
            Panel p = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "License Agreement", Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), ForeColor = Color.FromArgb(0x17, 0x20, 0x33), AutoSize = true, Location = new Point(0, 4) };

            TextBox txtEula = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(0, 34),
                Size = new Size(492, 148),
                Text = LoadEmbeddedEula()
            };

            _chkAcceptEula = new CheckBox { Text = "I accept the terms in the License Agreement", AutoSize = true, Location = new Point(0, 192) };
            _chkAcceptEula.CheckedChanged += delegate { UpdateNavButtons(); };

            p.Controls.Add(h);
            p.Controls.Add(txtEula);
            p.Controls.Add(_chkAcceptEula);
            return p;
        }

        private Panel BuildDirectoryStep()
        {
            Panel p = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Choose Installation Location", Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), ForeColor = Color.FromArgb(0x17, 0x20, 0x33), AutoSize = true, Location = new Point(0, 4) };
            Label info = new Label { Text = "Per-user installation requires no administrator prompt. Existing user settings are preserved.", Font = new Font("Segoe UI", 8.8f), ForeColor = Color.FromArgb(0x71, 0x80, 0x96), Location = new Point(0, 34), Size = new Size(492, 34) };

            string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "PC Optimizer");
            _txtInstallDir = new TextBox { Text = defaultDir, Location = new Point(0, 78), Size = new Size(400, 26), BorderStyle = BorderStyle.FixedSingle };

            Button btnBrowse = CreateButton("Browse...", Color.White, Color.FromArgb(0x17, 0x20, 0x33), new Point(408, 76), 84);
            btnBrowse.Click += delegate
            {
                using (FolderBrowserDialog dlg = new FolderBrowserDialog { SelectedPath = _txtInstallDir.Text })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtInstallDir.Text = Path.Combine(dlg.SelectedPath, "PC Optimizer");
                    }
                }
            };

            p.Controls.Add(h);
            p.Controls.Add(info);
            p.Controls.Add(_txtInstallDir);
            p.Controls.Add(btnBrowse);
            return p;
        }

        private Panel BuildShortcutsStep()
        {
            Panel p = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Select Additional Tasks", Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), ForeColor = Color.FromArgb(0x17, 0x20, 0x33), AutoSize = true, Location = new Point(0, 4) };
            _chkStartMenu = new CheckBox { Text = "Create Start Menu shortcut", Checked = true, AutoSize = true, Location = new Point(0, 46) };
            _chkDesktop = new CheckBox { Text = "Create Desktop shortcut", Checked = true, AutoSize = true, Location = new Point(0, 76) };
            p.Controls.Add(h);
            p.Controls.Add(_chkStartMenu);
            p.Controls.Add(_chkDesktop);
            return p;
        }

        private Panel BuildProgressStep()
        {
            Panel p = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Installing PC Optimizer...", Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), ForeColor = Color.FromArgb(0x17, 0x20, 0x33), AutoSize = true, Location = new Point(0, 12) };
            _progress = new ProgressBar { Location = new Point(0, 56), Size = new Size(492, 18) };
            _lblProgressStatus = new Label { Text = "Preparing installation...", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(0x71, 0x80, 0x96), Location = new Point(0, 86), Size = new Size(492, 24) };
            p.Controls.Add(h);
            p.Controls.Add(_progress);
            p.Controls.Add(_lblProgressStatus);
            return p;
        }

        private Panel BuildCompleteStep()
        {
            Panel p = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Completing PC Optimizer Setup", Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Color.FromArgb(0x16, 0xA3, 0x6A), AutoSize = true, Location = new Point(0, 10) };
            Label d = new Label { Text = "PC Optimizer has been installed on your computer and registered in Windows Apps.\r\n\r\nClick Finish to exit Setup.", Font = new Font("Segoe UI", 9.3f), ForeColor = Color.FromArgb(0x17, 0x20, 0x33), Location = new Point(0, 46), Size = new Size(492, 70) };
            _chkLaunch = new CheckBox { Text = "Launch PC Optimizer", Checked = true, AutoSize = true, Location = new Point(0, 126) };
            p.Controls.Add(h);
            p.Controls.Add(d);
            p.Controls.Add(_chkLaunch);
            return p;
        }

        private void ShowStep(int index)
        {
            _stepIndex = index;
            _stepWelcome.Visible = (index == 0);
            _stepLicense.Visible = (index == 1);
            _stepDirectory.Visible = (index == 2);
            _stepShortcuts.Visible = (index == 3);
            _stepProgress.Visible = (index == 4);
            _stepComplete.Visible = (index == 5);
            UpdateNavButtons();
        }

        private void UpdateNavButtons()
        {
            _btnBack.Enabled = (_stepIndex > 0 && _stepIndex < 4);
            _btnCancel.Enabled = (_stepIndex < 4);

            if (_stepIndex == 1)
            {
                _btnNext.Text = "Next >";
                _btnNext.Enabled = _chkAcceptEula.Checked;
            }
            else if (_stepIndex == 3)
            {
                _btnNext.Text = "Install";
                _btnNext.Enabled = true;
            }
            else if (_stepIndex == 4)
            {
                _btnNext.Text = "Installing...";
                _btnNext.Enabled = false;
            }
            else if (_stepIndex == 5)
            {
                _btnNext.Text = "Finish";
                _btnNext.Enabled = true;
            }
            else
            {
                _btnNext.Text = "Next >";
                _btnNext.Enabled = true;
            }
        }

        private void OnNextClicked()
        {
            if (_stepIndex == 3)
            {
                ShowStep(4);
                PerformInstall();
            }
            else if (_stepIndex == 5)
            {
                if (_chkLaunch.Checked)
                {
                    string exe = Path.Combine(_txtInstallDir.Text.Trim(), "PCOptimizer.exe");
                    if (File.Exists(exe)) Process.Start(exe);
                }
                Close();
            }
            else
            {
                ShowStep(_stepIndex + 1);
            }
        }

        private void PerformInstall()
        {
            if (Environment.Is64BitProcess && !Environment.Is64BitOperatingSystem)
            {
                MessageBox.Show("This 64-bit installer cannot run on 32-bit Windows. Please use PC-Optimizer-Setup-x86.exe.", "Incompatible Architecture", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ShowStep(2);
                return;
            }

            string targetDir = (_txtInstallDir.Text ?? string.Empty).Trim();
            try
            {
                if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);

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
                    _lblProgressStatus.Text = "Extracting " + fileName + "...";
                    using (Stream resStream = asm.GetManifestResourceStream("PCOptimizer.Installer.Payload." + fileName))
                    {
                        if (resStream == null) throw new InvalidOperationException("Missing payload: " + fileName);
                        using (FileStream fs = new FileStream(Path.Combine(targetDir, fileName), FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            resStream.CopyTo(fs);
                        }
                    }
                    _progress.Value = 15 + (i + 1) * 15;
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
                    CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PC Optimizer.lnk"), installedExe, targetDir, "PC Optimizer");
                }

                RegisterUninstallEntry(targetDir, installedExe);
                _progress.Value = 100;
                ShowStep(5);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Installation failed:\r\n" + ex.Message, "PC Optimizer Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ShowStep(2);
            }
        }

        private static string LoadEmbeddedEula()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("PCOptimizer.Installer.Payload.LICENSE.txt"))
                {
                    if (s != null)
                    {
                        using (StreamReader r = new StreamReader(s)) return r.ReadToEnd();
                    }
                }
            }
            catch
            {
                // Fallback below.
            }
            return "MIT License - Copyright (c) 2026 Nikhil Dhawan (DevSparks India).";
        }

        private static Button CreateButton(string text, Color back, Color fore, Point location, int width)
        {
            Button btn = new Button
            {
                Text = text,
                BackColor = back,
                ForeColor = fore,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(width, 32),
                Location = location,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(0xE5, 0xEA, 0xF2);
            btn.FlatAppearance.BorderSize = back == Color.White ? 1 : 0;
            return btn;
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
