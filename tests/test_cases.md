# Тестови случаи

Автоматизираните тестове са в `tests/SchoolLibrary.Tests` и се изпълняват с `dotnet test` или автоматично при всеки push (GitHub Actions → „Build and test“). Ръчните тестове (TC-M…) проверяват екраните и се попълват след изпълнение на компютър с Windows.

## Модул „Книги“ (Спринт 5)

| ID | Свързано изискване | Предусловия | Вход | Стъпки | Очакван резултат | Автоматизиран тест | Статус |
|---|---|---|---|---|---|---|---|
| TC-01 | FR-01 | Празен каталог | „Под игото“, „Иван Вазов“, INV-0001 | Добавяне на книга | Записът е в каталога със статус „Наличен“ | `AddBookWithCopy_ValidData_AppearsInCatalogAsAvailable` | Автоматизиран |
| TC-02 | FR-11 | Празен каталог | Празно заглавие / автор | Добавяне на книга | Отказ със съобщение „Заглавието е задължително.“ / „Авторът е задължителен.“; нищо не се записва | `AddBookWithCopy_MissingRequiredField_IsRejected` | Автоматизиран |
| TC-03 | FR-11 | – | Всички полета празни | Добавяне | Показват се всички грешки наведнъж | `AddBookWithCopy_SeveralErrors_AreAllReported` | Автоматизиран |
| TC-04 | FR-11 | – | Година 1449 или 2028 | Добавяне | Отказ – невъзможна година | `AddBookWithCopy_ImpossibleYear_IsRejected` | Автоматизиран |
| TC-05 | FR-02 | – | „INV 0001“, „INV_0001“, 21 символа | Добавяне | Отказ – невалиден инвентарен номер | `AddBookWithCopy_InvalidInventoryNumber_IsRejected` | Автоматизиран |
| TC-06 | FR-02 | Има INV-0001 | INV-0001, inv-0001, „ INV-0001 “ | Добавяне на друга книга | Отказ „вече е използван“; каталогът остава с 1 запис | `AddBookWithCopy_DuplicateInventoryNumber_IsRejected` | Автоматизиран |
| TC-07 | FR-01 | Има книга с INV-0001 | INV-0002 | Добави екземпляр | Две независими копия на едно заглавие | `AddCopy_ToExistingBook_CreatesSecondIndependentCopy` | Автоматизиран |
| TC-08 | FR-02 | Има INV-0001 | INV-0001 | Добави екземпляр | Отказ | `AddCopy_DuplicateInventoryNumber_IsRejected` | Автоматизиран |
| TC-09 | FR-01 | Книга с 2 екземпляра | Нова година и издателство | Редакция | Промяната се вижда при всички екземпляри | `UpdateBook_ValidData_ChangesAllCopies` | Автоматизиран |
| TC-10 | FR-11 | Има книга | Празно заглавие | Редакция | Отказ; старите данни остават | `UpdateBook_InvalidData_LeavesStoredBookUnchanged` | Автоматизиран |
| TC-11 | FR-02 | INV-0001 и INV-0002 | Ново заглавие + INV-0002 за първия | Редакция | Отказ; нито заглавието, нито номерът се променят | `UpdateBookAndCopy_DuplicateInventoryNumber_SavesNothing` | Автоматизиран |
| TC-12 | BR-11 | Свободен екземпляр | – | Деактивирай | Статус „Неактивен“ | `SetCopyActive_False_MarksCopyInactive` | Автоматизиран |
| TC-13 | BR-11 | Зает екземпляр | – | Деактивирай | Отказ „в момента е зает“ | `SetCopyActive_False_ForCopyOnLoan_IsRejected` | Автоматизиран |
| TC-14 | FR-04 | 2 книги | „игото“, „ВАЗОВ“, „inv-0002“ | Търсене | Намира се точната книга, без значение от главни/малки букви | `Search_ByTitleAuthorOrInventoryNumber_FindsBook` | Автоматизиран |
| TC-15 | FR-04 | – | „Хари Потър“ | Търсене | Празен резултат („Няма намерени книги.“ на екрана) | `Search_NoMatch_ReturnsEmptyList` | Автоматизиран |
| TC-16 | NFR-01 | 1000 екземпляра | „игото“, „INV-0999“ | Търсене | Под 2 секунди | `Search_In1000Copies_TakesLessThanTwoSeconds` | Автоматизиран |
| TC-17 | FR-12 | Книги и деактивиран екземпляр | – | Рестартиране | Всички данни и статуси са запазени | `Data_SurvivesApplicationRestart` | Автоматизиран |

## Модул „Читатели“ (Спринт 5)

| ID | Свързано изискване | Предусловия | Вход | Стъпки | Очакван резултат | Автоматизиран тест | Статус |
|---|---|---|---|---|---|---|---|
| TC-20 | FR-03 | – | Мария Иванова, ученик, 10Б | Добавяне | Записан, активен | `AddReader_ValidStudent_IsSavedAndActive` | Автоматизиран |
| TC-21 | FR-03 | – | Учител с попълнен клас | Добавяне | Записан, класът се игнорира | `AddReader_Teacher_DoesNotNeedClass_AndClassIsIgnored` | Автоматизиран |
| TC-22 | FR-03 | – | „10 б“, „12a“ | Добавяне | Класът се записва като „10Б“, „12A“ | `AddReader_SchoolClass_IsNormalized` | Автоматизиран |
| TC-23 | FR-11 | – | Празно име/фамилия, „Мария1“ | Добавяне | Отказ с ясно съобщение | `AddReader_InvalidName_IsRejected` | Автоматизиран |
| TC-24 | FR-11 | – | Ученик без клас, „13“, „0А“, „10БВ“ | Добавяне | Отказ | `AddReader_StudentWithInvalidClass_IsRejected` | Автоматизиран |
| TC-25 | FR-11 | – | Без тип | Добавяне | „Изберете тип…“ | `AddReader_WithoutType_IsRejected` | Автоматизиран |
| TC-26 | ID на читател | – | Празна карта ×2 | Добавяне | R-0001, R-0002 | `AddReader_WithoutCardNumber_GetsSequentialUniqueNumbers` | Автоматизиран |
| TC-27 | ID на читател | Има R-0007 | Празна карта | Добавяне | R-0008 | `AddReader_GeneratedNumber_SkipsNumbersAlreadyTaken` | Автоматизиран |
| TC-28 | ID на читател | Има R-0001 | R-0001, r-0001, „ R-0001 “ | Добавяне | Отказ „вече е дадена на друг читател“ | `AddReader_DuplicateCardNumber_IsRejected` | Автоматизиран |
| TC-29 | ID на читател | – | Двама с еднакво име | Добавяне | Приети, с различни карти | `TwoReadersWithSameName_AreAllowed_BecauseCardNumbersDiffer` | Автоматизиран |
| TC-30 | FR-03 | Има читател | Нов клас и фамилия | Редакция | Записано | `UpdateReader_ValidData_IsSaved` | Автоматизиран |
| TC-31 | ID на читател | Двама читатели | Картата на другия | Редакция | Отказ; картата не се променя | `UpdateReader_CardNumberOfAnotherReader_IsRejected` | Автоматизиран |
| TC-32 | FR-11 | Има читател | Празно име | Редакция | Отказ; старите данни остават | `UpdateReader_InvalidData_LeavesStoredReaderUnchanged` | Автоматизиран |
| TC-33 | BR-10 | Има читател | – | Деактивирай / Активирай | Статусът се сменя, читателят остава | `SetReaderActive_TogglesStatus_AndKeepsReader` | Автоматизиран |
| TC-34 | FR-03 | 2 читатели | „мария“, „R-0001“, „10б“ | Търсене | Намира точния читател | `Search_ByNameCardOrClass_FindsReader` | Автоматизиран |
| TC-35 | FR-12 | Читатели, един неактивен | – | Рестартиране | Данните и статусите са запазени; следващата карта е правилна | `Readers_SurviveApplicationRestart` | Автоматизиран |

## Заемане (Спринт 6)

| ID | Свързано изискване | Предусловия | Вход | Стъпки | Очакван резултат | Автоматизиран тест | Статус |
|---|---|---|---|---|---|---|---|
| TC-50 | FR-06, BR-04, BR-05 | Активен читател, наличен екземпляр; дата 03.12.2026 | – | Заемане | Активно заемане; дата 03.12.2026; срок 17.12.2026 | `LendCopy_AvailableCopy_CreatesActiveLoanWithTodayAndDueDate` | Автоматизиран |
| TC-51 | FR-05 | Наличен екземпляр | – | Заемане | Статус „Зает“ в каталога | `LendCopy_MarksCopyAsOnLoan_InStatusAndCatalog` | Автоматизиран |
| TC-52 | BR-05 | Срок 21 дни | – | Заемане | Срок = днес + 21 | `LendCopy_DueDate_FollowsConfiguredLoanPeriod` | Автоматизиран |
| TC-53 | BR-03 | Две копия, първото е заето | – | Заемане на второто | Успех | `LendCopy_OtherCopyOfSameTitle_CanBeLentWhileFirstIsOnLoan` | Автоматизиран |
| TC-54 | UC-01, стъпка 8 | – | – | Преглед | Показва срока, нищо не се записва | `PreviewLoan_ShowsDueDate_WithoutCreatingLoan` | Автоматизиран |
| TC-55 | BR-03 | Екземплярът е зает | Друг / същият читател | Заемане | Отказ „вече е зает“; остава 1 активно заемане | `LendCopy_SameCopyTwice_ToAnotherReader_IsRejected`, `LendCopy_SameCopyTwice_ToSameReader_IsRejected` | Автоматизиран |
| TC-56 | BR-10 | Неактивен читател | – | Заемане | Отказ | `LendCopy_InactiveReader_IsRejected` | Автоматизиран |
| TC-57 | BR-02 | Неактивен екземпляр | – | Заемане | Отказ | `LendCopy_InactiveCopy_IsRejected` | Автоматизиран |
| TC-58 | BR-01 | – | Несъществуващ читател / екземпляр | Заемане | Отказ | `LendCopy_UnknownReaderOrCopy_IsRejected` | Автоматизиран |
| TC-59 | BR-06 | 3 активни заемания | 4-та книга | Заемане | Отказ; след връщане – разрешено | `LendCopy_FourthBook_IsRejected_WhenLimitIsThree`, `LendCopy_AfterReturningABook_LimitAllowsNewLoan` | Автоматизиран |
| TC-60 | BR-07 | Просрочена книга | – | Заемане | Отказ със списък на просрочените | `LendCopy_ReaderWithOverdueBook_IsRejected` | Автоматизиран |
| TC-61 | BR-08 | Друга книга е на самия краен срок | – | Заемане | Разрешено | `LendCopy_OnDueDateOfOtherBook_IsAllowed_BecauseItIsNotOverdueYet` | Автоматизиран |
| TC-62 | FR-11 | Неактивен читател + зает екземпляр | – | Заемане | И двете причини в съобщението | `LendCopy_SeveralBrokenRules_AreAllReported` | Автоматизиран |
| TC-63 | NFR-02 | – | Отказано заемане | Рестартиране | Няма записано заемане | `LendCopy_Rejected_WritesNothing` | Автоматизиран |

## Връщане (Спринт 6)

| ID | Свързано изискване | Предусловия | Вход | Стъпки | Очакван резултат | Автоматизиран тест | Статус |
|---|---|---|---|---|---|---|---|
| TC-70 | FR-07, BR-09 | Активно заемане | – | Връщане след 5 дни | Записана действителна дата; заемането приключено; екземплярът е „Наличен“ | `ReturnCopy_ClosesLoan_AndMakesCopyAvailableAgain` | Автоматизиран |
| TC-71 | FR-07 | Върнат екземпляр | – | Ново заемане | Успех | `ReturnCopy_ReturnedCopy_CanBeLentAgain` | Автоматизиран |
| TC-72 | BR-09 | Върнато + активно заемане | – | История | И двете са в историята | `ReturnCopy_KeepsLoanInHistory` | Автоматизиран |
| TC-73 | UC-02, A2 | Вече върната | – | Повторно връщане | Отказ „вече е върната на …“ | `ReturnCopy_Twice_IsRejected` | Автоматизиран |
| TC-74 | UC-02 | Просрочена с 3 дни | – | Връщане | Съобщение „с 3 дни закъснение“ | `ReturnCopy_Late_ReportsDaysLate` | Автоматизиран |
| TC-75 | BR-07 | Читател блокиран заради просрочие | – | Връщане, после ново заемане | Новото заемане е разрешено | `ReturnCopy_OverdueBook_UnblocksReader` | Автоматизиран |
| TC-76 | UC-02, A1 | – | Инв. № без активно заемане | Търсене | „Няма активно заемане за екземпляр …“ | `FindActiveLoanByInventoryNumber_CopyNotOnLoan_ReturnsReason` | Автоматизиран |
| TC-77 | FR-09 | 2 активни заемания | – | Списък | Читател, карта, книга; подредени по срок | `GetActiveLoans_ShowsReaderAndBook_SortedByDueDate` | Автоматизиран |
| TC-78 | FR-08 | Просрочено, върнато и ново заемане | – | Просрочени | Само активното след срока, с брой дни | `GetOverdueLoans_ContainsOnlyActiveLoansAfterDueDate` | Автоматизиран |
| TC-79 | FR-12 | Заемане и връщане | – | Рестартиране | Статусите и историята са запазени | `LoanAndReturn_SurviveApplicationRestart` | Автоматизиран |

## Търсене и наличност (Спринт 7)

| ID | Свързано изискване | Вход | Очакван резултат | Автоматизиран тест | Статус |
|---|---|---|---|---|---|
| TC-80 | FR-04 | „вазов игото“, „игото вазов“, „  под    игото  “, „ДИМИТЪР“ | Правилен брой екземпляри; без значение от реда, интервалите и буквите | `Search_ByTitleAndAuthor_ReturnsCorrectCopies` | Автоматизиран |
| TC-81 | FR-04 | „вазов тютюн“ | Нищо – думите са от различни книги | `Search_ByTitleAndAuthor_ReturnsCorrectCopies` | Автоматизиран |
| TC-82 | FR-04 | null, „“, „   “ | Целият каталог | `Search_EmptyQuery_ReturnsWholeCatalog` | Автоматизиран |
| TC-83 | NFR-05 | `(`, `*`, `"`, `%`, `'; DROP` | Без грешка, празен резултат | `Search_SpecialCharacters_DoNotCrash_AndFindNothing` | Автоматизиран |
| TC-84 | FR-05 | Зает екземпляр, преди и след срока | Срок 17.12.2026; просрочен след срока | `Search_ShowsDueDate_AndOverdueFlag_ForCopyOnLoan` | Автоматизиран |
| TC-85 | FR-05 | 2 копия (1 заето), заглавие с 1 неактивно копие | „1 от 2 налични“; „Няма налични“ | `SearchTitles_ShowsAvailabilityPerTitle` | Автоматизиран |
| TC-86 | FR-05 | Всички копия заети | Не е налична; най-ранна дата на връщане | `SearchTitles_AllCopiesOnLoan_ShowsNotAvailable_WithEarliestReturn` | Автоматизиран |

## Просрочия и блокиране (Спринт 7)

| ID | Свързано изискване | Вход | Очакван резултат | Автоматизиран тест | Статус |
|---|---|---|---|---|---|
| TC-90 | FR-08, BR-08 | 0, 14, 15, 45 дни след заемане | Просрочено само след срока; 1 и 31 дни | `Overdue_IsCalculatedAgainstCurrentDate` | Автоматизиран |
| TC-91 | FR-08 | Заемане на 25.12.2026 | Срок 08.01.2027; просрочено от 09.01.2027 | `Overdue_AcrossNewYear_IsCorrect` | Автоматизиран |
| TC-92 | BR-05 | Заемане на 15.02.2028 | Срок 29.02.2028 | `DueDate_InLeapYear_FallsOnFebruary29` | Автоматизиран |
| TC-93 | FR-08 | Върната със закъснение | Не е в просрочените; историята пази датата | `ReturnedLate_IsNoLongerOverdue_ButHistoryShowsReturnDate` | Автоматизиран |
| TC-94 | BR-07 | Читател с 1 просрочена книга | Блокиран (въпреки лимита 3); друг читател – не | `Overdue_BlocksNewLoan_EvenBelowLimit_AndOnlyForThatReader` | Автоматизиран |
| TC-95 | BR-07, BR-08 | На срока / ден след него | Разрешено / отказано | `Overdue_BlockStartsTheDayAfterDueDate` | Автоматизиран |
| TC-96 | FR-10 | Налични, заети, просрочени, неактивни | Всеки екземпляр в точно една група | `GetReport_CountsEachCopyInExactlyOneGroup` | Автоматизиран |
| TC-97 | FR-12 | Рестартиране 30 дни по-късно | Просрочието е изчислено наново (16 дни) | `OverdueStatus_IsRecalculatedAfterRestart_OnLaterDate` | Автоматизиран |

## Съхранение

| ID | Свързано изискване | Очакван резултат | Автоматизиран тест | Статус |
|---|---|---|---|---|
| TC-40 | FR-12 | Първо стартиране без файл – празни данни | `Load_MissingFile_StartsWithEmptyData` | Автоматизиран |
| TC-41 | NFR-02 | Повреден файл → разбираемо съобщение, без срив | `Load_CorruptedFile_ThrowsUnderstandableError` | Автоматизиран |
| TC-42 | FR-12 | Кирилица, дати и типове се запазват | `SaveChanges_CreatesFolder_AndKeepsCyrillicReadable`, `SaveAndLoad_KeepsDatesAndEnums` | Автоматизиран |
| TC-43 | NFR-02 | Празен файл, `null`, прекъснат по средата файл → разбираемо съобщение | `Load_EmptyFile_…`, `Load_JsonNull_…`, `Load_TruncatedFile_…` | Автоматизиран |
| TC-44 | FR-12 | Липсващи списъци и непознати полета се приемат | `Load_MissingLists_AreTreatedAsEmpty`, `Load_UnknownFieldsFromNewerVersion_AreIgnored` | Автоматизиран |
| TC-45 | NFR-03 | 8 вида нарушена цялост се откриват при зареждане | `Load_InconsistentData_IsDetected` | Автоматизиран |
| TC-46 | NFR-02 | Предишната версия се пази като `.bak` | `SaveChanges_SecondSave_KeepsPreviousVersionAsBackup` | Автоматизиран |
| TC-47 | NFR-02 | Възстановяване от `.bak`; повреденият файл се запазва | `RestoreFromBackup_AfterCorruption_…`, `RestoreFromBackup_WithoutBackup_Throws` | Автоматизиран |
| TC-48 | NFR-02, FR-11 | Невъзможен запис → съобщение, нищо не е добавено, няма временен файл | `SaveChanges_WhenFileCannotBeWritten_…`, `SaveError_IsReportedAsMessage_AndNothingIsAdded` | Автоматизиран |
| TC-49 | NFR-01 | 1000 екземпляра се записват и зареждат | `SaveAndLoad_1000Copies_RoundTrip` | Автоматизиран |

## Системни сценарии (Спринт 8)

Подробно описание: `test_plan.md`, т. 4. Резултати: `test_results.md`.

| ID | Сценарий | Автоматизиран тест | Статус |
|---|---|---|---|
| ST-01 | Основен сценарий от начало до край | `ST01_MainScenario_FromEmptyLibraryToReturn` | Минава |
| ST-02 | Просрочие и блокиране | `ST02_OverdueScenario` | Минава |
| ST-03 | Лимит от 3 книги | `ST03_LoanLimitScenario` | Минава |
| ST-04 | Жизнен цикъл на екземпляр | `ST04_CopyLifecycleScenario` | Минава |
| ST-05 | Жизнен цикъл на читател | `ST05_ReaderLifecycleScenario` | Минава |
| ST-06 | Повреден файл и възстановяване | `ST06_CorruptedDataFileScenario` | Минава |
| ST-07 | Без двойно заемане след рестартиране | `ST07_NoDoubleLoanAcrossRestarts` | Минава |
| ST-08 | Натоварен срок – 90 дни операции | `ST08_BusyTermScenario_ReportsStayConsistent` | Минава |
| ST-09 | Демонстрацията за защитата стъпка по стъпка; демо данните в произволен ден | `DemoScript_RunsFromStartToEnd_WithoutTouchingData`, `DemoData_OnAnyDefenseDay_HasTheSameStartingState` и др. | Минава |

## Регресионни тестове за дефекти (Спринт 8)

| Дефект | Автоматизирани тестове | Преди поправката | След поправката |
|---|---|---|---|
| DEF-01 | `DEF01_SecondInstance_CannotOpenSameDataFile`, `DEF01_AfterClosing_DataFileCanBeOpenedAgain` | ✗ | ✔ |
| DEF-02 | `DEF02_SameBookAddedTwice_IsRejected_WithHintToAddCopy`, `DEF02_DifferentEdition_IsStillAllowed` | ✗ | ✔ |
| DEF-03 | `DEF03_LookAlikeCyrillicInventoryNumber_IsDuplicate`, `DEF03_SearchWithCyrillicLookAlike_FindsLatinInventoryNumber` | ✗ | ✔ |
| DEF-04 | `DEF04_DeactivatingReaderWithBooks_WarnsAboutBooksToReturn`, `DEF04_DeactivatingReaderWithoutBooks_HasNoWarning` | ✗ | ✔ |

## Ръчни тестове на екраните

| ID | Свързано изискване | Стъпки | Очакван резултат | Действителен резултат | Статус |
|---|---|---|---|---|---|
| TC-M1 | US-01 | Каталог → „Нова книга“ → попълване → „Запази“ | Съобщение за успех; книгата е в таблицата със статус „Наличен“ | [Попълнете] | [Попълнете] |
| TC-M2 | FR-11 | „Нова книга“ → само заглавие → „Запази“ | Предупреждение с липсващите полета; прозорецът остава отворен с въведеното | [Попълнете] | [Попълнете] |
| TC-M3 | US-03 | Читатели → „Нов читател“ → без карта → „Запази“ | Съобщение с генерирания номер R-0001 | [Попълнете] | [Попълнете] |
| TC-M4 | FR-12 | Добавете книга и читател → затворете програмата → стартирайте отново | Записите са налични | [Попълнете] | [Попълнете] |
| TC-M5 | UC-01 | Заемания → „Ново заемане“ → изберете читател и екземпляр → „Потвърди заемане“ | Преди потвърждението се вижда срокът; след него – съобщение; екземплярът изчезва от списъка с налични и е „Зает“ в каталога | [Попълнете] | [Попълнете] |
| TC-M6 | BR-06 | Заемете 3 книги на един читател и изберете четвърта | В полето за преглед се показва причината; бутонът „Потвърди заемане“ е неактивен | [Попълнете] | [Попълнете] |
| TC-M7 | UC-02 | „Приемане на връщане“ → въведете инв. № → „Потвърди връщане“ → „Да“ | Потвърждение със заглавие и читател; след „Да“ заемането изчезва от списъка; екземплярът е „Наличен“ | [Попълнете] | [Попълнете] |
| TC-M8 | FR-07 | Читатели → изберете читател → „История на заеманията“ | Виждат се и върнатите, и активните заемания | [Попълнете] | [Попълнете] |
| TC-M9 | FR-04, FR-05 | Каталог → „По заглавия“ → търсете „вазов“ | Всяко заглавие с „Налична (X от Y)“ или „Няма налични“ и дата на очаквано връщане | [Попълнете] | [Попълнете] |
| TC-M10 | FR-08 | Заемете книга, сменете датата на компютъра с 20 дни напред, стартирайте програмата | „Начало“ показва 1 просрочено заемане в червено; в каталога екземплярът е „Просрочен“ | [Попълнете] | [Попълнете] |
| TC-M11 | NFR-02 | Затворете програмата, повредете `library.json` (изтрийте половината текст), стартирайте | Предложение за възстановяване от резервното копие; след „Да“ – данните са налични, повреденият файл е запазен | [Попълнете] | [Попълнете] |
| TC-M12 | FR-12 | Заемете и върнете книга, затворете и отворете програмата | Историята и статусите са запазени | [Попълнете] | [Попълнете] |
| TC-M13 | DEF-06 | Каталог → изберете екземпляр → „Добави екземпляр“ → INV-0099 → „Запази“ | Новият екземпляр INV-0099 е избран в таблицата | [Попълнете] | [Попълнете] |
| TC-M14 | DEF-01 | Стартирайте програмата два пъти | Вторият път се показва „Програмата вече е отворена…“ и не се отваря втори прозорец | [Попълнете] | [Попълнете] |
| TC-M15 | – | Отворете програмата | Заглавието на прозореца е „Училищна библиотека 1.0.0“ | [Попълнете] | [Попълнете] |
| TC-M16 | демонстрация | Изпълнете `presentation/demo_script.md` от `Demo-new.cmd` до стъпка 12 | Всяка стъпка показва описаното в колона „Какво трябва да се види“ | [Попълнете] | [Попълнете] |
