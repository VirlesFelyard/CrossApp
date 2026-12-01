using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class BookModel
{
    public string Id { get; set; } = "";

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
}
