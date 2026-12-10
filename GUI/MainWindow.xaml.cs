using System;
using System.Windows.Media;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading; // Added for DispatcherTimer

namespace Diagnostics_GUI
{
    public partial class MainWindow : Window
    {
        private readonly string folderPath = @"C:\Users\LaurelToro\Desktop\Diagnostics";
        private FileSystemWatcher watcher;
        private DispatcherTimer uiTimer;
        private DateTime? lastFileTime = null;

        public MainWindow()
        {
            InitializeComponent();
            LoadLatestDiagnostics();
            StartFolderWatcher();
            UpdateServerStatus();
            StartTimeTracker();
        }

        private void StartTimeTracker()
        {
            uiTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            uiTimer.Tick += (s, e) => UpdateTimeInfo();
            uiTimer.Start();

            UpdateTimeInfo();
        }

        private void UpdateTimeInfo()
        {
            if (lastFileTime == null)
            {
                Time.Text = "No diagnostic files found.";
                return;
            }

            TimeSpan elapsed = DateTime.Now - lastFileTime.Value;
            DateTime nextExpected = lastFileTime.Value.AddHours(1);
            TimeSpan timeUntilNext = nextExpected - DateTime.Now;

            string elapsedText = $"{(int)elapsed.TotalMinutes}m {elapsed.Seconds}s ago";

            string nextText = timeUntilNext.TotalSeconds > 0
                ? $"Next expected around {nextExpected:HH:mm} (in {(int)timeUntilNext.TotalMinutes}m)"
                : $"Overdue (expected around {nextExpected:HH:mm})";

            Time.Text = $"Last file: {elapsedText} | {nextText}";
        }

        private void UpdateServerStatus()
        {
            Process[] processes = Process.GetProcessesByName("SocketTCPTest");
            bool isRunning = processes.Length > 0;

            foreach (var process in processes)
            {
                process.Dispose();
            }

            Server_Info.Text = isRunning ? "Server is running" : "Server is offline";
            Server_Info.Foreground = isRunning ? System.Windows.Media.Brushes.Green : System.Windows.Media.Brushes.Red;
        }

        private void StartFolderWatcher()
        {
            if (!Directory.Exists(folderPath)) return;

            watcher = new FileSystemWatcher(folderPath, "*.txt")
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite,
                EnableRaisingEvents = true
            };

            watcher.Created += OnFolderChanged;
            watcher.Changed += OnFolderChanged;
        }

        private async void OnFolderChanged(object sender, FileSystemEventArgs e)
        {
            await Task.Delay(300);

            Dispatcher.Invoke(() =>
            {
                LoadLatestDiagnostics();
            });
        }

        private void LoadLatestDiagnostics()
        {
            if (!Directory.Exists(folderPath))
            {
                MessageBox.Show("Folder not found: " + folderPath);
                return;
            }

            var latest5Files = new DirectoryInfo(folderPath)
                .GetFiles("*.txt")
                .OrderByDescending(f => f.LastWriteTime)
                .Take(5)
                .ToList();

            if (latest5Files.Any())
            {
                lastFileTime = latest5Files.First().LastWriteTime;
            }
            else
            {
                lastFileTime = null;
            }
            UpdateTimeInfo();

            var dataList = new ObservableCollection<DiagnosticEntry>();

            foreach (var file in latest5Files)
            {
                try
                {
                    dataList.Add(ParseDiagnosticFile(file.FullName));
                }
                catch (IOException)
                {
                }
            }

            Diagnostics.ItemsSource = dataList;
        }

        private DiagnosticEntry ParseDiagnosticFile(string filePath)
        {
            var entry = new DiagnosticEntry();
            string[] lines = File.ReadAllLines(filePath);

            bool readingHighCpu = false;
            var highCpuList = new List<string>();

            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("Report generated on:"))
                {
                    entry.ReportTime = GetValue(trimmed);
                }
                else if (trimmed.StartsWith("User Name:"))
                {
                    entry.UserName = GetValue(trimmed);
                }
                else if (trimmed.StartsWith("Average CPU Usage:"))
                {
                    entry.CPUUsage = GetValue(trimmed);
                }
                else if (trimmed.StartsWith("Free Space:"))
                {
                    entry.DiskSpace = GetValue(trimmed);
                }
                else if (trimmed.StartsWith("System Uptime:"))
                {
                    entry.SystemUptime = GetValue(trimmed);
                }
                else if (trimmed.StartsWith("High CPU Usage Readings:"))
                {
                    readingHighCpu = true;
                }
                else if (readingHighCpu)
                {
                    if (!string.IsNullOrWhiteSpace(trimmed))
                    {
                        highCpuList.Add(trimmed);
                    }
                }
            }

            entry.HighCpuWarnings = highCpuList.Count > 0
                ? string.Join(", ", highCpuList)
                : "None";

            return entry;
        }

        private string GetValue(string line)
        {
            int colonIndex = line.IndexOf(':');
            if (colonIndex != -1 && colonIndex + 1 < line.Length)
            {
                return line.Substring(colonIndex + 1).Trim();
            }
            return string.Empty;
        }

        private void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) { }
        private void TextBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void TextBox_TextChanged_1(object sender, TextChangedEventArgs e) { }
    }

    public class DiagnosticEntry
    {
        public string ReportTime { get; set; }
        public string UserName { get; set; }
        public string SystemUptime { get; set; }
        public string CPUUsage { get; set; }
        public string DiskSpace { get; set; }
        public string HighCpuWarnings { get; set; }
        public bool HasHighCpuWarning => !string.IsNullOrEmpty(HighCpuWarnings) && HighCpuWarnings != "None";
    }
}
