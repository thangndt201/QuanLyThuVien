-- DatabaseSchemaUpgrader đọc từng phần @migration và kiểm tra lịch sử trước khi chạy.
-- Không chạy toàn bộ file bằng tay. GO chỉ tách batch trong cùng một migration.

-- @migration phase2_reader_card_status
-- 01. Chuẩn hóa trạng thái độc giả, thẻ thư viện và lịch sử trạng thái.

/* ============================================================
   PHASE 2 - CHUẨN HÓA ĐỘC GIẢ + THẺ THƯ VIỆN
   - An toàn cho database đang có dữ liệu.
   - Có thể chạy lại.
   - Không DROP TABLE, TRUNCATE, DELETE dữ liệu nghiệp vụ hoặc reset IDENTITY.
   ============================================================ */
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    /* 0. Xác nhận schema nguồn đúng với project hiện tại; không đoán tên cột. */
    IF OBJECT_ID(N'dbo.DocGia', N'U') IS NULL OR COL_LENGTH(N'dbo.DocGia', N'TrangThai') IS NULL
        THROW 50001, N'Không tìm thấy dbo.DocGia.TrangThai. Hãy kiểm tra đúng database của project trước khi chạy Phase 2.', 1;

    IF OBJECT_ID(N'dbo.TheDocGia', N'U') IS NULL
       OR COL_LENGTH(N'dbo.TheDocGia', N'TrangThai') IS NULL
       OR COL_LENGTH(N'dbo.TheDocGia', N'NgayHetHan') IS NULL
        THROW 50002, N'Không tìm thấy schema TheDocGia mong đợi. Hãy kiểm tra đúng database của project trước khi chạy Phase 2.', 1;

    IF OBJECT_ID(N'dbo.LichSuTheDocGia', N'U') IS NULL
       OR COL_LENGTH(N'dbo.LichSuTheDocGia', N'HanhDong') IS NULL
       OR COL_LENGTH(N'dbo.LichSuTheDocGia', N'LyDo') IS NULL
        THROW 50003, N'Không tìm thấy schema LichSuTheDocGia mong đợi. Hãy kiểm tra đúng database của project trước khi chạy Phase 2.', 1;

    /* 1. Lịch sử trạng thái Độc giả */
    IF OBJECT_ID(N'dbo.LichSuTrangThaiDocGia', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LichSuTrangThaiDocGia
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LichSuTrangThaiDocGia PRIMARY KEY,
            DocGiaId INT NOT NULL,
            TrangThaiCu TINYINT NULL,
            TrangThaiMoi TINYINT NOT NULL,
            LyDo NVARCHAR(500) NULL,
            NgayThayDoi DATETIME2 NOT NULL CONSTRAINT DF_LichSuTrangThaiDocGia_NgayThayDoi DEFAULT GETDATE(),
            NguoiThucHienId INT NULL,
            CONSTRAINT FK_LichSuTrangThaiDocGia_DocGia FOREIGN KEY (DocGiaId) REFERENCES dbo.DocGia(Id),
            CONSTRAINT FK_LichSuTrangThaiDocGia_NguoiDung FOREIGN KEY (NguoiThucHienId) REFERENCES dbo.NguoiDung(Id),
            CONSTRAINT CK_LichSuTrangThaiDocGia_TrangThaiMoi CHECK (TrangThaiMoi IN (0,1))
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.LichSuTrangThaiDocGia')
          AND name = N'IX_LichSuTrangThaiDocGia_DocGiaId'
    )
        CREATE INDEX IX_LichSuTrangThaiDocGia_DocGiaId ON dbo.LichSuTrangThaiDocGia(DocGiaId);

    /* 2. Ghi lại độc giả đang dùng mã trạng thái legacy trước khi đổi. */
    INSERT INTO dbo.LichSuTrangThaiDocGia
        (DocGiaId, TrangThaiCu, TrangThaiMoi, LyDo, NgayThayDoi, NguoiThucHienId)
    SELECT dg.Id,
           dg.TrangThai,
           0,
           N'Chuyển đổi từ trạng thái cũ (Phase 2, mã ' + CONVERT(NVARCHAR(10), dg.TrangThai) + N')',
           GETDATE(),
           NULL
    FROM dbo.DocGia dg
    WHERE dg.TrangThai NOT IN (0,1)
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.LichSuTrangThaiDocGia ls
          WHERE ls.DocGiaId = dg.Id
            AND ls.TrangThaiMoi = 0
            AND ls.LyDo LIKE N'Chuyển đổi từ trạng thái cũ (Phase 2,%'
      );

    /* 3. Gỡ check cũ để có thể dùng 0 = Ngừng hoạt động. */
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.DocGia') AND name=N'CK_DocGia_TrangThai')
        ALTER TABLE dbo.DocGia DROP CONSTRAINT CK_DocGia_TrangThai;

    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.TheDocGia') AND name=N'CK_TheDocGia_TrangThai')
        ALTER TABLE dbo.TheDocGia DROP CONSTRAINT CK_TheDocGia_TrangThai;

    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.LichSuTheDocGia') AND name=N'CK_LichSuTheDocGia_HanhDong')
        ALTER TABLE dbo.LichSuTheDocGia DROP CONSTRAINT CK_LichSuTheDocGia_HanhDong;

    /* 4. Chuẩn hóa Độc giả: mọi mã legacy khác 1 => Ngừng hoạt động. */
    UPDATE dbo.DocGia
    SET TrangThai = 0
    WHERE TrangThai NOT IN (0,1);

    /* 5. Chuẩn hóa Thẻ.
          Legacy 2 = khóa       -> 0 Ngừng hoạt động
          Legacy 3 = hết hạn    -> 1 Đang hoạt động, vì hết hạn do NgayHetHan quyết định
          Legacy 4 = đã hủy     -> 0 Ngừng hoạt động
    */
    INSERT INTO dbo.LichSuTheDocGia
        (TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId,ThoiGianThucHien)
    SELECT td.Id,
           CASE WHEN td.TrangThai = 3 THEN 4 ELSE 3 END,
           td.TrangThai,
           CASE WHEN td.TrangThai = 3 THEN 1 ELSE 0 END,
           CASE WHEN td.TrangThai = 3
                THEN N'Chuẩn hóa trạng thái Hết hạn cũ; hiệu lực thẻ được xác định bằng NgayHetHan (Phase 2)'
                ELSE COALESCE(
                    (SELECT TOP 1 NULLIF(LTRIM(RTRIM(ls0.LyDo)),N'')
                     FROM dbo.LichSuTheDocGia ls0
                     WHERE ls0.TheDocGiaId=td.Id
                     ORDER BY ls0.ThoiGianThucHien DESC,ls0.Id DESC),
                    N'Chuyển đổi từ trạng thái cũ (Phase 2, mã ' + CONVERT(NVARCHAR(10),td.TrangThai) + N')') END,
           NULL,
           GETDATE()
    FROM dbo.TheDocGia td
    WHERE td.TrangThai NOT IN (0,1)
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.LichSuTheDocGia ls
          WHERE ls.TheDocGiaId = td.Id
            AND ls.LyDo LIKE N'%Phase 2%'
            AND ls.TrangThaiMoi = CASE WHEN td.TrangThai=3 THEN 1 ELSE 0 END
      );

    UPDATE dbo.TheDocGia
    SET TrangThai = CASE WHEN TrangThai = 3 THEN 1 ELSE 0 END
    WHERE TrangThai NOT IN (0,1);

    /* 6. Độc giả đã Ngừng hoạt động thì thẻ active cũng phải Ngừng hoạt động. */
    INSERT INTO dbo.LichSuTheDocGia
        (TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId,ThoiGianThucHien)
    SELECT td.Id,3,1,0,
           N'Độc giả ngừng hoạt động: Chuyển đổi trạng thái Phase 2',
           NULL,GETDATE()
    FROM dbo.TheDocGia td
    JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
    WHERE dg.TrangThai=0 AND td.TrangThai=1
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.LichSuTheDocGia ls
          WHERE ls.TheDocGiaId=td.Id
            AND ls.TrangThaiMoi=0
            AND ls.LyDo=N'Độc giả ngừng hoạt động: Chuyển đổi trạng thái Phase 2'
      );

    UPDATE td
    SET td.TrangThai=0
    FROM dbo.TheDocGia td
    JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
    WHERE dg.TrangThai=0 AND td.TrangThai=1;

    /* 7. Chuẩn hóa lịch sử thẻ legacy nhưng giữ nguyên record/lý do/thời gian. */
    UPDATE dbo.LichSuTheDocGia
    SET TrangThaiCu = CASE WHEN TrangThaiCu=3 THEN 1 WHEN TrangThaiCu IN (2,4) THEN 0 ELSE TrangThaiCu END,
        TrangThaiMoi = CASE WHEN TrangThaiMoi=3 THEN 1 WHEN TrangThaiMoi IN (2,4) THEN 0 ELSE TrangThaiMoi END,
        HanhDong = CASE WHEN HanhDong=5 THEN 3 ELSE HanhDong END
    WHERE HanhDong=5
       OR TrangThaiCu IN (2,3,4)
       OR TrangThaiMoi IN (2,3,4);

    /* 8. Ràng buộc Phase 2. */
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.DocGia') AND name=N'CK_DocGia_TrangThai')
        ALTER TABLE dbo.DocGia WITH CHECK ADD CONSTRAINT CK_DocGia_TrangThai CHECK (TrangThai IN (0,1));

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.TheDocGia') AND name=N'CK_TheDocGia_TrangThai')
        ALTER TABLE dbo.TheDocGia WITH CHECK ADD CONSTRAINT CK_TheDocGia_TrangThai CHECK (TrangThai IN (0,1));

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.LichSuTheDocGia') AND name=N'CK_LichSuTheDocGia_HanhDong')
        ALTER TABLE dbo.LichSuTheDocGia WITH CHECK ADD CONSTRAINT CK_LichSuTheDocGia_HanhDong CHECK (HanhDong BETWEEN 1 AND 4);

    COMMIT TRANSACTION;
    PRINT N'Phase 2 upgrade hoàn tất.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- @migration phase4_circulation_copy_status
-- 02. Bổ sung tình trạng trả và lịch sử bản sách, giữ lại trạng thái cũ chưa phân loại.

/* ============================================================
   PHASE 4 - MUON / TRA + TINH TRANG BAN SACH
   Safe upgrade for an existing database.
   - No DROP DATABASE/TABLE, TRUNCATE, mass DELETE or identity reset.
   - Safe to run again (idempotent guards).
   - Legacy BanSach.TrangThai=5 (Thanh ly) keeps numeric 5 and is reinterpreted as Huy.
   - Legacy TrangThai=6 is intentionally NOT auto-mapped because the old source used it
     as a reversible "Dang xu ly/Ngung su dung" state, which is not equivalent to terminal Huy.
     Such rows are preserved and reported for manual classification.
   ============================================================ */
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.BanSach', N'U') IS NULL
    THROW 50001, N'Không tìm thấy bảng dbo.BanSach. Hãy kiểm tra đúng database.', 1;
IF OBJECT_ID(N'dbo.ChiTietPhieuTra', N'U') IS NULL
    THROW 50002, N'Không tìm thấy bảng dbo.ChiTietPhieuTra. Hãy kiểm tra đúng database.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.LichSuTrangThaiBanSach', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LichSuTrangThaiBanSach
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LichSuTrangThaiBanSach PRIMARY KEY,
            BanSachId INT NOT NULL,
            TrangThaiCu TINYINT NULL,
            TrangThaiMoi TINYINT NOT NULL,
            LoaiThayDoi NVARCHAR(100) NOT NULL,
            GhiChu NVARCHAR(500) NULL,
            NgayThayDoi DATETIME2 NOT NULL CONSTRAINT DF_LichSuTrangThaiBanSach_NgayThayDoi DEFAULT GETDATE(),
            NguoiThucHienId INT NULL,
            CONSTRAINT FK_LichSuTrangThaiBanSach_BanSach FOREIGN KEY (BanSachId) REFERENCES dbo.BanSach(Id),
            CONSTRAINT FK_LichSuTrangThaiBanSach_NguoiDung FOREIGN KEY (NguoiThucHienId) REFERENCES dbo.NguoiDung(Id),
            CONSTRAINT CK_LichSuTrangThaiBanSach_TrangThaiMoi CHECK (TrangThaiMoi IN (1,2,3,4,5,6))
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.LichSuTrangThaiBanSach') AND name=N'IX_LichSuTrangThaiBanSach_BanSachId')
        CREATE INDEX IX_LichSuTrangThaiBanSach_BanSachId ON dbo.LichSuTrangThaiBanSach(BanSachId, NgayThayDoi);

    IF COL_LENGTH(N'dbo.ChiTietPhieuTra', N'TinhTrangKhiTra') IS NULL
        ALTER TABLE dbo.ChiTietPhieuTra ADD TinhTrangKhiTra TINYINT NULL;

    /* Dữ liệu cũ chỉ map khi ý nghĩa chắc chắn từ source Phase trước:
       TrangThaiTra=1 = bình thường; TrangThaiTra=3 = mất.
       Giá trị 2 cũ chỉ nói "hư hỏng" nên không đoán nhẹ hay nặng.
       Giá trị 4 cũ là "khác" nên giữ NULL. */
    -- Biên dịch phần dùng cột sau khi ALTER TABLE đã chạy trên database cũ.
    EXEC sys.sp_executesql N'
    UPDATE dbo.ChiTietPhieuTra
       SET TinhTrangKhiTra = 1
     WHERE TinhTrangKhiTra IS NULL AND TrangThaiTra = 1;

    UPDATE dbo.ChiTietPhieuTra
       SET TinhTrangKhiTra = 4
     WHERE TinhTrangKhiTra IS NULL AND TrangThaiTra = 3;

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.ChiTietPhieuTra'') AND name=N''CK_ChiTietPhieuTra_TinhTrangKhiTra'')
        ALTER TABLE dbo.ChiTietPhieuTra WITH CHECK ADD CONSTRAINT CK_ChiTietPhieuTra_TinhTrangKhiTra CHECK (TinhTrangKhiTra IS NULL OR TinhTrangKhiTra BETWEEN 1 AND 4);
    ';

    /* Status 5 cũ = Thanh lý. Numeric 5 của Phase 4 = Hủy, cùng bản chất loại khỏi lưu thông.
       Ghi một dấu mốc semantic migration nhưng không xóa/chỉnh lịch sử mượn-trả. */
    INSERT INTO dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId)
    SELECT bs.Id,5,5,N'Chuyển đổi trạng thái cũ',N'Phase 4: trạng thái legacy "Thanh lý" được chuẩn hóa thành "Hủy".',NULL
    FROM dbo.BanSach bs
    WHERE bs.TrangThai=5
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.LichSuTrangThaiBanSach ls
          WHERE ls.BanSachId=bs.Id AND ls.LoaiThayDoi=N'Chuyển đổi trạng thái cũ'
            AND ls.GhiChu=N'Phase 4: trạng thái legacy "Thanh lý" được chuẩn hóa thành "Hủy".'
      );

    /* Status 6 cũ không có tương đương chắc chắn trong 5 trạng thái mới.
       Chỉ ghi dấu để người quản lý phân loại, tuyệt đối không tự đổi thành Hư hỏng/Hủy. */
    INSERT INTO dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId)
    SELECT bs.Id,6,6,N'Cần phân loại trạng thái legacy',N'Phase 4 giữ nguyên trạng thái 6 vì source cũ cho phép kích hoạt lại; cần quản lý xác định trạng thái phù hợp trước khi chuẩn hóa hoàn toàn.',NULL
    FROM dbo.BanSach bs
    WHERE bs.TrangThai=6
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.LichSuTrangThaiBanSach ls
          WHERE ls.BanSachId=bs.Id AND ls.LoaiThayDoi=N'Cần phân loại trạng thái legacy'
      );

    /* Chỉ siết constraint về đúng 1..5 khi dữ liệu không còn legacy 6/giá trị lạ. */
    IF NOT EXISTS (SELECT 1 FROM dbo.BanSach WHERE TrangThai NOT IN (1,2,3,4,5))
    BEGIN
        DECLARE @ck sysname;
        SELECT TOP 1 @ck = cc.name
        FROM sys.check_constraints cc
        WHERE cc.parent_object_id=OBJECT_ID(N'dbo.BanSach')
          AND cc.definition LIKE N'%TrangThai%';
        IF @ck IS NOT NULL
        BEGIN
            DECLARE @dropConstraint NVARCHAR(400) = N'ALTER TABLE dbo.BanSach DROP CONSTRAINT ' + QUOTENAME(@ck);
            EXEC sys.sp_executesql @dropConstraint;
        END;
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.BanSach') AND name=N'CK_BanSach_TrangThai')
            ALTER TABLE dbo.BanSach WITH CHECK ADD CONSTRAINT CK_BanSach_TrangThai CHECK (TrangThai IN (1,2,3,4,5));
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

IF EXISTS (SELECT 1 FROM dbo.BanSach WHERE TrangThai NOT IN (1,2,3,4,5))
BEGIN
    PRINT N'CẢNH BÁO: Có bản sách dùng trạng thái legacy chưa thể tự map an toàn. Dữ liệu được giữ nguyên, không bị xóa.';
    SELECT Id,MaBanSach,MaVach,TrangThai,TinhTrang,GhiChu
    FROM dbo.BanSach
    WHERE TrangThai NOT IN (1,2,3,4,5)
    ORDER BY Id;
END
ELSE
    PRINT N'Phase 4 database upgrade hoàn tất. BanSach chỉ còn trạng thái 1..5.';

-- @migration phase5_penalties
-- 03. Bổ sung liên kết, thông tin chụp lúc phát sinh và chuyển đổi khoản phạt cũ.

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.KhoanPhat', N'U') IS NULL
    BEGIN
        THROW 51000, N'Không tìm thấy bảng dbo.KhoanPhat. Hãy kiểm tra đúng database trước khi chạy Phase 5.', 1;
    END;
    IF OBJECT_ID(N'dbo.ChiTietPhieuTra', N'U') IS NULL OR COL_LENGTH(N'dbo.ChiTietPhieuTra', N'TinhTrangKhiTra') IS NULL
    BEGIN
        THROW 51001, N'Database chưa có thay đổi Phase 4 (TinhTrangKhiTra). Hãy hoàn tất migration phase4_circulation_copy_status trước Phase 5.', 1;
    END;

    DECLARE @MapLegacyTypes BIT = 0;

    IF COL_LENGTH(N'dbo.KhoanPhat', N'ChiTietPhieuMuonId') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD ChiTietPhieuMuonId INT NULL;
    IF COL_LENGTH(N'dbo.KhoanPhat', N'BanSachId') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD BanSachId INT NULL;
    IF COL_LENGTH(N'dbo.KhoanPhat', N'GiaTriBanSachSnapshot') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD GiaTriBanSachSnapshot DECIMAL(18,2) NULL;
    IF COL_LENGTH(N'dbo.KhoanPhat', N'SoNgayQuaHan') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD SoNgayQuaHan INT NULL;
    IF COL_LENGTH(N'dbo.KhoanPhat', N'MucPhatSnapshot') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD MucPhatSnapshot DECIMAL(18,2) NULL;
    IF COL_LENGTH(N'dbo.KhoanPhat', N'LoaiPhatLegacy') IS NULL
    BEGIN
        ALTER TABLE dbo.KhoanPhat ADD LoaiPhatLegacy NVARCHAR(100) NULL;
        SET @MapLegacyTypes = 1;
    END;
    IF COL_LENGTH(N'dbo.KhoanPhat', N'LaMienLegacy') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD LaMienLegacy BIT NOT NULL CONSTRAINT DF_KhoanPhat_LaMienLegacy DEFAULT(0);
    IF COL_LENGTH(N'dbo.KhoanPhat', N'NguonTuDong') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD NguonTuDong BIT NOT NULL CONSTRAINT DF_KhoanPhat_NguonTuDong DEFAULT(0);
    IF COL_LENGTH(N'dbo.KhoanPhat', N'NguoiTaoId') IS NULL
        ALTER TABLE dbo.KhoanPhat ADD NguoiTaoId INT NULL;

    -- Cho phép lưu NULL theo quy tắc legacy trước khi chuyển các loại chưa xác định.
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.KhoanPhat') AND name=N'CK_KhoanPhat_LoaiPhat')
        ALTER TABLE dbo.KhoanPhat DROP CONSTRAINT CK_KhoanPhat_LoaiPhat;
    IF @MapLegacyTypes = 1 AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.KhoanPhat') AND name=N'LoaiPhat' AND is_nullable=0)
        ALTER TABLE dbo.KhoanPhat ALTER COLUMN LoaiPhat TINYINT NULL;

    -- Biên dịch phần dùng cột sau khi tất cả cột đã tồn tại.
    EXEC sys.sp_executesql N'
    /* Backfill quan hệ an toàn từ ChiTietPhieuTra -> ChiTietPhieuMuon -> BanSach. */
    IF OBJECT_ID(N''dbo.ChiTietPhieuTra'', N''U'') IS NOT NULL
    BEGIN
        UPDATE kp
           SET ChiTietPhieuMuonId = COALESCE(kp.ChiTietPhieuMuonId, ctr.ChiTietPhieuMuonId)
        FROM dbo.KhoanPhat kp
        JOIN dbo.ChiTietPhieuTra ctr ON ctr.Id = kp.ChiTietPhieuTraId
        WHERE kp.ChiTietPhieuMuonId IS NULL;
    END;

    IF OBJECT_ID(N''dbo.ChiTietPhieuMuon'', N''U'') IS NOT NULL
    BEGIN
        UPDATE kp
           SET BanSachId = COALESCE(kp.BanSachId, ctm.BanSachId)
        FROM dbo.KhoanPhat kp
        JOIN dbo.ChiTietPhieuMuon ctm ON ctm.Id = kp.ChiTietPhieuMuonId
        WHERE kp.BanSachId IS NULL;
    END;

    IF OBJECT_ID(N''dbo.BanSach'', N''U'') IS NOT NULL
    BEGIN
        UPDATE kp
           SET GiaTriBanSachSnapshot = bs.GiaNhap
        FROM dbo.KhoanPhat kp
        JOIN dbo.BanSach bs ON bs.Id = kp.BanSachId
        WHERE kp.GiaTriBanSachSnapshot IS NULL AND bs.GiaNhap IS NOT NULL AND bs.GiaNhap > 0;
    END;

    /* Bảo toàn Đã miễn cũ: không biến thành khoản phải thu mới. */
    UPDATE dbo.KhoanPhat
       SET LaMienLegacy = 1,
           TrangThai = 2
     WHERE TrangThai = 3;

    /* Mapping loại phạt legacy chỉ chạy lần đầu khi cột marker vừa được thêm. */
    IF @MapLegacyTypes = 1
    BEGIN
        UPDATE kp
           SET LoaiPhatLegacy = CASE
                 WHEN kp.LoaiPhat = 4 THEN N''Khác - dữ liệu cũ''
                 WHEN kp.LoaiPhat = 2 AND ISNULL(ctr.TinhTrangKhiTra,0) NOT IN (2,3) THEN N''Hư hỏng - dữ liệu cũ, chưa xác định mức độ''
                 ELSE kp.LoaiPhatLegacy END,
               LoaiPhat = CASE
                 WHEN kp.LoaiPhat = 1 THEN 1
                 WHEN kp.LoaiPhat = 2 AND ctr.TinhTrangKhiTra = 2 THEN 2
                 WHEN kp.LoaiPhat = 2 AND ctr.TinhTrangKhiTra = 3 THEN 3
                 WHEN kp.LoaiPhat = 2 THEN NULL
                 WHEN kp.LoaiPhat = 3 THEN 4
                 WHEN kp.LoaiPhat = 4 THEN NULL
                 ELSE kp.LoaiPhat END
        FROM dbo.KhoanPhat kp
        LEFT JOIN dbo.ChiTietPhieuTra ctr ON ctr.Id = kp.ChiTietPhieuTraId;
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''CK_KhoanPhat_LoaiPhat_Phase5'')
        ALTER TABLE dbo.KhoanPhat WITH CHECK ADD CONSTRAINT CK_KhoanPhat_LoaiPhat_Phase5 CHECK (LoaiPhat IS NULL OR LoaiPhat BETWEEN 1 AND 4);

    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''CK_KhoanPhat_TrangThai'')
        ALTER TABLE dbo.KhoanPhat DROP CONSTRAINT CK_KhoanPhat_TrangThai;
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''CK_KhoanPhat_TrangThai_Phase5'')
        ALTER TABLE dbo.KhoanPhat WITH CHECK ADD CONSTRAINT CK_KhoanPhat_TrangThai_Phase5 CHECK (TrangThai IN (1,2));
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''CK_KhoanPhat_SoNgayQuaHan_Phase5'')
        ALTER TABLE dbo.KhoanPhat WITH CHECK ADD CONSTRAINT CK_KhoanPhat_SoNgayQuaHan_Phase5 CHECK (SoNgayQuaHan IS NULL OR SoNgayQuaHan >= 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''CK_KhoanPhat_MucPhatSnapshot_Phase5'')
        ALTER TABLE dbo.KhoanPhat WITH CHECK ADD CONSTRAINT CK_KhoanPhat_MucPhatSnapshot_Phase5 CHECK (MucPhatSnapshot IS NULL OR MucPhatSnapshot >= 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''CK_KhoanPhat_AutoLienKet_Phase5'')
        ALTER TABLE dbo.KhoanPhat WITH CHECK ADD CONSTRAINT CK_KhoanPhat_AutoLienKet_Phase5
        CHECK (NguonTuDong=0 OR (ChiTietPhieuMuonId IS NOT NULL AND BanSachId IS NOT NULL AND LoaiPhat IS NOT NULL));

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N''FK_KhoanPhat_ChiTietPhieuMuon'')
        ALTER TABLE dbo.KhoanPhat ADD CONSTRAINT FK_KhoanPhat_ChiTietPhieuMuon FOREIGN KEY(ChiTietPhieuMuonId) REFERENCES dbo.ChiTietPhieuMuon(Id);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N''FK_KhoanPhat_BanSach'')
        ALTER TABLE dbo.KhoanPhat ADD CONSTRAINT FK_KhoanPhat_BanSach FOREIGN KEY(BanSachId) REFERENCES dbo.BanSach(Id);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N''FK_KhoanPhat_NguoiTao'')
        ALTER TABLE dbo.KhoanPhat ADD CONSTRAINT FK_KhoanPhat_NguoiTao FOREIGN KEY(NguoiTaoId) REFERENCES dbo.NguoiDung(Id);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''IX_KhoanPhat_ChiTietPhieuMuonId'')
        CREATE INDEX IX_KhoanPhat_ChiTietPhieuMuonId ON dbo.KhoanPhat(ChiTietPhieuMuonId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''IX_KhoanPhat_BanSachId'')
        CREATE INDEX IX_KhoanPhat_BanSachId ON dbo.KhoanPhat(BanSachId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.KhoanPhat'') AND name=N''UX_KhoanPhat_Auto_ChiTiet_Loai'')
        CREATE UNIQUE INDEX UX_KhoanPhat_Auto_ChiTiet_Loai
        ON dbo.KhoanPhat(ChiTietPhieuMuonId,LoaiPhat)
        WHERE ChiTietPhieuMuonId IS NOT NULL AND LoaiPhat IS NOT NULL AND NguonTuDong = 1;

    IF OBJECT_ID(N''dbo.QuyDinhThuVien'', N''U'') IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N''TIEN_PHAT_QUA_HAN_MOI_NGAY'')
            INSERT dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N''TIEN_PHAT_QUA_HAN_MOI_NGAY'',N''5000'',N''Mức phạt quá hạn cho mỗi bản sách mỗi ngày.'',N''DECIMAL'');
        IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N''MUC_PHAT_HU_HONG_NHE'')
            INSERT dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N''MUC_PHAT_HU_HONG_NHE'',N''20000'',N''Mức phạt cố định cho hư hỏng nhẹ.'',N''DECIMAL'');
    END;
    ', N'@MapLegacyTypes BIT', @MapLegacyTypes;

    COMMIT TRANSACTION;

    EXEC sys.sp_executesql N'
    SELECT
        SUM(CASE WHEN TrangThai=1 THEN 1 ELSE 0 END) AS ChuaThanhToan,
        SUM(CASE WHEN TrangThai=2 AND LaMienLegacy=0 THEN 1 ELSE 0 END) AS DaThanhToan,
        SUM(CASE WHEN LaMienLegacy=1 THEN 1 ELSE 0 END) AS MienLegacy,
        SUM(CASE WHEN LoaiPhat IS NULL THEN 1 ELSE 0 END) AS LoaiLegacyChuaXacDinh
    FROM dbo.KhoanPhat;
    ';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- @migration phase3_supplement_after_phase6_location
-- 04. Chuẩn hóa vị trí kệ sách và giữ liên kết bản sách hiện có.

/* ============================================================================
   PHASE 3 SUPPLEMENT AFTER PHASE 6
   Chuẩn hóa ViTriSach mà KHÔNG xóa/đổi FK BanSach hiện có.

   Bước này được DatabaseSchemaUpgrader thực thi theo thứ tự đã đăng ký.
   Script có thể chạy lại. Không DROP/TRUNCATE/DELETE/reset identity.
   ============================================================================ */
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.ViTriSach', N'U') IS NULL
    THROW 51000, N'Không tìm thấy bảng dbo.ViTriSach. Hãy kiểm tra đúng database.', 1;
IF OBJECT_ID(N'dbo.BanSach', N'U') IS NULL OR COL_LENGTH(N'dbo.BanSach', N'ViTriSachId') IS NULL
    THROW 51001, N'Database chưa có BanSach.ViTriSachId. Không thể chạy Phase 3 bổ sung.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.ViTriSach', N'KhuVuc') IS NULL
        ALTER TABLE dbo.ViTriSach ADD KhuVuc NVARCHAR(60) NULL;
    IF COL_LENGTH(N'dbo.ViTriSach', N'TangSo') IS NULL
        ALTER TABLE dbo.ViTriSach ADD TangSo TINYINT NULL;
    IF COL_LENGTH(N'dbo.ViTriSach', N'DayKe') IS NULL
        ALTER TABLE dbo.ViTriSach ADD DayKe TINYINT NULL;
    IF COL_LENGTH(N'dbo.ViTriSach', N'SoKe') IS NULL
        ALTER TABLE dbo.ViTriSach ADD SoKe TINYINT NULL;
    IF COL_LENGTH(N'dbo.ViTriSach', N'SoNgan') IS NULL
        ALTER TABLE dbo.ViTriSach ADD SoNgan TINYINT NULL;

    IF COL_LENGTH(N'dbo.ViTriSach', N'DaChuanHoa') IS NULL
        ALTER TABLE dbo.ViTriSach ADD DaChuanHoa BIT NULL;

    -- Biên dịch phần chuẩn hóa sau khi ALTER TABLE đã thêm đủ các cột.
    EXEC sys.sp_executesql N'
    UPDATE dbo.ViTriSach SET DaChuanHoa=0 WHERE DaChuanHoa IS NULL;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''DaChuanHoa'' AND is_nullable=1)
        ALTER TABLE dbo.ViTriSach ALTER COLUMN DaChuanHoa BIT NOT NULL;
    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.default_constraints dc
        JOIN sys.columns c ON c.object_id=dc.parent_object_id AND c.column_id=dc.parent_column_id
        WHERE dc.parent_object_id=OBJECT_ID(N''dbo.ViTriSach'') AND c.name=N''DaChuanHoa''
    )
        ALTER TABLE dbo.ViTriSach ADD CONSTRAINT DF_ViTriSach_DaChuanHoa DEFAULT(0) FOR DaChuanHoa;

    /* Chỉ backfill những phần có thể suy ra an toàn từ dữ liệu cũ. Không bịa Dãy/Kệ/Ngăn. */
    UPDATE v
       SET KhuVuc = LTRIM(RTRIM(LEFT(v.MaViTri, CHARINDEX(N''-'',v.MaViTri)-1)))
    FROM dbo.ViTriSach v
    WHERE v.KhuVuc IS NULL
      AND CHARINDEX(N''-'',v.MaViTri)>1
      AND v.MaViTri NOT LIKE N''T[0-9][0-9]-%''
      AND LEN(LTRIM(RTRIM(LEFT(v.MaViTri, CHARINDEX(N''-'',v.MaViTri)-1)))) BETWEEN 1 AND 60;

    UPDATE v
       SET TangSo = TRY_CONVERT(TINYINT, LTRIM(RTRIM(REPLACE(REPLACE(v.Tang,N''Tầng'',N''''),N''Tang'',N''''))))
    FROM dbo.ViTriSach v
    WHERE v.TangSo IS NULL
      AND v.Tang IS NOT NULL
      AND TRY_CONVERT(INT, LTRIM(RTRIM(REPLACE(REPLACE(v.Tang,N''Tầng'',N''''),N''Tang'',N'''')))) BETWEEN 1 AND 20;

    /* Nếu record đã mang đúng format mới Txx-KHUVUC-Dxx-Kxx-Nxx thì parse hoàn chỉnh. */
    ;WITH P AS
    (
        SELECT v.Id,v.MaViTri,
               CHARINDEX(N''-D'',v.MaViTri,5) AS pD,
               CHARINDEX(N''-K'',v.MaViTri,5) AS pK,
               CHARINDEX(N''-N'',v.MaViTri,5) AS pN
        FROM dbo.ViTriSach v
        WHERE v.MaViTri LIKE N''T[0-9][0-9]-%-D[0-9][0-9]-K[0-9][0-9]-N[0-9][0-9]''
    ), Parsed AS
    (
        SELECT Id,MaViTri,pD,pK,pN,
               TRY_CONVERT(TINYINT,SUBSTRING(MaViTri,2,2)) AS TangMoi,
               CASE WHEN pD>5 THEN SUBSTRING(MaViTri,5,pD-5) END AS KhuMoi,
               TRY_CONVERT(TINYINT,CASE WHEN pD>0 THEN SUBSTRING(MaViTri,pD+2,2) END) AS DayMoi,
               TRY_CONVERT(TINYINT,CASE WHEN pK>0 THEN SUBSTRING(MaViTri,pK+2,2) END) AS KeMoi,
               TRY_CONVERT(TINYINT,CASE WHEN pN>0 THEN SUBSTRING(MaViTri,pN+2,2) END) AS NganMoi
        FROM P
    )
    UPDATE v
       SET KhuVuc=p.KhuMoi,TangSo=p.TangMoi,DayKe=p.DayMoi,SoKe=p.KeMoi,SoNgan=p.NganMoi,DaChuanHoa=1
    FROM dbo.ViTriSach v
    JOIN Parsed p ON p.Id=v.Id
    WHERE p.TangMoi BETWEEN 1 AND 20
      AND p.DayMoi BETWEEN 1 AND 99
      AND p.KeMoi BETWEEN 1 AND 99
      AND p.NganMoi BETWEEN 1 AND 99
      AND NULLIF(LTRIM(RTRIM(p.KhuMoi)),N'''') IS NOT NULL;

    /* Legacy chưa đủ cấu trúc cố ý giữ DaChuanHoa=0 và toàn bộ FK hiện có. */
    UPDATE dbo.ViTriSach
       SET DaChuanHoa=0
    WHERE DaChuanHoa=1
      AND (KhuVuc IS NULL OR TangSo IS NULL OR DayKe IS NULL OR SoKe IS NULL OR SoNgan IS NULL);

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''CK_ViTriSach_TangSo'')
        ALTER TABLE dbo.ViTriSach WITH CHECK ADD CONSTRAINT CK_ViTriSach_TangSo CHECK (TangSo IS NULL OR TangSo BETWEEN 1 AND 20);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''CK_ViTriSach_DayKe'')
        ALTER TABLE dbo.ViTriSach WITH CHECK ADD CONSTRAINT CK_ViTriSach_DayKe CHECK (DayKe IS NULL OR DayKe BETWEEN 1 AND 99);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''CK_ViTriSach_SoKe'')
        ALTER TABLE dbo.ViTriSach WITH CHECK ADD CONSTRAINT CK_ViTriSach_SoKe CHECK (SoKe IS NULL OR SoKe BETWEEN 1 AND 99);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''CK_ViTriSach_SoNgan'')
        ALTER TABLE dbo.ViTriSach WITH CHECK ADD CONSTRAINT CK_ViTriSach_SoNgan CHECK (SoNgan IS NULL OR SoNgan BETWEEN 1 AND 99);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''CK_ViTriSach_ChuanHoa'')
        ALTER TABLE dbo.ViTriSach WITH CHECK ADD CONSTRAINT CK_ViTriSach_ChuanHoa CHECK (DaChuanHoa=0 OR (KhuVuc IS NOT NULL AND TangSo IS NOT NULL AND DayKe IS NOT NULL AND SoKe IS NOT NULL AND SoNgan IS NOT NULL));

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''UX_ViTriSach_CauTruc'')
        CREATE UNIQUE INDEX UX_ViTriSach_CauTruc ON dbo.ViTriSach(KhuVuc,TangSo,DayKe,SoKe,SoNgan) WHERE DaChuanHoa=1;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N''dbo.ViTriSach'') AND name=N''IX_ViTriSach_TrangThai_Tang'')
        CREATE INDEX IX_ViTriSach_TrangThai_Tang ON dbo.ViTriSach(TrangThai,TangSo);
    ';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

/* Kiểm tra sau nâng cấp: các record DaChuanHoa=0 cần admin mở module Kệ sách và chuẩn hóa thủ công. */
    EXEC sys.sp_executesql N'
SELECT Id,MaViTri,TenViTri,Tang,Ke,KhuVuc,TangSo,DayKe,SoKe,SoNgan,TrangThai,DaChuanHoa,
       (SELECT COUNT(*) FROM dbo.BanSach b WHERE b.ViTriSachId=v.Id) AS SoBanSach
FROM dbo.ViTriSach v
ORDER BY DaChuanHoa,Id;
    ';

-- @migration supplier_master_catalog
-- 05. Tạo danh mục nhà cung cấp và điền liên kết từ tên đã lưu trên phiếu nhập.

-- Safe/idempotent supplier master migration. Executed with a transaction owned by the upgrader.
IF OBJECT_ID(N'dbo.NhaCungCap', N'U') IS NULL
BEGIN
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
END;
IF COL_LENGTH('dbo.PhieuNhapSach', 'NhaCungCapId') IS NULL
    EXEC(N'ALTER TABLE dbo.PhieuNhapSach ADD NhaCungCapId INT NULL');
GO
-- All new names are drawn exclusively from legacy text. Only trim + case are merged.
-- QUOTED COLLATION ensures case-insensitive distinct independently of database collation.
DECLARE @name NVARCHAR(200), @next BIGINT;
SELECT @next = ISNULL(MAX(TRY_CONVERT(BIGINT, SUBSTRING(MaNhaCungCap,4,27))),0)
FROM dbo.NhaCungCap WITH (UPDLOCK,HOLDLOCK)
WHERE MaNhaCungCap LIKE N'NCC[0-9]%';
DECLARE supplier_cursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT MIN(LTRIM(RTRIM(NhaCungCap)) COLLATE Latin1_General_100_CI_AS)
    FROM dbo.PhieuNhapSach
    WHERE NhaCungCap IS NOT NULL AND LTRIM(RTRIM(NhaCungCap)) <> N''
    GROUP BY LTRIM(RTRIM(NhaCungCap)) COLLATE Latin1_General_100_CI_AS;
OPEN supplier_cursor;
FETCH NEXT FROM supplier_cursor INTO @name;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.NhaCungCap WITH (UPDLOCK,HOLDLOCK)
                   WHERE TenNhaCungCap = @name COLLATE Latin1_General_100_CI_AS)
    BEGIN
        SET @next = @next + 1;
        INSERT dbo.NhaCungCap(MaNhaCungCap,TenNhaCungCap)
        VALUES(N'NCC'+RIGHT(N'000000'+CONVERT(NVARCHAR(20),@next),6),@name);
    END;
    FETCH NEXT FROM supplier_cursor INTO @name;
END;
CLOSE supplier_cursor;
DEALLOCATE supplier_cursor;

UPDATE pn SET NhaCungCapId=n.Id
FROM dbo.PhieuNhapSach pn WITH (UPDLOCK,HOLDLOCK)
JOIN dbo.NhaCungCap n ON n.TenNhaCungCap = LTRIM(RTRIM(pn.NhaCungCap)) COLLATE Latin1_General_100_CI_AS
WHERE pn.NhaCungCapId IS NULL AND NULLIF(LTRIM(RTRIM(pn.NhaCungCap)),N'') IS NOT NULL;
IF EXISTS(SELECT 1 FROM dbo.PhieuNhapSach
          WHERE NULLIF(LTRIM(RTRIM(NhaCungCap)),N'') IS NOT NULL AND NhaCungCapId IS NULL)
    THROW 51010, N'Không thể liên kết hết Nhà cung cấp cũ; migration đã rollback.', 1;
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PhieuNhapSach_NhaCungCap')
    ALTER TABLE dbo.PhieuNhapSach WITH CHECK
    ADD CONSTRAINT FK_PhieuNhapSach_NhaCungCap FOREIGN KEY(NhaCungCapId) REFERENCES dbo.NhaCungCap(Id);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PhieuNhapSach_NhaCungCapId' AND object_id=OBJECT_ID('dbo.PhieuNhapSach'))
    CREATE INDEX IX_PhieuNhapSach_NhaCungCapId ON dbo.PhieuNhapSach(NhaCungCapId);
GO

-- @migration policy_additions_2026
-- 06. Bổ sung bốn mã quy định còn thiếu, giữ nguyên giá trị đã cấu hình.

-- Chỉ INSERT các mã cấu hình mới; không reset các giá trị thư viện đang sử dụng.
IF OBJECT_ID(N'dbo.QuyDinhThuVien',N'U') IS NOT NULL
BEGIN
  IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'SO_GIO_CHINH_SUA_PHIEU_MUON')
    INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'SO_GIO_CHINH_SUA_PHIEU_MUON',N'24',N'Giới hạn số giờ sửa phiếu sau khi lập, ngoài các điều kiện khóa nghiệp vụ.',N'INT');
  IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'SO_NGAY_CANH_BAO_SAP_DEN_HAN')
    INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'SO_NGAY_CANH_BAO_SAP_DEN_HAN',N'3',N'Số ngày trước hạn trả để đánh dấu sắp đến hạn.',N'INT');
  IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'TY_LE_BOI_THUONG_HU_HONG_NANG')
    INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'TY_LE_BOI_THUONG_HU_HONG_NANG',N'100',N'Tỷ lệ % bồi thường hư hỏng nặng trên giá nhập bản sách.',N'INT');
  IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'TY_LE_BOI_THUONG_MAT_SACH')
    INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'TY_LE_BOI_THUONG_MAT_SACH',N'100',N'Tỷ lệ % bồi thường khi mất sách trên giá nhập bản sách.',N'INT');
END;

-- @migration receipt_edit_window_72h
-- 07. Bổ sung thời điểm tạo và hạn sửa phiếu nhập theo UTC.

-- Bổ sung hạn chỉnh sửa phiếu nhập. Không backfill ngày giờ cho phiếu lịch sử.
-- UTC được ghi tại transaction INSERT của ứng dụng.
IF OBJECT_ID(N'dbo.PhieuNhapSach',N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.PhieuNhapSach', 'ThoiDiemTao') IS NULL
        ALTER TABLE dbo.PhieuNhapSach ADD ThoiDiemTao DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.PhieuNhapSach', 'HanChinhSuaDen') IS NULL
        ALTER TABLE dbo.PhieuNhapSach ADD HanChinhSuaDen DATETIME2(7) NULL;
END;
GO
IF OBJECT_ID(N'dbo.QuyDinhThuVien',N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS(SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK)
                  WHERE MaQuyDinh=N'SO_GIO_CHINH_SUA_PHIEU_NHAP')
        INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu)
        VALUES(N'SO_GIO_CHINH_SUA_PHIEU_NHAP',N'72',
               N'Số giờ được sửa phiếu nhập kể từ thời điểm tạo, hạn lưu riêng theo mỗi phiếu.',N'INT');
END;
GO

-- @migration keyword_soft_status_2026
-- 08. Bổ sung trạng thái từ khóa, giữ nguyên liên kết với đầu sách.

/* Bổ sung trạng thái mềm cho từ khóa; không xóa các liên kết đã có.
   Các bản ghi cũ được giữ ở trạng thái đang sử dụng. Chạy lại an toàn. */
IF OBJECT_ID(N'dbo.TuKhoa', N'U') IS NULL
    THROW 50170, N'Không tìm thấy bảng dbo.TuKhoa để nâng cấp.', 1;
GO
IF COL_LENGTH(N'dbo.TuKhoa', N'TrangThai') IS NULL
BEGIN
    ALTER TABLE dbo.TuKhoa ADD TrangThai BIT NOT NULL
        CONSTRAINT DF_TuKhoa_TrangThai DEFAULT (1) WITH VALUES;
END;
GO

-- @migration profile_avatar_binary
-- 09. Bổ sung cột lưu ảnh đại diện tài khoản.

IF COL_LENGTH(N'dbo.NguoiDung', N'AnhDaiDien') IS NULL
BEGIN
    ALTER TABLE dbo.NguoiDung ADD AnhDaiDien VARBINARY(MAX) NULL;
END;
GO

-- @migration account_status_history
-- Lý do khóa được ghi trong cùng transaction với trạng thái tài khoản.
IF OBJECT_ID(N'dbo.LichSuTrangThaiTaiKhoan', N'U') IS NULL
BEGIN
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
END;
GO
