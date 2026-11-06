IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);

CREATE TABLE [Materials] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(80) NOT NULL,
    [Description] nvarchar(1000) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_Materials] PRIMARY KEY ([Id])
);

CREATE TABLE [PrintServices] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_PrintServices] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(128) NOT NULL,
    [ProviderKey] nvarchar(128) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(128) NOT NULL,
    [Name] nvarchar(128) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [PrintRequests] (
    [Id] int NOT NULL IDENTITY,
    [CustomerId] nvarchar(450) NOT NULL,
    [PrintServiceId] int NOT NULL,
    [MaterialId] int NOT NULL,
    [Title] nvarchar(120) NOT NULL,
    [Notes] nvarchar(2000) NOT NULL,
    [Color] nvarchar(40) NOT NULL,
    [Quantity] int NOT NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_PrintRequests] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Request_Quantity] CHECK ([Quantity] BETWEEN 1 AND 1000),
    CONSTRAINT [FK_PrintRequests_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PrintRequests_Materials_MaterialId] FOREIGN KEY ([MaterialId]) REFERENCES [Materials] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PrintRequests_PrintServices_PrintServiceId] FOREIGN KEY ([PrintServiceId]) REFERENCES [PrintServices] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [ModelFiles] (
    [Id] int NOT NULL IDENTITY,
    [PrintRequestId] int NOT NULL,
    [OriginalName] nvarchar(200) NOT NULL,
    [StorageKey] nvarchar(100) NOT NULL,
    [SizeBytes] bigint NOT NULL,
    CONSTRAINT [PK_ModelFiles] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_File_Size] CHECK ([SizeBytes] BETWEEN 1 AND 20971520),
    CONSTRAINT [FK_ModelFiles_PrintRequests_PrintRequestId] FOREIGN KEY ([PrintRequestId]) REFERENCES [PrintRequests] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Quotes] (
    [Id] int NOT NULL IDENTITY,
    [PrintRequestId] int NOT NULL,
    [TotalPrice] decimal(10,2) NOT NULL,
    [Currency] nvarchar(3) NOT NULL,
    [ProductionDays] int NOT NULL,
    [ValidUntil] datetimeoffset NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [Notes] nvarchar(2000) NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Quotes] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Quote_Days] CHECK ([ProductionDays] BETWEEN 1 AND 365),
    CONSTRAINT [CK_Quote_Price] CHECK ([TotalPrice] > 0),
    CONSTRAINT [FK_Quotes_PrintRequests_PrintRequestId] FOREIGN KEY ([PrintRequestId]) REFERENCES [PrintRequests] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Orders] (
    [Id] int NOT NULL IDENTITY,
    [QuoteId] int NOT NULL,
    [Status] int NOT NULL,
    [AgreedTotal] decimal(10,2) NOT NULL,
    [Currency] nvarchar(3) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Order_Total] CHECK ([AgreedTotal] > 0),
    CONSTRAINT [FK_Orders_Quotes_QuoteId] FOREIGN KEY ([QuoteId]) REFERENCES [Quotes] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [OrderStatusHistories] (
    [Id] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [Status] int NOT NULL,
    [ChangedAt] datetimeoffset NOT NULL,
    [ChangedById] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_OrderStatusHistories] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OrderStatusHistories_AspNetUsers_ChangedById] FOREIGN KEY ([ChangedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OrderStatusHistories_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;

CREATE INDEX [IX_ModelFiles_PrintRequestId] ON [ModelFiles] ([PrintRequestId]);

CREATE UNIQUE INDEX [IX_ModelFiles_StorageKey] ON [ModelFiles] ([StorageKey]);

CREATE UNIQUE INDEX [IX_Orders_QuoteId] ON [Orders] ([QuoteId]);

CREATE INDEX [IX_OrderStatusHistories_ChangedById] ON [OrderStatusHistories] ([ChangedById]);

CREATE INDEX [IX_OrderStatusHistories_OrderId] ON [OrderStatusHistories] ([OrderId]);

CREATE INDEX [IX_PrintRequests_CustomerId_CreatedAt] ON [PrintRequests] ([CustomerId], [CreatedAt]);

CREATE INDEX [IX_PrintRequests_MaterialId] ON [PrintRequests] ([MaterialId]);

CREATE INDEX [IX_PrintRequests_PrintServiceId] ON [PrintRequests] ([PrintServiceId]);

CREATE UNIQUE INDEX [IX_Quotes_PrintRequestId] ON [Quotes] ([PrintRequestId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261020061135_InitialCreate', N'10.0.13');

COMMIT;
GO

