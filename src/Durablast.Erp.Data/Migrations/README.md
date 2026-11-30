# Migrations

Empty until the Baseline is created. Don't add anything here until every `// VERIFY` in `Configurations\`
has been reconciled against `scaffold-reference\` (see `docs\Phase0-Checklist.md`).

Rules (CLAUDE.md §4):
- One small, named migration per change (`AddQbListIdToItems`). Additive only until cutover.
- Never edit a migration that has been applied anywhere.
- Deploy with `dotnet ef migrations script --idempotent`, save it to `database\scripts\` with the date,
  run it on the test copy (check Access still opens and saves), then production. Never auto-migrate.
