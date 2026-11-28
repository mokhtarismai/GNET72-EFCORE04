using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace EntityFramework_Session04.Menu;

public static class ConsoleHelper
{
    // ---------- Output ----------
    public static void Success(string msg) => Print(msg, ConsoleColor.Green);
    public static void Info(string msg) => Print(msg, ConsoleColor.Cyan);
    public static void Error(string msg) => Print(msg, ConsoleColor.Red);

    private static void Print(string msg, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(msg);
        Console.ResetColor();
    }

    public static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Press any key to return to the menu...");
        Console.ReadKey(true);
    }

    // ---------- Input ----------
    public static string ReadRequired(string label, int maxLength = 200)
    {
        while (true)
        {
            Console.Write($"{label,-14}: ");
            string input = (Console.ReadLine() ?? string.Empty).Trim();

            if (input.Length == 0) { Error("  This field is required."); continue; }
            if (input.Length > maxLength) { Error($"  Maximum length is {maxLength} characters."); continue; }
            return input;
        }
    }

    public static int ReadInt(string label)
    {
        while (true)
        {
            Console.Write($"{label,-14}: ");
            if (int.TryParse(Console.ReadLine(), out int value) && value > 0) return value;
            Error("  Please enter a valid positive number.");
        }
    }

    public static string ReadDigits(string label, int minLen, int maxLen)
    {
        while (true)
        {
            string input = ReadRequired(label, 30);
            if (Regex.IsMatch(input, $@"^\d{{{minLen},{maxLen}}}$")) return input;
            Error($"  Must contain only digits ({minLen}-{maxLen} digits).");
        }
    }

    public static string ReadPhone(string label)
    {
        while (true)
        {
            string input = ReadRequired(label, 20);
            if (Regex.IsMatch(input, @"^\+?\d{8,15}$")) return input;
            Error("  Invalid phone number (8-15 digits, optional leading +).");
        }
    }

    public static string ReadEmail(string label)
    {
        while (true)
        {
            string input = ReadRequired(label, 200);
            try
            {
                var addr = new MailAddress(input);
                if (addr.Address.Equals(input, StringComparison.OrdinalIgnoreCase)) return input;
            }
            catch (FormatException) { 
            
            }
            Error("  Invalid email format (example: name@mail.com).");
        }
    }

    public static DateOnly ReadDate(string label)
    {
        while (true)
        {
            Console.Write($"{label,-14}: (yyyy-MM-dd) ");
            string? input = Console.ReadLine();

            if (!DateOnly.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out DateOnly date))
            {
                Error("  Invalid date. Use the format yyyy-MM-dd.");
                continue;
            }
            if (date > DateOnly.FromDateTime(DateTime.Today) || date.Year < 1900)
            {
                Error("  Date of birth must be between 1900 and today.");
                continue;
            }
            return date;
        }
    }

  
    public static T ReadEnum<T>(string label) where T : struct, Enum
    {
        while (true)
        {
            Console.WriteLine($"{label}:");
            foreach (T value in Enum.GetValues<T>())
                Console.WriteLine($"    {Convert.ToInt32(value)}) {value}");

            Console.Write("  Choice: ");
            if (int.TryParse(Console.ReadLine(), out int n) && Enum.IsDefined(typeof(T), n))
                return (T)Enum.ToObject(typeof(T), n);

            Error("  Invalid choice, please pick one of the listed numbers.");
        }
    }
}