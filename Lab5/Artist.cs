internal class Artist
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Artist(int id, string name)
    {
        Id = id;
        Name = name.Trim();
    }

    public override string ToString()
    {
        return $"[{Id}] {Name}";
    }
}