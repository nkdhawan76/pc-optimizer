using System;
using System.Windows.Forms;

namespace PCOptimizer.Installer
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (SetupForm form = new SetupForm())
            {
                Application.Run(form);
            }
        }
    }
}
