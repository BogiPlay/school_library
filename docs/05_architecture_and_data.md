# Архитектура и модел на данните

**Спринт:** 4 – Архитектура и организация на проекта  
**Свързани документи:** `02_requirements.md`, `03_use_cases.md`, `06_interface_prototype.md`  
**Код:** `src/` (решение `SchoolLibrary.sln` в корена на хранилището)

## 1. Избран архитектурен подход

**Технология:** C# / .NET 8, настолно приложение с Windows Forms, данни в локален JSON файл.

**Архитектура:** слоеста (layered) с четири проекта. Всеки слой зависи само от слоевете под себе си, а бизнес логиката не знае нищо нито за прозорците, нито за начина на съхранение.

| Причина | Свързано изискване |
|---|---|
| Интерфейсът, бизнес логиката и данните са в отделни проекти – не може случайно да се смесят. | NFR-06 |
| Приложението е предназначено за компютъра в библиотеката с Windows. | NFR-07 |
| Бизнес правилата (BR-01 – BR-12) са на едно място (`LibraryService`) и могат да се тестват без интерфейс и без файл. | NFR-05, тестове |
| Хранилищата са зад интерфейси – JSON файлът може по-късно да се смени с SQLite без промяна в логиката и формите. | FR-12, FR-14 |
| JSON файлът не изисква инсталиране на сървър за бази данни – подходящо за една училищна библиотека. | NFR-07, допускане 1 |

## 2. Схема на компонентите

```mermaid
flowchart TB
    subgraph UI["SchoolLibrary.UserInterface (Windows Forms)"]
        MF[MainForm<br/>навигация]
        VIEWS[HomeView · CatalogView · ReadersView<br/>LoansView · диалози]
    end

    subgraph APP["SchoolLibrary.Application (бизнес логика)"]
        LS[LibraryService<br/>заемане · връщане · просрочия · справки]
        CS[CatalogService<br/>книги · екземпляри · търсене]
        RS[ReaderService<br/>читатели]
        AUTH[AuthService<br/>вход · роли]
        IREPO[[IBookRepository · IBookCopyRepository<br/>IReaderRepository · ILoanRepository<br/>IUserRepository · IUnitOfWork · IClock]]
    end

    subgraph DOM["SchoolLibrary.Domain (модел)"]
        ENT[Book · BookCopy · Reader · Loan · SystemUser<br/>LibraryRules · IdentifierKey]
    end

    subgraph INF["SchoolLibrary.Infrastructure (хранилище и интеграция)"]
        AS[LibraryApp<br/>composition root]
        REPOS[BookRepository · BookCopyRepository<br/>ReaderRepository · LoanRepository · UserRepository]
        STORE[JsonDataStore<br/>резервно копие · цялост]
        LOCK[DataFileLock<br/>един прозорец]
        CLK[SystemClock]
    end

    TESTS[[SchoolLibrary.Tests<br/>Component · Integration · System · Regression]]
    FILE[(library.json<br/>+ .bak · .lock)]

    MF --> AS
    TESTS --> AS
    AS -.заключва.-> LOCK
    LOCK --- FILE
    MF --> VIEWS
    VIEWS --> LS & CS & RS & AUTH
    AS -.създава.-> LS & CS & RS & AUTH & REPOS & STORE
    LS & CS & RS & AUTH --> IREPO
    LS & CS & RS --> ENT
    REPOS -.реализира.-> IREPO
    REPOS --> STORE
    CLK -.реализира.-> IREPO
    STORE <--> FILE
    REPOS --> ENT
```

**Посока на зависимостите:** `UserInterface → Application → Domain` и `Infrastructure → Application, Domain`. Application дефинира интерфейсите на хранилищата, а Infrastructure ги реализира (dependency inversion). Само `LibraryApp` (Infrastructure) свързва конкретните класове. Програмата и системните тестове използват един и същ `LibraryApp`, така че тестовете проверяват точно интеграцията, с която работи библиотекарят (Спринт 8).

## 3. Основни компоненти и отговорности

| Компонент | Проект | Отговорност | Зависимости |
|---|---|---|---|
| `Book`, `BookCopy`, `Reader`, `Loan`, `SystemUser` | Domain | Данни и прости правила, които зависят само от самия обект (напр. `Loan.IsOverdue` – BR-08). | – |
| `LibraryRules` | Domain | Настройки на правилата: срок 14 дни (BR-05), до 3 активни заемания (BR-06). | – |
| `LibraryService` | Application | Заемане (UC-01) и връщане (UC-02), проверка на BR-01 – BR-10, наличност, активни и просрочени заемания, справки. | хранилища, `IUnitOfWork`, `IClock`, `LibraryRules` |
| `CatalogService` | Application | Добавяне и редакция на заглавия и екземпляри, уникален инвентарен номер (FR-02), деактивиране (BR-11), търсене и статус (FR-04, FR-05). | `IBookRepository`, `IBookCopyRepository`, `ILoanRepository` |
| `ReaderService` | Application | Регистър на читателите, уникален номер на карта, валидация (FR-03), деактивиране (BR-10). |
| `BookValidator`, `ReaderValidator` | Application | Нормализиране на въведения текст и проверки със съобщения на български (FR-11). | Domain | `IReaderRepository` |
| `AuthService` | Application | Вход и роля на текущия потребител (FR-13, NFR-04). | `IUserRepository` |
| `I…Repository`, `IUnitOfWork`, `IClock` | Application | Договори за достъп до данните и до текущата дата. | Domain |
| `OperationResult` | Application | Успех/неуспех + разбираемо съобщение за потребителя (FR-11). | – |
| `JsonDataStore` | Infrastructure | Зареждане и атомарно записване на всички данни в `library.json`; резервно копие и възстановяване (FR-12, NFR-02). | файлова система |
| `LibraryDataValidator` | Infrastructure | Проверка на целостта на заредените данни (NFR-03). | Domain |
| `…Repository` | Infrastructure | Реализация на интерфейсите върху заредените данни. | `JsonDataStore` |
| `SystemClock` | Infrastructure | Реалната текуща дата. | – |
| `MainForm`, `CatalogView`, `ReadersView`, диалози | UserInterface | Показване на данни и приемане на действия. Не съдържат бизнес правила и не четат файла директно. | услугите от Application |
| `LibraryApp` | Infrastructure | Интеграция: създава и свързва модулите „Книги“, „Читатели“ и „Заемания“ върху общо хранилище; заключва файла с данни. Използва се от програмата и от тестовете. | всички проекти без UI |
| `DataFileLock` | Infrastructure | Само един прозорец на програмата върху файла с данни (DEF-01). | файлова система |
| `IdentifierKey` | Domain | Сравнение на инвентарни номера и карти без значение от главни/малки букви и от кирилица/латиница с еднакъв вид (DEF-03). | – |

## 4. Модел на обектите и връзки

```mermaid
classDiagram
    direction LR

    class Book {
        +int Id
        +string Title
        +string Author
        +string? Publisher
        +int? Year
    }
    class BookCopy {
        +int Id
        +int BookId
        +string InventoryNumber
        +bool IsActive
    }
    class Reader {
        +int Id
        +string CardNumber
        +string FirstName
        +string LastName
        +ReaderType Type
        +string? SchoolClass
        +bool IsActive
    }
    class Loan {
        +int Id
        +int ReaderId
        +int BookCopyId
        +DateOnly LoanDate
        +DateOnly DueDate
        +DateOnly? ReturnDate
        +bool IsActive
        +IsOverdue(today) bool
    }
    class SystemUser {
        +int Id
        +string Username
        +string PasswordHash
        +UserRole Role
    }
    class LibraryService {
        +PreviewLoan(readerId, bookCopyId) OperationResult~LoanPreview~
        +LendCopy(readerId, bookCopyId) OperationResult~Loan~
        +ReturnCopy(loanId) OperationResult
        +GetCopyStatus(bookCopyId) CopyStatus
        +GetActiveLoans() LoanView[]
        +GetOverdueLoans() LoanView[]
        +GetReaderHistory(readerId) LoanView[]
        +GetReport() LibraryReport
    }
    class ILoanRepository {
        <<interface>>
        +GetActive() Loan[]
        +GetByReaderId(id) Loan[]
        +GetActiveByCopyId(id) Loan?
    }
    class JsonDataStore {
        +LibraryData Data
        +Load()
        +SaveChanges()
        +RestoreFromBackup() string?
    }
    class MainForm

    Book "1" --> "1..*" BookCopy : има екземпляри
    Reader "1" --> "0..*" Loan : заема
    BookCopy "1" --> "0..*" Loan : история
    LibraryService ..> Loan : създава / приключва
    LibraryService --> ILoanRepository : използва
    LoanRepository ..|> ILoanRepository
    LoanRepository --> JsonDataStore
    MainForm --> LibraryService : извиква
```

| Обект | Основни данни | Връзки |
|---|---|---|
| Book (заглавие) | Заглавие, автор, издателство, година | 1 заглавие → много екземпляра |
| BookCopy (екземпляр) | Уникален инвентарен номер, активност | принадлежи на 1 заглавие; има 0..* заемания, но най-много 1 активно (BR-03) |
| Reader (читател) | Уникален номер на карта (R-0001…), име, фамилия, тип, клас, активност | 0..* заемания, най-много 3 активни (BR-06) |
| Loan (заемане) | Дата на заемане, краен срок, дата на връщане | свързва точно 1 читател с точно 1 екземпляр |
| SystemUser | Потребителско име, хеш на парола, роля | не е свързан с читателите в MVP |

**Защо Book и BookCopy са отделни:** две копия на „Под игото“ имат общо заглавие и автор, но различни инвентарни номера и се заемат независимо. Така не се повтарят библиографските данни, а наличността се следи за всеки физически екземпляр.

**Наличността не се пази като поле.** Статусът „наличен/зает“ се изчислява от това дали има активно заемане за екземпляра. Така няма как статусът и заеманията да се разминат (FR-05, FR-10).

## 5. Пример: поток при заемане (UC-01)

```mermaid
sequenceDiagram
    actor L as Библиотекар
    participant V as LoansView
    participant S as LibraryService
    participant R as Хранилища
    participant D as JsonDataStore

    L->>V: избира читател и екземпляр
    V->>S: PreviewLoan(readerId, copyId)
    S-->>V: срок или причина за отказ
    L->>V: „Потвърди заемане“
    V->>S: LendCopy(readerId, copyId)
    S->>R: читател, екземпляр, активни заемания
    S->>S: проверка BR-01, BR-02, BR-03, BR-06, BR-07, BR-10
    alt нарушено правило
        S-->>V: OperationResult.Fail("причина")
        V-->>L: съобщение защо не може
    else всичко е наред
        S->>R: Add(нов Loan: дата = днес, срок = днес + 14 дни)
        S->>D: SaveChanges()
        S-->>V: OperationResult.Ok(loan)
        V-->>L: „Заето до ДД.ММ.ГГГГ“
    end
```

## 6. Съхранение на данните

- Файл `%LOCALAPPDATA%\SchoolLibrary\library.json` (напр. `C:\Users\<потребител>\AppData\Local\SchoolLibrary\library.json`); съдържа списъците `Books`, `BookCopies`, `Readers`, `Loans`, `Users`. Папката се създава при първия запис.
- Записът е атомарен: данните се пишат във временен файл, който след това замества стария. При прекъсване старият файл остава цял, а данните в паметта се връщат към последно записаните.
- Хранилищата връщат **копия** на записите. Промяна на обект в интерфейса не засяга данните, докато услугата не я валидира и запише.
- При всеки запис предишната версия остава като `library.json.bak` (атомарна подмяна с `File.Replace`).
- При зареждане `LibraryDataValidator` проверява целостта: уникални Id, инвентарни номера и карти, съществуващи връзки, най-много едно активно заемане на екземпляр, възможни дати.
- Повреден или нецялостен файл не срива програмата. Тя предлага възстановяване от `.bak`, а повреденият файл се преименува на `library.json.damaged-<дата>`. Програмата никога не започва с празни данни върху повреден файл, за да не го презапише.
- Просрочието не се записва – изчислява се при всяко показване спрямо днешната дата.
- Докато програмата е отворена, файлът `library.json.lock` е заключен. Втори прозорец върху същите данни не се отваря (DEF-01).
- Файлът с реални данни **не** се качва в Git (`.gitignore`), защото съдържа лични данни на ученици.
- Ако по-късно се премине към SQLite, се сменя само проектът Infrastructure.

## 7. Как да се отвори проектът

1. Инсталирайте Visual Studio 2022 (работно натоварване „.NET desktop development“) или .NET 8 SDK.
2. Отворете `SchoolLibrary.sln`.
3. Задайте `SchoolLibrary.UserInterface` като стартов проект и стартирайте (F5). Ще се отвори празният главен прозорец с навигация.
4. Тестовете се пускат от Test Explorer или с `dotnet test`.
