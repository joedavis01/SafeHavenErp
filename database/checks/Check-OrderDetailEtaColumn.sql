/*
  Plan §2 bug #1: the export shows tblOrderDetail.EstimatedAvalibilityDate (misspelled), but the Access form
  reads and writes EstimatedAvailabilityDate. List every Estimated* column that actually exists, and how many
  rows have a value in each. Read-only.

  Expected outcomes:
    - Only EstimatedAvalibilityDate exists  → the Access form's ETA is broken today; mapping stays as written.
    - Only EstimatedAvailabilityDate exists → the export was wrong; change HasColumnName in OrderDetailConfiguration.
    - Both exist                            → decide which holds the real data before Phase 4 (note it in plan §9).
*/
SET NOCOUNT ON;

SELECT c.name AS ColumnName, ty.name AS DataType, c.is_nullable AS IsNullable
FROM sys.columns c
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
WHERE c.object_id = OBJECT_ID(N'dbo.tblOrderDetail')
  AND c.name LIKE N'Estimated%';

IF COL_LENGTH(N'dbo.tblOrderDetail', N'EstimatedAvalibilityDate') IS NOT NULL
    EXEC (N'SELECT ''EstimatedAvalibilityDate'' AS ColumnName, COUNT(EstimatedAvalibilityDate) AS RowsWithValue FROM dbo.tblOrderDetail;');

IF COL_LENGTH(N'dbo.tblOrderDetail', N'EstimatedAvailabilityDate') IS NOT NULL
    EXEC (N'SELECT ''EstimatedAvailabilityDate'' AS ColumnName, COUNT(EstimatedAvailabilityDate) AS RowsWithValue FROM dbo.tblOrderDetail;');
