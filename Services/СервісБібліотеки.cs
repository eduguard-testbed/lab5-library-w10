using Library.Models;
using Library.Storage;

namespace Library.Services;

// Основний сервіс керування бібліотекою
public class СервісБібліотеки : ILibraryService
{
    public const int МаксимумКнигНаЧитача = 3;
    public const int ТермінВидачіВДнях = 14;

    private readonly IRepository _сховище;
    private readonly LibraryData _дані;

    public СтатистикаБібліотеки Статистика { get; }

    public СервісБібліотеки(IRepository сховище, bool заповнитиЯкщоПорожньо = false)
    {
        _сховище = сховище;
        _дані = _сховище.Load();
        Статистика = new СтатистикаБібліотеки(_дані);

        if (заповнитиЯкщоПорожньо &&
            _дані.Books.Count == 0 &&
            _дані.Readers.Count == 0 &&
            _дані.Loans.Count == 0)
        {
            ЗаповнитиВигаданимиДаними();
            _сховище.Save(_дані);
        }
    }

    public IReadOnlyList<Book> ОтриматиУсіКниги() => _дані.Books.AsReadOnly();

    public IReadOnlyList<Reader> ОтриматиУсіхЧитачів() => _дані.Readers.AsReadOnly();

    public IReadOnlyList<Loan> ОтриматиАктивніВидачі() =>
        _дані.Loans.Where(v => v.Активна).ToList();

    public IReadOnlyList<Loan> ОтриматиУсіВидачі() => _дані.Loans.AsReadOnly();

    public Book? ЗнайтиКнигу(string isbn) =>
        _дані.Books.FirstOrDefault(k => k.Isbn.Equals(isbn.Trim(), StringComparison.OrdinalIgnoreCase));

    public Reader? ЗнайтиЧитача(int cardNumber) =>
        _дані.Readers.FirstOrDefault(ч => ч.CardNumber == cardNumber);

    public int ДоступноПримірників(string isbn)
    {
        var книга = ЗнайтиКнигу(isbn);
        if (книга is null)
        {
            return 0;
        }

        var видано = _дані.Loans.Count(v =>
            v.Активна && v.Isbn.Equals(книга.Isbn, StringComparison.OrdinalIgnoreCase));
        return Math.Max(0, книга.Copies - видано);
    }

    public void AddBook(Book book)
    {
        ПеревіритиПоляКниги(book);

        if (ЗнайтиКнигу(book.Isbn) is not null)
        {
            throw new InvalidOperationException($"Книга з ISBN «{book.Isbn}» вже існує в каталозі.");
        }

        book.Isbn = book.Isbn.Trim();
        book.Title = book.Title.Trim();
        book.Author = book.Author.Trim();
        book.Genre = book.Genre.Trim();

        _дані.Books.Add(book);
        _сховище.Save(_дані);
    }

    public void UpdateBook(Book book)
    {
        ПеревіритиПоляКниги(book);

        var існуюча = ЗнайтиКнигу(book.Isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN «{book.Isbn}» не знайдено.");

        var активнихВидач = _дані.Loans.Count(v =>
            v.Активна && v.Isbn.Equals(існуюча.Isbn, StringComparison.OrdinalIgnoreCase));

        if (book.Copies < активнихВидач)
        {
            throw new InvalidOperationException(
                $"Не можна встановити менше примірників ({book.Copies}), ніж зараз видано ({активнихВидач}).");
        }

        існуюча.Title = book.Title.Trim();
        існуюча.Author = book.Author.Trim();
        існуюча.Year = book.Year;
        існуюча.Genre = book.Genre.Trim();
        існуюча.Copies = book.Copies;

        _сховище.Save(_дані);
    }

    public void RemoveBook(string isbn)
    {
        var книга = ЗнайтиКнигу(isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN «{isbn}» не знайдено.");

        var єВидана = _дані.Loans.Any(v =>
            v.Активна && v.Isbn.Equals(книга.Isbn, StringComparison.OrdinalIgnoreCase));

        if (єВидана)
        {
            throw new InvalidOperationException("Не можна видалити книгу, яка зараз видана читачеві.");
        }

        _дані.Books.Remove(книга);
        _сховище.Save(_дані);
    }

    public void AddReader(Reader reader)
    {
        ПеревіритиПоляЧитача(reader);

        if (ЗнайтиЧитача(reader.CardNumber) is not null)
        {
            throw new InvalidOperationException($"Читач із квитком №{reader.CardNumber} вже існує.");
        }

        reader.FullName = reader.FullName.Trim();
        reader.Phone = reader.Phone.Trim();
        if (reader.RegisteredAt == default)
        {
            reader.RegisteredAt = DateTime.Now;
        }

        _дані.Readers.Add(reader);
        _сховище.Save(_дані);
    }

    public void UpdateReader(Reader reader)
    {
        ПеревіритиПоляЧитача(reader);

        var існуючий = ЗнайтиЧитача(reader.CardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком №{reader.CardNumber} не знайдено.");

        існуючий.FullName = reader.FullName.Trim();
        існуючий.Phone = reader.Phone.Trim();
        if (reader.RegisteredAt != default)
        {
            існуючий.RegisteredAt = reader.RegisteredAt;
        }

        _сховище.Save(_дані);
    }

    public void RemoveReader(int cardNumber)
    {
        var читач = ЗнайтиЧитача(cardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком №{cardNumber} не знайдено.");

        var маєБорги = _дані.Loans.Any(v => v.Активна && v.CardNumber == cardNumber);
        if (маєБорги)
        {
            throw new InvalidOperationException("Не можна видалити читача, у якого є неповернуті книги.");
        }

        _дані.Readers.Remove(читач);
        _сховище.Save(_дані);
    }

    public Loan IssueBook(string isbn, int cardNumber, DateTime now)
    {
        var книга = ЗнайтиКнигу(isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN «{isbn}» не знайдено.");

        var читач = ЗнайтиЧитача(cardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком №{cardNumber} не знайдено.");

        var книгУЧитача = _дані.Loans.Count(v => v.Активна && v.CardNumber == читач.CardNumber);
        if (книгУЧитача >= МаксимумКнигНаЧитача)
        {
            throw new InvalidOperationException(
                $"Читач уже має {МаксимумКнигНаЧитача} книги на руках. Більше видати не можна.");
        }

        if (ДоступноПримірників(книга.Isbn) <= 0)
        {
            throw new InvalidOperationException($"Вільних примірників книги «{книга.Title}» немає.");
        }

        var наступнийId = _дані.Loans.Count == 0 ? 1 : _дані.Loans.Max(v => v.Id) + 1;
        var видача = new Loan
        {
            Id = наступнийId,
            Isbn = книга.Isbn,
            CardNumber = читач.CardNumber,
            IssuedAt = now,
            DueAt = now.AddDays(ТермінВидачіВДнях),
            ReturnedAt = null
        };

        _дані.Loans.Add(видача);
        _сховище.Save(_дані);
        return видача;
    }

    public decimal ReturnBook(int loanId, DateTime now)
    {
        var видача = _дані.Loans.FirstOrDefault(v => v.Id == loanId)
            ?? throw new InvalidOperationException($"Видачу №{loanId} не знайдено.");

        if (!видача.Активна)
        {
            throw new InvalidOperationException($"Книга за видачею №{loanId} уже повернута.");
        }

        var дніПрострочення = видача.ДніПрострочення(now);
        var штраф = дніПрострочення * СтатистикаБібліотеки.ШтрафЗаДень;
        видача.ReturnedAt = now;

        _сховище.Save(_дані);
        return штраф;
    }

    public IReadOnlyList<Book> SearchBooks(string? text, int? year, string? genre, string sortBy)
    {
        IEnumerable<Book> запит = _дані.Books;

        if (!string.IsNullOrWhiteSpace(text))
        {
            var пошук = text.Trim();
            запит = запит.Where(k =>
                k.Title.Contains(пошук, StringComparison.OrdinalIgnoreCase) ||
                k.Author.Contains(пошук, StringComparison.OrdinalIgnoreCase));
        }

        if (year.HasValue)
        {
            запит = запит.Where(k => k.Year == year.Value);
        }

        if (!string.IsNullOrWhiteSpace(genre))
        {
            var жанрПошук = genre.Trim();
            запит = запит.Where(k => k.Genre.Contains(жанрПошук, StringComparison.OrdinalIgnoreCase));
        }

        var ключСортування = (sortBy ?? "").Trim().ToLowerInvariant();
        запит = ключСортування switch
        {
            "автор" or "author" => запит.OrderBy(k => k.Author).ThenBy(k => k.Title),
            "рік" or "year" => запит.OrderBy(k => k.Year).ThenBy(k => k.Title),
            _ => запит.OrderBy(k => k.Title).ThenBy(k => k.Author)
        };

        return запит.ToList();
    }

    private static void ПеревіритиПоляКниги(Book книга)
    {
        if (string.IsNullOrWhiteSpace(книга.Isbn))
            throw new ArgumentException("ISBN не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(книга.Title))
            throw new ArgumentException("Назва книги не може бути порожньою.");
        if (string.IsNullOrWhiteSpace(книга.Author))
            throw new ArgumentException("Автор не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(книга.Genre))
            throw new ArgumentException("Жанр не може бути порожнім.");
        if (книга.Year < 1000 || книга.Year > DateTime.Now.Year + 1)
            throw new ArgumentException("Вказано некоректний рік видання.");
        if (книга.Copies < 0)
            throw new ArgumentException("Кількість примірників не може бути відʼємною.");
    }

    private static void ПеревіритиПоляЧитача(Reader читач)
    {
        if (читач.CardNumber <= 0)
            throw new ArgumentException("Номер читацького квитка має бути більшим за нуль.");
        if (string.IsNullOrWhiteSpace(читач.FullName))
            throw new ArgumentException("ПІБ читача не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(читач.Phone))
            throw new ArgumentException("Телефон читача не може бути порожнім.");
    }

    // Початкові вигадані дані для першого запуску
    private void ЗаповнитиВигаданимиДаними()
    {
        _дані.Books.AddRange([
            new Book { Isbn = "978-0-00-000001-1", Title = "Алгоритми на практиці", Author = "Тарас Мельник", Year = 2021, Genre = "Програмування", Copies = 3 },
            new Book { Isbn = "978-0-00-000002-8", Title = "Тіні старого міста", Author = "Оксана Савчук", Year = 2019, Genre = "Детектив", Copies = 2 },
            new Book { Isbn = "978-0-00-000003-5", Title = "Зоряний мандрівник", Author = "Дмитро Бондар", Year = 2023, Genre = "Фантастика", Copies = 4 },
            new Book { Isbn = "978-0-00-000004-2", Title = "Основи баз даних", Author = "Наталія Кравченко", Year = 2020, Genre = "Програмування", Copies = 2 },
            new Book { Isbn = "978-0-00-000005-9", Title = "Карпатські легенди", Author = "Василь Гнатюк", Year = 2018, Genre = "Фольклор", Copies = 3 },
            new Book { Isbn = "978-0-00-000006-6", Title = "Хроніки туманного моря", Author = "Ірина Лисенко", Year = 2022, Genre = "Пригоди", Copies = 1 }
        ]);

        var сьогодні = DateTime.Today;
        _дані.Readers.AddRange([
            new Reader { CardNumber = 101, FullName = "Коваленко Андрій Олегович", Phone = "+380001000101", RegisteredAt = сьогодні.AddMonths(-6) },
            new Reader { CardNumber = 102, FullName = "Шевчук Марія Ігорівна", Phone = "+380001000102", RegisteredAt = сьогодні.AddMonths(-4) },
            new Reader { CardNumber = 103, FullName = "Павленко Богдан Вікторович", Phone = "+380001000103", RegisteredAt = сьогодні.AddMonths(-2) }
        ]);

        _дані.Loans.AddRange([
            new Loan { Id = 1, Isbn = "978-0-00-000001-1", CardNumber = 101, IssuedAt = сьогодні.AddDays(-25), DueAt = сьогодні.AddDays(-11), ReturnedAt = сьогодні.AddDays(-13) },
            new Loan { Id = 2, Isbn = "978-0-00-000002-8", CardNumber = 102, IssuedAt = сьогодні.AddDays(-20), DueAt = сьогодні.AddDays(-6), ReturnedAt = null },
            new Loan { Id = 3, Isbn = "978-0-00-000003-5", CardNumber = 101, IssuedAt = сьогодні.AddDays(-5), DueAt = сьогодні.AddDays(9), ReturnedAt = null },
            new Loan { Id = 4, Isbn = "978-0-00-000001-1", CardNumber = 103, IssuedAt = сьогодні.AddDays(-40), DueAt = сьогодні.AddDays(-26), ReturnedAt = сьогодні.AddDays(-30) }
        ]);
    }
}
