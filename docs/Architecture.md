# Архитектура и данни

Web обработва HTTP заявките и рендерира Razor изгледите. Services проверява бизнес правилата и организира операциите. Data съдържа моделите, заявките към EF Core, Identity записите и миграциите за SQL Server. Tests проверява правилата, модела и работата на MVC през HTTP.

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

- За заявка се избират един активен материал и една активна услуга. Quantity означава брой копия на качения STL модел.
- Сумите са decimal(10,2), а валутата е EUR. Приемането копира сумата в поръчката.
- Администрацията деактивира услуги и материали. Историческите заявки запазват връзките си към тях.
- Ограничения в SQL: количество 1–1000, размер 1–20971520 байта, положителна цена, уникални връзки за офертата и поръчката.
- Клиентските заявки към базата проверяват собствеността по идентификатора от Identity. Административните и операторските действия изискват съответната роля. MVC POST действията проверяват antiforgery токен.
- При приемане Services валидира офертата чрез `IOrderWorkflow`. Създаването на поръчката, първият запис в историята и преобразуването на заявката се записват с една транзакция на EF Core. Уникалният индекс по `QuoteId` и `RowVersion` на заявката ограничават конкурентните промени. При повторение собственикът получава същата поръчка.
- Операторът преминава през допустимите статуси. Промяната на текущия статус и добавянето на история с време и идентификатор на оператора се записват заедно.

## Файлове

Хранилището приема един ASCII или binary STL файл до 20 MiB. Проверяват се разширението, структурата и крайността на числовите координати. Данните се записват под генерирано име извън `wwwroot`. В SQL се пазят оригиналното име, размерът и ключът. Собственикът и операторът получават файла чрез защитено изтегляне.

## Подредба на изходния код

Всеки модел е в собствен файл. EF Core конфигурациите са в Data/Configurations, seed е в Data/Seed, интерфейсът на услугата е в Services/Interfaces. Обяснение на всички папки и примерен поток има в Project_Structure_BG.md.
