using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Shell
{
    public class Shell
    {
        private readonly List<Process> backgroundProcesses = new List<Process>();

        public void ExecuteCommand(string commandLine)
        {
            if (string.IsNullOrWhiteSpace(commandLine))
                return;

            commandLine = commandLine.Trim();

            if (commandLine.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                // ? «· ⁄œÌ· 1:  ‰ŸÌ› Ã„Ì⁄ ⁄„·Ì«  «·Œ·›Ì… ⁄‰œ «·Œ—ÊÃ
                CleanupAllBackgroundProcesses();
                Environment.Exit(0);
            }

            if (commandLine.StartsWith("kill ", StringComparison.OrdinalIgnoreCase))
            {
                string target = commandLine.Substring(5).Trim();
                KillProcesses(target);
                return;
            }

            try
            {
                if (commandLine.Contains('|'))
                {
                    ExecutePipe(commandLine);
                }
                else
                {
                    bool isBackground = commandLine.EndsWith('&');
                    if (isBackground)
                        commandLine = commandLine.Substring(0, commandLine.Length - 1).Trim();

                    string inputFile = null;
                    string outputFile = null;

                    // Parse input redirection (<)
                    int inputIndex = commandLine.IndexOf('<');
                    if (inputIndex > 0)
                    {
                        inputFile = GetTokenAfterOperator(commandLine, inputIndex);
                        commandLine = commandLine.Substring(0, inputIndex).Trim();
                    }

                    // Parse output redirection (>)
                    int outputIndex = commandLine.IndexOf('>');
                    if (outputIndex > 0)
                    {
                        outputFile = GetTokenAfterOperator(commandLine, outputIndex);
                        commandLine = commandLine.Substring(0, outputIndex).Trim();
                    }

                    ExecuteSingleProcess(commandLine, inputFile, outputFile, isBackground);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }

        private string GetTokenAfterOperator(string line, int operatorIndex)
        {
            string after = line.Substring(operatorIndex + 1).Trim();
            int spaceIndex = after.IndexOf(' ');
            return spaceIndex > 0 ? after.Substring(0, spaceIndex) : after;
        }

        private void ExecuteSingleProcess(string commandLine, string inputFile, string outputFile, bool isBackground)
        {
            string[] parts = commandLine.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string fileName = parts[0];
            string arguments = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : "";

            Process p = new Process();
            p.StartInfo.FileName = fileName;
            p.StartInfo.Arguments = arguments;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.CreateNoWindow = true;

            bool hasInput = !string.IsNullOrEmpty(inputFile);
            bool hasOutput = !string.IsNullOrEmpty(outputFile);

            if (hasInput)
                p.StartInfo.RedirectStandardInput = true;
            if (hasOutput)
                p.StartInfo.RedirectStandardOutput = true;

            try
            {
                p.Start();

                if (hasInput)
                {
                    string content = File.ReadAllText(inputFile);
                    p.StandardInput.Write(content);
                    p.StandardInput.Close();
                }

                if (hasOutput)
                {
                    string output = p.StandardOutput.ReadToEnd();
                    File.WriteAllText(outputFile, output);
                }

                if (isBackground)
                {
                    backgroundProcesses.Add(p);
                    Console.WriteLine($"[Background] PID: {p.Id} - {fileName}");
                }
                else
                {
                    p.WaitForExit();
                    p.Dispose();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                if (!isBackground)
                    p.Dispose();
            }
        }

        private void ExecutePipe(string commandLine)
        {
            string[] commands = commandLine.Split('|');
            if (commands.Length != 2)
            {
                Console.WriteLine("Pipe requires exactly 2 commands");
                return;
            }

            string[] parts1 = commands[0].Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string[] parts2 = commands[1].Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            Process p1 = new Process();
            p1.StartInfo.FileName = parts1[0];
            p1.StartInfo.Arguments = parts1.Length > 1 ? string.Join(" ", parts1.Skip(1)) : "";
            p1.StartInfo.UseShellExecute = false;
            p1.StartInfo.RedirectStandardOutput = true;

            Process p2 = new Process();
            p2.StartInfo.FileName = parts2[0];
            p2.StartInfo.Arguments = parts2.Length > 1 ? string.Join(" ", parts2.Skip(1)) : "";
            p2.StartInfo.UseShellExecute = false;
            p2.StartInfo.RedirectStandardInput = true;
            p2.StartInfo.RedirectStandardOutput = true;

            try
            {
                p1.Start();
                p2.Start();

                // Simple pipe - exactly as required
                p1.StandardOutput.BaseStream.CopyTo(p2.StandardInput.BaseStream);
                p2.StandardInput.Close();

                string output = p2.StandardOutput.ReadToEnd();
                Console.Write(output);

                p1.WaitForExit();
                p2.WaitForExit();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Pipe error: {ex.Message}");
            }
            finally
            {
                p1.Dispose();
                p2.Dispose();
            }
        }

        private void KillProcesses(string target)
        {
            try
            {
                if (int.TryParse(target, out int pid))
                {
                    // ? «· ⁄œÌ· 2: try/catch œ«Œ·Ì ·‹ Process.GetProcessById
                    try
                    {
                        Process p = Process.GetProcessById(pid);
                        p.Kill();
                        p.WaitForExit(5000);
                        Console.WriteLine($"Killed process {pid}");
                        p.Dispose();
                    }
                    catch (ArgumentException)
                    {
                        Console.WriteLine($"Process with ID {pid} not found");
                    }
                }
                else
                {
                    Process[] processes = Process.GetProcessesByName(target);
                    if (processes.Length == 0)
                    {
                        Console.WriteLine($"No processes found with name: {target}");
                        return;
                    }

                    foreach (Process p in processes)
                    {
                        try
                        {
                            p.Kill();
                            p.WaitForExit(5000);
                            Console.WriteLine($"Killed {p.ProcessName} (PID: {p.Id})");
                            p.Dispose();
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Failed to kill {p.ProcessName}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Kill error: {ex.Message}");
            }
        }

        // ? «· ⁄œÌ· 3:  ‰ŸÌ› Ã„Ì⁄ ⁄„·Ì«  «·Œ·›Ì…
        private void CleanupAllBackgroundProcesses()
        {
            foreach (var p in backgroundProcesses)
            {
                try
                {
                    if (!p.HasExited)
                        p.Kill();
                    p.Dispose();
                }
                catch
                {
                    // Ignore errors during cleanup
                }
            }
            backgroundProcesses.Clear();
        }
    }
}