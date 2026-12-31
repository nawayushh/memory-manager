using System;
using System.Threading;
using System.Windows.Forms;

namespace MemoryManager
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "MemoryManager_SingleInstance_v2", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Memory Manager is already running.", "Memory Manager", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
