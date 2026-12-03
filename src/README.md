# Програмен код

Решението `SchoolLibrary.sln` (в корена на хранилището) съдържа четири проекта в `src/` и един тестов проект в `tests/`. Подробна архитектура и диаграми: `docs/05_architecture_and_data.md`.

```text
src/
  SchoolLibrary.Domain/            модел – без зависимости
    Entities/                      Book, BookCopy, Reader, Loan, SystemUser
    Enums/                         ReaderType, UserRole, CopyStatus
    LibraryRules.cs                срок на заемане, лимит на активни заемания
  SchoolLibrary.Application/       бизнес логика – зависи само от Domain
    Abstractions/                  интерфейси на хранилищата, IUnitOfWork, IClock
    Models/                        OperationResult, CatalogItem, LoanView, LibraryReport
    Services/                      LibraryService, CatalogService, ReaderService, AuthService
  SchoolLibrary.Infrastructure/    съхранение – реализира интерфейсите от Application
    Storage/                       JsonDataStore, LibraryData
    Repositories/                  Book-, BookCopy-, Reader-, Loan-, UserRepository
    SystemClock.cs
  SchoolLibrary.UserInterface/     Windows Forms приложение
    Forms/                         MainForm (+ бъдещи изгледи)
    AppServices.cs                 свързва всички обекти при стартиране
    Program.cs
tests/
  SchoolLibrary.Tests/             xUnit тестове
```

## Правила

- Формите викат **само** услугите от Application. Не четат и не пишат файла с данни директно.
- Бизнес правилата (BR-xx) се реализират в Application, не във формите.
- Нов клас за достъп до данни → първо интерфейс в `Application/Abstractions`, после реализация в Infrastructure.
- Методите, които предстои да бъдат реализирани, хвърлят `NotImplementedException` и имат коментар `TODO PB-xx` с номера на задачата от backlog-а.

## Текущо състояние (след Спринт 4)

Скелетът се отваря във Visual Studio и стартира празен главен прозорец с навигацията от прототипа. Логиката на услугите и хранилищата предстои (PB-02 – PB-13). Реализирано е само правилото за просрочване `Loan.IsOverdue` (BR-08) с три теста.
