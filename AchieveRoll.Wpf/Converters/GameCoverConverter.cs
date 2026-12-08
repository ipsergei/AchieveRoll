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
                string? imagePath = Path.Combine(directoryPath, "header.jpg");

                if (!File.Exists(imagePath))
                {
                    imagePath = Path.Combine(directoryPath, "library_header.jpg");
                }

                if (!File.Exists(imagePath))
                {
                    imagePath = Directory.EnumerateFiles(
                        directoryPath,
                        "library_header.jpg",
                        SearchOption.AllDirectories).FirstOrDefault();
                }

                if (imagePath == null)
                {
                    imagePath = Directory.EnumerateFiles(
                        directoryPath,
                        "header.jpg",
                        SearchOption.AllDirectories).FirstOrDefault();
                }

                if (imagePath == null)
                {
                    string[] patterns =
                    {
                        "header_russian.jpg",
                        "library_header_russian.jpg",
                        "header_*.jpg",
                        "library_header_*.jpg",
                        "library_hero.jpg"
                    };

                    foreach (string pattern in patterns)
                    {
                        imagePath = Directory.EnumerateFiles(
                            directoryPath,
                            pattern,
                            SearchOption.AllDirectories).FirstOrDefault();

                        if (imagePath != null)
                        {
                            break;
                        }
                    }
                }

                if (imagePath == null)
                {
                    return null;
                }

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
