# Подготовка к экзамену: ASP.NET Core

## 1. Внедрение зависимостей и контейнер

Dependency Injection (DI) означает, что объект получает зависимости извне, обычно
через конструктор. Контроллер получает `IBookService`, вместо того чтобы создавать
`new BookService(...)`. Это уменьшает связанность и позволяет подставить тестовую реализацию.
Контейнер хранит регистрации, строит граф объектов, управляет временем их жизни и освобождением.

```csharp
builder.Services.AddScoped<IBookService, BookService>();
public sealed class BooksController(IBookService service) : Controller { }
```

Регистрация описывает, как получить реализацию; разрешение зависимости создаёт или
возвращает экземпляр. DI является одним из способов реализации инверсии управления.
[Документация Microsoft](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection).

## 2. Время жизни сервисов

| Lifetime | Экземпляр | Пример |
| --- | --- | --- |
| Transient | Новый при каждом разрешении | Небольшой сервис без состояния |
| Scoped | Один на scope; в веб-приложении обычно на HTTP-запрос | DbContext, BookService |
| Singleton | Один на контейнер | Потокобезопасный общий сервис |

Singleton не должен захватывать scoped-сервис в конструкторе: зависимость окажется
дольше своего scope. Для фоновой операции создают scope через `IServiceScopeFactory`.
Singleton должен корректно работать при одновременных запросах.
[Подробнее о DI](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection).

## 3. ASP.NET Core MVC как фреймворк

Это фреймворк для веб-приложений и API поверх ASP.NET Core. Он предоставляет маршрутизацию
к действиям контроллеров, model binding, валидацию, фильтры, результаты действий и Razor-представления.
Настройка приложения находится в `Program.cs`: регистрация MVC через `AddControllersWithViews`,
затем маршруты через `MapControllerRoute`. У API-контроллера результатом обычно бывает JSON.
[Обзор MVC](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview).

## 4. Razor и синтаксис

Razor объединяет HTML и C# в `.cshtml`. Сервер исполняет C# и отдаёт браузеру готовый HTML.
Основные конструкции: `@Model.Title`, `@{ ... }`, `@if`, `@foreach`, `@model`, комментарии `@* ... *@`.
`_Layout` задаёт общий каркас, `RenderBody()` вставляет содержимое страницы,
`_ViewImports` подключает пространства имён и Tag Helpers.

```cshtml
@model BookPage
@foreach (var book in Model.Items)
{
    <h2>@book.Title</h2>
}
```

Строки выводятся с HTML-кодированием. Нельзя применять `Html.Raw` к непроверенному
пользовательскому вводу: это может привести к XSS.
[Справочник Razor](https://learn.microsoft.com/en-us/aspnet/core/mvc/views/razor).

## 5. Архитектурный паттерн MVC

Model представляет данные и предметные правила, View формирует интерфейс,
Controller принимает ввод и выбирает результат. Бизнес-логику удобно выносить в сервисы.
В нашем проекте `Book` представляет книгу, `BookService` выполняет операции,
`BooksController` обрабатывает запрос, `Index.cshtml` отображает `BookPage`.
Разделение обязанностей позволяет менять интерфейс независимо от хранения данных
и проверять правила отдельно от HTML.
[Модель, представление и контроллер](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview).

## 6. Repository

Репозиторий предоставляет операции над коллекцией сущностей и скрывает детали хранения:
например, `GetByIdAsync`, `AddAsync`, `RemoveAsync`. Сервис использует контракт репозитория,
а реализация может работать с EF Core. Бизнес-правила остаются в сервисе.
В EF Core `DbSet` уже даёт многие операции репозитория, а `DbContext` объединяет изменения
в единицу работы. Дополнительная обёртка полезна для конкретной границы приложения,
но не обязательна, если лишь дублирует EF Core.

## 7. ViewComponent

Это повторно используемый фрагмент интерфейса с собственным классом и представлением.
Он может получать зависимости через DI и подготовить модель. Метод называется `Invoke`
или `InvokeAsync`. Вызов: `@await Component.InvokeAsync("BookCard", new { book })`.
ViewComponent не является HTTP endpoint и получает параметры от вызывающего кода.
В `Homework08` компонент формирует карточки книг.
[View components](https://learn.microsoft.com/en-us/aspnet/core/mvc/views/view-components).

## 8. Middleware

Middleware образуют конвейер HTTP-запроса. Каждый компонент выполняет работу до/после
следующего или завершает обработку сам. Порядок регистрации влияет на результат.
Например, обработчик исключений ставят перед кодом, чьи ошибки нужно перехватить.

```csharp
app.Use(async (context, next) =>
{
    var started = System.Diagnostics.Stopwatch.StartNew();
    await next(context);
    app.Logger.LogInformation("Request took {Elapsed} ms", started.ElapsedMilliseconds);
});
```

Middleware видит `HttpContext`; MVC-фильтр дополнительно работает с контекстом действия.
[Конвейер middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).

## 9. Фильтры

Фильтры выполняют общую обработку на определённых этапах MVC: authorization, resource,
action, exception и result. Action filter может проверить аргументы перед действием,
result filter - дополнить обработку результата. Exception filter относится к MVC,
поэтому для глобального перехвата ошибок конвейера используют middleware.
Фильтры подключаются глобально, к контроллеру или действию. В `Homework08`
глобальный `AutoValidateAntiforgeryTokenAttribute` защищает изменяющие формы.
[Фильтры MVC](https://learn.microsoft.com/en-us/aspnet/core/mvc/controllers/filters).

## 10. API, HTTP-методы и ответы

API - контракт взаимодействия программ. HTTP API описывает адреса, методы,
форматы запросов/ответов и ошибки.

| Метод | Назначение | Пример |
| --- | --- | --- |
| GET | Чтение | `GET /api/products/1` |
| POST | Создание/обработка | `POST /api/products` |
| PUT | Задать состояние ресурса целиком | `PUT /api/products/1` |
| PATCH | Частичное изменение | `PATCH /api/products/1` |
| DELETE | Удаление | `DELETE /api/products/1` |
| HEAD | Заголовки без тела | Проверка метаданных |
| OPTIONS | Доступные возможности | В том числе CORS preflight |

GET безопасен по смыслу метода. PUT и DELETE идемпотентны: повторение должно иметь
тот же предполагаемый эффект; код ответа при повторном DELETE может измениться.
[Методы HTTP](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Methods).

Типовые коды: 200 успех, 201 создано (часто с `Location`), 204 успех без тела,
400 неверный запрос, 401 нужна аутентификация, 403 доступ запрещён,
404 ресурс не найден, 409 конфликт состояния, 500 ошибка сервера.
В наших API ошибки возвращаются в формате ProblemDetails.

## 11. REST

REST - архитектурный стиль: клиент и сервер разделены; запрос самодостаточен
(stateless); интерфейс единообразен; учитываются кэширование и слои системы.
Ресурс имеет идентификатор, а его представление передаётся, например, в JSON.
`/api/products/7` обозначает товар, HTTP-метод задаёт операцию.
REST не сводится к CRUD, JSON или красивым URL; гипермедиа также входит
в ограничения исходного стиля. Учебные CRUD API используют часть этих принципов.

## Что показать в репозитории

`Homework08`: DI, MVC, Razor, сервис, ViewComponent, CSRF, поиск и пагинация.
`Homework09`: REST CRUD и клиент `fetch`.
`Homework10`: DTO, валидация, Code First, связи, Swagger и обработка ошибок.
