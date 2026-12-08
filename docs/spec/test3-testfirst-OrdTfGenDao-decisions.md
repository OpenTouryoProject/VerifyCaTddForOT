# 受注管理の D 層のテーブル単位の CRUD を自動生成の Dao に置き換える（OrdTfGenDao）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfGenDao.md)。B 層と D 層は 3 ケースで 1 つ（`Shared\`）。[テスト仕様](./test3-testfirst-OrdTfGenDao-tests.md)・[計画](../plan/test3-testfirst-OrdTfGenDao.md)。
置き換えは 1 回。B 層のテストを net48・net10 で流した後、E2E をケース 1（MVC_Sample）→ ケース 3（WebForms_Sample）→ ケース 2（MVC_Sample_Core）の順に流す。
仕様：NorthwindDbSampleSpec@7b2e906（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 25 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| B層の業務ロジック（`Shared/Business/OrdTfBusiness.cs` の受注管理の `UOC_*`。D 層の呼び方だけを変える） | **高** | 業務エラーの判定（`ErrorFlag`・メッセージ ID。0 件の競合・無しの見分け）、更新の件数と範囲（明細の削除が受注 1 件に限られること）、トランザクションの範囲と SQL を出す順番 |
| D層（`resource/Sql` の SQL 定義 13 個を消し、墨壺の CLI で生成した Dao〔`Shared/Dao/`〕と SQL を足す。同梱の `DaoProducts_*` を生成物で置き換える） | **中〜高** | 自動生成の Dao を手で直していないか（名前空間はテンプレートの写しで入れる）、`RowVersion` を必ず渡しているか（生成物の WHERE は `<IF>` で、渡し忘れても SQL が通る）、`D4_Delete` の条件が `PK_OrderID` だけか |
| テストの補助（B 層のテストを `Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs` に足す） | 低（ただしテスト。既存の期待を確かめる行・`[Basis]` を変えない） | 既存の期待を確かめる行・`[Basis]`・テストの名前に差分が無いこと |
| P層の画面・すべての画面に効く共通の部分 | 中・中〜高 | 変えない（この回の範囲外） |

期待値の変更：足すだけの見込み（段 1 で、今の振る舞いを守る B 層のテストを足す）。既存の B 層のテスト・E2E の期待に差分があれば差し戻す。

テストのデータ：B 層のテストと E2E は `Orders`・`Order Details`・`Products` などを書き換える。テストは自分で作った行だけを書き換え・消す。Northwind2 の始めの値：受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、在庫の合計 3119、未出荷 21 件、受注 ID の最大 11077（2026-12-08 23:16 に `scripts/db-counts.ps1` で確かめた。SQL Server はコンテナ `localservicesondocker-sqlserver-1`。Up 9 時間・restart=no）。終わりの確かめでは受注 ID の最大は比べない（IDENTITY が進む）。

## 前の回から引き継ぐこと（[OrdTfCleanup の決定のレポート](./test3-testfirst-OrdTfCleanup-decisions.md)）

- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも、テストの前後にこれで確かめるよう渡す）。件数は始めの値。
- 全件の流しを重ねて起動させない（実装役・レビュー役への指示に入れる）。
- E2E の揺れは、20 回目の終わり 5 のとおり（Web Forms の温めの時間切れ〔24 回目に、Web の組み直しの直後に限らず起きた〕・このリポジトリの外の E2E との重なり）、全件の流しごとに重なりとあわせて書く。

## 回し方 0：生成して確かめた結果（司令役。2026-12-08 23:17〜23:20）

リポジトリの外の一時フォルダに生成して読んだ（作業ツリーは変えていない。段 3 で、計画に書いた引数で実装役が生成し直す）。

- ツール：`OT_Tools/DaoGen_Tool/bin/Debug/net10.0-windows7.0/OpenTouryo.DaoGen_Tool.exe`（`/HELP` で引数を確かめた）。
- `DAODEFGEN`：`/DAP SQL /CONNSTR <アプリの appsettings.json の ConnectionString_SQL。Northwind2> /TABLES "Orders,Order Details,Customers,Employees,Products"`。終了コード 0。定義の 5 表すべてに `RowVersion` の列がある（Northwind2 に繋いだ）。主キーは `Orders`=`OrderID`、`Order Details`=`OrderID`・`ProductID`、`Customers`=`CustomerID`、`Employees`=`EmployeeID`、`Products`=`ProductID`。
- `DAOSQLGEN`：`/DAP SQL /LANG CS /TSCOLNAME RowVersion /TSUPDMETHOD "RowVersion + 1"`、`/TEMPLATE` はテンプレートの写し。終了コード 0。表ごとに Dao の `.cs` 1 つと SQL 9 つ（`S1_Insert.sql`・`S2_Select`〜`S4_Delete`・`D1_Insert`〜`D5_SelCnt` の `.xml`）、計 50 ファイル。

範囲の「代行役が確かめた」との突き合わせ：

| # | 範囲の記述 | 生成物 | 置き換えるものの表への影響 |
| --- | --- | --- | --- |
| 1 | テンプレート（`OT_Tools/DGenTemplates/DaoTemplate.cs`）には名前空間が無い | **CLI が使うテンプレートは `DaoTemplate3.cs`**（ツールの設定 `appsettings.json` の `DaoTemplateFileName`）。`DaoTemplate.cs` の写しを直しても生成物に名前空間は入らなかった。`DaoTemplate3.cs` の写しのクラス宣言を `namespace WSServer_sample.Dao { ... }` で包むと、5 つの Dao すべてに入った（差分は 3 行の追加） | 無し（写しを直すファイルが `DaoTemplate3.cs` になる。計画に書く） |
| 2 | 更新の SET に `[RowVersion] = <更新のしかた>` が必ず入る。更新・削除の WHERE の `RowVersion` は `<IF>` | そのとおり。`DaoOrders_S3_Update.xml`・`DaoOrder_Details_S3_Update.xml` の SET に `[RowVersion] = RowVersion + 1,`（`<IF>` の外）、WHERE は主キー＋`<IF>AND [RowVersion] = @RowVersion</IF>`。`S4_Delete`・`S2_Select` も同じ `<IF>`。`D2`〜`D5` は全列が `<IF>…<ELSE>… IS NULL</ELSE></IF>`（設定しない列は条件から消える） | 無し |
| 3 | `Set_ShippedDate_forUPD` に NULL を渡したとき、`ShippedDate = NULL` の SET が入るか | SET は `<IF>[ShippedDate] = @Set_ShippedDate_forUPD,</IF>`（`<ELSE>` 無し）。フレームワークの `BaseDam.ProcessIFTag` は、パラメタが **C# の `null`** なら `<ELSE>` を探し、無ければ `ArgumentException` を投げる。**`DBNull.Value`** は null でないので `<IF>` が有効になり、`[ShippedDate] = @Set_ShippedDate_forUPD`（値は NULL）が SET に入る。今の B 層は NULL の列に `DBNull.Value` を渡している（`OrdTfBusiness.cs` の `SetOrderParameters`） | 無し（`DBNull.Value` を渡せば今と同じ SET になる。出荷の取消は表に残す。段 1 の守りのテスト〔取消で `ShippedDate` が NULL になる〕と段 3 の実装で確かめる） |
| 4 | 登録の VALUES にも `<更新のしかた>` が入る。`S1_Insert` は `OrderID` も列に並べる | そのとおり（`DaoOrders_S1_Insert.sql` の VALUES の末尾が `RowVersion + 1`、列に `[OrderID]`） | 無し（登録は範囲どおり共通 Dao のまま） |
| 5 | 出荷者の有無は既存の `DaoShippers` の `D5_SelCnt` | `Shared/Dao/DaoShippers.cs` に `public object D5_SelCnt()`・`PK_ShipperID` があり、`resource/Sql/DaoShippers_D5_SelCnt.xml` も全列が `<IF>` | 無し |
| 6 | 同梱の `DaoProducts_*` を使うコードは無い | `resource/Sql/DaoProducts_*` は 5 個。`DaoProducts` を参照するのは `resource/Sql/sqlserver/DaoAutoGen/Dao/DaoProducts.cs`・`.vb`（同梱の見本で、どのプロジェクトにも入っていない。段 3 で実装役が確かめる） | 無し |

ほか：生成物のヘッダの作成者はツールの設定の `FamilyName`・`PersonalName`（日立 太郎）、作成日は生成した日になる。明細の更新は今の SQL（`OrdTfUpdateDetail.sql`）も `RowVersion = RowVersion + 1` で、生成物と同じ。

**判断：置き換えるものの表から外すものは無し**（食い違いは 1 のテンプレートのファイル名だけで、表に効かない）。代行に上げる決定は無い。

## 仕様の決定

（段 1 の後に書く）

## E2E の揺れ

（段 4 の後に書く）

## 段ごとの指摘（レビュー役）

（各段の承認の後に書く）

## 終わりの判断

（段 4 の後に書く）

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-08 23:15:41 → 23:17 | 手順・取り決め・対象の仕様・観点・前の回の決定のレポートを読む → コンテナ（Up 9 時間・restart=no）・件数（始めの値どおり）→ テストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet test`）は無し。ほかのリポジトリの E2E のコンテナ（`mpas-e2e-*` 5 つ）が Up 9 時間（そのテストのプロセスは無し）。仕様のクローンは proxy/ord-management の 7b2e906・作業ツリーに変更無し |
| 回し方 0（生成して確かめる） | 12-08 23:17 → 23:21 | `/HELP` → `DAODEFGEN`（Northwind2）→ `DAOSQLGEN`（1 回目は `DaoTemplate.cs` の写しを直して名前空間が入らず、`DaoTemplate3.cs` の写しで生成し直した）→ 生成物と今の SQL 14 個・`BaseDam.ProcessIFTag` を読んで突き合わせ（表から外すもの無し） |
