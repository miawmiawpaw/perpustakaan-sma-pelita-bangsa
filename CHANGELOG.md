# Changelog

All notable project changes are recorded here. This project has no tagged releases yet.

## 2026-11-26 — Smoother everyday use

### Added

- Going back from a book's detail page (the "← Kembali" link, Esc, or Alt+Left) returns to the screen it was opened from, at the same scroll position. Katalog keeps its search, filters and page for the whole session.
- The circulation desk works from the keyboard or a barcode scanner: a search with exactly one match picks it, focus moves to the next step (student → book → Catat button), and Enter records. After recording, focus is back on the first box for the next student.
- The app remembers dark mode, window size and position, and the last login role in `pengaturan.json` next to the exe.

### Fixed

- Clicking a book card's cover, title or text now opens the book. Before, only the card's thin edge and the button responded, even though the whole card showed a hand cursor.
- Buttons now expose a "Tekan" (press) default action to assistive technology, so screen readers can activate them as well as announce them.

## 2026-11-26 — Audit priority 4

### Added

- Bundled the Figma fonts: Space Grotesk Bold and Inter Regular/Bold in `assets/fonts`, with their OFL license files.
- The login screen warns while the demo `admin` account still has its default password.

### Changed

- Buttons are announced as buttons to screen readers, and text boxes have accessible names (the field label, or the placeholder).
- The keyboard focus ring on buttons is a 2 px dashed line instead of a 1 px dotted one.
- Disabled buttons keep their text readable (at least 4.5:1 contrast in light and dark mode).
- Small yellow text on the blue hero cards is white now (yellow on blue was 4.0:1).
- A student viewing a book they borrowed sees "Lagi kamu pinjam · cek Pinjamanku", which opens Pinjamanku, instead of "Lagi dipinjam siswa lain".
- Login shows the same message for an unknown user and a wrong password or role. Database error details go to `error.log` instead of the screen.
- Info banners without an icon use their full width for text, and the footer help line no longer has an arrow that looked like a link.

## 2026-11-26 — Audit priority 3

### Changed

- Fines are stored as a number (`Transaksi.Denda`, `transaksi.denda`, 10th column of `transaksi.txt`) and status is just "Dipinjam" or "Dikembalikan". Old rows like "Dikembalikan (Denda: Rp 3.000)" are read into the number automatically.
- Book availability is recomputed from active loans every time data loads, so a stale flag in the file or database cannot disagree with the loans.
- The backup text files always live next to the `.exe` instead of the current folder, so `dotnet run` no longer rewrites the copies in the repository. Writes go to a `.tmp` file first and are then renamed.
- Dates are written and parsed with the invariant culture, so Windows set to a non-Gregorian calendar still stores 2026, not 2569.
- Unexpected errors show a message and are appended to `error.log` instead of closing the app.

### Removed

- Unused cover helpers in `UiHelper`, the unused `Theme.Changed` event, and `BrutalButton.IsHovered`.

### Fixed

- Table cells (Laporan, Pinjamanku, circulation history) disappeared after a screen rebuilt itself, for example after resizing the window or switching a filter or tab: each cell's height was measured before its text was limited to the column and ended up 0.
- Table header labels showed a white box over the lavender header band since the flicker fix.
- The first sidebar item looked highlighted when the window opened, because it had focus. The focus highlight now only shows during keyboard navigation.

## 2026-11-26 — Audit priority 2

### Added

- The circulation desk now saves the book's condition on return (good, light damage, heavy damage) in `transaksi.kondisi_kembali` and the 9th column of `transaksi.txt`. It shows in Laporan and the Pinjamanku history.
- Students can log in with their NIS as well as their username.
- Opt-in SQL Server integration tests (`PERPUSTAKAAN_TEST_SQLSERVER`) for login, borrow/return persistence, and book deletion. They refuse to run against `pbo_perpustakaan`.
- The app creates the `buku` and `transaksi` tables when they are missing, so an empty database works.

### Fixed

- Text links ("Keluar akun", "Ganti siswa", "← Kembali ke katalog", "Lihat semua", "Reset", toast close) and the Katalog filter options can be reached with Tab and activated with Enter.
- Tab order goes sidebar first, then content. Before, activating the window focused the first input in the content and scrolled the page down.
- Book validation (required fields, no `|` in any field including category) now runs in the service, not only in the dialog.
- Screenshot 45 shows the finished circulation desk, and the UAS draft lists the current screenshots and test results.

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
