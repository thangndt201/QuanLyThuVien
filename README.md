# QuanLyThuVien

Ứng dụng desktop quản lý thư viện được xây dựng bằng **C#, WPF, .NET Framework 4.7.2 và SQL Server**, tổ chức theo kiến trúc **ET – DAL – BUS – GUI**.

Dự án phát triển từ đồ án Quản lý Thư viện của **Nhóm 13**. Repository lưu phiên bản hoàn thiện để giới thiệu các chức năng, tham khảo source và tiếp tục phát triển.

## Chức năng chính

| Nhóm chức năng | Nội dung |
| --- | --- |
| Tra cứu sách | Tìm đầu sách, xem thông tin, vị trí và khả năng mượn về hoặc đọc tại chỗ. |
| Quản lý sách và kho | Quản lý đầu sách, bản sách, mã vạch, vị trí, trạng thái và các danh mục liên quan. |
| Nhập sách | Quản lý phiếu nhập, nhà cung cấp, bản sách và giá nhập. |
| Độc giả và thẻ | Quản lý hồ sơ, cấp thẻ, gia hạn thẻ và theo dõi lịch sử thẻ. |
| Mượn – trả | Lập phiếu mượn, trả từng cuốn, gia hạn và theo dõi hạn trả, lịch sử giao dịch. |
| Khoản phạt | Theo dõi phạt quá hạn, hư hỏng, mất sách và thanh toán theo quy định thư viện. |
| Báo cáo | Báo cáo độc giả, mượn – trả, khoản phạt, nhập sách và tình trạng kho. |
| Quản trị hệ thống | Quản lý tài khoản, vai trò, quyền truy cập và quy định thư viện. Ghi nhận lý do, người thực hiện và lịch sử khóa tài khoản. |
| Trợ lý AI | Tra cứu thông tin thư viện theo quyền của phiên đăng nhập, kết hợp dịch vụ AI tương thích OpenAI để trình bày kết quả sách công khai. |
| Excel | Nhập dữ liệu từ file `.xlsx`, xuất dữ liệu và sử dụng các file thử nhập trong thư mục `Ex`. |

Ứng dụng có chế độ khách, cổng độc giả và giao diện nghiệp vụ cho nhân viên, quản trị viên. Các màn hình và thao tác được hiển thị theo vai trò, quyền được cấp.

## Công nghệ và kiến trúc

| Thành phần | Công nghệ |
| --- | --- |
| Giao diện | WPF, XAML, C#, ViewModel và data binding |
| Nền tảng | .NET Framework 4.7.2 |
| Cơ sở dữ liệu | SQL Server, ADO.NET, truy vấn có tham số và transaction |
| Xác thực | Tài khoản, vai trò, quyền nghiệp vụ, mật khẩu băm PBKDF2 |
| Báo cáo | SAP Crystal Reports, các mẫu báo cáo `.rpt` |
| Kết nối AI | HTTP API tương thích OpenAI Chat Completions |
| Đóng gói | Inno Setup |

Luồng xử lý nghiệp vụ đi từ **GUI → BUS → DAL → SQL Server**. Các lớp dữ liệu trong **ET** được dùng chung giữa các tầng.

| Project | Trách nhiệm |
| --- | --- |
| `QLThuVien.ET` | Các lớp dữ liệu, mô hình nghiệp vụ, phiên đăng nhập và kết quả xử lý. |
| `QLThuVien.DAL` | Truy cập SQL Server, thực hiện truy vấn, transaction và chuẩn bị database. |
| `QLThuVien.BUS` | Kiểm tra dữ liệu, điều kiện nghiệp vụ, quyền truy cập và điều phối xử lý. |
| `QLThuVien.GUI` | Giao diện WPF, ViewModel, điều hướng và tương tác với người dùng. |

## Cấu trúc repository

```text
QuanLyThuVien/
├── QuanLyThuVien.sln
├── QLThuVien.ET/
├── QLThuVien.DAL/
│   └── CoSoDuLieu/
│       ├── QuanLyThuVien_schema.sql
│       ├── QuanLyThuVien_data.sql
│       ├── QuanLyThuVien_upgrade.sql
│       └── QuanLyThuVien_bo_sung_du_lieu.sql
├── QLThuVien.BUS/
├── QLThuVien.GUI/
│   ├── App.config
│   ├── Views/
│   ├── ViewModels/
│   ├── Services/
│   ├── Images/
│   └── Reports/
├── Ex/
├── QuanLyThuVien.iss
├── HuongDanDongGoi.md
└── README.md
```

## Chuẩn bị môi trường

- Máy Windows 64-bit.
- Visual Studio 2022 với workload **.NET desktop development**.
- **.NET Framework 4.7.2 Developer Pack** để build project. [Tải từ Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net472).
- SQL Server Express hoặc SQL Server Express LocalDB để lưu dữ liệu. [Thông tin cài đặt LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb).
- SAP Crystal Reports runtime cho .NET Framework bản 64-bit để dùng trình xem báo cáo Crystal. Code đang tham chiếu động các assembly phiên bản `13.0.4000.0`. Khi không nạp được Crystal, màn hình báo cáo sử dụng phần xem trước của ứng dụng.
- Inno Setup khi cần tạo bộ cài. [Trang tải chính thức](https://jrsoftware.org/inno-setup/downloads).

## Chạy từ source

### 1. Tải project

Clone repository hoặc tải bằng **Code → Download ZIP** trên GitHub.

```powershell
git clone https://github.com/thangndt201/QuanLyThuVien.git
cd QuanLyThuVien
```

### 2. Mở và build

1. Mở `QuanLyThuVien.sln` bằng Visual Studio.
2. Chọn `QLThuVien.GUI` làm **Startup Project**.
3. Chuyển cấu hình sang **Release**.
4. Chọn **Build → Rebuild Solution**.
5. Nhấn **F5** hoặc **Ctrl + F5** để chạy ứng dụng.

File chạy sau khi build nằm tại `QLThuVien.GUI\bin\Release\QLThuVien.GUI.exe`.

Có thể build Release x64 bằng lệnh sau trong **Developer PowerShell for VS 2022**, tại thư mục chứa solution.

```powershell
msbuild .\QuanLyThuVien.sln /t:Rebuild /p:Configuration=Release '/p:Platform=Any CPU' /p:PlatformTarget=x64 /p:Prefer32Bit=false /nologo /v:minimal
```

### 3. Chuẩn bị database

Trong `QLThuVien.GUI/App.config`, cấu hình mặc định sử dụng chế độ tự tìm kết nối.

```xml
<connectionStrings>
  <add name="QLThuVienDB"
       connectionString="AUTO"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

Hai thiết lập trong phần `<appSettings>` xác định database và instance ưu tiên.

```xml
<add key="DatabaseName" value="QuanLyThuVien_DB" />
<add key="DatabasePreferredServer" value=".\SQLEXPRESS" />
```

Ứng dụng thử instance ưu tiên trước, sau đó mới tìm instance dự phòng phù hợp như `(localdb)\MSSQLLocalDB` khi cần. Kết nối tự động sử dụng Windows Authentication.

Khi mở lần đầu, `DatabaseBootstrapper` tạo database, schema và dữ liệu khởi tạo nếu database chưa có hoặc còn trống. Với database đã có dữ liệu, ứng dụng áp dụng các migration còn thiếu. Tài khoản Windows chạy ứng dụng cần có quyền tạo database khi cài mới và quyền cập nhật schema khi nâng cấp.

Nếu máy dùng instance khác, sửa `DatabasePreferredServer` cho đúng trước khi chạy. Các script phục vụ cơ chế này nằm trong `QLThuVien.DAL/CoSoDuLieu`.

| File SQL | Vai trò |
| --- | --- |
| `QuanLyThuVien_schema.sql` | Định nghĩa cấu trúc database. |
| `QuanLyThuVien_data.sql` | Dữ liệu khởi tạo cho database trống. |
| `QuanLyThuVien_upgrade.sql` | Các migration nâng cấp schema. |
| `QuanLyThuVien_bo_sung_du_lieu.sql` | Bổ sung dữ liệu thủ công cho database đã có dữ liệu. |

Script bổ sung dữ liệu có các tham số `@DatabaseDich`, `@InstanceDich` và `@BSNgayCham` phục vụ lần triển khai cụ thể. Cần đối chiếu các tham số với môi trường thực tế trước khi chạy thủ công. Luồng khởi động ứng dụng sử dụng ba script schema, data và upgrade.

### 4. Đăng nhập thử

Dữ liệu khởi tạo có tài khoản quản trị sau để trải nghiệm các màn hình nghiệp vụ.

| Tên đăng nhập | Mật khẩu khởi tạo | Vai trò |
| --- | --- | --- |
| `admin` | `Admin@123` | Quản trị viên |

Thông tin này áp dụng cho database mới được tạo từ dữ liệu khởi tạo trong repository. Database đã sử dụng có thể đã thay đổi mật khẩu. Khi dùng dữ liệu thực tế, đổi mật khẩu quản trị qua chức năng tài khoản.

Có thể chọn **Tra cứu sách nhanh** tại màn hình đăng nhập để trải nghiệm chế độ khách.

## Trợ lý AI

Ứng dụng nhận diện chủ đề câu hỏi, kiểm tra phiên đăng nhập và quyền trước khi tra cứu. Hồ sơ cá nhân, thẻ, khoản phạt, phiếu nhập và các dữ liệu nghiệp vụ được xử lý bằng BUS/DAL trong ứng dụng.

Với câu hỏi sách công khai, ứng dụng lấy kết quả từ database rồi có thể gửi danh mục sách đã chọn lọc đến dịch vụ AI để diễn đạt câu trả lời. Request này sử dụng dữ liệu sách công khai và câu hỏi định sẵn. Câu hỏi gốc, lịch sử hội thoại và dữ liệu hồ sơ cá nhân được xử lý trong ứng dụng.

| Người sử dụng | Phạm vi tra cứu |
| --- | --- |
| Khách | Sách, vị trí, khả năng mượn và quy định công khai. |
| Độc giả | Thông tin công khai và hồ sơ, thẻ, sách đang mượn, lịch sử, khoản phạt của chính tài khoản đăng nhập. |
| Nhân viên | Thông tin công khai và dữ liệu nghiệp vụ theo quyền được cấp. |
| Quản trị viên | Các nhóm dữ liệu nghiệp vụ theo cơ chế nhận diện quản trị viên của hệ thống. |

Người được phép cấu hình mở **Trợ lý AI → Cấu hình trợ lý AI**, nhập endpoint, tên mô hình, khóa API và kiểm tra kết nối. Source hiện cấu hình endpoint AI Box và mô hình `qwen3.6-flash`, khóa API để trống. Có thể dùng dịch vụ tương thích OpenAI Chat Completions theo cấu hình của người triển khai.

Khi AI online tắt, chưa cấu hình hoặc kết nối thất bại, kết quả tra cứu sách được hiển thị trực tiếp từ dữ liệu thư viện. Trợ lý hoạt động ở chế độ chỉ đọc. Các thao tác lập phiếu, thu phạt, gia hạn và cập nhật tài khoản thực hiện tại màn hình nghiệp vụ.

Trong ô nhập chat, **Enter** gửi tin nhắn và **Shift + Enter** xuống dòng. Khóa API được nhập ở máy chạy ứng dụng và cần được giữ riêng khi chia sẻ source.

## Tạo bộ cài

1. Build bản **Release**.
2. Mở `QuanLyThuVien.iss` bằng **Inno Setup Compiler**.
3. Chọn **Build → Compile**.
4. Lấy bộ cài tại `App/Setup_QuanLyThuVien_x64.exe`.

Thư mục cài đặt mặc định là `%LocalAppData%\Programs\QuanLyThuVien`. Máy chạy cần có môi trường .NET Framework và SQL Server phù hợp, cùng Crystal Reports runtime khi sử dụng trình xem Crystal.

Các thao tác đóng gói được trình bày trong [hướng dẫn đóng gói](HuongDanDongGoi.md).

## Nguồn gốc dự án

Đồ án Quản lý Thư viện của **Nhóm 13** được thực hiện theo mô hình ứng dụng desktop nhiều tầng. Repository được duy trì tại tài khoản GitHub **thangndt201** để lưu trữ và phát triển phiên bản hiện tại.
