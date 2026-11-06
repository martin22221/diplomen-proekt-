# Платформа за услуги и поръчки за 3D принтиране

Дипломен проект на тема **Платформа за услуги и поръчки за 3D принтиране**. Автор: Мартин Мартинов Петков, XII Г клас, ЧПГДН „СофтУни БУДИТЕЛ“.

## Предназначение

Платформа за едно студио: клиентска заявка с модел → оферта от оператор → приемане → поръчка и проследяване. Текущият пакет е начална структура за етап 1, а не завършена услуга.

## Технологии

C#, .NET 10, ASP.NET Core MVC/Razor, Identity, EF Core, MS SQL Server, xUnit, GitHub Actions. Пакетите са с изрични версии за възпроизводимост; преди реално внедряване се проверяват и обновяват поддържаните security patches.

## Предпоставки

.NET 10 SDK, Git, MS SQL Server или SQL Server Express LocalDB на Windows. Не използвайте SQLite като доказателство за изисквания SQL Server. За начално локално стартиране на Windows е подходящ LocalDB. Стартирайте от корена на проекта.

```powershell
dotnet --version
dotnet tool restore
dotnet restore PrintingPlatform.sln
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=PrintingPlatform;Trusted_Connection=True;MultipleActiveResultSets=true" --project src/PrintingPlatform.Web
dotnet ef database update --project src/PrintingPlatform.Web
dotnet run --project src/PrintingPlatform.Web -- --seed
dotnet dev-certs https --trust
dotnet run --project src/PrintingPlatform.Web -- --urls https://localhost:7140
```

Отворете https://localhost:7140. При локален SQL Server с потребител и парола задайте собствена връзка в User Secrets; не я записвайте в Git. В production използвайте ConnectionStrings__DefaultConnection като environment variable. Програмата прекъсва с ясно съобщение, ако връзката липсва. Няма автоматично създаване на база при нормален старт; миграциите и seed са изрични операции.

InitialCreate миграцията и SQL скриптът са включени. Използвайте EF командата за прилагането ѝ; не изпълнявайте отделно SQL скрипта върху вече мигрирана база. Статусът на проверките е в docs/Verification.md.

## Налична начална функционалност

Начална страница; четене на услуги и материали; Identity регистрация/вход; защитени списъци със собствени заявки, оферти и поръчки; административна начална област; грешки 404, 403 и 500; модел на данни и роли; правила за жизнения цикъл с unit тестове. Стандартната регистрация създава обикновен профил; клиентските действия изискват вход, а не привилегирована роля.

## Планирано

Create/Details форми и отделни view models; качване и проверка на 3D модели; операторска обработка; приемане на оферта в транзакция; промяна на статус с история; административен CRUD; тестове за достъп, SQL Server интеграция и сигурност; 3D визуализация.

## Структура

Всеки entity е в собствен файл в Models. ViewModels са групирани по екран. Контролерите са с обикновени конструктори и разписани EF Core заявки. Правилата на поръчките са в Services, а интерфейсът им е в Services/Interfaces. Връзките и ограниченията на базата са в Data/Configurations, началните данни са в Data/Seed. Program.cs показва последователността на стартиране, а Extensions съдържа регистрациите на зависимости.

Подробна карта на папките, обяснение на потока и ред за изучаване: **docs/Project_Structure_BG.md**.

## Тестове

```powershell
dotnet build PrintingPlatform.sln --configuration Release
dotnet test PrintingPlatform.sln --configuration Release --collect:"XPlat Code Coverage"
```

Тестовете в пакета проверяват ограничена бизнес логика. Не доказват 65% покритие на бъдещото приложение. CI трябва да бъде изпълнен в реалното GitHub хранилище; публикуването на artifact не е deployment.

## Потребители и роли

Seed създава ролите Customer, Operator, Administrator и примерните услуги/материали. Не създава профили и не съдържа пароли. Регистрирайте локален тестов профил през Identity. За етап 1 клиентските списъци са достъпни за всеки влязъл профил, а администрацията само за Administrator. Начално присвояване на административна роля и операторска реализация предстоят. Не променяйте публичната регистрация така, че клиентът да избира привилегирована роля.

## Документация и статус

Концепция: docs/Stage1_Analysis_BG.md. Увод: docs/Introduction_BG.md. Технически модел: docs/Architecture.md. Проверки: docs/Verification.md. Предаване: docs/Submission_Checklist.md.

Хранилище за проекта: https://github.com/martin22221/diplomen-proekt- . Качването на текущия код и предоставянето на достъп до документацията предстоят. След качване може да се използва постоянен линк към документацията в GitHub, ако консултантът приема този формат; за коментиране на училищния шаблон е подходящо отделно споделено копие.

## Отваряне във Visual Studio

Автор: Мартин Мартинов Петков, XII Г клас.

1. Разархивирайте целия архив в постоянна папка.
2. Отворете PrintingPlatform.sln през File → Open → Project/Solution.
3. Изчакайте възстановяването на NuGet пакетите.
4. Изберете PrintingPlatform.Web като Startup Project.
5. Следвайте настройките за SQL Server и User Secrets по-горе.

Проектът използва .NET 10. За работа в IDE е необходим Visual Studio 2026 18.0 или по-нов с ASP.NET and web development и .NET 10 SDK. Visual Studio 2022 не е подходящ за тази целева версия. Името PrintingPlatform е техническо име на solution и namespaces; официалната тема е изписана в началото. Форматите за 3D файловете ще се уточнят преди реализиране на качването.
