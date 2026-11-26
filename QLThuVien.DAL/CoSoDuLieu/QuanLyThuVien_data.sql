SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    /* ============================================================
       KIỂM TRA DATABASE ĐÃ TRỐNG CHƯA
       ============================================================ */

    IF EXISTS (SELECT 1 FROM dbo.NguoiDung)
       OR EXISTS (SELECT 1 FROM dbo.DocGia)
       OR EXISTS (SELECT 1 FROM dbo.DauSach)
       OR EXISTS (SELECT 1 FROM dbo.PhieuMuon)
    BEGIN
        THROW 50001,
              N'Database chưa trống. Không nạp chồng dữ liệu ban đầu lên dữ liệu hiện có.',
              1;
    END;


    /* ============================================================
       1. VAI TRÒ
       ============================================================ */

    INSERT INTO dbo.VaiTro
    (
        TenVaiTro,
        MoTa,
        TrangThai
    )
    VALUES
    (
        N'ADMIN',
        N'Quản trị viên toàn hệ thống',
        1
    ),
    (
        N'QUANLYKHO',
        N'Nhân viên quản lý đầu sách, bản sách, nhập sách và kho',
        1
    ),
    (
        N'NHANVIEN_MUONTRA',
        N'Nhân viên phụ trách độc giả, mượn trả, gia hạn và khoản phạt',
        1
    ),
    (
        N'DOCGIA',
        N'Tài khoản độc giả sử dụng các chức năng cá nhân',
        1
    );


    /* ============================================================
       2. QUYỀN
       ============================================================ */

    INSERT INTO dbo.Quyen
    (
        MaQuyen,
        TenQuyen,
        MoTa,
        Module
    )
    VALUES
    (N'TRANGCHU_XEM',       N'Xem trang chủ',               N'Cho phép truy cập dashboard',                       N'TRANGCHU'),
    (N'SACH_XEM',           N'Xem dữ liệu sách',            N'Xem đầu sách và bản sách',                          N'SACH'),
    (N'SACH_QUANLY',        N'Quản lý sách',                N'Thêm, sửa, thay đổi trạng thái sách',               N'SACH'),
    (N'NHAPSACH_QUANLY',    N'Quản lý nhập sách',           N'Lập phiếu nhập và sinh bản sách',                   N'NHAPSACH'),
    (N'DOCGIA_XEM',         N'Xem độc giả',                 N'Tra cứu hồ sơ độc giả',                             N'DOCGIA'),
    (N'DOCGIA_QUANLY',      N'Quản lý độc giả',             N'Thêm, sửa, thay đổi trạng thái độc giả',            N'DOCGIA'),
    (N'THE_QUANLY',         N'Quản lý thẻ thư viện',        N'Cấp, gia hạn, ngừng hoạt động và kích hoạt lại thẻ',                 N'DOCGIA'),
    (N'MUON_QUANLY',        N'Quản lý mượn sách',           N'Lập và theo dõi phiếu mượn',                        N'MUONTRA'),
    (N'TRA_QUANLY',         N'Quản lý trả sách',            N'Lập phiếu trả và cập nhật tình trạng sách',         N'MUONTRA'),
    (N'GIAHAN_QUANLY',      N'Quản lý gia hạn',             N'Gia hạn sách đang mượn',                            N'MUONTRA'),
    (N'PHAT_QUANLY',        N'Quản lý khoản phạt',          N'Theo dõi và thanh toán khoản phạt',                 N'PHAT'),
    (N'BAOCAO_XEM',         N'Xem báo cáo',                 N'Xem báo cáo và thống kê',                           N'BAOCAO'),
    (N'USER_QUANLY',        N'Quản lý tài khoản',           N'Quản trị tài khoản và vai trò',                     N'HETHONG'),
    (N'QUYDINH_QUANLY',     N'Quản lý quy định',            N'Thay đổi quy định thư viện',                        N'HETHONG'),
    (N'AI_SU_DUNG',         N'Sử dụng trợ lý AI',           N'Cho phép sử dụng trợ lý thư viện',                  N'AI');


    /* ============================================================
       3. TÀI KHOẢN
       MatKhauHash được lưu sẵn theo cơ chế PBKDF2 hiện tại của AuthBUS.
       ============================================================ */

    INSERT INTO dbo.NguoiDung
    (
        TenDangNhap,
        MatKhauHash,
        HoTen,
        Email,
        SoDienThoai,
        TrangThai
    )
    VALUES
    (
        N'admin',
        N'PBKDF2$100000$ABEiM0RVZneImaq7zN3u/w==$N2qzPRz1HBQa7z9sOBR8F4CLSOU4D2DxPkiUMub96yY=',
        N'Nguyễn Đức Minh',
        N'admin@thuvien.local',
        N'0909000001',
        1
    ),
    (
        N'kho01',
        N'PBKDF2$100000$ECEyQ1RldoeYqbrL3O3+Dw==$sbobneq31QxIPoxIApIi84a39NKkYR4Sfbhmg0+HfJI=',
        N'Trần Quốc Huy',
        N'kho01@thuvien.local',
        N'0909000002',
        1
    ),
    (
        N'muontra01',
        N'PBKDF2$100000$IDFCU2R1hpeoucrb7P0OHw==$roMj3XqSKUJn8lUZGbPxFTnJKT9HZdJDjgEGi5sQZUs=',
        N'Lê Thị Hoài An',
        N'muontra01@thuvien.local',
        N'0909000003',
        1
    ),
    (
        N'docgia01',
        N'PBKDF2$100000$MEFSY3SFlqe4ydrr/A0eLw==$Cbl/Lzg+DMwBjAhpyiutwfLRYlxq+gPLSkfRnCj5m1U=',
        N'Nguyễn Minh Khang',
        N'minhkhang@sv.thuvien.local',
        N'0911000001',
        1
    ),
    (
        N'docgia02',
        N'PBKDF2$100000$MEFSY3SFlqe4ydrr/A0eLw==$Cbl/Lzg+DMwBjAhpyiutwfLRYlxq+gPLSkfRnCj5m1U=',
        N'Trần Ngọc Mai',
        N'ngocmai@sv.thuvien.local',
        N'0911000002',
        1
    ),
    (
        N'docgia03',
        N'PBKDF2$100000$MEFSY3SFlqe4ydrr/A0eLw==$Cbl/Lzg+DMwBjAhpyiutwfLRYlxq+gPLSkfRnCj5m1U=',
        N'Lê Hoàng Phúc',
        N'hoangphuc@sv.thuvien.local',
        N'0911000003',
        1
    );


    DECLARE @U_Admin INT =
        (SELECT Id FROM dbo.NguoiDung WHERE TenDangNhap = N'admin');

    DECLARE @U_Kho INT =
        (SELECT Id FROM dbo.NguoiDung WHERE TenDangNhap = N'kho01');

    DECLARE @U_MuonTra INT =
        (SELECT Id FROM dbo.NguoiDung WHERE TenDangNhap = N'muontra01');

    DECLARE @U_DocGia1 INT =
        (SELECT Id FROM dbo.NguoiDung WHERE TenDangNhap = N'docgia01');

    DECLARE @U_DocGia2 INT =
        (SELECT Id FROM dbo.NguoiDung WHERE TenDangNhap = N'docgia02');

    DECLARE @U_DocGia3 INT =
        (SELECT Id FROM dbo.NguoiDung WHERE TenDangNhap = N'docgia03');


    /* ============================================================
       4. GÁN VAI TRÒ
       ============================================================ */

    INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId, VaiTroId)
    SELECT @U_Admin, Id
    FROM dbo.VaiTro
    WHERE TenVaiTro = N'ADMIN';

    INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId, VaiTroId)
    SELECT @U_Kho, Id
    FROM dbo.VaiTro
    WHERE TenVaiTro = N'QUANLYKHO';

    INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId, VaiTroId)
    SELECT @U_MuonTra, Id
    FROM dbo.VaiTro
    WHERE TenVaiTro = N'NHANVIEN_MUONTRA';

    INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId, VaiTroId)
    SELECT @U_DocGia1, Id FROM dbo.VaiTro WHERE TenVaiTro = N'DOCGIA';

    INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId, VaiTroId)
    SELECT @U_DocGia2, Id FROM dbo.VaiTro WHERE TenVaiTro = N'DOCGIA';

    INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId, VaiTroId)
    SELECT @U_DocGia3, Id FROM dbo.VaiTro WHERE TenVaiTro = N'DOCGIA';


    /* ============================================================
       5. GÁN QUYỀN CHO VAI TRÒ
       ============================================================ */

    DECLARE @RoleAdmin INT =
        (SELECT Id FROM dbo.VaiTro WHERE TenVaiTro = N'ADMIN');

    DECLARE @RoleKho INT =
        (SELECT Id FROM dbo.VaiTro WHERE TenVaiTro = N'QUANLYKHO');

    DECLARE @RoleMuonTra INT =
        (SELECT Id FROM dbo.VaiTro WHERE TenVaiTro = N'NHANVIEN_MUONTRA');

    DECLARE @RoleDocGia INT =
        (SELECT Id FROM dbo.VaiTro WHERE TenVaiTro = N'DOCGIA');


    -- Admin có tất cả quyền
    INSERT INTO dbo.VaiTro_Quyen(VaiTroId, QuyenId)
    SELECT @RoleAdmin, Id
    FROM dbo.Quyen;


    -- Quản lý kho
    INSERT INTO dbo.VaiTro_Quyen(VaiTroId, QuyenId)
    SELECT @RoleKho, Id
    FROM dbo.Quyen
    WHERE MaQuyen IN
    (
        N'TRANGCHU_XEM',
        N'SACH_XEM',
        N'SACH_QUANLY',
        N'NHAPSACH_QUANLY',
        N'BAOCAO_XEM',
        N'AI_SU_DUNG'
    );


    -- Nhân viên mượn trả
    INSERT INTO dbo.VaiTro_Quyen(VaiTroId, QuyenId)
    SELECT @RoleMuonTra, Id
    FROM dbo.Quyen
    WHERE MaQuyen IN
    (
        N'TRANGCHU_XEM',
        N'SACH_XEM',
        N'DOCGIA_XEM',
        N'DOCGIA_QUANLY',
        N'THE_QUANLY',
        N'MUON_QUANLY',
        N'TRA_QUANLY',
        N'GIAHAN_QUANLY',
        N'PHAT_QUANLY',
        N'BAOCAO_XEM',
        N'AI_SU_DUNG'
    );


    -- Độc giả
    INSERT INTO dbo.VaiTro_Quyen(VaiTroId, QuyenId)
    SELECT @RoleDocGia, Id
    FROM dbo.Quyen
    WHERE MaQuyen IN
    (
        N'TRANGCHU_XEM',
        N'SACH_XEM',
        N'AI_SU_DUNG'
    );


    /* ============================================================
       6. QUY ĐỊNH THƯ VIỆN
       ĐÚNG KEY MÀ SOURCE HIỆN TẠI ĐANG ĐỌC
       ============================================================ */

    INSERT INTO dbo.QuyDinhThuVien
    (
        MaQuyDinh,
        GiaTri,
        MoTa,
        KieuDuLieu,
        NguoiCapNhatId
    )
    VALUES
    (
        N'SO_SACH_MUON_TOI_DA',
        N'5',
        N'Mỗi độc giả được giữ tối đa 5 cuốn sách chưa trả.',
        N'INT',
        @U_Admin
    ),
    (
        N'SO_NGAY_MUON_MAC_DINH',
        N'14',
        N'Thời hạn mượn mặc định là 14 ngày.',
        N'INT',
        @U_Admin
    ),
    (
        N'SO_LAN_GIA_HAN_TOI_DA',
        N'2',
        N'Mỗi bản sách được gia hạn tối đa 2 lần.',
        N'INT',
        @U_Admin
    ),
    (
        N'SO_NGAY_GIA_HAN_MAC_DINH',
        N'7',
        N'Mỗi lần gia hạn cộng thêm 7 ngày.',
        N'INT',
        @U_Admin
    ),
    (
        N'THOI_HAN_THE_THANG',
        N'12',
        N'Thẻ thư viện có thời hạn mặc định 12 tháng.',
        N'INT',
        @U_Admin
    ),
    (
        N'TIEN_PHAT_QUA_HAN_MOI_NGAY',
        N'5000',
        N'Mỗi bản sách trả trễ bị phạt 5.000 đồng mỗi ngày.',
        N'DECIMAL',
        @U_Admin
    ),
    (
        N'MUC_PHAT_HU_HONG_NHE',
        N'20000',
        N'Mức phạt cố định khi bản sách được trả ở tình trạng hư hỏng nhẹ.',
        N'DECIMAL',
        @U_Admin
    );



    -- Các quy định mới độc lập, chỉ thêm khi thiếu; không sửa bất kỳ giá trị đã lưu nào.
    -- Chỉ INSERT các mã cấu hình mới; không reset các giá trị thư viện đang sử dụng.
    IF OBJECT_ID(N'dbo.QuyDinhThuVien',N'U') IS NOT NULL
    BEGIN
      IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'SO_GIO_CHINH_SUA_PHIEU_NHAP')
        INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'SO_GIO_CHINH_SUA_PHIEU_NHAP',N'72',N'Giới hạn chỉnh sửa phiếu nhập, lưu hạn riêng cho từng phiếu.',N'INT');
      IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'SO_GIO_CHINH_SUA_PHIEU_MUON')
        INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'SO_GIO_CHINH_SUA_PHIEU_MUON',N'24',N'Giới hạn số giờ sửa phiếu sau khi lập, ngoài các điều kiện khóa nghiệp vụ.',N'INT');
      IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'SO_NGAY_CANH_BAO_SAP_DEN_HAN')
        INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'SO_NGAY_CANH_BAO_SAP_DEN_HAN',N'3',N'Số ngày trước hạn trả để đánh dấu sắp đến hạn.',N'INT');
      IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'TY_LE_BOI_THUONG_HU_HONG_NANG')
        INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'TY_LE_BOI_THUONG_HU_HONG_NANG',N'100',N'Tỷ lệ % bồi thường hư hỏng nặng trên giá nhập bản sách.',N'INT');
      IF NOT EXISTS (SELECT 1 FROM dbo.QuyDinhThuVien WITH(UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=N'TY_LE_BOI_THUONG_MAT_SACH')
        INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu) VALUES(N'TY_LE_BOI_THUONG_MAT_SACH',N'100',N'Tỷ lệ % bồi thường khi mất sách trên giá nhập bản sách.',N'INT');
    END;

    /* ============================================================
       7. THỂ LOẠI
       ============================================================ */

    INSERT INTO dbo.TheLoai(TenTheLoai, MoTa, TrangThai)
    VALUES
    (N'Lập trình',                    N'Sách về ngôn ngữ và kỹ thuật lập trình.', 1),
    (N'Kiến trúc phần mềm',           N'Thiết kế, kiến trúc và mẫu thiết kế phần mềm.', 1),
    (N'Cơ sở dữ liệu',                N'SQL, hệ quản trị và thiết kế dữ liệu.', 1),
    (N'Thuật toán & Cấu trúc dữ liệu',N'Thuật toán, độ phức tạp và cấu trúc dữ liệu.', 1),
    (N'Trí tuệ nhân tạo',             N'AI, machine learning và hệ thống thông minh.', 1),
    (N'Phát triển Web',               N'HTML, CSS, JavaScript và công nghệ web.', 1),
    (N'Kỹ năng nghề nghiệp',          N'Kỹ năng và phương pháp phát triển phần mềm.', 1);


    /* ============================================================
       8. TÁC GIẢ THẬT
       ============================================================ */

    INSERT INTO dbo.TacGia(TenTacGia, TieuSu, TrangThai)
    VALUES
    (N'Robert C. Martin',       NULL, 1),
    (N'David Thomas',           NULL, 1),
    (N'Andrew Hunt',            NULL, 1),
    (N'Erich Gamma',            NULL, 1),
    (N'Richard Helm',           NULL, 1),
    (N'Ralph Johnson',          NULL, 1),
    (N'John Vlissides',         NULL, 1),
    (N'Eric Freeman',           NULL, 1),
    (N'Elisabeth Robson',       NULL, 1),
    (N'Jon Skeet',              NULL, 1),
    (N'Jon P Smith',            NULL, 1),
    (N'Alan Beaulieu',          NULL, 1),
    (N'Martin Kleppmann',       NULL, 1),
    (N'Martin Fowler',          NULL, 1),
    (N'Joshua Bloch',           NULL, 1),
    (N'Eric Matthes',           NULL, 1),
    (N'Thomas H. Cormen',       NULL, 1),
    (N'Charles E. Leiserson',   NULL, 1),
    (N'Ronald L. Rivest',       NULL, 1),
    (N'Clifford Stein',         NULL, 1),
    (N'Stuart Russell',         NULL, 1),
    (N'Peter Norvig',           NULL, 1),
    (N'Jon Duckett',            NULL, 1),
    (N'Steve McConnell',        NULL, 1);


    /* ============================================================
       9. NHÀ XUẤT BẢN
       ============================================================ */

    INSERT INTO dbo.NhaXuatBan
    (
        TenNhaXuatBan,
        DiaChi,
        SoDienThoai,
        Email,
        TrangThai
    )
    VALUES
    (N'Prentice Hall',                NULL, NULL, NULL, 1),
    (N'Addison-Wesley Professional',  NULL, NULL, NULL, 1),
    (N'O''Reilly Media',              NULL, NULL, NULL, 1),
    (N'Manning Publications',         NULL, NULL, NULL, 1),
    (N'No Starch Press',              NULL, NULL, NULL, 1),
    (N'MIT Press',                    NULL, NULL, NULL, 1),
    (N'Pearson',                      NULL, NULL, NULL, 1),
    (N'Wiley',                        NULL, NULL, NULL, 1),
    (N'Microsoft Press',              NULL, NULL, NULL, 1);


    DECLARE @PubPrentice INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'Prentice Hall');

    DECLARE @PubAddison INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'Addison-Wesley Professional');

    DECLARE @PubOReilly INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'O''Reilly Media');

    DECLARE @PubManning INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'Manning Publications');

    DECLARE @PubNoStarch INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'No Starch Press');

    DECLARE @PubMIT INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'MIT Press');

    DECLARE @PubPearson INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'Pearson');

    DECLARE @PubWiley INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'Wiley');

    DECLARE @PubMicrosoft INT =
        (SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=N'Microsoft Press');


    /* ============================================================
       10. VỊ TRÍ SÁCH
       ============================================================ */

    INSERT INTO dbo.ViTriSach
    (
        MaViTri,
        KhuVuc,
        TangSo,
        DayKe,
        SoKe,
        SoNgan,
        DaChuanHoa,
        TenViTri,
        Tang,
        Ke,
        ChoMuonVe,
        MoTa,
        TrangThai
    )
    VALUES
    (N'T02-CNTT-D01-K01-N01', N'CNTT',      2, 1, 1, 1, 1, N'Tầng 2 · CNTT · Dãy 01 · Kệ 01 · Ngăn 01', N'Tầng 2', N'D01-K01-N01', 1, N'Ngôn ngữ lập trình và clean code.', 1),
    (N'T02-CNTT-D01-K02-N01', N'CNTT',      2, 1, 2, 1, 1, N'Tầng 2 · CNTT · Dãy 01 · Kệ 02 · Ngăn 01', N'Tầng 2', N'D01-K02-N01', 1, N'Kiến trúc và thiết kế phần mềm.', 1),
    (N'T02-DATA-D02-K01-N01', N'DATA',      2, 2, 1, 1, 1, N'Tầng 2 · DATA · Dãy 02 · Kệ 01 · Ngăn 01', N'Tầng 2', N'D02-K01-N01', 1, N'Cơ sở dữ liệu và data engineering.', 1),
    (N'T02-CS-D03-K01-N01',   N'CS',        2, 3, 1, 1, 1, N'Tầng 2 · CS · Dãy 03 · Kệ 01 · Ngăn 01', N'Tầng 2', N'D03-K01-N01', 1, N'Thuật toán và khoa học máy tính.', 1),
    (N'T03-AI-D01-K01-N01',   N'AI',        3, 1, 1, 1, 1, N'Tầng 3 · AI · Dãy 01 · Kệ 01 · Ngăn 01', N'Tầng 3', N'D01-K01-N01', 1, N'Trí tuệ nhân tạo.', 1),
    (N'T02-WEB-D04-K01-N01',  N'WEB',       2, 4, 1, 1, 1, N'Tầng 2 · WEB · Dãy 04 · Kệ 01 · Ngăn 01', N'Tầng 2', N'D04-K01-N01', 1, N'Web front-end và web development.', 1),
    (N'T01-THAMKHAO-D01-K01-N01', N'THAMKHAO', 1, 1, 1, 1, 1, N'Tầng 1 · THAMKHAO · Dãy 01 · Kệ 01 · Ngăn 01', N'Tầng 1', N'D01-K01-N01', 0, N'Chỉ đọc tại chỗ, không cho mượn về.', 1),
    (N'T01-XULY-D01-K01-N01', N'XULY',      1, 1, 1, 1, 1, N'Tầng 1 · XULY · Dãy 01 · Kệ 01 · Ngăn 01', N'Tầng 1', N'D01-K01-N01', 0, N'Khu xử lý nghiệp vụ; không cho mượn về.', 1);


    /* ============================================================
       11. TỪ KHÓA
       ============================================================ */

    INSERT INTO dbo.TuKhoa(TenTuKhoa)
    VALUES
    (N'C#'),
    (N'.NET'),
    (N'Java'),
    (N'Python'),
    (N'SQL'),
    (N'Database'),
    (N'Design Patterns'),
    (N'Clean Code'),
    (N'Refactoring'),
    (N'Algorithms'),
    (N'AI'),
    (N'Machine Learning'),
    (N'HTML'),
    (N'CSS'),
    (N'JavaScript'),
    (N'Software Architecture'),
    (N'Backend'),
    (N'Best Practices'),
    (N'Data');


    /* ============================================================
       12. ĐẦU SÁCH THẬT
       MucDo: 1 cơ bản, 2 trung bình, 3 nâng cao
       DinhHuong: 1 lý thuyết, 2 thực hành, 3 cân bằng
       ============================================================ */

    INSERT INTO dbo.DauSach
    (
        ISBN,
        TieuDe,
        NhaXuatBanId,
        NamXuatBan,
        LanXuatBan,
        NgonNgu,
        SoTrang,
        MucDo,
        DinhHuongNoiDung,
        DoiTuongPhuHop,
        MoTa,
        TrangThai
    )
    VALUES
    (
        N'9780132350884',
        N'Clean Code: A Handbook of Agile Software Craftsmanship',
        @PubPrentice,
        2008,
        N'First Edition',
        N'English',
        464,
        2,
        3,
        N'Lập trình viên, sinh viên CNTT',
        N'Thực hành viết mã sạch, dễ đọc và dễ bảo trì.',
        1
    ),
    (
        N'9780135957059',
        N'The Pragmatic Programmer: Your Journey to Mastery',
        @PubAddison,
        2019,
        N'20th Anniversary Edition',
        N'English',
        352,
        2,
        3,
        N'Lập trình viên và sinh viên CNTT',
        N'Các nguyên tắc và thói quen thực tế để phát triển phần mềm chuyên nghiệp.',
        1
    ),
    (
        N'9780201633610',
        N'Design Patterns: Elements of Reusable Object-Oriented Software',
        @PubAddison,
        1994,
        N'First Edition',
        N'English',
        395,
        3,
        1,
        N'Lập trình viên hướng đối tượng',
        N'Các mẫu thiết kế kinh điển trong phát triển phần mềm hướng đối tượng.',
        1
    ),
    (
        N'9781492078005',
        N'Head First Design Patterns',
        @PubOReilly,
        2020,
        N'Second Edition',
        N'English',
        672,
        2,
        2,
        N'Người học thiết kế phần mềm',
        N'Giải thích design pattern bằng ví dụ trực quan và thực hành.',
        1
    ),
    (
        N'9781617294532',
        N'C# in Depth',
        @PubManning,
        2019,
        N'Fourth Edition',
        N'English',
        528,
        3,
        3,
        N'Lập trình viên C# đã có nền tảng',
        N'Chuyên sâu C#, generics, LINQ, async và các tính năng ngôn ngữ hiện đại.',
        1
    ),
    (
        N'9781617298363',
        N'Entity Framework Core in Action',
        @PubManning,
        2021,
        N'Second Edition',
        N'English',
        624,
        3,
        2,
        N'Lập trình viên .NET',
        N'Xây dựng tầng dữ liệu với Entity Framework Core và tối ưu truy vấn.',
        1
    ),
    (
        N'9781492057611',
        N'Learning SQL',
        @PubOReilly,
        2020,
        N'Third Edition',
        N'English',
        380,
        1,
        2,
        N'Người mới học cơ sở dữ liệu',
        N'Học SQL từ truy vấn cơ bản đến join, subquery, transaction và indexing.',
        1
    ),
    (
        N'9781449373320',
        N'Designing Data-Intensive Applications',
        @PubOReilly,
        2017,
        N'First Edition',
        N'English',
        616,
        3,
        1,
        N'Backend developer và data engineer',
        N'Thiết kế hệ thống dữ liệu tin cậy, mở rộng và dễ bảo trì.',
        1
    ),
    (
        N'9780134757599',
        N'Refactoring: Improving the Design of Existing Code',
        @PubAddison,
        2018,
        N'Second Edition',
        N'English',
        448,
        3,
        3,
        N'Lập trình viên đã có kinh nghiệm',
        N'Kỹ thuật tái cấu trúc mã nguồn an toàn và cải thiện thiết kế phần mềm.',
        1
    ),
    (
        N'9780134685991',
        N'Effective Java',
        @PubAddison,
        2018,
        N'Third Edition',
        N'English',
        416,
        3,
        3,
        N'Lập trình viên Java',
        N'Các best practice quan trọng để viết Java an toàn và hiệu quả.',
        1
    ),
    (
        N'9781718502703',
        N'Python Crash Course',
        @PubNoStarch,
        2023,
        N'Third Edition',
        N'English',
        552,
        1,
        2,
        N'Người mới học Python',
        N'Học Python qua bài tập và các project thực hành.',
        1
    ),
    (
        N'9780262046305',
        N'Introduction to Algorithms',
        @PubMIT,
        2022,
        N'Fourth Edition',
        N'English',
        1312,
        3,
        1,
        N'Sinh viên CNTT và kỹ sư phần mềm',
        N'Giáo trình nền tảng về thuật toán và cấu trúc dữ liệu.',
        1
    ),
    (
        N'9780134610993',
        N'Artificial Intelligence: A Modern Approach',
        @PubPearson,
        2020,
        N'Fourth Edition',
        N'English',
        1136,
        3,
        1,
        N'Sinh viên AI và kỹ sư phần mềm',
        N'Giáo trình tổng quan về trí tuệ nhân tạo hiện đại.',
        1
    ),
    (
        N'9781118008188',
        N'HTML and CSS: Design and Build Websites',
        @PubWiley,
        2011,
        N'First Edition',
        N'English',
        490,
        1,
        2,
        N'Người mới học phát triển web',
        N'Nhập môn HTML và CSS với cách trình bày trực quan.',
        1
    ),
    (
        N'9781118531648',
        N'JavaScript and jQuery: Interactive Front-End Web Development',
        @PubWiley,
        2014,
        N'First Edition',
        N'English',
        640,
        1,
        2,
        N'Người học front-end',
        N'Nền tảng JavaScript và jQuery cho giao diện web tương tác.',
        1
    ),
    (
        N'9780735619678',
        N'Code Complete',
        @PubMicrosoft,
        2004,
        N'Second Edition',
        N'English',
        960,
        2,
        3,
        N'Lập trình viên và sinh viên CNTT',
        N'Các kỹ thuật xây dựng phần mềm, thiết kế mã và kiểm soát chất lượng.',
        1
    );


    /* ============================================================
       GÁN ẢNH BÌA THEO ISBN
       Ảnh nằm trong QLThuVien.GUI/Images/BookCovers
       ============================================================ */
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00001_20260929_165612717_8d6031.jpg' WHERE ISBN = N'9780132350884';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00005_20260929_165106797_5cbc78.jpg' WHERE ISBN = N'9781617294532';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00013_20260929_165045510_ef54e5.jpg' WHERE ISBN = N'9780134610993';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00002.jpg' WHERE ISBN = N'9780135957059';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00004.jpg' WHERE ISBN = N'9781492078005';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00006.jpg' WHERE ISBN = N'9781617298363';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00007.jpg' WHERE ISBN = N'9781492057611';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00008.jpg' WHERE ISBN = N'9781449373320';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00009.jpg' WHERE ISBN = N'9780134757599';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00010.jpg' WHERE ISBN = N'9780134685991';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00011.jpg' WHERE ISBN = N'9781718502703';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00012.jpg' WHERE ISBN = N'9780262046305';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00014.jpg' WHERE ISBN = N'9781118008188';
    UPDATE dbo.DauSach SET AnhBia = N'Images/BookCovers/DS00015.jpg' WHERE ISBN = N'9781118531648';

    /* ============================================================
       13. QUAN HỆ ĐẦU SÁCH - TÁC GIẢ
       ============================================================ */

    DECLARE @BookAuthor TABLE
    (
        ISBN NVARCHAR(20),
        TenTacGia NVARCHAR(150)
    );

    INSERT INTO @BookAuthor VALUES
    (N'9780132350884', N'Robert C. Martin'),

    (N'9780135957059', N'David Thomas'),
    (N'9780135957059', N'Andrew Hunt'),

    (N'9780201633610', N'Erich Gamma'),
    (N'9780201633610', N'Richard Helm'),
    (N'9780201633610', N'Ralph Johnson'),
    (N'9780201633610', N'John Vlissides'),

    (N'9781492078005', N'Eric Freeman'),
    (N'9781492078005', N'Elisabeth Robson'),

    (N'9781617294532', N'Jon Skeet'),
    (N'9781617298363', N'Jon P Smith'),
    (N'9781492057611', N'Alan Beaulieu'),
    (N'9781449373320', N'Martin Kleppmann'),
    (N'9780134757599', N'Martin Fowler'),
    (N'9780134685991', N'Joshua Bloch'),
    (N'9781718502703', N'Eric Matthes'),

    (N'9780262046305', N'Thomas H. Cormen'),
    (N'9780262046305', N'Charles E. Leiserson'),
    (N'9780262046305', N'Ronald L. Rivest'),
    (N'9780262046305', N'Clifford Stein'),

    (N'9780134610993', N'Stuart Russell'),
    (N'9780134610993', N'Peter Norvig'),

    (N'9781118008188', N'Jon Duckett'),
    (N'9781118531648', N'Jon Duckett'),
    (N'9780735619678', N'Steve McConnell');


    INSERT INTO dbo.DauSach_TacGia(DauSachId, TacGiaId)
    SELECT ds.Id, tg.Id
    FROM @BookAuthor x
    JOIN dbo.DauSach ds ON ds.ISBN = x.ISBN
    JOIN dbo.TacGia tg ON tg.TenTacGia = x.TenTacGia;


    /* ============================================================
       14. QUAN HỆ ĐẦU SÁCH - THỂ LOẠI
       ============================================================ */

    DECLARE @BookGenre TABLE
    (
        ISBN NVARCHAR(20),
        TenTheLoai NVARCHAR(100)
    );

    INSERT INTO @BookGenre VALUES
    (N'9780132350884', N'Lập trình'),
    (N'9780132350884', N'Kỹ năng nghề nghiệp'),

    (N'9780135957059', N'Lập trình'),
    (N'9780135957059', N'Kỹ năng nghề nghiệp'),

    (N'9780201633610', N'Kiến trúc phần mềm'),
    (N'9780201633610', N'Lập trình'),

    (N'9781492078005', N'Kiến trúc phần mềm'),
    (N'9781492078005', N'Lập trình'),

    (N'9781617294532', N'Lập trình'),

    (N'9781617298363', N'Lập trình'),
    (N'9781617298363', N'Cơ sở dữ liệu'),

    (N'9781492057611', N'Cơ sở dữ liệu'),

    (N'9781449373320', N'Cơ sở dữ liệu'),
    (N'9781449373320', N'Kiến trúc phần mềm'),

    (N'9780134757599', N'Kiến trúc phần mềm'),
    (N'9780134757599', N'Lập trình'),

    (N'9780134685991', N'Lập trình'),
    (N'9781718502703', N'Lập trình'),

    (N'9780262046305', N'Thuật toán & Cấu trúc dữ liệu'),

    (N'9780134610993', N'Trí tuệ nhân tạo'),

    (N'9781118008188', N'Phát triển Web'),
    (N'9781118531648', N'Phát triển Web'),

    (N'9780735619678', N'Lập trình'),
    (N'9780735619678', N'Kỹ năng nghề nghiệp');


    INSERT INTO dbo.DauSach_TheLoai(DauSachId, TheLoaiId)
    SELECT ds.Id, tl.Id
    FROM @BookGenre x
    JOIN dbo.DauSach ds ON ds.ISBN=x.ISBN
    JOIN dbo.TheLoai tl ON tl.TenTheLoai=x.TenTheLoai;


    /* ============================================================
       15. QUAN HỆ ĐẦU SÁCH - TỪ KHÓA
       ============================================================ */

    DECLARE @BookKeyword TABLE
    (
        ISBN NVARCHAR(20),
        TenTuKhoa NVARCHAR(100)
    );

    INSERT INTO @BookKeyword VALUES
    (N'9780132350884', N'Clean Code'),
    (N'9780132350884', N'Best Practices'),
    (N'9780132350884', N'Refactoring'),

    (N'9780135957059', N'Best Practices'),
    (N'9780135957059', N'Software Architecture'),

    (N'9780201633610', N'Design Patterns'),
    (N'9780201633610', N'Software Architecture'),

    (N'9781492078005', N'Design Patterns'),
    (N'9781492078005', N'Best Practices'),

    (N'9781617294532', N'C#'),
    (N'9781617294532', N'.NET'),

    (N'9781617298363', N'.NET'),
    (N'9781617298363', N'Database'),
    (N'9781617298363', N'SQL'),

    (N'9781492057611', N'SQL'),
    (N'9781492057611', N'Database'),

    (N'9781449373320', N'Data'),
    (N'9781449373320', N'Database'),
    (N'9781449373320', N'Backend'),
    (N'9781449373320', N'Software Architecture'),

    (N'9780134757599', N'Refactoring'),
    (N'9780134757599', N'Clean Code'),

    (N'9780134685991', N'Java'),
    (N'9780134685991', N'Best Practices'),

    (N'9781718502703', N'Python'),

    (N'9780262046305', N'Algorithms'),

    (N'9780134610993', N'AI'),
    (N'9780134610993', N'Machine Learning'),
    (N'9780134610993', N'Algorithms'),

    (N'9781118008188', N'HTML'),
    (N'9781118008188', N'CSS'),

    (N'9781118531648', N'JavaScript'),
    (N'9781118531648', N'HTML'),
    (N'9781118531648', N'CSS'),

    (N'9780735619678', N'Clean Code'),
    (N'9780735619678', N'Best Practices'),
    (N'9780735619678', N'Software Architecture');


    INSERT INTO dbo.DauSach_TuKhoa(DauSachId, TuKhoaId)
    SELECT ds.Id, tk.Id
    FROM @BookKeyword x
    JOIN dbo.DauSach ds ON ds.ISBN=x.ISBN
    JOIN dbo.TuKhoa tk ON tk.TenTuKhoa=x.TenTuKhoa;


    -- Master-data seed before importing receipts; safe if this file is re-run.
    -- Older receipt INSERT statements intentionally retain text for compatibility;
    -- DatabaseBootstrapper fills the supplier FK immediately after seeding.
    DECLARE @NccSeed TABLE(Ten NVARCHAR(200) PRIMARY KEY);
    INSERT INTO @NccSeed(Ten) VALUES
      (N'Công ty CP Phát hành sách TP.HCM - FAHASA'),
      (N'Nhà sách Phương Nam'),
      (N'Tiki Trading'),
      (N'Nhà sách trực tuyến - đơn hàng học liệu CNTT'),
      (N'Nhà sách Cá Chép'), (N'Nhà sách Trí Việt');
    DECLARE @NccBase BIGINT;
    SELECT @NccBase=ISNULL(MAX(TRY_CONVERT(BIGINT,SUBSTRING(MaNhaCungCap,4,27))),0)
    FROM dbo.NhaCungCap WITH (UPDLOCK,HOLDLOCK) WHERE MaNhaCungCap LIKE N'NCC[0-9]%';
    INSERT dbo.NhaCungCap(MaNhaCungCap,TenNhaCungCap)
    SELECT N'NCC'+RIGHT(N'000000'+CONVERT(NVARCHAR(20),@NccBase+ROW_NUMBER() OVER(ORDER BY names.Ten)),6),names.Ten
    FROM @NccSeed names
    WHERE NOT EXISTS (SELECT 1 FROM dbo.NhaCungCap catalog WITH(UPDLOCK,HOLDLOCK)
                      WHERE catalog.TenNhaCungCap=names.Ten COLLATE Latin1_General_100_CI_AS);

    /* ============================================================
       16. PHIẾU NHẬP SÁCH
       ============================================================ */

    INSERT INTO dbo.PhieuNhapSach
    (
        MaPhieuNhap,
        NgayNhap,
        NhaCungCap,
        TongTien,
        NguoiTaoId,
        GhiChu
    )
    VALUES
    (
        N'PN2026-001',
        DATEADD(MONTH,-6,CAST(GETDATE() AS DATE)),
        N'Công ty CP Phát hành sách TP.HCM - FAHASA',
        0,
        @U_Kho,
        N'Nhập bổ sung nhóm sách kỹ nghệ phần mềm.'
    ),
    (
        N'PN2026-002',
        DATEADD(MONTH,-5,CAST(GETDATE() AS DATE)),
        N'Nhà sách Phương Nam',
        0,
        @U_Kho,
        N'Nhập sách C#, .NET, SQL và hệ thống dữ liệu.'
    ),
    (
        N'PN2026-003',
        DATEADD(MONTH,-4,CAST(GETDATE() AS DATE)),
        N'Tiki Trading',
        0,
        @U_Kho,
        N'Nhập sách lập trình và thuật toán.'
    ),
    (
        N'PN2026-004',
        DATEADD(MONTH,-3,CAST(GETDATE() AS DATE)),
        N'Nhà sách trực tuyến - đơn hàng học liệu CNTT',
        0,
        @U_Kho,
        N'Nhập sách AI, web và kỹ năng phát triển phần mềm.'
    );


    DECLARE @Import TABLE
    (
        MaPhieuNhap NVARCHAR(50),
        ISBN NVARCHAR(20),
        SoLuong INT,
        DonGia DECIMAL(18,2)
    );

    INSERT INTO @Import VALUES
    (N'PN2026-001', N'9780132350884',  3, 520000),
    (N'PN2026-001', N'9780135957059',  3, 560000),
    (N'PN2026-001', N'9780201633610',  3, 640000),
    (N'PN2026-001', N'9781492078005',  3, 760000),

    (N'PN2026-002', N'9781617294532',  3, 690000),
    (N'PN2026-002', N'9781617298363',  3, 760000),
    (N'PN2026-002', N'9781492057611',  3, 590000),
    (N'PN2026-002', N'9781449373320',  3, 720000),

    (N'PN2026-003', N'9780134757599',  3, 650000),
    (N'PN2026-003', N'9780134685991',  3, 690000),
    (N'PN2026-003', N'9781718502703',  3, 610000),
    (N'PN2026-003', N'9780262046305',  3, 1100000),

    (N'PN2026-004', N'9780134610993',  3, 1250000),
    (N'PN2026-004', N'9781118008188',  3, 520000),
    (N'PN2026-004', N'9781118531648',  3, 580000),
    (N'PN2026-004', N'9780735619678',  3, 790000);


    INSERT INTO dbo.ChiTietPhieuNhap
    (
        PhieuNhapSachId,
        DauSachId,
        SoLuong,
        DonGia
    )
    SELECT
        pn.Id,
        ds.Id,
        i.SoLuong,
        i.DonGia
    FROM @Import i
    JOIN dbo.PhieuNhapSach pn
        ON pn.MaPhieuNhap=i.MaPhieuNhap
    JOIN dbo.DauSach ds
        ON ds.ISBN=i.ISBN;


    UPDATE pn
    SET TongTien =
    (
        SELECT SUM(ct.SoLuong * ct.DonGia)
        FROM dbo.ChiTietPhieuNhap ct
        WHERE ct.PhieuNhapSachId=pn.Id
    )
    FROM dbo.PhieuNhapSach pn;


    /* ============================================================
       17. SINH 48 BẢN SÁCH
       MỖI ĐẦU SÁCH 3 BẢN
       ============================================================ */

    DECLARE @Shelf TABLE
    (
        ISBN NVARCHAR(20),
        MaViTri NVARCHAR(50)
    );

    INSERT INTO @Shelf VALUES
    (N'9780132350884', N'T02-CNTT-D01-K01-N01'),
    (N'9780135957059', N'T02-CNTT-D01-K01-N01'),
    (N'9780201633610', N'T02-CNTT-D01-K02-N01'),
    (N'9781492078005', N'T02-CNTT-D01-K02-N01'),
    (N'9781617294532', N'T02-CNTT-D01-K01-N01'),
    (N'9781617298363', N'T02-DATA-D02-K01-N01'),
    (N'9781492057611', N'T02-DATA-D02-K01-N01'),
    (N'9781449373320', N'T02-DATA-D02-K01-N01'),
    (N'9780134757599', N'T02-CNTT-D01-K02-N01'),
    (N'9780134685991', N'T02-CNTT-D01-K01-N01'),
    (N'9781718502703', N'T02-CNTT-D01-K01-N01'),
    (N'9780262046305', N'T02-CS-D03-K01-N01'),
    (N'9780134610993', N'T03-AI-D01-K01-N01'),
    (N'9781118008188', N'T02-WEB-D04-K01-N01'),
    (N'9781118531648', N'T02-WEB-D04-K01-N01'),
    (N'9780735619678', N'T02-CNTT-D01-K01-N01');


    DECLARE
        @CTPN INT,
        @DauSach INT,
        @SoLuong INT,
        @DonGia DECIMAL(18,2),
        @ISBN NVARCHAR(20),
        @NgayNhap DATE,
        @MaViTri NVARCHAR(50),
        @ViTriId INT,
        @I INT,
        @Seq INT = 0;


    DECLARE CopyCursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT
        ct.Id,
        ct.DauSachId,
        ct.SoLuong,
        ct.DonGia,
        ds.ISBN,
        pn.NgayNhap
    FROM dbo.ChiTietPhieuNhap ct
    JOIN dbo.DauSach ds ON ds.Id=ct.DauSachId
    JOIN dbo.PhieuNhapSach pn ON pn.Id=ct.PhieuNhapSachId
    ORDER BY ct.Id;


    OPEN CopyCursor;

    FETCH NEXT FROM CopyCursor
    INTO @CTPN,@DauSach,@SoLuong,@DonGia,@ISBN,@NgayNhap;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SELECT @MaViTri=MaViTri
        FROM @Shelf
        WHERE ISBN=@ISBN;

        SELECT @ViTriId=Id
        FROM dbo.ViTriSach
        WHERE MaViTri=@MaViTri;

        SET @I=1;

        WHILE @I<=@SoLuong
        BEGIN
            SET @Seq=@Seq+1;

            INSERT INTO dbo.BanSach
            (
                DauSachId,
                ChiTietPhieuNhapId,
                MaBanSach,
                MaVach,
                ViTriSachId,
                TrangThai,
                NgayNhap,
                GiaNhap,
                TinhTrang,
                GhiChu
            )
            VALUES
            (
                @DauSach,
                @CTPN,
                N'BS' + RIGHT(N'000000' + CONVERT(NVARCHAR(6),@Seq),6),
                N'893' + RIGHT(N'0000000000' + CONVERT(NVARCHAR(10),@Seq),10),
                @ViTriId,
                1,
                @NgayNhap,
                @DonGia,
                N'Tốt',
                NULL
            );

            SET @I=@I+1;
        END;

        FETCH NEXT FROM CopyCursor
        INTO @CTPN,@DauSach,@SoLuong,@DonGia,@ISBN,@NgayNhap;
    END;

    CLOSE CopyCursor;
    DEALLOCATE CopyCursor;


    /* Một bản Design Patterns chỉ đọc tại thư viện */
    UPDATE dbo.BanSach
    SET ViTriSachId =
    (
        SELECT Id FROM dbo.ViTriSach WHERE MaViTri=N'T01-THAMKHAO-D01-K01-N01'
    ),
    GhiChu=N'Bản tham khảo, chỉ sử dụng tại phòng đọc.'
    WHERE MaBanSach=N'BS000009';


    /* Tình trạng bản sách sau kiểm kê */
    UPDATE dbo.BanSach
    SET TrangThai=3,
        TinhTrang=N'Bìa bong, đang chờ sửa',
        GhiChu=N'Tạm ngừng cho mượn để sửa chữa.'
    WHERE MaBanSach=N'BS000012';

    UPDATE dbo.BanSach
    SET TrangThai=5,
        TinhTrang=N'Cũ, xuống cấp',
        GhiChu=N'Đã hủy khỏi lưu thông do xuống cấp.'
    WHERE MaBanSach=N'BS000030';

    UPDATE dbo.BanSach
    SET ViTriSachId=(SELECT Id FROM dbo.ViTriSach WHERE MaViTri=N'T01-XULY-D01-K01-N01'),
        GhiChu=N'Bản lưu kho chờ phân loại vị trí; trạng thái nghiệp vụ vẫn Có sẵn.'
    WHERE MaBanSach=N'BS000048';


    /* ============================================================
       18. ĐỘC GIẢ
       GioiTinh: 1 Nam, 2 Nữ
       TrangThai: 1 đang hoạt động, 0 ngừng hoạt động
       ============================================================ */

    INSERT INTO dbo.DocGia
    (
        NguoiDungId,
        MaDocGia,
        HoTen,
        NgaySinh,
        GioiTinh,
        SoDienThoai,
        Email,
        DiaChi,
        TrangThai
    )
    VALUES
    (@U_DocGia1,N'DG000001',N'Nguyễn Minh Khang','2004-04-18',1,N'0911000001',N'minhkhang@sv.thuvien.local',N'Thủ Đức, TP. Hồ Chí Minh',1),
    (@U_DocGia2,N'DG000002',N'Trần Ngọc Mai',   '2004-11-03',2,N'0911000002',N'ngocmai@sv.thuvien.local',N'Dĩ An, Bình Dương',1),
    (@U_DocGia3,N'DG000003',N'Lê Hoàng Phúc',  '2003-07-22',1,N'0911000003',N'hoangphuc@sv.thuvien.local',N'Thủ Đức, TP. Hồ Chí Minh',1),

    (NULL,N'DG000004',N'Phạm Thùy Linh',    '2005-02-15',2,N'0911000004',N'thuylinh@sv.thuvien.local',N'Bình Thạnh, TP. Hồ Chí Minh',1),
    (NULL,N'DG000005',N'Võ Quốc Bảo',       '2003-09-27',1,N'0911000005',N'quocbao@sv.thuvien.local',N'Gò Vấp, TP. Hồ Chí Minh',1),
    (NULL,N'DG000006',N'Đặng Khánh Vy',     '2005-12-09',2,N'0911000006',N'khanhvy@sv.thuvien.local',N'Quận 12, TP. Hồ Chí Minh',1),
    (NULL,N'DG000007',N'Bùi Gia Huy',       '2004-06-01',1,N'0911000007',N'giahuy@sv.thuvien.local',N'Biên Hòa, Đồng Nai',1),
    (NULL,N'DG000008',N'Nguyễn Thanh Trúc', '2005-01-28',2,N'0911000008',N'thanhtruc@sv.thuvien.local',N'Thủ Đức, TP. Hồ Chí Minh',1),
    (NULL,N'DG000009',N'Trương Anh Tuấn',   '2002-08-11',1,N'0911000009',N'anhtuan@sv.thuvien.local',N'Quận 9, TP. Hồ Chí Minh',1),
    (NULL,N'DG000010',N'Hồ Mỹ Duyên',       '2004-03-05',2,N'0911000010',N'myduyen@sv.thuvien.local',N'Quận 3, TP. Hồ Chí Minh',1),

    (NULL,N'DG000011',N'Đỗ Thành Đạt',      '2003-10-20',1,N'0911000011',N'thanhdat@sv.thuvien.local',N'Tân Bình, TP. Hồ Chí Minh',0),
    (NULL,N'DG000012',N'Nguyễn Ngọc Hân',   '2005-05-17',2,N'0911000012',N'ngochn@sv.thuvien.local',N'Bình Dương',0),

    (NULL,N'DG000013',N'Phan Minh Quân',    '2004-12-12',1,N'0911000013',N'minhquan@sv.thuvien.local',N'Thủ Đức, TP. Hồ Chí Minh',1),
    (NULL,N'DG000014',N'Lâm Thảo Nhi',      '2005-08-30',2,N'0911000014',N'thaonhi@sv.thuvien.local',N'Quận 7, TP. Hồ Chí Minh',1);


    DECLARE @DG1 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000001');
    DECLARE @DG2 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000002');
    DECLARE @DG3 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000003');
    DECLARE @DG4 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000004');
    DECLARE @DG5 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000005');
    DECLARE @DG6 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000006');
    DECLARE @DG7 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000007');
    DECLARE @DG8 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000008');
    DECLARE @DG9 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000009');
    DECLARE @DG10 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000010');
    DECLARE @DG11 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000011');
    DECLARE @DG12 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000012');
    DECLARE @DG13 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000013');
    DECLARE @DG14 INT=(SELECT Id FROM dbo.DocGia WHERE MaDocGia=N'DG000014');


    /* Lịch sử trạng thái cho các độc giả đang ngừng hoạt động */
    INSERT INTO dbo.LichSuTrangThaiDocGia
    (DocGiaId,TrangThaiCu,TrangThaiMoi,LyDo,NgayThayDoi,NguoiThucHienId)
    VALUES
    (@DG11,1,0,N'Ngừng hoạt động theo yêu cầu quản lý',DATEADD(DAY,-5,GETDATE()),@U_MuonTra),
    (@DG12,1,0,N'Không còn nhu cầu sử dụng thư viện',DATEADD(DAY,-12,GETDATE()),@U_MuonTra);


    /* ============================================================
       19. THẺ THƯ VIỆN
       TrangThai:
       1 Đang hoạt động
       0 Ngừng hoạt động

       Ngày hết hạn được kiểm tra riêng, không phải trạng thái.

       Các thẻ bổ sung được tạo sau khi các phiếu gốc đã liên kết đúng số thẻ.
       ============================================================ */

    DECLARE @InitialCards TABLE
    (
        MaDocGia NVARCHAR(50),
        SoThe NVARCHAR(50),
        NgayCap DATE,
        NgayHetHan DATE,
        TrangThai TINYINT,
        GhiChu NVARCHAR(500)
    );

    INSERT INTO @InitialCards VALUES
    (N'DG000001',N'THE0001',DATEADD(MONTH,-5,CAST(GETDATE() AS DATE)), DATEADD(MONTH, 7,CAST(GETDATE() AS DATE)),1,N'Thẻ sinh viên'),
    (N'DG000002',N'THE0002',DATEADD(MONTH,-6,CAST(GETDATE() AS DATE)), DATEADD(MONTH, 6,CAST(GETDATE() AS DATE)),1,N'Thẻ sinh viên'),

    -- Đã gia hạn một lần
    (N'DG000003',N'THE0003',DATEADD(MONTH,-15,CAST(GETDATE() AS DATE)),DATEADD(MONTH, 9,CAST(GETDATE() AS DATE)),1,N'Thẻ đã gia hạn'),

    -- Đã từng ngừng hoạt động rồi kích hoạt lại
    (N'DG000004',N'THE0004',DATEADD(MONTH,-8,CAST(GETDATE() AS DATE)), DATEADD(MONTH, 4,CAST(GETDATE() AS DATE)),1,N'Thẻ đang hoạt động'),

    -- Đang ngừng hoạt động
    (N'DG000005',N'THE0005',DATEADD(MONTH,-6,CAST(GETDATE() AS DATE)), DATEADD(MONTH, 6,CAST(GETDATE() AS DATE)),0,N'Ngừng hoạt động do còn khoản phạt chưa xử lý'),

    -- Hết hạn theo NgayHetHan nhưng trạng thái dữ liệu vẫn đang hoạt động
    (N'DG000006',N'THE0006',DATEADD(MONTH,-13,CAST(GETDATE() AS DATE)),DATEADD(MONTH,-1,CAST(GETDATE() AS DATE)),1,N'Thẻ đã hết hạn theo ngày'),

    (N'DG000008',N'THE0007',DATEADD(MONTH,-4,CAST(GETDATE() AS DATE)), DATEADD(MONTH, 8,CAST(GETDATE() AS DATE)),1,N'Thẻ sinh viên'),
    (N'DG000009',N'THE0008',DATEADD(MONTH,-3,CAST(GETDATE() AS DATE)), DATEADD(MONTH, 9,CAST(GETDATE() AS DATE)),1,N'Thẻ sinh viên'),
    (N'DG000010',N'THE0009',DATEADD(MONTH,-7,CAST(GETDATE() AS DATE)),DATEADD(MONTH, 5,CAST(GETDATE() AS DATE)),1,N'Thẻ sinh viên'),

    -- Độc giả ngừng hoạt động và thẻ cũng ngừng hoạt động
    (N'DG000011',N'THE0010',DATEADD(MONTH,-5,CAST(GETDATE() AS DATE)),DATEADD(MONTH, 7,CAST(GETDATE() AS DATE)),0,N'Độc giả ngừng hoạt động'),

    -- Độc giả ngừng hoạt động, thẻ cũng ngừng hoạt động
    (N'DG000012',N'THE0011',DATEADD(MONTH,-5,CAST(GETDATE() AS DATE)),DATEADD(MONTH, 7,CAST(GETDATE() AS DATE)),0,N'Độc giả ngừng hoạt động'),

    -- Sắp hết hạn trong 15 ngày
    (N'DG000014',N'THE0012',DATEADD(DAY,-350,CAST(GETDATE() AS DATE)),DATEADD(DAY,15,CAST(GETDATE() AS DATE)),1,N'Thẻ sắp hết hạn');


    INSERT INTO dbo.TheDocGia
    (
        DocGiaId,
        SoThe,
        NgayCap,
        NgayHetHan,
        TrangThai,
        NguoiCapId,
        GhiChu
    )
    SELECT
        dg.Id,
        c.SoThe,
        c.NgayCap,
        c.NgayHetHan,
        c.TrangThai,
        @U_MuonTra,
        c.GhiChu
    FROM @InitialCards c
    JOIN dbo.DocGia dg ON dg.MaDocGia=c.MaDocGia;


    /* ============================================================
       20. LỊCH SỬ THẺ
       HanhDong:
       1 cấp
       2 gia hạn
       3 ngừng hoạt động
       4 kích hoạt lại
       ============================================================ */

    -- Lịch sử cấp ban đầu
    INSERT INTO dbo.LichSuTheDocGia
    (
        TheDocGiaId,
        HanhDong,
        NgayHetHanCu,
        NgayHetHanMoi,
        TrangThaiCu,
        TrangThaiMoi,
        LyDo,
        NguoiThucHienId,
        ThoiGianThucHien
    )
    SELECT
        td.Id,
        1,
        NULL,
        CASE
            WHEN td.SoThe=N'THE0003'
                THEN DATEADD(MONTH,12,td.NgayCap)
            ELSE td.NgayHetHan
        END,
        NULL,
        1,
        N'Cấp thẻ thư viện lần đầu',
        @U_MuonTra,
        DATEADD(HOUR,9,CAST(td.NgayCap AS DATETIME2))
    FROM dbo.TheDocGia td;


    -- DG3 gia hạn thẻ
    INSERT INTO dbo.LichSuTheDocGia
    (
        TheDocGiaId,
        HanhDong,
        NgayHetHanCu,
        NgayHetHanMoi,
        TrangThaiCu,
        TrangThaiMoi,
        LyDo,
        NguoiThucHienId,
        ThoiGianThucHien
    )
    SELECT
        Id,
        2,
        DATEADD(MONTH,12,NgayCap),
        NgayHetHan,
        1,
        1,
        N'Gia hạn thẻ thêm 12 tháng',
        @U_MuonTra,
        DATEADD(MONTH,-3,GETDATE())
    FROM dbo.TheDocGia
    WHERE SoThe=N'THE0003';


    -- DG4 từng ngừng hoạt động rồi kích hoạt lại
    INSERT INTO dbo.LichSuTheDocGia
    (
        TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,
        LyDo,NguoiThucHienId,ThoiGianThucHien
    )
    SELECT Id,3,1,0,
           N'Ngừng hoạt động để xác minh thông tin độc giả',
           @U_MuonTra,
           DATEADD(DAY,-20,GETDATE())
    FROM dbo.TheDocGia
    WHERE SoThe=N'THE0004';

    INSERT INTO dbo.LichSuTheDocGia
    (
        TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,
        LyDo,NguoiThucHienId,ThoiGianThucHien
    )
    SELECT Id,4,0,1,
           N'Đã xác minh thông tin và kích hoạt lại thẻ',
           @U_MuonTra,
           DATEADD(DAY,-18,GETDATE())
    FROM dbo.TheDocGia
    WHERE SoThe=N'THE0004';


    -- DG5 ngừng hoạt động do khoản phạt
    INSERT INTO dbo.LichSuTheDocGia
    (
        TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,
        LyDo,NguoiThucHienId,ThoiGianThucHien
    )
    SELECT Id,3,1,0,
           N'Ngừng hoạt động do còn khoản phạt chưa xử lý',
           @U_MuonTra,
           DATEADD(DAY,-2,GETDATE())
    FROM dbo.TheDocGia
    WHERE SoThe=N'THE0005';


    -- DG11 ngừng hoạt động
    INSERT INTO dbo.LichSuTheDocGia
    (
        TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,
        LyDo,NguoiThucHienId,ThoiGianThucHien
    )
    SELECT Id,3,1,0,
           N'Độc giả ngừng hoạt động: Ngừng hoạt động theo yêu cầu quản lý',
           @U_MuonTra,
           DATEADD(DAY,-5,GETDATE())
    FROM dbo.TheDocGia
    WHERE SoThe=N'THE0010';


    -- DG12 ngừng hoạt động
    INSERT INTO dbo.LichSuTheDocGia
    (
        TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,
        LyDo,NguoiThucHienId,ThoiGianThucHien
    )
    SELECT Id,3,1,0,
           N'Độc giả ngừng hoạt động: Không còn nhu cầu sử dụng thư viện',
           @U_MuonTra,
           DATEADD(DAY,-12,GETDATE())
    FROM dbo.TheDocGia
    WHERE SoThe=N'THE0011';


    /* ============================================================
       21. BIẾN ID THẺ VÀ BẢN SÁCH DÙNG CHO NGHIỆP VỤ
       ============================================================ */

    DECLARE @THE1 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0001');
    DECLARE @THE2 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0002');
    DECLARE @THE3 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0003');
    DECLARE @THE4 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0004');
    DECLARE @THE5 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0005');
    DECLARE @THE8 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0007');
    DECLARE @THE9 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0008');
    DECLARE @THE10 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0009');
    DECLARE @THE14 INT=(SELECT Id FROM dbo.TheDocGia WHERE SoThe=N'THE0012');

    DECLARE @BS1 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000001');
    DECLARE @BS4 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000004');
    DECLARE @BS13 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000013');
    DECLARE @BS16 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000016');
    DECLARE @BS19 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000019');
    DECLARE @BS22 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000022');
    DECLARE @BS23 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000023');
    DECLARE @BS24 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000024');
    DECLARE @BS25 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000025');
    DECLARE @BS31 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000031');
    DECLARE @BS37 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000037');
    DECLARE @BS40 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000040');
    DECLARE @BS43 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000043');
    DECLARE @BS46 INT=(SELECT Id FROM dbo.BanSach WHERE MaBanSach=N'BS000046');


    /* ============================================================
       22. PHIẾU MƯỢN ĐANG HOẠT ĐỘNG
       ============================================================ */

    -- DG1: mượn 2 cuốn
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000001',@THE1,DATEADD(DAY,-7,GETDATE()),
        1,@U_MuonTra,N'Mượn phục vụ học tập học kỳ.'
    );

    DECLARE @PM1 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000001');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM1,@BS1,DATEADD(DAY,7,CAST(GETDATE() AS DATE)),0),
    (@PM1,@BS4,DATEADD(DAY,2,CAST(GETDATE() AS DATE)),0);


    -- DG2: một cuốn quá hạn 5 ngày
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000002',@THE2,DATEADD(DAY,-19,GETDATE()),
        1,@U_MuonTra,N'Mượn sách C# chuyên sâu.'
    );

    DECLARE @PM2 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000002');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (
        @PM2,@BS13,DATEADD(DAY,-5,CAST(GETDATE() AS DATE)),0
    );


    -- DG3: đã gia hạn một lần
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000003',@THE3,DATEADD(DAY,-13,GETDATE()),
        1,@U_MuonTra,N'Mượn Entity Framework Core.'
    );

    DECLARE @PM3 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000003');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,
        SoLanGiaHan,NgayGiaHanCuoi
    )
    VALUES
    (
        @PM3,@BS16,
        DATEADD(DAY,8,CAST(GETDATE() AS DATE)),
        1,
        DATEADD(DAY,-2,GETDATE())
    );


    -- DG8 mượn 2 bản Designing Data-Intensive Applications
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000004',@THE8,DATEADD(DAY,-8,GETDATE()),
        1,@U_MuonTra,N'Mượn tài liệu thiết kế hệ thống dữ liệu.'
    );

    DECLARE @PM4 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000004');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM4,@BS22,DATEADD(DAY,6,CAST(GETDATE() AS DATE)),0),
    (@PM4,@BS23,DATEADD(DAY,6,CAST(GETDATE() AS DATE)),0);


    -- DG1 mượn bản DDIA còn lại
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000005',@THE1,DATEADD(DAY,-4,GETDATE()),
        1,@U_MuonTra,N'Mượn thêm tài liệu backend.'
    );

    DECLARE @PM5 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000005');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM5,@BS24,DATEADD(DAY,10,CAST(GETDATE() AS DATE)),0);


    /* ============================================================
       23. PHIẾU MƯỢN LỊCH SỬ + PHIẾU TRẢ
       ============================================================ */

    -- PM6: DG10 trả quá hạn 4 ngày
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000006',@THE10,DATEADD(DAY,-20,GETDATE()),
        2,@U_MuonTra,N'Mượn sách Learning SQL.'
    );

    DECLARE @PM6 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000006');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM6,@BS19,DATEADD(DAY,-6,CAST(GETDATE() AS DATE)),0);

    DECLARE @CTM6 INT=
    (
        SELECT Id FROM dbo.ChiTietPhieuMuon
        WHERE PhieuMuonId=@PM6 AND BanSachId=@BS19
    );

    INSERT INTO dbo.PhieuTra
    (
        MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu
    )
    VALUES
    (
        N'PT000001',@PM6,DATEADD(DAY,-2,GETDATE()),
        @U_MuonTra,N'Sách nguyên vẹn.'
    );

    DECLARE @PT1 INT=(SELECT Id FROM dbo.PhieuTra WHERE MaPhieuTra=N'PT000001');

    INSERT INTO dbo.ChiTietPhieuTra
    (
        PhieuTraId,ChiTietPhieuMuonId,
        TrangThaiTra,TinhTrangKhiTra,TinhTrang,GhiChu
    )
    VALUES
    (
        @PT1,@CTM6,1,1,N'Bình thường',N'Không phát hiện hư hỏng.'
    );


    -- PM7: DG5 trả sách hư hỏng
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000007',@THE5,DATEADD(DAY,-45,GETDATE()),
        2,@U_MuonTra,N'Mượn sách Refactoring.'
    );

    DECLARE @PM7 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000007');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM7,@BS25,DATEADD(DAY,-31,CAST(GETDATE() AS DATE)),0);

    DECLARE @CTM7 INT=
    (
        SELECT Id FROM dbo.ChiTietPhieuMuon
        WHERE PhieuMuonId=@PM7 AND BanSachId=@BS25
    );

    INSERT INTO dbo.PhieuTra
    (
        MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu
    )
    VALUES
    (
        N'PT000002',@PM7,DATEADD(DAY,-33,GETDATE()),
        @U_MuonTra,N'Phát hiện sách bị hư phần gáy.'
    );

    DECLARE @PT2 INT=(SELECT Id FROM dbo.PhieuTra WHERE MaPhieuTra=N'PT000002');

    INSERT INTO dbo.ChiTietPhieuTra
    (
        PhieuTraId,ChiTietPhieuMuonId,
        TrangThaiTra,TinhTrangKhiTra,TinhTrang,GhiChu
    )
    VALUES
    (
        @PT2,@CTM7,2,2,
        N'Hư hỏng nhẹ',
        N'Gáy sách bong và một số trang bị nhăn.'
    );


    -- PM8: DG4 làm mất sách
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000008',@THE4,DATEADD(DAY,-75,GETDATE()),
        2,@U_MuonTra,N'Mượn Artificial Intelligence.'
    );

    DECLARE @PM8 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000008');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM8,@BS37,DATEADD(DAY,-61,CAST(GETDATE() AS DATE)),0);

    DECLARE @CTM8 INT=
    (
        SELECT Id FROM dbo.ChiTietPhieuMuon
        WHERE PhieuMuonId=@PM8 AND BanSachId=@BS37
    );

    INSERT INTO dbo.PhieuTra
    (
        MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu
    )
    VALUES
    (
        N'PT000003',@PM8,DATEADD(DAY,-62,GETDATE()),
        @U_MuonTra,N'Độc giả báo mất sách và thực hiện bồi thường.'
    );

    DECLARE @PT3 INT=(SELECT Id FROM dbo.PhieuTra WHERE MaPhieuTra=N'PT000003');

    INSERT INTO dbo.ChiTietPhieuTra
    (
        PhieuTraId,ChiTietPhieuMuonId,
        TrangThaiTra,TinhTrangKhiTra,TinhTrang,GhiChu
    )
    VALUES
    (
        @PT3,@CTM8,3,4,
        N'Mất',
        N'Không thu hồi được bản sách.'
    );


    -- PM9: DG3 trả đúng hạn
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000009',@THE3,DATEADD(DAY,-105,GETDATE()),
        2,@U_MuonTra,N'Mượn Python Crash Course.'
    );

    DECLARE @PM9 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000009');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM9,@BS31,DATEADD(DAY,-91,CAST(GETDATE() AS DATE)),0);

    DECLARE @CTM9 INT=
    (
        SELECT Id FROM dbo.ChiTietPhieuMuon
        WHERE PhieuMuonId=@PM9 AND BanSachId=@BS31
    );

    INSERT INTO dbo.PhieuTra
    (
        MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu
    )
    VALUES
    (
        N'PT000004',@PM9,DATEADD(DAY,-95,GETDATE()),
        @U_MuonTra,N'Trả sách đúng hạn.'
    );

    DECLARE @PT4 INT=(SELECT Id FROM dbo.PhieuTra WHERE MaPhieuTra=N'PT000004');

    INSERT INTO dbo.ChiTietPhieuTra
    (
        PhieuTraId,ChiTietPhieuMuonId,
        TrangThaiTra,TinhTrangKhiTra,TinhTrang
    )
    VALUES
    (@PT4,@CTM9,1,1,N'Bình thường');


    -- PM10: mượn sau khi bản sách đã nhập và thẻ đã được cấp.
    DECLARE @PM10Start DATE =
    (
        SELECT CASE WHEN b.NgayNhap>t.NgayCap THEN b.NgayNhap ELSE t.NgayCap END
        FROM dbo.BanSach b CROSS JOIN dbo.TheDocGia t
        WHERE b.Id=@BS40 AND t.Id=@THE9
    );
    DECLARE @PM10Days INT=(SELECT TRY_CONVERT(int,GiaTri) FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N'SO_NGAY_MUON_MAC_DINH');
    -- DG9 trả trễ một ngày, được miễn khoản phạt.
    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000010',@THE9,DATEADD(hour,10,CONVERT(datetime2,@PM10Start)),
        2,@U_MuonTra,N'Mượn HTML and CSS.'
    );

    DECLARE @PM10 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000010');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM10,@BS40,DATEADD(day,@PM10Days,@PM10Start),0);

    DECLARE @CTM10 INT=
    (
        SELECT Id FROM dbo.ChiTietPhieuMuon
        WHERE PhieuMuonId=@PM10 AND BanSachId=@BS40
    );

    INSERT INTO dbo.PhieuTra
    (
        MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu
    )
    VALUES
    (
        N'PT000005',@PM10,DATEADD(day,@PM10Days+1,DATEADD(hour,10,CONVERT(datetime2,@PM10Start))),
        @U_MuonTra,N'Trả trễ một ngày.'
    );

    DECLARE @PT5 INT=(SELECT Id FROM dbo.PhieuTra WHERE MaPhieuTra=N'PT000005');

    INSERT INTO dbo.ChiTietPhieuTra
    (
        PhieuTraId,ChiTietPhieuMuonId,
        TrangThaiTra,TinhTrangKhiTra,TinhTrang
    )
    VALUES
    (@PT5,@CTM10,1,1,N'Bình thường');


    /* ============================================================
       24. TRẢ MỘT PHẦN
       DG14 mượn hai cuốn, mới trả một cuốn
       ============================================================ */

    INSERT INTO dbo.PhieuMuon
    (
        MaPhieuMuon,TheDocGiaId,NgayMuon,
        TrangThai,NguoiTaoId,GhiChu
    )
    VALUES
    (
        N'PM000011',@THE14,DATEADD(DAY,-10,GETDATE()),
        1,@U_MuonTra,N'Mượn hai sách lập trình, đã trả một cuốn.'
    );

    DECLARE @PM11 INT=(SELECT Id FROM dbo.PhieuMuon WHERE MaPhieuMuon=N'PM000011');

    INSERT INTO dbo.ChiTietPhieuMuon
    (
        PhieuMuonId,BanSachId,HanTra,SoLanGiaHan
    )
    VALUES
    (@PM11,@BS43,DATEADD(DAY,4,CAST(GETDATE() AS DATE)),0),
    (@PM11,@BS46,DATEADD(DAY,4,CAST(GETDATE() AS DATE)),0);

    DECLARE @CTM11_1 INT=
    (
        SELECT Id FROM dbo.ChiTietPhieuMuon
        WHERE PhieuMuonId=@PM11 AND BanSachId=@BS43
    );

    INSERT INTO dbo.PhieuTra
    (
        MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu
    )
    VALUES
    (
        N'PT000006',@PM11,DATEADD(DAY,-2,GETDATE()),
        @U_MuonTra,N'Trả một phần phiếu mượn.'
    );

    DECLARE @PT6 INT=(SELECT Id FROM dbo.PhieuTra WHERE MaPhieuTra=N'PT000006');

    INSERT INTO dbo.ChiTietPhieuTra
    (
        PhieuTraId,ChiTietPhieuMuonId,
        TrangThaiTra,TinhTrangKhiTra,TinhTrang,GhiChu
    )
    VALUES
    (
        @PT6,@CTM11_1,1,1,N'Bình thường',
        N'Bản còn lại trong phiếu chưa trả.'
    );


    /* ============================================================
       25. ĐỒNG BỘ TRẠNG THÁI CÁC BẢN SÁCH
       ============================================================ */

    -- Đang mượn
    UPDATE dbo.BanSach
    SET TrangThai=2
    WHERE Id IN
    (
        @BS1,@BS4,@BS13,@BS16,
        @BS22,@BS23,@BS24,@BS46
    );

    -- Đã trả bình thường
    UPDATE dbo.BanSach
    SET TrangThai=1,
        TinhTrang=N'Tốt'
    WHERE Id IN
    (
        @BS19,@BS31,@BS40,@BS43
    );

    -- Bị hư khi trả
    UPDATE dbo.BanSach
    SET TrangThai=3,
        TinhTrang=N'Gáy sách bong và một số trang bị nhăn',
        GhiChu=N'Chờ sửa chữa trước khi đưa vào lưu thông.'
    WHERE Id=@BS25;

    -- Mất
    UPDATE dbo.BanSach
    SET TrangThai=4,
        TinhTrang=N'Mất',
        GhiChu=N'Độc giả đã xác nhận mất và bồi thường.'
    WHERE Id=@BS37;

    /* Lịch sử trạng thái mẫu cho Phase 4. */
    INSERT INTO dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId)
    VALUES
      (@BS25,2,3,N'Trả sách',N'Hư hỏng nhẹ: Gáy sách bong và một số trang bị nhăn.',@U_MuonTra),
      (@BS37,2,4,N'Báo mất khi mượn',N'Không thu hồi được bản sách.',@U_MuonTra);

    INSERT INTO dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId)
    SELECT Id,1,5,N'Hủy bản sách',N'Bản sách cũ, xuống cấp và đã loại khỏi lưu thông.',@U_Admin
    FROM dbo.BanSach WHERE MaBanSach=N'BS000030';


    /* ============================================================
       26. KHOẢN PHẠT - PHASE 5
       LoaiPhat: 1 quá hạn, 2 hư hỏng nhẹ, 3 hư hỏng nặng, 4 mất sách.
       TrangThai: 1 chưa thanh toán, 2 đã thanh toán.
       ============================================================ */

    DECLARE @CTT1 INT=(SELECT Id FROM dbo.ChiTietPhieuTra WHERE PhieuTraId=@PT1 AND ChiTietPhieuMuonId=@CTM6);
    DECLARE @CTT2 INT=(SELECT Id FROM dbo.ChiTietPhieuTra WHERE PhieuTraId=@PT2 AND ChiTietPhieuMuonId=@CTM7);
    DECLARE @CTT3 INT=(SELECT Id FROM dbo.ChiTietPhieuTra WHERE PhieuTraId=@PT3 AND ChiTietPhieuMuonId=@CTM8);
    DECLARE @GiaBS37 DECIMAL(18,2)=(SELECT GiaNhap FROM dbo.BanSach WHERE Id=@BS37);

    -- Quá hạn 4 ngày x 5.000 = 20.000.
    INSERT INTO dbo.KhoanPhat
    (MaKhoanPhat,DocGiaId,PhieuMuonId,ChiTietPhieuMuonId,BanSachId,ChiTietPhieuTraId,LoaiPhat,SoTien,LyDo,TrangThai,NgayTao,
     GiaTriBanSachSnapshot,SoNgayQuaHan,MucPhatSnapshot,NguonTuDong,NguoiTaoId)
    SELECT N'KP000001',@DG10,@PM6,@CTM6,@BS19,@CTT1,1,20000,
           N'Trả Learning SQL quá hạn 4 ngày, mức phạt 5.000đ/ngày.',1,DATEADD(DAY,-2,GETDATE()),
           GiaNhap,4,5000,1,@U_MuonTra
    FROM dbo.BanSach WHERE Id=@BS19;

    -- Hư hỏng nhẹ lấy mức cố định từ Quy định thư viện tại thời điểm phát sinh.
    INSERT INTO dbo.KhoanPhat
    (MaKhoanPhat,DocGiaId,PhieuMuonId,ChiTietPhieuMuonId,BanSachId,ChiTietPhieuTraId,LoaiPhat,SoTien,LyDo,TrangThai,NgayTao,
     GiaTriBanSachSnapshot,MucPhatSnapshot,NguonTuDong,NguoiTaoId)
    SELECT N'KP000002',@DG5,@PM7,@CTM7,@BS25,@CTT2,2,20000,
           N'Hư hỏng nhẹ: Gáy sách bong và một số trang bị nhăn.',1,DATEADD(DAY,-33,GETDATE()),
           GiaNhap,20000,1,@U_MuonTra
    FROM dbo.BanSach WHERE Id=@BS25;

    -- Mất sách: bồi thường đúng giá trị của bản sách và snapshot số tiền.
    INSERT INTO dbo.KhoanPhat
    (MaKhoanPhat,DocGiaId,PhieuMuonId,ChiTietPhieuMuonId,BanSachId,ChiTietPhieuTraId,LoaiPhat,SoTien,LyDo,TrangThai,NgayTao,
     GiaTriBanSachSnapshot,NguonTuDong,NguoiTaoId)
    VALUES
    (N'KP000003',@DG4,@PM8,@CTM8,@BS37,@CTT3,4,@GiaBS37,
     N'Mất sách: Độc giả làm mất bản sách Artificial Intelligence: A Modern Approach.',2,DATEADD(DAY,-62,GETDATE()),
     @GiaBS37,1,@U_MuonTra);


    /* ============================================================
       27. THANH TOÁN KHOẢN PHẠT
       PhuongThuc:
       1 tiền mặt
       2 chuyển khoản
       3 khác
       ============================================================ */

    DECLARE @KP3 INT =
        (SELECT Id FROM dbo.KhoanPhat WHERE MaKhoanPhat=N'KP000003');

    INSERT INTO dbo.ThanhToanPhat
    (
        KhoanPhatId,
        MaThanhToan,
        NgayThanhToan,
        SoTien,
        PhuongThucThanhToan,
        NguoiThuId,
        GhiChu
    )
    VALUES
    (
        @KP3,
        N'TT000001',
        DATEADD(DAY,-61,GETDATE()),
        (SELECT SoTien FROM dbo.KhoanPhat WHERE Id=@KP3),
        2,
        @U_MuonTra,
        N'Độc giả chuyển khoản đầy đủ khoản bồi thường mất sách.'
    );


    /* ============================================================
       HOÀN TẤT
       ============================================================ */

    COMMIT TRANSACTION;

    PRINT N'Đã nạp dữ liệu ban đầu của hệ thống thành công.';

END TRY
BEGIN CATCH

    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;

END CATCH;

GO

-- DỮ LIỆU BAN ĐẦU MỞ RỘNG: bổ sung sách, độc giả và giao dịch phục vụ hệ thống.
-- Không thay đổi schema, không xóa dữ liệu hiện có.
-- Ngày nghiệp vụ được xác định tương đối tại lần tạo database đầu tiên.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.LichSuTrangThaiBanSach') IS NULL OR COL_LENGTH(N'dbo.KhoanPhat',N'MucPhatSnapshot') IS NULL
 THROW 51000,N'Cần schema hiện tại của project trước khi nạp dữ liệu ban đầu.',1;
BEGIN TRY
BEGIN TRANSACTION;
DECLARE @lock int;
EXEC @lock=sys.sp_getapplock @Resource=N'QLTV.InitialData.v1',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=30000;
IF @lock<0 THROW 51001,N'Dữ liệu ban đầu đang được nạp ở phiên khác.',1;
DECLARE @today date=CONVERT(date,GETDATE());
DECLARE @NewRoles table(Id int PRIMARY KEY);

IF NOT EXISTS(SELECT 1 FROM VaiTro WHERE TenVaiTro=N'ADMIN') INSERT VaiTro(TenVaiTro,MoTa,TrangThai) OUTPUT INSERTED.Id INTO @NewRoles VALUES(N'ADMIN',N'Vai trò chuẩn của hệ thống',1);
IF NOT EXISTS(SELECT 1 FROM VaiTro WHERE TenVaiTro=N'QUANLYKHO') INSERT VaiTro(TenVaiTro,MoTa,TrangThai) OUTPUT INSERTED.Id INTO @NewRoles VALUES(N'QUANLYKHO',N'Vai trò chuẩn của hệ thống',1);
IF NOT EXISTS(SELECT 1 FROM VaiTro WHERE TenVaiTro=N'NHANVIEN_MUONTRA') INSERT VaiTro(TenVaiTro,MoTa,TrangThai) OUTPUT INSERTED.Id INTO @NewRoles VALUES(N'NHANVIEN_MUONTRA',N'Vai trò chuẩn của hệ thống',1);
IF NOT EXISTS(SELECT 1 FROM VaiTro WHERE TenVaiTro=N'DOCGIA') INSERT VaiTro(TenVaiTro,MoTa,TrangThai) OUTPUT INSERTED.Id INTO @NewRoles VALUES(N'DOCGIA',N'Vai trò chuẩn của hệ thống',1);
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'TRANGCHU_XEM') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'TRANGCHU_XEM',       N'Xem trang chủ',               N'Cho phép truy cập dashboard',                       N'TRANGCHU');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'SACH_XEM') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'SACH_XEM',           N'Xem dữ liệu sách',            N'Xem đầu sách và bản sách',                          N'SACH');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'SACH_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'SACH_QUANLY',        N'Quản lý sách',                N'Thêm, sửa, thay đổi trạng thái sách',               N'SACH');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'NHAPSACH_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'NHAPSACH_QUANLY',    N'Quản lý nhập sách',           N'Lập phiếu nhập và sinh bản sách',                   N'NHAPSACH');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'DOCGIA_XEM') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'DOCGIA_XEM',         N'Xem độc giả',                 N'Tra cứu hồ sơ độc giả',                             N'DOCGIA');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'DOCGIA_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'DOCGIA_QUANLY',      N'Quản lý độc giả',             N'Thêm, sửa, thay đổi trạng thái độc giả',            N'DOCGIA');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'THE_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'THE_QUANLY',         N'Quản lý thẻ thư viện',        N'Cấp, gia hạn, ngừng hoạt động và kích hoạt lại thẻ',                 N'DOCGIA');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'MUON_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'MUON_QUANLY',        N'Quản lý mượn sách',           N'Lập và theo dõi phiếu mượn',                        N'MUONTRA');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'TRA_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'TRA_QUANLY',         N'Quản lý trả sách',            N'Lập phiếu trả và cập nhật tình trạng sách',         N'MUONTRA');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'GIAHAN_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'GIAHAN_QUANLY',      N'Quản lý gia hạn',             N'Gia hạn sách đang mượn',                            N'MUONTRA');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'PHAT_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'PHAT_QUANLY',        N'Quản lý khoản phạt',          N'Theo dõi và thanh toán khoản phạt',                 N'PHAT');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'BAOCAO_XEM') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'BAOCAO_XEM',         N'Xem báo cáo',                 N'Xem báo cáo và thống kê',                           N'BAOCAO');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'USER_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'USER_QUANLY',        N'Quản lý tài khoản',           N'Quản trị tài khoản và vai trò',                     N'HETHONG');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'QUYDINH_QUANLY') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'QUYDINH_QUANLY',     N'Quản lý quy định',            N'Thay đổi quy định thư viện',                        N'HETHONG');
IF NOT EXISTS(SELECT 1 FROM Quyen WHERE MaQuyen=N'AI_SU_DUNG') INSERT Quyen(MaQuyen,TenQuyen,MoTa,Module) VALUES(N'AI_SU_DUNG',         N'Sử dụng trợ lý AI',           N'Cho phép sử dụng trợ lý thư viện',                  N'AI');
INSERT VaiTro_Quyen(VaiTroId,QuyenId)
SELECT v.Id,q.Id FROM VaiTro v CROSS JOIN Quyen q JOIN @NewRoles n ON n.Id=v.Id
WHERE v.TenVaiTro=N'ADMIN'
OR (v.TenVaiTro=N'QUANLYKHO' AND q.MaQuyen IN('TRANGCHU_XEM','SACH_XEM','SACH_QUANLY','NHAPSACH_QUANLY','BAOCAO_XEM','AI_SU_DUNG'))
OR (v.TenVaiTro=N'NHANVIEN_MUONTRA' AND q.MaQuyen IN('TRANGCHU_XEM','SACH_XEM','DOCGIA_XEM','DOCGIA_QUANLY','THE_QUANLY','MUON_QUANLY','TRA_QUANLY','GIAHAN_QUANLY','PHAT_QUANLY','BAOCAO_XEM','AI_SU_DUNG'))
OR (v.TenVaiTro=N'DOCGIA' AND q.MaQuyen IN('TRANGCHU_XEM','SACH_XEM','AI_SU_DUNG'));

IF NOT EXISTS(SELECT 1 FROM NguoiDung WHERE TenDangNhap=N'admin') BEGIN
 INSERT NguoiDung(TenDangNhap,MatKhauHash,HoTen,Email,TrangThai) VALUES(N'admin',N'PBKDF2$100000$ABEiM0RVZneImaq7zN3u/w==$N2qzPRz1HBQa7z9sOBR8F4CLSOU4D2DxPkiUMub96yY=',N'Nguyễn Đức Minh',N'admin@thuvien.local',1);
 INSERT NguoiDung_VaiTro SELECT CAST(SCOPE_IDENTITY() AS int),Id FROM VaiTro WHERE TenVaiTro=N'ADMIN'; END;
IF NOT EXISTS(SELECT 1 FROM NguoiDung WHERE TenDangNhap=N'kho01') BEGIN
 INSERT NguoiDung(TenDangNhap,MatKhauHash,HoTen,Email,TrangThai) VALUES(N'kho01',N'PBKDF2$100000$ECEyQ1RldoeYqbrL3O3+Dw==$sbobneq31QxIPoxIApIi84a39NKkYR4Sfbhmg0+HfJI=',N'Trần Quốc Huy',N'kho01@thuvien.local',1);
 INSERT NguoiDung_VaiTro SELECT CAST(SCOPE_IDENTITY() AS int),Id FROM VaiTro WHERE TenVaiTro=N'QUANLYKHO'; END;
IF NOT EXISTS(SELECT 1 FROM NguoiDung WHERE TenDangNhap=N'muontra01') BEGIN
 INSERT NguoiDung(TenDangNhap,MatKhauHash,HoTen,Email,TrangThai) VALUES(N'muontra01',N'PBKDF2$100000$IDFCU2R1hpeoucrb7P0OHw==$roMj3XqSKUJn8lUZGbPxFTnJKT9HZdJDjgEGi5sQZUs=',N'Lê Thị Hoài An',N'muontra01@thuvien.local',1);
 INSERT NguoiDung_VaiTro SELECT CAST(SCOPE_IDENTITY() AS int),Id FROM VaiTro WHERE TenVaiTro=N'NHANVIEN_MUONTRA'; END;
DECLARE @admin int=(SELECT Id FROM NguoiDung WHERE TenDangNhap=N'admin'),@staff int=(SELECT Id FROM NguoiDung WHERE TenDangNhap=N'muontra01'),@warehouse int=(SELECT Id FROM NguoiDung WHERE TenDangNhap=N'kho01');
IF NOT EXISTS(SELECT 1 FROM QuyDinhThuVien WHERE MaQuyDinh=N'SO_SACH_MUON_TOI_DA') INSERT QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(N'SO_SACH_MUON_TOI_DA',N'5',N'Giá trị mặc định của hệ thống',N'INT',@admin);
IF NOT EXISTS(SELECT 1 FROM QuyDinhThuVien WHERE MaQuyDinh=N'SO_NGAY_MUON_MAC_DINH') INSERT QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(N'SO_NGAY_MUON_MAC_DINH',N'14',N'Giá trị mặc định của hệ thống',N'INT',@admin);
IF NOT EXISTS(SELECT 1 FROM QuyDinhThuVien WHERE MaQuyDinh=N'SO_LAN_GIA_HAN_TOI_DA') INSERT QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(N'SO_LAN_GIA_HAN_TOI_DA',N'2',N'Giá trị mặc định của hệ thống',N'INT',@admin);
IF NOT EXISTS(SELECT 1 FROM QuyDinhThuVien WHERE MaQuyDinh=N'SO_NGAY_GIA_HAN_MAC_DINH') INSERT QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(N'SO_NGAY_GIA_HAN_MAC_DINH',N'7',N'Giá trị mặc định của hệ thống',N'INT',@admin);
IF NOT EXISTS(SELECT 1 FROM QuyDinhThuVien WHERE MaQuyDinh=N'THOI_HAN_THE_THANG') INSERT QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(N'THOI_HAN_THE_THANG',N'12',N'Giá trị mặc định của hệ thống',N'INT',@admin);
IF NOT EXISTS(SELECT 1 FROM QuyDinhThuVien WHERE MaQuyDinh=N'TIEN_PHAT_QUA_HAN_MOI_NGAY') INSERT QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(N'TIEN_PHAT_QUA_HAN_MOI_NGAY',N'5000',N'Giá trị mặc định của hệ thống',N'INT',@admin);
IF NOT EXISTS(SELECT 1 FROM QuyDinhThuVien WHERE MaQuyDinh=N'MUC_PHAT_HU_HONG_NHE') INSERT QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(N'MUC_PHAT_HU_HONG_NHE',N'20000',N'Giá trị mặc định của hệ thống',N'INT',@admin);
DECLARE @borrow int=(SELECT TRY_CONVERT(int,GiaTri) FROM QuyDinhThuVien WHERE MaQuyDinh='SO_NGAY_MUON_MAC_DINH'),
 @daily decimal(18,2)=(SELECT TRY_CONVERT(decimal(18,2),GiaTri) FROM QuyDinhThuVien WHERE MaQuyDinh='TIEN_PHAT_QUA_HAN_MOI_NGAY'),
 @light decimal(18,2)=(SELECT TRY_CONVERT(decimal(18,2),GiaTri) FROM QuyDinhThuVien WHERE MaQuyDinh='MUC_PHAT_HU_HONG_NHE'),
 @maxBooks int=(SELECT TRY_CONVERT(int,GiaTri) FROM QuyDinhThuVien WHERE MaQuyDinh='SO_SACH_MUON_TOI_DA');
IF @borrow IS NULL OR @borrow<1 OR @borrow>365 OR @daily IS NULL OR @daily<0 OR @light IS NULL OR @light<0 OR @maxBooks IS NULL OR @maxBooks<1 THROW 51002,N'Quy định hiện có không hợp lệ. File dữ liệu ban đầu không tự thay đổi quy định.',1;

DECLARE @Positions table(Category nvarchar(100),Id int);
DECLARE @initialSlot int,@initialPosCode nvarchar(50);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'CNTT' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-CNTT-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'CNTT' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'CNTT',1,1,1,@initialSlot,1,N'Kệ Lập trình',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Lập trình',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'CNTT' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'KHOAHOC' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-KHOAHOC-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'KHOAHOC' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'KHOAHOC',1,1,1,@initialSlot,1,N'Kệ Khoa học tự nhiên',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Khoa học tự nhiên',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'KHOAHOC' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'VANHOC' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-VANHOC-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'VANHOC' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'VANHOC',1,1,1,@initialSlot,1,N'Kệ Văn học',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Văn học',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'VANHOC' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'TINHCAM' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-TINHCAM-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'TINHCAM' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'TINHCAM',1,1,1,@initialSlot,1,N'Kệ Tình cảm',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Tình cảm',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'TINHCAM' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'TAMLY' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-TAMLY-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'TAMLY' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'TAMLY',1,1,1,@initialSlot,1,N'Kệ Tâm lý / Kỹ năng sống',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Tâm lý / Kỹ năng sống',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'TAMLY' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'KINHTE' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-KINHTE-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'KINHTE' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'KINHTE',1,1,1,@initialSlot,1,N'Kệ Kinh tế / Kinh doanh',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Kinh tế / Kinh doanh',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'KINHTE' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'LICHSU' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-LICHSU-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'LICHSU' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'LICHSU',1,1,1,@initialSlot,1,N'Kệ Lịch sử / Văn hóa / Xã hội',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Lịch sử / Văn hóa / Xã hội',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'LICHSU' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE KhuVuc=N'THAMKHAO' AND TrangThai=1 AND ChoMuonVe=1)
BEGIN
 SET @initialSlot=1;
 WHILE 1=1 BEGIN
  SET @initialPosCode=N'T01-THAMKHAO-D01-K01-N'+RIGHT('00'+CAST(@initialSlot AS varchar(2)),2);
  IF NOT EXISTS(SELECT 1 FROM ViTriSach WHERE MaViTri=@initialPosCode OR (KhuVuc=N'THAMKHAO' AND TangSo=1 AND DayKe=1 AND SoKe=1 AND SoNgan=@initialSlot)) BREAK;
  SET @initialSlot+=1;
  IF @initialSlot>99 THROW 51007,N'Không còn ngăn trống để bổ sung vị trí dữ liệu ban đầu. Dữ liệu hiện có được giữ nguyên.',1;
 END;
 INSERT ViTriSach(MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,DaChuanHoa,TenViTri,Tang,Ke,ChoMuonVe,TrangThai,MoTa)
 VALUES(@initialPosCode,N'THAMKHAO',1,1,1,@initialSlot,1,N'Kệ Giáo dục / Tham khảo',N'Tầng 1',N'Kệ 01',1,1,N'Khu sách theo chủ đề');
END;
 INSERT @Positions SELECT N'Giáo dục / Tham khảo',(SELECT TOP 1 Id FROM ViTriSach WHERE KhuVuc=N'THAMKHAO' AND TrangThai=1 AND ChoMuonVe=1 ORDER BY Id);
DECLARE @Books table(N int PRIMARY KEY,ISBN nvarchar(20),Title nvarchar(300),Publisher nvarchar(200),Year int,Pages int,Category nvarchar(100),Description nvarchar(max),Cover nvarchar(500),Price decimal(18,2));
INSERT @Books VALUES
(1,N'9780132350884',N'Clean Code',N'Prentice Hall',2008,431,N'Lập trình',N'Mã sạch và cách tổ chức chương trình dễ bảo trì.',N'Images/BookCovers/9780132350884.jpg',120000),
(2,N'9780735619678',N'Code Complete',N'Microsoft Press',2004,914,N'Lập trình',N'Các thực hành xây dựng phần mềm, kiểm thử và cải tiến chất lượng mã.',N'Images/BookCovers/9780735619678.jpg',145000),
(3,N'9781617294532',N'C# in Depth',N'Manning Publications',2019,528,N'Lập trình',N'Khám phá ngôn ngữ C# qua kiểu dữ liệu, LINQ và lập trình bất đồng bộ.',N'Images/BookCovers/9781617294532.jpg',170000),
(4,N'9780201633610',N'Design Patterns',N'Addison-Wesley Professional',1995,395,N'Lập trình',N'Các mẫu thiết kế hướng đối tượng giúp tái sử dụng cấu trúc phần mềm.',N'Images/BookCovers/9780201633610.jpg',195000),
(5,N'9780135957059',N'The Pragmatic Programmer',N'Addison-Wesley Professional',2019,352,N'Lập trình',N'Tư duy thực tế để phát triển kỹ năng và xây dựng phần mềm đáng tin cậy.',N'Images/BookCovers/9780135957059.jpg',220000),
(6,N'9781492057611',N'Learning SQL',N'O''Reilly Media',2020,380,N'Lập trình',N'Thực hành truy vấn và tổng hợp dữ liệu trong cơ sở dữ liệu quan hệ.',N'Images/BookCovers/9781492057611.jpg',245000),
(7,N'9780134610993',N'Artificial Intelligence: A Modern Approach',N'Pearson',2020,1136,N'Lập trình',N'Tổng quan tác tử thông minh, tìm kiếm, suy luận và học máy.',N'Images/BookCovers/9780134610993.jpg',270000),
(8,N'9781492032649',N'Hands-On Machine Learning with Scikit-Learn, Keras, and TensorFlow',N'O''Reilly Media',2019,856,N'Lập trình',N'Xây dựng mô hình học máy và mạng nơ-ron qua ví dụ Python.',N'Images/BookCovers/9781492032649.jpg',295000),
(9,N'9780262046305',N'Introduction to Algorithms',N'MIT Press',2022,1332,N'Lập trình',N'Giáo trình phân tích thuật toán, cấu trúc dữ liệu và độ phức tạp.',N'Images/BookCovers/9780262046305.jpg',320000),
(10,N'9780553380163',N'A Brief History of Time',N'Bantam',1998,240,N'Khoa học tự nhiên',N'Hành trình tìm hiểu vũ trụ, hố đen và bản chất của thời gian.',N'Images/BookCovers/9780553380163.jpg',345000),
(11,N'9780345539434',N'Cosmos',N'Ballantine Books',2013,432,N'Khoa học tự nhiên',N'Khám phá vũ trụ và lịch sử con người tìm kiếm tri thức khoa học.',N'Images/BookCovers/9780345539434.jpg',370000),
(12,N'9780198788607',N'The Selfish Gene',N'Oxford University Press',2016,496,N'Khoa học tự nhiên',N'Giải thích tiến hóa và hành vi sinh vật từ góc nhìn của gene.',N'Images/BookCovers/9780198788607.jpg',95000),
(13,N'9780767908184',N'A Short History of Nearly Everything',N'Broadway Books',2004,544,N'Khoa học tự nhiên',N'Những khám phá lớn từ sự hình thành vũ trụ đến sự sống trên Trái Đất.',N'Images/BookCovers/9780767908184.jpg',120000),
(14,N'9781250062185',N'The Sixth Extinction',N'Macmillan USA',2015,336,N'Khoa học tự nhiên',N'Khảo sát các đợt tuyệt chủng và tác động của con người đến đa dạng sinh học.',N'Images/BookCovers/9781250062185.jpg',145000),
(15,N'9780393609394',N'Astrophysics for People in a Hurry',N'W. W. Norton & Company',2017,222,N'Khoa học tự nhiên',N'Những khái niệm nền tảng của vật lý thiên văn được trình bày cô đọng.',N'Images/BookCovers/9780393609394.jpg',170000),
(16,N'9780451524935',N'1984',N'Signet Classics',1977,328,N'Văn học',N'Tiểu thuyết phản địa đàng về giám sát, quyền lực và tự do tư tưởng.',N'Images/BookCovers/9780451524935.jpg',195000),
(17,N'9780743273565',N'The Great Gatsby',N'Scribner',2004,180,N'Văn học',N'Câu chuyện về khát vọng, tình yêu và giấc mơ Mỹ trong thập niên 1920.',N'Images/BookCovers/9780743273565.jpg',220000),
(18,N'9780156012195',N'The Little Prince',N'HMH Books for Young Readers',2000,96,N'Văn học',N'Chuyến du hành của hoàng tử bé gợi suy nghĩ về tình bạn và những giá trị giản dị.',N'Images/BookCovers/9780156012195.jpg',245000),
(19,N'9780375704024',N'Norwegian Wood',N'Vintage',2000,298,N'Văn học',N'Hồi ức tuổi trẻ với tình yêu, mất mát và hành trình trưởng thành.',N'Images/BookCovers/9780375704024.jpg',270000),
(20,N'9780061120084',N'To Kill a Mockingbird',N'Harper Perennial Modern Classics',2006,323,N'Văn học',N'Câu chuyện trưởng thành và công lý qua góc nhìn một cô bé ở miền Nam nước Mỹ.',N'Images/BookCovers/9780061120084.jpg',295000),
(21,N'9780061122415',N'The Alchemist',N'HarperSanFrancisco',2006,208,N'Văn học',N'Hành trình theo đuổi giấc mơ của chàng chăn cừu Santiago.',N'Images/BookCovers/9780061122415.jpg',320000),
(22,N'9780140449136',N'Crime and Punishment',N'Penguin',2003,671,N'Văn học',N'Tiểu thuyết đào sâu xung đột đạo đức, tội lỗi và sự cứu chuộc.',N'Images/BookCovers/9780140449136.jpg',345000),
(23,N'9780140449266',N'The Count of Monte Cristo',N'Penguin Books',2003,1276,N'Văn học',N'Cuộc đời Edmond Dantès giữa oan khuất, báo thù và lòng bao dung.',N'Images/BookCovers/9780140449266.jpg',370000),
(24,N'9780439708180',N'Harry Potter and the Sorcerer''s Stone',N'Scholastic',1999,309,N'Văn học',N'Harry khám phá thế giới phép thuật cùng tình bạn và lòng dũng cảm.',N'Images/BookCovers/9780439708180.jpg',95000),
(25,N'9780141439518',N'Pride and Prejudice',N'Penguin Books',2003,435,N'Tình cảm',N'Elizabeth Bennet đối diện định kiến xã hội và những hiểu lầm trong tình yêu.',N'Images/BookCovers/9780141439518.jpg',120000),
(26,N'9780670026609',N'Me Before You',N'Pamela Dorman Books/Viking',2012,400,N'Tình cảm',N'Cuộc gặp gỡ làm thay đổi lựa chọn và cách nhìn cuộc sống của hai con người.',N'Images/BookCovers/9780670026609.jpg',145000),
(27,N'9780142424179',N'The Fault in Our Stars',N'Dutton Books',2012,318,N'Tình cảm',N'Hai bạn trẻ tìm thấy tình yêu và ý nghĩa sống khi đối diện bệnh tật.',N'Images/BookCovers/9780142424179.jpg',170000),
(28,N'9781455582877',N'The Notebook',N'Grand Central Publishing',2014,272,N'Tình cảm',N'Câu chuyện về ký ức, sự gắn bó và một tình yêu bền bỉ qua thời gian.',N'Images/BookCovers/9781455582877.jpg',195000),
(29,N'9780142437209',N'Jane Eyre',N'Penguin Books',2003,532,N'Tình cảm',N'Hành trình độc lập và tình yêu của một cô gái giữ vững phẩm giá.',N'Images/BookCovers/9780142437209.jpg',220000),
(30,N'9780735211292',N'Atomic Habits',N'Avery',2018,320,N'Tâm lý / Kỹ năng sống',N'Các bước nhỏ và môi trường phù hợp giúp xây dựng thói quen bền vững.',N'Images/BookCovers/9780735211292.jpg',245000),
(31,N'9780374533557',N'Thinking, Fast and Slow',N'Farrar, Straus and Giroux',2013,499,N'Tâm lý / Kỹ năng sống',N'Hai hệ thống tư duy cùng các thiên kiến ảnh hưởng đến quyết định hàng ngày.',N'Images/BookCovers/9780374533557.jpg',270000),
(32,N'9780671027032',N'How to Win Friends and Influence People',N'Pocket Books',1998,320,N'Tâm lý / Kỹ năng sống',N'Những nguyên tắc giao tiếp, lắng nghe và xây dựng quan hệ tích cực.',N'Images/BookCovers/9780671027032.jpg',295000),
(33,N'9780807014295',N'Man''s Search for Meaning',N'Beacon Press',2007,165,N'Tâm lý / Kỹ năng sống',N'Suy ngẫm về khả năng tìm thấy ý nghĩa ngay trong nghịch cảnh.',N'Images/BookCovers/9780807014295.jpg',320000),
(34,N'9781451639612',N'The 7 Habits of Highly Effective People',N'Simon & Schuster',2013,391,N'Tâm lý / Kỹ năng sống',N'Bảy thói quen gắn hiệu quả cá nhân với nguyên tắc và sự hợp tác.',N'Images/BookCovers/9781451639612.jpg',345000),
(35,N'9780345472328',N'Mindset',N'Ballantine Books',2008,277,N'Tâm lý / Kỹ năng sống',N'Tư duy phát triển giúp thay đổi cách học, làm việc và đón nhận thử thách.',N'Images/BookCovers/9780345472328.jpg',370000),
(36,N'9780857197689',N'The Psychology of Money',N'Harriman House',2020,250,N'Kinh tế / Kinh doanh',N'Các bài học về hành vi, kỳ vọng và quyết định tài chính cá nhân.',N'Images/BookCovers/9780857197689.jpg',95000),
(37,N'9780060555665',N'The Intelligent Investor',N'Harper Collins Publishers',2003,640,N'Kinh tế / Kinh doanh',N'Các nguyên tắc đầu tư giá trị và quản trị biên an toàn.',N'Images/BookCovers/9780060555665.jpg',120000),
(38,N'9780307887894',N'The Lean Startup',N'Crown Business',2011,336,N'Kinh tế / Kinh doanh',N'Kiểm chứng ý tưởng kinh doanh qua thử nghiệm và học hỏi liên tục.',N'Images/BookCovers/9780307887894.jpg',145000),
(39,N'9780066620992',N'Good to Great',N'Harper Business',2001,300,N'Kinh tế / Kinh doanh',N'Nghiên cứu các yếu tố giúp doanh nghiệp phát triển hiệu quả bền vững.',N'Images/BookCovers/9780066620992.jpg',170000),
(40,N'9780804139298',N'Zero to One',N'The Crown Publishing Group',2014,224,N'Kinh tế / Kinh doanh',N'Tư duy tạo ra sản phẩm và thị trường mới trong khởi nghiệp.',N'Images/BookCovers/9780804139298.jpg',195000),
(41,N'9780060731335',N'Freakonomics',N'Harper Perennial',2009,315,N'Kinh tế / Kinh doanh',N'Kinh tế học nhìn vào động cơ và những câu hỏi bất ngờ trong đời sống.',N'Images/BookCovers/9780060731335.jpg',220000),
(42,N'9780062316097',N'Sapiens',N'Harper',2015,464,N'Lịch sử / Văn hóa / Xã hội',N'Lịch sử loài người từ các cộng đồng săn bắt hái lượm đến xã hội hiện đại.',N'Images/BookCovers/9780062316097.jpg',245000),
(43,N'9780393354324',N'Guns, Germs, and Steel',N'W. W. Norton & Company',2017,528,N'Lịch sử / Văn hóa / Xã hội',N'Vai trò của địa lý và môi trường trong tiến trình phát triển các xã hội.',N'Images/BookCovers/9780393354324.jpg',270000),
(44,N'9781408889930',N'The Silk Roads',N'Bloomsbury Publishing Plc',2018,128,N'Lịch sử / Văn hóa / Xã hội',N'Nhìn lịch sử thế giới qua các tuyến trao đổi kết nối Đông và Tây.',N'Images/BookCovers/9781408889930.jpg',295000),
(45,N'9780300176148',N'A Little History of the World',N'Yale University Press',2011,304,N'Lịch sử / Văn hóa / Xã hội',N'Các câu chuyện lịch sử thế giới được kể bằng ngôn ngữ gần gũi.',N'Images/BookCovers/9780300176148.jpg',320000),
(46,N'9781406500530',N'The Art of War',N'Dodo Press',2005,156,N'Lịch sử / Văn hóa / Xã hội',N'Những nguyên lý chiến lược cổ điển trong bối cảnh tư tưởng phương Đông.',N'Images/BookCovers/9781406500530.jpg',345000),
(47,N'9780399165245',N'A Mind for Numbers',N'Tarcher',2014,336,N'Giáo dục / Tham khảo',N'Phương pháp học toán và khoa học thông qua tập trung và luyện tập.',N'Images/BookCovers/9780399165245.jpg',370000),
(48,N'9780674729018',N'Make It Stick',N'The Belknap Press of Harvard University Press',2014,336,N'Giáo dục / Tham khảo',N'Nghiên cứu trí nhớ và các phương pháp giúp việc học bền vững hơn.',N'Images/BookCovers/9780674729018.jpg',95000),
(49,N'9780671212094',N'How to Read a Book',N'Simon & Schuster',1972,446,N'Giáo dục / Tham khảo',N'Hướng dẫn đọc chủ động, phân tích và đối chiếu các loại văn bản.',N'Images/BookCovers/9780671212094.jpg',120000),
(50,N'9780521189064',N'English Grammar in Use',N'Cambridge University Press',2012,390,N'Giáo dục / Tham khảo',N'Tài liệu tự học ngữ pháp tiếng Anh với giải thích và bài tập.',N'Images/BookCovers/9780521189064.jpg',145000);
DECLARE @Genres table(N int,Name nvarchar(150));
INSERT @Genres VALUES (1,N'Lập trình'),(2,N'Lập trình'),(3,N'Lập trình'),(4,N'Lập trình'),(5,N'Lập trình'),(6,N'Lập trình'),(7,N'Lập trình'),(7,N'Trí tuệ nhân tạo'),(8,N'Lập trình'),(8,N'Trí tuệ nhân tạo'),(9,N'Lập trình'),(10,N'Khoa học tự nhiên'),(11,N'Khoa học tự nhiên'),(12,N'Khoa học tự nhiên'),(13,N'Khoa học tự nhiên'),(14,N'Khoa học tự nhiên'),(15,N'Khoa học tự nhiên'),(16,N'Tiểu thuyết'),(16,N'Văn học'),(17,N'Tiểu thuyết'),(17,N'Văn học'),(18,N'Thanh thiếu niên'),(18,N'Tiểu thuyết'),(18,N'Văn học'),(19,N'Tiểu thuyết'),(19,N'Văn học'),(20,N'Tiểu thuyết'),(20,N'Văn học'),(21,N'Tiểu thuyết'),(21,N'Văn học'),(22,N'Tiểu thuyết'),(22,N'Văn học'),(23,N'Tiểu thuyết'),(23,N'Văn học'),(24,N'Thanh thiếu niên'),(24,N'Tiểu thuyết'),(24,N'Văn học'),(25,N'Tiểu thuyết'),(25,N'Tình cảm'),(26,N'Tiểu thuyết'),(26,N'Tình cảm'),(27,N'Thanh thiếu niên'),(27,N'Tiểu thuyết'),(27,N'Tình cảm'),(28,N'Tiểu thuyết'),(28,N'Tình cảm'),(29,N'Tiểu thuyết'),(29,N'Tình cảm'),(30,N'Tâm lý / Kỹ năng sống'),(31,N'Tâm lý / Kỹ năng sống'),(32,N'Tâm lý / Kỹ năng sống'),(33,N'Tâm lý / Kỹ năng sống'),(34,N'Tâm lý / Kỹ năng sống'),(35,N'Tâm lý / Kỹ năng sống'),(36,N'Kinh tế / Kinh doanh'),(37,N'Kinh tế / Kinh doanh'),(38,N'Kinh tế / Kinh doanh'),(39,N'Kinh tế / Kinh doanh'),(40,N'Kinh tế / Kinh doanh'),(41,N'Kinh tế / Kinh doanh'),(42,N'Khoa học xã hội'),(42,N'Lịch sử / Văn hóa / Xã hội'),(42,N'Nhân học'),(43,N'Lịch sử / Văn hóa / Xã hội'),(44,N'Lịch sử / Văn hóa / Xã hội'),(45,N'Lịch sử / Văn hóa / Xã hội'),(46,N'Lịch sử / Văn hóa / Xã hội'),(47,N'Giáo dục / Tham khảo'),(48,N'Giáo dục / Tham khảo'),(49,N'Giáo dục / Tham khảo'),(50,N'Giáo dục / Tham khảo');
DECLARE @Authors table(N int,Name nvarchar(150));
INSERT @Authors VALUES (1,N'Robert C. Martin'),(2,N'Steve McConnell'),(3,N'Jon Skeet'),(4,N'Erich Gamma'),(4,N'John Vlissides'),(4,N'Ralph Johnson'),(4,N'Richard Helm'),(5,N'Andrew Hunt'),(5,N'David Thomas'),(6,N'Alan Beaulieu'),(7,N'Peter Norvig'),(7,N'Stuart Russell'),(8,N'Aurélien Géron'),(9,N'Charles E. Leiserson'),(9,N'Clifford Stein'),(9,N'Ronald L. Rivest'),(9,N'Thomas H. Cormen'),(10,N'Stephen Hawking'),(11,N'Carl Sagan'),(12,N'Richard Dawkins'),(13,N'Bill Bryson'),(14,N'Elizabeth Kolbert'),(15,N'Neil deGrasse Tyson'),(16,N'George Orwell'),(17,N'F. Scott Fitzgerald'),(18,N'Antoine de Saint-Exupéry'),(19,N'Haruki Murakami'),(20,N'Harper Lee'),(21,N'Paulo Coelho'),(22,N'Fyodor Dostoevsky'),(23,N'Alexandre Dumas'),(24,N'J. K. Rowling'),(25,N'Jane Austen'),(26,N'Jojo Moyes'),(27,N'John Green'),(28,N'Nicholas Sparks'),(29,N'Charlotte Brontë'),(30,N'James Clear'),(31,N'Daniel Kahneman'),(32,N'Dale Carnegie'),(33,N'Viktor E. Frankl'),(34,N'Stephen R. Covey'),(35,N'Carol S. Dweck'),(36,N'Morgan Housel'),(37,N'Benjamin Graham'),(38,N'Eric Ries'),(39,N'Jim Collins'),(40,N'Blake Masters'),(40,N'Peter Thiel'),(41,N'Stephen J. Dubner'),(41,N'Steven D. Levitt'),(42,N'Yuval Noah Harari'),(43,N'Jared Diamond'),(44,N'Peter Frankopan'),(45,N'E. H. Gombrich'),(46,N'Sun Tzu'),(47,N'Barbara Oakley'),(48,N'Henry L. Roediger III'),(48,N'Mark A. McDaniel'),(48,N'Peter C. Brown'),(49,N'Charles Van Doren'),(49,N'Mortimer J. Adler'),(50,N'Raymond Murphy');
DECLARE @Keywords table(N int,Name nvarchar(150));
INSERT @Keywords VALUES (1,N'Backend'),(1,N'C#'),(1,N'OOP'),(2,N'Kiểm thử'),(2,N'Software Engineering'),(3,N'.NET'),(3,N'C#'),(3,N'LINQ'),(4,N'Design Patterns'),(4,N'OOP'),(5,N'Lập trình viên'),(5,N'Software Engineering'),(6,N'Cơ sở dữ liệu'),(6,N'SQL'),(7,N'AI'),(7,N'Machine Learning'),(7,N'Trí tuệ nhân tạo'),(8,N'AI'),(8,N'Machine Learning'),(8,N'Python'),(9,N'Algorithms'),(9,N'Cấu trúc dữ liệu'),(10,N'Thiên văn'),(10,N'Vũ trụ'),(10,N'Vật lý'),(11,N'Thiên văn'),(11,N'Vũ trụ'),(12,N'Sinh học'),(12,N'Tiến hóa'),(13,N'Khoa học'),(13,N'Trái Đất'),(14,N'Môi trường'),(14,N'Sinh thái'),(15,N'Thiên văn'),(15,N'Vật lý'),(16,N'Phản địa đàng'),(16,N'Tiểu thuyết'),(17,N'Kinh điển'),(17,N'Tiểu thuyết'),(18,N'Thiếu nhi'),(18,N'Tình bạn'),(19,N'Nhật Bản'),(19,N'Tiểu thuyết'),(19,N'Tình cảm'),(20,N'Công lý'),(20,N'Kinh điển'),(21,N'Trưởng thành'),(21,N'Ước mơ'),(22,N'Kinh điển'),(22,N'Tâm lý'),(23,N'Kinh điển'),(23,N'Phiêu lưu'),(24,N'Fantasy'),(24,N'Thanh thiếu niên'),(25,N'Kinh điển'),(25,N'Tình yêu'),(26,N'Cuộc sống'),(26,N'Tình yêu'),(27,N'Thanh thiếu niên'),(27,N'Tình yêu'),(28,N'Gia đình'),(28,N'Tình yêu'),(29,N'Kinh điển'),(29,N'Độc lập'),(30,N'Phát triển bản thân'),(30,N'Thói quen'),(31,N'Ra quyết định'),(31,N'Tâm lý'),(32,N'Giao tiếp'),(32,N'Kỹ năng sống'),(33,N'Tâm lý'),(33,N'Ý nghĩa cuộc sống'),(34,N'Lãnh đạo'),(34,N'Thói quen'),(35,N'Học tập'),(35,N'Tâm lý'),(36,N'Hành vi'),(36,N'Tài chính'),(37,N'Tài chính'),(37,N'Đầu tư'),(38,N'Khởi nghiệp'),(38,N'Đổi mới'),(39,N'Doanh nghiệp'),(39,N'Lãnh đạo'),(40,N'Công nghệ'),(40,N'Khởi nghiệp'),(41,N'Kinh tế học'),(41,N'Xã hội'),(42,N'Khoa học xã hội'),(42,N'Lịch sử'),(42,N'Nhân học'),(43,N'Lịch sử'),(43,N'Địa lý'),(44,N'Lịch sử'),(44,N'Văn hóa'),(45,N'Lịch sử'),(45,N'Tham khảo'),(46,N'Chiến lược'),(46,N'Văn hóa'),(47,N'Học tập'),(47,N'Toán học'),(48,N'Giáo dục'),(48,N'Trí nhớ'),(49,N'Tự học'),(49,N'Đọc sách'),(50,N'Ngữ pháp'),(50,N'Tiếng Anh');
INSERT TheLoai(TenTheLoai,MoTa) SELECT DISTINCT Name,N'Danh mục sách đa chủ đề' FROM @Genres x WHERE NOT EXISTS(SELECT 1 FROM TheLoai d WHERE d.TenTheLoai=x.Name);
INSERT TacGia(TenTacGia) SELECT DISTINCT Name FROM @Authors x WHERE NOT EXISTS(SELECT 1 FROM TacGia d WHERE d.TenTacGia=x.Name);
INSERT TuKhoa(TenTuKhoa) SELECT DISTINCT Name FROM @Keywords x WHERE NOT EXISTS(SELECT 1 FROM TuKhoa d WHERE d.TenTuKhoa=x.Name);
INSERT NhaXuatBan(TenNhaXuatBan) SELECT DISTINCT Publisher FROM @Books x WHERE NOT EXISTS(SELECT 1 FROM NhaXuatBan d WHERE d.TenNhaXuatBan=x.Publisher);
DECLARE @Map table(N int PRIMARY KEY,Id int,IsNew bit);
DECLARE @n int=1,@id int,@new bit;
WHILE @n<=50 BEGIN
 SET @id=NULL;SET @new=0;
 SELECT TOP 1 @id=d.Id FROM DauSach d JOIN @Books b ON b.N=@n WHERE d.ISBN=b.ISBN OR d.TieuDe=b.Title ORDER BY CASE WHEN d.ISBN=b.ISBN THEN 0 ELSE 1 END,d.Id;
 IF @id IS NULL BEGIN
  INSERT DauSach(ISBN,TieuDe,NhaXuatBanId,NamXuatBan,NgonNgu,SoTrang,MucDo,DinhHuongNoiDung,DoiTuongPhuHop,MoTa,AnhBia,TrangThai)
  SELECT ISBN,Title,(SELECT TOP 1 Id FROM NhaXuatBan WHERE TenNhaXuatBan=b.Publisher ORDER BY Id),Year,N'English',Pages,CASE WHEN N IN(7,8,9) THEN 3 ELSE 2 END,3,N'Độc giả quan tâm đến '+Category,Description,Cover,1 FROM @Books b WHERE N=@n;
  SET @id=SCOPE_IDENTITY();SET @new=1;
 END;
 INSERT @Map VALUES(@n,@id,@new); SET @n+=1;
END;
-- Preserve the classification and covers of pre-existing titles; do not overwrite other editions.
INSERT DauSach_TheLoai SELECT m.Id,t.Id FROM @Map m JOIN @Genres r ON r.N=m.N JOIN TheLoai t ON t.TenTheLoai=r.Name WHERE m.IsNew=1;
INSERT DauSach_TacGia SELECT m.Id,(SELECT TOP 1 Id FROM TacGia WHERE TenTacGia=r.Name ORDER BY Id) FROM @Map m JOIN @Authors r ON r.N=m.N WHERE m.IsNew=1;
INSERT DauSach_TuKhoa SELECT m.Id,t.Id FROM @Map m JOIN @Keywords r ON r.N=m.N JOIN TuKhoa t ON t.TenTuKhoa=r.Name WHERE m.IsNew=1;
DECLARE @Copies table(N int,CopyNo int,Id int,PRIMARY KEY(N,CopyNo));
DECLARE @p int=1,@pn int,@ct int,@copy int,@qty int,@price decimal(18,2),@when date,@pos int,@code nvarchar(50);
WHILE @p<=10 BEGIN
 SET @code=N'PN2026-'+RIGHT('000'+CAST(100+@p AS varchar(3)),3);
 SELECT @pn=Id FROM PhieuNhapSach WHERE MaPhieuNhap=@code;
 IF NOT EXISTS(SELECT 1 FROM PhieuNhapSach WHERE MaPhieuNhap=@code) BEGIN
  SET @when=DATEADD(day,-180+(@p-1)*9,@today);
  INSERT PhieuNhapSach(MaPhieuNhap,NgayNhap,NhaCungCap,NguoiTaoId,GhiChu) VALUES(@code,@when,CASE @p%4 WHEN 0 THEN N'Nhà sách Phương Nam' WHEN 1 THEN N'Công ty CP Phát hành sách TP.HCM - FAHASA' WHEN 2 THEN N'Nhà sách Cá Chép' ELSE N'Nhà sách Trí Việt' END,@warehouse,N'Nhập bổ sung theo kế hoạch phát triển kho sách');
  SET @pn=SCOPE_IDENTITY();
  SET @n=(@p-1)*5+1;
  WHILE @n<=@p*5 BEGIN
   SELECT @id=m.Id,@price=b.Price,@pos=p.Id FROM @Map m JOIN @Books b ON b.N=m.N JOIN @Positions p ON p.Category=b.Category WHERE m.N=@n;
   SET @qty=CASE WHEN @n%2=0 THEN 2 ELSE 3 END;
   INSERT ChiTietPhieuNhap(PhieuNhapSachId,DauSachId,SoLuong,DonGia) VALUES(@pn,@id,@qty,@price);SET @ct=SCOPE_IDENTITY();SET @copy=1;
   WHILE @copy<=@qty BEGIN
    SET @code=N'BS'+RIGHT(N'000000'+CONVERT(nvarchar(20),100+((@n-1)*3)+@copy),6);
    INSERT BanSach(DauSachId,ChiTietPhieuNhapId,MaBanSach,MaVach,ViTriSachId,NgayNhap,GiaNhap,TrangThai,TinhTrang,GhiChu)
    VALUES(@id,@ct,@code,N'893'+RIGHT(N'0000000000'+CONVERT(nvarchar(20),100+((@n-1)*3)+@copy),10),@pos,@when,@price,1,N'Tốt',NULL);
    INSERT LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NgayThayDoi,NguoiThucHienId) VALUES(SCOPE_IDENTITY(),NULL,1,N'Nhập sách',N'Nhập sách vào kho',@when,@warehouse);
    SET @copy+=1;
   END;SET @n+=1;
  END;
  UPDATE PhieuNhapSach SET TongTien=(SELECT SUM(SoLuong*DonGia) FROM ChiTietPhieuNhap WHERE PhieuNhapSachId=@pn) WHERE Id=@pn;
 END;SET @p+=1;
END;
INSERT @Copies SELECT b.N,x.CopyNo,bs.Id FROM @Books b CROSS JOIN (VALUES(1),(2),(3))x(CopyNo) JOIN BanSach bs ON bs.MaBanSach=N'BS'+RIGHT(N'000000'+CONVERT(nvarchar(20),100+((b.N-1)*3)+x.CopyNo),6);

DECLARE @Readers table(N int PRIMARY KEY,Name nvarchar(150),Hash nvarchar(255));
INSERT @Readers VALUES (1,N'Nguyễn Minh Khang',N'PBKDF2$100000$/wtjBkd0j018ytA0SFJ7mQ==$8H5S7ImHYhqZoW9TgUSJz1M4B4q8/JV+OIUP2PEdOtQ='),
(2,N'Trần Ngọc Mai',N'PBKDF2$100000$tfOiT/+m64wW5vpqOr6SSA==$yUKlsnR2+QllzzcOtk7+xQkkxwpA8p0Ikj26pqlDXFc='),
(3,N'Lê Hoàng Phúc',N'PBKDF2$100000$03jY1N7ZuJBTHdEXVez8xA==$eP1gpXjSEvq+K0EVaXEO075UsJ/EeGEU2zuGPCEYO8Q='),
(4,N'Phạm Thu Hà',N'PBKDF2$100000$TPZ+H1lxennerjo+X48ChA==$YTKFGGijwwXHXxcN/VLPHdqCSP/REPtsb+sOjOz+k5E='),
(5,N'Võ Gia Huy',N'PBKDF2$100000$ucp0trXP4fNGq/AcHNwzEw==$0XbWiE+wn9fjgKo1cM1bI+S/qHf+ewxqteNT8L2s+mA='),
(6,N'Đặng Bảo Trâm',N'PBKDF2$100000$E6w/Dc9jxW7zfGe51lrz/g==$O5mjRTZ2AKStIMugBRTXEFyETM90j5ScxZ+FGrUcIic='),
(7,N'Bùi Quốc Anh',N'PBKDF2$100000$5iSazQY/R2RJEpkiR1WK3Q==$JqxvfUKD2l3bA8YMdPkby/jb5wx/0rR7ELNTFCWwcxw='),
(8,N'Đỗ Thảo Nguyên',N'PBKDF2$100000$XLRcMaD8xmMC0ExwOBJAsQ==$mZh6dfjq9kGq2Vg7GGYUAXDmi1SHM+M7bs1BxEozu40='),
(9,N'Hồ Mỹ Duyên',N'PBKDF2$100000$D/93E69T35vrPMV/YC3SAQ==$QrpofagICarnm/inYUrsbk24umv7aYph03kV1FKLQRA='),
(10,N'Phan Nhật Minh',N'PBKDF2$100000$ATROVc50QCVRjXpF8C1XEg==$w0u5KBCl8dNMywEgO/zPZA0r/FuxW3ev+NS0/vvfPDo='),
(11,N'Ngô Thanh Tâm',N'PBKDF2$100000$SxHzax2rBCiLqsqXob018Q==$Cf4kBYlnQQx76Cpwy4epOsR7+Jrl0QPV3FTRqlGeoA8='),
(12,N'Dương Tuấn Kiệt',N'PBKDF2$100000$2iy6rnAf4E7PqRaTH84WTg==$7yMLesCxvxgg8Dr1yDJJpSkgS+vNxLzkBzrndPBrQjs='),
(13,N'Vũ Khánh Linh',N'PBKDF2$100000$SElXEN2+lQkwhwaq8DZMxg==$s/qZR1Ddt5ph6ghgkF/UoxAPaP7Ak3Xp9V6lBX9OgEI='),
(14,N'Lâm Thảo Nhi',N'PBKDF2$100000$JiJwHpdos7BnFiE9Q366HA==$HdO4rmCGp4fge8vsXgHvWaPl63H2Dp04SFpe99Z7BFg='),
(15,N'Mai Đức Huy',N'PBKDF2$100000$k5eZweJ6iVK/2PdSN/ruSg==$webU1+L7JbfY3xEFvTq53OkrfVbWYbPcwylgDy+sdO8='),
(16,N'Nguyễn Hoài Nam',N'PBKDF2$100000$QNRg3lcR68gAgPisJNqsWQ==$wml+H/B0gaw8rl4oJdsvvDtzwfIkvrUqtqGBCH0VSpw='),
(17,N'Trần Bích Ngọc',N'PBKDF2$100000$v78ejZgXxiI4o62hIwp8YA==$gcfdxcqOK5Xc9LIRl2LIu4ajobblfLwyQv19wwQNib8='),
(18,N'Lê Quang Vinh',N'PBKDF2$100000$rVE9668VJo5s/KWVx8PjUg==$p1hiqwlwL2Xl1oVvUqVnttX8jxZstBBx5K0VGiktWBs='),
(19,N'Phạm Ngọc Anh',N'PBKDF2$100000$PCcDRlQ3QJQW5eILRagyUQ==$Hkc0u+MGah6eDWB+bAAIxjOy6+qXcZpBOSlpqsw7vNw='),
(20,N'Võ Minh Châu',N'PBKDF2$100000$NTfHCht8l8ln5LH25Dn+Hw==$beC43cOfJ1MYKHlssPcqk8r7GW+27VMsIlxp3pTsXug='),
(21,N'Đặng Thành Đạt',N'PBKDF2$100000$K4U2Bvg5mJGxnx31jcLxBw==$niIF6qGcdbt3Cb6WrwTdEsdItXSQk3tbfwZw+3CJ6ZI='),
(22,N'Bùi Khánh Vy',N'PBKDF2$100000$eRDlN775NTE1rwSkP5dURw==$zhPAG0CKPyvqW1rD/yRjlhlbAFzp6O3yVEeob6D0dK0='),
(23,N'Đỗ Hải Đăng',N'PBKDF2$100000$+S3gruee2X+cC34EcHYByg==$/eKKswendTvJLg6cRpFAMtXQOYLUkPCSO0DJEioFvhk='),
(24,N'Hồ Ngọc Hân',N'PBKDF2$100000$x+/jXLOxY1RE6NEXEsIIuQ==$ZYULsntowABF9frM0KJ4Rg06LgMer/E8pCGEex/YJcE='),
(25,N'Phan Trọng Nghĩa',N'PBKDF2$100000$xJoIV9UIueUHhSI23jaqWA==$ZzQdriOwq2eU2grTnQ/64at7xM1hkaeYgNWObn4TKwY='),
(26,N'Ngô Ánh Dương',N'PBKDF2$100000$uVoWMy46sXZV2LSUzsf8EA==$EmkX7++Ajs1VgShFxkxTRGCGkI2HipveIwAqwyz9GeI='),
(27,N'Dương Minh Triết',N'PBKDF2$100000$KFGSEySjC7c/6Iag0vG+tw==$E3yK+d7pjjEoCBOsarTmwdhzz2PcaOgVQTEU1/EqaWE='),
(28,N'Vũ Phương Thảo',N'PBKDF2$100000$qHlyU5L5Q1LuDp2dvcxW5A==$clWksrwcnW0jVVhUE7twlr4qJT8iVAVDBqyJejHXRVY='),
(29,N'Lâm Bảo Ngọc',N'PBKDF2$100000$GgkD8HQnUGV8IroRcjrOkQ==$DZUB5if8qMnsz49gADBanyDAC/7M+jDw25BdZIVKzvU='),
(30,N'Mai Anh Thư',N'PBKDF2$100000$sOKuTq2hnif5ZzosFdaJLw==$yxQk72LIjI0JP8ummdwsYEe0HdasLfhoaAIibaOXKQI='),
(31,N'Nguyễn Đức Long',N'PBKDF2$100000$9Ipt712Es+ZJ86/a2g6s1w==$2mXcghGtXqj4N8/WjyxzW78sW7WTJTv8+Z47FRra+DE='),
(32,N'Trần Gia Hân',N'PBKDF2$100000$nLsW92eN8B2PQHu0l3AIbg==$5Rp6VxydzblWPIrniNJzAsMp+81oaNurzA26+pfNYx0='),
(33,N'Lê Thị Cẩm Tú',N'PBKDF2$100000$w5xYhdHIOkNTwTa5NPZ0Vg==$FQeZO1Vi47HPZ4SAbgCxXjXvymBCQksyrwBtw8lg3JM='),
(34,N'Phạm Văn Hòa',N'PBKDF2$100000$uoFXaXS7rQ1NqmkfltCBxQ==$AAUT6mCiqZpBKWWqlrrmok+1HkEp8XDzr5h0qt1MimU='),
(35,N'Võ Thanh Bình',N'PBKDF2$100000$Ny1CUVu51+TWCqJwtSJeMQ==$OG2zvjvcN5Be2SCFw4xDiQabk1JecUbmRpvhMVHB7Ys=');
DECLARE @reader int,@user int,@card int,@name nvarchar(150),@username nvarchar(50),@email nvarchar(100),@phone nvarchar(20),@expiry date,@issued date,@state tinyint,@soThe nvarchar(50),@targetCode nvarchar(50),@maxReaderCode bigint;


-- Độc giả khởi tạo dùng khóa tự nhiên ổn định: username dg001..dg032 và email docgiaNNN@thuvien.local.
-- MaDocGia mới tuân theo convention DG + 6 chữ số; các quan hệ khác dùng DocGia.Id nên đổi mã không phá FK.
SET @n=1;
WHILE @n<=35 BEGIN
 SELECT @name=Name FROM @Readers WHERE N=@n;
 SET @username=N'dg'+RIGHT('000'+CAST(@n AS varchar(3)),3);
 SET @email=N'docgia'+RIGHT('000'+CAST(@n AS varchar(3)),3)+N'@thuvien.local';
 SET @phone=N'090800'+RIGHT('0000'+CAST(@n AS varchar(4)),4);
 SET @reader=NULL;SET @user=NULL;SET @card=NULL;

 IF @n<=32 BEGIN
  SELECT TOP 1 @user=Id
  FROM dbo.NguoiDung
  WHERE TenDangNhap=@username OR Email=@email
  ORDER BY CASE WHEN TenDangNhap=@username THEN 0 ELSE 1 END,Id;

  IF @user IS NULL BEGIN
   IF EXISTS(SELECT 1 FROM dbo.NguoiDung WHERE TenDangNhap=@username OR Email=@email)
      THROW 51003,N'Tài khoản độc giả khởi tạo trùng dữ liệu khác. Không ghi đè tài khoản hiện có.',1;
   INSERT dbo.NguoiDung(TenDangNhap,MatKhauHash,HoTen,Email,SoDienThoai,TrangThai,NgayTao)
   SELECT @username,Hash,Name,@email,@phone,1,DATEADD(day,-400,@today) FROM @Readers WHERE N=@n;
   SET @user=SCOPE_IDENTITY();
  END
  ELSE BEGIN
   UPDATE dbo.NguoiDung
      SET Email=COALESCE(NULLIF(Email,N''),@email)
   WHERE Id=@user;
  END;

  IF NOT EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro uv JOIN dbo.VaiTro v ON v.Id=uv.VaiTroId WHERE uv.NguoiDungId=@user AND v.TenVaiTro=N'DOCGIA')
     INSERT dbo.NguoiDung_VaiTro(NguoiDungId,VaiTroId) SELECT @user,Id FROM dbo.VaiTro WHERE TenVaiTro=N'DOCGIA';
 END;

 SELECT TOP 1 @reader=d.Id
 FROM dbo.DocGia d
 WHERE (@user IS NOT NULL AND d.NguoiDungId=@user)
    OR d.Email=@email
    OR (d.SoDienThoai=@phone AND d.HoTen=@name)
 ORDER BY CASE WHEN @user IS NOT NULL AND d.NguoiDungId=@user THEN 0 WHEN d.Email=@email THEN 1 ELSE 2 END,d.Id;

 IF @reader IS NULL BEGIN
  INSERT dbo.DocGia(NguoiDungId,MaDocGia,HoTen,NgaySinh,GioiTinh,SoDienThoai,Email,DiaChi,TrangThai,NgayTao)
  VALUES(@user,N'TMP-DG-INIT-'+RIGHT('000'+CAST(@n AS varchar(3)),3),@name,DATEADD(day,@n*41,CONVERT(date,'19980101',112)),CASE WHEN @n%2=0 THEN 2 ELSE 1 END,@phone,@email,N'Thành phố Hồ Chí Minh',CASE WHEN @n>=34 THEN 0 ELSE 1 END,DATEADD(day,-400,@today));
  SET @reader=SCOPE_IDENTITY();
 END;

 -- Chỉ đổi MaDocGia tạm đúng một lần. Generator dùng cùng convention runtime: MAX phần số của DGxxxxxx + 1.
 SELECT @targetCode=MaDocGia FROM dbo.DocGia WHERE Id=@reader;
 IF @targetCode LIKE N'TMP-DG-INIT-%' BEGIN
  SELECT @maxReaderCode=ISNULL(MAX(TRY_CONVERT(bigint,SUBSTRING(MaDocGia,3,48))),0)
  FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK)
  WHERE MaDocGia LIKE N'DG%' AND TRY_CONVERT(bigint,SUBSTRING(MaDocGia,3,48)) IS NOT NULL;
  SET @maxReaderCode=@maxReaderCode+1;
  WHILE EXISTS(SELECT 1 FROM dbo.DocGia WHERE MaDocGia=N'DG'+RIGHT(N'000000'+CONVERT(nvarchar(20),@maxReaderCode),6)) SET @maxReaderCode=@maxReaderCode+1;
  SET @targetCode=N'DG'+RIGHT(N'000000'+CONVERT(nvarchar(20),@maxReaderCode),6);
  UPDATE dbo.DocGia SET MaDocGia=@targetCode WHERE Id=@reader;
 END;
 UPDATE dbo.DocGia
    SET Email=CASE WHEN Email IS NULL OR LTRIM(RTRIM(Email))=N'' THEN @email ELSE Email END,
        DiaChi=DiaChi
 WHERE Id=@reader;
 IF @n>=34 AND NOT EXISTS(SELECT 1 FROM dbo.LichSuTrangThaiDocGia WHERE DocGiaId=@reader AND TrangThaiMoi=0)
    INSERT dbo.LichSuTrangThaiDocGia(DocGiaId,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId) VALUES(@reader,1,0,N'Đã hoàn tất chương trình học',@staff);

 IF @n<=32 BEGIN
  SELECT @card=Id FROM dbo.TheDocGia WHERE DocGiaId=@reader;
  IF @card IS NULL BEGIN
   SET @expiry=DATEADD(day,CASE WHEN @n IN(29,30) THEN -15 WHEN @n IN(26,27,28) THEN 7 ELSE 240 END,@today);
   SET @issued=DATEADD(month,-12,@expiry);
   SET @state=CASE WHEN @n IN(31,32) THEN 0 ELSE 1 END;
   INSERT dbo.TheDocGia(DocGiaId,SoThe,NgayCap,NgayHetHan,TrangThai,NguoiCapId,GhiChu)
   VALUES(@reader,N'TMP-CARD-INIT-'+RIGHT(N'000'+CONVERT(nvarchar(10),@n),3),@issued,@expiry,@state,@staff,
          CASE WHEN @n=31 THEN N'Độc giả báo mất thẻ' WHEN @n=32 THEN N'Tạm khóa theo yêu cầu độc giả' ELSE NULL END);
   SET @card=SCOPE_IDENTITY();
   SET @soThe=CASE WHEN @card<10000 THEN N'THE'+RIGHT(N'0000'+CONVERT(nvarchar(20),@card),4) ELSE N'THE'+CONVERT(nvarchar(20),@card) END;
   IF EXISTS(SELECT 1 FROM dbo.TheDocGia WHERE SoThe=@soThe AND Id<>@card) THROW 51008,N'Số thẻ tự sinh đã tồn tại.',1;
   UPDATE dbo.TheDocGia SET SoThe=@soThe WHERE Id=@card;
   INSERT dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,NgayHetHanMoi,TrangThaiMoi,LyDo,NguoiThucHienId,ThoiGianThucHien) VALUES(@card,1,@expiry,1,N'Cấp thẻ 12 tháng',@staff,@issued);
   IF @state=0 INSERT dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId,ThoiGianThucHien)
      VALUES(@card,3,1,0,CASE WHEN @n=31 THEN N'Độc giả báo mất thẻ' ELSE N'Tạm khóa theo yêu cầu độc giả' END,@staff,DATEADD(day,-2,@today));
  END;
 END;
 SET @n+=1;
END;

-- Hai mươi phiếu mượn, trong đó tám phiếu đã trả. Mỗi bản sách chỉ tham gia tối đa một tình huống khởi tạo.
DECLARE @warningDays int=(SELECT TRY_CONVERT(int,GiaTri) FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N'SO_NGAY_CANH_BAO_SAP_DEN_HAN'),
 @heavyPct int=(SELECT TRY_CONVERT(int,GiaTri) FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N'TY_LE_BOI_THUONG_HU_HONG_NANG'),
 @lostPct int=(SELECT TRY_CONVERT(int,GiaTri) FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=N'TY_LE_BOI_THUONG_MAT_SACH');
IF @warningDays IS NULL OR @warningDays NOT BETWEEN 0 AND 30
   OR @heavyPct IS NULL OR @heavyPct NOT BETWEEN 1 AND 100 OR @lostPct IS NULL OR @lostPct NOT BETWEEN 1 AND 100
    THROW 51009,N'Cấu hình cảnh báo hoặc tỷ lệ bồi thường không hợp lệ.',1;
DECLARE @loan int,@line int,@ret int,@retline int,@ban int,@due date,@start date,@returned date,@condition tinyint,@status tinyint,@amount decimal(18,2),@penalty int,@kind tinyint,@late int,@amountRate decimal(18,2);
SET @n=1;
WHILE @n<=20 BEGIN
 SET @code=N'PM'+RIGHT('000000'+CAST(100+@n AS varchar(6)),6);
 IF NOT EXISTS(SELECT 1 FROM PhieuMuon WHERE MaPhieuMuon=@code) BEGIN
  SELECT @reader=d.Id,@card=t.Id FROM DocGia d JOIN TheDocGia t ON t.DocGiaId=d.Id WHERE d.Email=N'docgia'+RIGHT('000'+CAST(@n AS varchar(3)),3)+N'@thuvien.local';
  SET @due=DATEADD(day,CASE WHEN @n<=6 THEN CASE WHEN @borrow<@warningDays+5 THEN @borrow ELSE @warningDays+5 END
    WHEN @n<=9 THEN CASE WHEN @borrow<@warningDays THEN @borrow ELSE @warningDays END WHEN @n<=12 THEN -5 ELSE -(@n-12)*3 END,@today);
  SET @start=DATEADD(day,-@borrow,@due);
  -- Preserve all card dates; reject scenarios incompatible with the existing policy.
  IF (SELECT NgayCap FROM TheDocGia WHERE Id=@card)>@start THROW 51004,N'Quy định thời gian mượn không phù hợp bộ tình huống dữ liệu ban đầu 12 tháng.',1;
  INSERT PhieuMuon(MaPhieuMuon,TheDocGiaId,NgayMuon,TrangThai,NguoiTaoId,GhiChu) VALUES(@code,@card,@start,CASE WHEN @n>12 THEN 2 ELSE 1 END,@staff,NULL);SET @loan=SCOPE_IDENTITY();
  SET @copy=1;
  WHILE @copy<=CASE WHEN @n<=4 AND @maxBooks>=2 THEN 2 ELSE 1 END BEGIN
   SELECT @ban=Id FROM @Copies WHERE N=CASE WHEN @copy=1 THEN @n ELSE @n+20 END AND CopyNo=1;
   IF @ban IS NULL THROW 51005,N'Thiếu bản sách khởi tạo cho giao dịch.',1;
   IF (SELECT NgayNhap FROM BanSach WHERE Id=@ban)>@start THROW 51006,N'Ngày nhập sau ngày mượn; kiểm tra quy định mượn hiện tại.',1;
   INSERT ChiTietPhieuMuon(PhieuMuonId,BanSachId,HanTra) VALUES(@loan,@ban,@due);SET @line=SCOPE_IDENTITY();
   UPDATE BanSach SET TrangThai=2 WHERE Id=@ban;
   INSERT LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NgayThayDoi,NguoiThucHienId) VALUES(@ban,1,2,N'Mượn sách',N'Phiếu mượn '+@code,@start,@staff);
   IF @n>12 BEGIN
    SET @returned=DATEADD(day,CASE WHEN @n IN(13,14,16) THEN 2 ELSE -1 END,@due);SET @late=CASE WHEN @returned>@due THEN DATEDIFF(day,@due,@returned) ELSE 0 END;
    SET @condition=CASE WHEN @n=18 THEN 2 WHEN @n=19 THEN 3 WHEN @n=20 THEN 4 ELSE 1 END;SET @status=CASE WHEN @condition=1 THEN 1 WHEN @condition=4 THEN 4 ELSE 3 END;
    INSERT PhieuTra(MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu) VALUES(REPLACE(@code,'PM','PT'),@loan,@returned,@staff,NULL);SET @ret=SCOPE_IDENTITY();
    INSERT ChiTietPhieuTra(PhieuTraId,ChiTietPhieuMuonId,TrangThaiTra,TinhTrangKhiTra,TinhTrang,GhiChu) VALUES(@ret,@line,CASE WHEN @condition=1 THEN 1 WHEN @condition=4 THEN 3 ELSE 2 END,@condition,CASE @condition WHEN 1 THEN N'Bình thường' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' ELSE N'Mất' END,CASE @condition WHEN 1 THEN N'Trả sách nguyên vẹn' WHEN 2 THEN N'Bìa gấp và bong mép' WHEN 3 THEN N'Sách bị ướt, không thể sử dụng' ELSE N'Độc giả báo thất lạc' END);SET @retline=SCOPE_IDENTITY();
    UPDATE BanSach SET TrangThai=@status,TinhTrang=CASE @condition WHEN 1 THEN N'Tốt' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' ELSE N'Mất' END WHERE Id=@ban;
    INSERT LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NgayThayDoi,NguoiThucHienId) VALUES(@ban,2,@status,N'Trả sách',N'Phiếu trả '+REPLACE(@code,'PM','PT'),@returned,@staff);
    SET @kind=CASE WHEN @condition>1 THEN @condition ELSE 1 END;SELECT @price=GiaNhap FROM BanSach WHERE Id=@ban;
    SET @amountRate=CASE @kind WHEN 1 THEN @daily WHEN 2 THEN @light ELSE NULL END;
    SET @amount=CASE @kind WHEN 1 THEN @late*@daily WHEN 2 THEN @light
        WHEN 3 THEN ROUND(@price*@heavyPct/100.0,2) ELSE ROUND(@price*@lostPct/100.0,2) END;
    IF @amount>0 BEGIN
     INSERT KhoanPhat(MaKhoanPhat,DocGiaId,PhieuMuonId,ChiTietPhieuMuonId,BanSachId,ChiTietPhieuTraId,LoaiPhat,SoTien,LyDo,TrangThai,NgayTao,GiaTriBanSachSnapshot,SoNgayQuaHan,MucPhatSnapshot,NguonTuDong,NguoiTaoId)
     VALUES(N'KP'+RIGHT('000000'+CAST(100+@n AS varchar(6)),6),@reader,@loan,@line,@ban,@retline,@kind,@amount,CASE @kind WHEN 1 THEN N'Trả quá hạn 2 ngày; tính theo quy định tại thời điểm phát sinh' WHEN 2 THEN N'Bìa bong mép; mức phạt hư hỏng nhẹ theo quy định' WHEN 3 THEN N'Sách bị ướt; bồi thường theo tỷ lệ trên giá nhập' ELSE N'Mất sách; bồi thường theo tỷ lệ trên giá nhập' END,CASE WHEN @n%2=0 THEN 2 ELSE 1 END,@returned,@price,CASE WHEN @kind=1 THEN @late ELSE NULL END,@amountRate,1,@staff);SET @penalty=SCOPE_IDENTITY();
     IF @n%2=0 INSERT ThanhToanPhat(KhoanPhatId,MaThanhToan,NgayThanhToan,SoTien,PhuongThucThanhToan,NguoiThuId,GhiChu) VALUES(@penalty,N'TT'+RIGHT('000000'+CAST(100+@n AS varchar(6)),6),DATEADD(day,1,@returned),@amount,1,@staff,N'Thanh toán khoản phạt');
    END;
   END;SET @copy+=1;
  END;
 END;SET @n+=1;
END;
-- One damaged spare copy and two withdrawn copies, all with lifecycle history.
SET @n=48;
WHILE @n<=50 BEGIN
 SELECT @ban=Id FROM @Copies WHERE N=@n AND CopyNo=2;
 IF NOT EXISTS(SELECT 1 FROM LichSuTrangThaiBanSach WHERE BanSachId=@ban AND LoaiThayDoi=N'Kiểm kê') BEGIN
  SET @status=CASE WHEN @n=48 THEN 3 ELSE 5 END;
  UPDATE BanSach SET TrangThai=@status,TinhTrang=CASE WHEN @n=48 THEN N'Bong gáy khi kiểm kê' ELSE N'Hủy theo biên bản kiểm kê' END WHERE Id=@ban;
  INSERT LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NgayThayDoi,NguoiThucHienId) VALUES(@ban,1,@status,N'Kiểm kê',N'Kiểm kê kho sách',DATEADD(day,-2,@today),@warehouse);
 END;SET @n+=1;
END;
 
    -- Cấp các thẻ còn thiếu sau khi giao dịch đã tham chiếu số thẻ gốc.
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

COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
