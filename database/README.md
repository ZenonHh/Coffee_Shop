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

## 2. Khởi Tạo Cơ Sở Dữ Liệu (Một File Duy Nhất)
Chạy **một file duy nhất**: [`CoffeeShopDBNEW.sql`](CoffeeShopDBNEW.sql). File tạo 41 bảng (bao gồm các bảng legacy), áp dụng schema hiện tại cho khuyến mãi/voucher, khảo sát và lịch sử trạng thái đơn, rồi nạp dữ liệu demo cho menu, đơn hàng, báo cáo, khuyến mãi, voucher, khảo sát, phản hồi và liên hệ.

> **Cảnh báo:** đây là script khởi tạo lại database, không phải migration an toàn. Script xóa các bảng hiện có trong `CoffeeShopDb` trước khi tạo lại và sẽ xóa dữ liệu đang có. Sao lưu trước; chỉ chạy trên database demo/dev có thể khởi tạo mới.

Script tự tạo database `CoffeeShopDb` nếu chưa có. Chạy bằng SSMS/Azure Data Studio hoặc `sqlcmd`:

Cách chạy:
1. Mở SQL Server Management Studio (SSMS) hoặc Azure Data Studio.
2. Mở file [`CoffeeShopDBNEW.sql`](CoffeeShopDBNEW.sql) và nhấn **Execute (F5)**.
3. Hoặc chạy qua terminal `sqlcmd`:
   ```powershell
   sqlcmd -S "localhost" -E -C -i "database\CoffeeShopDBNEW.sql"
   ```

File setup đã bao gồm dữ liệu demo báo cáo và khuyến mãi; không cần chạy riêng
`seed_statistics_2026.sql`, `seed_promotion_programs.sql` hoặc các migration
schema sau khi khởi tạo database mới từ file này. Các script riêng vẫn có thể
dùng để cập nhật một database cũ; đọc kỹ điều kiện và sao lưu trước khi chạy.

Tên server/database trong connection string của ứng dụng phải trỏ đúng nơi vừa
chạy script. Nếu database cũ báo thiếu `DoiTuong`, `LuotThamGiaKhaoSat` hoặc
các bảng khảo sát liên quan, chạy
[`fix_missing_survey_audience_column.sql`](fix_missing_survey_audience_column.sql)
trên đúng database ứng dụng đang kết nối. Script bổ sung schema khảo sát còn
thiếu theo cách idempotent, không xóa dữ liệu. Ví dụ với LocalDB:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -d "CoffeeShopDb" -i "database\fix_missing_survey_audience_column.sql"
```

Nếu `Database=` trong connection string có tên khác (chẳng hạn `CoffeeShopDp`
khi kiểm tra), thay `CoffeeShopDb` trong lệnh bằng đúng tên đó. Script vá chỉ
thêm/sửa schema khảo sát, không xóa dữ liệu hiện có.

## 3. Tài Khoản Quản Trị Mẫu
- **Admin**: `admin` / Mật khẩu: `123456` (Vai trò: Quản trị viên)
- **Khách hàng**: `user01` / Mật khẩu: `123456`

## 4. Cập Nhật Database Cũ
Các bước dưới đây chỉ dành cho database được tạo từ những bản script cũ, không
dành cho database mới vừa khởi tạo bằng `CoffeeShopDBNEW.sql`.

Nếu database đã được tạo trước đó bằng `coffee_shop_mssql.sql`, chạy script
[`migrations/20261109_make_legacy_survey_invitation_optional.sql`](migrations/20261109_make_legacy_survey_invitation_optional.sql)
trong SSMS hoặc `sqlcmd`. Script chỉ đổi cột legacy `MaLoiMoi` trong `CauTraLoi`
thành cho phép `NULL`, để câu trả lời khảo sát mới không cần mã lời mời cũ.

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
