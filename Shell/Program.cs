using System;

namespace Shell
{
    class Program
    {
        static void Main(string[] args)
        {
            Shell shell = new Shell();
            Console.WriteLine("Simple Shell Started. Type 'exit' to quit.");
            Console.WriteLine("Supported: & (background), kill <id/name>, <, >, |");

            while (true)
            {
                Console.Write("> ");
                string input = Console.ReadLine();
                if (input == null) break;
                shell.ExecuteCommand(input);
            }
        }
    }
}