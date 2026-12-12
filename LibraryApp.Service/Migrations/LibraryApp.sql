-- Run this entire script against Adrian\SQLEXPRESS. It is not applied at startup.
USE [master];
GO

IF DB_ID(N'LibraryApp') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE [LibraryApp]');
END;
GO

USE [LibraryApp];
GO

SET XACT_ABORT ON;
GO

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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212083025_InitialCreate'
)
BEGIN
    CREATE TABLE [Book] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Author] nvarchar(200) NOT NULL,
        [PageCount] int NOT NULL,
        CONSTRAINT [PK_Book] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Book_PageCount] CHECK ([PageCount] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212083025_InitialCreate'
)
BEGIN
    CREATE TABLE [Borrower] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Borrower] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212083025_InitialCreate'
)
BEGIN
    CREATE TABLE [Loan] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [BorrowerId] int NOT NULL,
        [BorrowedAt] datetime2 NOT NULL,
        [ReturnedAt] datetime2 NULL,
        CONSTRAINT [PK_Loan] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Loan_ReturnedAt] CHECK ([ReturnedAt] IS NULL OR [ReturnedAt] > [BorrowedAt]),
        CONSTRAINT [FK_Loan_Book_BookId] FOREIGN KEY ([BookId]) REFERENCES [Book] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Loan_Borrower_BorrowerId] FOREIGN KEY ([BorrowerId]) REFERENCES [Borrower] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212083025_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Loan_ActiveBook] ON [Loan] ([BookId]) WHERE [ReturnedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212083025_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Loan_BorrowedAt] ON [Loan] ([BorrowedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212083025_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Loan_BorrowerId_BorrowedAt] ON [Loan] ([BorrowerId], [BorrowedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212083025_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212083025_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

