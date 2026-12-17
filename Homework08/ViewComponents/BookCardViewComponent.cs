using Homework08.Models;
using Microsoft.AspNetCore.Mvc;
namespace Homework08.ViewComponents;

public sealed class BookCardViewComponent : ViewComponent
{
    public IViewComponentResult Invoke(Book book) => View(book);
}
