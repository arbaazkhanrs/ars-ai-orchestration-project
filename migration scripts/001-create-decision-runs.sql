-- Select AIDecisionOrchestrator or your dedicated development database first.
IF DB_ID() <= 4
    THROW 50001, 'Select the application database before applying the migration.', 1;

SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.DecisionRuns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DecisionRuns (
        RunId uniqueidentifier NOT NULL CONSTRAINT PK_DecisionRuns PRIMARY KEY,
        Query nvarchar(4000) NOT NULL,
        Mode varchar(10) NOT NULL CONSTRAINT CK_DecisionRuns_Mode CHECK (Mode IN ('Demo', 'Gemini')),
        CreatedAt datetimeoffset(7) NOT NULL,
        ReportJson nvarchar(max) NOT NULL CONSTRAINT CK_DecisionRuns_ReportJson CHECK (ISJSON(ReportJson) = 1)
    );

    CREATE INDEX IX_DecisionRuns_History ON dbo.DecisionRuns (CreatedAt DESC, RunId DESC);
END;

COMMIT TRANSACTION;
GO
