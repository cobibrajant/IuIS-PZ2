using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace NetworkService.Helpers
{
    public class ToastTypeToBrushConverter : IValueConverter
    {
        private static readonly SolidColorBrush SuccessBrush = new SolidColorBrush(Color.FromRgb(0x3C, 0x8C, 0x5A));
        private static readonly SolidColorBrush WarningBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0x7A, 0x2E));
        private static readonly SolidColorBrush ErrorBrush = new SolidColorBrush(Color.FromRgb(0xB3, 0x3A, 0x3A));
        private static readonly SolidColorBrush InfoBrush = new SolidColorBrush(Color.FromRgb(0x46, 0x64, 0x7D));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ToastType type)
            {
                switch (type)
                {
                    case ToastType.Success:
                        return SuccessBrush;
                    case ToastType.Warning:
                        return WarningBrush;
                    case ToastType.Error:
                        return ErrorBrush;
                    default:
                        return InfoBrush;
                }
            }

            return InfoBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
