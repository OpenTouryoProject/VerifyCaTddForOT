# テスト仕様：受注管理の D 層のテーブル単位の CRUD を自動生成の Dao に置き換える（OrdTfGenDao）・B 層（3 ケースで 1 つ）

起こした仕様の版：NorthwindDbSampleSpec@77d462b（ブランチ proxy/ord-management。`LLD/EventSpec/Orders.md`・`LLD/TableSchema/Orders.md`・`LLD/Decisions/Orders.md`・`HLD/Common.md`）。
規約：[cmn-framework.md](./cmn-framework.md)・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfGenDao](./test3-testfirst-OrdTfGenDao.md)。決定の記録：[決定のレポート](./test3-testfirst-OrdTfGenDao-decisions.md)（回し方 0 の結果を含む。司令役が書く）。
B 層と D 層は 3 ケースで 1 つ（`Shared\`）。このテスト仕様も 3 ケースで 1 つ。足すテストは `Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs` に置き、net48（ケース 1・3）と net10（ケース 2）の両方で流す。E2E は直さない。

## 0. 進め方の前提

- **振る舞いは変えない回**。仕様（本文・決定記録）に新しい期待は無い。ここで足すのは、置き換える 13 個の SQL が今守っている振る舞いのうち、**今の B 層のテストも E2E も確かめていないもの**に対する、B 層のテストのケースだけ。期待は今のコードでなく、仕様（EV-ORD-308 など）から書く。
- **Red は無い**。足したケースは、置き換える前の今の作り（共通 Dao）で最初から Green になる。段 2 で、**今の実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめ**、戻す（5 章。`TESTING.md` 4 の 3 と同じ）。
- 既存のケースの期待・`[Basis]`・名前は変えない（期待値の変更は無い）。足すだけ。
- テストのコードはこの段では書かない。
- **生成をやり直せるようにする（段 3 で使う。計画もこれを指す）**：
  - テンプレートの写しの置き場：`tools/DaoGen/DGenTemplates/`。`OT_Tools/DGenTemplates/` の `DaoTemplate3.cs` と `d1`〜`d5`・`s1`〜`s4` のテンプレート 10 ファイルの写しで、**直すのは `DaoTemplate3.cs` だけ**（クラス宣言を `namespace WSServer_sample.Dao { ... }` で包む。差分は 3 行の追加）。CLI が使うテンプレートは、ツールの設定 `appsettings.json` の `DaoTemplateFileName` が指す `DaoTemplate3.cs`（決定のレポートの回し方 0）。`/TEMPLATE` は `TemplateRootPath`（フォルダ）。
  - `DAODEFGEN`（DB を読むだけ）：`OpenTouryo.DaoGen_Tool.exe /CUI /MODE DAODEFGEN /DAP SQL /CONNSTR "<アプリの appsettings.json の ConnectionString_SQL。Northwind2>" /TABLES "Orders,Order Details,Customers,Employees,Products" /OUTPUT <定義 CSV のパス>`
  - `DAOSQLGEN`：`OpenTouryo.DaoGen_Tool.exe /CUI /MODE DAOSQLGEN /DAP SQL /LANG CS /TSCOLNAME RowVersion /TSUPDMETHOD "RowVersion + 1" /DAODEF <定義 CSV のパス> /TEMPLATE tools/DaoGen/DGenTemplates /OUTPUT <出力フォルダ>`
  - パスの区切りは `/`（`\` はエスケープで消える）。標準出力は PowerShell の `*>&1` で受ける。`/HELP` か `/CUI` が無いと GUI が開いてハングする（スキル `opentouryo-daogen-cli`）。ツールは `OT_Tools/DaoGen_Tool/bin/Debug/net10.0-windows7.0/`。出力は一時フォルダに出して、`Shared/Dao/*.cs` と `resource/Sql/*` へ入れる（生成物を手で直さない）。
  - 引数の名前と順は `OT_Tools/DaoGen_Tool/Program.cs` の読み取り（`/MODE`・`/DAODEF`・`/TEMPLATE`・`/OUTPUT`・`/TSCOLNAME`・`/TSUPDMETHOD`）から書いた。**段 3 の最初に `/HELP` と照らす**（司令役が回し方 0 で使った引数と食い違えば、司令役の引数を正とする）。

## 1. 置き換える 13 個の使う所（`Shared/Business/OrdTfBusiness.cs` を読んだ。HEAD cfac721）

| # | 今の SQL（表） | 呼ぶ所（ルート メソッド → 位置） | 渡すパラメタ | 0 件・結果の扱い |
| --- | --- | --- | --- | --- |
| 1 | `OrdTfUpdateOrder.sql`（Orders） | `OrdTfSave`（編集）手順 4-1（847 行） | 12 列（NULL は `DBNull`）＋ `OrderID`・`RowVersion`。SET に `RowVersion = RowVersion + 1`。`ShippedDate` は SET に無い | 0 件なら #5 で `ERR-CONFLICT`／`ERR-NOTFOUND`。ロールバック |
| 2 | `OrdTfShipUpdateOrder.sql`（Orders） | `OrdTfShipSave` 手順 6（492 行） | `ShippedDate`・`ShipVia`・`Freight`・`OrderID`・`RowVersion` | 0 件なら `ThrowConflictOrNotFound`（#5） |
| 3 | `OrdTfShipClearOrder.sql`（Orders） | `OrdTfShipCancel` 手順 6（539 行） | `OrderID`・`RowVersion`。SET は `ShippedDate = NULL` と `RowVersion + 1` だけ | 0 件なら `ThrowConflictOrNotFound`（#5） |
| 4 | `OrdTfDeleteOrder.sql`（Orders） | `OrdTfDelete` 手順 4（351 行） | `OrderID`・`RowVersion`（削除では `RowVersion` を進めない） | 0 件なら #5 で分ける。ロールバック（明細も戻る） |
| 5 | `OrdTfOrderCount.sql`（Orders） | `OrdTfDelete`（360 行）・`OrdTfSave`（856 行）・`ThrowConflictOrNotFound`（607 行。出荷の確定・取消） | `OrderID` だけ | 1 以上なら `ERR-CONFLICT`、0 なら `ERR-NOTFOUND` |
| 6 | `OrdTfDeleteDetails.sql`（Order Details） | `OrdTfDelete` 手順 3（345 行。受注の削除の前） | `OrderID` だけ | 件数は見ない |
| 7 | `OrdTfDeleteDetail.sql`（Order Details） | `OrdTfSave`（編集）手順 4-3 の `DeleteDetail`（1418 行。削除の印・商品を変えた行の変更前） | `OrderID`・`ProductID` | 件数は見ない |
| 8 | `OrdTfUpdateDetail.sql`（Order Details） | `OrdTfSave`（編集）手順 4-3（889 行。読み込み時から残り値が変わった行） | `OrderID`・`ProductID`・`UnitPrice`・`Quantity`・`Discount`。**明細の `RowVersion` は条件にしない**。SET に `RowVersion + 1` | 件数は見ない |
| 9 | `OrdTfDetailProducts.sql`（Order Details） | `OrdTfSave`（編集）の `LoadExistingProducts`（1363 行。検証の前に、その受注の今の商品 ID を読む） | `OrderID` だけ | 「読み込み時から存在する行」の判定（廃番・商品マスタに無い明細）に使う |
| 10 | `OrdTfCustomer.sql`（Customers） | `OrdTfCustomer`（751 行） | `CustomerID` | 0 行なら `ERR-NOTFOUND` |
| 11 | `OrdTfProduct.sql`（Products） | `OrdTfProduct`（788 行）と `ValidateSave` の明細の商品の検証（1277 行） | `ProductID` | 0 行：`OrdTfProduct` は `ERR-NOTFOUND`。検証は「商品マスタに無い」の判定に使う（DEC-ORD-76） |
| 12 | `OrdTfExistsCustomer.sql`・`OrdTfExistsEmployee.sql`（Customers・Employees） | `ValidateSave`（1210・1216 行） | `CustomerID`（Trim 済み）・`EmployeeID` | 0 なら `VAL-EXISTS` |
| 13 | `OrdTfExistsShipper.sql`（Shippers） | `ValidateSave`（1238 行）・`OrdTfShipSave`（465 行） | `ShipperID` | 0 なら `VAL-EXISTS` |

**置き換えで変わりうる所（テストが見張る点）**：生成物の更新・削除・件数・読み取りの条件は、`RowVersion` が `<IF>`、主キー以外の列も `<IF>…<ELSE>…IS NULL</ELSE>`（回し方 0 の結果）。つまり、
(a) `RowVersion` を渡し忘れても SQL は通る、(b) 条件にしたい列を設定し忘れる／しない列が `IS NULL` になると、0 件になりうる。**D 系（`D2`・`D4`・`D5`。条件がすべて `<IF>`）では、主キーを設定し忘れると全件が対象になりうる**（8 章。`S3_Update`・`S4_Delete` は主キーが `<IF>` の外で必須なので、設定し忘れは SQL のエラー〔ロールバック〕になる）、(c) 更新の SET に入る列が `<IF>`（`null` を渡すと `ArgumentException`、`DBNull.Value` なら `= NULL` が入る）、(d) 渡した列だけが SET に入るので、渡さない列は更新されない。

## 2. 守りの表（置き換える 13 個ごとに、今どのテストが守っているか）

B 層のテスト名は `OrdTfBusinessTests` のケース名。E2E は 3 ケースの `OrdTf*ScreenTests` の、同名のテスト（MVC_Sample・MVC_Sample_Core・WebForms_Sample のどれにもある。E2E は DB の値でなく画面の結果を見る）。

| # | 守っている B 層のテスト | 守っている E2E | 足りない振る舞い → 足すケース |
| --- | --- | --- | --- |
| 1 UpdateOrder | `OrdTfSave_編集で受注の項目が更新される`（実際に値を変えて確かめているのは 11 列と `RowVersion` 2。**`CustomerID` は変えていない**〔`SaveEdit` が受注と同じ顧客を入れるので、更新しなくても通る〕）、`..._空にした出荷先_要求納期_配送業者はNULLになる`（NULL の SET）、`..._ほかの受注に触れない`、`..._行バージョンが違えばERR_CONFLICTでロールバック`（古い版で更新されず値が元のまま）、`..._保存の後は古い行バージョンで保存できない`、`..._存在しない受注はERR_NOTFOUND` | `保存_編集に成功すると詳細へ遷移し最新が出る`、`保存_他の利用者が更新していたらERR_CONFLICTで最新を再表示する`、`保存_編集で消されていたらERR_NOTFOUNDで一覧へ`、`保存_編集中に出荷確定された後の保存は受注を書き換えない` | ①**出荷日（`ShippedDate`）は更新しない**（EV-ORD-308 手順 4-1）：今のテストは未出荷の受注で NULL のままを見るだけ（付随の期待）で、**DB の出荷日が入っているときに保存で消えない**ことを見ていない → **ケース 4**。②**顧客（`CustomerID`）を変えた更新**（EV-ORD-308 手順 4-1「更新する列は手順 3-1 と同じ」。3-1 の列に `CustomerID` がある）：B 層のテストにも E2E にも、編集で顧客を別の顧客に変えて保存するものが無い。置き換えで `Set_CustomerID_forUPD` を渡し忘れても落ちない → **ケース 6**。③**値が 0 の更新が通る**：登録の `0` は見ているが、編集の更新は見ていない（仕様が 0 を許す値。0 を偽・無しとみなす変換の誤りを捕まえる。`ProcessIFTag` が見るのは C# の `null` かどうかだけで、0 を無しとみなす作りはフレームワークに無い）→ **ケース 5** |
| 2 ShipUpdateOrder | `OrdTfShipSave_確定で出荷情報が更新される`（出荷日・配送業者・送料・`RowVersion` 2・ほかの列が変わらない）、`..._出荷済は情報だけ更新し在庫は変えない`、`..._確定で送料が空なら0`、`..._送料0は通る`、`..._出荷日が受注日と同じ日は通る`・`..._出荷日の上端は通る`、`..._行バージョンが違うと競合`、`..._消された受注`、`..._同じ行バージョンの2回目は競合で在庫は1回しか引かれない`、`..._確定でほかの受注と商品に触れない` | `確定_未出荷から確定して一覧へ戻る`、`確定_出荷済の情報を更新する`、`確定_競合は最新を再表示する`、`確定_消されていたら一覧へERR_NOTFOUND`、`確定_他の利用者が先に出荷確定したら出荷済として再表示する` | 足りない振る舞いは無い。**注**：この更新の `RowVersion` の条件は、直前の `LockShipOrder`（同じトランザクションの `UPDLOCK` 付きの読み取り。条件に `RowVersion`。共通 Dao のまま）が先に 0 件を返すので、**テストの境界からは観測できない**（5 章の壊す確かめでは落ちない。4 章） |
| 3 ShipClearOrder | `OrdTfShipCancel_出荷日が未設定に戻る`（`ShippedDate` が NULL・`ShipVia`・`Freight`・ほかの列が変わらない・`RowVersion` 2）、`..._在庫が戻る`、`..._ほかの受注と商品に触れない`、`..._未出荷の受注はERR_BIZ`、`..._行バージョンが違うと競合`、`..._消された受注`、`..._同じ行バージョンの2回目は競合で在庫は1回しか戻らない`、`..._確定と取消の往復で在庫は元に戻る` | `取消_確認して承認すると未出荷に戻る`、`取消_競合は最新を再表示する`、`取消_消されていたら一覧へERR_NOTFOUND`、`取消_詳細から取り消した後の削除は競合しない` | 足りない振る舞いは無い（`ShippedDate = NULL` を `DBNull.Value` で渡すこと〔回し方 0 の 3〕は `..._出荷日が未設定に戻る` が確かめる）。**注**：#2 と同じ理由で `RowVersion` の条件は観測できない（4 章） |
| 4 DeleteOrder | `OrdTfDelete_受注と明細が消える`、`..._ほかの受注と明細は消えない`、`..._明細が無い受注も消える`、`..._行バージョンが違えばERR_CONFLICTでロールバック`（受注・明細・値がそのまま）、`..._存在しない受注はERR_NOTFOUND`、`..._消した受注をもう一度消すとERR_NOTFOUND`、`..._出荷済の受注は削除できない` | `削除_承認すると削除して保持された一覧状態で一覧へ戻る`、`削除_他の利用者が更新していたらERR_CONFLICTで最新を再表示する`、`削除_既に消されていたらERR_NOTFOUNDで一覧へ戻る`、`削除_表示の後に出荷されていたらERR_BIZで詳細に留まる` | 足りない振る舞いは無い（古い版では削除されない〔`RowVersion` の渡し忘れ〕はロックの読み取りが `RowVersion` を条件にしないので、**この削除の条件だけが守る**。今のテストが見ている） |
| 5 OrderCount | 削除：`OrdTfDelete_行バージョンが違えばERR_CONFLICT...`（受注あり→競合）・`..._存在しない受注はERR_NOTFOUND`（受注なし→無し）。保存：`OrdTfSave_編集で行バージョンが違えば...`・`..._存在しない受注はERR_NOTFOUND`。出荷：`OrdTfShipSave_行バージョンが違うと競合`・`..._消された受注`。取消：`OrdTfShipCancel_行バージョンが違うと競合`・`..._消された受注` | 同じ分岐の E2E（削除・保存・確定・取消それぞれの「競合」「消されていた」） | 足りない振る舞いは無い（主キーだけで数える。主キーを設定し忘れて全件を数えると「無し」が「競合」になり、上の NOTFOUND のケースが落ちる） |
| 6 DeleteDetails | `OrdTfDelete_受注と明細が消える`（明細 2 行が 0）、`..._ほかの受注と明細は消えない`（他の受注の明細が残る＝`OrderID` だけで絞る）、`..._行バージョンが違えばERR_CONFLICT...`（明細 2 行が残る＝受注の削除が 0 件なら明細の削除も戻る） | 削除の E2E（上） | 足りない振る舞いは無い（`D4_Delete` が `PK_OrderID` 以外の列を `IS NULL` にして 0 件になる作りは「明細が消える」で落ちる） |
| 7 DeleteDetail | `OrdTfSave_編集で明細を行ごとに適用する`（削除の印 X）、`..._商品を変えた行は削除して挿入する`、`..._2行の商品を入れ替える`、`..._削除した行の商品を別の行に付け替える`、`..._他の受注の同じ商品の明細に触れない`、`..._商品マスタに無い明細を削除できる` | `編集_商品マスタに無い明細の行を削除して保存できる`、`編集_商品マスタに無い明細の行を存在する商品に付け替えて保存できる` | 足りない振る舞いは無い（`OrderID`・`ProductID` の主キー 2 列で 1 行だけ。`S4_Delete` の `RowVersion` は渡さない＝削除できる、は上のケースが全部これで通る） |
| 8 UpdateDetail | `OrdTfSave_編集で明細を行ごとに適用する`（数量・割引 0.5・`RowVersion` 2。変えない行に触れない）、`..._単価だけ変えた行も更新される`、`..._既存の廃番商品の行は値を変えても保存できる`、`..._商品マスタに無い明細の単価と割引率と数量を変えて保存できる`、`..._他の受注の同じ商品の明細に触れない`、`OrdTfEditInit_編集の明細の行バージョン`（`BumpDetail` は読み取りの確かめだけ） | `編集_商品マスタに無い明細の数量を変えて保存できる` | ①**明細の `RowVersion` を条件にしない**（EV-ORD-308 手順 4-3「`OrderID` と `ProductID` の一致で更新」。OD-T6）：`BumpDetail` で明細だけ版が進んだ行を更新するケースが無い（`明細を行ごとに適用する` は版を進めた行 A を**更新しない**）。置き換えで `RowVersion` を渡して `<IF>` が効くと、ここだけ 0 件になって明細が更新されない → **ケース 1**。②割引率の端数（0.125）の更新：登録は見ているが、更新は 0.5 しか見ていない → **ケース 2**。③値が 0 の更新 → **ケース 5** |
| 9 DetailProducts | `OrdTfSave_編集で既存の廃番商品の行は残せる`・`..._値を変えても保存できる`、`..._新規に廃番商品は足せない`、`..._読み込み時に無かった行にOriginalProductIDを付けても廃番商品は足せない`（受注に Q が無い）、`..._読み込み時の行だと名乗ってもDBに無ければ商品マスタに無い商品はVAL_EXISTS`（別の受注に Z があるが商品が消えている）、`..._商品マスタに無い明細を残して保存できる(bool)` | `編集_廃番の既存明細は選択状態で残り他の行の選択肢には無い`、`編集_商品マスタに無い明細の...保存できる` | **受注の絞り（その受注の明細だけを読む）は、すでに守られている**：`OrdTfSave_編集で読み込み時の行だと名乗ってもDBに無ければ商品マスタに無い商品はVAL_EXISTS`（別の受注 o2 に Z の明細を置く）が、マスタに無い商品の分岐で守る（絞りを落とすと Z が「読み込み時から存在」に数えられて落ちる）。足りないのは、**廃番の分岐（OD-T3・DEC-ORD-49）で、別の受注にだけある廃番商品を読み込み時の行だと名乗るケース** → **ケース 3**（同じ絞りを廃番の分岐で確かめる） |
| 10 Customer | `OrdTfCustomer_電話と住所`・`..._出荷先の既定値`・`..._空の要素は空`（NULL・空の列）・`..._存在しない顧客` | `顧客選択_顧客情報と出荷先の既定値`、`顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ` | 足りない振る舞いは無い |
| 11 Product | `OrdTfProduct_単価と在庫`・`..._在庫がNULL`・`..._存在しない商品`、`OrdTfSave_新規の廃番商品は指定できない`・`..._存在しない顧客_担当者_配送業者_商品(ProductID)`・`..._商品の重複`・`OrdTfSave_編集で商品マスタに無い明細...`（DEC-ORD-76） | `商品選択_単価と在庫と金額が反映される`、`商品選択_他の利用者が消した商品はERR_NOTFOUNDで一覧へ` | 足りない振る舞いは無い（廃番の判定は `Discontinued` を読む。上のケースが落ちる） |
| 12 ExistsCustomer・ExistsEmployee | `OrdTfSave_存在しない顧客_担当者_配送業者_商品`（顧客・担当者の存在しない値は項目の違反。存在する値は保存が通る＝全保存のケース）、`..._必須の欠け`、`..._違反は全部まとめて返す` | `保存_検証エラーは項目の直下と共通メッセージ領域に出て画面に留まる` | 足りない振る舞いは無い |
| 13 ExistsShipper | 同上（`ShipVia`）、`OrdTfShipSave_存在しない配送業者`・`..._配送業者の未選択` | `確定_検証エラーはダイアログに留まり項目の直下に出る`（ケース 1・2 のみ。ケース 3 の Web Forms には、この名前のテストは無い） | 足りない振る舞いは無い |

表のほかに確かめて、足さないと決めたもの：
- **更新の桁数・型（出荷先の桁数ちょうど・日付の端・金額の大きさ）の編集版**：生成物の Dao の `SetParameter` は値の型から入れる（型・桁を固定しない。`DaoShippers.cs`・テンプレートの `SetParametersFromHt` は `SetParameter(name, obj)`）ので、今の `CmnDao` と同じ作り。桁数は B 層の検証（登録で確かめ済み）、型は #1・#2 の既存のケースで確かめている。金額・数量の上限は決めていない（DEC-ORD-38）。足さない。
- **顧客・商品の主キーの文字列の型**（`nchar(5)` へ 6 文字を渡すと切り詰める作りになるか）：上と同じ理由で、型を固定しない作りなので起こらない。足さない。
- **`OrdTfOrderCount` の件数が 2 以上**（主キーなので起こらない）。

## 3. 足すケース（6 件。`OrdTfBusinessTests` に足す。期待は仕様から）

共通の前提は既存のテストの部品（`NewCtx`・`NewEditOrder`・`SaveEdit`・`L`・`Same`・`NewLine`・`TestData`）を使う。データはテストが自分で入れて消す（`data.CleanUp()`）。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| OrdTfSave_編集で明細の行バージョンが進んでいても明細を更新できる（#8・ケース 1） | EV-ORD-308（手順 4-3「`OrderID` と `ProductID` の一致で `UnitPrice`・`Quantity`・`Discount` を更新する」。`RowVersion` を条件に挙げていない）, OD-T6 | 編集用の受注 o（明細 A〔100.00・0.15・12〕・M〔50.00・0.25・2〕）。`TestData.BumpDetail(o, M)` で M の明細の `RowVersion` を 2 にする（受注の `RowVersion` は 1 のまま。他の利用者が明細だけを更新した状態） | `SaveEdit` で受注の `RowVersion` = 1、M の数量を 5 に変える（A は読み込みのまま） | `ErrorFlag` = false。M の数量 5・明細の `RowVersion` 3（2 + 1）。A の数量 12・明細の `RowVersion` 1（変えていない行に触れない）。受注の `RowVersion` 2（戻り値も 2） |
| OrdTfSave_編集で明細の割引率だけ変えた行も更新される（#8・ケース 2） | EV-ORD-308（手順 4-3）, 共通仕様 3 節（割引率は 0〜1 の実数）, OD-T6 | 編集用の受注 o（明細 A〔100.00・0.15・12〕） | `SaveEdit` で A の割引率の入力だけを `0.125` に変える | `ErrorFlag` = false。A の割引率 0.125（`Discount` は `real`。0.125 は 2 進で正確に持てる値）、単価 100.00・数量 12 は変わらない、明細の `RowVersion` 2 |
| OrdTfSave_編集で別の受注にしか無い廃番商品を読み込み時の行だと名乗っても足せない（#9・ケース 3） | OD-T3, EV-ORD-308（検証：廃番商品は、編集で読み込み時から存在する行だけ対象外）, DEC-ORD-49, ERR-BIZ | 廃番商品 Q。編集用の受注 o（明細 A のみ）と、別の受注 o2（明細 Q 1 行）。o に Q の明細は無い | o の `SaveEdit`（`RowVersion` = 1）。明細は A（読み込みのまま）と Q の行（単価 5.00・割引 0・数量 1）で、Q の行に `OriginalProductID` = Q・`OriginalUnitPrice` 5.00・`OriginalDiscount` 0・`OriginalQuantity` 1 を付ける（読み込み時の行だと名乗る。DB には (o, Q) の明細は無い） | `ErrorFlag` = true。`ErrorMessages` に「廃番商品は指定できません。」を含む。o の `RowVersion` は 1、o の明細は A だけ（Q の行は入らない）。o2 の明細は Q のまま |
| OrdTfSave_編集で出荷済の受注に保存を求めても出荷日は変わらない（#1・ケース 4） | EV-ORD-308（手順 4-1「`ShippedDate` は更新しない」） | 出荷日 2199/03/06 の受注 o（`data.NewOrder` で `shippedDate` を付けて入れる。受注日 2199/03/05・要求納期 2199/04/01・明細 A 1 行・`RowVersion` 1。ほかの項目は `NewEditOrder` と同じ） | `SaveEdit` で受注の `RowVersion` = 1、送料を `9.25` に変える | **`ErrorFlag` は見ない**（DEC-ORD-100 は `ERR-BIZ` で止めると決めたが、今の作りは止めず保存する。作りは後の回で合わせるので、この回は止めても保存しても通るよう、出荷日は変わらない、だけを見る。6 章）。`TestData.GetOrder(o).ShippedDate` が 2199/03/06 のまま |
| OrdTfSave_編集で送料_単価_割引率を0にして保存できる（#1・#8・ケース 5） | VAL-NUMERIC（送料は 0 以上、単価は 0 以上、割引率は 0 以上 1 以下）, EV-ORD-308 | 編集用の受注 o（送料 5.00・明細 A〔100.00・0.15・12〕） | `SaveEdit` で送料の入力を `0`、A の単価を `0`・割引率を `0` に変える | `ErrorFlag` = false。受注の送料 0・`RowVersion` 2。A の単価 0・割引率 0・数量 12・明細の `RowVersion` 2 |
| OrdTfSave_編集で顧客を変えると受注の顧客が更新される（#1・ケース 6） | EV-ORD-308（手順 4-1「更新する列は手順 3-1 と同じ」。3-1 の列に `CustomerID` がある） | 編集用の受注 o（顧客 K・明細 A）と、テストが作る別の顧客 K2（`data.NewCustomer`） | `SaveEdit` で `pv.CustomerID` = K2 に変える（`SaveEdit` は `pv.CustomerID = c.K` を入れるので、`change` で上書きする） | `ErrorFlag` = false。`TestData.GetOrder(o).CustomerID` = K2。受注の `RowVersion` 2 |

- ケース 4 は、**出荷済の受注を B 層の境界で保存する**という、画面の操作では起こらない状態を使う（編集は画面で止める。ORD-T4）。期待を `ErrorFlag` に置かないのは、DEC-ORD-100 が決めた「`ERR-BIZ` で止める」を今の作りがまだ満たさず、この回は作りを変えないため（6 章。後の回で合わせる）。申告：この期待は「どの実装でも通る」ように見えるが、保存を通したうえで出荷日を NULL にする実装（置き換えで `Set_ShippedDate_forUPD` に `DBNull.Value` を渡す誤り）は落ちるので、確かめる意味はある。
- ケース 3 の前提の別の受注は、`NewEditOrder` を 2 回呼んで作る（`NewEditOrder` は顧客・担当者・配送業者を共通にして明細を付ける。廃番商品は `data.NewProduct(discontinued: true)`）。
- 根拠の ID はどれも本文・決定記録・規約にある（`EV-ORD-308`・`OD-T3`・`OD-T6`・`DEC-ORD-49`・`VAL-NUMERIC`・共通仕様 3 節）。付けられない期待は無い。

## 4. 足せないもの（観測できない。境界から見えない）

- **#2・#3 の `RowVersion` の条件**：出荷の確定・取消は、先に `LockShipOrder`（`OrdTfShipLockOrder.sql`。`WITH (UPDLOCK, ROWLOCK)`・条件に `RowVersion`。共通 Dao のまま）が 0 件なら競合・無しで止める。同じトランザクションの中で `UPDLOCK` を保持したまま更新するので、更新の SQL の `RowVersion` の条件は、ほかの処理が割り込めない以上、結果を変えない（0 件にならない）。したがって `S3_Update` に `RowVersion` を渡し忘れても、**B 層の境界のテストでは落とせない**（境界から見えない内部の振る舞い。`TESTING.md` 2）。計画の壊す確かめ（仕様の 4）は、条件が効く #1（`OrdTfSave` の `S3_Update`）で行う。#2・#3 では渡すことを実装の決定として計画に書く。
- **#4 の削除の `RowVersion` の条件**：削除の前の読み取り（`OrdTfLockOrderShipped.sql`）は `RowVersion` を条件にしないので、こちらは削除の条件だけが守っており、今のテストが落とせる（足さない）。

## 5. 段 2 で確かめること（足したケースが今の作りで Green。壊す確かめ）

1. 6 件を足して、**今の作り（共通 Dao）で net48・net10 の両方で Green**を確かめる（既存のケースも全件。件数は流す前後に `scripts/db-counts.ps1` で確かめる）。
2. 足したケースが本当に今の実装を見ているかを、**今の実装の該当箇所を 1 か所ずつ一時的に壊して**確かめ、戻す（戻したら更新時刻を今にする）。壊し方の案（HEAD の SQL・コードで流して落ちを確かめ、落ち方の例〔`But was:` など〕を記録する）：

| 壊す箇所（案） | 落ちるはずのケース |
| --- | --- |
| `OrdTfUpdateDetail.sql` の `WHERE` に `AND RowVersion = 1` を足す | ケース 1（M の更新が 0 件になり数量が 2 のまま）。既存の「明細を行ごとに適用する」などは通る（版 1 の行を更新する） |
| `OrdTfUpdateDetail.sql` の SET から `Discount = @Discount,` を消す | ケース 2（割引率が 0.15 のまま） |
| `OrdTfDetailProducts.sql` の `WHERE OrderID = @OrderID` を消す（全明細の商品 ID を返す） | ケース 3（o の保存が通ってしまい、`ErrorFlag` = false）。既存の「編集で読み込み時の行だと名乗ってもDBに無ければ商品マスタに無い商品はVAL_EXISTS」も落ちる（絞りそのものはそちらでも守られている） |
| `OrdTfUpdateOrder.sql` の SET に `ShippedDate = NULL,` を足す | ケース 4（出荷日が NULL になる）。既存の「編集で受注の項目が更新される」は通る（未出荷で NULL のまま） |
| `OrdTfUpdateOrder.sql` の SET の `Freight = @Freight,` を `Freight = CASE WHEN @Freight = 0 THEN Freight ELSE @Freight END,` に変える（0 のときだけ更新しない） | ケース 5（送料が 5.00 のまま）。既存の「編集で受注の項目が更新される」（9.25）は通る |
| `OrdTfUpdateOrder.sql` の SET から `CustomerID = @CustomerID,` を消す | ケース 6 だけが落ちる（顧客が K のまま）。既存のケースは通る |


**実測（段 2。2026-12-09 00:04〜00:08。net10 で `OrdTfSave_編集` の 40 件を流した。1 か所を壊し、流し、`cp` で戻して更新時刻を今にし、`git diff` が 0 行であることを確かめた）**：

足した 6 件は、今の作りで net48・net10 の両方で Green（net10 00:04:01〜00:04:50、net48 00:05:13〜00:05:27。各 6 件合格）。

| 壊した箇所 | 落ちたケース（40 件中） | 落ち方の例 |
| --- | --- | --- |
| `OrdTfUpdateDetail.sql` の WHERE に `AND RowVersion = 1` | ケース 1 だけ（1 件） | `Expected: 5` ／ `But was: 2`（M の数量が更新されない） |
| `OrdTfUpdateDetail.sql` の SET から `Discount = @Discount,` を消す | ケース 2・5 と既存の 2 件（`OrdTfSave_編集で明細を行ごとに適用する`・`..._商品マスタに無い明細の単価と割引率と数量を変えて保存できる`）の計 4 件 | ケース 2：`Expected: 0.125m` ／ `But was: 0.15m`。ケース 5：`Expected: 0m` ／ `But was: 0.15m`。既存の `..._明細を行ごとに適用する`：`Expected: 0.5m` ／ `But was: 0.25m`。既存の `..._商品マスタに無い明細の単価と割引率と数量を変えて保存できる`：`Expected: 0.25m` ／ `But was: 0m` |
| `OrdTfDetailProducts.sql` の `WHERE OrderID = @OrderID` を消す（`WHERE 1 = 1` に） | ケース 3 と既存の `..._読み込み時の行だと名乗ってもDBに無ければ商品マスタに無い商品はVAL_EXISTS`（計 2 件。仕様の 5 章の予想どおり） | どちらも `Expected: True` ／ `But was: False`（`ErrorFlag` が false のまま。止まらない） |
| `OrdTfUpdateOrder.sql` の SET に `ShippedDate = NULL,` を足す | ケース 4 だけ（1 件） | `Expected: 2199-03-06 00:00:00` ／ `But was: null` |
| `OrdTfUpdateOrder.sql` の SET の `Freight = @Freight,` を `CASE WHEN @Freight = 0 THEN Freight ELSE @Freight END` に変える | ケース 5 だけ（1 件。既存の 9.25 のケースは通る） | `Expected: 0m` ／ `But was: 5m` |
| `OrdTfUpdateOrder.sql` の SET から `CustomerID = @CustomerID,` を消す | ケース 6 だけ（1 件） | `Expected: "<K2>"` ／ `But was: "<K>"`（顧客 ID は実行ごとに変わる乱数の 5 文字） |

- 6 通りの壊し方はすべて、狙ったケースが期待どおりの理由（上の落ち方の値）で落ちた。落ちなかったケースは無い。
- 件数（`scripts/db-counts.ps1`）：流す前（00:04:01）・壊す確かめの後（00:07:52）とも、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めの値と同じ）。
- 全件（壊す確かめを戻した状態）：レビュー役が流した結果を写す。net10 は 2026-12-09 00:09:46〜00:10:47 に `dotnet test MVC_Sample_Core/MVC_Sample.Tests/MVC_Sample.Tests.csproj` で合格 361・失敗 0。net48 は 00:11:11〜00:12:08 に MSBuild で組んだ後 `dotnet test MVC_Sample/MVC_Sample.Tests/MVC_Sample.Tests.csproj --no-build` で合格 361・失敗 0。前後の件数は始めの値どおり。私（実装役）は全件を流していない（足した 6 件と `OrdTfSave_編集` の 40 件だけ）。

3. 壊す確かめで落ちなかったケースがあれば、ケースの期待が弱いので、ここへ書き戻す（承認を受ける）。

## 6. 決まった仕様：DEC-ORD-100（出荷済の受注の編集の保存）

前の版（@7b2e906）では仕様の決定の候補として上げた。代行が決め、仕様は NorthwindDbSampleSpec@77d462b の `LLD/Decisions/Orders.md` の DEC-ORD-100 になった（7b2e906..77d462b の差分は DEC-ORD-100 と索引の件数だけ）。
- **決定の要旨（選択肢 1）**：編集の保存（`EV-ORD-308`）のトランザクションの中で DB の `Orders.ShippedDate` を確かめ、NULL でなければロールバックして `ERR-BIZ`「出荷済の受注は編集できません。」（`EV-ORD-301` 手順 3-2 と同じ文言）とし、受注・明細を何も更新しない。画面の活性や画面が送る値は根拠にしない（DEC-ORD-60 の原則）。新規の登録は対象外。
- **この回は作りもケース 4 の期待も変えない**。この回は振る舞いを変えない回で、作り（3 ケース共通の B 層）とテストの期待は後の回で合わせる。**その間は、決定記録（止める）と作り（保存する。`ShippedDate` は変えず、受注の項目と明細は書き換える）が食い違う**。決定のレポートにも書く（司令役）。
- **ケース 4 の根拠に DEC-ORD-100 は足さない**。ケース 4 の期待は「出荷日が変わらない」だけで、`ErrorFlag` を見ない。DEC-ORD-100 を根拠に付けると、`ERR-BIZ` で止まること（`ErrorFlag` = true・受注と明細が更新されない）まで期待にしているように読める。それは後の回で足す別のケース（出荷済の受注の保存が `ERR-BIZ` で止まり、何も更新されない）の根拠にする。根拠は `EV-ORD-308` 手順 4-1 のまま。
- 後の回で合わせるときに足すケース（今は作らない）：出荷済の受注の編集の保存が `ErrorFlag` = true・メッセージ「出荷済の受注は編集できません。」で、受注の項目・明細・`RowVersion` が変わらない。ケース 4 はそのとき `ErrorFlag` = true を足すか、このケースに寄せる。

## 7. データ・流し方

- テストは自分で作った受注・明細・商品・顧客・担当者・配送業者だけを書き換える・消す。既存の受注（830）・商品（77）は書き換えない。
- 件数は流す前後に `scripts/db-counts.ps1` で確かめる。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（受注 ID の最大は進むので比べない）。
- 全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセス（testhost・dotnet test・vstest.console・iisexpress）が残っていないことを確かめる。

## 8. 置き換えの後で最初に流す前の確かめ（主キーの設定し忘れ）

生成物の条件のうち、**D 系（`D2_Select`・`D4_Delete`・`D5_SelCnt`）は全列が `<IF>` で `<WHERE>` に包まれている**ので、主キーのプロパティを設定し忘れると、条件が消えて全件が対象になる。書き換えになるのは `D4_Delete` だけで、`DaoOrder_Details.D4_Delete` で `PK_OrderID` を設定し忘れると明細がすべて削除される。守りのテストは落ちるが、それは Northwind2 の既存の 2155 件を壊した後である。**S 系（`S3_Update`・`S4_Delete`）は主キーが `<IF>` の外にあり必須**なので（`DaoOrders_S3_Update.xml` は `[OrderID] = @OrderID` のあとに `<IF>AND [RowVersion] = @RowVersion</IF>`、`DaoOrder_Details_S3_Update.xml` と `S4_Delete` は `[OrderID] = @OrderID AND [ProductID] = @ProductID`）、設定し忘れは全件にならず、パラメタが無い SQL のエラー（ロールバック）になる。
- 置き換えの後で**最初に流す前に**、`S3_Update`・`S4_Delete`・`D4_Delete`・`D5_SelCnt`・`D2_Select` を呼ぶ所ごとに、**主キーのプロパティを設定していることをコードで読んで確かめる**（読んだ結果を計画かテスト仕様に書く）。
- 最初に流した**直後に** `scripts/db-counts.ps1` で件数を確かめる（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。ずれていたら、止めて司令役に報告する（自分で直さない）。
- 計画（段 3）にも同じことを入れる。

## 9. 段 4 の実測（置き換え・壊す確かめ・全件。2026-12-09 00:19〜01:55。計画：[docs/plan/test3-testfirst-OrdTfGenDao.md](../plan/test3-testfirst-OrdTfGenDao.md)）

### 9.1 生成と置き換え
- 生成：`DAODEFGEN`・`DAOSQLGEN` ともに終了コード 0、生成物 50 個（5 表 × `.cs` 1 + SQL 9）の実在を確かめた。手で直していない。テンプレートの写しは `tools/DaoGen/DGenTemplates/`（`DaoTemplate3.cs` に名前空間 `WSServer_sample.Dao` の 3 行を足した以外は原本どおり。0 章は初め「フォルダ全体」と書いていたが、使う 10 ファイルだけを写したので 0 章を直した）。
- 入れた先：`.cs` 5 個を `Shared/Dao/`（UTF-8 BOM）、SQL 45 個を `resource/Sql/`（`DaoProducts_*` の既存 5 個は生成物で置き換え。使うコードは無い）。csproj は直していない（`Shared/Dao/**` のリンクで取り込まれる）。
- 消した SQL（14）：`OrdTf` の `UpdateOrder`・`ShipUpdateOrder`・`ShipClearOrder`・`DeleteOrder`・`OrderCount`・`DeleteDetails`・`DeleteDetail`・`UpdateDetail`・`DetailProducts`・`Customer`・`Product`・`ExistsCustomer`・`ExistsEmployee`・`ExistsShipper`。
- 組み：net10（`dotnet build`）エラー 0・警告 0、net48（MSBuild）エラー 0。

### 9.2 8 章の確かめ（主キーの設定）
`OrdTfBusiness.cs` の呼ぶ所を読んだ。受注の `S3_Update`（編集・出荷の確定・取消の 3 か所）と `S4_Delete` は `PK_OrderID`・`RowVersion` を設定。明細の `S3_Update`・`S4_Delete` は `PK_OrderID`・`PK_ProductID`（`RowVersion` は渡さない）。`D4_Delete`（明細の一括削除）・`D2_Select`（明細の読み込み）は `PK_OrderID` だけ。`S2_Select`（顧客・商品）は `PK_CustomerID`・`PK_ProductID`。`D5_SelCnt` 4 か所（受注・顧客・担当者・配送業者）は主キーを設定。設定し忘れは無い。

### 9.3 B 層のテスト
| 実行 | 時刻 | 結果 |
| --- | --- | --- |
| net10 全件（最初の流し） | 00:22:12〜00:23:39 | 361/361 合格（直後の件数は始めの値どおり） |
| net48 全件 | 00:24:11〜00:25:19 | 361/361 合格 |

### 9.4 壊す確かめ
`OrdTfSave` の編集の `S3_Update` で `upd.RowVersion = pv.RowVersion;` を一時的にコメントにして net10 で全件（00:25:30〜）：2 件だけ落ちた（`OrdTfSave_編集で行バージョンが違えばERR_CONFLICTでロールバック`・`OrdTfSave_編集で保存の後は古い行バージョンで保存できない`。どちらも `Expected: True But was: False`＝競合を検知せず成功扱い）。期待どおりの理由。戻して更新時刻を今にし、退避した元と `diff` 一致・`BREAK` 0 件を確かめた。件数は始めの値どおり。

### 9.5 E2E 全件（クラスごと。1 つのスクリプトを 1 回だけ起動。起動の前に iisexpress・testhost・vstest が残っていないことを確かめた）
| ケース | クラス | 時刻 | 結果 |
| --- | --- | --- | --- |
| 1 MVC_Sample（net48） | 出荷 | 00:43:49〜00:46:58 | 63/63 |
| | 編集 | 00:47:00〜00:51:17 | 97/97 |
| | 一覧 | 00:51:18〜00:56:20 | 85/85 |
| | 詳細 | 00:56:31〜00:58:39 | 39/39 |
| | 帳票 | 00:58:41〜01:00:27 | 27/27 |
| 3 WebForms_Sample（net48。`aspnet_compiler` 終了コード 0） | 出荷 | 01:02:08〜01:08:25 | 68/68 |
| | 編集 | 01:08:27〜01:16:52 | 96/96 |
| | 一覧 | 01:16:54〜01:25:34 | 85/85 |
| | 詳細 | 01:25:36〜01:29:36 | 39/39 |
| | 帳票 | 01:29:42〜01:33:45 | 27/27 |
| 2 MVC_Sample_Core（net10） | 出荷 | 01:34:37〜01:37:41 | 53/53 |
| | 編集 | 01:37:43〜01:45:31 | 95/96（1 件失敗。下） |
| | 一覧 | 01:45:43〜01:52:12 | 106/106 |
| | 詳細 | 01:52:13〜01:53:48 | 29/29 |
| | 帳票 | 01:53:49〜01:54:41 | 21/21 |

- 揺れ：ケース 2 の編集で `保存_送信中の2回目の送信は止める("登録")` が 1 件失敗（`PlaywrightException: Locator expected to be visible`、`#detailList`、10000ms。画面の読み込みの時間切れ）。**そのテストだけを 1 回流し直して合格**（2/2。01:54:57）。B 層の変更と結び付く失敗ではない（失敗は表示の待ち）。ほかに `TimeoutException` は無い。ケース 1 は 2 回流した：最初の流し（00:28:29〜00:43:21）は、結果の行を取り出すスクリプトの不備で合否の行が記録に残らなかった（件数は前後とも始めの値どおり）ため、00:43:47 から取り直した（上の表はこの 2 回目。1 回目と 2 回目は重なっていない）。
- 件数：流しごとの前後とも始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。最大 ID 11077 のまま）。後片付けは流れ、残った行は無い。
- **外のテストとの重なり**：`C:\MultiPurposeAuthSite` の E2E（`dotnet test`・testhost・iisexpress `/site:MPAS48` 2 つ。DB は Northwind2 ではない）が、ケース 1 の一覧（〜00:56）、ケース 3 の編集〜帳票（01:16〜01:33）、ケース 2 の出荷〜編集（01:37〜01:45）の各流しの前後に動いていた。ケース 2 の編集の失敗は、この重なりの中の時間切れの可能性がある（確かめていない）。
