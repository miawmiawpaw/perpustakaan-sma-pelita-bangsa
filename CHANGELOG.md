# Changelog

All notable project changes are recorded here. This project has no tagged releases yet.

## 2026-11-26 — Data safety fixes from the audit

### Fixed

- Deleting a book that has borrowing history is now refused. Before, SQL Server's `ON DELETE CASCADE` removed the history, the next save failed silently, and later changes were lost on restart.
- A database error during borrow, return, add, edit, or delete now cancels the action, restores the in-memory data, and shows an error. Before, the app silently switched to file-only saving.
- Each action saves only the changed rows, in one SQL transaction, instead of rewriting every book and transaction over separate connections.

## 2026-11-25 — Figma redesign (Pelita Pustaka)

### Changed

- Rebuilt the whole UI to follow the Figma file "desain baru": floating sidebar, neo-brutalist cards with 2 px borders and hard shadows, light and dark mode, DPI-aware sizing.
- Navigation per role from `Pengguna.AmbilMenu()`: students get Beranda, Katalog, Pinjamanku, Profil; staff get Meja sirkulasi, Katalog, Data siswa, Laporan.
- `MainForm` is now a shell; each screen is a `UserControl` in `Forms/Views/`.
- Borrowing is recorded per student NIS (`transaksi.nis_peminjam`); due date and lateness come from `Services/Peminjaman.cs`.
- "Pinjam buku ini" for students only shows a "go to the desk" message; staff record loans.

### Added

- Student profile columns `pengguna.nama_lengkap`, `nis`, `kelas`, with automatic migration of existing databases.
- `--reset-demo` writes date-relative demo data (Figma students) to SQL Server and the fallback files.
- xUnit test project `Tests/PerpustakaanPelitaBangsa.Tests` (model, service, demo data, theme, UI screens).
- Report chart now uses real loan counts instead of fixed numbers.

### Removed

- Old blue theme controls (`Controls/ThemeControls.cs`) and the pages Dasbor, Pencarian, Data Buku, Peminjaman, Anggota.

## 2026-11-22 — SQL Server Express migration

### Changed

- Replaced `MySqlConnector` with `Microsoft.Data.SqlClient`.
- Migrated `DatabaseHelper` to SQL Server syntax and `localhost\SQLEXPRESS` Windows Authentication.
- Migrated schema and seed data to SQL Server.
- Added `database/seed.sql` with 9 catalog books, 5 example transactions, and cover paths.
- Configured `book-covers/**/*.jpg` to copy into build and publish output.
- Assigned available covers to `BK-001`–`BK-006` and `BK-009`; `BK-007` and `BK-008` remain without covers because no matching files exist.
- Updated application and project documentation from MySQL/MariaDB to SQL Server Express.

### Verification

- `dotnet build --no-restore`: 0 warnings, 0 errors.
- SQL Server schema executed successfully in SSMS.
- Local SQL Server instance `MSSQL$SQLEXPRESS` observed running.
- Self-check passed with 9 books and 5 transactions loaded from SQL Server.

### Setup

```text
Server=localhost\SQLEXPRESS;Database=pbo_perpustakaan;Trusted_Connection=True;TrustServerCertificate=True;Connection Timeout=3;
```

Demo accounts remain `admin` / `admin` and `siswa` / `siswa`; passwords are seeded as PBKDF2-SHA256 hashes by the application.
