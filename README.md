# QTKD · Thực hành Phase 2

## Tuần 06

Tuần 06 bổ sung tạo và cập nhật khách hàng, lập và trình duyệt hợp đồng, quản lý bảng giá và dòng giá. API giữ kiến trúc Controller → Service → Repository → EF Core. Migration `AddContractSubmission` bổ sung nội dung và thời điểm gửi trên bảng hợp đồng của tuần 05. Dùng lệnh cập nhật database bên dưới để áp cả hai migration từ một database mới.

- [Danh sách API, mẫu HTTP và đối chiếu US03/CTR-01–03](docs/tuan-06/API.md)
- [Kịch bản demo và bảng chú thích 24 ảnh](docs/tuan-06/DEMO.md)
- Ảnh minh chứng theo nhóm [Khách hàng → Hợp đồng → Trình duyệt](docs/tuan-06/minh-chung/01-customer-contract-submit), [Bảng giá](docs/tuan-06/minh-chung/02-bang-gia) và [Đối chiếu dữ liệu](docs/tuan-06/minh-chung/03-doi-chieu-va-dong-thoi).
- Xem nhanh [trình duyệt bị từ chối vì thiếu phạm vi dịch vụ](docs/tuan-06/minh-chung/01-customer-contract-submit/07-submit-thieu-noi-dung.png), [trình duyệt thành công](docs/tuan-06/minh-chung/01-customer-contract-submit/11-submit-thanh-cong.png) và [truy vấn trong Supabase SQL Editor](docs/tuan-06/minh-chung/03-doi-chieu-va-dong-thoi/24-supabase-sql-editor.png).

## Nền tảng tuần 05

API đọc khách hàng và hợp đồng từ PostgreSQL. Migration `InitialCreate` tạo schema `qtkd` với 2 khách hàng, hợp đồng nháp `HD-2026-018` và bảng giá có 2 dòng.

### Kiến trúc mốc tuần 05

![Sơ đồ thành phần QTKD](docs/kien-truc.svg)

[Mã nguồn PlantUML](docs/kien-truc.puml)

Controller nhận HTTP request và trả status code. Service chuyển entity thành DTO. Repository dùng EF Core để truy vấn PostgreSQL. DemoData khai báo dữ liệu mẫu để migration chèn vào database cùng lúc với việc tạo bảng.

Mô hình rút gọn từ repo đồ án nhóm. Khóa ngoại nối khách hàng với hợp đồng, hợp đồng với bảng giá và bảng giá với dòng giá. `ContractNo` tương ứng với `ContractCode` của đồ án. `PriceItem` tương ứng với `PriceListLine`, lưu trực tiếp `ServiceCode` trong phạm vi tuần 5. Bảng giá dùng `EffectiveFrom` và `EffectiveTo` để mô tả khoảng thời gian hiệu lực.

## Cấu hình PostgreSQL trên Supabase

Cài .NET SDK 10 và EF Core CLI 10. Nếu chưa có CLI, chạy `dotnet tool install --global dotnet-ef --version "10.*"`.

Tạo project Supabase riêng cho bài. Mở **Connect → Session pooler** và lấy Host, Port, Database, User. Trong PowerShell tại thư mục chứa `QTKD.slnx`, thay Host và User bằng thông tin của project rồi chạy khối lệnh. PowerShell sẽ hỏi database password và lưu chuỗi kết nối vào .NET User Secrets bên ngoài repository.

```powershell
$th5Password = Read-Host 'Database password của Supabase' -AsSecureString
$th5Connection = [System.Data.Common.DbConnectionStringBuilder]::new()
$th5Connection['Host'] = 'POOLER_HOST'
$th5Connection['Port'] = 5432
$th5Connection['Database'] = 'postgres'
$th5Connection['Username'] = 'postgres.PROJECT_REF'
$th5Connection['Password'] = [System.Net.NetworkCredential]::new('', $th5Password).Password
$th5Connection['SSL Mode'] = 'Require'
$th5Json = @{'ConnectionStrings:QtkdDatabase' = $th5Connection.ConnectionString} | ConvertTo-Json -Compress
# Escape ký tự Unicode để giữ nguyên mật khẩu khi chuyển JSON qua PowerShell.
[regex]::Replace($th5Json, '[^\u0000-\u007f]', { param($match) '\u{0:x4}' -f [int][char]$match.Value[0] }) |
    dotnet user-secrets set --project 'src/QTKD.Api/QTKD.Api.csproj'
Remove-Variable th5Password, th5Connection, th5Json
```

Nếu dùng PostgreSQL cục bộ, đặt biến môi trường `ConnectionStrings__QtkdDatabase` bằng chuỗi kết nối Npgsql của database local trong cùng phiên PowerShell chạy các lệnh bên dưới.

## Chạy migration và API

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet build QTKD.slnx
dotnet ef database update --project src/QTKD.Api/QTKD.Api.csproj
dotnet run --project src/QTKD.Api/QTKD.Api.csproj --launch-profile http
```

Mở Swagger tại `http://localhost:5185/swagger`. Các kết quả dưới đây áp dụng cho database mới vừa chạy migration.

| Request | Kết quả mong đợi |
| --- | --- |
| `GET /api/customers` | `200` và hai khách hàng `KH001`, `KH002` |
| `GET /api/contracts/20000000-0000-0000-0000-000000000001` | `200` và hợp đồng `HD-2026-018` ở trạng thái `Draft` |
| `GET /api/contracts/00000000-0000-0000-0000-000000000000` | `404` vì không có hợp đồng tương ứng |

## Đối chiếu dữ liệu khi demo

Mở SQL Editor trong Supabase, chạy các truy vấn sau rồi so mã khách hàng, ID khách hàng, mã hợp đồng và trạng thái với JSON của hai API. Truy vấn cuối cho thấy hai dòng giá thuộc cùng một bảng giá của hợp đồng.

```sql
select "Id", "CustomerCode", "Name", "Status"
from qtkd.customers
order by "CustomerCode";

select "Id", "ContractNo", "CustomerId", "StartDate", "EndDate", "Status"
from qtkd.contracts
where "ContractNo" = 'HD-2026-018';

select p."PriceListCode", p."ContractId", i."ServiceCode", i."UnitPrice"
from qtkd.price_lists p
join qtkd.price_items i on i."PriceListId" = p."Id"
order by i."ServiceCode";
```

## Minh chứng tuần 05 trên Supabase

- Khách hàng `KH001` và `KH002`. [Swagger](docs/minh-chung/01-swagger-customers.png) · [Bảng customers trong Supabase](docs/minh-chung/04-supabase-customers.png)
- Hợp đồng `HD-2026-018` ở trạng thái `Draft`. [Swagger](docs/minh-chung/02-swagger-contract.png) · [Bảng contracts trong Supabase](docs/minh-chung/05-supabase-contracts.png)
- [Kết quả truy vấn PostgreSQL có đầy đủ ID và các dòng giá](docs/minh-chung/03-postgresql.png)
