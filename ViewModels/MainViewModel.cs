using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using System.Windows;
using System.Windows.Input;
using TestTaskPKK.Models;
using TestTaskPKK.Services;
using System.Windows.Media;
using System.Text.RegularExpressions;

namespace TestTask.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<ResponsibleStat> Statistics { get; } = [];

        private string _rkkFilePath;
        public string RkkFilePath
        {
            get => _rkkFilePath;
            set { _rkkFilePath = value; OnPropertyChanged(); }
        }

        private string _appealFilePath;
        public string AppealFilePath
        {
            get => _appealFilePath;
            set { _appealFilePath = value; OnPropertyChanged(); }
        }

        private string _executionTime;
        public string ExecutionTime
        {
            get => _executionTime;
            set { _executionTime = value; OnPropertyChanged(); }
        }

        private string _selectedSortMode;
        public string SelectedSortMode
        {
            get => _selectedSortMode;
            set
            {
                _selectedSortMode = value;
                OnPropertyChanged();
                ApplySorting();
            }
        }

        public ICommand LoadRkkCommand { get; }
        public ICommand LoadAppealCommand { get; }
        public ICommand SaveReportCommand { get; }

        private readonly Stopwatch _stopwatch = new();
        private readonly ReportService _reportService = new();
        private readonly FileParserService _parser = new();

        public MainViewModel()
        {
            LoadRkkCommand = new RelayCommand(_ => LoadFile(isRkk: true));
            LoadAppealCommand = new RelayCommand(_ => LoadFile(isRkk: false));
            SaveReportCommand = new RelayCommand(_ => SaveReport(), _ => Statistics.Any());
        }
        private bool IsValidRkkFile(string path) =>
            Path.GetFileName(path).ToLower().Contains("rkk") ||
            Path.GetFileName(path).ToLower().Contains("pkk") ||
            Path.GetFileName(path).ToLower().Contains("ркк");

        private bool IsValidAppealFile(string path) =>
            Path.GetFileName(path).ToLower().Contains("obras") ||
            Path.GetFileName(path).ToLower().Contains("обращ") ||
            Path.GetFileName(path).ToLower().Contains("appeal");

        private void LoadFile(bool isRkk)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Текстовый документ (*.txt)|*.txt|Все файлы (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            if (isRkk && !IsValidRkkFile(dialog.FileName))
            {
                MessageBox.Show(
                    "Выбранный файл не похож на файл РКК.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (!isRkk && !IsValidAppealFile(dialog.FileName))
            {
                MessageBox.Show(
                    "Выбранный файл не похож на файл обращений.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (isRkk && dialog.FileName == RkkFilePath)
                return;

            if (!isRkk && dialog.FileName == AppealFilePath)
                return;

            if (isRkk)
                RkkFilePath = dialog.FileName;
            else
                AppealFilePath = dialog.FileName;

            if (!string.IsNullOrEmpty(RkkFilePath) && !string.IsNullOrEmpty(AppealFilePath))
                ProcessFiles();
        }

        private void ProcessFiles()
        {
            Statistics.Clear();
            _stopwatch.Restart();

            var result = _parser.Parse(RkkFilePath, AppealFilePath);

            foreach (var item in result)
                Statistics.Add(item);

            _stopwatch.Stop();
            ExecutionTime = _stopwatch.ElapsedMilliseconds.ToString();

            if (string.IsNullOrEmpty(SelectedSortMode))
            {
                SelectedSortMode = "По общему количеству документов";
            }
            else
            {
                ApplySorting();
            }
        }

        private void ApplySorting()
        {
            if (string.IsNullOrEmpty(SelectedSortMode))
                return;

            IEnumerable<ResponsibleStat> query = SelectedSortMode switch
            {
                "По фамилии ответственного" =>
                    Statistics.OrderByDescending(x => x.LastName()),

                "По количеству РКК" =>
                    Statistics.OrderByDescending(x => x.RkkCount)
                              .ThenByDescending(x => x.AppealCount)
                              .ThenBy(x => x.LastName()),

                "По количеству обращений" =>
                    Statistics.OrderByDescending(x => x.AppealCount)
                              .ThenByDescending(x => x.RkkCount)
                              .ThenBy(x => x.LastName()),

                "По общему количеству документов" =>
                    Statistics.OrderByDescending(x => x.Total)
                              .ThenByDescending(x => x.RkkCount)
                              .ThenBy(x => x.LastName()),

                _ => Statistics
            };

            var sorted = query.ToList();
            Statistics.Clear();
            foreach (var s in sorted)
                Statistics.Add(s);
        }

        private void SaveReport()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "RTF документ (*.rtf)|*.rtf|Текстовый документ (*.txt)|*.txt",
                FileName = "Report"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {

                if (Path.GetExtension(dialog.FileName).Equals(".rtf", StringComparison.OrdinalIgnoreCase))
                {
                    var doc = _reportService.BuildReport(Statistics, GetSortDescription());
                    _reportService.SaveToRtf(doc, dialog.FileName);
                }
                else if (Path.GetExtension(dialog.FileName).Equals(".txt", StringComparison.OrdinalIgnoreCase))
                {
                    _reportService.SaveToTxt(Statistics, GetSortDescription(), dialog.FileName);
                }
            }
            catch (IOException ex)
            {
                MessageBox.Show(
                    "Файл уже открыт в другой программе.\nЗакройте файл и попробуйте снова.\n\n" + ex.Message,
                    "Ошибка сохранения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private string GetSortDescription()
        {
            return SelectedSortMode switch
            {
                "По фамилии ответственного" =>
                    "по фамилии ответственного исполнителя",

                "По количеству РКК" =>
                    "по количеству РКК",

                "По количеству обращений" =>
                    "по количеству обращений",

                "По общему количеству документов" =>
                    "по общему количеству документов",

                _ => "не выбрана"
            };
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
