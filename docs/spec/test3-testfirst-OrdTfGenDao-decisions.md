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

段 1（テスト仕様）で、レビュー役が分類を確かめた仕様の決定が 1 件（テスト仕様 6 章の候補。実装役が挙げ、レビュー役の 1 往復目の指摘 2 で問いの前提を直した）。

画面のあらまし：受注詳細の登録・編集（`SC-ORD-03`）で、編集の保存（`EV-ORD-308`）は、受注の項目を更新し（手順 4-1。`RowVersion` で楽観排他）、明細を行ごとに削除・更新・挿入する（手順 4-3）。出荷済（`Orders.ShippedDate` が NULL でない）の受注は、画面では編集を開けない（`EV-ORD-301` 手順 3-2・`ORD-T4`）。

### 決定 1：出荷済の受注の編集の保存を、細工した要求か B 層の直接の呼び出しで求められたとき、B 層でどうするか（テスト仕様 6 章）

- 仕様の ID：`EV-ORD-308`、`ORD-T4`、`OD-T5`・`PRD-T5`、`DEC-ORD-49`・`DEC-ORD-60`・`DEC-ORD-78`
- 背景：
  - `ORD-T4`（`LLD/TableSchema/Orders.md`）「出荷済（`ShippedDate` が NULL でない）の受注は、受注情報・明細を編集できない。出荷を取り消してから編集する」。画面では、`EV-ORD-301` 手順 3-2「`ShippedDate` が NULL でない場合は編集させず、`ERR-BIZ`（「出荷済の受注は編集できません。」）として `SC-ORD-02` へ戻す」で、編集を開く時点で止める。編集を開いた後にほかの利用者が出荷を確定したときは、受注の `RowVersion` が進むので、保存は `ERR-CONFLICT` になる（`DEC-ORD-87`）。
  - 保存（`EV-ORD-308`）の手順には、出荷済かを確かめる段が無い。今の B 層（`OrdTfBusiness.cs` の `OrdTfSave`）は出荷済かを確かめず、`ShippedDate` は変えないが、受注の項目と明細（数量など）を書き換える。MVC_Sample の `OrdTfController.Save` はフォームの `OrderID`・`RowVersion` をそのまま B 層に渡す。このため、出荷済の受注の今の `RowVersion` を付けた細工した要求（または B 層の直接の呼び出し）なら、出荷済の受注が書き換わる。
  - 明細の数量を書き換えた後に出荷を取り消すと、在庫は書き換えた後の数量で戻り（`OD-T5`「出荷確定時、明細の `Quantity` を `Products.UnitsInStock` から減算する。出荷取消時は加算して戻す」）、出荷のときに引いた量と合わない。
  - 同じ類いの問いの前例：`DEC-ORD-60`（画面が送る出荷済／未出荷の別が DB と食い違うとき。「画面の操作では起こらず、起こるのは細工した要求か B層を直接呼んだときだけ」。決定は DB の `ShippedDate` を正とする）。`DEC-ORD-78`（出荷済の受注の削除）は「B層：削除のトランザクションの中で、DB の `Orders.ShippedDate` を確かめ、NULL でなければロールバックして `ERR-BIZ`「出荷済の受注は削除できません。」とし…画面の活性や画面が送る値は根拠にしない（DEC-ORD-60 の原則）」、理由に「ORD-T4（出荷済は編集できない。出荷を取り消してから編集する）と同じ形にそろえる」。`DEC-ORD-49` は、画面が送る値を信じて業務の検証を外さない考え方。
  - この回（OrdTfGenDao）は D 層の置き換えだけで、**振る舞いを変えない**（範囲の「範囲外」に B 層の振る舞いの変更は入らない）。テスト仕様のケース 4（`OrdTfSave_編集で出荷済の受注に保存を求めても出荷日は変わらない`）は `ErrorFlag` を見ないので、どの選択肢でも成り立つ。
- 問い：編集の保存（`EV-ORD-308`）で、DB の受注が出荷済のとき、B 層はどうするか。
- 選択肢：
  1. `ERR-BIZ`「出荷済の受注は編集できません。」で止める。保存のトランザクションの中で DB の `ShippedDate` を確かめ、NULL でなければロールバックし、何も更新しない（`DEC-ORD-78` と同じ形）。
  2. 今のまま保存する（`ShippedDate` は変えず、受注の項目と明細は書き換える）。
  3. 定めない（実装に任せ、テストの期待にしない）。
- 選択肢ごとの結果：
  - 1：利用者の画面の操作では何も変わらない（画面では起こらない）。細工した要求・直接の呼び出しで出荷済の受注が書き換わらず、出荷の取消で在庫が合わなくなることが無い。テストの期待：ケース 4 に `ErrorFlag` = true・メッセージ・受注と明細が変わらないことを足せる。**今の B 層は満たさないので、実装の変更が要る**。この回は振る舞いを変えない回なので、実装とテストの期待の追加は**別の回**（受注管理の片付けの候補）にする。ほかのケース：B 層は 3 ケースで 1 つなので、直せば 3 ケースすべてに効く（画面は変わらない）。手間：B 層に読み取り 1 つと分岐 1 つ、B 層のテスト 1〜2 件。
  - 2：今の作りが仕様になる。在庫の食い違い（`OD-T5`）を細工した要求なら起こせることを、仕様として認める。`DEC-ORD-78`（削除は止める）・`ORD-T4` と食い違う。テストの期待：ケース 4 に `ErrorFlag` = false を足せる。手間：無し。
  - 3：決めない。今の作りのまま残り、食い違いも残る。テストの期待：ケース 4 は出荷日が変わらないことだけ。後の回で同じ問いがまた出うる。手間：無し。
- 推奨：1（実装は別の回）。理由：`ORD-T4` は出荷済の受注の編集を禁じ、`DEC-ORD-78` は同じ禁止を削除について「画面の活性や画面が送る値は根拠にしない（DEC-ORD-60 の原則）」で B 層に置いた。編集の保存だけが B 層で止まらず、在庫を合わなくする経路が残るのは、その原則と食い違う。2 は在庫の食い違いを仕様として認めることになり、`DEC-ORD-78` の理由「在庫だけが減ったまま残り…追えなくなる」と同じ害を許す。3 は、本文と前例（`DEC-ORD-60`・`78`）から振る舞いが 1 つに決まるのに、決めずに残す。ただし、この回は振る舞いを変えない回なので、1 に決まっても、この回では実装もケース 4 の期待も変えず、別の回で入れる（その間は決定記録と作りが食い違う。そのことを決定記録の出どころと、この回の終わりの判断に書く）。
- 影響するケース：この回のテスト仕様のケース 4（期待はどの選択でも変えない）。1 なら、後の回で B 層（3 ケース共通）を直す。
- 記録先：仕様の決定記録（`LLD/Decisions/Orders.md`）
- 判断：GO（1。ERR-BIZ で止める。実装は別の回）。2026-12-08 に代行が選んだ（決めた者：代行（a8772828-a0e0-485e-986e-b14dbaee1177・claude-opus-5-5）。依頼 069）。推奨どおり。形は DEC-ORD-78 にそろえ、文言は EV-ORD-301 手順 3-2 と同じ「出荷済の受注は編集できません。」、新規の登録は対象外。この回は実装もケース 4 の期待も変えない。記録済み（NorthwindDbSampleSpec@77d462b の DEC-ORD-100。代行役がコミット・push。7b2e906..77d462b の差分は LLD/Decisions.md の索引の件数と LLD/Decisions/Orders.md だけであることを司令役が確かめた）

## E2E の揺れ

（段 4 の後に書く）

### DB の停止で残ったテストのデータ（12-09 08:37 に司令役が確かめた）

再開のときの件数は 受注 855（始めの値より +25）・明細 2155・顧客 92（+1）・商品 77・在庫の合計 3119・未出荷 46（+25）。残っていたのは、E2E の部品が入れた顧客 1 件と、その顧客の受注 25 件（明細は無い）。DB が止まったため、後始末が走らなかったもの。Northwind の元の行は変わっていない（明細・商品・在庫の合計は始めの値どおり）。

| 表 | 行 |
| --- | --- |
| Customers | `IUUHN`（CompanyName `TfL5a768d45`） |
| Orders | 53289〜53313 の 25 件（顧客 `IUUHN`・受注日 2198-01-02〜2198-01-26・社員と運送会社は NULL・送料 0） |

消した SQL（12-09 08:38。1 つのトランザクションで。消した件数は受注 25・顧客 1。消した後の件数は始めの値どおり）：

```sql
BEGIN TRAN;
DELETE FROM Orders WHERE CustomerID = 'IUUHN' AND OrderID BETWEEN 53289 AND 53313;
DELETE FROM Customers WHERE CustomerID = 'IUUHN';
COMMIT;
```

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
| 段 0・1（テスト仕様） | 12-08 23:21:32 → 12-09 00:01 | 段の始めの確かめ 23:21（コンテナ Up 9 時間・件数どおり・テストのプロセス無し）→ 実装役 23:22〜23:36（モデル claude-sonnet-5-5。足すケース 5・仕様の決定の候補 1）→ レビュー役 23:37〜23:52（モデル claude-opus-5-5。差し戻し：中 2・低 3）→ 実装役 23:53〜23:55 → レビュー役 23:56〜23:58（承認・低 2）→ 実装役の低の直し 23:58〜23:59 → レビュー役（直しの確かめ・セルフレビューの残り 9 件。承認・指摘無し・すべて問題なし）00:00〜00:01 |
| 仕様の決定（代行） | 12-08 23:59:15 → 12-09 00:01 | 依頼 069（decision。決定 1）23:59:15 → 答え 23:59:54（推奨どおり 1。代行役が DEC-ORD-100 として記録し、NorthwindDbSampleSpec@77d462b にコミット・push 済み）→ 司令役が 7b2e906..77d462b の差分が決定記録だけであることを確かめた → 判断の欄に写した |
| 段 1（仕様の更新への追随） | 12-09 00:01 → 00:02 | 実装役（版を 77d462b に、6 章を DEC-ORD-100 の記録に。期待・ケースは変えない。ケース 4 の根拠に DEC-ORD-100 は足さない）→ レビュー役（承認・指摘無し）→ テスト仕様をコミット・push（02c36ef）00:02 |
| 段 2（足したテストが今の作りで Green） | 12-09 00:02:50 → 00:15 | 段の始めの確かめ 00:02（コンテナ Up 10 時間・件数どおり。このリポジトリのテストのプロセスは無し。**このリポジトリの外の E2E**〔`C:\MultiPurposeAuthSite` の dotnet test・vstest.console・testhost・iisexpress 2 つ。DB は Northwind2 ではない〕が動いていた → 止まらず記録）→ 実装役 00:03〜00:08（6 件を足した。net10 00:04:01〜00:04:50・net48 00:05:13〜00:05:27 で 6 件合格。壊す確かめ 6 通り〔net10〕〜00:07:52）→ レビュー役 00:09〜00:13（承認・低 2。全件 net10 00:09:46〜00:10:47・net48 00:11:11〜00:12:08、どちらも 361 件合格）→ 実装役の低の直し → レビュー役（直しの確かめ・セルフレビューの残り 5 件。承認・指摘無し・すべて問題なし）〜00:14 → `-Proposed` → 突き合わせ役 00:14〜00:15（理由に ERR-BIZ とケース 4 の注を足す案を採った）→ コミット・push（762760d）00:15 |
| 段 3・4（計画・生成・置き換え・Green） | 12-09 00:16:07 → （DB の停止で中断） | 段の始めの確かめ 00:16（コンテナ Up 10 時間・件数どおり・テストのプロセス無し）→ 実装役 00:16〜01:57（計画・生成〔終了コード 0・生成物 50〕・置き換え・壊す確かめ 00:25〜・B 層の全件 net10 00:22〜00:23・net48 00:24〜00:25、どちらも 361 件合格・E2E 全件 00:28〜01:54。詳しくは「E2E の揺れ」）→ レビュー役 01:58〜02:02（承認・低 1。B 層の全件 net10 01:58〜01:59・net48 01:59〜02:00、どちらも 361 件合格。E2E の全件は流さず、見ていない範囲に残した）→ 司令役が見ていない範囲の残り（E2E 3 ケースの全件・aspnet_compiler）をレビュー役に渡した 02:02。並行して実装役が低の直し（文書だけ）〜02:03 → レビュー役の E2E 02:02〜03:02。**03:00 ごろ SQL Server のコンテナが止まった**（下の行）|
| DB の停止（人の待ち） | 12-09 03:00 ごろ → 08:36 | レビュー役がケース 2 の編集のクラス（02:57:53〜03:02:38）を流している最中に、`localservicesondocker-sqlserver-1` が、このリポジトリの外の E2E のコンテナ（`mpas-e2e-*` 5 つ）と同時に `Exited (255)` になった（03:04:04 に司令役が `docker ps -a` で確かめた。3 分前）。Docker 側の出来事とみられる。手順（DB が止まっていたら人に上げて止まる。代行しない）に従い、03:05 にこのセッションの人に上げた → 人の「再開してください」08:36（コンテナは 08:37 に Up 5 時間。起こされたのは 03 時台）。待ちは 03:05〜08:36 |
