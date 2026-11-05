using System.Text;
using Library.Services;
using Library.Storage;
using Library.UI;

namespace Library;

public static class Program
{
    public static void Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        var сховище = new JsonСховище("library_data.json");
        var першийЗапуск = !сховище.ФайлІснує;
        var сервіс = new СервісБібліотеки(сховище, заповнитиЯкщоПорожньо: першийЗапуск);

        var меню = new КонсольнеМеню(сервіс);
        меню.Запустити();
    }
}
