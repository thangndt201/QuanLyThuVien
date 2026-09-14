\# 📚 Hệ Thống Quản Lý Thư Viện



Đồ án phát triển ứng dụng \*\*Quản lý Thư viện\*\* sử dụng \*\*C#\*\*, \*\*WPF\*\*, \*\*SQL Server\*\* và kiến trúc phân tầng \*\*ET - DAL - BUS - GUI\*\*.



\## Cấu trúc Solution



Tên Solution:



```text

QLThuVien\_Nhom13

```



Cấu trúc các project:



```text

QLThuVien\_Nhom13

│

├── QLThuVien.ET

│   ├── Entities

│   ├── DTOs

│   └── Enums

│

├── QLThuVien.DAL

│   ├── Data

│   └── Repositories

│

├── QLThuVien.BUS

│

└── QLThuVien.GUI

&#x20;   ├── Views

&#x20;   ├── ViewModels

&#x20;   ├── Common

&#x20;   └── Resources

```



\---



\## 1. QLThuVien.ET



Project `QLThuVien.ET` chứa các đối tượng dữ liệu được sử dụng chung trong hệ thống.



\### Entities



Chứa các class tương ứng với các bảng trong database.



Ví dụ:



```text

DauSach

BanSach

DocGia

PhieuMuon

ChiTietPhieuMuon

...

```



\### DTOs



Chứa các class dùng để truyền hoặc tổng hợp dữ liệu phục vụ cho nghiệp vụ và giao diện.



DTO có thể lấy dữ liệu từ nhiều bảng khác nhau.



Ví dụ:



```text

SachDangMuonDTO

DashboardDTO

GoiYSachDTO

```



\### Enums



Chứa các giá trị trạng thái hoặc loại dữ liệu cố định để code dễ đọc và quản lý hơn.



Ví dụ:



```text

TrangThaiBanSach

TrangThaiDatTruoc

LoaiPhat

```



> \*\*Hiểu đơn giản:\*\* ET là nơi chứa các đối tượng dữ liệu được truyền qua lại giữa các tầng.



\---



\## 2. QLThuVien.DAL



DAL (\*\*Data Access Layer\*\*) là tầng chịu trách nhiệm làm việc với database.



\### Data



Chứa các thành phần phục vụ việc kết nối và cấu hình Entity Framework Core với SQL Server.



Ví dụ:



```text

QLThuVienDbContext.cs

```



\### Repositories



Chứa các class thực hiện truy vấn và thao tác dữ liệu.



Ví dụ sau này có thể có:



```text

DauSachDAL.cs

BanSachDAL.cs

DocGiaDAL.cs

MuonSachDAL.cs

```



DAL chịu trách nhiệm các thao tác như:



\* Lấy dữ liệu

\* Thêm dữ liệu

\* Cập nhật dữ liệu

\* Xóa dữ liệu

\* Tìm kiếm

\* Truy vấn database



DAL không chịu trách nhiệm xử lý các quy tắc nghiệp vụ.



> \*\*Hiểu đơn giản:\*\* DAL là tầng lấy và lưu dữ liệu trong SQL Server.



\---



\## 3. QLThuVien.BUS



BUS (\*\*Business Logic Layer\*\*) là tầng xử lý các quy tắc và nghiệp vụ của hệ thống.



Các class BUS được đặt trực tiếp trong project `QLThuVien.BUS`, không tạo thêm thư mục con.



Khi các chức năng được xác định và phát triển, có thể bổ sung các class như:



```text

QLThuVien.BUS

│

├── DangNhapBUS.cs

├── DauSachBUS.cs

├── BanSachBUS.cs

├── DocGiaBUS.cs

├── MuonSachBUS.cs

├── TraSachBUS.cs

├── GiaHanBUS.cs

├── DatTruocBUS.cs

├── KhoanPhatBUS.cs

├── BaoCaoBUS.cs

└── GoiYSachBUS.cs

```



Các file trên sẽ được bổ sung dần theo những module thực tế của hệ thống.



Ví dụ đối với chức năng mượn sách, BUS có thể xử lý:



```text

Kiểm tra thẻ độc giả còn hạn

&#x20;       ↓

Kiểm tra thẻ có bị khóa không

&#x20;       ↓

Kiểm tra số lượng sách đang mượn

&#x20;       ↓

Kiểm tra bản sách có khả dụng không

&#x20;       ↓

Kiểm tra sách có được phép mượn về không

&#x20;       ↓

Hợp lệ → gọi DAL để lưu dữ liệu mượn sách

```



> \*\*Hiểu đơn giản:\*\* BUS quyết định một nghiệp vụ có được thực hiện hay không và cách nghiệp vụ đó được xử lý.



\---



\## 4. QLThuVien.GUI



Đây là project giao diện của hệ thống, được xây dựng bằng \*\*WPF\*\* và tổ chức theo hướng \*\*MVVM\*\*.



\### Views



Chứa các giao diện XAML mà người dùng nhìn thấy và thao tác.



Ví dụ sau này có thể có:



```text

LoginWindow.xaml

DauSachView.xaml

MuonSachView.xaml

...

```



\### ViewModels



Là tầng trung gian giữa `View` và `BUS`.



ViewModel quản lý:



\* Dữ liệu hiển thị trên giao diện

\* Dữ liệu người dùng nhập

\* Command của các Button

\* Trạng thái của giao diện



Ví dụ:



```text

DauSachViewModel.cs

MuonSachViewModel.cs

...

```



\### Common



Chứa các thành phần dùng chung cho GUI.



Hiện tại gồm:



```text

BaseViewModel.cs

RelayCommand.cs

```



\* `BaseViewModel`: hỗ trợ Data Binding và thông báo khi dữ liệu thay đổi.

\* `RelayCommand`: hỗ trợ binding Command giữa View và ViewModel.



\### Resources



Chứa các tài nguyên giao diện dùng chung.



Ví dụ:



```text

Styles.xaml

Images

Icons

```



Có thể sử dụng để quản lý:



\* Style

\* Màu sắc

\* Font

\* Hình ảnh

\* Icon

\* Giao diện dùng chung



> \*\*Hiểu đơn giản:\*\* GUI là phần giao diện mà người dùng nhìn thấy và thao tác.



\---



\## Luồng hoạt động chung



Hệ thống hoạt động theo luồng:



```text

View

&#x20; ↓

ViewModel

&#x20; ↓

BUS

&#x20; ↓

DAL

&#x20; ↓

SQL Server

```



Ví dụ đối với chức năng tìm kiếm sách:



```text

DauSachView

&#x20;     ↓

DauSachViewModel

&#x20;     ↓

DauSachBUS

&#x20;     ↓

DauSachDAL

&#x20;     ↓

SQL Server

```



Sau khi lấy được dữ liệu, kết quả sẽ được trả ngược lại để hiển thị trên giao diện.



\---



\## Quan hệ giữa các project



```text

QLThuVien.GUI

&#x20;     ↓

QLThuVien.BUS

&#x20;     ↓

QLThuVien.DAL

&#x20;     ↓

SQL Server

```



`QLThuVien.ET` chứa các đối tượng dữ liệu được sử dụng chung giữa các tầng.



\### Quy tắc chính



\*\*GUI không truy cập trực tiếp vào database.\*\*



Các nghiệp vụ phải đi theo luồng:



```text

GUI → BUS → DAL → Database

```



Điều này giúp tách biệt giao diện, nghiệp vụ và xử lý dữ liệu, từ đó hệ thống dễ phát triển và bảo trì hơn.



\---



\## Công nghệ sử dụng



\* C#

\* WPF

\* MVVM

\* .NET

\* Entity Framework Core

\* LINQ

\* SQL Server

\* Git / GitHub



\---



\## Ghi chú phát triển



Cấu trúc hiện tại mới là phần khung ban đầu của hệ thống.



Các `View`, `ViewModel`, `BUS`, `DAL`, `DTO` và các thành phần khác sẽ được bổ sung dần khi nhóm xác định và triển khai từng module cụ thể.



