using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace DANVIS_AXIS_ANALYZE
{
    public class ElementZoneControl : FrameworkElement
    {
        public static readonly DependencyProperty DataProperty =
            DependencyProperty.Register(nameof(Data), typeof(List<MotionStep>), typeof(ElementZoneControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty StartIndexProperty =
            DependencyProperty.Register(nameof(StartIndex), typeof(int), typeof(ElementZoneControl),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty EndIndexProperty =
            DependencyProperty.Register(nameof(EndIndex), typeof(int), typeof(ElementZoneControl),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty HoverIndexProperty =
            DependencyProperty.Register(nameof(HoverIndex), typeof(int), typeof(ElementZoneControl),
                new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.AffectsRender));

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

        public int HoverIndex
        {
            get => (int)GetValue(HoverIndexProperty);
            set => SetValue(HoverIndexProperty, value);
        }

        private readonly Typeface _typeface = new Typeface("Segoe UI");

        // Premium dark mode palette for element zones
        private static readonly Color[] Palette = new Color[]
        {
            Color.FromRgb(46, 117, 89),    // Emerald
            Color.FromRgb(38, 90, 134),    // Cobalt
            Color.FromRgb(163, 73, 56),    // Terracotta
            Color.FromRgb(115, 61, 130),   // Violet
            Color.FromRgb(161, 110, 39),   // Bronze
            Color.FromRgb(39, 110, 110),   // Deep Cyan
            Color.FromRgb(95, 95, 110)     // Charcoal
        };

        private Brush GetBrushForElement(int elementNumber)
        {
            int idx = Math.Abs(elementNumber) % Palette.Length;
            Color c = Palette[idx];
            // 70% opacity for nice blending
            c.A = 180;
            return new SolidColorBrush(c);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = RenderSize.Width;
            double h = RenderSize.Height;

            // Draw background matching charts
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(25, 25, 27)), null, new Rect(0, 0, w, h));

            if (w < 100 || h < 20) return;

            double leftMargin = 60;
            double rightMargin = 20;
            double topMargin = 5;
            double bottomMargin = 5;

            double plotW = w - leftMargin - rightMargin;
            double plotH = h - topMargin - bottomMargin;

            // Draw border
            Pen borderPen = new Pen(new SolidColorBrush(Color.FromRgb(45, 45, 48)), 1.0);
            dc.DrawRectangle(null, borderPen, new Rect(leftMargin, topMargin, plotW, plotH));

            if (Data == null || Data.Count == 0)
            {
                return;
            }

            int start = Math.Max(0, StartIndex);
            int end = Math.Min(Data.Count - 1, EndIndex);
            if (start >= end) return;

            int totalPoints = end - start + 1;

            // Find contiguous element segments in the current view
            int currentElem = Data[start].ElementNumber;
            int segmentStartIdx = start;

            for (int i = start + 1; i <= end; i++)
            {
                int elem = Data[i].ElementNumber;
                if (elem != currentElem)
                {
                    // Draw segment from segmentStartIdx to i-1
                    DrawSegment(dc, currentElem, segmentStartIdx - start, i - 1 - start, totalPoints, leftMargin, plotW, topMargin, plotH);
                    currentElem = elem;
                    segmentStartIdx = i;
                }
            }
            // Draw the final segment
            DrawSegment(dc, currentElem, segmentStartIdx - start, end - start, totalPoints, leftMargin, plotW, topMargin, plotH);

            // Draw Hover Tracker line to synchronize with charts
            int hover = HoverIndex;
            if (hover >= start && hover <= end)
            {
                double hoverRatio = (double)(hover - start) / (end - start);
                double hoverX = leftMargin + hoverRatio * plotW;

                Pen trackerPen = new Pen(new SolidColorBrush(Color.FromRgb(200, 50, 50)), 1.0)
                {
                    DashStyle = DashStyles.Dash
                };
                dc.DrawLine(trackerPen, new Point(hoverX, topMargin), new Point(hoverX, h - bottomMargin));

                // Draw highlighted element value
                string hoverText = $"Elem: {Data[hover].ElementNumber}";
                FormattedText tooltip = new FormattedText(hoverText,
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(_typeface.FontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                    10, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);

                Rect tooltipRect = new Rect(w - rightMargin - tooltip.Width - 10, topMargin + 2, tooltip.Width + 6, tooltip.Height + 2);
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(180, 10, 10, 10)), null, tooltipRect);
                dc.DrawText(tooltip, new Point(tooltipRect.X + 3, tooltipRect.Y + 1));
            }
        }

        private void DrawSegment(DrawingContext dc, int elemNum, int relStart, int relEnd, int totalPoints, 
            double leftMargin, double plotW, double topMargin, double plotH)
        {
            double xStart = leftMargin + plotW * relStart / (totalPoints - 1);
            // End coordinate extends to the start of the next pixel/point to fill the gap
            double xEnd = leftMargin + plotW * (relEnd + 1) / (totalPoints - 1);
            if (xEnd <= xStart) return;

            Brush fillBrush = GetBrushForElement(elemNum);
            Rect segmentRect = new Rect(xStart, topMargin, xEnd - xStart, plotH);
            
            // Draw filled block
            dc.DrawRectangle(fillBrush, null, segmentRect);

            // Draw right boundary line
            dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(25, 25, 27)), 1.0), 
                new Point(xEnd, topMargin), new Point(xEnd, topMargin + plotH));

            // Draw text centered in the block if it fits
            string text = $"Elem {elemNum}";
            FormattedText formattedText = new FormattedText(text,
                CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _typeface, 11, Brushes.White,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);

            if (segmentRect.Width > formattedText.Width + 10)
            {
                Point textPos = new Point(
                    xStart + (segmentRect.Width - formattedText.Width) / 2,
                    topMargin + (plotH - formattedText.Height) / 2
                );
                dc.DrawText(formattedText, textPos);
            }
            else if (segmentRect.Width > 20)
            {
                // Try shorter text if narrow
                string shortText = $"{elemNum}";
                FormattedText shortFormatted = new FormattedText(shortText,
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _typeface, 9, Brushes.White,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);

                if (segmentRect.Width > shortFormatted.Width + 4)
                {
                    Point textPos = new Point(
                        xStart + (segmentRect.Width - shortFormatted.Width) / 2,
                        topMargin + (plotH - shortFormatted.Height) / 2
                    );
                    dc.DrawText(shortFormatted, textPos);
                }
            }
        }
    }
}
