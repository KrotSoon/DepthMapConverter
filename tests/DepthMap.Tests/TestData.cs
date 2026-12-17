namespace DepthMap.Tests;

// Поиск файлов с исходными данными лабораторной работы
internal static class TestData
{
    public static string Find(string fileName)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string direct = Path.Combine(dir.FullName, fileName);
            if (File.Exists(direct)) return direct;

            string inData = Path.Combine(dir.FullName, "data", fileName);
            if (File.Exists(inData)) return inData;

            string inFolder = Path.Combine(dir.FullName, "МТСиВР", "DepthMaps1-20", fileName);
            if (File.Exists(inFolder)) return inFolder;
        }
        throw new FileNotFoundException($"Не найден файл с исходными данными: {fileName}");
    }
}
