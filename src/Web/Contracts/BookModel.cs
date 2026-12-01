using System.ComponentModel.DataAnnotations;
using global::Contracts;

namespace Web.Contracts;

public sealed class BookModel
{
    [Required(ErrorMessage = "Вкажіть ISBN.")]
    [StringLength(32, ErrorMessage = "ISBN має містити не більше 32 символів.")]
    public string Isbn { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть назву книги.")]
    [StringLength(200, ErrorMessage = "Назва має містити не більше 200 символів.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть автора.")]
    [StringLength(200, ErrorMessage = "Ім’я автора має містити не більше 200 символів.")]
    public string Author { get; set; } = "";

    [Range(1450, int.MaxValue, ErrorMessage = "Рік видання має бути не менше 1450.")]
    public int Year { get; set; } = DateTime.Today.Year;

    [Range(0, int.MaxValue, ErrorMessage = "Кількість примірників не може бути від’ємною.")]
    public int Copies { get; set; }

    public static BookModel From(BookDto dto) => new()
    {
        Isbn = dto.Isbn,
        Title = dto.Title,
        Author = dto.Author,
        Year = dto.Year,
        Copies = dto.Copies
    };

    public SaveBookRequest ToRequest() => new(Isbn, Title, Author, Year, Copies);
}
