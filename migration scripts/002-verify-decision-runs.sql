IF DB_ID() <= 4
    THROW 50002, 'Select the application database before verifying the schema.', 1;

SELECT TOP (0) RunId, Query, Mode, CreatedAt, ReportJson FROM dbo.DecisionRuns;
GO
