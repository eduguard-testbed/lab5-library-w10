using System.Text.Encodings.Web;
using System.Text.Json;

namespace Library.Storage;

// Сховище даних бібліотеки у форматі JSON
public class JsonСховище : IRepository
{
    private readonly string _шляхДоФайлу;
    private readonly JsonSerializerOptions _параметриJson;

    public JsonСховище(string шляхДоФайлу = "library_data.json")
    {
        _шляхДоФайлу = шляхДоФайлу;
        _параметриJson = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNameCaseInsensitive = true
        };
    }

    public bool ФайлІснує => File.Exists(_шляхДоФайлу);

    public LibraryData Load()
    {
        if (!File.Exists(_шляхДоФайлу))
        {
            return new LibraryData();
        }

        try
        {
            var текст = File.ReadAllText(_шляхДоФайлу);
            if (string.IsNullOrWhiteSpace(текст))
            {
                return new LibraryData();
            }

            var дані = JsonSerializer.Deserialize<LibraryData>(текст, _параметриJson);
            return дані ?? new LibraryData();
        }
        catch (Exception помилка)
        {
            Console.WriteLine($"Не вдалося прочитати файл даних ({помилка.Message}). Створено порожню базу.");
            return new LibraryData();
        }
    }

    public void Save(LibraryData data)
    {
        var json = JsonSerializer.Serialize(data, _параметриJson);
        var тимчасовийШлях = _шляхДоФайлу + ".tmp";
        File.WriteAllText(тимчасовийШлях, json);
        File.Move(тимчасовийШлях, _шляхДоФайлу, overwrite: true);
    }
}
