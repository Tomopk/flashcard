using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using fl.Models;
using fl.Services;

namespace fl
{
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<WordSet> _sets = new();
        private readonly StatsService _stats = new();
        private WordSet? _selectedSet;
        private readonly Random _rnd = new();
        private WordEntry? _current;
        private bool _testMode = false;
        private int _testQuestions = 0;
        private int _testCorrect = 0;

        public MainWindow()
        {
            InitializeComponent();
            ComboSets.ItemsSource = _sets;
            ListWords.ItemsSource = _sets; 
            _stats.Load();
            UpdateUi();
            this.Closing += MainWindow_Closing;
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _stats.Save();
        }

        private void BtnLoadSets_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files|*.*",
                Multiselect = true,
                Title = "Wybierz pliki zestawów (.csv)"
            };
            if (dlg.ShowDialog() == true)
            {
                foreach (var set in StorageService.LoadSetsFromFiles(dlg.FileNames))
                {
                    _sets.Add(set);
                }
                if (_sets.Count > 0) ComboSets.SelectedIndex = 0;
            }
            UpdateUi();
        }

        private void BtnImportJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "JSON files (*.json)|*.json|All files|*.*", Multiselect = true };
            if (dlg.ShowDialog() == true)
            {
                foreach (var file in dlg.FileNames)
                {
                    try
                    {
                        var set = StorageService.LoadSetFromJson(file);
                        if (set != null) _sets.Add(set);
                    }
                    catch (Exception ex) { MessageBox.Show($"Błąd importu: {ex.Message}"); }
                }
                if (_sets.Count > 0) ComboSets.SelectedIndex = 0;
            }
            UpdateUi();
        }

        private void BtnExportJson_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSet == null) { MessageBox.Show("Wybierz zestaw."); return; }
            var dlg = new SaveFileDialog { Filter = "JSON files (*.json)|*.json|All files|*.*", FileName = _selectedSet.Name + ".json" };
            if (dlg.ShowDialog() == true)
            {
                StorageService.SaveSetToJson(_selectedSet, dlg.FileName);
                MessageBox.Show("Zapisano.");
            }
        }

        private void BtnSaveCsv_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSet == null) { MessageBox.Show("Wybierz zestaw."); return; }
            var dlg = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv|All files|*.*", FileName = _selectedSet.Name + ".csv" };
            if (dlg.ShowDialog() == true)
            {
                StorageService.SaveSetToCsv(_selectedSet, dlg.FileName);
                MessageBox.Show("Zapisano CSV.");
            }
        }

        private void ComboSets_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _selectedSet = ComboSets.SelectedItem as WordSet;
            ListWords.ItemsSource = _selectedSet?.Words;
            UpdateUi();
            ResetRoundState();
        }

        private void BtnStartTest_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSet == null || _selectedSet.Words.Count == 0)
            {
                MessageBox.Show("Wybierz zestaw ze słówkami.", "Brak zestawu", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _testMode = true;
            _testQuestions = 0;
            _testCorrect = 0;
            BtnStartTest.IsEnabled = false;
            BtnStopTest.IsEnabled = true;
            UpdateUi();
            NextWord();
        }

        private void BtnStopTest_Click(object sender, RoutedEventArgs e) => EndTest();

        private void EndTest()
        {
            if (_testMode)
            {
                _stats.RecordTestResult(_testQuestions, _testCorrect);
            }
            _testMode = false;
            BtnStartTest.IsEnabled = true;
            BtnStopTest.IsEnabled = false;
            UpdateUi();
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e) => NextWord();

        private void NextWord()
        {
            if (_selectedSet == null || _selectedSet.Words.Count == 0)
            {
                MessageBox.Show("Brak słówek w zestawie.", "Brak danych", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _current = PickWeightedRandom(_selectedSet.Words);
            ShowCurrentPrompt();
        }

        private WordEntry PickWeightedRandom(System.Collections.Generic.IList<WordEntry> list)
        {
            double total = 0;
            var weights = new double[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var w = list[i].Difficulty switch
                {
                    Difficulty.Easy => 1.0,
                    Difficulty.Medium => 3.0,
                    Difficulty.Hard => 6.0,
                    _ => 3.0
                };
                w += list[i].IncorrectCount * 1.5;
                weights[i] = w;
                total += w;
            }
            var r = _rnd.NextDouble() * total;
            for (int i = 0; i < list.Count; i++)
            {
                r -= weights[i];
                if (r <= 0) return list[i];
            }
            return list[^1];
        }

        private void ShowCurrentPrompt()
        {
            TxtAnswer.Text = "";
            if (_current == null)
            {
                TxtPrompt.Text = "—";
                LblDifficulty.Content = "Poziom: -";
                return;
            }
            bool polishToEnglish = ComboDirection.SelectedIndex == 0;
            TxtPrompt.Text = polishToEnglish ? _current.Polish : _current.English;
            LblDifficulty.Content = $"Poziom: {_current.Difficulty}";
            LblProgress.Content = $"{_selectedSet?.Words.IndexOf(_current) + 1 ?? 0} / {_selectedSet?.Words.Count ?? 0}";
            TxtAnswer.Focus();
        }

        private void BtnShowAnswer_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            bool polishToEnglish = ComboDirection.SelectedIndex == 0;
            var correct = polishToEnglish ? _current.English : _current.Polish;
            MessageBox.Show(correct, "Prawidłowa odpowiedź", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnCheck_Click(object sender, RoutedEventArgs e) => CheckAnswer();

        private void TxtAnswer_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) CheckAnswer();
        }

        private void CheckAnswer()
        {
            if (_current == null) return;
            var given = TxtAnswer.Text.Trim();
            bool polishToEnglish = ComboDirection.SelectedIndex == 0;
            var expected = (polishToEnglish ? _current.English : _current.Polish).Trim();
            bool correct = string.Equals(given, expected, StringComparison.OrdinalIgnoreCase);

            if (correct)
            {
                _current.CorrectCount++;
                MessageBox.Show("Dobrze!", "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                if (_testMode) _testCorrect++;
            }
            else
            {
                _current.IncorrectCount++;
                _stats.RegisterIncorrect(_current);
                MessageBox.Show($"Źle. Poprawna odpowiedź: {expected}", "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            if (_testMode) _testQuestions++;
            UpdateUi();

            if (_testMode) NextWord();
        }

        private void UpdateUi()
        {
            LblSetInfo.Text = _selectedSet != null ? $"Zestaw: {_selectedSet.Name}" : "Brak zestawu";
            LblTotals.Text = _selectedSet != null ? $"Słów w zestawie: {_selectedSet.Words.Count}" : "Słów w zestawie: 0";
            LblTestsCount.Text = $"Testy: {_stats.TestsPerformed}";
            LblAccuracy.Text = $"Dokładność: {_stats.GetAccuracyPercent():F1} %";
            LblTestInfo.Text = _testMode ? "Test aktywny" : "Test nieaktywny";
            LblScore.Text = $"Wynik: {_testCorrect} / {_testQuestions}";
            ListErrors.Items.Clear();
            foreach (var (word, cnt) in _stats.GetTopErrors(_sets))
            {
                ListErrors.Items.Add($"{word.Polish} — {word.English}  ({cnt} błędów)");
            }
        }

        private void ResetRoundState()
        {
            _current = null;
            TxtPrompt.Text = "—";
            TxtAnswer.Text = "";
            UpdateUi();
        }

        private void BtnMarkEasy_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            _current.Difficulty = Difficulty.Easy;
            UpdateUi();
        }

        private void BtnMarkMedium_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            _current.Difficulty = Difficulty.Medium;
            UpdateUi();
        }

        private void BtnMarkHard_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            _current.Difficulty = Difficulty.Hard;
            UpdateUi();
        }

        private void BtnAddWord_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSet == null) { MessageBox.Show("Wybierz zestaw."); return; }
            var dlg = new EditWordWindow();
            dlg.Owner = this;
            if (dlg.ShowDialog() == true)
            {
                var w = new WordEntry
                {
                    Polish = dlg.Polish,
                    English = dlg.English,
                    Difficulty = Enum.TryParse<Difficulty>(dlg.Difficulty, out var d) ? d : Difficulty.Medium
                };
                _selectedSet.Words.Add(w);
                ListWords.Items.Refresh();
                UpdateUi();
            }
        }

        private void BtnEditWord_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSet == null) { MessageBox.Show("Wybierz zestaw."); return; }
            if (ListWords.SelectedItem is not WordEntry sel) { MessageBox.Show("Wybierz słówko do edycji."); return; }
            var dlg = new EditWordWindow(sel.Polish, sel.English, sel.Difficulty.ToString());
            dlg.Owner = this;
            if (dlg.ShowDialog() == true)
            {
                sel.Polish = dlg.Polish;
                sel.English = dlg.English;
                sel.Difficulty = Enum.TryParse<Difficulty>(dlg.Difficulty, out var d) ? d : sel.Difficulty;
                ListWords.Items.Refresh();
                UpdateUi();
            }
        }

        private void BtnDeleteWord_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSet == null) { MessageBox.Show("Wybierz zestaw."); return; }
            if (ListWords.SelectedItem is not WordEntry sel) { MessageBox.Show("Wybierz słówko do usunięcia."); return; }
            if (MessageBox.Show($"Usuń słówko: {sel.Polish} — {sel.English}?", "Potwierdź", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _selectedSet.Words.Remove(sel);
                ListWords.Items.Refresh();
                UpdateUi();
            }
        }
    }
}