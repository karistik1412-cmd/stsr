/* =========================================================================================
   Опциональный скрипт: Создание полностью отдельной БД [CustomerOrderDb_Lab9]
   Используйте этот скрипт в SSMS, если захотите развернуть проект на отдельной чистой БД,
   не затрагивая [ProductDb]. После выполнения поменяйте Database=ProductDb на
   Database=CustomerOrderDb_Lab9 в appsettings.json и Data/SqlConnectionConfig.cs.
   ========================================================================================= */

IF DB_ID(N'CustomerOrderDb_Lab9') IS NULL
BEGIN
    CREATE DATABASE [CustomerOrderDb_Lab9];
    PRINT N'Создана отдельная база данных [CustomerOrderDb_Lab9].';
END
GO

USE [CustomerOrderDb_Lab9];
GO

IF OBJECT_ID(N'[dbo].[Customers]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Customers] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [Name] NVARCHAR(100) NOT NULL,
        [Email] NVARCHAR(150) NOT NULL,
        CONSTRAINT [PK_Customers] PRIMARY KEY ([Id])
    );

    EXEC(N'INSERT INTO [dbo].[Customers] ([Name], [Email]) VALUES
        (N''Иван Иванов'', N''ivan@example.com''),
        (N''Мария Петрова'', N''maria@example.com'')');
END
GO

IF OBJECT_ID(N'[dbo].[Orders]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Orders] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [CustomerId] INT NOT NULL,
        [Product] NVARCHAR(200) NOT NULL,
        [Amount] DECIMAL(18,2) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Orders_Customers_CustomerId] FOREIGN KEY ([CustomerId])
            REFERENCES [dbo].[Customers] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_Orders_CustomerId] ON [dbo].[Orders] ([CustomerId]);

    EXEC(N'INSERT INTO [dbo].[Orders] ([CustomerId], [Product], [Amount], [CreatedAt]) VALUES
        (1, N''Ноутбук'', 50000.00, ''2025-10-10''),
        (2, N''Смартфон'', 30000.00, ''2025-12-10'')');
END
GO

IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Products] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [Name] NVARCHAR(150) NOT NULL,
        [Price] DECIMAL(18,2) NOT NULL,
        [Category] NVARCHAR(100) NOT NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([Id])
    );

    EXEC(N'INSERT INTO [dbo].[Products] ([Name], [Price], [Category]) VALUES
        (N''Laptop'', 1500.00, N''Electronics''),
        (N''Mouse'', 25.00, N''Accessories''),
        (N''Keyboard'', 45.00, N''Accessories''),
        (N''Monitor'', 300.00, N''Electronics'')');
END
GO

IF OBJECT_ID(N'[dbo].[AspNetRoles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetRoles] (
        [Id] NVARCHAR(450) NOT NULL,
        [Name] NVARCHAR(256) NULL,
        [NormalizedName] NVARCHAR(256) NULL,
        [ConcurrencyStamp] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [RoleNameIndex] ON [dbo].[AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUsers] (
        [Id] NVARCHAR(450) NOT NULL,
        [UserName] NVARCHAR(256) NULL,
        [NormalizedUserName] NVARCHAR(256) NULL,
        [Email] NVARCHAR(256) NULL,
        [NormalizedEmail] NVARCHAR(256) NULL,
        [EmailConfirmed] BIT NOT NULL,
        [PasswordHash] NVARCHAR(MAX) NULL,
        [SecurityStamp] NVARCHAR(MAX) NULL,
        [ConcurrencyStamp] NVARCHAR(MAX) NULL,
        [PhoneNumber] NVARCHAR(MAX) NULL,
        [PhoneNumberConfirmed] BIT NOT NULL,
        [TwoFactorEnabled] BIT NOT NULL,
        [LockoutEnd] DATETIMEOFFSET(7) NULL,
        [LockoutEnabled] BIT NOT NULL,
        [AccessFailedCount] INT NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
    CREATE INDEX [EmailIndex] ON [dbo].[AspNetUsers] ([NormalizedEmail]);
    CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[AspNetRoleClaims]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetRoleClaims] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [RoleId] NVARCHAR(450) NOT NULL,
        [ClaimType] NVARCHAR(MAX) NULL,
        [ClaimValue] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId])
            REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [dbo].[AspNetRoleClaims] ([RoleId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserClaims]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserClaims] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [UserId] NVARCHAR(450) NOT NULL,
        [ClaimType] NVARCHAR(MAX) NULL,
        [ClaimValue] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims] ([UserId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserLogins]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserLogins] (
        [LoginProvider] NVARCHAR(450) NOT NULL,
        [ProviderKey] NVARCHAR(450) NOT NULL,
        [ProviderDisplayName] NVARCHAR(MAX) NULL,
        [UserId] NVARCHAR(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins] ([UserId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserRoles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserRoles] (
        [UserId] NVARCHAR(450) NOT NULL,
        [RoleId] NVARCHAR(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId])
            REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [dbo].[AspNetUserRoles] ([RoleId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserTokens]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserTokens] (
        [UserId] NVARCHAR(450) NOT NULL,
        [LoginProvider] NVARCHAR(450) NOT NULL,
        [Name] NVARCHAR(450) NOT NULL,
        [Value] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'[dbo].[ChatMessages]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatMessages] (
        [Id] BIGINT IDENTITY(1,1) NOT NULL,
        [ClientMessageId] UNIQUEIDENTIFIER NOT NULL,
        [FromUserId] NVARCHAR(450) NOT NULL,
        [FromUsername] NVARCHAR(256) NOT NULL,
        [ToUserId] NVARCHAR(450) NULL,
        [ToUsername] NVARCHAR(256) NULL,
        [GroupName] NVARCHAR(100) NULL,
        [Text] NVARCHAR(4000) NOT NULL,
        [SentAt] DATETIME2 NOT NULL,
        [IsRead] BIT NOT NULL DEFAULT 0,
        CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id])
    );
    CREATE INDEX [IX_ChatMessages_GroupName_SentAt] ON [dbo].[ChatMessages] ([GroupName], [SentAt]);
    CREATE INDEX [IX_ChatMessages_ToUserId_SentAt] ON [dbo].[ChatMessages] ([ToUserId], [SentAt]);
    CREATE INDEX [IX_ChatMessages_FromUserId_SentAt] ON [dbo].[ChatMessages] ([FromUserId], [SentAt]);
END
GO

IF OBJECT_ID(N'[dbo].[SecurityAuditLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SecurityAuditLogs] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [EventType] NVARCHAR(100) NOT NULL,
        [Endpoint] NVARCHAR(255) NOT NULL,
        [Details] NVARCHAR(1000) NOT NULL,
        [ClientIp] NVARCHAR(64) NULL,
        [UserEmail] NVARCHAR(256) NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT [PK_SecurityAuditLogs] PRIMARY KEY ([Id])
    );
    CREATE INDEX [IX_SecurityAuditLogs_CreatedAt] ON [dbo].[SecurityAuditLogs] ([CreatedAt]);
END
GO
