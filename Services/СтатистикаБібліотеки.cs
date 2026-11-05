using Library.Models;
using Library.Storage;

namespace Library.Services;

public record ПопулярнаКнига(string Isbn, string Назва, string Автор, int КількістьВидач);

public record БоржникЧитач(int НомерКвитка, string ПІБ, int ПростроченихКниг, decimal СумаШтрафу);

public record МісячнаСтатистика(int Місяць, string НазваМісяця, int КількістьВидач);

// Клас для підрахунку статистики по бібліотеці
public class СтатистикаБібліотеки
{
    public const decimal ШтрафЗаДень = 5m;

    private static readonly string[] НазвиМісяців =
    [
        "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
        "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень"
    ];

    private readonly LibraryData _дані;

    public СтатистикаБібліотеки(LibraryData дані)
    {
        _дані = дані;
    }

    // Повертає до 5 найпопулярніших книг за кількістю видач
    public IReadOnlyList<ПопулярнаКнига> ТопПопулярнихКниг(int кількість = 5)
    {
        var словникКниг = _дані.Books.ToDictionary(k => k.Isbn, StringComparer.OrdinalIgnoreCase);

        return _дані.Loans
            .GroupBy(v => v.Isbn, StringComparer.OrdinalIgnoreCase)
            .Select(група =>
            {
                словникКниг.TryGetValue(група.Key, out var книга);
                return new ПопулярнаКнига(
                    група.Key,
                    книга?.Title ?? "(видалена книга)",
                    книга?.Author ?? "—",
                    група.Count()
                );
            })
            .OrderByDescending(x => x.КількістьВидач)
            .ThenBy(x => x.Назва)
            .Take(кількість)
            .ToList();
    }

    // Повертає читачів, які мають прострочені активні видачі на вказану дату
    public IReadOnlyList<БоржникЧитач> ЧитачіЗПростроченням(DateTime наДату)
    {
        var словникЧитачів = _дані.Readers.ToDictionary(ч => ч.CardNumber);

        return _дані.Loans
            .Where(v => v.Активна && v.ДніПрострочення(наДату) > 0)
            .GroupBy(v => v.CardNumber)
            .Select(група =>
            {
                словникЧитачів.TryGetValue(група.Key, out var читач);
                var сумаШтрафу = група.Sum(v => v.ДніПрострочення(наДату) * ШтрафЗаДень);
                return new БоржникЧитач(
                    група.Key,
                    читач?.FullName ?? "(невідомий читач)",
                    група.Count(),
                    сумаШтрафу
                );
            })
            .OrderByDescending(x => x.СумаШтрафу)
            .ThenBy(x => x.ПІБ)
            .ToList();
    }

    // Середня тривалість завершених видач у днях
    public double СередняТривалістьВидачіВДнях()
    {
        var завершені = _дані.Loans
            .Where(v => v.ReturnedAt is not null)
            .ToList();

        if (завершені.Count == 0)
        {
            return 0;
        }

        return завершені.Average(v => Math.Max(0, (v.ReturnedAt!.Value - v.IssuedAt).TotalDays));
    }

    // Кількість видач за кожен місяць вказаного року
    public IReadOnlyList<МісячнаСтатистика> ВидачіЗаМісяцямиРоку(int рік)
    {
        var заМісяцями = _дані.Loans
            .Where(v => v.IssuedAt.Year == рік)
            .GroupBy(v => v.IssuedAt.Month)
            .ToDictionary(g => g.Key, g => g.Count());

        var результат = new List<МісячнаСтатистика>(12);
        for (var місяць = 1; місяць <= 12; місяць++)
        {
            заМісяцями.TryGetValue(місяць, out var кількість);
            результат.Add(new МісячнаСтатистика(місяць, НазвиМісяців[місяць - 1], кількість));
        }

        return результат;
    }
}
