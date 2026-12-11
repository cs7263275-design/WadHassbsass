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
    [DisplayName] nvarchar(120) NOT NULL,
    [JoinedAt] datetime2 NOT NULL,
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

CREATE TABLE [AuditLogs] (
    [Id] bigint NOT NULL IDENTITY,
    [UserId] nvarchar(max) NULL,
    [Action] nvarchar(max) NOT NULL,
    [Entity] nvarchar(max) NOT NULL,
    [EntityId] int NOT NULL,
    [At] datetime2 NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
);

CREATE TABLE [Notifications] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(max) NOT NULL,
    [Text] nvarchar(max) NOT NULL,
    [Read] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id])
);

CREATE TABLE [PropertyStatusHistories] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [From] int NOT NULL,
    [To] int NOT NULL,
    [At] datetime2 NOT NULL,
    CONSTRAINT [PK_PropertyStatusHistories] PRIMARY KEY ([Id])
);

CREATE TABLE [Reviews] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [UserId] nvarchar(max) NOT NULL,
    [Rating] int NOT NULL,
    [Comment] nvarchar(1500) NOT NULL,
    [Approved] bit NOT NULL,
    CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id])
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
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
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
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Properties] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(180) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [Type] nvarchar(60) NOT NULL,
    [ListingKind] int NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [Currency] nvarchar(8) NOT NULL,
    [State] nvarchar(80) NOT NULL,
    [City] nvarchar(80) NOT NULL,
    [Neighborhood] nvarchar(80) NOT NULL,
    [Address] nvarchar(250) NOT NULL,
    [Area] float NOT NULL,
    [Bedrooms] int NOT NULL,
    [Bathrooms] int NOT NULL,
    [Floors] int NOT NULL,
    [Status] int NOT NULL,
    [AgentId] nvarchar(450) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [IsDeleted] bit NOT NULL,
    [IsFeatured] bit NOT NULL,
    [Latitude] float NULL,
    [Longitude] float NULL,
    [VirtualTourUrl] nvarchar(300) NULL,
    CONSTRAINT [PK_Properties] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Properties_AspNetUsers_AgentId] FOREIGN KEY ([AgentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL
);

CREATE TABLE [Deals] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [CustomerId] nvarchar(max) NOT NULL,
    [AgentId] nvarchar(max) NULL,
    [Kind] int NOT NULL,
    [Status] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Commission] decimal(18,2) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CompletedAt] datetime2 NULL,
    CONSTRAINT [PK_Deals] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Deals_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Favorites] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_Favorites] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Favorites_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Inquiries] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [UserId] nvarchar(max) NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Inquiries] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Inquiries_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [PropertyDocuments] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [FilePath] nvarchar(max) NOT NULL,
    [OriginalName] nvarchar(max) NOT NULL,
    [ContentType] nvarchar(max) NOT NULL,
    [UploadedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_PropertyDocuments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PropertyDocuments_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [PropertyImages] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [Path] nvarchar(300) NOT NULL,
    [IsPrimary] bit NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_PropertyImages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PropertyImages_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [PropertyVideos] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [Url] nvarchar(400) NOT NULL,
    CONSTRAINT [PK_PropertyVideos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PropertyVideos_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [ViewingAppointments] (
    [Id] int NOT NULL IDENTITY,
    [PropertyId] int NOT NULL,
    [UserId] nvarchar(max) NOT NULL,
    [AgentId] nvarchar(max) NULL,
    [StartsAt] datetime2 NOT NULL,
    [EndsAt] datetime2 NOT NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ViewingAppointments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ViewingAppointments_Properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [Properties] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;

CREATE INDEX [IX_Deals_PropertyId] ON [Deals] ([PropertyId]);

CREATE INDEX [IX_Favorites_PropertyId] ON [Favorites] ([PropertyId]);

CREATE UNIQUE INDEX [IX_Favorites_UserId_PropertyId] ON [Favorites] ([UserId], [PropertyId]);

CREATE INDEX [IX_Inquiries_PropertyId] ON [Inquiries] ([PropertyId]);

CREATE INDEX [IX_Properties_AgentId] ON [Properties] ([AgentId]);

CREATE INDEX [IX_Properties_State_City_ListingKind_Status] ON [Properties] ([State], [City], [ListingKind], [Status]);

CREATE INDEX [IX_PropertyDocuments_PropertyId] ON [PropertyDocuments] ([PropertyId]);

CREATE INDEX [IX_PropertyImages_PropertyId] ON [PropertyImages] ([PropertyId]);

CREATE INDEX [IX_PropertyVideos_PropertyId] ON [PropertyVideos] ([PropertyId]);

CREATE INDEX [IX_ViewingAppointments_PropertyId] ON [ViewingAppointments] ([PropertyId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261109053711_InitialCreate', N'10.0.0');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Properties] ADD [CompanyId] int NULL;

ALTER TABLE [AspNetUsers] ADD [CompanyId] int NULL;

CREATE TABLE [Companies] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(160) NOT NULL,
    [Slug] nvarchar(80) NOT NULL,
    [Email] nvarchar(256) NULL,
    [PhoneNumber] nvarchar(30) NULL,
    [Address] nvarchar(300) NULL,
    [LogoUrl] nvarchar(500) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Companies] PRIMARY KEY ([Id])
);

CREATE INDEX [IX_Properties_CompanyId] ON [Properties] ([CompanyId]);

CREATE INDEX [IX_AspNetUsers_CompanyId] ON [AspNetUsers] ([CompanyId]);

CREATE UNIQUE INDEX [IX_Companies_Slug] ON [Companies] ([Slug]);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Name', N'Slug', N'Email', N'PhoneNumber', N'Address', N'IsActive', N'CreatedAt') AND [object_id] = OBJECT_ID(N'[Companies]'))
    SET IDENTITY_INSERT [Companies] ON;
INSERT INTO [Companies] ([Name], [Slug], [Email], [PhoneNumber], [Address], [IsActive], [CreatedAt])
VALUES (N'ود حسبو للعقارات', N'wad-hasabo', NULL, NULL, NULL, CAST(1 AS bit), '2026-11-26T12:03:13.0380363Z');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Name', N'Slug', N'Email', N'PhoneNumber', N'Address', N'IsActive', N'CreatedAt') AND [object_id] = OBJECT_ID(N'[Companies]'))
    SET IDENTITY_INSERT [Companies] OFF;


    UPDATE Properties
    SET CompanyId = 1
    WHERE CompanyId IS NULL;

    UPDATE AspNetUsers
    SET CompanyId = 1
    WHERE CompanyId IS NULL;


ALTER TABLE [AspNetUsers] ADD CONSTRAINT [FK_AspNetUsers_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]) ON DELETE NO ACTION;

ALTER TABLE [Properties] ADD CONSTRAINT [FK_Properties_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261126012700_AddCompaniesAndTenantOwnership', N'10.0.0');

COMMIT;
GO

