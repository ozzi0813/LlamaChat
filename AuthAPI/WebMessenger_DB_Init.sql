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
GO

CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [FirstName] nvarchar(max) NULL,
    [LastName] nvarchar(max) NULL,
    [LlamaId] nvarchar(max) NULL,
    [Bio] nvarchar(max) NULL,
    [AvatarPath] nvarchar(max) NULL,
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
GO

CREATE TABLE [Chats] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Chats] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Contacts] (
    [Id] int NOT NULL IDENTITY,
    [OwnerUserId] nvarchar(450) NOT NULL,
    [ContactUserId] nvarchar(450) NOT NULL,
    [DisplayName] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Contacts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Contacts_AspNetUsers_ContactUserId] FOREIGN KEY ([ContactUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Contacts_AspNetUsers_OwnerUserId] FOREIGN KEY ([OwnerUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [ChatMessages] (
    [Id] int NOT NULL IDENTITY,
    [Content] nvarchar(1000) NOT NULL,
    [SentAt] datetime2 NOT NULL,
    [ChatId] int NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedForUsers] nvarchar(max) NULL,
    [TaggedUsers] nvarchar(max) NULL,
    [TaggedLlamaIds] nvarchar(max) NULL,
    CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ChatMessages_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ChatMessages_Chats_ChatId] FOREIGN KEY ([ChatId]) REFERENCES [Chats] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [ChatUsers] (
    [Id] int NOT NULL IDENTITY,
    [ChatId] int NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [JoinedAt] datetime2 NOT NULL,
    [LastReadMessageId] int NULL,
    CONSTRAINT [PK_ChatUsers] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ChatUsers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ChatUsers_Chats_ChatId] FOREIGN KEY ([ChatId]) REFERENCES [Chats] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [MessageReads] (
    [Id] int NOT NULL IDENTITY,
    [MessageId] int NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [ReadAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MessageReads] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MessageReads_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_MessageReads_ChatMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [ChatMessages] ([Id])
);
GO

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

CREATE INDEX [IX_ChatMessages_ChatId] ON [ChatMessages] ([ChatId]);
GO

CREATE INDEX [IX_ChatMessages_UserId] ON [ChatMessages] ([UserId]);
GO

CREATE UNIQUE INDEX [IX_ChatUsers_ChatId_UserId] ON [ChatUsers] ([ChatId], [UserId]);
GO

CREATE INDEX [IX_ChatUsers_UserId] ON [ChatUsers] ([UserId]);
GO

CREATE INDEX [IX_Contacts_ContactUserId] ON [Contacts] ([ContactUserId]);
GO

CREATE UNIQUE INDEX [IX_Contacts_OwnerUserId_ContactUserId] ON [Contacts] ([OwnerUserId], [ContactUserId]);
GO

CREATE UNIQUE INDEX [IX_MessageReads_MessageId_UserId] ON [MessageReads] ([MessageId], [UserId]);
GO

CREATE INDEX [IX_MessageReads_UserId] ON [MessageReads] ([UserId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251028211822_Initial', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE [Chats] ADD [WallpaperPath] nvarchar(500) NULL;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251030103610_AddWallpaperPathToChats', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE [ChatMessages] ADD [ImageUrl] nvarchar(max) NULL;
GO

CREATE TABLE [FileAttachments] (
    [Id] int NOT NULL IDENTITY,
    [FileName] nvarchar(max) NOT NULL,
    [FilePath] nvarchar(max) NOT NULL,
    [FileSize] bigint NOT NULL,
    [ContentType] nvarchar(max) NOT NULL,
    [UploadedAt] datetime2 NOT NULL,
    [MessageId] int NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_FileAttachments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_FileAttachments_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_FileAttachments_ChatMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [ChatMessages] ([Id]) ON DELETE SET NULL
);
GO

CREATE INDEX [IX_FileAttachments_MessageId] ON [FileAttachments] ([MessageId]);
GO

CREATE INDEX [IX_FileAttachments_UserId] ON [FileAttachments] ([UserId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251109131831_FixCascadePath', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251109131910_AddImageUrlToChatMessages', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE [FileAttachments] DROP CONSTRAINT [FK_FileAttachments_ChatMessages_MessageId];
GO

DROP TABLE [AspNetRoleClaims];
GO

DROP TABLE [AspNetUserRoles];
GO

DROP TABLE [AspNetRoles];
GO

ALTER TABLE [FileAttachments] ADD CONSTRAINT [FK_FileAttachments_ChatMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [ChatMessages] ([Id]) ON DELETE CASCADE;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260505140009_RemoveRoleTables', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

DECLARE @var0 sysname;
SELECT @var0 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChatMessages]') AND [c].[name] = N'DeletedForUsers');
IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [ChatMessages] DROP CONSTRAINT [' + @var0 + '];');
ALTER TABLE [ChatMessages] DROP COLUMN [DeletedForUsers];
GO

DECLARE @var1 sysname;
SELECT @var1 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChatMessages]') AND [c].[name] = N'TaggedLlamaIds');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [ChatMessages] DROP CONSTRAINT [' + @var1 + '];');
ALTER TABLE [ChatMessages] DROP COLUMN [TaggedLlamaIds];
GO

DECLARE @var2 sysname;
SELECT @var2 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ChatMessages]') AND [c].[name] = N'TaggedUsers');
IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [ChatMessages] DROP CONSTRAINT [' + @var2 + '];');
ALTER TABLE [ChatMessages] DROP COLUMN [TaggedUsers];
GO

CREATE TABLE [HiddenMessages] (
    [Id] int NOT NULL IDENTITY,
    [MessageId] int NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [HiddenAt] datetime2 NOT NULL,
    CONSTRAINT [PK_HiddenMessages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_HiddenMessages_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_HiddenMessages_ChatMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [ChatMessages] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [MessageTags] (
    [Id] int NOT NULL IDENTITY,
    [MessageId] int NOT NULL,
    [TaggedUserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_MessageTags] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MessageTags_AspNetUsers_TaggedUserId] FOREIGN KEY ([TaggedUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_MessageTags_ChatMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [ChatMessages] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_HiddenMessages_MessageId] ON [HiddenMessages] ([MessageId]);
GO

CREATE INDEX [IX_HiddenMessages_UserId] ON [HiddenMessages] ([UserId]);
GO

CREATE INDEX [IX_MessageTags_MessageId] ON [MessageTags] ([MessageId]);
GO

CREATE INDEX [IX_MessageTags_TaggedUserId] ON [MessageTags] ([TaggedUserId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260505144840_AddTagsAndHiddenMessages', N'8.0.0');
GO

COMMIT;
GO

