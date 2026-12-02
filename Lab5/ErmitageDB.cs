using System.Globalization;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

internal class ErmitageDB
{
    private const string PaintingsSheetName = "Картины";
    private const string ArtistsSheetName = "Художники";
    private const string StylesSheetName = "Стиль";

    public List<Painting> Paintings { get; private set; } = [];

    public List<Artist> Artists { get; private set; } = [];

    public List<Style> Styles { get; private set; } = [];

    public bool IsLoaded { get; private set; }

    public void LoadDB(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Файл базы данных не найден: {filePath}", filePath);
        }

        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var workbook = CreateWorkbook(filePath, stream);

        var paintingsSheet = workbook.GetSheet(PaintingsSheetName)
            ?? throw new InvalidOperationException($"Не найден лист '{PaintingsSheetName}'.");
        var artistsSheet = workbook.GetSheet(ArtistsSheetName)
            ?? throw new InvalidOperationException($"Не найден лист '{ArtistsSheetName}'.");
        var stylesSheet = workbook.GetSheet(StylesSheetName)
            ?? throw new InvalidOperationException($"Не найден лист '{StylesSheetName}'.");

        Artists = ReadArtists(artistsSheet);
        Styles = ReadStyles(stylesSheet);
        Paintings = ReadPaintings(paintingsSheet);
        IsLoaded = true;
    }

    public void SaveDB(string filePath)
    {
        DBLoaded();

        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        IWorkbook workbook = filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
            ? new XSSFWorkbook()
            : new HSSFWorkbook();

        WritePaintingsSheet(workbook.CreateSheet(PaintingsSheetName));
        WriteArtistsSheet(workbook.CreateSheet(ArtistsSheetName));
        WriteStylesSheet(workbook.CreateSheet(StylesSheetName));

        var outStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        workbook.Write(outStream);
    }

    public void PrintDB()
    {
        DBLoaded();

        Console.WriteLine($"\n Художники (всего: {Artists.Count}, первые 15) ");
        foreach (var artist in Artists.OrderBy(a => a.Id).Take(15))
        {
            Console.WriteLine(artist);
        }

        Console.WriteLine($"\n Стили (всего: {Styles.Count}) ");
        foreach (var style in Styles.OrderBy(s => s.Id))
        {
            Console.WriteLine(style);
        }

        Console.WriteLine($"\n Картины (всего: {Paintings.Count}, первые 15) ");
        foreach (var painting in Paintings.OrderBy(p => p.Id).Take(15))
        {
            Console.WriteLine(painting);
        }
    }

    public int AddPainting(string title, int artistId, int hermitagePart, int? year, int? styleId)
    {
        DBLoaded();

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Название картины не может быть пустым.", nameof(title));
        }

        if (!Artists.Any(a => a.Id == artistId))
        {
            throw new InvalidOperationException($"Художник с ID {artistId} не найден.");
        }

        if (styleId.HasValue && !Styles.Any(s => s.Id == styleId.Value))
        {
            throw new InvalidOperationException($"Стиль с ID {styleId.Value} не найден.");
        }

        var nextId = Paintings.Count == 0 ? 1 : Paintings.Max(p => p.Id) + 1;
        var painting = new Painting(nextId, title, artistId, hermitagePart, year, styleId);
        Paintings.Add(painting);
        return nextId;
    }

    public bool DeletePaintingById(int id)
    {
        DBLoaded();

        var target = Paintings.FirstOrDefault(p => p.Id == id);
        if (target is null)
        {
            return false;
        }

        Paintings.Remove(target);
        return true;
    }

    public List<string> Query1()
    {
        DBLoaded();

        return Styles
            .Where(s => !string.IsNullOrWhiteSpace(s.Name))
            .Select(s => s.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.CurrentCulture)
            .ToList();
    }

    public int Query2()
    {
        DBLoaded();

        return Paintings
            .Where(p => p.ermitagePart == 2)
            .Join(
                Artists,
                painting => painting.ArtistId,
                artist => artist.Id,
                (painting, artist) => artist.Id)
            .GroupBy(artistId => artistId)
            .Count(group => group.Count() > 5);
    }

    public List<string> Query3(int minYear = 1850)
    {
        DBLoaded();

        return (
            from painting in Paintings
            join artist in Artists on painting.ArtistId equals artist.Id
            join style in Styles on painting.StyleId equals style.Id
            where painting.ermitagePart == 1
                  && painting.Year.HasValue
                  && painting.Year.Value >= minYear
                  && !string.IsNullOrWhiteSpace(style.Name)
            orderby painting.Year!.Value, painting.Title
            select $"{painting.Title} | {artist.Name} | {style.Name.Trim()} | {painting.Year.Value}")
            .ToList();
    }

    public int Query4(int ermitagePart, string styleName)
    {
        DBLoaded();

        return (
            from painting in Paintings
            join artist in Artists on painting.ArtistId equals artist.Id
            join style in Styles on painting.StyleId equals style.Id
            where painting.ermitagePart == ermitagePart
                  && string.Equals(style.Name.Trim(), styleName.Trim(), StringComparison.OrdinalIgnoreCase)
            select painting.Id)
            .Count();
    }

    private static IWorkbook CreateWorkbook(string filePath, Stream stream)
    {
        if (filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return new XSSFWorkbook(stream);
        }

        return new HSSFWorkbook(stream);
    }

    private static List<Artist> ReadArtists(ISheet sheet)
    {
        var result = new List<Artist>();

        for (var rowIndex = sheet.FirstRowNum + 1; rowIndex <= sheet.LastRowNum; rowIndex++)
        {
            var row = sheet.GetRow(rowIndex);
            if (row is null)
            {
                continue;
            }

            if (!TryParseInt(row.GetCell(0), out var id))
            {
                continue;
            }

            var name = GetCellString(row.GetCell(1));
            if (!string.IsNullOrWhiteSpace(name))
            {
                result.Add(new Artist(id, name));
            }
        }

        return result;
    }

    private static List<Style> ReadStyles(ISheet sheet)
    {
        var result = new List<Style>();

        for (var rowIndex = sheet.FirstRowNum + 1; rowIndex <= sheet.LastRowNum; rowIndex++)
        {
            var row = sheet.GetRow(rowIndex);
            if (row is null)
            {
                continue;
            }

            if (!TryParseInt(row.GetCell(0), out var id))
            {
                continue;
            }

            var name = GetCellString(row.GetCell(1));
            if (!string.IsNullOrWhiteSpace(name))
            {
                result.Add(new Style(id, name));
            }
        }

        return result;
    }

    private static List<Painting> ReadPaintings(ISheet sheet)
    {
        var result = new List<Painting>();

        for (var rowIndex = sheet.FirstRowNum + 1; rowIndex <= sheet.LastRowNum; rowIndex++)
        {
            var row = sheet.GetRow(rowIndex);
            if (row is null)
            {
                continue;
            }

            if (!TryParseInt(row.GetCell(0), out var id))
            {
                continue;
            }

            var title = GetCellString(row.GetCell(1));
            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            if (!TryParseInt(row.GetCell(2), out var artistId) ||
                !TryParseInt(row.GetCell(3), out var part))
            {
                continue;
            }

            int? year = TryParseInt(row.GetCell(4), out var parsedYear) ? parsedYear : null;
            int? styleId = TryParseInt(row.GetCell(5), out var parsedStyleId) ? parsedStyleId : null;

            result.Add(new Painting(id, title, artistId, part, year, styleId));
        }

        return result;
    }

    private void WritePaintingsSheet(ISheet sheet)
    {
        var header = sheet.CreateRow(0);
        header.CreateCell(0).SetCellValue("ID");
        header.CreateCell(1).SetCellValue("Название");
        header.CreateCell(2).SetCellValue("ID Художника");
        header.CreateCell(3).SetCellValue("Часть эрмитажа");
        header.CreateCell(4).SetCellValue("Год");
        header.CreateCell(5).SetCellValue("ID стиля");

        var rowNumber = 1;
        foreach (var painting in Paintings.OrderBy(x => x.Id))
        {
            var row = sheet.CreateRow(rowNumber++);
            row.CreateCell(0).SetCellValue(painting.Id);
            row.CreateCell(1).SetCellValue(painting.Title);
            row.CreateCell(2).SetCellValue(painting.ArtistId);
            row.CreateCell(3).SetCellValue(painting.ermitagePart);

            if (painting.Year.HasValue)
            {
                row.CreateCell(4).SetCellValue(painting.Year.Value);
            }

            if (painting.StyleId.HasValue)
            {
                row.CreateCell(5).SetCellValue(painting.StyleId.Value);
            }
        }
    }

    private void WriteArtistsSheet(ISheet sheet)
    {
        var header = sheet.CreateRow(0);
        header.CreateCell(0).SetCellValue("ID");
        header.CreateCell(1).SetCellValue("Имя");

        var rowNumber = 1;
        foreach (var artist in Artists.OrderBy(x => x.Id))
        {
            var row = sheet.CreateRow(rowNumber++);
            row.CreateCell(0).SetCellValue(artist.Id);
            row.CreateCell(1).SetCellValue(artist.Name);
        }
    }

    private void WriteStylesSheet(ISheet sheet)
    {
        var header = sheet.CreateRow(0);
        header.CreateCell(0).SetCellValue("ID");
        header.CreateCell(1).SetCellValue("Название");

        var rowNumber = 1;
        foreach (var style in Styles.OrderBy(x => x.Id))
        {
            var row = sheet.CreateRow(rowNumber++);
            row.CreateCell(0).SetCellValue(style.Id);
            row.CreateCell(1).SetCellValue(style.Name);
        }
    }

    private static string GetCellString(ICell? cell)
    {
        if (cell is null)
        {
            return string.Empty;
        }

        return cell.CellType switch
        {
            CellType.String => cell.StringCellValue.Trim(),
            CellType.Numeric => cell.NumericCellValue.ToString(CultureInfo.InvariantCulture),
            _ => cell.ToString()?.Trim() ?? string.Empty
        };
    }

    private static bool TryParseInt(ICell? cell, out int value)
    {
        value = 0;
        if (cell is null)
        {
            return false;
        }

        if (cell.CellType == CellType.Numeric)
        {
            var numeric = cell.NumericCellValue;
            if (Math.Abs(numeric % 1) < 1e-9 && numeric >= int.MinValue && numeric <= int.MaxValue)
            {
                value = (int)numeric;
                return true;
            }

            return false;
        }

        var text = GetCellString(cell);
        if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var dbl) &&
            Math.Abs(dbl % 1) < 1e-9)
        {
            value = (int)dbl;
            return true;
        }

        return int.TryParse(text, out value);
    }

    private void DBLoaded()
    {
        if (!IsLoaded)
        {
            throw new InvalidOperationException("База данных ещё не загружена. Сначала выберите пункт 1.");
        }
    }
}