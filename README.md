# QTKD · Thực hành Phase 2

## Tuần 05 · PostgreSQL và API đọc

Tuần 05 tạo solution `QTKD.slnx` và dự án ASP.NET Core Web API. `QtkdDbContext` ánh xạ các quan hệ `Contract`–`Customer` và `PriceList`–`PriceItem` sang PostgreSQL. Migration `InitialCreate` tạo schema `qtkd` và thêm hai khách hàng, một hợp đồng `Draft`, một bảng giá và hai dòng giá. [Nhánh TH5](https://github.com/fatloc/qtkd-phase2/tree/feat/23127085_th5) · [Migration InitialCreate](src/QTKD.Api/Data/Migrations/20261128053644_InitialCreate.cs)

### API đọc và minh chứng TH5

- `GET /api/customers` trả hai khách hàng mẫu `KH001` và `KH002` khi vừa chạy migration. [Swagger](docs/minh-chung/01-swagger-customers.png) · [Bảng customers trong Supabase](docs/minh-chung/04-supabase-customers.png)
- `GET /api/contracts/{id}` đọc hợp đồng `HD-2026-018` ở trạng thái `Draft` với ID mẫu `20000000-0000-0000-0000-000000000001`. [Swagger](docs/minh-chung/02-swagger-contract.png) · [Bảng contracts trong Supabase](docs/minh-chung/05-supabase-contracts.png)
- [Truy vấn PostgreSQL đối chiếu khách hàng, hợp đồng và hai dòng giá](docs/minh-chung/03-postgresql.png)

### Kiến trúc mốc tuần 05

![Sơ đồ thành phần QTKD](docs/kien-truc.svg)

[Mã nguồn PlantUML](docs/kien-truc.puml)

Controller nhận HTTP request và trả status code. Service chuyển entity thành DTO. Repository dùng EF Core để truy vấn PostgreSQL. DemoData khai báo dữ liệu mẫu để migration chèn vào database cùng lúc với việc tạo bảng.

Mô hình rút gọn từ repo đồ án nhóm. Khóa ngoại nối khách hàng với hợp đồng, hợp đồng với bảng giá và bảng giá với dòng giá. `ContractNo` tương ứng với `ContractCode` của đồ án. `PriceItem` tương ứng với `PriceListLine`, lưu trực tiếp `ServiceCode` trong phạm vi tuần 5. Bảng giá dùng `EffectiveFrom` và `EffectiveTo` để mô tả khoảng thời gian hiệu lực.

## Tuần 06 · Trình duyệt hợp đồng và bảng giá

Tuần 06 bổ sung tạo và cập nhật khách hàng, lập và cập nhật hợp đồng, gửi trình duyệt theo US03, cùng các API tạo và tra cứu bảng giá, dòng giá. Migration `AddContractSubmission` thêm `SubmissionContent` và `SubmittedAt` vào bảng hợp đồng của TH5. [Nhánh TH6](https://github.com/fatloc/qtkd-phase2/tree/feat/23127085_th6) · [Migration AddContractSubmission](src/QTKD.Api/Data/Migrations/20261205080410_AddContractSubmission.cs)

`POST /api/contracts/{id}/submit` yêu cầu token của vai trò Kinh doanh. Khi hợp đồng `Draft` đủ điều kiện, API trả `200` và lưu trạng thái `PendingApproval` cùng thời điểm gửi. Thiếu phạm vi dịch vụ trả `422`. Gửi lại hợp đồng đã trình trả `409`. [14 endpoint, cấu hình token, mẫu request/response và đối chiếu US03, CTR-01–03 với mã xử lý](docs/tuan-06/API.md)

### 24 ảnh minh chứng TH6

- [Khách hàng → Hợp đồng → Trình duyệt](docs/tuan-06/minh-chung/01-customer-contract-submit) · [Trình duyệt thất bại vì thiếu phạm vi dịch vụ](docs/tuan-06/minh-chung/01-customer-contract-submit/07-submit-thieu-noi-dung.png) · [Trình duyệt thành công](docs/tuan-06/minh-chung/01-customer-contract-submit/11-submit-thanh-cong.png)
- [Bảng giá và dòng giá](docs/tuan-06/minh-chung/02-bang-gia)
- [Đối chiếu PostgreSQL và xử lý gửi đồng thời](docs/tuan-06/minh-chung/03-doi-chieu-va-dong-thoi) · [Ảnh truy vấn trực tiếp trong Supabase SQL Editor](docs/tuan-06/minh-chung/03-doi-chieu-va-dong-thoi/24-supabase-sql-editor.png)

## Tuần 07 · Kiểm thử tự động

Project xUnit [QTKD.Tests](tests/QTKD.Tests/QTKD.Tests.csproj) nằm trong cùng solution. [Unit test](tests/QTKD.Tests/Unit/ContractRulesTests.cs) kiểm tra CTR-01–03. [Integration test](tests/QTKD.Tests/Integration/Week07ApiTests.cs) chạy TC01–TC08 qua HTTP và đối chiếu dữ liệu đã lưu trong PostgreSQL.

Kết quả lần chạy kiểm chứng và lỗi đã sửa được ghi trong [bảng kiểm thử TH7](docs/tuan-07/KIEM-THU.md).

Để chạy toàn bộ, dùng PostgreSQL dành cho kiểm thử và chuỗi kết nối đến database quản trị, ví dụ `postgres`, với tài khoản có quyền `CREATEDB`. Test tự tạo database `qtkd_test_*`, áp cả hai migration và xóa database đó khi chạy xong.

```powershell
$env:QTKD_TEST_POSTGRES = Read-Host 'Chuỗi kết nối Npgsql của PostgreSQL kiểm thử' -MaskInput
dotnet test QTKD.slnx --results-directory TestResults --logger "trx;LogFileName=TH7.trx"
Remove-Item Env:QTKD_TEST_POSTGRES
```

Khi chưa đặt `QTKD_TEST_POSTGRES`, xUnit báo các integration test là `Skipped`. Có thể chạy riêng unit test với `dotnet test QTKD.slnx --filter "Category=Unit"`.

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

Mở Swagger tại `http://localhost:5185/swagger`. Lệnh `database update` áp các migration còn thiếu. Để thử thao tác trình duyệt của TH6, [cấu hình token theo hướng dẫn API](docs/tuan-06/API.md#cấu-hình-quyền-trình-duyệt).

### Kiểm tra API đọc của TH5

Các kết quả dưới đây áp dụng cho database mới vừa chạy migration.

| Request | Kết quả mong đợi |
| --- | --- |
| `GET /api/customers` | `200` và hai khách hàng `KH001`, `KH002` |
| `GET /api/contracts/20000000-0000-0000-0000-000000000001` | `200` và hợp đồng `HD-2026-018` ở trạng thái `Draft` |
| `GET /api/contracts/00000000-0000-0000-0000-000000000000` | `404` vì không có hợp đồng tương ứng |

### Truy vấn đối chiếu dữ liệu TH5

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
