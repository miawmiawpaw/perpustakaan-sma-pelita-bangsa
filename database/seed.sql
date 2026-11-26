-- SQL Server demo seed: SMA Pelita Bangsa library (sesuai desain Figma "desain baru").
-- Tanggal transaksi relatif terhadap hari seed dijalankan, supaya status "Telat nih" muncul saat demo.
-- Isi sama dengan Services/DemoData.cs. Cara termudah: jalankan aplikasi dengan argumen --reset-demo.
-- Akun login (password ter-hash PBKDF2) dibuat oleh aplikasi saat start (DatabaseHelper.EnsureUsersTable):
--   admin/admin (Bu Rani, petugas), siswa/siswa (Alya Putri 11240), 11261/siswa, 11302/siswa, 11189/siswa.
USE pbo_perpustakaan;
GO

DELETE FROM dbo.transaksi;
DELETE FROM dbo.buku;
GO

INSERT INTO dbo.buku (kode_buku, judul, penulis, lokasi_rak, tersedia, kategori, tahun, foto_path) VALUES
    ('BK-001', 'Laskar Pelangi', 'Andrea Hirata', N'F-01 · A2 · 008', 0, 'Fiksi Indonesia', '2005', 'book-covers/BK-001.jpg'),
    ('BK-002', 'Bumi Manusia', 'Pramoedya Ananta Toer', N'F-03 · B2 · 014', 0, 'Fiksi Indonesia', '1980', 'book-covers/BK-002.jpg'),
    ('BK-003', 'Negeri 5 Menara', 'Ahmad Fuadi', N'F-01 · A3 · 016', 0, 'Fiksi Indonesia', '2009', 'book-covers/BK-003.jpg'),
    ('BK-004', 'Filosofi Teras', 'Henry Manampiring', N'N-01 · A1 · 005', 1, 'Pengembangan diri', '2018', 'book-covers/BK-004.jpg'),
    ('BK-005', 'Hujan', 'Tere Liye', N'F-03 · B1 · 021', 0, 'Fiksi Indonesia', '2016', 'book-covers/BK-005.jpg'),
    ('BK-006', 'Pulang', 'Tere Liye', N'F-03 · B1 · 022', 1, 'Fiksi Indonesia', '2015', 'book-covers/BK-006.jpg'),
    ('BK-007', 'Algoritma dan Pemrograman Java', 'Rinaldi Munir', N'N-02 · C1 · 003', 1, 'Pendidikan', '2020', NULL),
    ('BK-008', 'Fisika Dasar SMA Kelas XII', 'Marthen Kanginan', N'N-02 · C2 · 011', 1, 'Sains', '2019', NULL),
    ('BK-009', 'Sejarah Indonesia Modern', 'M.C. Ricklefs', N'N-03 · A1 · 012', 1, 'Sejarah', '2008', NULL);
GO

DECLARE @hari DATE = CAST(GETDATE() AS DATE);
INSERT INTO dbo.transaksi (id_transaksi, kode_buku, judul_buku, nama_peminjam, tanggal_pinjam, tanggal_kembali, status_peminjaman, nis_peminjam, kondisi_kembali) VALUES
    ('TRX-001', 'BK-003', 'Negeri 5 Menara', 'Alya Putri', CONVERT(varchar(10), DATEADD(day, -30, @hari), 23), CONVERT(varchar(10), DATEADD(day, -23, @hari), 23), 'Dikembalikan', '11240', 'Baik'),
    ('TRX-002', 'BK-004', 'Filosofi Teras', 'Alya Putri', CONVERT(varchar(10), DATEADD(day, -20, @hari), 23), CONVERT(varchar(10), DATEADD(day, -13, @hari), 23), 'Dikembalikan', '11240', 'Baik'),
    ('TRX-003', 'BK-001', 'Laskar Pelangi', 'Alya Putri', CONVERT(varchar(10), DATEADD(day, -10, @hari), 23), '-', 'Dipinjam', '11240', NULL),
    ('TRX-004', 'BK-004', 'Filosofi Teras', 'Bima Pratama', CONVERT(varchar(10), DATEADD(day, -1, @hari), 23), CONVERT(varchar(10), @hari, 23), 'Dikembalikan', '11261', 'Baik'),
    ('TRX-005', 'BK-005', 'Hujan', 'Raka Saputra', CONVERT(varchar(10), DATEADD(day, -2, @hari), 23), '-', 'Dipinjam', '11189', NULL),
    ('TRX-006', 'BK-002', 'Bumi Manusia', 'Alya Putri', CONVERT(varchar(10), @hari, 23), '-', 'Dipinjam', '11240', NULL),
    ('TRX-007', 'BK-003', 'Negeri 5 Menara', 'Nadia Azzahra', CONVERT(varchar(10), @hari, 23), '-', 'Dipinjam', '11302', NULL);
GO

SELECT COUNT(*) AS total_buku FROM dbo.buku;
SELECT COUNT(*) AS total_transaksi FROM dbo.transaksi;
GO
