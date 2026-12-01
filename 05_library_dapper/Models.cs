namespace LibraryDapper;

public class Author
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Country { get; set; }
    public List<Book> Books { get; set; } = new();
}

public class Genre
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int? Year { get; set; }
    public int AuthorId { get; set; }
    public List<Genre> Genres { get; set; } = new();
}

public class BookGenreLink
{
    public int BookId { get; set; }
    public int GenreId { get; set; }
}
