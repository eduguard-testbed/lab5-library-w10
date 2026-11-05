namespace Library.Models;

// Запис про видачу книги читачеві
public class Loan
{
    public int Id { get; set; }
    public string Isbn { get; set; } = "";
    public int CardNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    // Перевіряє, чи книга ще не повернута
    public bool Активна => ReturnedAt is null;

    // Рахує кількість днів прострочення на вказану дату
    public int ДніПрострочення(DateTime наДату)
    {
        var датаПорівняння = (ReturnedAt ?? наДату).Date;
        var різниця = (датаПорівняння - DueAt.Date).Days;
        return різниця > 0 ? різниця : 0;
    }
}
