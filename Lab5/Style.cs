internal class Style
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Style(int id, string name)
    {
        Id = id;
        Name = name.Trim();
    }

    public override string ToString()
    {
        return $"[{Id}] {Name}";
    }
}