# 營隊報名系統｜第一次進度回報版本

ASP.NET Core MVC / .NET 8 / Entity Framework Core 8。這是可操作的第一階段成果，尚非完整期末系統。

## 最快開始

已安裝 .NET 8 SDK：解壓縮原始碼後，雙擊 `start-demo.cmd`，看到啟動完成後開啟 http://localhost:5188 。第一次會還原套件，需要網路。

也可以使用 Visual Studio 開啟 `CampRegistration.sln`，或在專案資料夾執行：

```powershell
dotnet restore
dotnet run --no-launch-profile --urls http://localhost:5188
```

不用編輯程式的展示版本在另一個 `CampRegistration-Demo` 資料夾，需安裝 .NET 8 ASP.NET Core Runtime，雙擊其中的 `start-demo.cmd` 即可。若 5188 埠被占用，先關閉先前啟動的本專案視窗。

## 示範帳號

| 身分 | 帳號 | 密碼 |
| --- | --- | --- |
| 管理員 | admin@example.test | Admin123! |
| 一般會員 | member@example.test | Member123! |

這些帳號僅用於本機課程展示，密碼以雜湊存放。首次執行自動建立 2 個使用者、3 個營隊（2 個上架）、3 個場次、1 筆報名示範資料；未提供自行註冊功能。

交付壓縮檔內的「展示版」另附實際測試後資料庫，因此有 4 個營隊，其中新增測試的「資料科學入門營」已下架；原始碼首次啟動時則由上述種子資料開始。

## 已完成

- 公開營隊列表與詳細頁、場次資訊及剩餘名額關聯查詢。
- Cookie 登入／登出；會員、管理員權限限制；未登入進後台導向登入，會員進後台回傳 403。
- 管理員營隊新增、列表／詳細、修改、下架；下架是軟刪除，歷史場次與報名保留。
- 必填與長度驗證、防偽權杖、版本衝突檢查、手機版排版。
- Users、Camps、CampSessions、Registrations 四張關聯資料表，外鍵及有效報名唯一索引。

## 尚未完成

會員註冊／資料編輯、線上報名／修改／取消、場次 CRUD、後台報名查詢與審核、名額與報名同時送出的交易控制、SQL Server 實機連線及部署。現有報名紀錄是示範種子資料，不能當成已完成報名流程。

## 建議展示順序（約 3 分鐘）

1. 營隊首頁 → 查看營隊，說明資料從資料庫讀取及剩餘名額。
2. 使用管理員登入 → 營隊後台 → 新增一個營隊。
3. 修改該營隊地點 → 儲存 → 返回公開首頁確認內容。
4. 後台下架該營隊 → 確認公開頁不再顯示，後台「已下架」仍有資料。
5. 登出，使用會員登入，直接輸入 `/AdminCamps`，展示權限限制。

## 資料庫與後續開發

預設 SQLite：資料庫為啟動資料夾的 `App_Data/camp.db`，重新執行會保留資料，不會每次重建。請勿在程式執行中刪除資料庫。

本機測試以 SQLite 完成。`Database/schema-sqlserver.sql` 是由相同 EF 模型產生的 SQL Server 建表檔；SQL Server 連線尚未驗證。若後續使用 SQL Server，先準備新資料庫及正確連線字串，再將 `appsettings.json` 的 `Database:Provider` 改成 `SqlServer`。目前用 EnsureCreated 建立空資料庫，尚未建立 EF migrations；模型結構調整後，應先規劃 migration 與資料保留方式，不能假設會自動更新舊資料表。

`IsPublished` 控制公開上架，`Version` 用於避免舊表單覆蓋新修改。尚未實作報名交易，唯一索引只是後續流程的資料庫基礎。

## 專案導覽

- `Controllers`：公開營隊、登入及後台管理。
- `Models`、`Data`：四張資料表、關聯、限制與示範資料。
- `ViewModels`：表單輸入與驗證。
- `Views`、`wwwroot/css`：Razor 畫面與排版。
- `Database`：SQL Server 建表檔與 Mermaid ERD。

此版本已完成建置及 17 項瀏覽器情境檢查；紀錄與截圖放在交付包的 `Week09-10-Evidence`。開發與文件使用 AI 輔助，組員仍應實際執行、確認內容並理解程式後再報告。
