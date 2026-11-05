using Library.Models;
using Library.Services;

namespace Library.UI;

// Консольний інтерфейс користувача для роботи з бібліотекою
public class КонсольнеМеню
{
    private readonly СервісБібліотеки _сервіс;

    public КонсольнеМеню(СервісБібліотеки сервіс)
    {
        _сервіс = сервіс;
    }

    public void Запустити()
    {
        while (true)
        {
            Console.WriteLine("\n=== БІБЛІОТЕКА ===");
            Console.WriteLine("1. Книги\n2. Читачі\n3. Видача й повернення\n4. Пошук\n5. Статистика\n0. Вихід");
            Console.Write("> ");

            var вибір = Console.ReadLine()?.Trim();
            if (вибір is null or "0")
            {
                Console.WriteLine("Дані збережено. До побачення!");
                break;
            }

            try
            {
                switch (вибір)
                {
                    case "1": МенюКниг(); break;
                    case "2": МенюЧитачів(); break;
                    case "3": МенюВидачі(); break;
                    case "4": МенюПошуку(); break;
                    case "5": МенюСтатистики(); break;
                    default: Console.WriteLine("Невідомий пункт меню. Оберіть число від 0 до 5."); break;
                }
            }
            catch (Exception помилка)
            {
                Console.WriteLine($"Помилка: {помилка.Message}");
            }
        }
    }

    private void МенюКниг()
    {
        while (true)
        {
            Console.WriteLine("\n--- Книги ---");
            Console.WriteLine("1. Показати всі  2. Додати  3. Редагувати  4. Видалити  0. Назад");
            Console.Write("> ");
            var вибір = Console.ReadLine()?.Trim();
            if (вибір is null or "0") return;

            switch (вибір)
            {
                case "1":
                    var книги = _сервіс.ОтриматиУсіКниги();
                    if (книги.Count == 0) { Console.WriteLine("Каталог порожній."); break; }
                    Console.WriteLine($"\nУсього книг: {книги.Count}");
                    foreach (var к in книги)
                        Console.WriteLine($"  {к} | доступно: {_сервіс.ДоступноПримірників(к.Isbn)}");
                    break;
                case "2":
                    ДодатиКнигу();
                    break;
                case "3":
                    РедагуватиКнигу();
                    break;
                case "4":
                    _сервіс.RemoveBook(ПрочитатиНепорожнійРядок("ISBN книги для видалення: "));
                    Console.WriteLine("Книгу видалено.");
                    break;
                default:
                    Console.WriteLine("Невірний вибір.");
                    break;
            }
        }
    }

    private void ДодатиКнигу()
    {
        var книга = new Book
        {
            Isbn = ПрочитатиНепорожнійРядок("ISBN: "),
            Title = ПрочитатиНепорожнійРядок("Назва: "),
            Author = ПрочитатиНепорожнійРядок("Автор: "),
            Year = ПрочитатиЦілеЧисло("Рік видання: ", 1000, DateTime.Now.Year + 1),
            Genre = ПрочитатиНепорожнійРядок("Жанр: "),
            Copies = ПрочитатиЦілеЧисло("Кількість примірників: ", 0, 10000)
        };
        _сервіс.AddBook(книга);
        Console.WriteLine("Книгу додано.");
    }

    private void РедагуватиКнигу()
    {
        var isbn = ПрочитатиНепорожнійРядок("ISBN книги для редагування: ");
        var поточна = _сервіс.ЗнайтиКнигу(isbn);
        if (поточна is null)
        {
            Console.WriteLine($"Книгу з ISBN «{isbn}» не знайдено.");
            return;
        }

        Console.WriteLine("Залиште поле порожнім, щоб зберегти поточне значення.");
        var оновлена = new Book
        {
            Isbn = поточна.Isbn,
            Title = ПрочитатиРядокЗЗамовчуванням($"Назва [{поточна.Title}]: ", поточна.Title),
            Author = ПрочитатиРядокЗЗамовчуванням($"Автор [{поточна.Author}]: ", поточна.Author),
            Year = ПрочитатиЧислоЗЗамовчуванням($"Рік [{поточна.Year}]: ", поточна.Year, 1000, DateTime.Now.Year + 1),
            Genre = ПрочитатиРядокЗЗамовчуванням($"Жанр [{поточна.Genre}]: ", поточна.Genre),
            Copies = ПрочитатиЧислоЗЗамовчуванням($"Примірників [{поточна.Copies}]: ", поточна.Copies, 0, 10000)
        };
        _сервіс.UpdateBook(оновлена);
        Console.WriteLine("Дані книги оновлено.");
    }

    private void МенюЧитачів()
    {
        while (true)
        {
            Console.WriteLine("\n--- Читачі ---");
            Console.WriteLine("1. Показати всіх  2. Додати  3. Редагувати  4. Видалити  0. Назад");
            Console.Write("> ");
            var вибір = Console.ReadLine()?.Trim();
            if (вибір is null or "0") return;

            switch (вибір)
            {
                case "1":
                    var читачі = _сервіс.ОтриматиУсіхЧитачів();
                    if (читачі.Count == 0) { Console.WriteLine("Читачів немає."); break; }
                    Console.WriteLine($"\nЧитачів: {читачі.Count}");
                    foreach (var ч in читачі) Console.WriteLine($"  {ч}");
                    break;
                case "2":
                    _сервіс.AddReader(new Reader
                    {
                        CardNumber = ПрочитатиЦілеЧисло("Номер квитка: ", 1, int.MaxValue),
                        FullName = ПрочитатиНепорожнійРядок("ПІБ: "),
                        Phone = ПрочитатиНепорожнійРядок("Телефон: "),
                        RegisteredAt = DateTime.Now
                    });
                    Console.WriteLine("Читача додано.");
                    break;
                case "3":
                    РедагуватиЧитача();
                    break;
                case "4":
                    _сервіс.RemoveReader(ПрочитатиЦілеЧисло("Номер квитка для видалення: ", 1, int.MaxValue));
                    Console.WriteLine("Читача видалено.");
                    break;
                default:
                    Console.WriteLine("Невірний вибір.");
                    break;
            }
        }
    }

    private void РедагуватиЧитача()
    {
        var квиток = ПрочитатиЦілеЧисло("Номер квитка читача: ", 1, int.MaxValue);
        var поточний = _сервіс.ЗнайтиЧитача(квиток);
        if (поточний is null)
        {
            Console.WriteLine($"Читача з квитком №{квиток} не знайдено.");
            return;
        }

        Console.WriteLine("Залиште поле порожнім, щоб зберегти поточне значення.");
        _сервіс.UpdateReader(new Reader
        {
            CardNumber = поточний.CardNumber,
            FullName = ПрочитатиРядокЗЗамовчуванням($"ПІБ [{поточний.FullName}]: ", поточний.FullName),
            Phone = ПрочитатиРядокЗЗамовчуванням($"Телефон [{поточний.Phone}]: ", поточний.Phone),
            RegisteredAt = поточний.RegisteredAt
        });
        Console.WriteLine("Дані читача оновлено.");
    }

    private void МенюВидачі()
    {
        while (true)
        {
            Console.WriteLine("\n--- Видача й повернення ---");
            Console.WriteLine("1. Активні видачі  2. Видати книгу  3. Повернути книгу  4. Уся історія  0. Назад");
            Console.Write("> ");
            var вибір = Console.ReadLine()?.Trim();
            if (вибір is null or "0") return;

            switch (вибір)
            {
                case "1":
                    ПоказатиВидачі(_сервіс.ОтриматиАктивніВидачі(), "Активні видачі");
                    break;
                case "2":
                    var isbn = ПрочитатиНепорожнійРядок("ISBN книги: ");
                    var квиток = ПрочитатиЦілеЧисло("Номер квитка читача: ", 1, int.MaxValue);
                    var видача = _сервіс.IssueBook(isbn, квиток, DateTime.Now);
                    Console.WriteLine($"Видано! ID: {видача.Id}, повернути до {видача.DueAt:dd.MM.yyyy}.");
                    break;
                case "3":
                    ПоказатиВидачі(_сервіс.ОтриматиАктивніВидачі(), "Активні видачі");
                    var id = ПрочитатиЦілеЧисло("ID видачі для повернення: ", 1, int.MaxValue);
                    var штраф = _сервіс.ReturnBook(id, DateTime.Now);
                    Console.WriteLine(штраф > 0
                        ? $"Повернуто із запізненням. Штраф: {штраф:0.##} грн."
                        : "Книгу повернуто вчасно. Штрафу немає.");
                    break;
                case "4":
                    ПоказатиВидачі(_сервіс.ОтриматиУсіВидачі(), "Усі видачі");
                    break;
                default:
                    Console.WriteLine("Невірний вибір.");
                    break;
            }
        }
    }

    private void ПоказатиВидачі(IReadOnlyList<Loan> видачі, string заголовок)
    {
        if (видачі.Count == 0) { Console.WriteLine("Записів немає."); return; }

        var зараз = DateTime.Now;
        Console.WriteLine($"\n{заголовок} ({видачі.Count}):");
        foreach (var v in видачі)
        {
            var книга = _сервіс.ЗнайтиКнигу(v.Isbn)?.Title ?? v.Isbn;
            var читач = _сервіс.ЗнайтиЧитача(v.CardNumber)?.FullName ?? $"Квиток №{v.CardNumber}";
            var стан = v.Активна ? $"до {v.DueAt:dd.MM.yyyy}" : $"повернуто {v.ReturnedAt:dd.MM.yyyy}";
            var простр = v.ДніПрострочення(зараз);
            var штрафТекст = простр > 0
                ? $" [прострочено {простр} дн., штраф {простр * СтатистикаБібліотеки.ШтрафЗаДень} грн]"
                : "";
            Console.WriteLine($"  ID {v.Id}: «{книга}» -> {читач} ({v.IssuedAt:dd.MM.yyyy}, {стан}){штрафТекст}");
        }
    }

    private void МенюПошуку()
    {
        Console.WriteLine("\n--- Пошук книг ---");
        Console.Write("Частина назви або автора (Enter — пропустити): ");
        var текст = Console.ReadLine();
        var рік = ПрочитатиОпційнеЧисло("Рік видання (Enter — пропустити): ");
        Console.Write("Жанр (Enter — пропустити): ");
        var жанр = Console.ReadLine();
        Console.Write("Сортувати за (1 — назва, 2 — автор, 3 — рік) [1]: ");
        var сортування = Console.ReadLine()?.Trim() switch
        {
            "2" => "автор",
            "3" => "рік",
            _ => "назва"
        };

        var знайдені = _сервіс.SearchBooks(текст, рік, жанр, сортування);
        if (знайдені.Count == 0) { Console.WriteLine("Нічого не знайдено."); return; }

        Console.WriteLine($"\nЗнайдено: {знайдені.Count}");
        foreach (var к in знайдені)
            Console.WriteLine($"  {к} | доступно: {_сервіс.ДоступноПримірників(к.Isbn)}");
    }

    private void МенюСтатистики()
    {
        Console.WriteLine("\n--- Статистика бібліотеки ---");
        Console.WriteLine("\n1) 5 найпопулярніших книг:");
        var топ = _сервіс.Статистика.ТопПопулярнихКниг(5);
        if (топ.Count == 0) Console.WriteLine("  Видач ще не було.");
        for (var i = 0; i < топ.Count; i++)
            Console.WriteLine($"  {i + 1}. «{топ[i].Назва}» ({топ[i].Автор}) — {топ[i].КількістьВидач} вид.");

        Console.WriteLine("\n2) Читачі з простроченими книгами:");
        var боржники = _сервіс.Статистика.ЧитачіЗПростроченням(DateTime.Now);
        if (боржники.Count == 0) Console.WriteLine("  Боржників немає.");
        foreach (var б in боржники)
            Console.WriteLine($"  Квиток №{б.НомерКвитка} ({б.ПІБ}): {б.ПростроченихКниг} кн., штраф {б.СумаШтрафу:0.##} грн");

        var середня = _сервіс.Статистика.СередняТривалістьВидачіВДнях();
        Console.WriteLine($"\n3) Середня тривалість видачі: {середня:F1} дн.");

        var рік = ПрочитатиЧислоЗЗамовчуванням($"\n4) Рік для помісячної статистики [{DateTime.Now.Year}]: ", DateTime.Now.Year, 1900, 2100);
        Console.WriteLine($"Видачі за {рік} рік:");
        foreach (var м in _сервіс.Статистика.ВидачіЗаМісяцямиРоку(рік))
            Console.WriteLine($"  {м.Місяць,2}. {м.НазваМісяця,-10}: {м.КількістьВидач}");
    }

    private static string ПрочитатиРядокАбоВиняток()
    {
        return Console.ReadLine() ?? throw new InvalidOperationException("Введення перервано.");
    }

    private static string ПрочитатиНепорожнійРядок(string підказка)
    {
        while (true)
        {
            Console.Write(підказка);
            var ввід = ПрочитатиРядокАбоВиняток();
            if (!string.IsNullOrWhiteSpace(ввід)) return ввід.Trim();
            Console.WriteLine("Значення не може бути порожнім.");
        }
    }

    private static string ПрочитатиРядокЗЗамовчуванням(string підказка, string замовчування)
    {
        Console.Write(підказка);
        var ввід = ПрочитатиРядокАбоВиняток();
        return string.IsNullOrWhiteSpace(ввід) ? замовчування : ввід.Trim();
    }

    private static int ПрочитатиЦілеЧисло(string підказка, int мінімум, int максимум)
        => ПрочитатиЧислоВнутрішньо(підказка, null, мінімум, максимум);

    private static int ПрочитатиЧислоЗЗамовчуванням(string підказка, int замовчування, int мінімум, int максимум)
        => ПрочитатиЧислоВнутрішньо(підказка, замовчування, мінімум, максимум);

    private static int ПрочитатиЧислоВнутрішньо(string підказка, int? замовчування, int мінімум, int максимум)
    {
        while (true)
        {
            Console.Write(підказка);
            var ввід = ПрочитатиРядокАбоВиняток();
            if (замовчування.HasValue && string.IsNullOrWhiteSpace(ввід)) return замовчування.Value;
            if (int.TryParse(ввід, out var число) && число >= мінімум && число <= максимум) return число;
            Console.WriteLine($"Введіть ціле число від {мінімум} до {максимум}.");
        }
    }

    private static int? ПрочитатиОпційнеЧисло(string підказка)
    {
        while (true)
        {
            Console.Write(підказка);
            var ввід = ПрочитатиРядокАбоВиняток();
            if (string.IsNullOrWhiteSpace(ввід)) return null;
            if (int.TryParse(ввід, out var число)) return число;
            Console.WriteLine("Некоректне число. Введіть цифри або натисніть Enter.");
        }
    }
}
