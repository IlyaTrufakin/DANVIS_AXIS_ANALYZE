using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace DANVIS_AXIS_ANALYZE
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private List<MotionStep> _data = new List<MotionStep>();
        private int _startIndex;
        private int _endIndex;
        private int _hoverIndex = -1;

        private float _c1Min, _c1Max;
        private float _c2Min, _c2Max;
        private float _x5Min, _x5Max;
        private float _x6Min, _x6Max;

        public List<MotionStep> Data
        {
            get => _data;
            set { _data = value; OnPropertyChanged(); }
        }

        public int StartIndex
        {
            get => _startIndex;
            set { _startIndex = value; OnPropertyChanged(); }
        }

        public int EndIndex
        {
            get => _endIndex;
            set { _endIndex = value; OnPropertyChanged(); }
        }

        public int HoverIndex
        {
            get => _hoverIndex;
            set { _hoverIndex = value; OnPropertyChanged(); }
        }

        public float C1Min { get => _c1Min; set { _c1Min = value; OnPropertyChanged(); } }
        public float C1Max { get => _c1Max; set { _c1Max = value; OnPropertyChanged(); } }
        public float C2Min { get => _c2Min; set { _c2Min = value; OnPropertyChanged(); } }
        public float C2Max { get => _c2Max; set { _c2Max = value; OnPropertyChanged(); } }
        public float X5Min { get => _x5Min; set { _x5Min = value; OnPropertyChanged(); } }
        public float X5Max { get => _x5Max; set { _x5Max = value; OnPropertyChanged(); } }
        public float X6Min { get => _x6Min; set { _x6Min = value; OnPropertyChanged(); } }
        public float X6Max { get => _x6Max; set { _x6Max = value; OnPropertyChanged(); } }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            // Assign ValueSelectors for each axis chart
            ChartC1.ValueSelector = step => step.C1;
            ChartC2.ValueSelector = step => step.C2;
            ChartX5.ValueSelector = step => step.X5;
            ChartX6.ValueSelector = step => step.X6;

            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Auto-load D:\DEFAULT.txt if it exists
            string defaultPath = @"D:\DEFAULT.txt";
            if (File.Exists(defaultPath))
            {
                LoadFile(defaultPath);
            }
        }

        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                Title = "Select Motion Log File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LoadFile(openFileDialog.FileName);
            }
        }

        private void LoadFile(string filePath)
        {
            try
            {
                var list = new List<MotionStep>();
                // Match lines of format: [Index]. Elem: [int]; C1_Pos: [float]; C2_Pos:[float]; X5_Pos:[float]; X6_Pos:[float];
                // Supports scientific notation if present. Does not require the trailing "END;" to be complete since some lines end in "EN"
                var regex = new Regex(@"^\s*(?<index>\d+)\.\s+Elem:\s*(?<elem>-?\d+);\s+C1_Pos:\s*(?<c1>[-+eE\d.]+);\s+C2_Pos:\s*(?<c2>[-+eE\d.]+);\s+X5_Pos:\s*(?<x5>[-+eE\d.]+);\s+X6_Pos:\s*(?<x6>[-+eE\d.]+)", RegexOptions.Compiled);

                using (var reader = new StreamReader(filePath))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        line = line.Replace("\0", "").Trim();
                        var match = regex.Match(line);
                        if (match.Success)
                        {
                            list.Add(new MotionStep
                            {
                                Index = int.Parse(match.Groups["index"].Value),
                                ElementNumber = int.Parse(match.Groups["elem"].Value),
                                C1 = ParseFloatSafely(match.Groups["c1"].Value),
                                C2 = ParseFloatSafely(match.Groups["c2"].Value),
                                X5 = ParseFloatSafely(match.Groups["x5"].Value),
                                X6 = ParseFloatSafely(match.Groups["x6"].Value)
                            });
                        }
                    }
                }

                if (list.Count == 0)
                {
                    MessageBox.Show("No valid motion log data found in file. Please check file format.", "Parsing Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                CorrectDataAnomalies(list);

                // Compute overall boundaries for Y axis scaling
                C1Min = list.Min(item => item.C1); C1Max = list.Max(item => item.C1);
                C2Min = list.Min(item => item.C2); C2Max = list.Max(item => item.C2);
                X5Min = list.Min(item => item.X5); X5Max = list.Max(item => item.X5);
                X6Min = list.Min(item => item.X6); X6Max = list.Max(item => item.X6);

                Data = list;

                // Update slider limits based on actual count
                sliderZoom.Maximum = Math.Min(2000, Data.Count);
                if (sliderZoom.Maximum < sliderZoom.Minimum) sliderZoom.Minimum = 5;

                // Update UI text
                txtFileName.Text = Path.GetFileName(filePath) ?? "Unknown File";
                txtFileStats.Text = $"Total steps: {Data.Count:N0} | Elements: {Data.Min(i => i.ElementNumber)}..{Data.Max(i => i.ElementNumber)}";

                // Initialize viewport
                UpdateViewport();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load file: {ex.Message}", "Error Loading File", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateViewport()
        {
            if (Data == null || Data.Count == 0) return;

            if (chkFitToWidth.IsChecked == true)
            {
                StartIndex = 0;
                EndIndex = Data.Count - 1;
                graphScrollBar.Visibility = Visibility.Collapsed;
                panelZoom.Visibility = Visibility.Collapsed;
            }
            else
            {
                graphScrollBar.Visibility = Visibility.Visible;
                panelZoom.Visibility = Visibility.Visible;

                int zoomPoints = (int)sliderZoom.Value;
                int maxScroll = Math.Max(0, Data.Count - zoomPoints);

                graphScrollBar.Maximum = maxScroll;
                graphScrollBar.ViewportSize = zoomPoints;

                // Bind slider/scrollbar values
                int currentScroll = (int)graphScrollBar.Value;
                if (currentScroll > maxScroll)
                {
                    currentScroll = maxScroll;
                    graphScrollBar.Value = currentScroll;
                }

                StartIndex = currentScroll;
                EndIndex = Math.Min(Data.Count - 1, StartIndex + zoomPoints - 1);
            }
        }

        private void chkFitToWidth_Changed(object sender, RoutedEventArgs e)
        {
            UpdateViewport();
        }

        private void sliderZoom_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (lblZoomVal != null)
            {
                lblZoomVal.Text = ((int)sliderZoom.Value).ToString();
            }
            UpdateViewport();
        }

        private void graphScrollBar_Scroll(object sender, System.Windows.Controls.Primitives.ScrollEventArgs e)
        {
            UpdateViewport();
        }

        private void ChartsGrid_MouseMove(object sender, MouseEventArgs e)
        {
            if (Data == null || Data.Count == 0) return;

            double mouseX = e.GetPosition(ChartsGrid).X;
            double leftMargin = 60;
            double rightMargin = 20;
            double plotW = ChartsGrid.ActualWidth - leftMargin - rightMargin;

            if (plotW > 0 && mouseX >= leftMargin && mouseX <= ChartsGrid.ActualWidth - rightMargin)
            {
                double ratio = (mouseX - leftMargin) / plotW;
                int index = StartIndex + (int)Math.Round(ratio * (EndIndex - StartIndex));
                HoverIndex = Math.Clamp(index, StartIndex, EndIndex);

                // Update live text
                MotionStep step = Data[HoverIndex];
                txtLiveCoordinate.Text = $"Idx: {step.Index} | C1: {step.C1:F4} | C2: {step.C2:F4} | X5: {step.X5:F4} | X6: {step.X6:F4} | Elem: {step.ElementNumber}";
            }
            else
            {
                ClearHover();
            }
        }

        private void ChartsGrid_MouseLeave(object sender, MouseEventArgs e)
        {
            ClearHover();
        }

        private void ClearHover()
        {
            HoverIndex = -1;
            txtLiveCoordinate.Text = "Hover over graph to view coordinates";
        }

        private void ChartsGrid_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Data == null || Data.Count == 0) return;

            // Handle zoom via scroll wheel
            if (chkFitToWidth.IsChecked == true)
            {
                // Toggle zoom mode on wheel scroll if fully zoomed out
                chkFitToWidth.IsChecked = false;
                sliderZoom.Value = Math.Max(sliderZoom.Minimum, Math.Min(sliderZoom.Maximum, Data.Count / 2));
            }

            double change = e.Delta > 0 ? -0.1 : 0.1; // zoom in / zoom out
            int currentZoom = (int)sliderZoom.Value;
            int newZoom = Math.Max((int)sliderZoom.Minimum, Math.Min((int)sliderZoom.Maximum, currentZoom + (int)(currentZoom * change)));

            if (newZoom != currentZoom)
            {
                // Capture the current hovered index before zooming to keep it centered
                int hoverIndexBefore = HoverIndex != -1 ? HoverIndex : (StartIndex + EndIndex) / 2;

                sliderZoom.Value = newZoom;

                // Adjust scrollbar value so that the hover point stays roughly in the same position
                double relativeRatio = 0.5;
                if (HoverIndex != -1 && EndIndex > StartIndex)
                {
                    relativeRatio = (double)(HoverIndex - StartIndex) / (EndIndex - StartIndex);
                }

                int newStart = Math.Max(0, hoverIndexBefore - (int)(newZoom * relativeRatio));
                int maxScroll = Math.Max(0, Data.Count - newZoom);
                newStart = Math.Min(newStart, maxScroll);

                graphScrollBar.Value = newStart;
                UpdateViewport();

                // Re-trigger hover update
                ChartsGrid_MouseMove(ChartsGrid, e);
            }
        }

        private static float ParseFloatSafely(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0f;

            // If it ends with E/e or E-/e- or E+/e+, append '0' so float.Parse doesn't fail
            if (s.EndsWith("e", StringComparison.OrdinalIgnoreCase) ||
                s.EndsWith("e-", StringComparison.OrdinalIgnoreCase) ||
                s.EndsWith("e+", StringComparison.OrdinalIgnoreCase))
            {
                s += "0";
            }

            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
            {
                return val;
            }
            return 0f;
        }

        private void CorrectDataAnomalies(List<MotionStep> list)
        {
            if (list == null || list.Count == 0) return;

            // Correct C1
            float[] c1Vals = list.Select(s => s.C1).ToArray();
            CorrectValues(c1Vals);
            for (int i = 0; i < list.Count; i++) list[i].C1 = c1Vals[i];

            // Correct C2
            float[] c2Vals = list.Select(s => s.C2).ToArray();
            CorrectValues(c2Vals);
            for (int i = 0; i < list.Count; i++) list[i].C2 = c2Vals[i];

            // Correct X5
            float[] x5Vals = list.Select(s => s.X5).ToArray();
            CorrectValues(x5Vals);
            for (int i = 0; i < list.Count; i++) list[i].X5 = x5Vals[i];

            // Correct X6
            float[] x6Vals = list.Select(s => s.X6).ToArray();
            CorrectValues(x6Vals);
            for (int i = 0; i < list.Count; i++) list[i].X6 = x6Vals[i];
        }

        private void CorrectValues(float[] vals)
        {
            int n = vals.Length;

            // Forward pass
            for (int i = 1; i < n; i++)
            {
                float raw = vals[i];
                float prev = vals[i - 1];
                float absRaw = Math.Abs(raw);
                float absPrev = Math.Abs(prev);

                if (absRaw > 0.1f && absPrev < 0.01f && absPrev > 0.0f)
                {
                    float bestVal = raw;
                    float minDiff = Math.Abs(raw - prev);

                    for (int exponent = 4; exponent <= 8; exponent++)
                    {
                        float candidate = raw * (float)Math.Pow(10, -exponent);
                        float diff = Math.Abs(candidate - prev);
                        if (diff < minDiff)
                        {
                            minDiff = diff;
                            bestVal = candidate;
                        }
                    }
                    vals[i] = bestVal;
                }
            }

            // Backward pass
            for (int i = n - 2; i >= 0; i--)
            {
                float raw = vals[i];
                float next = vals[i + 1];
                float absRaw = Math.Abs(raw);
                float absNext = Math.Abs(next);

                if (absRaw > 0.1f && absNext < 0.01f && absNext > 0.0f)
                {
                    float bestVal = raw;
                    float minDiff = Math.Abs(raw - next);

                    for (int exponent = 4; exponent <= 8; exponent++)
                    {
                        float candidate = raw * (float)Math.Pow(10, -exponent);
                        float diff = Math.Abs(candidate - next);
                        if (diff < minDiff)
                        {
                            minDiff = diff;
                            bestVal = candidate;
                        }
                    }
                    vals[i] = bestVal;
                }
            }
        }

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        #endregion
    }
}