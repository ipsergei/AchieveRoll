using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace AchieveRoll.Wpf.Converters
{
    public class GameCoverConverter : IMultiValueConverter
    {
        public object? Convert(
            object[] values,
            Type targetType,
            object parameter,
            CultureInfo culture)
        {
            if (values.Length != 2 ||
                values[0] is not string steamPath ||
                values[1] is not uint appId)
            {
                return null;
            }

            string directoryPath = Path.Combine(
                steamPath,
                "appcache",
                "librarycache",
                appId.ToString());

            if (!Directory.Exists(directoryPath))
            {
                return null;
            }

            try
            {
                string[] patterns =
                {
                    "header.jpg",
                    "library_header.jpg",
                    "header_russian.jpg",
                    "library_header_russian.jpg",
                    "header_*.jpg",
                    "library_header_*.jpg",
                    "library_hero.jpg"
                };

                HashSet<string> checkedPaths = new(
                    StringComparer.OrdinalIgnoreCase);

                foreach (string pattern in patterns)
                {
                    foreach (string imagePath in Directory.EnumerateFiles(
                        directoryPath,
                        pattern,
                        SearchOption.AllDirectories))
                    {
                        if (!checkedPaths.Add(imagePath))
                        {
                            continue;
                        }

                        BitmapImage? image = LoadImage(imagePath);

                        if (image != null)
                        {
                            return image;
                        }
                    }
                }

                return null;
            }
            catch (Exception exception) when (
                exception is IOException or
                UnauthorizedAccessException or
                ArgumentException or
                NotSupportedException)
            {
                return null;
            }
        }

        private BitmapImage? LoadImage(string imagePath)
        {
            try
            {
                using FileStream stream = new(
                    imagePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);

                BitmapImage image = new();

                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = 360;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();

                return image;
            }
            catch (Exception exception) when (
                exception is IOException or
                UnauthorizedAccessException or
                NotSupportedException or
                FormatException or
                ArgumentException)
            {
                return null;
            }
        }

        public object[] ConvertBack(
            object value,
            Type[] targetTypes,
            object parameter,
            CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
