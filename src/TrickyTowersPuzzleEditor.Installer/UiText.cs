using System;
using System.Globalization;

namespace TrickyTowersPuzzleEditor.Installer
{
    static class UiText
    {
        public static bool Ru = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";

        public static void FromArgs(string[] args)
        {
            int i = Array.IndexOf(args, "--lang");
            if (i >= 0 && i + 1 < args.Length)
                Ru = args[i + 1].StartsWith("ru", StringComparison.OrdinalIgnoreCase);
        }

        public static string T(string ru, string en)
        {
            return Ru ? ru : en;
        }
    }
}
