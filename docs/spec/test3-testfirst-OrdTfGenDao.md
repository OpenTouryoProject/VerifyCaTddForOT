# 受注管理の D 層のテーブル単位の CRUD を自動生成の Dao に置き換える（OrdTfGenDao）
[共通の決まり](./cmn-testfirst.md)に従い、受注管理の B 層（`Shared/Business/OrdTfBusiness.cs`）が共通 Dao（`CmnDao`）と SQL ファイルで書いている D 層のうち、**1 つの表への CRUD（一覧の条件検索を除く）を、D 層自動生成ツール（墨壺）で生成した Dao に置き換える**（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 25 回目。作者の指示）。
**振る舞いは変えない。仕様（本文・決定記録）も変えない。**

## 作るケース
B 層と D 層は 3 ケースで 1 つ（`Shared\`。ケース 1・3 は `WS_sample`、ケース 2 は `WS_sample_Core` がリンクで取り込む）。**置き換えは 1 回だけ作り、B 層のテストを net48・net10 の両方で流した後、E2E をケース1（MVC_Sample）→ケース3（WebForms_Sample）→ケース2（MVC_Sample_Core）の順に流す**。

範囲を書く前に、代行役が今の作りと生成ツールを確かめた：
- 今の D 層：`OrdTfBusiness.cs` が `new CmnDao(this.GetDam())` に `SQLFileName` で `resource/Sql/OrdTf*.sql`・`.xml`（33 個）を渡している。自動生成の Dao は使っていない（`Shared/Dao/DaoShippers.cs` は見本の `LayerB.cs` が使うもので、受注管理からは使っていない）。範囲の「D層は CmnDao」（[test3-testfirst-OrdTf.md](./test3-testfirst-OrdTf.md)）は最初のコミットからの記述。
- 楽観排他：Northwind2 の表は `[RowVersion] int`（既定値 1）を持ち、今の SQL は `WHERE ... AND RowVersion = @RowVersion` と `SET RowVersion = RowVersion + 1` で排他している。
- 生成ツール：`OT_Tools/DaoGen_Tool` に CLI（`/CUI`）がある（スキル `opentouryo-daogen-cli`）。`DAOSQLGEN` の `/TSCOLNAME`（タイム スタンプ列名）と `/TSUPDMETHOD`（更新のしかた）を両方指定すると（`Form2.cs` の `TSS.NandM`）：
  - 更新の SET に `[RowVersion] = <更新のしかた>` が必ず入る。
  - 更新・削除・件数の WHERE の `RowVersion` は `<IF>`（値を渡したときだけ効く）になる。必須にする選択（GUI の `cbxTSIndisp`）は CLI に無い。
  - 登録（`S1_Insert`・`D1_Insert`）の VALUES にも `<更新のしかた>` が入る。`RowVersion + 1` は VALUES では SQL Server の誤りになる、と代行役は読んだ。
- 生成物の登録（`S1_Insert`・`D1_Insert`）は件数を返すだけで、IDENTITY の新しい受注 ID を返さない。`S1_Insert` は `OrderID` も列に並べる。
- テンプレート（`OT_Tools/DGenTemplates/DaoTemplate.cs`）には名前空間が無い（生成物はグローバル名前空間に入る）。`Shared/Dao/DaoShippers.cs` は `WSServer_sample.Dao`。
- `resource/Sql` に、元の Northwind 向けの同梱の生成物（`DaoCategories_*`・`DaoProducts_*`（5 個）・`DaoShippers_*`・`DaoSuppliers_*`。`RowVersion` を持たない）がある。`DaoShippers_*` は見本の `LayerB.cs` が使う。`DaoProducts_*` を使うコードは無い。

### 置き換えるもの（13 個）
| 今の SQL | 表 | 置き換え先（例） | 使う所 |
| --- | --- | --- | --- |
| `OrdTfUpdateOrder.sql` | Orders | `S3_Update`（`RowVersion` を渡す） | 登録・編集の保存 |
| `OrdTfShipUpdateOrder.sql` | Orders | `S3_Update`（`RowVersion` を渡す） | 出荷の確定 |
| `OrdTfShipClearOrder.sql` | Orders | `S3_Update`（`ShippedDate` に NULL。`RowVersion` を渡す） | 出荷の取消 |
| `OrdTfDeleteOrder.sql` | Orders | `S4_Delete`（`RowVersion` を渡す） | 受注の削除 |
| `OrdTfOrderCount.sql` | Orders | `D5_SelCnt`（主キーだけ） | 削除・保存の競合と無しの見分け |
| `OrdTfDeleteDetails.sql` | Order Details | `D4_Delete`（`PK_OrderID` だけ） | 受注の削除 |
| `OrdTfDeleteDetail.sql` | Order Details | `S4_Delete` | 編集の保存 |
| `OrdTfUpdateDetail.sql` | Order Details | `S3_Update`（`RowVersion` を渡さない＝今と同じく条件にしない） | 編集の保存 |
| `OrdTfDetailProducts.sql` | Order Details | `D2_Select`（`PK_OrderID` だけ） | 編集の保存 |
| `OrdTfCustomer.sql` | Customers | `S2_Select` | 顧客の選択 |
| `OrdTfProduct.sql` | Products | `S2_Select` | 商品の選択・保存の検証 |
| `OrdTfExistsCustomer.sql`・`OrdTfExistsEmployee.sql` | Customers・Employees | `D5_SelCnt`（主キーだけ） | 保存の検証 |
| `OrdTfExistsShipper.sql` | Shippers | 既存の `DaoShippers`（`WSServer_sample.Dao`）の `D5_SelCnt` | 保存の検証 |

置き換えた SQL ファイルは消す。

### 共通 Dao のまま残すもの（理由）
- 一覧の条件検索（`OrdTfCount.xml`・`OrdTfSearch.xml`）：作者の指示で除く。
- 登録（`OrdTfInsertOrder.sql`・`OrdTfInsertDetail.sql`）：生成物は新しい受注 ID を返さない。`RowVersion` の更新のしかたが VALUES に入る。
- 選択肢（`OrdTfCustomers.sql`・`OrdTfEmployees.sql`・`OrdTfShippers.sql`・`OrdTfProducts.sql`）：仕様の並び（`ORDER BY`）を生成物は持たない。
- 複数の表を結ぶ読み取り（`OrdTfDetailHeader`・`OrdTfDetailLines`・`OrdTfEditHeader`・`OrdTfEditLines`・`OrdTfShipHeader`・`OrdTfShipDisplayLines`・`OrdTfShipStockLines`）。
- ロックを取る読み取り（`OrdTfLockOrderShipped`・`OrdTfShipLockOrder`。`WITH (UPDLOCK, ROWLOCK)`）。
- 在庫の増減（`OrdTfShipDecreaseStock`・`OrdTfShipIncreaseStock`。今の値からの足し引きと、負にしない条件）。

## 回し方
0. **生成して確かめる**（段 1 の前。司令役か実装役）：
   - `DAODEFGEN` を **Northwind2** に繋いで（`/CONNSTR` で、アプリと同じ Northwind2 を指す）`Orders`・`Order Details`・`Customers`・`Employees`・`Products` の定義を出す。
   - `DAOSQLGEN` を `/TSCOLNAME RowVersion /TSUPDMETHOD "RowVersion + 1"` で回す。名前空間は `WSServer_sample.Dao`（`DaoShippers` に合わせる）。テンプレートの写しを直して入れ、生成物を手で直さない。写しの置き場は段 1 で決める。
   - 生成物を読み、上の「代行役が確かめた」と食い違う所が無いかを確かめる。特に次の 2 つ：
     - `RowVersion` の SET が `RowVersion + 1` になり、WHERE の `RowVersion` が `<IF>` になること。
     - `Set_ShippedDate_forUPD` に NULL を渡したとき、`ShippedDate = NULL` の SET が入ること。入らないなら、`OrdTfShipClearOrder.sql` は共通 Dao のまま残す。
   - 食い違いは決定のレポートに書き、置き換えるものの表から外すかを決める（判断は代行の取り決めで受ける）。
1. **段 1（テスト仕様）**：置き換える 13 個の使う所ごとに、今の B 層のテスト（`Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs`）と E2E の、どのテストがその振る舞いを守っているかの表を作る。守られていない振る舞いがあれば、B 層のテストを足す。例：
   - 更新で `RowVersion` が 1 つ進む。
   - 古い `RowVersion` の更新・削除が競合になり、行が変わらない。
   - 明細の更新は明細の `RowVersion` を条件にしない。
   - 出荷の取消で `ShippedDate` が NULL になり、`ShipVia`・`Freight` は変わらない。
   - 受注の削除で明細も消え、ほかの受注の明細は残る。
   - 足すテストは、期待を今の仕様（決定記録）から書く。レビュー役の承認を受ける。
2. **段 2（足したテストが今の作りで通る）**：振る舞いを変えない回なので Red は無い。足したテストが、置き換える前の今の作りで Green になることを確かめる。
3. **段 3（置き換え）**：
   - 生成物（`.cs` は `Shared/Dao/`、SQL は `resource/Sql/`）を入れ、上の表のとおり `OrdTfBusiness.cs` を置き換える。トランザクションの範囲と、SQL を出す順番（明細の削除の後に受注の削除など）は変えない。
   - 更新・削除の件数の 0 件の扱い（競合・無しの見分け）は今のまま。
   - 同名の同梱の生成物 `DaoProducts_*`（`RowVersion` を持たない）は、使うコードが無いことを確かめて、生成物で置き換える。`DaoShippers_*`・`DaoShippers.cs` は変えない（見本が使う）。
   - net48 の csproj に新しいファイルを足す（`Shared/Dao/**` はリンクで入るので、足す要るものが無いかを確かめる）。
4. **壊す確かめ**：置き換えた `S3_Update`（受注の保存）で一時的に `RowVersion` を渡さないようにして、古い `RowVersion` の競合のテストが落ちることを確かめてから、一時の変更を消す。`<IF>` のため、渡し忘れても SQL は通ってしまうことを、テストが捕まえられるかの確かめ。
5. **段 4（全件）**：
   - B 層のテストを net48（`MVC_Sample/MVC_Sample.Tests`）と net10（`MVC_Sample_Core/MVC_Sample.Tests`）で全件流す。
   - その後、ケースごとに E2E の全件を、テストのクラスで分けて流す（ケース 1→3→2）。
   - レビュー役の承認の後、**司令役がコミットする**（`Tested-with: unit, e2e`・`Reviewed-with:`。B 層のテストを足したら `Expectation-Change:` を付ける）。
   - [test3-testfirst-OrdTf.md](./test3-testfirst-OrdTf.md) の「D層は CmnDao」を、この回の分け方（テーブル単位の CRUD は自動生成の Dao、ほかは CmnDao）に直す。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点（`docs/plan/test3-testfirst-OrdTfGenDao-review.md`）。

あわせて読む：
- スキル `opentouryo-dao-generated`・`opentouryo-daogen-cli`・`opentouryo-dao-common`・`opentouryo-layer-d`。
- `OT_Tools/DaoGen_Tool/Program.cs`（`/HELP`）と `Form2.cs`（タイム スタンプの置き換え。4150〜4370 行あたり）。
- 決定記録のうち、排他と削除・出荷に関わるもの（`DEC-ORD-59`・`DEC-ORD-78` など）。

範囲外（作らない）：
- 上の「共通 Dao のまま残すもの」。ビューを作って生成の対象に載せることもしない。
- 画面（P 層）、E2E の期待、仕様（本文・決定記録）、DB の定義。
- 見本の `LayerB.cs`・`DaoShippers.cs` と、`DaoShippers_*`・`DaoCategories_*`・`DaoSuppliers_*`。
- ほかに直したい所を見つけたら、直さずに決定のレポートに書く。

## 期待値の変更
- 足す：段 1 で、今の振る舞いを守るために足す B 層のテスト（期待は今の仕様のまま）。
- 変えない：既存の B 層のテスト・E2E の期待を確かめる行と `[Basis]`。差分があれば差し戻す。

## データを書き換えるテスト
- B 層のテストと E2E は `Orders`・`Order Details`・`Products` などを書き換える。**テストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。作った行は、テストが落ちても後片付けで消す（壊す確かめの後も）。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。
  - 始めの値は、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。
  - 受注 ID の最大は進む（IDENTITY）ので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- `DAODEFGEN` は DB の定義を読むだけ。データは書き換えない。
- 全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセスが残っていないことを確かめる（`docs/plan/cmn-testfirst.md`）。

接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
| 対象 | 名前 |
| --- | --- |
| 生成する Dao | `DaoOrders`・`DaoOrder_Details`・`DaoCustomers`・`DaoEmployees`・`DaoProducts`（`Shared/Dao/`。名前空間 `WSServer_sample.Dao`）。SQL は `Dao<表>_S1_Insert.sql` などの生成どおり（`resource/Sql/`） |
| テストのクラス | 作成済みの `OrdTfBusinessTests`（`Shared/WSServer_sample.Tests/`）に足す。E2E は直さない |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfGenDao-tests.md`（B 層。3 ケースで 1 つ） |
| 計画 | `docs/plan/test3-testfirst-OrdTfGenDao.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfGenDao-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
