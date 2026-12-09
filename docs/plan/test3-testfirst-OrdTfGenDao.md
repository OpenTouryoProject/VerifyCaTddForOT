# 計画：受注管理の D 層のテーブル単位の CRUD を自動生成の Dao に置き換える（OrdTfGenDao。3 ケースで 1 つ）

対象の仕様：[docs/spec/test3-testfirst-OrdTfGenDao.md](../spec/test3-testfirst-OrdTfGenDao.md)。テスト仕様：[docs/spec/test3-testfirst-OrdTfGenDao-tests.md](../spec/test3-testfirst-OrdTfGenDao-tests.md)（0 章：生成の引数とテンプレートの写し。8 章：置き換えの後で最初に流す前の確かめ）。
振る舞いは変えない回。仕様（本文・決定記録）・画面（P 層）・E2E・DB の定義は変えない。足したテスト 6 件（段 2）と既存のテストは変えない。

## 使うスキル
- `opentouryo-daogen-cli`（墨壺の CLI。罠：パス区切りは `/`・標準出力は `*>&1`・`/CUI` を必ず付ける・`DAOSQLGEN` の出力先を先に作る・終了コードと生成物の実在の両方で判定）
- `opentouryo-dao-generated`（`S2_Select`・`S3_Update`・`S4_Delete`・`D2_Select`・`D4_Delete`・`D5_SelCnt`、`PK_` 列・`Set_列_forUPD` の命名、`<IF>` の挙動）
- `opentouryo-dao-common`・`opentouryo-layer-d`（共通 Dao のまま残す所との分け方。B 層が `this.GetDam()` を渡して Dao を生成する）

## 対象ファイル
- 新規（生成。手で直さない）：`Shared/Dao/DaoOrders.cs`・`DaoOrder_Details.cs`・`DaoCustomers.cs`・`DaoEmployees.cs`・`DaoProducts.cs`（UTF-8 BOM。名前空間 `WSServer_sample.Dao`）、`resource/Sql/Dao<表>_S1_Insert.sql`・`_S2_Select.xml`〜`_S4_Delete.xml`・`_D1_Insert.xml`〜`_D5_SelCnt.xml`（5 表 × 9 = 45）。`Shared/Dao/**` は net48・net10 の両方の `WSServer_sample.csproj` がリンクで取り込む（`Compile Include="..\..\Shared\Dao\**\*.cs"`）ので、csproj は直さない。
- 置き換え（同梱の生成物を生成物で置き換える）：`resource/Sql/DaoProducts_*`（5 個→9 個）。使うコードは無い（`DaoProducts` を参照するのは `resource/Sql/sqlserver/DaoAutoGen/Dao/` の同梱の見本だけで、どのプロジェクトにも入っていない。`grep` で確かめた）。
- 直す：`Shared/Business/OrdTfBusiness.cs`（13 個の呼び方）。
- 消す（置き換えた 14 ファイル）：`resource/Sql/OrdTf` の `UpdateOrder`・`ShipUpdateOrder`・`ShipClearOrder`・`DeleteOrder`・`OrderCount`・`DeleteDetails`・`DeleteDetail`・`UpdateDetail`・`DetailProducts`・`Customer`・`Product`・`ExistsCustomer`・`ExistsEmployee`・`ExistsShipper`（`.sql`）。ほかのコード・csproj から参照されていないことを `grep` で確かめた（docs の過去の文書は変えない）。
- 変えない：`DaoShippers.cs`・`DaoShippers_*`・`DaoCategories_*`・`DaoSuppliers_*`・`LayerB.cs`・`LayerD.cs`。
- 生成のやり直し用の写し：`tools/DaoGen/DGenTemplates/`（`OT_Tools/DGenTemplates/` から `DaoTemplate3.cs` と `d1`〜`d5`・`s1`〜`s4` のテンプレートだけを写した。**直したのは `DaoTemplate3.cs` だけで、クラス宣言を `namespace WSServer_sample.Dao { ... }` で包んだ 3 行の追加**。CLI が使うテンプレートはツールの設定の `DaoTemplateFileName`＝`DaoTemplate3`）。

## 生成（テスト仕様 0 章。やり直せる形）
1. `OpenTouryo.DaoGen_Tool.exe /HELP` で引数を照らす（`/MODE`・`/DAP`・`/CONNSTR`・`/TABLES`・`/OUTPUT`、`/DAODEF`・`/TEMPLATE`・`/LANG`・`/TSCOLNAME`・`/TSUPDMETHOD` が 0 章の引数と一致した）。
2. `DAODEFGEN`（DB を読むだけ）：`/CUI /MODE DAODEFGEN /DAP SQL /CONNSTR <アプリの appsettings.json の ConnectionString_SQL。Northwind2。表示しない> /TABLES "Orders,Order Details,Customers,Employees,Products" /OUTPUT <作業フォルダ>/DaoDef.csv`
3. `DAOSQLGEN`（DB 非接続。出力先は先に作る）：`/CUI /MODE DAOSQLGEN /DAP SQL /LANG CS /TSCOLNAME RowVersion /TSUPDMETHOD "RowVersion + 1" /DAODEF <作業フォルダ>/DaoDef.csv /TEMPLATE tools/DaoGen/DGenTemplates /OUTPUT <作業フォルダ>/gen`
4. 判定：終了コード 0 と、生成物 50 個（表ごとに `.cs` 1 つ＋SQL 9 つ）の実在の両方。生成物の `.cs` を `Shared/Dao/` へ、SQL を `resource/Sql/` へ入れる。手で直さない。

## 置き換え（`OrdTfBusiness.cs`。トランザクションの範囲・SQL を出す順番・0 件の扱い・例外とメッセージは変えない）
| 今の SQL | 置き換え先 |
| --- | --- |
| `OrdTfUpdateOrder` | `DaoOrders.S3_Update`。`Set_*_forUPD` に 12 列（NULL は `DBNull.Value`。`ShippedDate` は設定しない）、`PK_OrderID`・`RowVersion` |
| `OrdTfShipUpdateOrder` | `DaoOrders.S3_Update`。`Set_ShippedDate`・`Set_ShipVia`・`Set_Freight`、`PK_OrderID`・`RowVersion` |
| `OrdTfShipClearOrder` | `DaoOrders.S3_Update`。`Set_ShippedDate_forUPD = DBNull.Value`、`PK_OrderID`・`RowVersion` |
| `OrdTfDeleteOrder` | `DaoOrders.S4_Delete`。`PK_OrderID`・`RowVersion` |
| `OrdTfOrderCount` | `DaoOrders.D5_SelCnt`（`PK_OrderID` だけ）。ヘルパー `OrderExists` |
| `OrdTfDeleteDetails` | `DaoOrder_Details.D4_Delete`（`PK_OrderID` だけ） |
| `OrdTfDeleteDetail` | `DaoOrder_Details.S4_Delete`（`PK_OrderID`・`PK_ProductID`。`RowVersion` は渡さない） |
| `OrdTfUpdateDetail` | `DaoOrder_Details.S3_Update`（`PK_OrderID`・`PK_ProductID`・`Set_UnitPrice`・`Set_Quantity`・`Set_Discount`。**`RowVersion` は渡さない**＝今と同じく条件にしない） |
| `OrdTfDetailProducts` | `DaoOrder_Details.D2_Select`（`PK_OrderID` だけ） |
| `OrdTfCustomer` | `DaoCustomers.S2_Select`（`PK_CustomerID`） |
| `OrdTfProduct`（2 か所） | `DaoProducts.S2_Select`（`PK_ProductID`） |
| `OrdTfExistsCustomer`・`OrdTfExistsEmployee` | `DaoCustomers`・`DaoEmployees` の `D5_SelCnt`（主キーだけ）。ヘルパー `CustomerExists`・`EmployeeExists` |
| `OrdTfExistsShipper` | 既存の `DaoShippers.D5_SelCnt`（`PK_ShipperID`）。ヘルパー `ShipperExists` |

`using WSServer_sample.Dao;` を足す。今の汎用の `Exists(sqlFile, ...)` は使う所が無くなるので消し、型付きのヘルパー 4 つに替える。

## 実装の決定（人に上げない。作り方だけが変わる）
1. **更新・削除で `RowVersion` を渡す**（受注の `S3_Update`・`S4_Delete`、出荷の確定・取消の `S3_Update`）。生成物の WHERE の `RowVersion` は `<IF>` で、渡し忘れても SQL は通るので、**必ず渡す**。出荷の確定・取消は直前の `LockShipOrder`（`UPDLOCK`）が競合を止めるので、条件は結果を変えない冗長な守り（テスト仕様 4 章。境界から観測できない）。受注の保存と削除の条件は、テストが守る。
2. **明細の更新・削除では `RowVersion` を渡さない**（EV-ORD-308 手順 4-3。今の SQL も条件にしていない）。
3. **NULL は `DBNull.Value` で渡す**（C# の `null` は `ProcessIFTag` が `<ELSE>` を探して例外になる。`<IF>` に `<ELSE>` が無い SET 列）。出荷の取消の `ShippedDate` も `DBNull.Value`。
4. **`D4_Delete`・`D2_Select`・`D5_SelCnt` は、条件にする列だけを設定する**（設定しない列は条件から消える）。主キーを設定し忘れると全件が対象になる（テスト仕様 8 章）。
5. **登録・選択肢・結ぶ読み取り・ロック付きの読み取り・在庫の増減・一覧の検索は `CmnDao` のまま**（仕様の「共通 Dao のまま残すもの」）。

## 手順
1. 生成して、`Shared/Dao/`・`resource/Sql/` へ入れる。`OrdTfBusiness.cs` を置き換え、置き換えた SQL を消す。
2. テスト仕様 8 章：呼ぶ所ごとに主キーのプロパティの設定をコードで読む（`S3_Update`・`S4_Delete`・`D4_Delete`・`D5_SelCnt`・`D2_Select`・`S2_Select`）。
3. net10（`WSServer_sample_Core`）・net48（`WSServer_sample`）が組めることを確かめ、B 層のテストを 1 回流して直後に `scripts/db-counts.ps1`。
4. 壊す確かめ：受注の保存の `S3_Update` で一時的に `RowVersion` を渡さず、競合のテストが落ちることを確かめ、一時の変更を戻して `diff` で確かめる。後片付けの後に件数を確かめる。
5. 全件：B 層のテストを net48・net10 で。E2E をケース 1→3→2 の順に、テストのクラスごとに（Web は組み直してから。Web Forms は `aspnet_compiler` も）。流しごとに件数と、外のテストとの重なりを記録する。
6. `docs/spec/test3-testfirst-OrdTf.md` の「D層は CmnDao」を、この回の分け方（テーブル単位の CRUD は自動生成の Dao、ほかは CmnDao）に直す。

## 仮
なし。（出荷済の受注の編集の保存〔DEC-ORD-100〕は、作りもテストも後の回で合わせる。この回は変えない。）
