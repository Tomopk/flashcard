using System.Collections.Generic;
using System.Linq;
using fl.Models;

namespace fl.Services
{
    public class StatsService
    {
        public int TestsPerformed { get; private set; }
        public int TotalQuestions { get; private set; }
        public int CorrectAnswers { get; private set; }

        
        private readonly Dictionary<string, int> _errors = new();

        public void RecordTestResult(int questions, int correct, IEnumerable<WordEntry> involvedWords)
        {
            TestsPerformed++;
            TotalQuestions += questions;
            CorrectAnswers += correct;
        }

        public void RegisterIncorrect(WordEntry word)
        {
            var key = word.Id.ToString();
            if (!_errors.ContainsKey(key)) _errors[key] = 0;
            _errors[key]++;
        }

        public IEnumerable<(WordEntry Word, int Count)> GetTopErrors(IEnumerable<WordSet> sets, int top = 10)
        {
            
            var map = sets.SelectMany(s => s.Words).ToDictionary(w => w.Id.ToString(), w => w);
            return _errors
                .Where(kv => map.ContainsKey(kv.Key))
                .OrderByDescending(kv => kv.Value)
                .Take(top)
                .Select(kv => (map[kv.Key], kv.Value));
        }

        public double GetAccuracyPercent() => TotalQuestions == 0 ? 0.0 : (100.0 * CorrectAnswers) / TotalQuestions;
    }
}