CREATE TABLE NguoiDung
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TenDangNhap NVARCHAR(50) NOT NULL,
    MatKhauHash NVARCHAR(255) NOT NULL,
    HoTen NVARCHAR(150) NOT NULL,
    Email NVARCHAR(100) NULL,
    SoDienThoai NVARCHAR(20) NULL,
    AnhDaiDien VARBINARY(MAX) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,
    NgayTao DATETIME2 NOT NULL DEFAULT GETDATE(),
    NgayCapNhat DATETIME2 NULL,

    CONSTRAINT UQ_NguoiDung_TenDangNhap
        UNIQUE (TenDangNhap)
);
GO


-- Lịch sử thay đổi trạng thái tài khoản.
CREATE TABLE dbo.LichSuTrangThaiTaiKhoan
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    NguoiDungId INT NOT NULL,
    TrangThaiCu BIT NOT NULL,
    TrangThaiMoi BIT NOT NULL,
    LyDo NVARCHAR(500) NULL,
    NguoiThucHienId INT NOT NULL,
    ThoiGianThucHien DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

    CONSTRAINT FK_LichSuTrangThaiTaiKhoan_NguoiDung
        FOREIGN KEY (NguoiDungId) REFERENCES dbo.NguoiDung(Id),
    CONSTRAINT FK_LichSuTrangThaiTaiKhoan_NguoiThucHien
        FOREIGN KEY (NguoiThucHienId) REFERENCES dbo.NguoiDung(Id),
    CONSTRAINT CK_LichSuTrangThaiTaiKhoan_ThayDoi
        CHECK (TrangThaiCu<>TrangThaiMoi),
    CONSTRAINT CK_LichSuTrangThaiTaiKhoan_LyDo
        CHECK (TrangThaiMoi=1 OR (LyDo IS NOT NULL AND LEN(LTRIM(RTRIM(LyDo)))>0))
);
CREATE INDEX IX_LichSuTrangThaiTaiKhoan_NguoiDung
    ON dbo.LichSuTrangThaiTaiKhoan(NguoiDungId,Id DESC);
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

    -- 1 = Co ban, 2 = Trung binh, 3 = Nang cao
    MucDo TINYINT NULL,

    -- 1 = Ly thuyet, 2 = Thuc hanh, 3 = Can bang
    DinhHuongNoiDung TINYINT NULL,

    DoiTuongPhuHop NVARCHAR(500) NULL,

    MoTa NVARCHAR(MAX) NULL,
    AnhBia NVARCHAR(500) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,

    CONSTRAINT FK_DauSach_NhaXuatBan
        FOREIGN KEY (NhaXuatBanId)
        REFERENCES NhaXuatBan(Id),

    CONSTRAINT CK_DauSach_NamXuatBan
        CHECK (NamXuatBan IS NULL OR NamXuatBan BETWEEN 1000 AND 2100),

    CONSTRAINT CK_DauSach_SoTrang
        CHECK (SoTrang IS NULL OR SoTrang > 0),

    CONSTRAINT CK_DauSach_MucDo
        CHECK (MucDo IS NULL OR MucDo BETWEEN 1 AND 3),

    CONSTRAINT CK_DauSach_DinhHuongNoiDung
        CHECK (
            DinhHuongNoiDung IS NULL
            OR DinhHuongNoiDung BETWEEN 1 AND 3
        )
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
        CHECK (TrangThai IN (1,2,3,4,5)),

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

    -- Phase 3 supplement: structured physical location.
    KhuVuc NVARCHAR(60) NULL,
    TangSo TINYINT NULL,
    DayKe TINYINT NULL,
    SoKe TINYINT NULL,
    SoNgan TINYINT NULL,
    DaChuanHoa BIT NOT NULL DEFAULT 0,

    -- Legacy/compatibility fields are intentionally retained. New runtime does not
    -- treat these free-text fields as the source of truth for standardized locations.
    TenViTri NVARCHAR(150) NOT NULL,
    Tang NVARCHAR(50) NULL,
    Ke NVARCHAR(50) NULL,

    ChoMuonVe BIT NOT NULL DEFAULT 1,
    MoTa NVARCHAR(300) NULL,
    TrangThai BIT NOT NULL DEFAULT 1,

    CONSTRAINT UQ_ViTriSach_MaViTri UNIQUE (MaViTri),
    CONSTRAINT CK_ViTriSach_TangSo CHECK (TangSo IS NULL OR TangSo BETWEEN 1 AND 20),
    CONSTRAINT CK_ViTriSach_DayKe CHECK (DayKe IS NULL OR DayKe BETWEEN 1 AND 99),
    CONSTRAINT CK_ViTriSach_SoKe CHECK (SoKe IS NULL OR SoKe BETWEEN 1 AND 99),
    CONSTRAINT CK_ViTriSach_SoNgan CHECK (SoNgan IS NULL OR SoNgan BETWEEN 1 AND 99),
    CONSTRAINT CK_ViTriSach_ChuanHoa CHECK (DaChuanHoa=0 OR (KhuVuc IS NOT NULL AND TangSo IS NOT NULL AND DayKe IS NOT NULL AND SoKe IS NOT NULL AND SoNgan IS NOT NULL))
);
GO

CREATE UNIQUE INDEX UX_ViTriSach_CauTruc
ON ViTriSach(KhuVuc,TangSo,DayKe,SoKe,SoNgan)
WHERE DaChuanHoa=1;
GO

CREATE INDEX IX_ViTriSach_TrangThai_Tang
ON ViTriSach(TrangThai,TangSo);
GO


ALTER TABLE BanSach
ADD CONSTRAINT FK_BanSach_ViTriSach
    FOREIGN KEY (ViTriSachId)
    REFERENCES ViTriSach(Id);
GO


-- Lich su vong doi / tinh trang ban sach (Phase 4)
CREATE TABLE LichSuTrangThaiBanSach
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    BanSachId INT NOT NULL,
    TrangThaiCu TINYINT NULL,
    TrangThaiMoi TINYINT NOT NULL,
    LoaiThayDoi NVARCHAR(100) NOT NULL,
    GhiChu NVARCHAR(500) NULL,
    NgayThayDoi DATETIME2 NOT NULL DEFAULT GETDATE(),
    NguoiThucHienId INT NULL,

    CONSTRAINT FK_LichSuTrangThaiBanSach_BanSach
        FOREIGN KEY (BanSachId) REFERENCES BanSach(Id),

    CONSTRAINT FK_LichSuTrangThaiBanSach_NguoiDung
        FOREIGN KEY (NguoiThucHienId) REFERENCES NguoiDung(Id),

    CONSTRAINT CK_LichSuTrangThaiBanSach_TrangThaiMoi
        CHECK (TrangThaiMoi IN (1,2,3,4,5))
);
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
        CHECK (TrangThai IN (0,1))
);
GO


CREATE UNIQUE INDEX UX_DocGia_NguoiDungId
ON DocGia(NguoiDungId)
WHERE NguoiDungId IS NOT NULL;
GO


-- 14.1. Lich su thay doi trang thai doc gia
CREATE TABLE LichSuTrangThaiDocGia
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocGiaId INT NOT NULL,
    TrangThaiCu TINYINT NULL,
    TrangThaiMoi TINYINT NOT NULL,
    LyDo NVARCHAR(500) NULL,
    NgayThayDoi DATETIME2 NOT NULL DEFAULT GETDATE(),
    NguoiThucHienId INT NULL,

    CONSTRAINT FK_LichSuTrangThaiDocGia_DocGia
        FOREIGN KEY (DocGiaId)
        REFERENCES DocGia(Id),

    CONSTRAINT FK_LichSuTrangThaiDocGia_NguoiDung
        FOREIGN KEY (NguoiThucHienId)
        REFERENCES NguoiDung(Id),

    -- TrangThaiCu không ràng buộc 0/1 để lịch sử migration có thể giữ mã legacy.
    CONSTRAINT CK_LichSuTrangThaiDocGia_TrangThaiMoi
        CHECK (TrangThaiMoi IN (0,1))
);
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
        CHECK (TrangThai IN (0,1))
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
        CHECK (HanhDong BETWEEN 1 AND 4)
);
GO


/* ============================================================
   NHOM 4 - NHAP SACH
   ============================================================ */

-- Danh muc Nha cung cap (master data) - legacy text is retained during transition.
CREATE TABLE dbo.NhaCungCap
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaNhaCungCap NVARCHAR(30) NOT NULL,
    TenNhaCungCap NVARCHAR(200) COLLATE Latin1_General_100_CI_AS NOT NULL,
    DiaChi NVARCHAR(300) NULL,
    SoDienThoai NVARCHAR(20) NULL,
    Email NVARCHAR(200) NULL,
    GhiChu NVARCHAR(500) NULL,
    TrangThai BIT NOT NULL CONSTRAINT DF_NhaCungCap_TrangThai DEFAULT (1),
    NgayTao DATETIME2 NOT NULL CONSTRAINT DF_NhaCungCap_NgayTao DEFAULT SYSDATETIME(),
    NgayCapNhat DATETIME2 NULL,
    CONSTRAINT UQ_NhaCungCap_Ma UNIQUE (MaNhaCungCap),
    CONSTRAINT UQ_NhaCungCap_Ten UNIQUE (TenNhaCungCap),
    CONSTRAINT CK_NhaCungCap_Ten CHECK (LEN(LTRIM(RTRIM(TenNhaCungCap))) > 0)
);
GO

-- 17. Phieu nhap sach
CREATE TABLE PhieuNhapSach
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaPhieuNhap NVARCHAR(50) NOT NULL,
    NgayNhap DATE NOT NULL,
    -- UTC: chỉ ghi tại nghiệp vụ tạo phiếu mới, không tự gán cho phiếu lịch sử.
    ThoiDiemTao DATETIME2(7) NULL,
    HanChinhSuaDen DATETIME2(7) NULL,
    NhaCungCap NVARCHAR(200) NULL, -- legacy fallback: keep until confirmed migration
    NhaCungCapId INT NULL,
    TongTien DECIMAL(18,2) NOT NULL DEFAULT 0,
    NguoiTaoId INT NULL,
    GhiChu NVARCHAR(500) NULL,

    CONSTRAINT UQ_PhieuNhapSach_MaPhieuNhap
        UNIQUE (MaPhieuNhap),

    CONSTRAINT FK_PhieuNhapSach_NhaCungCap FOREIGN KEY (NhaCungCapId) REFERENCES dbo.NhaCungCap(Id),

    CONSTRAINT FK_PhieuNhapSach_NguoiDung
        FOREIGN KEY (NguoiTaoId)
        REFERENCES NguoiDung(Id),

    CONSTRAINT CK_PhieuNhapSach_TongTien
        CHECK (TongTien >= 0)
);
GO
CREATE INDEX IX_PhieuNhapSach_NhaCungCapId ON dbo.PhieuNhapSach(NhaCungCapId);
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
    TinhTrangKhiTra TINYINT NULL,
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
        CHECK (TrangThaiTra BETWEEN 1 AND 4),

    CONSTRAINT CK_ChiTietPhieuTra_TinhTrangKhiTra
        CHECK (TinhTrangKhiTra IS NULL OR TinhTrangKhiTra BETWEEN 1 AND 4)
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
    ChiTietPhieuMuonId INT NULL,
    BanSachId INT NULL,
    ChiTietPhieuTraId INT NULL,
    LoaiPhat TINYINT NOT NULL,
    LoaiPhatLegacy NVARCHAR(100) NULL,
    SoTien DECIMAL(18,2) NOT NULL,
    LyDo NVARCHAR(500) NOT NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    NgayTao DATETIME2 NOT NULL DEFAULT GETDATE(),
    GiaTriBanSachSnapshot DECIMAL(18,2) NULL,
    SoNgayQuaHan INT NULL,
    MucPhatSnapshot DECIMAL(18,2) NULL,
    NguonTuDong BIT NOT NULL DEFAULT 1,
    LaMienLegacy BIT NOT NULL DEFAULT 0,
    NguoiTaoId INT NULL,

    CONSTRAINT UQ_KhoanPhat_MaKhoanPhat UNIQUE (MaKhoanPhat),
    CONSTRAINT FK_KhoanPhat_DocGia FOREIGN KEY (DocGiaId) REFERENCES DocGia(Id),
    CONSTRAINT FK_KhoanPhat_PhieuMuon FOREIGN KEY (PhieuMuonId) REFERENCES PhieuMuon(Id),
    CONSTRAINT FK_KhoanPhat_ChiTietPhieuMuon FOREIGN KEY (ChiTietPhieuMuonId) REFERENCES ChiTietPhieuMuon(Id),
    CONSTRAINT FK_KhoanPhat_BanSach FOREIGN KEY (BanSachId) REFERENCES BanSach(Id),
    CONSTRAINT FK_KhoanPhat_ChiTietPhieuTra FOREIGN KEY (ChiTietPhieuTraId) REFERENCES ChiTietPhieuTra(Id),
    CONSTRAINT FK_KhoanPhat_NguoiTao FOREIGN KEY (NguoiTaoId) REFERENCES NguoiDung(Id),
    CONSTRAINT CK_KhoanPhat_LoaiPhat_Phase5 CHECK (LoaiPhat BETWEEN 1 AND 4),
    CONSTRAINT CK_KhoanPhat_SoTien CHECK (SoTien > 0),
    CONSTRAINT CK_KhoanPhat_TrangThai_Phase5 CHECK (TrangThai IN (1,2)),
    CONSTRAINT CK_KhoanPhat_SoNgayQuaHan_Phase5 CHECK (SoNgayQuaHan IS NULL OR SoNgayQuaHan >= 0),
    CONSTRAINT CK_KhoanPhat_MucPhatSnapshot_Phase5 CHECK (MucPhatSnapshot IS NULL OR MucPhatSnapshot >= 0),
    CONSTRAINT CK_KhoanPhat_AutoLienKet_Phase5 CHECK (NguonTuDong=0 OR (ChiTietPhieuMuonId IS NOT NULL AND BanSachId IS NOT NULL AND LoaiPhat IS NOT NULL))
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
   BOOTSTRAP - LICH SU MIGRATION SCHEMA
   Không phải bảng nghiệp vụ. Dùng để app biết migration nào đã hoàn tất.
   ============================================================ */
CREATE TABLE __QLThuVienSchemaMigration
(
    MigrationKey NVARCHAR(120) NOT NULL
        CONSTRAINT PK___QLThuVienSchemaMigration PRIMARY KEY,
    AppliedAt DATETIME2 NOT NULL
        CONSTRAINT DF___QLThuVienSchemaMigration_AppliedAt DEFAULT SYSDATETIME(),
    Note NVARCHAR(300) NULL
);
GO

/* ============================================================
   NHOM 7 - QUY DINH THU VIEN
   ============================================================ */

-- 25. Quy dinh thu vien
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
   NHOM 8 - DU LIEU HO TRO TRA CUU AI
   ============================================================ */

-- 26. Tu khoa
CREATE TABLE TuKhoa
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TenTuKhoa NVARCHAR(100) NOT NULL,
    TrangThai BIT NOT NULL CONSTRAINT DF_TuKhoa_TrangThai DEFAULT (1),

    CONSTRAINT UQ_TuKhoa_TenTuKhoa
        UNIQUE (TenTuKhoa)
);
GO


-- 27. Dau sach - Tu khoa
CREATE TABLE DauSach_TuKhoa
(
    DauSachId INT NOT NULL,
    TuKhoaId INT NOT NULL,

    CONSTRAINT PK_DauSach_TuKhoa
        PRIMARY KEY (DauSachId, TuKhoaId),

    CONSTRAINT FK_DauSach_TuKhoa_DauSach
        FOREIGN KEY (DauSachId)
        REFERENCES DauSach(Id),

    CONSTRAINT FK_DauSach_TuKhoa_TuKhoa
        FOREIGN KEY (TuKhoaId)
        REFERENCES TuKhoa(Id)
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

CREATE INDEX IX_DauSach_MucDo_DinhHuongNoiDung
ON DauSach(MucDo, DinhHuongNoiDung);
GO

CREATE INDEX IX_DauSach_TheLoai_TheLoaiId
ON DauSach_TheLoai(TheLoaiId);
GO

CREATE INDEX IX_DauSach_TacGia_TacGiaId
ON DauSach_TacGia(TacGiaId);
GO

CREATE INDEX IX_DauSach_TuKhoa_TuKhoaId
ON DauSach_TuKhoa(TuKhoaId);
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

CREATE INDEX IX_LichSuTrangThaiBanSach_BanSachId
ON LichSuTrangThaiBanSach(BanSachId, NgayThayDoi);
GO

CREATE INDEX IX_DocGia_HoTen
ON DocGia(HoTen);
GO

CREATE INDEX IX_LichSuTheDocGia_TheDocGiaId
ON LichSuTheDocGia(TheDocGiaId);
GO

CREATE INDEX IX_LichSuTrangThaiDocGia_DocGiaId
ON LichSuTrangThaiDocGia(DocGiaId);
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

CREATE INDEX IX_KhoanPhat_ChiTietPhieuMuonId
ON KhoanPhat(ChiTietPhieuMuonId);
GO

CREATE INDEX IX_KhoanPhat_BanSachId
ON KhoanPhat(BanSachId);
GO

CREATE UNIQUE INDEX UX_KhoanPhat_Auto_ChiTiet_Loai
ON KhoanPhat(ChiTietPhieuMuonId,LoaiPhat)
WHERE ChiTietPhieuMuonId IS NOT NULL AND LoaiPhat IS NOT NULL AND NguonTuDong=1;
GO


/* ============================================================
   LICH SU NANG CAP SCHEMA
   ============================================================ */
IF OBJECT_ID(N'dbo.__QLThuVienSchemaMigration', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.__QLThuVienSchemaMigration
    (
        MigrationKey NVARCHAR(120) NOT NULL
            CONSTRAINT PK___QLThuVienSchemaMigration PRIMARY KEY,
        AppliedAt DATETIME2 NOT NULL
            CONSTRAINT DF___QLThuVienSchemaMigration_AppliedAt DEFAULT SYSDATETIME(),
        Note NVARCHAR(300) NULL
    );
END;
GO
