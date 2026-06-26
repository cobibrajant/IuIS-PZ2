using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using NetworkService.Model;
using NetworkService.ViewModel;

namespace NetworkService.Views
{
    public partial class MeasurementGraphView : UserControl
    {
        // Margine oko povrsine za crtanje (prostor za oznake na osama).
        private const double LeftMargin = 38;
        private const double RightMargin = 12;
        private const double TopMargin = 12;
        private const double BottomMargin = 28;
        private const int YTickCount = 5;

        // Boje za validne i nevalidne (van opsega 5-16 MP) vrednosti.
        private readonly Brush _validBrush = new SolidColorBrush(Color.FromRgb(0x5B, 0x7C, 0x99));
        private readonly Brush _invalidBrush = Brushes.Red;
        private readonly Brush _axisBrush = Brushes.Black;
        private readonly Brush _gridBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0));

        private MeasurementGraphViewModel _viewModel;

        public MeasurementGraphView()
        {
            InitializeComponent();

            DataContextChanged += OnDataContextChanged;
            PlotCanvas.SizeChanged += (s, e) => DrawGraph();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            _viewModel = e.NewValue as MeasurementGraphViewModel;

            if (_viewModel != null)
            {
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            }

            DrawGraph();
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            // Kada se promene merenja (novi podaci ili promena izabranog entiteta) - precrtaj.
            if (e.PropertyName == nameof(MeasurementGraphViewModel.Measurements))
            {
                DrawGraph();
            }
        }

        private void DrawGraph()
        {
            PlotCanvas.Children.Clear();

            double width = PlotCanvas.ActualWidth;
            double height = PlotCanvas.ActualHeight;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            List<MeasurementRecord> measurements = _viewModel?.Measurements;
            if (measurements == null || measurements.Count == 0)
            {
                DrawMessage(width, height,
                    _viewModel?.SelectedEntity == null
                        ? "Select an entity."
                        : "No measurements for the selected entity.");
                return;
            }

            double plotLeft = LeftMargin;
            double plotRight = width - RightMargin;
            double plotTop = TopMargin;
            double plotBottom = height - BottomMargin;
            double plotWidth = plotRight - plotLeft;
            double plotHeight = plotBottom - plotTop;

            // Maksimum Y-ose: zaokruzeno navise, minimalno do gornje validne granice (16 MP),
            // da bi se barovi i granica validnosti smisleno videli.
            double maxValue = 0;
            foreach (var m in measurements)
            {
                if (m.Value > maxValue)
                {
                    maxValue = m.Value;
                }
            }
            double axisMax = Math.Max(Math.Ceiling(maxValue), Entity.MaxValidValue);

            DrawAxes(plotLeft, plotTop, plotBottom, plotRight, plotHeight, axisMax);
            DrawBars(measurements, plotLeft, plotBottom, plotWidth, plotHeight, axisMax);
        }

        private void DrawAxes(double plotLeft, double plotTop, double plotBottom, double plotRight,
            double plotHeight, double axisMax)
        {
            PlotCanvas.Children.Add(CreateLine(plotLeft, plotTop, plotLeft, plotBottom, _axisBrush, 1.5));
            PlotCanvas.Children.Add(CreateLine(plotLeft, plotBottom, plotRight, plotBottom, _axisBrush, 1.5));

            for (int i = 0; i <= YTickCount; i++)
            {
                double fraction = (double)i / YTickCount;
                double y = plotBottom - fraction * plotHeight;
                double value = axisMax * fraction;

                if (i > 0)
                {
                    PlotCanvas.Children.Add(CreateLine(plotLeft, y, plotRight, y, _gridBrush, 1));
                }

                var label = new TextBlock
                {
                    Text = value.ToString("0.#", CultureInfo.InvariantCulture),
                    FontSize = 10,
                    Foreground = _axisBrush
                };
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(label, plotLeft - label.DesiredSize.Width - 4);
                Canvas.SetTop(label, y - label.DesiredSize.Height / 2);
                PlotCanvas.Children.Add(label);
            }
        }

        private void DrawBars(List<MeasurementRecord> measurements, double plotLeft, double plotBottom,
            double plotWidth, double plotHeight, double axisMax)
        {
            int count = measurements.Count;
            double slotWidth = plotWidth / count;
            double barWidth = slotWidth * 0.5;

            for (int i = 0; i < count; i++)
            {
                MeasurementRecord m = measurements[i];
                double slotCenter = plotLeft + slotWidth * (i + 0.5);
                double barHeight = axisMax > 0 ? (m.Value / axisMax) * plotHeight : 0;
                double barLeft = slotCenter - barWidth / 2;
                double barTop = plotBottom - barHeight;

                var bar = new Rectangle
                {
                    Width = barWidth,
                    Height = barHeight,
                    Fill = m.IsValid ? _validBrush : _invalidBrush
                };
                Canvas.SetLeft(bar, barLeft);
                Canvas.SetTop(bar, barTop);
                PlotCanvas.Children.Add(bar);

                var timeLabel = new TextBlock
                {
                    Text = m.Time.ToString("HH:mm", CultureInfo.InvariantCulture),
                    FontSize = 10,
                    Foreground = _axisBrush
                };
                timeLabel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(timeLabel, slotCenter - timeLabel.DesiredSize.Width / 2);
                Canvas.SetTop(timeLabel, plotBottom + 6);
                PlotCanvas.Children.Add(timeLabel);
            }
        }

        private void DrawMessage(double width, double height, string message)
        {
            var label = new TextBlock
            {
                Text = message,
                FontSize = 13,
                Foreground = Brushes.Gray
            };
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label, (width - label.DesiredSize.Width) / 2);
            Canvas.SetTop(label, (height - label.DesiredSize.Height) / 2);
            PlotCanvas.Children.Add(label);
        }

        private Line CreateLine(double x1, double y1, double x2, double y2, Brush stroke, double thickness)
        {
            return new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = stroke,
                StrokeThickness = thickness
            };
        }
    }
}
