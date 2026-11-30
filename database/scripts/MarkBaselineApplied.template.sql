/*
  MarkBaselineApplied.template.sql: run ONCE per existing database (test copy first, then production),
  only after SchemaSnapshot.sql matches between the live DB and a DB built from the migrations.

  It tells EF Core the existing database already has the Baseline schema. Nothing else changes.
  Access impact: adds one new table (__EFMigrationsHistory). Access doesn't link it, so Access is unaffected.

  Before running:
    1. Copy this file to database\scripts\yyyy-MM-dd_MarkBaselineApplied.sql.
    2. Replace <<MIGRATION_ID>> with the Baseline file name without .cs, e.g. 20261126153012_Baseline
       (src\Durablast.Erp.Data\Migrations\).
    3. Replace <<EF_VERSION>> with the EF Core package version from Directory.Packages.props, e.g. 10.0.0.
  Idempotent: safe to run twice.
*/
SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.__EFMigrationsHistory
    (
        MigrationId    nvarchar(150) NOT NULL CONSTRAINT PK___EFMigrationsHistory PRIMARY KEY,
        ProductVersion nvarchar(32)  NOT NULL
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'<<MIGRATION_ID>>')
BEGIN
    INSERT dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES (N'<<MIGRATION_ID>>', N'<<EF_VERSION>>');
END;

SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
