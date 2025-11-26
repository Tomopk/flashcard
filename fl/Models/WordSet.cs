using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace fl.Models
{
    public class WordSet
    {
        public string Name { get; set; } = "Unnamed";
        public List<WordEntry> Words { get; } = new List<WordEntry>();

        public override string ToString() => Name;
    }
}