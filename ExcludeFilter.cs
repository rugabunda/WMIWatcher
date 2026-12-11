using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace WMIWatcher
{
    class ExcludeFilter
    {
        internal const string ExcludeFileName = "WMIWatcher.exclude.txt";
        static readonly TimeSpan ReloadInterval = TimeSpan.FromSeconds(1);

        readonly string myFilePath;
        readonly object myLock = new object();
        List<Regex> myPatterns = new List<Regex>();
        DateTime myLastReload = DateTime.MinValue;

        public ExcludeFilter(string filePath = null)
        {
            myFilePath = filePath ?? Path.Combine(AppContext.BaseDirectory, ExcludeFileName);
            Reload();
        }

        public bool IsExcluded(string row)
        {
            if (string.IsNullOrEmpty(row))
            {
                return false;
            }

            lock (myLock)
            {
                if (DateTime.UtcNow - myLastReload >= ReloadInterval)
                {
                    Reload();
                }

                foreach (var pattern in myPatterns)
                {
                    if (pattern.IsMatch(row))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        void Reload()
        {
            myLastReload = DateTime.UtcNow;
            var patterns = new List<Regex>();

            try
            {
                foreach (string line in File.ReadAllLines(myFilePath))
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#"))
                    {
                        continue;
                    }

                    try
                    {
                        patterns.Add(new Regex(trimmed, RegexOptions.IgnoreCase | RegexOptions.Compiled));
                    }
                    catch (ArgumentException ex)
                    {
                        Console.Error.WriteLine($"WMIWatcher.exclude.txt: ignored invalid pattern '{trimmed}': {ex.Message}");
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            lock (myLock)
            {
                myPatterns = patterns;
            }
        }
    }
}