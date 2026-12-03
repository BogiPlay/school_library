# Спринт 6 – Заемане и връщане

**Sprint goal:** Да се реализира надежден процес за заемане на свободен екземпляр и неговото връщане.

**Краен продукт:** работещи операции „Заемане“ и „Връщане“ с автоматизирани проверки.

## Sprint backlog

| ID | Задача | Backlog | Отговорник | Статус | Резултат |
|---|---|---|---|---|---|
| S6-01 | Модел Loan: читател, екземпляр, дата, краен срок, дата на връщане | PB-07 | Богдан Володин, Васил Димитров | Готово | `Domain/Entities/Loan.cs` (от Спринт 4), `LoanView`, `LoanPreview` |
| S6-02 | Проверка на правото на читателя да заема (BR-01, BR-06, BR-07, BR-10) | PB-07 | Богдан Володин, Васил Димитров | Готово | `LibraryService.CheckLoan` |
| S6-03 | Проверка на наличността на екземпляра (BR-02, BR-03) | PB-07 | Богдан Володин, Васил Димитров | Готово | `LibraryService.CheckLoan` |
| S6-04 | Автоматичен краен срок; екземплярът става „Зает“ | PB-07, PB-06 | Богдан Володин, Васил Димитров | Готово | `LibraryService.LendCopy` |
| S6-05 | Преглед преди потвърждение | PB-07 | Богдан Володин, Васил Димитров | Готово | `LibraryService.PreviewLoan` |
| S6-06 | Връщане: приключване на заема и освобождаване на екземпляра | PB-08 | Богдан Володин, Васил Димитров | Готово | `LibraryService.ReturnCopy` |
| S6-07 | Активни и просрочени заемания, история на читател | PB-09, PB-10 | Богдан Володин, Васил Димитров | Готово | `GetActiveLoans`, `GetOverdueLoans`, `GetReaderHistory` |
| S6-08 | Екран „Заемания“ с табове „Ново заемане“ и „Приемане на връщане“ | PB-07, PB-08, PB-10 | Богдан Володин, Васил Димитров | Готово | `UserInterface/Views/LoansView.cs` |
| S6-09 | „История на заеманията“ в екрана „Читатели“ | PB-08 | Богдан Володин, Васил Димитров | Готово | `Forms/LoanHistoryForm.cs` |
| S6-10 | Тестове за успешно и отказано заемане и за връщане | – | Богдан Володин, Васил Димитров | Готово | `tests/SchoolLibrary.Tests/LibraryServiceTests.cs` (35 теста) |
| S6-11 | Документация: тестови случаи, ръководство, backlog | – | Богдан Володин, Васил Димитров | Готово | `tests/test_cases.md`, `user-docs/user_guide.md` |
| S6-12 | Ръчна демонстрация на заемане и връщане на Windows | – | Богдан Володин, Васил Димитров | За проверка | TC-M5 – TC-M8 в `tests/test_cases.md` |

## Бизнес правила при заемане

| Правило | Какво проверява системата | Тест |
|---|---|---|
| BR-01, BR-10 | Читателят съществува и е активен | `LendCopy_InactiveReader_IsRejected`, `LendCopy_UnknownReaderOrCopy_IsRejected` |
| BR-02 | Екземплярът съществува и е активен | `LendCopy_InactiveCopy_IsRejected` |
| BR-03 | Екземплярът няма друго активно заемане | `LendCopy_SameCopyTwice_ToAnotherReader_IsRejected`, `…_ToSameReader_IsRejected` |
| BR-04, BR-05 | Дата = днес, срок = днес + 14 дни (настройка) | `LendCopy_AvailableCopy_CreatesActiveLoanWithTodayAndDueDate`, `LendCopy_DueDate_FollowsConfiguredLoanPeriod` |
| BR-06 | Най-много 3 активни заемания (настройка) | `LendCopy_FourthBook_IsRejected_WhenLimitIsThree` |
| BR-07, BR-08 | Няма просрочени книги; на самия срок още не е просрочено | `LendCopy_ReaderWithOverdueBook_IsRejected`, `LendCopy_OnDueDateOfOtherBook_IsAllowed_…` |
| BR-09 | Връщането записва дата и пази историята | `ReturnCopy_ClosesLoan_…`, `ReturnCopy_KeepsLoanInHistory` |

Когато са нарушени няколко правила, системата ги показва всички наведнъж.

## Критерии за завършване

| Критерий | Как е проверен | Статус |
|---|---|---|
| Свободен екземпляр се заема успешно. | `LendCopy_AvailableCopy_CreatesActiveLoanWithTodayAndDueDate`, `LendCopy_MarksCopyAsOnLoan_InStatusAndCatalog`; ръчен TC-M5 | ✔ |
| Един екземпляр не може да бъде зает два пъти едновременно. | `LendCopy_SameCopyTwice_ToAnotherReader_IsRejected`, `LendCopy_SameCopyTwice_ToSameReader_IsRejected`, `LoanAndReturn_SurviveApplicationRestart`. В екрана заетите екземпляри изобщо не се предлагат за избор, а услугата проверява отново при запис. | ✔ |
| Връщането приключва заема и прави екземпляра отново наличен. | `ReturnCopy_ClosesLoan_AndMakesCopyAvailableAgain`, `ReturnCopy_ReturnedCopy_CanBeLentAgain`; ръчен TC-M7 | ✔ |

Всички 107 автоматизирани теста (72 от Спринт 5 и 35 нови) се пускат в GitHub Actions на Windows при всеки push.

## Преглед на спринта

- **Решения:** заемането показва преглед (читател, книга, срок) преди потвърждението; връщането изисква потвърждение със заглавието и читателя (UC-02, стъпка 4). Записите за заемания никога не се изтриват. Подробности: `docs/07_decisions_and_changes.md`.
- **Извън обхвата:** справки и екран „Начало“ (PB-11), вход в системата (PB-13).
- **Следващ спринт:** справки, просрочия на началния екран и вход.
