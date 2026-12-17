# ASP.NET Core homeworks

Учебные решения по ASP.NET Core. Каждый этап добавлен отдельным коммитом.

| Работа | Где находится |
| --- | --- |
| Занятия 1-14 | Homework01 - Homework07 |
| Занятия 15-16: MVC-каталог книг | [Homework08](Homework08) |
| 17-18: поиск без учёта регистра | Homework08, BookService |
| 19-20: пагинация | Homework08, BookPage |
| 21-22: фотографии в БД | Homework08, миграция BookCover |
| 23-24: сервисный слой | Homework08/Services |
| 25-26: ViewComponent | Homework08/ViewComponents |
| 27-28: итоговый MVC-проект | [Инструкция](Homework08/README.md) |
| 29-30: Web API и клиент | [Homework09](Homework09) |
| Товары и категории (задание backend-разработчика) | [Homework09](Homework09) |
| Клиенты и учредители («Теледок») | [Homework10](Homework10) |
| Вопросы к экзамену | [Ответы и примеры](Exam/answers.md) |

Новые проекты требуют .NET SDK 11. SQLite создаётся автоматически в Homework08/09.
Homework10 использует SQL Server LocalDB и миграции Code First.
Для запуска каждого проекта смотрите README в его папке.

## Проверки

Python 3.10+ без сторонних пакетов; запуск из корня:

```shell
python tests/mvc_smoke.py
python tests/catalog_smoke.py
python tests/clients_smoke.py
```

Последний скрипт требует SQL Server LocalDB и `sqlcmd`. Проверки используют
отдельные временные базы, не затрагивая данные обычного запуска приложения.
Если `dotnet` не находится в PATH, задайте `DOTNET_EXECUTABLE` с полным путём к SDK.
