using System;
using System.Collections.Generic;
using System.IO;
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
                foreach (var line in File.ReadAllLines(path))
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
    }
}