# Архитектура и данни

MVC controllers → бизнес services → EF Core DbContext → MS SQL Server. Razor views показват входните и изходните view models. Identity управлява профили, роли и бисквитки. Един уеб проект и отделен тестов проект са достатъчни за началния обхват.

```mermaid
erDiagram
    ApplicationUser ||--o{ PrintRequest : submits
    PrintService ||--o{ PrintRequest : selected
    Material ||--o{ PrintRequest : selected
    PrintRequest ||--o{ ModelFile : contains
    PrintRequest ||--o| Quote : receives
    Quote ||--o| Order : creates
    Order ||--o{ OrderStatusHistory : records
    ApplicationUser ||--o{ OrderStatusHistory : changes
```

## Начални таблици

| Entity | Основни данни | Връзка |
|---|---|---|
| ApplicationUser | Identity Id, email, password hash | Собственик на заявки |
| PrintService | Id, Name, Description, IsActive | Каталог услуги |
| Material | Id, Name, Description, IsActive | Каталог материали |
| PrintRequest | Id, CustomerId, PrintServiceId, MaterialId, Title, Color, Quantity, Notes, Status, CreatedAt, RowVersion | Клиентска заявка |
| ModelFile | Id, PrintRequestId, OriginalName, StorageKey, SizeBytes | Метаданни, без публичен файл |
| Quote | Id, PrintRequestId, TotalPrice, Currency, ProductionDays, ValidUntil, Notes, RowVersion | Най-много една за заявка |
| Order | Id, QuoteId, AgreedTotal, Currency, Status, CreatedAt, RowVersion | Най-много една за оферта |
| OrderStatusHistory | Id, OrderId, Status, ChangedAt, ChangedById | Одит на промени |

## Решения

- Един материал и една услуга за заявка. Quantity означава брой еднакви комплекти от всички прикачени файлове.
- Сумите са decimal(10,2), а валутата е EUR. Приемането копира сумата в поръчката.
- Не се изтриват използвани услуги и материали; деактивират се.
- Ограничения в SQL: количество 1–1000, размер 1–20971520 байта, положителна цена, уникални връзки за офертата и поръчката.
- Контролът на роли не заменя проверката за собственост на конкретния запис.
- Операцията AcceptQuote предстои. Тя трябва да изпълнява всички промени в транзакция и да обработва уникални и concurrency конфликти.
- Списъчните клиентски контролери вече филтрират по Identity user id. Подаването на заявки и файлове все още не е реализирано.

## Подготвени и планирани компоненти

В кода има domain entities, DbContext, MVC страници за списъци, Identity UI, защитен административен начален екран и IOrderWorkflow. Има пет отделни ViewModels за текущите списъчни екрани. ViewModels за бъдещи форми, Create/Details/Edit действията, операторската област и файловото хранилище предстоят. Не трябва да се отчита пълно функционално покритие само по съществуването на тези папки.

## Подредба на изходния код

Всеки модел е в собствен файл. EF Core конфигурациите са в Data/Configurations, seed е в Data/Seed, интерфейсът на услугата е в Services/Interfaces. Обяснение на всички папки и примерен поток има в Project_Structure_BG.md.
