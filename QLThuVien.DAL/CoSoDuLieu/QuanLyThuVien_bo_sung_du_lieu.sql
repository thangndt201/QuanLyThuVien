-- Chạy thủ công trên database đã có dữ liệu. Ba tham số dưới đây xác định đúng đích và ngày chấm.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 30000;

DECLARE @DatabaseDich sysname=N'QuanLyThuVien_DB';
DECLARE @InstanceDich sysname=N'iamducthang-NI5\SQLEXPRESS';
DECLARE @BSNgayCham date=DATEFROMPARTS(2026,11,18);

IF DB_NAME()<>@DatabaseDich OR ISNULL(CONVERT(sysname,SERVERPROPERTY('ServerName')),N'')<>@InstanceDich
    THROW 51010,N'Sai database hoặc instance. Đối chiếu với cấu hình chạy trước khi thay đổi tham số đầu file.',1;
IF COL_LENGTH(N'dbo.PhieuNhapSach',N'NhaCungCapId') IS NULL
    OR COL_LENGTH(N'dbo.KhoanPhat',N'LaMienLegacy') IS NULL
    OR OBJECT_ID(N'dbo.LichSuTheDocGia',N'U') IS NULL
    OR OBJECT_ID(N'dbo.LichSuTrangThaiBanSach',N'U') IS NULL
    OR NOT EXISTS(SELECT 1 FROM dbo.DauSach)
    OR NOT EXISTS(SELECT 1 FROM dbo.DocGia)
    THROW 51011,N'Cần database đồ án có schema hiện hành và dữ liệu nghiệp vụ.',1;
IF @@TRANCOUNT<>0 THROW 51019,N'Chạy file trong một kết nối riêng chưa mở transaction.',1;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @BSLock int;
    EXEC @BSLock=sys.sp_getapplock @Resource=N'QLThuVien.BoSungDuLieu',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=30000;
    IF @BSLock<0 THROW 51020,N'Có phiên khác đang bổ sung dữ liệu.',1;

    DECLARE @BSHienTai datetime2=SYSDATETIME(),@BSHomNay date;
    SET @BSHomNay=CONVERT(date,@BSHienTai);
    DECLARE @BSNguoiThucHien int;
    SELECT TOP (1) @BSNguoiThucHien=nd.Id
    FROM dbo.NguoiDung nd
    JOIN dbo.NguoiDung_VaiTro nv ON nv.NguoiDungId=nd.Id
    JOIN dbo.VaiTro v ON v.Id=nv.VaiTroId
    WHERE nd.TrangThai=1 AND v.TrangThai=1 AND v.TenVaiTro IN (N'NHANVIEN_MUONTRA',N'ADMIN')
    ORDER BY CASE WHEN v.TenVaiTro=N'NHANVIEN_MUONTRA' THEN 0 ELSE 1 END,nd.Id;

    -- Chỉ cấp thẻ cho hồ sơ hoạt động chưa có thẻ. Dùng Id thực vừa cấp như DocGiaDAL.
    DECLARE @BSTheMoi table(TheId int PRIMARY KEY, DocGiaId int NOT NULL);
    INSERT dbo.TheDocGia(DocGiaId,SoThe,NgayCap,NgayHetHan,TrangThai,NguoiCapId)
    OUTPUT inserted.Id,inserted.DocGiaId INTO @BSTheMoi
    SELECT d.Id,N'TMP'+CONVERT(nvarchar(36),NEWID()),@BSHomNay,DATEADD(year,1,@BSHomNay),1,@BSNguoiThucHien
    FROM dbo.DocGia d WITH (UPDLOCK,HOLDLOCK)
    WHERE d.TrangThai=1 AND NOT EXISTS
        (SELECT 1 FROM dbo.TheDocGia t WITH (UPDLOCK,HOLDLOCK) WHERE t.DocGiaId=d.Id);

    UPDATE t SET SoThe=N'THE'+CASE WHEN t.Id<10000 THEN RIGHT(N'0000'+CONVERT(nvarchar(10),t.Id),4)
                                   ELSE CONVERT(nvarchar(10),t.Id) END
    FROM dbo.TheDocGia t JOIN @BSTheMoi x ON x.TheId=t.Id;

    INSERT dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,NgayHetHanMoi,TrangThaiMoi,LyDo,NguoiThucHienId,ThoiGianThucHien)
    SELECT t.Id,1,t.NgayHetHan,1,N'Cấp thẻ thư viện lần đầu',@BSNguoiThucHien,@BSHienTai
    FROM dbo.TheDocGia t JOIN @BSTheMoi x ON x.TheId=t.Id;

    -- Sửa đúng ca khởi tạo PM000010 đã biết: ngày mượn cũ đứng trước cả ngày nhập hoặc cấp thẻ.
    -- Giữ khoảng mượn 14 ngày, trả trễ 1 ngày và giờ đã ghi. Chỉ dời bộ ngày nếu ba dòng gốc vẫn khớp.
    DECLARE @BSSuaMoc int=0, @BSPM10 int, @BSPT05 int, @BSCT10 int, @BSBS40 int,
            @BSNgayMuonCu datetime2,@BSNgayTraCu datetime2,@BSSanSangTu date,@BSDoDoi int;
    SELECT @BSPM10=p.Id,@BSPT05=pt.Id,@BSCT10=c.Id,@BSBS40=b.Id,
           @BSNgayMuonCu=p.NgayMuon,@BSNgayTraCu=pt.NgayTra,
           @BSSanSangTu=CASE WHEN t.NgayCap>b.NgayNhap THEN t.NgayCap ELSE b.NgayNhap END
    FROM dbo.PhieuMuon p WITH (UPDLOCK,HOLDLOCK)
    JOIN dbo.TheDocGia t ON t.Id=p.TheDocGiaId
    JOIN dbo.DocGia d ON d.Id=t.DocGiaId
    JOIN dbo.ChiTietPhieuMuon c ON c.PhieuMuonId=p.Id
    JOIN dbo.BanSach b ON b.Id=c.BanSachId
    JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=c.Id
    JOIN dbo.PhieuTra pt ON pt.Id=tr.PhieuTraId AND pt.PhieuMuonId=p.Id
    WHERE p.MaPhieuMuon=N'PM000010' AND pt.MaPhieuTra=N'PT000005'
      AND d.MaDocGia=N'DG000009' AND b.MaBanSach=N'BS000040'
      AND p.TrangThai=2 AND c.SoLanGiaHan=0 AND tr.TinhTrangKhiTra=1
      AND p.GhiChu=N'Mượn HTML and CSS.' AND pt.GhiChu=N'Trả trễ một ngày.'
      AND (CONVERT(date,p.NgayMuon)<b.NgayNhap OR CONVERT(date,p.NgayMuon)<t.NgayCap)
      AND DATEDIFF(day,p.NgayMuon,c.HanTra)=14 AND DATEDIFF(day,c.HanTra,pt.NgayTra)=1
      AND DATEADD(day,15,CASE WHEN t.NgayCap>b.NgayNhap THEN t.NgayCap ELSE b.NgayNhap END)<=t.NgayHetHan
      AND (SELECT COUNT(*) FROM dbo.ChiTietPhieuMuon z WHERE z.PhieuMuonId=p.Id)=1
      AND (SELECT COUNT(*) FROM dbo.ChiTietPhieuTra z WHERE z.PhieuTraId=pt.Id)=1
      AND NOT EXISTS(SELECT 1 FROM dbo.KhoanPhat z WHERE z.PhieuMuonId=p.Id OR z.ChiTietPhieuMuonId=c.Id OR z.ChiTietPhieuTraId=tr.Id)
      AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuMuon z WHERE z.BanSachId=b.Id AND z.Id<>c.Id)
      AND NOT EXISTS(SELECT 1 FROM dbo.LichSuTrangThaiBanSach z WHERE z.BanSachId=b.Id);

    IF @BSPM10 IS NOT NULL
    BEGIN
        SET @BSDoDoi=DATEDIFF(day,@BSNgayMuonCu,@BSSanSangTu);
        IF DATEADD(day,@BSDoDoi,@BSNgayTraCu)<=@BSHienTai
        BEGIN
            UPDATE dbo.PhieuMuon SET NgayMuon=DATEADD(day,@BSDoDoi,NgayMuon) WHERE Id=@BSPM10;
            UPDATE dbo.ChiTietPhieuMuon SET HanTra=DATEADD(day,@BSDoDoi,HanTra) WHERE Id=@BSCT10;
            UPDATE dbo.PhieuTra SET NgayTra=DATEADD(day,@BSDoDoi,NgayTra) WHERE Id=@BSPT05;
            SET @BSSuaMoc=1;
        END;
    END;

    DECLARE @BSSoNgayMuon int, @BSCanhBao int, @BSGioiHan int;
    SELECT @BSSoNgayMuon=TRY_CONVERT(int,GiaTri) FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N'SO_NGAY_MUON_MAC_DINH';
    SELECT @BSCanhBao=TRY_CONVERT(int,GiaTri) FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N'SO_NGAY_CANH_BAO_SAP_DEN_HAN';
    SELECT @BSGioiHan=TRY_CONVERT(int,GiaTri) FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N'SO_SACH_MUON_TOI_DA';
    IF @BSSoNgayMuon IS NULL OR @BSSoNgayMuon NOT BETWEEN 1 AND 365 OR @BSCanhBao IS NULL OR @BSCanhBao NOT BETWEEN 0 AND 30
       OR @BSGioiHan IS NULL OR @BSGioiHan NOT BETWEEN 1 AND 100
        THROW 51012,N'Quy định mượn hoặc ngưỡng cảnh báo không hợp lệ.',1;

    DECLARE @BSNhom table(Nhom tinyint PRIMARY KEY, SoPhieuHienCo int NOT NULL DEFAULT 0, MucTieu int NOT NULL, HanMoi date NOT NULL);
    DECLARE @BSGioiHanCanhBao date=DATEADD(day,@BSCanhBao,@BSNgayCham);
    DECLARE @BSHanConHan date=DATEADD(day,@BSSoNgayMuon,@BSHomNay);
    DECLARE @BSHanSapDen date=DATEADD(day,@BSCanhBao,@BSHomNay);
    IF @BSHanSapDen<@BSNgayCham SET @BSHanSapDen=@BSGioiHanCanhBao;
    IF @BSHanSapDen>@BSHanConHan SET @BSHanSapDen=@BSHanConHan;

    -- 1 còn hạn, 2 sắp đến hạn, 3 quá hạn. Mỗi phiếu phân nhóm theo hạn gần nhất của bản chưa trả.
    INSERT @BSNhom(Nhom,MucTieu,HanMoi)
    VALUES(1,3,@BSHanConHan),(2,2,@BSHanSapDen),(3,1,DATEADD(day,-1,@BSHomNay));

    DECLARE @BSPhieuHienCo table(Id int PRIMARY KEY, Nhom tinyint, SoBan int);
    INSERT @BSPhieuHienCo
    SELECT pm.Id,CASE WHEN MIN(ct.HanTra)<@BSNgayCham THEN 3 WHEN MIN(ct.HanTra)<=@BSGioiHanCanhBao THEN 2 ELSE 1 END,COUNT(*)
    FROM dbo.PhieuMuon pm
    JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id
    WHERE pm.TrangThai=1 AND pm.NgayMuon<DATEADD(day,1,@BSNgayCham)
      AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra tr WHERE tr.ChiTietPhieuMuonId=ct.Id)
    GROUP BY pm.Id;

    UPDATE n SET SoPhieuHienCo=(SELECT COUNT(*) FROM @BSPhieuHienCo p WHERE p.Nhom=n.Nhom) FROM @BSNhom n;
    DECLARE @BSCapPhieuNhieuBan bit=CASE WHEN @BSGioiHan>=2 AND NOT EXISTS
        (SELECT 1 FROM @BSPhieuHienCo WHERE Nhom=1 AND SoBan>=2) THEN 1 ELSE 0 END;
    UPDATE @BSNhom SET MucTieu=SoPhieuHienCo+1 WHERE Nhom=1 AND SoPhieuHienCo>=MucTieu AND @BSCapPhieuNhieuBan=1;

    DECLARE @BSPhieuMoi table(Id int PRIMARY KEY, TheId int NOT NULL, MaPhieu nvarchar(50) NOT NULL, Nhom tinyint NOT NULL, Han date NOT NULL, SoBan int NOT NULL);
    DECLARE @BSBanChon table(Id int PRIMARY KEY);
    DECLARE @BSNhomHienTai tinyint, @BSHan date, @BSNgayMuon date, @BSTheId int, @BSPhieuId int,
            @BSMaPhieu nvarchar(50), @BSSoBan int, @BSMaLock int, @BSPhanDuoi int=0;

    -- Khi chạy lại sau ngày chấm đã đặt, chỉ xử lý các phần dữ liệu độc lập với ngày.
    WHILE @BSNgayCham>=@BSHomNay AND EXISTS(SELECT 1 FROM @BSNhom WHERE SoPhieuHienCo<MucTieu)
    BEGIN
        SELECT TOP (1) @BSNhomHienTai=Nhom,@BSHan=HanMoi
        FROM @BSNhom WHERE SoPhieuHienCo<MucTieu ORDER BY Nhom;
        SET @BSNgayMuon=DATEADD(day,-@BSSoNgayMuon,@BSHan);
        IF @BSNgayMuon>@BSHomNay OR (@BSNhomHienTai=1 AND @BSHan<=@BSGioiHanCanhBao)
           OR (@BSNhomHienTai=2 AND @BSHan<@BSNgayCham)
            THROW 51013,N'Không thể cân hạn trả theo quy định hiện hành. Hãy chọn ngày chấm gần hơn hoặc chạy script sát ngày chấm.',1;

        SET @BSSoBan=CASE WHEN @BSNhomHienTai=1 AND @BSCapPhieuNhieuBan=1 THEN 2 ELSE 1 END;
        SET @BSTheId=NULL;
        SELECT TOP (1) @BSTheId=t.Id
        FROM dbo.TheDocGia t WITH (UPDLOCK,HOLDLOCK)
        JOIN dbo.DocGia d WITH (HOLDLOCK) ON d.Id=t.DocGiaId
        CROSS APPLY
        (
            SELECT COUNT(*) SoBan
            FROM dbo.PhieuMuon p
            JOIN dbo.ChiTietPhieuMuon c ON c.PhieuMuonId=p.Id
            LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=c.Id
            LEFT JOIN dbo.PhieuTra pt ON pt.Id=tr.PhieuTraId
            WHERE p.TheDocGiaId=t.Id AND (tr.Id IS NULL OR pt.NgayTra>=@BSNgayMuon)
        ) total
        WHERE d.TrangThai=1 AND t.TrangThai=1 AND t.NgayCap<=@BSNgayMuon
          AND t.NgayHetHan>=@BSNgayCham AND total.SoBan+@BSSoBan<=@BSGioiHan
          AND NOT EXISTS(SELECT 1 FROM dbo.KhoanPhat k WITH (HOLDLOCK) WHERE k.DocGiaId=d.Id AND k.TrangThai=1)
          AND NOT EXISTS(SELECT 1 FROM @BSPhieuMoi x WHERE x.TheId=t.Id)
        ORDER BY total.SoBan,t.Id;
        IF @BSTheId IS NULL THROW 51014,N'Không đủ thẻ hợp lệ để bổ sung phiếu mượn.',1;
        DECLARE @BSLockThe nvarchar(255)=N'QLThuVien.Card.'+CONVERT(nvarchar(20),@BSTheId);
        EXEC @BSMaLock=sys.sp_getapplock @Resource=@BSLockThe,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
        IF @BSMaLock<0 THROW 51015,N'Thẻ đang được xử lý. Hãy chạy lại khi màn Mượn–Trả đã đóng.',1;

        DELETE FROM @BSBanChon;
        INSERT @BSBanChon(Id)
        SELECT TOP (@BSSoBan) b.Id
        FROM dbo.BanSach b WITH (UPDLOCK,HOLDLOCK)
        JOIN dbo.DauSach s WITH (HOLDLOCK) ON s.Id=b.DauSachId
        JOIN dbo.ViTriSach v WITH (HOLDLOCK) ON v.Id=b.ViTriSachId
        WHERE b.TrangThai=1 AND s.TrangThai=1 AND v.TrangThai=1 AND v.DaChuanHoa=1 AND v.ChoMuonVe=1
          AND b.NgayNhap<=@BSNgayMuon
          AND N' '+ISNULL(b.TinhTrang,N'')+N' ' COLLATE Latin1_General_100_CI_AI NOT LIKE N'% hong %'
          AND N' '+ISNULL(b.TinhTrang,N'')+N' ' COLLATE Latin1_General_100_CI_AI NOT LIKE N'% mat %'
          AND N' '+ISNULL(b.TinhTrang,N'')+N' ' COLLATE Latin1_General_100_CI_AI NOT LIKE N'% huy %'
          AND NOT EXISTS
          (
              SELECT 1 FROM dbo.ChiTietPhieuMuon c WITH (UPDLOCK,HOLDLOCK)
              LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=c.Id
              LEFT JOIN dbo.PhieuTra pt ON pt.Id=tr.PhieuTraId
              WHERE c.BanSachId=b.Id AND (tr.Id IS NULL OR pt.NgayTra>=@BSNgayMuon)
          )
          AND NOT EXISTS
              (SELECT 1 FROM dbo.LichSuTrangThaiBanSach h WHERE h.BanSachId=b.Id AND h.NgayThayDoi>=@BSNgayMuon)
        ORDER BY b.Id;
        IF (SELECT COUNT(*) FROM @BSBanChon)<>@BSSoBan THROW 51016,N'Không đủ bản sách phù hợp với ngày mượn và tình trạng kho.',1;

        SET @BSPhanDuoi+=1;
        SET @BSMaPhieu=N'PM'+CONVERT(char(8),@BSHienTai,112)+REPLACE(CONVERT(char(8),@BSHienTai,108),':','')
                       +RIGHT('000'+CONVERT(varchar(3),DATEPART(millisecond,@BSHienTai)),3)
                       +RIGHT('00'+CONVERT(varchar(2),@BSPhanDuoi),2);
        DECLARE @BSThoiDiemMuon datetime2=CASE WHEN @BSNgayMuon=@BSHomNay THEN @BSHienTai ELSE DATEADD(hour,9,CONVERT(datetime2,@BSNgayMuon)) END;
        INSERT dbo.PhieuMuon(MaPhieuMuon,TheDocGiaId,NgayMuon,TrangThai,NguoiTaoId)
        VALUES(@BSMaPhieu,@BSTheId,@BSThoiDiemMuon,1,@BSNguoiThucHien);
        SET @BSPhieuId=CONVERT(int,SCOPE_IDENTITY());

        INSERT dbo.ChiTietPhieuMuon(PhieuMuonId,BanSachId,HanTra,SoLanGiaHan)
        SELECT @BSPhieuId,Id,@BSHan,0 FROM @BSBanChon;

        UPDATE b SET TrangThai=2 FROM dbo.BanSach b JOIN @BSBanChon x ON x.Id=b.Id WHERE b.TrangThai=1;
        IF @@ROWCOUNT<>@BSSoBan THROW 51017,N'Trạng thái bản sách đã thay đổi, hãy chạy lại.',1;
        INSERT dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NgayThayDoi,NguoiThucHienId)
        SELECT Id,1,2,N'Mượn sách',N'Phiếu mượn '+@BSMaPhieu,@BSThoiDiemMuon,@BSNguoiThucHien FROM @BSBanChon;
        INSERT @BSPhieuMoi VALUES(@BSPhieuId,@BSTheId,@BSMaPhieu,@BSNhomHienTai,@BSHan,@BSSoBan);
        IF @BSNhomHienTai=1 SET @BSCapPhieuNhieuBan=0;
        UPDATE @BSNhom SET SoPhieuHienCo+=1 WHERE Nhom=@BSNhomHienTai;
    END;

    IF EXISTS
    (
        SELECT 1 FROM dbo.ChiTietPhieuMuon c
        JOIN dbo.BanSach b ON b.Id=c.BanSachId
        WHERE NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra t WHERE t.ChiTietPhieuMuonId=c.Id)
        GROUP BY c.BanSachId,b.TrangThai HAVING COUNT(*)>1 OR b.TrangThai<>2
    ) OR EXISTS
    (
        SELECT 1 FROM dbo.BanSach b WHERE b.TrangThai=2 AND NOT EXISTS
        (
            SELECT 1 FROM dbo.ChiTietPhieuMuon c WHERE c.BanSachId=b.Id
            AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra t WHERE t.ChiTietPhieuMuonId=c.Id)
        )
    )
        THROW 51018,N'Phát hiện bản sách có lượt mượn trùng hoặc trạng thái kho không khớp; đã hoàn tác.',1;

    DECLARE @BSTieuSu table(Ten nvarchar(150) PRIMARY KEY, TieuSu nvarchar(500) NOT NULL);
    -- https://www.ynharari.com/about/
    INSERT @BSTieuSu VALUES(N'Yuval Noah Harari',N'Nhà sử học người Israel, có bằng tiến sĩ lịch sử tại Đại học Oxford. Ông viết Sapiens, Homo Deus và 21 bài học cho thế kỷ 21.');
    -- https://www.viktorfrankl.org/biography.html
    INSERT @BSTieuSu VALUES(N'Viktor E. Frankl',N'Bác sĩ thần kinh và tâm thần người Áo, sáng lập liệu pháp ý nghĩa (logotherapy). Ông là tác giả Đi tìm lẽ sống, tác phẩm gắn với trải nghiệm sống sót qua các trại tập trung của Đức Quốc xã.');
    -- https://www.hawking.org.uk/biography
    INSERT @BSTieuSu VALUES(N'Stephen Hawking',N'Nhà vật lý lý thuyết người Anh, nghiên cứu vũ trụ học và lỗ đen tại Đại học Cambridge. Cuốn Lược sử thời gian giúp độc giả phổ thông tiếp cận những vấn đề lớn của vật lý.');
    -- https://www.nobelprize.org/prizes/economic-sciences/2002/kahneman/facts/
    INSERT @BSTieuSu VALUES(N'Daniel Kahneman',N'Nhà tâm lý học nhận Giải thưởng Khoa học Kinh tế năm 2002. Công trình của ông làm rõ cách con người phán đoán và ra quyết định trong điều kiện bất định.');
    -- https://barbaraoakley.com/about-me/
    INSERT @BSTieuSu VALUES(N'Barbara Oakley',N'Giáo sư kỹ thuật tại Đại học Oakland, nghiên cứu cách con người học tập. Bà viết A Mind for Numbers và đồng phát triển khóa học Learning How to Learn.');
    -- https://psychology.stanford.edu/people/carol-dweck
    INSERT @BSTieuSu VALUES(N'Carol S. Dweck',N'Nhà tâm lý học tại Đại học Stanford. Bà nghiên cứu niềm tin về khả năng của bản thân, động lực và thành tích, trong đó có khái niệm tư duy phát triển.');
    -- https://www2.eecs.berkeley.edu/Faculty/Homepages/russell.html
    INSERT @BSTieuSu VALUES(N'Stuart Russell',N'Nhà khoa học máy tính tại Đại học California, Berkeley. Ông nghiên cứu trí tuệ nhân tạo và viết Artificial Intelligence: A Modern Approach cùng Peter Norvig.');
    -- https://www.norvig.com/bio.html
    INSERT @BSTieuSu VALUES(N'Peter Norvig',N'Nhà khoa học máy tính từng phụ trách nghiên cứu tại Google. Ông cùng Stuart Russell viết giáo trình Artificial Intelligence: A Modern Approach.');
    -- https://jamesclear.com/about
    INSERT @BSTieuSu VALUES(N'James Clear',N'Tác giả Atomic Habits. Ông viết về quá trình hình thành thói quen và cách thay đổi hành vi qua những điều chỉnh nhỏ trong sinh hoạt hằng ngày.');
    UPDATE a SET TieuSu=x.TieuSu
    FROM dbo.TacGia a JOIN @BSTieuSu x ON x.Ten=a.TenTacGia
    WHERE NULLIF(LTRIM(RTRIM(a.TieuSu)),N'') IS NULL
      AND EXISTS(SELECT 1 FROM dbo.DauSach_TacGia l WHERE l.TacGiaId=a.Id);
    DECLARE @BSSoTacGia int=@@ROWCOUNT;

    DECLARE @BSLienHeNxb table(Ten nvarchar(200) PRIMARY KEY, DiaChi nvarchar(300), DienThoai nvarchar(20), Email nvarchar(100));
    -- https://www.informit.com/about/help.aspx | https://www.informit.com/about/legal.aspx
    INSERT @BSLienHeNxb VALUES
        (N'Prentice Hall',N'221 River Street, Hoboken, NJ 07030, USA',N'+1-800-922-0579',N'customer-service@informit.com'),
        (N'Addison-Wesley Professional',N'221 River Street, Hoboken, NJ 07030, USA',N'+1-800-922-0579',N'customer-service@informit.com'),
        (N'Pearson',N'221 River Street, Hoboken, NJ 07030, USA',N'+1-800-922-0579',N'customer-service@informit.com');
    -- https://www.oreilly.com/about/contact
    INSERT @BSLienHeNxb VALUES
        (N'O''Reilly Media',N'141 Stony Circle, Suite 195, Santa Rosa, CA 95401, USA',N'+1-707-827-7000',N'support@oreilly.com');
    -- https://www.manning.com/contact
    INSERT @BSLienHeNxb VALUES
        (N'Manning Publications',N'20 Baldwin Road, PO Box 761, Shelter Island, NY 11964, USA',NULL,N'support@manning.com');
    -- https://nostarch.com/contactus/
    INSERT @BSLienHeNxb VALUES
        (N'No Starch Press',N'329 Primrose Road, #42, Burlingame, CA 94010-4093, USA',N'+1-415-863-9900',N'info@nostarch.com');
    -- https://mitpress.mit.edu/contact-us/ | https://mitpress.mit.edu/how-order/
    INSERT @BSLienHeNxb VALUES
        (N'MIT Press',N'255 Main Street, 9th Floor, Cambridge, MA 02142, USA',N'+1-617-253-5646',N'mitpress_sales@mit.edu');
    -- https://www.wiley.com/en-us/about-us/global-locations/ | https://onlinelibrary.wiley.com/page/book/10.1002/9781118786093/homepage/order-print
    INSERT @BSLienHeNxb VALUES
        (N'Wiley',N'111 River Street, Hoboken, NJ 07030-5774, USA',N'+1-877-762-2974',NULL);
    -- https://www.microsoftpressstore.com/about/support | https://www.microsoftpressstore.com/about/legal | https://www.informit.com/about/help.aspx
    INSERT @BSLienHeNxb VALUES
        (N'Microsoft Press',N'Pearson Education, 221 River Street, Hoboken, NJ 07030, USA',N'+1-800-922-0579',N'microsoftpresscs@pearson.com');
    -- https://global.penguinrandomhouse.com/offices/ | https://permissions.penguinrandomhouse.com/imprints.php
    INSERT @BSLienHeNxb VALUES
        (N'Avery',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Ballantine Books',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Bantam',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Broadway Books',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Crown Business',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Dutton Books',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Pamela Dorman Books/Viking',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Penguin',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Penguin Books',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Signet Classics',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Tarcher',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'The Crown Publishing Group',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com'),
        (N'Vintage',N'1745 Broadway, New York, NY 10019, USA',N'+1-212-782-9000',N'penguinrandomhouse@penguinrandomhouse.com');
    -- https://www.beacon.org/Assets/ClientPages/CustomerService.aspx | https://stacymitchell.com/front-page/ | https://www.bbb.org/us/ma/boston/profile/publishers-book/beacon-press-0021-19092
    INSERT @BSLienHeNxb VALUES
        (N'Beacon Press',N'24 Farnsworth Street, Boston, MA 02210-1409, USA',N'+1-617-742-2110',N'sales@beacon.org');
    -- https://www.bloomsbury.com/uk/connect/about-us/offices/
    INSERT @BSLienHeNxb VALUES
        (N'Bloomsbury Publishing Plc',N'50 Bedford Square, London WC1B 3DP, UK',N'+44-20-7631-5600',NULL);
    -- https://www.cambridge.org/lb/legal/COS-consumer
    INSERT @BSLienHeNxb VALUES
        (N'Cambridge University Press',N'Shaftesbury Road, Cambridge CB2 8EA, UK',N'+44-1223-326050',N'directcustserve@cambridge.org');
    -- https://us.macmillan.com/fsg/about/ | https://academic.macmillan.com/contact-us/
    INSERT @BSLienHeNxb VALUES
        (N'Farrar, Straus and Giroux',N'120 Broadway, 25th Floor, New York, NY 10271, USA',NULL,N'fsg.publicity@fsgbooks.com');
    -- https://www.hachettebookgroup.com/press-publicity/ | https://www.hachettebookgroup.com/about/faqs/
    INSERT @BSLienHeNxb VALUES
        (N'Grand Central Publishing',N'1290 Avenue of the Americas, New York, NY 10104, USA',N'+1-800-759-0190',N'customerservice@hbgusa.com');
    -- https://www.harperreach.com/contact/ | https://newscorp.com/2021/05/10/news-corp-completes-acquisition-of-houghton-mifflin-harcourt-books-media-segment/
    INSERT @BSLienHeNxb VALUES
        (N'Harper',N'HarperCollins, 1 London Bridge Street, London SE1 9GF, UK',N'+44-20-3014-4155',N'enquiries@harpercollins.co.uk'),
        (N'Harper Business',N'HarperCollins, 1 London Bridge Street, London SE1 9GF, UK',N'+44-20-3014-4155',N'enquiries@harpercollins.co.uk'),
        (N'Harper Collins Publishers',N'HarperCollins, 1 London Bridge Street, London SE1 9GF, UK',N'+44-20-3014-4155',N'enquiries@harpercollins.co.uk'),
        (N'Harper Perennial',N'HarperCollins, 1 London Bridge Street, London SE1 9GF, UK',N'+44-20-3014-4155',N'enquiries@harpercollins.co.uk'),
        (N'Harper Perennial Modern Classics',N'HarperCollins, 1 London Bridge Street, London SE1 9GF, UK',N'+44-20-3014-4155',N'enquiries@harpercollins.co.uk'),
        (N'HarperSanFrancisco',N'HarperCollins, 1 London Bridge Street, London SE1 9GF, UK',N'+44-20-3014-4155',N'enquiries@harpercollins.co.uk'),
        (N'HMH Books for Young Readers',N'HarperCollins, 1 London Bridge Street, London SE1 9GF, UK',N'+44-20-3014-4155',N'enquiries@harpercollins.co.uk');
    -- https://www.harriman-house.com/contact-us
    INSERT @BSLienHeNxb VALUES
        (N'Harriman House',N'3 Viceroy Court, Bedford Road, Petersfield, Hampshire GU32 3LJ, UK',N'+44-1730-233870',N'contact@harriman-house.com');
    -- https://us.macmillan.com/contact/
    INSERT @BSLienHeNxb VALUES
        (N'Macmillan USA',N'120 Broadway, 25th Floor, New York, NY 10271, USA',N'+1-646-307-5441',N'MacmillanSpecialMarkets@macmillan.com');
    -- https://academic.oup.com/brain/pages/general_instructions | https://academic.oup.com/pages/contact-us
    INSERT @BSLienHeNxb VALUES
        (N'Oxford University Press',N'Great Clarendon Street, Oxford OX2 6DP, UK',N'+44-1865-353907',NULL);
    -- https://www.simonandschuster.com/p/help-contact-info | https://customerportal.simonandschuster.com/Customer_Portal_Navigation.pdf
    INSERT @BSLienHeNxb VALUES
        (N'Pocket Books',N'1230 Avenue of the Americas, New York, NY 10020, USA',N'+1-866-506-1949',N'customerservicebiz@simonandschuster.com'),
        (N'Scribner',N'1230 Avenue of the Americas, New York, NY 10020, USA',N'+1-866-506-1949',N'customerservicebiz@simonandschuster.com'),
        (N'Simon & Schuster',N'1230 Avenue of the Americas, New York, NY 10020, USA',N'+1-866-506-1949',N'customerservicebiz@simonandschuster.com');
    -- https://www.scholastic.com/site/privacy.html | https://export.scholastic.com/en/privacy
    INSERT @BSLienHeNxb VALUES
        (N'Scholastic',N'557 Broadway, New York, NY 10012, USA',N'+1-800-724-6527',N'customerservice@scholastic.com');
    -- https://aupresses.org/membership/our-members/harvard-university-press/
    INSERT @BSLienHeNxb VALUES
        (N'The Belknap Press of Harvard University Press',N'79 Garden Street, Cambridge, MA 02138-1400, USA',NULL,NULL);
    -- https://learn.wwnorton.com/contact-us | https://yalebooks.yale.edu/contact-us/
    INSERT @BSLienHeNxb VALUES
        (N'W. W. Norton & Company',N'500 Fifth Avenue, New York, NY 10110, USA',N'+1-212-354-5500',N'customerservice@wwnorton.com');
    -- https://yalebooks.yale.edu/contact-us/
    INSERT @BSLienHeNxb VALUES
        (N'Yale University Press',N'302 Temple Street, New Haven, CT 06511-8909, USA',N'+1-800-233-4830',N'customerservice@wwnorton.com');
    UPDATE n SET DiaChi=CASE WHEN NULLIF(LTRIM(RTRIM(n.DiaChi)),N'') IS NULL AND x.DiaChi IS NOT NULL THEN x.DiaChi ELSE n.DiaChi END,
                 SoDienThoai=CASE WHEN NULLIF(LTRIM(RTRIM(n.SoDienThoai)),N'') IS NULL AND x.DienThoai IS NOT NULL THEN x.DienThoai ELSE n.SoDienThoai END,
                 Email=CASE WHEN NULLIF(LTRIM(RTRIM(n.Email)),N'') IS NULL AND x.Email IS NOT NULL THEN x.Email ELSE n.Email END
    FROM dbo.NhaXuatBan n JOIN @BSLienHeNxb x ON x.Ten=n.TenNhaXuatBan
    WHERE (NULLIF(LTRIM(RTRIM(n.DiaChi)),N'') IS NULL AND x.DiaChi IS NOT NULL)
       OR (NULLIF(LTRIM(RTRIM(n.SoDienThoai)),N'') IS NULL AND x.DienThoai IS NOT NULL)
       OR (NULLIF(LTRIM(RTRIM(n.Email)),N'') IS NULL AND x.Email IS NOT NULL);
    DECLARE @BSSoNxb int=@@ROWCOUNT;

    DECLARE @BSLienHeNcc table(Ten nvarchar(200) PRIMARY KEY, DiaChi nvarchar(300), DienThoai nvarchar(20), Email nvarchar(200));
    -- https://www.fahasa.com/contacts/
    INSERT @BSLienHeNcc VALUES
        (N'Công ty CP Phát hành sách TP.HCM - FAHASA',N'Lầu 5, 387–389 Hai Bà Trưng, phường Xuân Hòa, TP. Hồ Chí Minh',N'1900636467',N'cskh@fahasa.com.vn');
    -- https://cachep.vn/pages/chinh-sach-bao-mat
    INSERT @BSLienHeNcc VALUES
        (N'Nhà sách Cá Chép',N'211–213 Võ Văn Tần, TP. Hồ Chí Minh',N'0329952600',N'nhasachcachepvn@gmail.com');
    -- https://nhasachphuongnam.com/
    INSERT @BSLienHeNcc VALUES
        (N'Nhà sách Phương Nam',N'31 Hàn Thuyên, phường Sài Gòn, TP. Hồ Chí Minh',N'19006656',N'b2b@pnc.com.vn');
    -- https://tiki.vn/cua-hang/tiki-trading
    INSERT @BSLienHeNcc VALUES
        (N'Tiki Trading',N'208 Cô Bắc, TP. Hồ Chí Minh',N'19006035',N'hotro@tiki.vn');
    UPDATE n SET DiaChi=CASE WHEN NULLIF(LTRIM(RTRIM(n.DiaChi)),N'') IS NULL AND x.DiaChi IS NOT NULL THEN x.DiaChi ELSE n.DiaChi END,
                 SoDienThoai=CASE WHEN NULLIF(LTRIM(RTRIM(n.SoDienThoai)),N'') IS NULL AND x.DienThoai IS NOT NULL THEN x.DienThoai ELSE n.SoDienThoai END,
                 Email=CASE WHEN NULLIF(LTRIM(RTRIM(n.Email)),N'') IS NULL AND x.Email IS NOT NULL THEN x.Email ELSE n.Email END
    FROM dbo.NhaCungCap n JOIN @BSLienHeNcc x ON x.Ten=n.TenNhaCungCap COLLATE DATABASE_DEFAULT
    WHERE (NULLIF(LTRIM(RTRIM(n.DiaChi)),N'') IS NULL AND x.DiaChi IS NOT NULL)
       OR (NULLIF(LTRIM(RTRIM(n.SoDienThoai)),N'') IS NULL AND x.DienThoai IS NOT NULL)
       OR (NULLIF(LTRIM(RTRIM(n.Email)),N'') IS NULL AND x.Email IS NOT NULL);
    DECLARE @BSSoNcc int=@@ROWCOUNT;

    -- FAHASA là tên thương hiệu của pháp nhân trong danh mục.
    -- Chỉ đổi FK của phiếu có tên trống hoặc khớp hai cách gọi. Dòng tên rút gọn được giữ lại để đối chiếu.
    DECLARE @BSFahasaTen nvarchar(200)=N'Công ty CP Phát hành sách TP.HCM - FAHASA';
    DECLARE @BSFahasa int=(SELECT Id FROM dbo.NhaCungCap WHERE TenNhaCungCap=@BSFahasaTen),
            @BSFahasaRutGon int=(SELECT Id FROM dbo.NhaCungCap WHERE TenNhaCungCap=N'Fahasa');
    DECLARE @BSPhieuDoiNcc table(MaPhieu nvarchar(50) PRIMARY KEY);
    DECLARE @BSVoHieuHoaNcc int=0;
    IF @BSFahasa IS NOT NULL
    BEGIN
        UPDATE p SET NhaCungCapId=@BSFahasa,NhaCungCap=@BSFahasaTen
        OUTPUT inserted.MaPhieuNhap INTO @BSPhieuDoiNcc
        FROM dbo.PhieuNhapSach p
        WHERE (p.NhaCungCapId=@BSFahasaRutGon AND
                  (NULLIF(LTRIM(RTRIM(p.NhaCungCap)),N'') IS NULL OR p.NhaCungCap IN (N'Fahasa',@BSFahasaTen)))
           OR (p.NhaCungCapId IS NULL AND p.NhaCungCap=N'Fahasa');

        UPDATE n SET TrangThai=0
        FROM dbo.NhaCungCap n
        WHERE n.Id=@BSFahasaRutGon AND n.TrangThai=1
          AND NULLIF(LTRIM(RTRIM(n.DiaChi)),N'') IS NULL AND NULLIF(LTRIM(RTRIM(n.SoDienThoai)),N'') IS NULL
          AND NULLIF(LTRIM(RTRIM(n.Email)),N'') IS NULL AND NULLIF(LTRIM(RTRIM(n.GhiChu)),N'') IS NULL
          AND NOT EXISTS(SELECT 1 FROM dbo.PhieuNhapSach p WITH (UPDLOCK,HOLDLOCK) WHERE p.NhaCungCapId=n.Id);
        SET @BSVoHieuHoaNcc=@@ROWCOUNT;
    END;

    UPDATE p SET NhaCungCapId=n.Id
    OUTPUT inserted.MaPhieuNhap INTO @BSPhieuDoiNcc
    FROM dbo.PhieuNhapSach p JOIN dbo.NhaCungCap n ON n.TenNhaCungCap=LTRIM(RTRIM(p.NhaCungCap)) COLLATE Latin1_General_100_CI_AS
    WHERE p.NhaCungCapId IS NULL AND n.TrangThai=1;

    -- Chỉ bỏ nhãn đứng một mình. Ghi chú có nội dung khác phải được đối chiếu trước khi sửa.
    DECLARE @BSGhiChu int=0, @BSDong int, @BSBang sysname, @BSCot sysname, @BSSql nvarchar(max);
    DECLARE BSGhiChuCursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT t.Bang,t.Cot FROM (VALUES
          (N'TheDocGia',N'GhiChu'),(N'LichSuTheDocGia',N'LyDo'),(N'LichSuTrangThaiDocGia',N'LyDo'),
          (N'PhieuMuon',N'GhiChu'),(N'PhieuTra',N'GhiChu'),(N'ChiTietPhieuTra',N'GhiChu'),
          (N'BanSach',N'GhiChu'),(N'LichSuTrangThaiBanSach',N'GhiChu'),(N'ThanhToanPhat',N'GhiChu'),
          (N'PhieuNhapSach',N'GhiChu'),(N'NhaCungCap',N'GhiChu'),
          (N'DauSach',N'MoTa'),(N'TheLoai',N'MoTa'),(N'ViTriSach',N'MoTa'),(N'TacGia',N'TieuSu')
        ) t(Bang,Cot)
        JOIN sys.columns c ON c.object_id=OBJECT_ID(N'dbo.'+t.Bang) AND c.name=t.Cot AND c.is_nullable=1;
    OPEN BSGhiChuCursor;
    FETCH NEXT FROM BSGhiChuCursor INTO @BSBang,@BSCot;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SET @BSSql=N'UPDATE dbo.'+QUOTENAME(@BSBang)+N' SET '+QUOTENAME(@BSCot)+N'=NULL'
              +N' WHERE LTRIM(RTRIM('+QUOTENAME(@BSCot)+N')) COLLATE Latin1_General_100_CI_AI'
              +N' IN (N''demo'',N''test'',N''dữ liệu mẫu'',N''dữ liệu ban đầu''); SET @Dong=@@ROWCOUNT;';
        EXEC sys.sp_executesql @BSSql,N'@Dong int OUTPUT',@Dong=@BSDong OUTPUT;
        SET @BSGhiChu+=@BSDong;
        FETCH NEXT FROM BSGhiChuCursor INTO @BSBang,@BSCot;
    END;
    CLOSE BSGhiChuCursor;
    DEALLOCATE BSGhiChuCursor;

    UPDATE dbo.LichSuTrangThaiBanSach SET GhiChu=N'Nhập sách vào kho'
    WHERE LoaiThayDoi=N'Nhập sách' AND GhiChu=N'Nhập kho ban đầu';
    SET @BSGhiChu+=@@ROWCOUNT;
    UPDATE dbo.LichSuTrangThaiBanSach SET GhiChu=N'Kiểm kê kho sách'
    WHERE LoaiThayDoi=N'Kiểm kê' AND GhiChu=N'Kiểm kê kho ban đầu';
    SET @BSGhiChu+=@@ROWCOUNT;

    UPDATE dbo.KhoanPhat SET LyDo=CASE LoaiPhat WHEN 1 THEN N'Trả sách quá hạn'
        WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất sách' END
    WHERE LoaiPhat IN (1,2,3,4) AND LTRIM(RTRIM(LyDo)) COLLATE Latin1_General_100_CI_AI
        IN (N'demo',N'test',N'dữ liệu mẫu',N'dữ liệu ban đầu');
    SET @BSGhiChu+=@@ROWCOUNT;

    IF EXISTS(SELECT 1 FROM dbo.DocGia d WHERE d.TrangThai=1
              AND NOT EXISTS(SELECT 1 FROM dbo.TheDocGia t WHERE t.DocGiaId=d.Id))
       OR EXISTS(SELECT 1 FROM dbo.TheDocGia GROUP BY DocGiaId HAVING COUNT(*)>1)
       OR EXISTS(SELECT 1 FROM dbo.TheDocGia GROUP BY SoThe HAVING COUNT(*)>1)
        THROW 51021,N'Cấp thẻ chưa đầy đủ hoặc trùng thẻ; đã hoàn tác.',1;
    IF EXISTS(SELECT 1 FROM dbo.PhieuNhapSach p LEFT JOIN dbo.NhaCungCap n ON n.Id=p.NhaCungCapId
              WHERE p.NhaCungCapId IS NOT NULL AND n.Id IS NULL)
        THROW 51022,N'Phiếu nhập tham chiếu nhà cung cấp không tồn tại; đã hoàn tác.',1;

    COMMIT TRANSACTION;

    SELECT DB_NAME() AS DatabaseDich,CONVERT(sysname,SERVERPROPERTY('ServerName')) AS InstanceDich,
           @BSHomNay AS NgaySqlServer,@BSNgayCham AS NgayCham;
    SELECT (SELECT COUNT(*) FROM @BSTheMoi) AS TheDaCap,
           (SELECT COUNT(*) FROM @BSPhieuMoi) AS PhieuMuonMoi,
           ISNULL((SELECT SUM(SoBan) FROM @BSPhieuMoi),0) AS BanSachMuonMoi,
           @BSSuaMoc AS PhieuLichSuSuaMocNgay,@BSSoTacGia AS TacGiaBoSung,@BSSoNxb AS NhaXuatBanBoSung,
           @BSSoNcc AS NhaCungCapBoSung,(SELECT COUNT(*) FROM @BSPhieuDoiNcc) AS PhieuNhapGanNhaCungCap,
           @BSVoHieuHoaNcc AS NhaCungCapTrungDaNgung,@BSGhiChu AS GhiChuDaXuLy;
    SELECT d.MaDocGia,t.SoThe,t.NgayCap,t.NgayHetHan FROM @BSTheMoi x
    JOIN dbo.DocGia d ON d.Id=x.DocGiaId JOIN dbo.TheDocGia t ON t.Id=x.TheId ORDER BY d.MaDocGia;
    SELECT d.MaDocGia AS HoSoNgungHoatDongThieuThe FROM dbo.DocGia d WHERE d.TrangThai=0
    AND NOT EXISTS(SELECT 1 FROM dbo.TheDocGia t WHERE t.DocGiaId=d.Id) ORDER BY d.MaDocGia;
    SELECT MaPhieu,Nhom,Han,SoBan FROM @BSPhieuMoi ORDER BY Nhom,MaPhieu;
    SELECT Nhom,SoPhieuHienCo AS SoPhieuVaoNgayCham FROM @BSNhom ORDER BY Nhom;
    SELECT MaPhieu FROM @BSPhieuDoiNcc ORDER BY MaPhieu;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
