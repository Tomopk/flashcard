using System;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace fl.Models
{
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }

    public class WordEntry : INotifyPropertyChanged
    {
        [JsonInclude]
        public Guid Id { get; private set; } = Guid.NewGuid();

        private string _polish = string.Empty;
        public string Polish
        {
            get => _polish;
            set { _polish = value; OnPropertyChanged(nameof(Polish)); }
        }

        private string _english = string.Empty;
        public string English
        {
            get => _english;
            set { _english = value; OnPropertyChanged(nameof(English)); }
        }

        private Difficulty _difficulty = Difficulty.Medium;
        public Difficulty Difficulty
        {
            get => _difficulty;
            set { _difficulty = value; OnPropertyChanged(nameof(Difficulty)); }
        }

        public int CorrectCount { get; set; } = 0;
        public int IncorrectCount { get; set; } = 0;

        [JsonIgnore]
        public string Key => $"{Polish.Trim().ToLowerInvariant()}|{English.Trim().ToLowerInvariant()}";

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}