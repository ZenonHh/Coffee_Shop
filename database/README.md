# Hướng Dẫn Cơ Sở Dữ Liệu (Microsoft SQL Server)

Dự án Katinat Coffee sử dụng cơ sở dữ liệu **Microsoft SQL Server (MSSQL)** kết hợp với **Entity Framework Core 8.0**.

## 1. Kết Nối CSDL
- Cấu hình chuỗi kết nối nằm tại [`appsettings.json`](../appsettings.json):
  ```json
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=CoffeeShopDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
  ```
  *(Lưu ý: Nếu dùng SQLEXPRESS thì đổi Server thành `.\\SQLEXPRESS`, nếu dùng LocalDB thì `(localdb)\\MSSQLLocalDB`)*

## 2. Khởi Tạo Cơ Sở Dữ Liệu (File Duy Nhất Chia Sẻ Cho Cả Nhóm)
Chỉ cần chạy **1 file duy nhất**: [`CoffeeShopDBNEW.sql`](CoffeeShopDBNEW.sql)
- Đã gộp toàn bộ **33 bảng**, quan hệ khóa ngoại (Foreign Keys), biến thể size M/L, giỏ hàng, vouchers, liên hệ, quản lý kho, tài khoản admin/nhân viên và 48 sản phẩm mẫu đầy đủ.
- Tự động tạo `CoffeeShopDb` nếu chưa có mà không bị lỗi đường dẫn cố định.
- Chạy được nhiều lần (idempotent) mà không bị xung đột khóa hoặc bảng đã tồn tại.
- Hóa đơn hoàn tất mẫu được gán cho nhân viên quản lý để minh họa báo cáo doanh thu theo nhân viên.

Cách chạy:
1. Mở SQL Server Management Studio (SSMS) hoặc Azure Data Studio.
2. Mở file [`CoffeeShopDBNEW.sql`](CoffeeShopDBNEW.sql) và nhấn **Execute (F5)**.
3. Hoặc chạy qua terminal `sqlcmd`:
   ```powershell
   sqlcmd -S "localhost" -E -C -i "database\CoffeeShopDBNEW.sql"
   ```

Để bổ sung dữ liệu mẫu cho báo cáo thu/chi và doanh thu theo sản phẩm năm 2026,
chạy [`seed_statistics_2026.sql`](seed_statistics_2026.sql) trong SSMS trên đúng
cơ sở dữ liệu ứng dụng đang dùng. Script thêm hóa đơn hoàn thành và phiếu nhập
đã duyệt đến ngày hiện tại, dùng sản phẩm/nhân viên/nhà cung cấp có sẵn và không
thêm trùng nếu chạy lại.

Để thêm dữ liệu mẫu cho màn hình quản lý khuyến mãi, chạy
[`seed_promotion_programs.sql`](seed_promotion_programs.sql) trên database ứng
dụng. Script tạo hoặc cập nhật 10 chương trình mẫu, gồm các chương trình đang
diễn ra, sắp diễn ra, tạm ngưng và đã kết thúc; mỗi chương trình được gắn với
sản phẩm đang bán và mức giảm cụ thể. Có thể chạy lại mà không tạo trùng chương
trình hoặc sản phẩm trong chương trình.

## 3. Tài Khoản Quản Trị Mẫu
- **Admin**: `admin` / Mật khẩu: `123456` (Vai trò: Quản trị viên)
- **Khách hàng**: `user01` / Mật khẩu: `123456`

## 4. Cập Nhật Database Đã Tạo
Nếu database đã được tạo trước đó bằng `coffee_shop_mssql.sql`, chạy script
[`migrations/20261109_make_legacy_survey_invitation_optional.sql`](migrations/20261109_make_legacy_survey_invitation_optional.sql)
trong SSMS hoặc `sqlcmd`. Script chỉ đổi cột legacy `MaLoiMoi` trong `CauTraLoi`
thành cho phép `NULL`, để câu trả lời khảo sát mới không cần mã lời mời cũ.

Với database được tạo từ `CoffeeShopDBNEW.sql`, chạy các migration còn thiếu trong
`migrations/` theo thứ tự ngày để bổ sung schema cho các chức năng mới. Bản sửa tên
bảng đã tồn tại là [`migrations/20261116_align_case_sensitive_table_names.sql`](migrations/20261116_align_case_sensitive_table_names.sql);
nó giữ nguyên dữ liệu và đồng bộ tên một số bảng với mapping EF Core.

Với database cũ chưa có cột voucher gắn với khách hàng, chạy
[`ScopeRedeemedVouchersToCustomers.sql`](ScopeRedeemedVouchersToCustomers.sql).
Script này phải chạy trên đúng database mà API đang kết nối; ứng dụng không tự áp dụng migration khi khởi động. Nếu API báo `Invalid column name 'MaKH'`, chạy script trên bằng SSMS hoặc `sqlcmd`, sau đó khởi động lại API.

Nếu đặt hàng thất bại do khóa ngoại cũ trên `HoaDon.MaCTKM`, chạy
[`migrations/20261216_fix_order_promotion_fk.sql`](migrations/20261216_fix_order_promotion_fk.sql)
trên database đang dùng. Script gỡ liên kết không tương thích tới bảng khuyến mãi
cũ và giữ khóa ngoại tới `ChuongTrinhKhuyenMai`.

Để hỗ trợ voucher áp dụng cho tất cả khách, theo hạng thẻ hoặc cho khách được
chọn, đồng thời ghi nhận trạng thái đã dùng theo từng khách, chạy
[`migrations/20261207_voucher_audience.sql`](migrations/20261207_voucher_audience.sql)
trên database đang dùng trước khi triển khai phiên bản ứng dụng mới. Migration
này bổ sung `Voucher.AudienceType`, `Voucher.AudienceTier` và bảng
`VoucherCustomer`, đồng thời chuyển dữ liệu voucher gán khách và lịch sử sử dụng
hiện có. Có thể chạy bằng SSMS hoặc:

```powershell
sqlcmd -S "localhost" -E -C -d "CoffeeShopDb" -i "database\migrations\20261207_voucher_audience.sql"
```
