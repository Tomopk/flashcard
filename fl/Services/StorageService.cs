using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using fl.Models;

namespace fl.Services
{
    public static class StorageService
    {
        public static IEnumerable<WordSet> LoadSetsFromFiles(IEnumerable<string> filePaths)
        {
            foreach (var path in filePaths)
            {
                var set = new WordSet { Name = Path.GetFileNameWithoutExtension(path) };
                foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var trimmed = line.Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;
                    if (trimmed.StartsWith("#")) continue;
                    var parts = trimmed.Split(';');
                    if (parts.Length < 2) continue;
                    var polish = parts[0].Trim();
                    var english = parts[1].Trim();
                    var difficulty = Difficulty.Medium;
                    if (parts.Length >= 3)
                    {
                        Enum.TryParse(parts[2].Trim(), true, out difficulty);
                    }
                    set.Words.Add(new WordEntry
                    {
                        Polish = polish,
                        English = english,
                        Difficulty = difficulty
                    });
                }
                yield return set;
            }
        }

        public static WordSet? LoadSetFromJson(string path)
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            var set = JsonSerializer.Deserialize<WordSet>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return set;
        }

        public static void SaveSetToJson(WordSet set, string path)
        {
            var json = JsonSerializer.Serialize(set, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public static void SaveSetToCsv(WordSet set, string path)
        {
            var lines = set.Words.Select(w => $"{Escape(w.Polish)};{Escape(w.English)};{w.Difficulty}");
            File.WriteAllLines(path, lines, Encoding.UTF8);
        }

        private static string Escape(string s)
        {
            if (s.Contains(';') || s.Contains('"') || s.Contains('\n'))
            {
                return $"\"{s.Replace("\"", "\"\"")}\"";
            }
            return s;
        }
    }
}