using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Core
{
    class Narrator
    {
        private static readonly object _lock = new();

        private static readonly string LogFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt");

        private static int amountWritten = 0;

        public static void Reset()
        {
            try
            {
                File.WriteAllText(LogFilePath, string.Empty);
                Log("Narrator reset.");
            }
            catch
            {
                // Logging should never crash the app
            }
        }

        public static void Log(string message)
        {
            try
            {
                
                string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";

                lock (_lock)
                {
                    amountWritten++;
                    if (amountWritten == 1) Reset();
                }
            }
            catch
            {
                // Intentionally ignored – logging should never crash the app
            }
        }
    }
}
