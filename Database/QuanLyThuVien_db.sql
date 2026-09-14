/* ============================================================
   DATABASE: QuanLyThuVien_DB
   HE THONG QUAN LY THU VIEN
   ============================================================ */

USE master;
GO

IF DB_ID('QuanLyThuVien_DB') IS NOT NULL
BEGIN
    ALTER DATABASE QuanLyThuVien_DB
    SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

    DROP DATABASE QuanLyThuVien_DB;
END
GO

CREATE DATABASE QuanLyThuVien_DB;
GO

USE QuanLyThuVien_DB;
GO


/* ============================================================
   NHOM 1 - TAI KHOAN VA PHAN QUYEN
   ============================================================ */

-- 1. Nguoi dung
CREATE TABLE NguoiDung
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TenDangNhap NVARCHAR(50) NOT NULL,
    MatKhauHash NVARCHAR(255) NOT NULL,
    HoTen NVARCHAR(150) NOT NULL,
    Email NVARCHAR(100) NULL,
    SoDienThoai NVARCHAR(20) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,
    NgayTao DATETIME2 NOT NULL DEFAULT GETDATE(),
    NgayCapNhat DATETIME2 NULL,

    CONSTRAINT UQ_NguoiDung_TenDangNhap
        UNIQUE (TenDangNhap)
);
GO


-- 2. Vai tro
CREATE TABLE VaiTro
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TenVaiTro NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(500) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,

    CONSTRAINT UQ_VaiTro_TenVaiTro
        UNIQUE (TenVaiTro)
);
GO


-- 3. Quyen
CREATE TABLE Quyen
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaQuyen NVARCHAR(100) NOT NULL,
    TenQuyen NVARCHAR(150) NOT NULL,
    MoTa NVARCHAR(500) NULL,
    Module NVARCHAR(100) NULL,

    CONSTRAINT UQ_Quyen_MaQuyen
        UNIQUE (MaQuyen)
);
GO


-- 4. Nguoi dung - Vai tro
CREATE TABLE NguoiDung_VaiTro
(
    NguoiDungId INT NOT NULL,
    VaiTroId INT NOT NULL,

    CONSTRAINT PK_NguoiDung_VaiTro
        PRIMARY KEY (NguoiDungId, VaiTroId),

    CONSTRAINT FK_NguoiDung_VaiTro_NguoiDung
        FOREIGN KEY (NguoiDungId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT FK_NguoiDung_VaiTro_VaiTro
        FOREIGN KEY (VaiTroId)
        REFERENCES VaiTro(Id)
);
GO


-- 5. Vai tro - Quyen
CREATE TABLE VaiTro_Quyen
(
    VaiTroId INT NOT NULL,
    QuyenId INT NOT NULL,

    CONSTRAINT PK_VaiTro_Quyen
        PRIMARY KEY (VaiTroId, QuyenId),

    CONSTRAINT FK_VaiTro_Quyen_VaiTro
        FOREIGN KEY (VaiTroId)
        REFERENCES VaiTro(Id),

    CONSTRAINT FK_VaiTro_Quyen_Quyen
        FOREIGN KEY (QuyenId)
        REFERENCES Quyen(Id)
);
GO


/* ============================================================
   NHOM 2 - QUAN LY SACH
   ============================================================ */

-- 6. The loai
CREATE TABLE TheLoai
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TenTheLoai NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(500) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,

    CONSTRAINT UQ_TheLoai_TenTheLoai
        UNIQUE (TenTheLoai)
);
GO


-- 7. Tac gia
CREATE TABLE TacGia
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TenTacGia NVARCHAR(150) NOT NULL,
    TieuSu NVARCHAR(MAX) NULL,
    TrangThai BIT NOT NULL DEFAULT 1
);
GO


-- 8. Nha xuat ban
CREATE TABLE NhaXuatBan
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TenNhaXuatBan NVARCHAR(200) NOT NULL,
    DiaChi NVARCHAR(300) NULL,
    SoDienThoai NVARCHAR(20) NULL,
    Email NVARCHAR(100) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,

    CONSTRAINT UQ_NhaXuatBan_Ten
        UNIQUE (TenNhaXuatBan)
);
GO


-- 9. Dau sach
CREATE TABLE DauSach
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ISBN NVARCHAR(20) NULL,
    TieuDe NVARCHAR(300) NOT NULL,
    NhaXuatBanId INT NULL,
    NamXuatBan INT NULL,
    LanXuatBan NVARCHAR(50) NULL,
    NgonNgu NVARCHAR(50) NULL,
    SoTrang INT NULL,
    MoTa NVARCHAR(MAX) NULL,
    AnhBia NVARCHAR(500) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,

    CONSTRAINT FK_DauSach_NhaXuatBan
        FOREIGN KEY (NhaXuatBanId)
        REFERENCES NhaXuatBan(Id),

    CONSTRAINT CK_DauSach_NamXuatBan
        CHECK (NamXuatBan IS NULL OR NamXuatBan BETWEEN 1000 AND 2100),

    CONSTRAINT CK_DauSach_SoTrang
        CHECK (SoTrang IS NULL OR SoTrang > 0)
);
GO


-- 10. Dau sach - The loai
CREATE TABLE DauSach_TheLoai
(
    DauSachId INT NOT NULL,
    TheLoaiId INT NOT NULL,

    CONSTRAINT PK_DauSach_TheLoai
        PRIMARY KEY (DauSachId, TheLoaiId),

    CONSTRAINT FK_DauSach_TheLoai_DauSach
        FOREIGN KEY (DauSachId)
        REFERENCES DauSach(Id),

    CONSTRAINT FK_DauSach_TheLoai_TheLoai
        FOREIGN KEY (TheLoaiId)
        REFERENCES TheLoai(Id)
);
GO


-- 11. Dau sach - Tac gia
CREATE TABLE DauSach_TacGia
(
    DauSachId INT NOT NULL,
    TacGiaId INT NOT NULL,

    CONSTRAINT PK_DauSach_TacGia
        PRIMARY KEY (DauSachId, TacGiaId),

    CONSTRAINT FK_DauSach_TacGia_DauSach
        FOREIGN KEY (DauSachId)
        REFERENCES DauSach(Id),

    CONSTRAINT FK_DauSach_TacGia_TacGia
        FOREIGN KEY (TacGiaId)
        REFERENCES TacGia(Id)
);
GO


-- 12. Ban sach
CREATE TABLE BanSach
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DauSachId INT NOT NULL,
    ChiTietPhieuNhapId INT NULL,
    MaBanSach NVARCHAR(50) NOT NULL,
    MaVach NVARCHAR(100) NULL,
    ViTriSachId INT NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    NgayNhap DATE NULL,
    GiaNhap DECIMAL(18,2) NULL,
    TinhTrang NVARCHAR(100) NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_BanSach_MaBanSach
        UNIQUE (MaBanSach),

    CONSTRAINT FK_BanSach_DauSach
        FOREIGN KEY (DauSachId)
        REFERENCES DauSach(Id),

    CONSTRAINT CK_BanSach_TrangThai
        CHECK (TrangThai BETWEEN 1 AND 6),

    CONSTRAINT CK_BanSach_GiaNhap
        CHECK (GiaNhap IS NULL OR GiaNhap >= 0)
);
GO


CREATE UNIQUE INDEX UX_BanSach_MaVach
ON BanSach(MaVach)
WHERE MaVach IS NOT NULL;
GO


-- 13. Vi tri sach
CREATE TABLE ViTriSach
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaViTri NVARCHAR(50) NOT NULL,
    TenViTri NVARCHAR(150) NOT NULL,
    Tang NVARCHAR(50) NULL,
    Ke NVARCHAR(50) NULL,
    ChoMuonVe BIT NOT NULL DEFAULT 1,
    MoTa NVARCHAR(300) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,

    CONSTRAINT UQ_ViTriSach_MaViTri
        UNIQUE (MaViTri)
);
GO


ALTER TABLE BanSach
ADD CONSTRAINT FK_BanSach_ViTriSach
    FOREIGN KEY (ViTriSachId)
    REFERENCES ViTriSach(Id);
GO


/* ============================================================
   NHOM 3 - QUAN LY DOC GIA
   ============================================================ */

-- 14. Doc gia
CREATE TABLE DocGia
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    NguoiDungId INT NULL,
    MaDocGia NVARCHAR(50) NOT NULL,
    HoTen NVARCHAR(150) NOT NULL,
    NgaySinh DATE NULL,
    GioiTinh TINYINT NULL,
    SoDienThoai NVARCHAR(20) NULL,
    Email NVARCHAR(100) NULL,
    DiaChi NVARCHAR(300) NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    NgayTao DATETIME2 NOT NULL DEFAULT GETDATE(),

    CONSTRAINT UQ_DocGia_MaDocGia
        UNIQUE (MaDocGia),

    CONSTRAINT FK_DocGia_NguoiDung
        FOREIGN KEY (NguoiDungId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT CK_DocGia_GioiTinh
        CHECK (GioiTinh IS NULL OR GioiTinh BETWEEN 1 AND 3),

    CONSTRAINT CK_DocGia_TrangThai
        CHECK (TrangThai BETWEEN 1 AND 3)
);
GO


CREATE UNIQUE INDEX UX_DocGia_NguoiDungId
ON DocGia(NguoiDungId)
WHERE NguoiDungId IS NOT NULL;
GO


-- 15. The doc gia
CREATE TABLE TheDocGia
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocGiaId INT NOT NULL,
    SoThe NVARCHAR(50) NOT NULL,
    NgayCap DATE NOT NULL,
    NgayHetHan DATE NOT NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    NguoiCapId INT NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_TheDocGia_SoThe
        UNIQUE (SoThe),

    CONSTRAINT UQ_TheDocGia_DocGia
        UNIQUE (DocGiaId),

    CONSTRAINT FK_TheDocGia_DocGia
        FOREIGN KEY (DocGiaId)
        REFERENCES DocGia(Id),

    CONSTRAINT FK_TheDocGia_NguoiCap
        FOREIGN KEY (NguoiCapId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT CK_TheDocGia_NgayHetHan
        CHECK (NgayHetHan >= NgayCap),

    CONSTRAINT CK_TheDocGia_TrangThai
        CHECK (TrangThai BETWEEN 1 AND 4)
);
GO


-- 16. Lich su the doc gia
CREATE TABLE LichSuTheDocGia
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TheDocGiaId INT NOT NULL,
    HanhDong TINYINT NOT NULL,
    NgayHetHanCu DATE NULL,
    NgayHetHanMoi DATE NULL,
    TrangThaiCu TINYINT NULL,
    TrangThaiMoi TINYINT NULL,
    LyDo NVARCHAR(500) NULL,
    NguoiThucHienId INT NULL,
    ThoiGianThucHien DATETIME2 NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_LichSuTheDocGia_TheDocGia
        FOREIGN KEY (TheDocGiaId)
        REFERENCES TheDocGia(Id),

    CONSTRAINT FK_LichSuTheDocGia_NguoiDung
        FOREIGN KEY (NguoiThucHienId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT CK_LichSuTheDocGia_HanhDong
        CHECK (HanhDong BETWEEN 1 AND 5)
);
GO


/* ============================================================
   NHOM 4 - NHAP SACH
   ============================================================ */

-- 17. Phieu nhap sach
CREATE TABLE PhieuNhapSach
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaPhieuNhap NVARCHAR(50) NOT NULL,
    NgayNhap DATE NOT NULL,
    NhaCungCap NVARCHAR(200) NULL,
    TongTien DECIMAL(18,2) NOT NULL DEFAULT 0,
    NguoiTaoId INT NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_PhieuNhapSach_MaPhieuNhap
        UNIQUE (MaPhieuNhap),

    CONSTRAINT FK_PhieuNhapSach_NguoiDung
        FOREIGN KEY (NguoiTaoId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT CK_PhieuNhapSach_TongTien
        CHECK (TongTien >= 0)
);
GO


-- 18. Chi tiet phieu nhap
CREATE TABLE ChiTietPhieuNhap
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    PhieuNhapSachId INT NOT NULL,
    DauSachId INT NOT NULL,
    SoLuong INT NOT NULL,
    DonGia DECIMAL(18,2) NOT NULL,

    CONSTRAINT FK_ChiTietPhieuNhap_PhieuNhapSach
        FOREIGN KEY (PhieuNhapSachId)
        REFERENCES PhieuNhapSach(Id),

    CONSTRAINT FK_ChiTietPhieuNhap_DauSach
        FOREIGN KEY (DauSachId)
        REFERENCES DauSach(Id),

    CONSTRAINT CK_ChiTietPhieuNhap_SoLuong
        CHECK (SoLuong > 0),

    CONSTRAINT CK_ChiTietPhieuNhap_DonGia
        CHECK (DonGia >= 0)
);
GO


ALTER TABLE BanSach
ADD CONSTRAINT FK_BanSach_ChiTietPhieuNhap
    FOREIGN KEY (ChiTietPhieuNhapId)
    REFERENCES ChiTietPhieuNhap(Id);
GO


/* ============================================================
   NHOM 5 - MUON VA TRA SACH
   ============================================================ */

-- 19. Phieu muon
CREATE TABLE PhieuMuon
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaPhieuMuon NVARCHAR(50) NOT NULL,
    TheDocGiaId INT NOT NULL,
    NgayMuon DATETIME2 NOT NULL DEFAULT GETDATE(),
    TrangThai TINYINT NOT NULL DEFAULT 1,
    NguoiTaoId INT NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_PhieuMuon_MaPhieuMuon
        UNIQUE (MaPhieuMuon),

    CONSTRAINT FK_PhieuMuon_TheDocGia
        FOREIGN KEY (TheDocGiaId)
        REFERENCES TheDocGia(Id),

    CONSTRAINT FK_PhieuMuon_NguoiDung
        FOREIGN KEY (NguoiTaoId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT CK_PhieuMuon_TrangThai
        CHECK (TrangThai BETWEEN 1 AND 4)
);
GO


-- 20. Chi tiet phieu muon
CREATE TABLE ChiTietPhieuMuon
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    PhieuMuonId INT NOT NULL,
    BanSachId INT NOT NULL,
    HanTra DATE NOT NULL,
    SoLanGiaHan INT NOT NULL DEFAULT 0,
    NgayGiaHanCuoi DATETIME2 NULL,

    CONSTRAINT FK_ChiTietPhieuMuon_PhieuMuon
        FOREIGN KEY (PhieuMuonId)
        REFERENCES PhieuMuon(Id),

    CONSTRAINT FK_ChiTietPhieuMuon_BanSach
        FOREIGN KEY (BanSachId)
        REFERENCES BanSach(Id),

    CONSTRAINT UQ_ChiTietPhieuMuon_PhieuMuon_BanSach
        UNIQUE (PhieuMuonId, BanSachId),

    CONSTRAINT CK_ChiTietPhieuMuon_SoLanGiaHan
        CHECK (SoLanGiaHan >= 0)
);
GO


-- 21. Phieu tra
CREATE TABLE PhieuTra
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaPhieuTra NVARCHAR(50) NOT NULL,
    PhieuMuonId INT NOT NULL,
    NgayTra DATETIME2 NOT NULL DEFAULT GETDATE(),
    NguoiNhanId INT NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_PhieuTra_MaPhieuTra
        UNIQUE (MaPhieuTra),

    CONSTRAINT FK_PhieuTra_PhieuMuon
        FOREIGN KEY (PhieuMuonId)
        REFERENCES PhieuMuon(Id),

    CONSTRAINT FK_PhieuTra_NguoiDung
        FOREIGN KEY (NguoiNhanId)
        REFERENCES NguoiDung(Id)
);
GO


-- 22. Chi tiet phieu tra
CREATE TABLE ChiTietPhieuTra
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    PhieuTraId INT NOT NULL,
    ChiTietPhieuMuonId INT NOT NULL,
    TrangThaiTra TINYINT NOT NULL,
    TinhTrang NVARCHAR(100) NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT FK_ChiTietPhieuTra_PhieuTra
        FOREIGN KEY (PhieuTraId)
        REFERENCES PhieuTra(Id),

    CONSTRAINT FK_ChiTietPhieuTra_ChiTietPhieuMuon
        FOREIGN KEY (ChiTietPhieuMuonId)
        REFERENCES ChiTietPhieuMuon(Id),

    CONSTRAINT UQ_ChiTietPhieuTra_ChiTietPhieuMuon
        UNIQUE (ChiTietPhieuMuonId),

    CONSTRAINT CK_ChiTietPhieuTra_TrangThaiTra
        CHECK (TrangThaiTra BETWEEN 1 AND 4)
);
GO


/* ============================================================
   NHOM 6 - KHOAN PHAT VA THANH TOAN
   ============================================================ */

-- 23. Khoan phat
CREATE TABLE KhoanPhat
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaKhoanPhat NVARCHAR(50) NOT NULL,
    DocGiaId INT NOT NULL,
    PhieuMuonId INT NULL,
    ChiTietPhieuTraId INT NULL,
    LoaiPhat TINYINT NOT NULL,
    SoTien DECIMAL(18,2) NOT NULL,
    LyDo NVARCHAR(500) NOT NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    NgayTao DATETIME2 NOT NULL DEFAULT GETDATE(),

    CONSTRAINT UQ_KhoanPhat_MaKhoanPhat
        UNIQUE (MaKhoanPhat),

    CONSTRAINT FK_KhoanPhat_DocGia
        FOREIGN KEY (DocGiaId)
        REFERENCES DocGia(Id),

    CONSTRAINT FK_KhoanPhat_PhieuMuon
        FOREIGN KEY (PhieuMuonId)
        REFERENCES PhieuMuon(Id),

    CONSTRAINT FK_KhoanPhat_ChiTietPhieuTra
        FOREIGN KEY (ChiTietPhieuTraId)
        REFERENCES ChiTietPhieuTra(Id),

    CONSTRAINT CK_KhoanPhat_LoaiPhat
        CHECK (LoaiPhat BETWEEN 1 AND 4),

    CONSTRAINT CK_KhoanPhat_SoTien
        CHECK (SoTien > 0),

    CONSTRAINT CK_KhoanPhat_TrangThai
        CHECK (TrangThai BETWEEN 1 AND 3)
);
GO


-- 24. Thanh toan phat
CREATE TABLE ThanhToanPhat
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    KhoanPhatId INT NOT NULL,
    MaThanhToan NVARCHAR(50) NOT NULL,
    NgayThanhToan DATETIME2 NOT NULL DEFAULT GETDATE(),
    SoTien DECIMAL(18,2) NOT NULL,
    PhuongThucThanhToan TINYINT NOT NULL,
    NguoiThuId INT NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_ThanhToanPhat_KhoanPhat
        UNIQUE (KhoanPhatId),

    CONSTRAINT UQ_ThanhToanPhat_MaThanhToan
        UNIQUE (MaThanhToan),

    CONSTRAINT FK_ThanhToanPhat_KhoanPhat
        FOREIGN KEY (KhoanPhatId)
        REFERENCES KhoanPhat(Id),

    CONSTRAINT FK_ThanhToanPhat_NguoiDung
        FOREIGN KEY (NguoiThuId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT CK_ThanhToanPhat_SoTien
        CHECK (SoTien > 0),

    CONSTRAINT CK_ThanhToanPhat_PhuongThuc
        CHECK (PhuongThucThanhToan BETWEEN 1 AND 3)
);
GO


/* ============================================================
   NHOM 7 - DAT TRUOC VA QUY DINH THU VIEN
   ============================================================ */

-- 25. Dat truoc
CREATE TABLE DatTruoc
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaDatTruoc NVARCHAR(50) NOT NULL,
    DocGiaId INT NOT NULL,
    DauSachId INT NOT NULL,
    NgayDat DATETIME2 NOT NULL DEFAULT GETDATE(),
    NgayHetHan DATETIME2 NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_DatTruoc_MaDatTruoc
        UNIQUE (MaDatTruoc),

    CONSTRAINT FK_DatTruoc_DocGia
        FOREIGN KEY (DocGiaId)
        REFERENCES DocGia(Id),

    CONSTRAINT FK_DatTruoc_DauSach
        FOREIGN KEY (DauSachId)
        REFERENCES DauSach(Id),

    CONSTRAINT CK_DatTruoc_TrangThai
        CHECK (TrangThai BETWEEN 1 AND 4)
);
GO


-- 26. Quy dinh thu vien
CREATE TABLE QuyDinhThuVien
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaQuyDinh NVARCHAR(100) NOT NULL,
    GiaTri NVARCHAR(500) NOT NULL,
    MoTa NVARCHAR(500) NULL,
    KieuDuLieu NVARCHAR(30) NOT NULL,
    NguoiCapNhatId INT NULL,
    NgayCapNhat DATETIME2 NOT NULL DEFAULT GETDATE(),

    CONSTRAINT UQ_QuyDinhThuVien_MaQuyDinh
        UNIQUE (MaQuyDinh),

    CONSTRAINT FK_QuyDinhThuVien_NguoiDung
        FOREIGN KEY (NguoiCapNhatId)
        REFERENCES NguoiDung(Id)
);
GO


/* ============================================================
   CAC INDEX HO TRO TRUY VAN
   ============================================================ */

CREATE INDEX IX_DauSach_TieuDe
ON DauSach(TieuDe);
GO

CREATE INDEX IX_DauSach_NhaXuatBanId
ON DauSach(NhaXuatBanId);
GO

CREATE INDEX IX_DauSach_ISBN
ON DauSach(ISBN);
GO

CREATE INDEX IX_DauSach_TheLoai_TheLoaiId
ON DauSach_TheLoai(TheLoaiId);
GO

CREATE INDEX IX_DauSach_TacGia_TacGiaId
ON DauSach_TacGia(TacGiaId);
GO

CREATE INDEX IX_BanSach_DauSachId
ON BanSach(DauSachId);
GO

CREATE INDEX IX_BanSach_ViTriSachId
ON BanSach(ViTriSachId);
GO

CREATE INDEX IX_BanSach_ChiTietPhieuNhapId
ON BanSach(ChiTietPhieuNhapId);
GO

CREATE INDEX IX_DocGia_HoTen
ON DocGia(HoTen);
GO

CREATE INDEX IX_LichSuTheDocGia_TheDocGiaId
ON LichSuTheDocGia(TheDocGiaId);
GO

CREATE INDEX IX_ChiTietPhieuNhap_PhieuNhapSachId
ON ChiTietPhieuNhap(PhieuNhapSachId);
GO

CREATE INDEX IX_ChiTietPhieuNhap_DauSachId
ON ChiTietPhieuNhap(DauSachId);
GO

CREATE INDEX IX_PhieuMuon_TheDocGiaId
ON PhieuMuon(TheDocGiaId);
GO

CREATE INDEX IX_ChiTietPhieuMuon_BanSachId
ON ChiTietPhieuMuon(BanSachId);
GO

CREATE INDEX IX_ChiTietPhieuMuon_HanTra
ON ChiTietPhieuMuon(HanTra);
GO

CREATE INDEX IX_PhieuTra_PhieuMuonId
ON PhieuTra(PhieuMuonId);
GO

CREATE INDEX IX_ChiTietPhieuTra_PhieuTraId
ON ChiTietPhieuTra(PhieuTraId);
GO

CREATE INDEX IX_KhoanPhat_DocGiaId
ON KhoanPhat(DocGiaId);
GO

CREATE INDEX IX_KhoanPhat_PhieuMuonId
ON KhoanPhat(PhieuMuonId);
GO

CREATE INDEX IX_DatTruoc_DocGiaId
ON DatTruoc(DocGiaId);
GO

CREATE INDEX IX_DatTruoc_DauSachId
ON DatTruoc(DauSachId);
GO

CREATE INDEX IX_DatTruoc_DauSach_TrangThai_NgayDat
ON DatTruoc(DauSachId, TrangThai, NgayDat);
GO


/* ============================================================
   KIEM TRA DATABASE
   ============================================================ */

SELECT COUNT(*) AS TongSoBang
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE';
GO


SELECT
    ROW_NUMBER() OVER (ORDER BY TABLE_NAME) AS STT,
    TABLE_NAME AS TenBang
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;
GO