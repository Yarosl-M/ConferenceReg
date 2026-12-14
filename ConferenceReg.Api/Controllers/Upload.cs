using ConferenceReg.Domain.Repositories;

namespace ConferenceReg.Api.Controllers;

internal static class Upload
{
    public const int Limit = 20 * 1024 * 1024;
    public const int RequestLimit = Limit + 64 * 1024;
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".odt", ".odp", ".txt", ".rtf",
        ".xls", ".xlsx", ".csv", ".png", ".jpg", ".jpeg"
    };

    public static async Task<FileData> ReadAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length is <= 0 or > Limit)
            throw new ArgumentException("Выберите непустой файл размером до 20 МБ.");
        var name = Path.GetFileName(file.FileName.Replace('\\', '/')).Trim();
        if (name.Length > 200 || name.Any(char.IsControl) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || !Extensions.Contains(Path.GetExtension(name)))
            throw new ArgumentException("Проверьте имя и формат файла. Поддерживаются документы, презентации, таблицы и изображения PNG или JPEG.");

        var data = new byte[(int)file.Length];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(data, ct);
        return new FileData(name, data);
    }

    public static Uri WebAddress(Uri value) =>
        value.IsAbsoluteUri && value.Scheme is "http" or "https"
            ? value : throw new ArgumentException("Укажите ссылку с http:// или https://.");
}
