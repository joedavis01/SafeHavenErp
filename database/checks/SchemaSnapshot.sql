/*
  SchemaSnapshot.sql: the real drift check for the Baseline.

  Run it twice and compare the result sets (they must match exactly):
    1. On the live database (or a fresh restore of it).
    2. On a database built only from the EF migrations (LocalDB DurablastErp_Dev after `dotnet ef database update`).

  Why: `dotnet ef migrations add DriftCheck` compares the model with the migration snapshot, not with the live
  database, so it can't catch a configuration that differs from the real schema. This comparison can.

  Only the tables the app maps are compared (list below). Access-only, legacy and staging tables
  (tblLoc, tblPriceList_Saginaw, tblQB*Import, USys*) stay out of the Baseline.
  Results are ordered by name (not column position) so column order doesn't create false differences.
  Read-only. Safe to run on production.
*/
SET NOCOUNT ON;

DECLARE @Mapped TABLE (TableName sysname PRIMARY KEY);
INSERT @Mapped VALUES
    (N'tblAppSettings'), (N'tblBOM'), (N'tblErrorLog'), (N'tblInventoryCount'), (N'tblItemLocation'),
    (N'tblItems'), (N'tblItemSerialnumbers'), (N'tblLabelCategory'), (N'tblLabels'), (N'tblLocation'),
    (N'tblOrder'), (N'tblOrderDetail'), (N'tblPdfDocuments'), (N'tblProject'), (N'tblVendors');

-- 1. Columns
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name +
        CASE
            WHEN ty.name IN ('nvarchar', 'nchar') THEN '(' + CASE WHEN c.max_length = -1 THEN 'max' ELSE CAST(c.max_length / 2 AS varchar(10)) END + ')'
            WHEN ty.name IN ('varchar', 'char', 'varbinary', 'binary') THEN '(' + CASE WHEN c.max_length = -1 THEN 'max' ELSE CAST(c.max_length AS varchar(10)) END + ')'
            WHEN ty.name IN ('decimal', 'numeric') THEN '(' + CAST(c.precision AS varchar(10)) + ',' + CAST(c.scale AS varchar(10)) + ')'
            WHEN ty.name IN ('datetime2', 'time', 'datetimeoffset') THEN '(' + CAST(c.scale AS varchar(10)) + ')'
            ELSE ''
        END AS DataType,
    CASE WHEN c.is_nullable = 1 THEN 'NULL' ELSE 'NOT NULL' END AS Nullability,
    CASE WHEN c.is_identity = 1 THEN 'IDENTITY' ELSE '' END AS IdentityColumn,
    CASE WHEN pk.column_id IS NOT NULL THEN 'PK' ELSE '' END AS PrimaryKey,
    ISNULL(dc.definition, '') AS DefaultValue
FROM sys.tables t
JOIN @Mapped m ON m.TableName = t.name
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
LEFT JOIN (
    SELECT ic.object_id, ic.column_id
    FROM sys.indexes i
    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    WHERE i.is_primary_key = 1
) pk ON pk.object_id = c.object_id AND pk.column_id = c.column_id
LEFT JOIN sys.default_constraints dc ON dc.object_id = c.default_object_id
ORDER BY t.name, c.name;

-- 2. Indexes (other than the primary key)
SELECT
    t.name AS TableName,
    i.name AS IndexName,
    CASE WHEN i.is_unique = 1 THEN 'UNIQUE' ELSE '' END AS IsUnique,
    STUFF((
        SELECT ', ' + c.name + CASE WHEN ic.is_descending_key = 1 THEN ' DESC' ELSE '' END
        FROM sys.index_columns ic
        JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
        ORDER BY ic.key_ordinal
        FOR XML PATH('')), 1, 2, '') AS KeyColumns,
    ISNULL(i.filter_definition, '') AS FilterDefinition
FROM sys.indexes i
JOIN sys.tables t ON t.object_id = i.object_id
JOIN @Mapped m ON m.TableName = t.name
WHERE i.is_primary_key = 0
  AND i.type > 0                  -- skip heaps
ORDER BY t.name, i.name;

-- 3. Foreign keys (name, columns, delete/update rules)
SELECT
    tp.name AS TableName,
    fk.name AS ForeignKeyName,
    cp.name AS ColumnName,
    tr.name AS ReferencedTable,
    cr.name AS ReferencedColumn,
    fk.delete_referential_action_desc AS OnDelete,
    fk.update_referential_action_desc AS OnUpdate,
    CASE WHEN fk.is_disabled = 1 THEN 'DISABLED' WHEN fk.is_not_trusted = 1 THEN 'NOT TRUSTED' ELSE '' END AS State
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
JOIN sys.tables tp ON tp.object_id = fk.parent_object_id
JOIN sys.columns cp ON cp.object_id = fkc.parent_object_id AND cp.column_id = fkc.parent_column_id
JOIN sys.tables tr ON tr.object_id = fk.referenced_object_id
JOIN sys.columns cr ON cr.object_id = fkc.referenced_object_id AND cr.column_id = fkc.referenced_column_id
JOIN @Mapped m ON m.TableName = tp.name
ORDER BY tp.name, fk.name;

-- 4. Tables with an SSMA_TimeStamp column (only these get MapSsmaTimestamp in their configuration)
SELECT t.name AS TableName
FROM sys.tables t
JOIN @Mapped m ON m.TableName = t.name
JOIN sys.columns c ON c.object_id = t.object_id
WHERE c.name = 'SSMA_TimeStamp'
ORDER BY t.name;
