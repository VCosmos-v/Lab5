using System.Text;

internal class Program
{
    private const string DefaultFileName = "LR5-var11.xls";

    public static void Main(string[] args)
    {
        Program menu = new Program();
        menu.RunMenu();
    }

    private void PrintMenu()
    {
        Console.WriteLine("1. Чтение базы данных из Excel-файла");
        Console.WriteLine("2. Просмотр базы данных");
        Console.WriteLine("3. Удаление элемента (по ключу)");
        Console.WriteLine("4. Добавление элемента");
        Console.WriteLine("5. Выполнение LINQ-запросов");
        Console.WriteLine("6. Сохранение изменений в Excel-файл");
        Console.WriteLine("0. Выход");
    }

    private void RunMenu()
    {
        Validator validator = new Validator();
        ErmitageDB db = new ErmitageDB();
        int choice = -1;

        while (choice != 0)
        {
            PrintMenu();
            choice = validator.ReadIntInterval("Выберите пункт (0-6):", 0, 6);

            try
            {
                switch (choice)
                {
                    case 1:
                        {
                            Console.WriteLine($"Введите путь к Excel-файлу (Enter — по умолчанию '{DefaultFileName}'):");
                            string? path = Console.ReadLine()?.Trim();
                            string filePath = string.IsNullOrWhiteSpace(path) ? DefaultFileName : path;

                            db.LoadDB(filePath);
                            Console.WriteLine(
                                $"База загружена. Картин: {db.Paintings.Count}, художников: {db.Artists.Count}, стилей: {db.Styles.Count}.");
                            break;
                        }
                    case 2:
                        {
                            db.PrintDB();
                            break;
                        }
                    case 3:
                        {
                            int id = validator.ReadIntNatural("Введите ID картины для удаления:");
                            bool removed = db.DeletePaintingById(id);
                            Console.WriteLine(removed
                                ? $"Картина с ID {id} удалена."
                                : $"Картина с ID {id} не найдена.");
                            break;
                        }
                    case 4:
                        {
                            Console.WriteLine("Введите название картины:");
                            var title = Console.ReadLine()?.Trim() ?? string.Empty;
                            while (string.IsNullOrWhiteSpace(title))
                            {
                                Console.WriteLine("Ошибка! Название не может быть пустым. Введите название картины:");
                                title = Console.ReadLine()?.Trim() ?? string.Empty;
                            }

                            var artistId = validator.ReadIntNatural("Введите ID художника:");
                            var part = validator.ReadIntInterval("Введите часть Эрмитажа (1-3):", 1, 3);
                            var year = validator.ReadOptionalInt("Введите год создания (или оставьте пустым):");
                            var styleId = validator.ReadOptionalInt("Введите ID стиля (или оставьте пустым):");

                            var createdId = db.AddPainting(title, artistId, part, year, styleId);
                            Console.WriteLine($"Картина добавлена с ID {createdId}.");
                            break;
                        }
                    case 5:
                        {
                            RunQueries(db, validator);
                            break;
                        }
                    case 6:
                        {
                            Console.WriteLine($"Введите путь для сохранения (Enter — по умолчанию '{DefaultFileName}'):");
                            string? savePath = Console.ReadLine()?.Trim();
                            string filePath = string.IsNullOrWhiteSpace(savePath) ? DefaultFileName : savePath;

                            db.SaveDB(filePath);
                            Console.WriteLine($"Изменения сохранены в файл '{filePath}'.");
                            break;
                        }
                    case 0:
                        {
                            Console.WriteLine("Выход из программы.");
                            break;
                        }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }
    }

    private void RunQueries(ErmitageDB db, Validator validator)
    {
        Console.WriteLine("1. 1 таблица, перечень - Список стилей живописи по алфавиту");
        Console.WriteLine("2. 2 таблицы, значение - Количество художников с > 5 картинами во 2-й части Эрмитажа");
        Console.WriteLine("3. 3 таблицы, перечень - Картины в 1-й части со стилем и годом >= указанного");
        Console.WriteLine("4. 3 таблицы, значение - Количество картин в указанной части Эрмитажа по стилю");

        int queryChoice = validator.ReadIntInterval("Выберите запрос (1-4):", 1, 4);
        switch (queryChoice)
        {
            case 1:
                {
                    List<string> styles = db.Query1();
                    Console.WriteLine($"Найдено стилей ({styles.Count}):");
                    foreach (string style in styles)
                    {
                        Console.WriteLine($"- {style}");
                    }
                    break;
                }
            case 2:
                {
                    int count = db.Query2();
                    Console.WriteLine($"Ответ: {count}");
                    break;
                }
            case 3:
                {
                    int minYear = validator.ReadIntNatural("Введите минимальный год создания:");
                    List<string> paintings = db.Query3(minYear);
                    Console.WriteLine($"Найдено картин ({paintings.Count}):");
                    foreach (string item in paintings)
                    {
                        Console.WriteLine($"- {item}");
                    }
                    break;
                }
            case 4:
                {
                    int part = validator.ReadIntInterval("Введите часть Эрмитажа (1-3):", 1, 3);
                    Console.WriteLine("Введите название стиля (Enter — 'Барокко'):");
                    string? styleInput = Console.ReadLine()?.Trim();
                    string styleName = string.IsNullOrWhiteSpace(styleInput) ? "Барокко" : styleInput;

                    int count = db.Query4(part, styleName);
                    Console.WriteLine($"Количество картин в {part}-й части в стиле '{styleName}': {count}");
                    break;
                }
        }
    }
}