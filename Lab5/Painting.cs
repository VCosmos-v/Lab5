internal class Painting
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public int ArtistId { get; set; }

    public int ermitagePart { get; set; }

    public int? Year { get; set; }

    public int? StyleId { get; set; }

    public Painting(
        int id,
        string title,
        int artistId,
        int ermitagePart,
        int? year,
        int? styleId)
    {
        Id = id;
        Title = title.Trim();
        ArtistId = artistId;
        this.ermitagePart = ermitagePart;
        Year = year;
        StyleId = styleId;
    }

    public override string ToString()
    {
        var year = Year.HasValue ? Year.Value.ToString() : "не указан";
        var style = StyleId.HasValue ? StyleId.Value.ToString() : "не указан";
        return $"[{Id}] \"{Title}\" | Художник ID: {ArtistId} | Часть: {ermitagePart} | Год: {year} | Стиль ID: {style}";
    }
}