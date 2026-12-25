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
CREATE TABLE [Exams] (
    [Id] int NOT NULL IDENTITY,
    [ExamCode] nvarchar(30) NOT NULL,
    [ExamName] nvarchar(200) NOT NULL,
    [ExamDate] datetime2 NOT NULL,
    [Description] nvarchar(max) NULL,
    [IsPublished] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_Exams] PRIMARY KEY ([Id])
);

CREATE TABLE [LearningOutcomes] (
    [Id] int NOT NULL IDENTITY,
    [OutcomeCode] nvarchar(20) NOT NULL,
    [OutcomeName] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NULL,
    [PassingScore] decimal(4,2) NOT NULL DEFAULT 5.0,
    CONSTRAINT [PK_LearningOutcomes] PRIMARY KEY ([Id])
);

CREATE TABLE [Students] (
    [Id] int NOT NULL IDENTITY,
    [StudentCode] nvarchar(20) NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [DateOfBirth] datetime2 NOT NULL,
    [Email] nvarchar(100) NULL,
    [ClassName] nvarchar(50) NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_Students] PRIMARY KEY ([Id])
);

CREATE TABLE [ExamOutcomes] (
    [Id] int NOT NULL IDENTITY,
    [ExamId] int NOT NULL,
    [LearningOutcomeId] int NOT NULL,
    [PassingScore] decimal(4,2) NULL,
    CONSTRAINT [PK_ExamOutcomes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ExamOutcomes_Exams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [Exams] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ExamOutcomes_LearningOutcomes_LearningOutcomeId] FOREIGN KEY ([LearningOutcomeId]) REFERENCES [LearningOutcomes] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [OutcomeResults] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [ExamOutcomeId] int NOT NULL,
    [AttemptNumber] int NOT NULL DEFAULT 1,
    [Score] decimal(4,2) NOT NULL,
    [IsPassed] bit NOT NULL,
    CONSTRAINT [PK_OutcomeResults] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OutcomeResults_ExamOutcomes_ExamOutcomeId] FOREIGN KEY ([ExamOutcomeId]) REFERENCES [ExamOutcomes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OutcomeResults_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
);

CREATE UNIQUE INDEX [IX_ExamOutcomes_ExamId_LearningOutcomeId] ON [ExamOutcomes] ([ExamId], [LearningOutcomeId]);

CREATE INDEX [IX_ExamOutcomes_LearningOutcomeId] ON [ExamOutcomes] ([LearningOutcomeId]);

CREATE UNIQUE INDEX [IX_Exams_ExamCode] ON [Exams] ([ExamCode]);

CREATE UNIQUE INDEX [IX_LearningOutcomes_OutcomeCode] ON [LearningOutcomes] ([OutcomeCode]);

CREATE INDEX [IX_OutcomeResults_ExamOutcomeId] ON [OutcomeResults] ([ExamOutcomeId]);

CREATE UNIQUE INDEX [IX_OutcomeResults_StudentId_ExamOutcomeId_AttemptNumber] ON [OutcomeResults] ([StudentId], [ExamOutcomeId], [AttemptNumber]);

CREATE UNIQUE INDEX [IX_Students_StudentCode] ON [Students] ([StudentCode]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261225071157_InitialCreate', N'10.0.15');

COMMIT;
GO

