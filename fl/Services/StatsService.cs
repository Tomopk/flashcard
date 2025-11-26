using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using fl.Models;

namespace fl.Services
{
    public class StatsService
    {
        public int TestsPerformed { get; private set; }
        public int TotalQuestions { get; private set; }
        public int CorrectAnswers { get; private set; }

        private readonly Dictionary<string, int> _errors = new();

        private static string GetStatsPath()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "fl");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "stats.json");
        }

        public void RecordTestResult(int questions, int correct)
        {
            TestsPerformed++;
            TotalQuestions += questions;
            CorrectAnswers += correct;
        }

        public void RegisterIncorrect(WordEntry word)
        {
            var key = word.Key;
            if (!_errors.ContainsKey(key)) _errors[key] = 0;
            _errors[key]++;
            word.IncorrectCount++;
        }

        public IEnumerable<(string Key, int Count)> GetRawErrors() =>
            _errors.OrderByDescending(kv => kv.Value).Select(kv => (kv.Key, kv.Value));

        public IEnumerable<(WordEntry Word, int Count)> GetTopErrors(IEnumerable<WordSet> sets, int top = 10)
        {
            var map = sets.SelectMany(s => s.Words).ToDictionary(w => w.Key, w => w);
            return _errors
                .Where(kv => map.ContainsKey(kv.Key))
                .OrderByDescending(kv => kv.Value)
                .Take(top)
                .Select(kv => (map[kv.Key], kv.Value));
        }

        public double GetAccuracyPercent() => TotalQuestions == 0 ? 0.0 : (100.0 * CorrectAnswers) / TotalQuestions;
        public void Save()
        {
            var path = GetStatsPath();
            var dto = new StatsDto
            {
                TestsPerformed = TestsPerformed,
                TotalQuestions = TotalQuestions,
                CorrectAnswers = CorrectAnswers,
                Errors = _errors
            };
            var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        public void Load()
        {
            var path = GetStatsPath();
            if (!File.Exists(path)) return;
            try
            {
                var json = File.ReadAllText(path);
                var dto = JsonSerializer.Deserialize<StatsDto>(json);
                if (dto == null) return;
                TestsPerformed = dto.TestsPerformed;
                TotalQuestions = dto.TotalQuestions;
                CorrectAnswers = dto.CorrectAnswers;
                _errors.Clear();
                foreach (var kv in dto.Errors ?? new Dictionary<string, int>())
                    _errors[kv.Key] = kv.Value;
            }
            catch
            {
              
            }
        }
        private class StatsDto
        {
            public int TestsPerformed { get; set; }
            public int TotalQuestions { get; set; }
            public int CorrectAnswers { get; set; }
            public Dictionary<string, int>? Errors { get; set; }
        }
    }
}