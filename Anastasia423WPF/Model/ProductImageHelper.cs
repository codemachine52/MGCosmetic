using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Anastasia423WPF.Model
{
    /// <summary>
    /// Загрузка и сохранение изображений товаров из локальной папки Images.
    /// Поддерживает относительные пути ("Images/photo.jpg", "photo.jpg"),
    /// абсолютные пути и внешние http/https ссылки (на случай старых записей в БД).
    /// </summary>
    public static class ProductImageHelper
    {
        public const string ImagesFolderName = "Images";
        public const string PlaceholderRelativePath = "Images/placeholder.png";

        private static string BaseDir => AppDomain.CurrentDomain.BaseDirectory;

        private static string GetProjectDir()
        {
            try
            {
                string candidate = Path.GetFullPath(Path.Combine(BaseDir, "..", ".."));
                if (Directory.Exists(candidate) &&
                    File.Exists(Path.Combine(candidate, "Anastasia423WPF.csproj")))
                {
                    return candidate;
                }
            }
            catch (Exception)
            {
                // Не критично, работаем от папки запуска приложения.
            }

            return null;
        }

        /// <summary>Загружает ImageSource для отображения в WPF. Не блокирует файл на диске.</summary>
        public static ImageSource Load(string imagePath)
        {
            if (!string.IsNullOrWhiteSpace(imagePath))
            {
                string trimmed = imagePath.Trim();

                // Внешняя ссылка (обратная совместимость со старыми записями в БД)
                if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var webImg = new BitmapImage();
                        webImg.BeginInit();
                        webImg.UriSource = new Uri(trimmed, UriKind.Absolute);
                        webImg.CacheOption = BitmapCacheOption.OnLoad;
                        webImg.EndInit();
                        return webImg;
                    }
                    catch (Exception)
                    {
                        return LoadPlaceholder();
                    }
                }

                string localFile = ResolveLocalPath(trimmed);
                if (localFile != null)
                {
                    var loaded = LoadLocalFile(localFile);
                    if (loaded != null)
                    {
                        return loaded;
                    }
                }
            }

            return LoadPlaceholder();
        }

        /// <summary>Загружает изображение напрямую по полному пути на диске (для предпросмотра).</summary>
        public static ImageSource LoadFromDisk(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
            {
                return LoadPlaceholder();
            }

            return LoadLocalFile(fullPath) ?? LoadPlaceholder();
        }

        /// <summary>
        /// Копирует выбранный файл в папку Images рядом с exe (и в папку проекта, если запуск из VS)
        /// и возвращает относительный путь вида "Images/filename.jpg" для сохранения в БД.
        /// </summary>
        public static string ImportImage(string sourceFilePath)
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            {
                throw new FileNotFoundException("Выбранный файл изображения не найден.", sourceFilePath);
            }

            string runtimeImagesDir = Path.Combine(BaseDir, ImagesFolderName);
            Directory.CreateDirectory(runtimeImagesDir);

            string projectDir = GetProjectDir();
            string projectImagesDir = projectDir != null
                ? Path.Combine(projectDir, ImagesFolderName)
                : null;

            if (projectImagesDir != null)
            {
                Directory.CreateDirectory(projectImagesDir);
            }

            string fullSource = Path.GetFullPath(sourceFilePath);
            string originalFileName = Path.GetFileName(fullSource);

            // Если файл уже находится в нашей папке Images — не дублируем его
            bool alreadyInRuntime = IsInsideDirectory(fullSource, runtimeImagesDir);
            bool alreadyInProject = projectImagesDir != null && IsInsideDirectory(fullSource, projectImagesDir);

            string targetFileName;
            if (alreadyInRuntime || alreadyInProject)
            {
                targetFileName = originalFileName;
            }
            else
            {
                targetFileName = GetUniqueFileName(originalFileName, runtimeImagesDir, projectImagesDir);
            }

            string runtimeDest = Path.Combine(runtimeImagesDir, targetFileName);
            if (!PathsEqual(fullSource, runtimeDest))
            {
                File.Copy(fullSource, runtimeDest, true);
            }

            if (projectImagesDir != null)
            {
                string projectDest = Path.Combine(projectImagesDir, targetFileName);
                if (!PathsEqual(fullSource, projectDest))
                {
                    File.Copy(fullSource, projectDest, true);
                }
            }

            return ImagesFolderName + "/" + targetFileName;
        }

        private static string ResolveLocalPath(string rawPath)
        {
            try
            {
                if (Path.IsPathRooted(rawPath) && File.Exists(rawPath))
                {
                    return rawPath;
                }
            }
            catch (Exception)
            {
                // Некорректные символы в пути — игнорируем и пробуем относительные варианты.
            }

            string normalized = rawPath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
            string fileNameOnly = Path.GetFileName(normalized);

            // 1. В папке запуска (bin\Debug\...)
            string inBase = Path.Combine(BaseDir, normalized);
            if (File.Exists(inBase)) return inBase;

            if (!string.IsNullOrEmpty(fileNameOnly))
            {
                string inBaseImages = Path.Combine(BaseDir, ImagesFolderName, fileNameOnly);
                if (File.Exists(inBaseImages)) return inBaseImages;
            }

            // 2. В исходной папке проекта (если файлы положили в Images, но ещё не настроили Copy to Output)
            string projectDir = GetProjectDir();
            if (projectDir != null)
            {
                string inProject = Path.Combine(projectDir, normalized);
                if (File.Exists(inProject)) return inProject;

                if (!string.IsNullOrEmpty(fileNameOnly))
                {
                    string inProjectImages = Path.Combine(projectDir, ImagesFolderName, fileNameOnly);
                    if (File.Exists(inProjectImages)) return inProjectImages;
                }
            }

            return null;
        }

        private static ImageSource LoadPlaceholder()
        {
            string placeholderFile = ResolveLocalPath(PlaceholderRelativePath);
            return placeholderFile != null ? LoadLocalFile(placeholderFile) : null;
        }

        private static ImageSource LoadLocalFile(string fullPath)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string GetUniqueFileName(string fileName, string dir1, string dir2)
        {
            string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);

            string candidate = fileName;
            int index = 1;

            while (File.Exists(Path.Combine(dir1, candidate)) ||
                   (dir2 != null && File.Exists(Path.Combine(dir2, candidate))))
            {
                candidate = $"{nameWithoutExt}_{index}{ext}";
                index++;
            }

            return candidate;
        }

        private static bool IsInsideDirectory(string filePath, string dirPath)
        {
            string dirFull = Path.GetFullPath(dirPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fileFull = Path.GetFullPath(filePath);
            return fileFull.StartsWith(dirFull, StringComparison.OrdinalIgnoreCase);
        }

        private static bool PathsEqual(string pathA, string pathB)
        {
            return string.Equals(
                Path.GetFullPath(pathA),
                Path.GetFullPath(pathB),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
