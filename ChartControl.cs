using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace DANVIS_AXIS_ANALYZE
{
    public class ChartControl : FrameworkElement
    {
        public static readonly DependencyProperty DataProperty =
            DependencyProperty.Register(nameof(Data), typeof(List<MotionStep>), typeof(ChartControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty StartIndexProperty =
            DependencyProperty.Register(nameof(StartIndex), typeof(int), typeof(ChartControl),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty EndIndexProperty =
            DependencyProperty.Register(nameof(EndIndex), typeof(int), typeof(ChartControl),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty GlobalMinProperty =
            DependencyProperty.Register(nameof(GlobalMin), typeof(float), typeof(ChartControl),
                new FrameworkPropertyMetadata(0.0f, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty GlobalMaxProperty =
            DependencyProperty.Register(nameof(GlobalMax), typeof(float), typeof(ChartControl),
                new FrameworkPropertyMetadata(1.0f, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty HoverIndexProperty =
            DependencyProperty.Register(nameof(HoverIndex), typeof(int), typeof(ChartControl),
                new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty AxisNameProperty =
            DependencyProperty.Register(nameof(AxisName), typeof(string), typeof(ChartControl),
                new FrameworkPropertyMetadata("Axis", FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty LineColorProperty =
            DependencyProperty.Register(nameof(LineColor), typeof(Brush), typeof(ChartControl),
                new FrameworkPropertyMetadata(Brushes.DodgerBlue, FrameworkPropertyMetadataOptions.AffectsRender));

        public List<MotionStep> Data
        {
            get => (List<MotionStep>)GetValue(DataProperty);
            set => SetValue(DataProperty, value);
        }

        public int StartIndex
        {
            get => (int)GetValue(StartIndexProperty);
            set => SetValue(StartIndexProperty, value);
        }

        public int EndIndex
        {
            get => (int)GetValue(EndIndexProperty);
            set => SetValue(EndIndexProperty, value);
        }

        public float GlobalMin
        {
            get => (float)GetValue(GlobalMinProperty);
            set => SetValue(GlobalMinProperty, value);
        }

        public float GlobalMax
        {
            get => (float)GetValue(GlobalMaxProperty);
            set => SetValue(GlobalMaxProperty, value);
        }

        public int HoverIndex
        {
            get => (int)GetValue(HoverIndexProperty);
            set => SetValue(HoverIndexProperty, value);
        }

        public string AxisName
        {
            get => (string)GetValue(AxisNameProperty);
            set => SetValue(AxisNameProperty, value);
        }

        public Brush LineColor
        {
            get => (Brush)GetValue(LineColorProperty);
            set => SetValue(LineColorProperty, value);
        }

        public Func<MotionStep, float>? ValueSelector { get; set; }

        private readonly Typeface _typeface = new Typeface("Segoe UI");

        protected override void OnRender(DrawingContext dc)
        {
            double w = RenderSize.Width;
            double h = RenderSize.Height;

            // Draw clean background
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(25, 25, 27)), null, new Rect(0, 0, w, h));

            if (w < 100 || h < 40) return;

            double leftMargin = 60;
            double rightMargin = 20;
            double topMargin = 15;
            double bottomMargin = 15;

            double plotW = w - leftMargin - rightMargin;
            double plotH = h - topMargin - bottomMargin;

            // Border of plot area
            Pen borderPen = new Pen(new SolidColorBrush(Color.FromRgb(45, 45, 48)), 1.0);
            dc.DrawRectangle(null, borderPen, new Rect(leftMargin, topMargin, plotW, plotH));

            if (Data == null || Data.Count == 0 || ValueSelector == null)
            {
                // Draw placeholder
                FormattedText placeholder = new FormattedText("No Data Loaded",
                    CultureInfo.CurrentCulture, FlowDirection.LeftToRight, _typeface, 14, Brushes.Gray,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(placeholder, new Point((w - placeholder.Width) / 2, (h - placeholder.Height) / 2));
                return;
            }

            int start = Math.Max(0, StartIndex);
            int end = Math.Min(Data.Count - 1, EndIndex);
            if (start >= end) return;

            float minVal = GlobalMin;
            float maxVal = GlobalMax;

            // Add margin to Y axis if constant
            if (Math.Abs(maxVal - minVal) < 1e-5)
            {
                minVal -= 1.0f;
                maxVal += 1.0f;
            }
            else
            {
                float pad = (maxVal - minVal) * 0.05f;
                minVal -= pad;
                maxVal += pad;
            }

            // Draw Y-axis grid lines and labels
            Pen gridPen = new Pen(new SolidColorBrush(Color.FromRgb(40, 40, 42)), 1.0)
            {
                DashStyle = DashStyles.Dash
            };

            int gridDivisions = 4;
            for (int k = 0; k <= gridDivisions; k++)
            {
                float ratio = (float)k / gridDivisions;
                double y = topMargin + plotH * (1.0 - ratio);
                float val = minVal + ratio * (maxVal - minVal);

                if (k > 0 && k < gridDivisions)
                {
                    dc.DrawLine(gridPen, new Point(leftMargin, y), new Point(w - rightMargin, y));
                }

                // Draw Y-value label
                string lblText = val.ToString("F2", CultureInfo.InvariantCulture);
                FormattedText labelText = new FormattedText(lblText,
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _typeface, 10, Brushes.DarkGray,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(labelText, new Point(leftMargin - labelText.Width - 5, y - labelText.Height / 2));
            }

            // Draw Axis Name
            FormattedText axisNameText = new FormattedText(AxisName,
                CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(_typeface.FontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                11, LineColor, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(axisNameText, new Point(leftMargin + 10, topMargin + 5));

            // Generate geometry for the graph line
            int pointsCount = end - start + 1;
            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext ctx = geometry.Open())
            {
                double firstX = leftMargin + plotW * 0 / (pointsCount - 1);
                double firstY = topMargin + plotH * (1.0 - (ValueSelector(Data[start]) - minVal) / (maxVal - minVal));
                ctx.BeginFigure(new Point(firstX, firstY), false, false);

                for (int i = 1; i < pointsCount; i++)
                {
                    int dataIdx = start + i;
                    double x = leftMargin + plotW * i / (pointsCount - 1);
                    double y = topMargin + plotH * (1.0 - (ValueSelector(Data[dataIdx]) - minVal) / (maxVal - minVal));
                    ctx.LineTo(new Point(x, y), true, true);
                }
            }

            Pen graphPen = new Pen(LineColor, 1.5);
            dc.DrawGeometry(null, graphPen, geometry);

            // Draw Hover Tracker
            int hover = HoverIndex;
            if (hover >= start && hover <= end)
            {
                double hoverRatio = (double)(hover - start) / (end - start);
                double hoverX = leftMargin + hoverRatio * plotW;
                float hoverVal = ValueSelector(Data[hover]);
                double hoverY = topMargin + plotH * (1.0 - (hoverVal - minVal) / (maxVal - minVal));

                // Draw vertical line across chart
                Pen trackerPen = new Pen(new SolidColorBrush(Color.FromRgb(200, 50, 50)), 1.0)
                {
                    DashStyle = DashStyles.Dash
                };
                dc.DrawLine(trackerPen, new Point(hoverX, topMargin), new Point(hoverX, h - bottomMargin));

                // Draw data point highlight
                dc.DrawEllipse(Brushes.Tomato, new Pen(Brushes.White, 1.0), new Point(hoverX, hoverY), 4, 4);

                // Draw tooltip value text in upper-right corner of the chart
                string valText = $"{AxisName}: {hoverVal:F4}";
                FormattedText tooltip = new FormattedText(valText,
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(_typeface.FontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                    11, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);

                // Draw a nice dark background box for tooltip
                Rect tooltipRect = new Rect(w - rightMargin - tooltip.Width - 10, topMargin + 5, tooltip.Width + 6, tooltip.Height + 2);
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(180, 10, 10, 10)), null, tooltipRect);
                dc.DrawText(tooltip, new Point(tooltipRect.X + 3, tooltipRect.Y + 1));
            }
        }
    }
}
