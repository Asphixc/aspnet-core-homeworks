using System.ComponentModel.DataAnnotations;

namespace Homework08.Models;

public sealed class BookForm
{
    [Required(ErrorMessage = "Укажите название"), StringLength(200)]
    [Display(Name = "Название")]
    public string Title { get; set; } = "";
    [Required(ErrorMessage = "Укажите автора"), StringLength(200)]
    [Display(Name = "Автор")]
    public string Author { get; set; } = "";
    [Range(1, 2100), Display(Name = "Год издания")]
    public int PublishedYear { get; set; } = DateTime.UtcNow.Year;
    [StringLength(4000), Display(Name = "Описание")]
    public string Description { get; set; } = "";
    [Display(Name = "Фотография обложки (PNG или JPEG, до 2 МБ)")]
    public IFormFile? Upload { get; set; }
    [Display(Name = "Удалить текущую фотографию")]
    public bool RemovePhoto { get; set; }
}
