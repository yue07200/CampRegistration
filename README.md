# 營隊報名系統 1.2 修正版

ASP.NET Core MVC / .NET 8 / EF Core 8.0.32。本版以 CampRegistration-1.1 為基礎修正報名並行、錯誤處理與登入狀態，原本 1.1 資料夾保留不動。

## 開啟網站

1. 雙擊根目錄的 start-demo.cmd。
2. 等待出現 Now listening on，開啟 http://localhost:5188 。
3. 使用期間保留命令視窗；結束時按 Ctrl+C。

已附 runtime 編譯版本：只需 .NET 8 ASP.NET Core Runtime，不必重新編譯或還原套件。若未附編譯版本，啟動檔會改用 .NET SDK 執行原始碼。

修改程式請用 Visual Studio 開啟 CampRegistration.sln（需支援 .NET 8 的版本及 ASP.NET 網頁開發工作負載），或執行 dotnet run --no-launch-profile --urls http://localhost:5188。修改原始碼後請以 Visual Studio 或 dotnet run 啟動；runtime 是交付時的編譯版本，需重新 publish 才包含後續修改。

## 示範帳號

| 身分 | 帳號 | 密碼 |
| --- | --- | --- |
| 管理員 | admin@example.test | Admin123! |
| 一般會員 | member@example.test | Member123! |

新增場次：管理員登入 → 管理後台 → 選擇營隊的詳細資料 → 新增場次。上方「報名管理」可查詢名單及審核。

## 已實作功能

- 訪客瀏覽已上架營隊、詳細介紹、場次及剩餘名額。
- 會員註冊、登入／登出、個人資料及密碼維護。
- 線上報名、個人報名紀錄、修改聯絡資料與取消報名。
- 管理員營隊新增、查詢、修改、下架（軟刪除）。
- 場次新增、查詢、日期／名額修改與取消。
- 後台依營隊、場次及狀態篩選名單，核准或駁回報名。
- 會員與管理員權限、防偽權杖、欄位驗證與四張關聯資料表。

## 1.2 修正內容

1. 多人報名不再超額：在同一資料庫交易內鎖定場次，再檢查期間、重複紀錄與名額，最後儲存。容量調整、取消報名、取消場次及審核使用相同鎖定。
2. 重複報名不再回傳 500：並行請求重新讀取狀態，回傳已報名提示；亦處理唯一索引衝突。
3. 相同 Email 並行註冊：保留資料庫唯一限制，捕捉衝突並提示此帳號已註冊。
4. 取消場次前後台一致：顯示「場次已取消」、隱藏審核按鈕，新增取消場次篩選；直接送出審核也會被阻擋。歷史報名狀態保留，以場次取消旗標決定顯示，不須變更舊資料庫欄位。
5. 改密碼使舊登入失效：每次請求核對密碼版本，舊瀏覽器需重新登入；修改密碼的目前瀏覽器維持登入。停用帳號及角色異動也會重新確認。

實作位置：Data/SessionWriteLock.cs、Data/DatabaseErrors.cs、Data/AccountSession.cs、相關 Controllers 及後台報名頁。沒有新增 NuGet 套件或資料表欄位。

## 資料庫

2026/12/14 起，本機預設使用 Microsoft SQL Server Express（EF Core SqlServer Provider）。

- 伺服器：localhost\SQLEXPRESS（Windows 驗證）
- 資料庫：CampRegistration_ERD
- 核心資料表：Users、Camps、CampSessions、Registrations
- SQL Server Management Studio 的資料庫圖表：dbo.ERD

原有 SQLite 資料庫已完整移轉，會員、營隊、場次、報名資料及關聯保留。驗證資料及回報均已於獨立 SQL Server 測試資料庫完成，不含在正式資料庫。
App_Data/camp.db 保留作移轉前備份，不會再由預設 SQL Server 模式寫入；切換後新增的資料應以 SQL Server 為準。
若移至另一部電腦，請在 appsettings.json 設定該電腦 SQL Server 執行個體及資料庫名稱；SQL Server 必須可透過 Windows 驗證存取。空的 SQL Server 資料庫由 EF Core EnsureCreated 建立及填入示範資料。若確實需要回復至原 SQLite 備份，可在停用網站後將 Database.Provider 改回 Sqlite（注意：不含切換後的 SQL Server 新增資料）。
不需要 SQL Server 帳號密碼寫入專案。

## 驗證紀錄

Verification 資料夾附本次實際檢查結果：權限、註冊衝突、8 人搶 1 席、同會員重複送出、報名修改／取消／審核、取消場次狀態、舊登入失效、同時取消／核准、縮減容量與報名競爭，以及兩個伺服器程序共用資料庫搶同一席。

此版本為課程本機專案，尚未部署公開網站，不含付款、郵件通知或即時通訊。

## 技術參考

- [Microsoft.Data.Sqlite 交易](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions)
- [ASP.NET Core Cookie 驗證](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-8.0)

## 2026/12/14 第二次修正

- 新增與修改場次必須實際提交日期、報名期間及名額，避免缺少欄位時自動建立預設場次。
- 已取消場次禁止透過網址或先前開啟的表單修改。
- 線上報名限一般會員，管理員只能執行其管理角色的報名相關工作。
- 已下架營隊在個人報名紀錄保留名稱及下架標示，不再提供失效連結。
- 變更密碼需先驗證目前密碼，並拒絕已失效的舊登入工作階段送出資料；一般個人資料修改不用輸入密碼。
- 報名期間顯示完整年月日與時間。

本次實際重現六項異常，修正後 9 項針對性檢查以及 35 項回歸測試均通過（SQLite）。原有資料庫不需要遷移。詳細紀錄位於 Verification/2026-12-14-*.json。

## 後續穩定性修正

- 場次編輯加入表單版本比對，避免舊表單覆蓋新資料；不需新增資料庫欄位。
- 新場次與修改日期必須在未來，活動開始後禁止編輯、取消與審核；保留查詢歷史名單。
- 報名、會員註冊及個人資料的聯絡電話加入格式驗證；接受 7 至 15 位數字及常見區碼格式。
- 所有場次已取消時顯示正確訊息；活動開始後未完成審核的報名顯示未及審核。
- 本次 17 項邊界情況及 35 項既有功能回歸測試均通過（SQLite）。詳細結果放在 Verification/final-edge-fixed.json 與 final-edge-regression.json。
