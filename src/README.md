# Програмен код

Решението `SchoolLibrary.sln` (в корена на хранилището) съдържа четири проекта в `src/` и един тестов проект в `tests/`. Подробна архитектура и диаграми: `docs/05_architecture_and_data.md`.

```text
src/
  SchoolLibrary.Domain/            модел – без зависимости
    Entities/                      Book, BookCopy, Reader, Loan, SystemUser
    Enums/                         ReaderType, UserRole, CopyStatus
    LibraryRules.cs                срок на заемане, лимит на активни заемания
    IdentifierKey.cs               сравнение на инвентарни номера и карти
  SchoolLibrary.Application/       бизнес логика – зависи само от Domain
    Abstractions/                  интерфейси на хранилищата, IUnitOfWork, IClock, DataStoreException
    Validation/                    BookValidator, ReaderValidator
    Models/                        OperationResult, CatalogItem, TitleAvailability, LoanView, LoanPreview, LibraryReport
    Services/                      LibraryService, CatalogService, ReaderService, AuthService
  SchoolLibrary.Infrastructure/    съхранение – реализира интерфейсите от Application
    Storage/                       JsonDataStore, LibraryData, LibraryDataValidator, DataFileLock
    Repositories/                  Book-, BookCopy-, Reader-, Loan-, UserRepository
    SystemClock.cs
    LibraryApp.cs                  сглобява модулите – използва се от програмата и тестовете
    DemoData.cs                    примерни данни за демонстрацията
  SchoolLibrary.UserInterface/     Windows Forms приложение
    Forms/                         MainForm, диалози за книги и читатели
    Views/                         HomeView, CatalogView, ReadersView, LoansView
    Demo/                          Demo-new.cmd, Demo-continue.cmd
    Program.cs
tests/
  SchoolLibrary.Tests/             xUnit тестове: Component, Integration, System, Regression
```

## Правила

- Формите викат **само** услугите от Application. Не четат и не пишат файла с данни директно.
- Бизнес правилата (BR-xx) се реализират в Application, не във формите.
- Нов клас за достъп до данни → първо интерфейс в `Application/Abstractions`, после реализация в Infrastructure.
- Методите, които предстои да бъдат реализирани, хвърлят `NotImplementedException` и имат коментар `TODO PB-xx` с номера на задачата от backlog-а.

## Текущо състояние (след Спринт 9 – версия 1.0.0, .NET 10)

- **Готово:** съхранение в JSON, модул „Книги“ (`CatalogService`, `CatalogView`), модул „Читатели“ (`ReaderService`, `ReadersView`), заемане и връщане (`LibraryService`, `LoansView`), търсене по думи и наличност по заглавия, справка и екран „Начало“ (`HomeView`), резервно копие и проверка на целостта на данните, един отворен прозорец върху данните, валидация, 224 теста. Модулите се сглобяват в `LibraryApp`. Демо данни: `DemoData` (`--demo`, `--reset`).
- **Предстои:** вход (`AuthService` – PB-13), екран „Справки“ с експорт (PB-19).
