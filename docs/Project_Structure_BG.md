# Организация на проекта

Автор: Мартин Мартинов Петков, XII Г клас.
Тема: Платформа за услуги и поръчки за 3D принтиране.

## Решение и проекти

Отваря се PrintingPlatform.sln. Решението съдържа PrintingPlatform.Web за уеб приложението и PrintingPlatform.Tests за автоматизираните тестове. Това са единствените два проекта. Папките вътре групират файловете по предназначение.

## Къде се намира всяка част

| Път | Предназначение | Пример |
|---|---|---|
| src/PrintingPlatform.Web/Program.cs | Последователност на стартиране, middleware и маршрути | UseAuthentication преди UseAuthorization |
| Extensions/ServiceCollectionExtensions.cs | Регистрация на база, Identity, MVC и услуги чрез DI | AddApplicationServices |
| Common/RoleNames.cs | Имената на ролите на едно място | Administrator |
| Models | Постоянните обекти от базата, всеки в отделен файл | PrintRequest.cs, Order.cs |
| Models/Enums | Допустими състояния | OrderStatus.cs |
| ViewModels | Данните за конкретните екрани, групирани по функция | Quotes/QuoteListItemViewModel.cs |
| Data/ApplicationDbContext.cs | EF Core контекст и набори от записи | DbSet<Order> |
| Data/Configurations | Връзки, уникални индекси и SQL ограничения по модел | QuoteConfiguration.cs |
| Data/Seed | Начални роли, услуги и материали | DbInitializer.cs |
| Migrations | Генерирана история на схемата | InitialCreate и snapshot |
| Controllers | HTTP действия и подготовка на данни за екрана | OrdersController.Index |
| Services | Бизнес правила | OrderWorkflow.cs |
| Services/Interfaces | Договори на услугите | IOrderWorkflow.cs |
| Views | Razor страници, групирани по контролер | Orders/Index.cshtml |
| Views/Shared | Общ layout и частични изгледи | _Layout.cshtml, _LoginPartial.cshtml |
| Areas/Admin | Отделна област за администратор | DashboardController.cs |
| wwwroot/css | Стилове | site.css |
| Properties/launchSettings.json | Локални адреси и профил за стартиране | https://localhost:7140 |
| tests/PrintingPlatform.Tests/Services | Unit тестове на правилата | OrderWorkflowTests.cs |
| tests/PrintingPlatform.Tests/Data | Проверка за съвпадение с миграцията | DatabaseModelTests.cs |
| database | SQL Server скрипт за началната схема | InitialCreate.sql |
| docs | Концепция, структура и инструкции | Architecture.md |
| .github/workflows | Автоматични build, tests и publish artifact | ci.yml |
| .editorconfig | Единни правила за форматиране | Отстъп 4 интервала за C# |

Пътищата без src/PrintingPlatform.Web в първата колона са спрямо уеб проекта, освен изрично посочените коренни папки.

## Как се проследява един екран

При отваряне на /Materials маршрутът избира MaterialsController.Index. Контролерът получава ApplicationDbContext чрез конструктора. EF Core извлича активните материали и ги преобразува в MaterialListItemViewModel. Контролерът предава списъка на Views/Materials/Index.cshtml, който показва полетата. Общата навигация идва от Views/Shared/_Layout.cshtml.

При /Orders първо се изисква вход. Контролерът взема идентификатора на влезлия потребител и филтрира заявката към базата по собственост. До изгледа стигат само полетата за списъка: номер и статус. Потребителският идентификатор не се взема от формуляр.

OrderWorkflow съдържа отделно правилата за допустима промяна на статус и валидност на оферта. Те са тествани. Свързването им с действия за създаване и промяна на поръчки предстои, защото текущият етап съдържа начални списъчни екрани.

## Защо отделяме Models и ViewModels

Order описва какво съхраняваме: оферта, договорена сума, валута, статус и дати. OrderListItemViewModel описва какво е нужно на списъчния екран: номер и статус. Затова изгледът не получава целия обект от базата. При бъдещи форми за въвеждане отделният ViewModel ще позволява да се приемат само разрешени полета.

## Правила за четим код

Един основен клас или enum се поставя в един файл със същото име. Използват се обикновени конструктори, описателни имена и многострочно форматиране. В контролерите остават проверките за достъп и подготовката на HTTP отговора; променящите бизнес операции се реализират в Services. Конфигурациите на базата стоят отделно от стартирането на приложението.

Не се добавят празни файлове или неизползвани слоеве само за бройка. Текущите пет ViewModels се използват от петте съществуващи списъчни екрана. При добавяне на нова форма нейният ViewModel се създава в съответната функционална подпапка.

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
