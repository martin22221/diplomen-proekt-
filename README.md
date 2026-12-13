# Платформа за услуги и поръчки за 3D принтиране

Дипломен проект на тема **Платформа за услуги и поръчки за 3D принтиране**. Автор: Мартин Мартинов Петков, XII Г клас, ЧПГДН „СофтУни БУДИТЕЛ“.

## Предназначение

Платформа за едно студио с клиентски заявки, оферти, поръчки и проследяване на изработката. [Статусът на етап 2](docs/Stage2_Status_BG.md) съдържа проверките и сценария за демонстрация.

## Технологии

C#, .NET 10, ASP.NET Core MVC/Razor, Identity, EF Core, MS SQL Server, xUnit, GitHub Actions. Пакетите са с фиксирани версии за възпроизводимост.

## Предпоставки

.NET 10 SDK с ASP.NET Core runtime 10.0.16 или по-нов (по-старите 10.0.x съдържат известни уязвимости), Git и SQL Server. На Windows може да използвате SQL Server Express LocalDB. Изпълнете командите от корена на проекта.

```powershell
dotnet --version
dotnet tool restore
dotnet restore PrintingPlatform.sln
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=PrintingPlatform;Trusted_Connection=True;MultipleActiveResultSets=true" --project src/PrintingPlatform.Web
dotnet run --no-launch-profile --project src/PrintingPlatform.Web -- --seed
dotnet dev-certs https --trust
dotnet run --no-launch-profile --project src/PrintingPlatform.Web -- --urls https://localhost:7140
```

Отворете `https://localhost:7140`. За SQL Server с автентикация задайте връзката в User Secrets или в променливата `ConnectionStrings__DefaultConnection`. При нормално стартиране приложението не прилага миграции и не добавя начални записи.

`--seed` прилага миграциите, добавя липсващите начални материали, услуга и роли и запазва текущите записи и тяхната активност. За прилагане само на миграциите използвайте следната команда.

```powershell
dotnet ef database update --project PrintingPlatform.Data --startup-project src/PrintingPlatform.Web
```

`database/InitialCreate.sql` е справочен скрипт за същата миграция. Прилагайте схемата чрез EF.

## Функционалност

- Клиентът се регистрира, подава заявка с материал, услуга, количество и STL файл, приема оферта и вижда историята на поръчката.
- Операторът преглежда заявките, изтегля моделите, изпраща оферта и променя статуса на поръчката.
- Администраторът добавя, редактира и деактивира материали и услуги. Съществуващите заявки запазват връзките си към тях.
- Моделите са ASCII или binary STL до 20 MiB. По подразбиране се съхраняват в `uploads` под корена на Web, извън `wwwroot`. Задайте `ModelStorage__Path` за отделна постоянна директория и архивирайте файловете заедно с базата.

## Структура

Решението съдържа `PrintingPlatform.Web` за HTTP и интерфейса, `PrintingPlatform.Services` за бизнес правилата, `PrintingPlatform.Data` за моделите, хранилищата и миграциите и `PrintingPlatform.Tests` за проверките.

Подробна карта на папките, обяснение на потока и ред за изучаване: **docs/Project_Structure_BG.md**.

## Тестове

```powershell
dotnet build PrintingPlatform.sln --configuration Release
dotnet test PrintingPlatform.sln --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory TestResults/Stage2-SQLite
```

По подразбиране MVC интеграционните тестове използват временна SQLite база. За проверка на миграцията, транзакциите и едновременното приемане върху SQL Server изпълнете същия набор с `PRINTINGPLATFORM_TEST_SQL_SERVER`. Тестовете създават собствена база с уникално име и я оставят за преглед. Използвайте локален или отделен тестов сървър с право за създаване на база.

```powershell
$env:PRINTINGPLATFORM_TEST_SQL_SERVER = 'Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Connect Timeout=15'
dotnet test PrintingPlatform.sln --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory TestResults/Stage2-SqlServer
```

## Потребители и роли

Публичната регистрация присвоява `Customer`. Старите клиентски профили без роля запазват достъпа до собствените си записи. Работните екрани изискват `Operator` или `Administrator` според функцията.

В Development `--seed-demo` създава по един профил за всяка роля. Задайте `DemoUsers:CustomerPassword`, `DemoUsers:OperatorPassword` и `DemoUsers:AdministratorPassword` чрез User Secrets или съответните променливи с `__`. Повторното зареждане запазва съществуващите пароли. [Стъпките за демонстрация](docs/Stage2_Status_BG.md) съдържат точните команди и адреси.

## Документация и статус

- [Увод](docs/Introduction_BG.md), [архитектура и данни](docs/Architecture.md) и [структура на кода](docs/Project_Structure_BG.md).
- [Анализ за етап 1](docs/Stage1_Analysis_BG.md) и [статус и демонстрация за етап 2](docs/Stage2_Status_BG.md).

[Хранилище на проекта](https://github.com/martin22221/diplomen-proekt-).

## Отваряне във Visual Studio

Автор: Мартин Мартинов Петков, XII Г клас.

1. Разархивирайте целия архив в постоянна папка.
2. Отворете PrintingPlatform.sln през File → Open → Project/Solution.
3. Изчакайте възстановяването на NuGet пакетите.
4. Изберете PrintingPlatform.Web като Startup Project.
5. Следвайте настройките за SQL Server и User Secrets по-горе.

За работа в IDE използвайте Visual Studio 2026 с ASP.NET and web development и .NET 10 SDK.
