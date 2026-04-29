using System;
using System.Windows.Forms;

namespace HRM
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // Create the database from the SQL script if it doesn't exist yet
                DatabaseInitializer.EnsureDatabaseExists();

                Application.Run(new frmMain());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fatal error: {ex.Message}\n\n{ex.StackTrace}",
                    "HRM — Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
