# API tuần 06

API mở tại `http://localhost:5185/swagger` khi chạy profile `http`. Dùng ID do lần tạo trả về cho các request tiếp theo. Các ID và mã trong ví dụ là dữ liệu minh họa. Đổi mã khách hàng, hợp đồng và bảng giá khi chạy lại trên cùng database.

## Cấu hình quyền trình duyệt

Đặt token demo cho phiên PowerShell chạy API. Dán đúng token vào nút **Authorize** của Swagger. Nếu gọi qua HTTP, truyền `Authorization: Bearer <token>` trên request submit.

```powershell
$env:Qtkd__SalesToken = [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:Qtkd__SalesToken
dotnet run --project src/QTKD.Api/QTKD.Api.csproj --launch-profile http
```

Dùng token trong phiên demo cục bộ và giữ ngoài Git. Hai người có cùng token được giả lập là cùng một vai trò Kinh doanh. Các API Customer, Contract và Pricing ngoài submit dùng cho bài chạy cục bộ. Phiên bản này chưa gắn người dùng cụ thể với từng hợp đồng.

## Danh sách endpoint

| Phương thức và đường dẫn | Request | Thành công | Lỗi thường gặp |
| --- | --- | --- | --- |
| `POST /api/customers` | Mẫu C1 | `201` · một Customer và `Location` | `400` thiếu trường, `409` trùng mã |
| `GET /api/customers` | Không body | `200` · mảng Customer | |
| `GET /api/customers/{id}` | UUID trong URL | `200` · một Customer | `404` không tìm thấy |
| `PUT /api/customers/{id}` | Mẫu C2 | `200` · Customer đã sửa | `400` trạng thái sai, `404` không tìm thấy, `409` trùng mã |
| `POST /api/contracts` | Mẫu H1 | `201` · hợp đồng Draft và `Location` | `400` khách hàng/ngày không hợp lệ, `409` trùng mã |
| `GET /api/contracts/{id}` | UUID trong URL | `200` · hợp đồng và trạng thái | `404` không tìm thấy |
| `PUT /api/contracts/{id}` | Mẫu H2 | `200` · hợp đồng đã sửa | `400` body hoặc dữ liệu sai, `404` không tìm thấy, `409` CTR-01/trùng mã |
| `POST /api/contracts/{id}/submit` | Token Bearer, không body | `200` · PendingApproval có `submittedAt` | `401` thiếu quyền demo, `404` không tìm thấy, `409` sai trạng thái/gửi lặp, `422` CTR-02 |
| `POST /api/price-lists` | Mẫu G1 | `201` · bảng giá và `Location` | `400` ngày/phạm vi không hợp lệ, `409` trùng mã |
| `GET /api/price-lists` | Không body | `200` · mảng PriceList | |
| `GET /api/price-lists/{id}` | UUID bảng giá | `200` · một PriceList | `404` không tìm thấy |
| `POST /api/price-lists/{id}/items` | Mẫu G2 | `201` · dòng giá và `Location` | `400` giá không hợp lệ, `404` thiếu bảng giá |
| `GET /api/price-lists/{id}/items` | UUID bảng giá | `200` · mảng PriceItem | `404` thiếu bảng giá |
| `GET /api/price-lists/{id}/items/{itemId}` | UUID bảng giá và dòng giá | `200` · một PriceItem | `404` dòng giá không thuộc bảng |

GUID sai kiểu trả `400`. Các lỗi quy tắc trả Problem Details có trường `code`. Kiểm tra trường nhập có thể trả thêm `errors` theo trường. Giá phải dương, có tối đa hai chữ số thập phân và vừa kiểu `numeric(18,2)`.

## Customer

**C1 · POST /api/customers**

```json
{
  "customerCode": "KH06-001",
  "name": "Công ty Minh Phát (TH06)",
  "taxCode": "0000000006"
}
```

Mẫu response `201`. `GET /api/customers/{id}` trả cùng dạng đối tượng với `200`. `GET /api/customers` trả mảng các đối tượng này.

```json
{
  "id": "a0000000-0000-4000-8000-000000000006",
  "customerCode": "KH06-001",
  "name": "Công ty Minh Phát (TH06)",
  "status": "Active"
}
```

**C2 · PUT /api/customers/{id}**

```json
{
  "customerCode": "KH06-001",
  "name": "Công ty Minh Phát Logistics (TH06)",
  "taxCode": "0000000006",
  "status": "Active"
}
```

Response `200` có cùng `id` và `customerCode` như C1, với `name` mới. Trạng thái được phép là `Active` hoặc `Suspended`.

## Contract

**H1 · POST /api/contracts**

```json
{
  "contractNo": "HD-2026-018-TH06-001",
  "customerId": "a0000000-0000-4000-8000-000000000006",
  "startDate": "2026-12-01",
  "endDate": "2027-12-01"
}
```

Mẫu response `201`. `GET /api/contracts/{id}` trả cùng dạng với `200`.

```json
{
  "id": "b0000000-0000-4000-8000-000000000006",
  "contractNo": "HD-2026-018-TH06-001",
  "customerId": "a0000000-0000-4000-8000-000000000006",
  "startDate": "2026-12-01",
  "endDate": "2027-12-01",
  "status": "Draft",
  "submissionContent": null,
  "submittedAt": null
}
```

**H2 · PUT /api/contracts/{id}**

```json
{
  "contractNo": "HD-2026-018-TH06-001",
  "customerId": "a0000000-0000-4000-8000-000000000006",
  "startDate": "2026-12-01",
  "endDate": "2027-12-01",
  "submissionContent": "Dịch vụ bốc xếp hàng tại cảng và lưu kho trong thời hạn hợp đồng."
}
```

Response `200` giữ trạng thái `Draft` và cập nhật `submissionContent`. Các trường ngoài DTO, ví dụ `status` hoặc `submittedAt`, khiến request trả `400`.

**H3 · POST /api/contracts/{id}/submit**

Gửi header Bearer và để trống body. Nếu Draft thiếu nội dung, response `422` có các trường sau.

```json
{
  "title": "CTR-02 submission requirements are not met.",
  "status": 422,
  "code": "ctr_02_not_met",
  "errors": {
    "submissionContent": ["Add the service scope before submitting the contract."]
  }
}
```

Sau H2, request submit trả `200` với cùng ID và nội dung đã bổ sung.

```json
{
  "id": "b0000000-0000-4000-8000-000000000006",
  "contractNo": "HD-2026-018-TH06-001",
  "customerId": "a0000000-0000-4000-8000-000000000006",
  "startDate": "2026-12-01",
  "endDate": "2027-12-01",
  "status": "PendingApproval",
  "submissionContent": "Dịch vụ bốc xếp hàng tại cảng và lưu kho trong thời hạn hợp đồng.",
  "submittedAt": "2026-12-05T08:00:00+00:00"
}
```

Submit lại trả `409` với `code: "contract_already_submitted"`. Sửa hợp đồng đang chờ duyệt trả `409` với `code: "contract_not_editable"`. Gọi submit thiếu token hợp lệ trả `401` với `code: "sales_token_required"`.

## Pricing

**G1 · POST /api/price-lists**

```json
{
  "priceListCode": "BG06-001",
  "name": "Bảng giá Minh Phát (TH06)",
  "contractId": "b0000000-0000-4000-8000-000000000006",
  "effectiveFrom": "2026-12-01",
  "effectiveTo": "2027-12-01"
}
```

Mẫu response `201`. GET theo ID trả cùng dạng với `200`. GET danh sách trả mảng.

```json
{
  "id": "c0000000-0000-4000-8000-000000000006",
  "priceListCode": "BG06-001",
  "name": "Bảng giá Minh Phát (TH06)",
  "contractId": "b0000000-0000-4000-8000-000000000006",
  "effectiveFrom": "2026-12-01",
  "effectiveTo": "2027-12-01"
}
```

**G2 · POST /api/price-lists/{id}/items**

```json
{
  "serviceCode": "BOC-XEP",
  "unitPrice": 650000
}
```

Mẫu response `201`. GET một dòng trả cùng dạng với `200`. GET các dòng của bảng giá trả mảng.

```json
{
  "id": "d0000000-0000-4000-8000-000000000006",
  "priceListId": "c0000000-0000-4000-8000-000000000006",
  "serviceCode": "BOC-XEP",
  "unitPrice": 650000
}
```

## Đối chiếu US03 và quy tắc hợp đồng

| Yêu cầu | Đoạn xử lý | Kết quả kiểm chứng |
| --- | --- | --- |
| US03 · AC01 | [`ContractsController.Submit`](../../src/QTKD.Api/Controllers/ContractsController.cs) và [`SalesTokenHandler`](../../src/QTKD.Api/Auth/SalesTokenHandler.cs) | Token thiếu hoặc sai trả `401`. Trạng thái Draft giữ nguyên. |
| US03 · AC02 | [`ContractService.SubmitAsync`](../../src/QTKD.Api/Services/ContractService.cs) kiểm tra trạng thái trên bản ghi đang được khóa | Chỉ Draft được trình. `RevisionRequested` trả `409`. |
| CTR-01 | [`ContractService.UpdateAsync`](../../src/QTKD.Api/Services/ContractService.cs) kiểm tra `Draft` hoặc `RevisionRequested` trước khi sửa | PUT ở Draft thành công. PUT ở PendingApproval trả `409 contract_not_editable` và nội dung giữ nguyên. |
| CTR-02 · US03 AC03 | [`ContractService.CheckCustomerAndDatesAsync` và `SubmitAsync`](../../src/QTKD.Api/Services/ContractService.cs) | Thiếu nội dung hoặc khách đã tạm ngưng trả `422` kèm lý do. Hợp đồng vẫn Draft và `submittedAt` vẫn rỗng. |
| CTR-03 · US03 AC04 | [`SaveContractRequest`](../../src/QTKD.Api/Contracts/SaveContractRequest.cs) từ chối trường JSON ngoài DTO. [`ContractService.SubmitAsync`](../../src/QTKD.Api/Services/ContractService.cs) ghi PendingApproval và thời điểm nộp trong cùng giao dịch | PUT yêu cầu Approved trả `400`. Submit hợp lệ trả `200 PendingApproval`. |
| US03 · AC05 | [`QtkdRepository.LockContractForUpdateAsync` và `InTransactionAsync`](../../src/QTKD.Api/Repositories/QtkdRepository.cs) khóa hàng cho đến khi commit | Lặp trả `409` và giữ nguyên thời điểm gửi. Hai request đồng thời cho một `200` và một `409`. |

Tuần 06 mô phỏng tiếp nhận duyệt bằng một lần ghi `PendingApproval` và `SubmittedAt` trên chính hợp đồng. `SubmittedAt` làm dấu vết của lần trình trong demo. Phân công người duyệt và xử lý workflow thuộc phần mở rộng.

**Giả định CTR-02 của demo.** Khách hàng hợp lệ là khách tồn tại và đang `Active`. Hai ngày hiệu lực phải có và ngày bắt đầu không sau ngày kết thúc. Trường `submissionContent` chứa mô tả phạm vi dịch vụ có chữ, tối đa 1.000 ký tự. Nhóm cần xác nhận danh mục nội dung và tệp bắt buộc theo từng loại hợp đồng trước khi mở rộng.

[Trình tự demo và ảnh chạy thật](DEMO.md)
