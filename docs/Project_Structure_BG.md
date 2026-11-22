# Организация на проекта

Автор: Мартин Мартинов Петков, XII Г клас.
Тема: Платформа за услуги и поръчки за 3D принтиране.

## Решение и проекти

Отваря се `PrintingPlatform.sln`. Web използва Services и Data. Services използва Data. Tests използва трите проекта за unit тестове, проверка на EF схемата и интеграционни тестове през MVC.

## Къде се намира всяка част

| Път | Предназначение | Пример |
|---|---|---|
| src/PrintingPlatform.Web/Program.cs | Последователност на стартиране, middleware и маршрути | UseAuthentication преди UseAuthorization |
| Extensions/ServiceCollectionExtensions.cs | Регистрация на база, Identity, MVC и услуги чрез DI | AddApplicationServices |
| PrintingPlatform.Data/Common | Имена на роли и демо профили | RoleNames.cs |
| PrintingPlatform.Data/Models | Постоянните обекти от базата | PrintRequest.cs, Order.cs |
| PrintingPlatform.Data/Models/Enums | Допустими състояния | OrderStatus.cs |
| ViewModels | Данните за конкретните екрани, групирани по функция | Quotes/QuoteListItemViewModel.cs |
| PrintingPlatform.Data/Data/ApplicationDbContext.cs | EF Core контекст и набори от записи | DbSet<Order> |
| PrintingPlatform.Data/Data/PrintingRepository.cs | EF заявки, собственост и запис | FindQuoteAsync |
| PrintingPlatform.Data/Data/Configurations | Връзки, уникални индекси и SQL ограничения | QuoteConfiguration.cs |
| PrintingPlatform.Data/Data/Seed | Начални записи и профили за демонстрация | DbInitializer.cs |
| PrintingPlatform.Data/Migrations | Генерирана история на схемата | InitialCreate и snapshot |
| Controllers | HTTP действия и подготовка на данни за екрана | OrdersController.Index |
| PrintingPlatform.Services/Services | Поток на заявки, правила, файлове и управление на каталози | PrintingWorkflow.cs |
| PrintingPlatform.Services/Services/Interfaces | Договор за правилата на поръчките | IOrderWorkflow.cs |
| Views | Razor страници, групирани по контролер | Orders/Index.cshtml |
| Views/Shared | Общ layout и частични изгледи | _Layout.cshtml, _LoginPartial.cshtml |
| Areas/Admin | Администраторски каталог | CatalogController.cs |
| Areas/Operator | Заявки, оферти и статуси за оператора | WorkflowController.cs |
| Areas/Identity | Регистрация, която присвоява Customer | Register.cshtml.cs |
| wwwroot/css | Стилове | site.css |
| Properties/launchSettings.json | Локални адреси и профил за стартиране | https://localhost:7140 |
| tests/PrintingPlatform.Tests/Services | Unit тестове на правилата | OrderWorkflowTests.cs |
| tests/PrintingPlatform.Tests/Data | Проверка за съвпадение с миграцията | DatabaseModelTests.cs |
| tests/PrintingPlatform.Tests/Integration | HTTP тестове с Identity, антифалшификационни токени и база | PrintingWorkflowTests.cs |
| database | SQL Server скрипт за началната схема | InitialCreate.sql |
| docs | Концепция, структура и инструкции | Architecture.md |
| .github/workflows | Автоматични build, tests и publish artifact | ci.yml |
| .editorconfig | Единни правила за форматиране | Отстъп 4 интервала за C# |

Кратките пътища до контролерите, изгледите и настройките са спрямо `src/PrintingPlatform.Web`.

## Как се проследява един екран

При отваряне на `/Materials` контролерът извиква `PrintingRepository` за активните материали и ги преобразува в `MaterialListItemViewModel`. Razor изгледът показва списъка.

При `/Orders` контролерът взема идентификатора на влезлия клиент от Identity. Хранилището филтрира по собственика на заявката. Списъкът показва номер и статус, а подробностите включват историята.

`PrintingWorkflow` използва `IOrderWorkflow`, за да провери валидността на офертата и разрешените преходи на поръчката. `PrintingRepository` записва свързаните промени в едно извикване на EF Core.

## Защо отделяме Models и ViewModels

`Order` съдържа офертата, договорената сума, валутата, статуса и датите. `OrderListItemViewModel` предава само номера и статуса. Формите използват отделни модели с разрешените входни полета.

## Правила за четим код

Зависимостите се подават чрез конструктори. Контролерите проверяват достъпа и подготвят HTTP отговора. Services управлява бизнес операциите, а Data ги записва.

ViewModels са групирани по функция. Моделите за формуляри приемат само полетата, които клиентът има право да подаде.

Namespaces на entities и имената на таблиците са запазени. Папката Models/Enums използва общия namespace PrintingPlatform.Web.Models, за да се запази съвместимостта със съществуващия миграционен snapshot.

## Ред за изучаване и обяснение

1. README.md и START_HERE_BG.md за стартиране.
2. Models/Material.cs и Models/PrintRequest.cs за данните.
3. Data/ApplicationDbContext.cs и Data/Configurations/PrintRequestConfiguration.cs за базата.
4. Controllers/MaterialsController.cs и ViewModels/Materials/MaterialListItemViewModel.cs за извличането.
5. Views/Materials/Index.cshtml и Views/Shared/_Layout.cshtml за показването.
6. Services/OrderWorkflow.cs и съответните тестове за бизнес правилата.
7. Extensions/ServiceCollectionExtensions.cs и Program.cs за свързването и стартирането.

Миграциите са генерирани файлове. Не се преименуват и пренаписват ръчно при обикновена промяна на структурата на папките.
