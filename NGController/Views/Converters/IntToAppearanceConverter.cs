using System;
using System.Globalization;
using System.Windows.Data;
using Wpf.Ui.Controls;

namespace NGController.Views.Converters
{
    public class IntToAppearanceConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (ControlAppearance)value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (int)(ControlAppearance)value;
        }
    }
}
