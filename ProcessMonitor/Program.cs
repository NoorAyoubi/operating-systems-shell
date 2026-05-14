using System;
using System.Diagnostics;

namespace ProcessMonitor
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                Process[] processes = Process.GetProcesses();
                Console.WriteLine("Id\tMemory\tName");

                foreach (Process proc in processes)
                {
                    try
                    {
                        long memoryBytes = proc.PrivateMemorySize64;
                        string memoryFormatted = FormatMemory(memoryBytes);

                        // Protect against null process name
                        string processName = proc.ProcessName ?? "Unknown";

                        Console.WriteLine($"{proc.Id}\t{memoryFormatted}\t{processName}");
                    }
                    catch (Exception)
                    {
                        // Skip protected processes silently
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }

            // ✅ إضافة انتظار لمنع إغلاق البرنامج فوراً
            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        /// <summary>
        /// Format memory according to assignment requirements:
        /// - Less than 1KB: Bytes (exactly "Bytes" not "B")
        /// - Less than 1MB: KB with decimal precision
        /// - Otherwise: MB with decimal precision
        /// </summary>
        static string FormatMemory(long bytes)
        {
            if (bytes < 1024)
            {
                // Exact format: "Bytes" as required in the assignment
                return $"{bytes} Bytes";
            }
            else if (bytes < 1024 * 1024)
            {
                // Use double for proper decimal precision (not integer division)
                double kb = (double)bytes / 1024;
                return $"{kb:0.##} KB";
            }
            else
            {
                double mb = (double)bytes / (1024 * 1024);
                return $"{mb:0.##} MB";
            }
        }
    }
}