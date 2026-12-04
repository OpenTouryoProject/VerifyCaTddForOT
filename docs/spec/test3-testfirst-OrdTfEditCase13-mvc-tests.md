# テスト仕様：受注詳細（登録・編集）・ケース 1（MVC_Sample・net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@80dbe49（ブランチ proxy/ord-management。決定記録 `LLD/Decisions` を含む。最初の版は de77dfc。80dbe49 は決定記録 DEC-ORD-87〜90 を足しただけ。追随の差分は 9 章）。
対象の仕様：[OrdTfEditCase13](./test3-testfirst-OrdTfEditCase13.md)（`SC-ORD-03` I01〜I18・B01〜B04、`EV-ORD-301`〜`309`、`EV-ORD-202`）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「MVC」。
参考にした前の回（ケース 2。**写し元**。期待は仕様と規約から起こし、写したものは 4 章で 1 件ずつ突き合わせた）：[OrdTfEdit](./test3-testfirst-OrdTfEdit-mvc-core-tests.md)・[OrdTfRevise](./test3-testfirst-OrdTfRevise-mvc-core-tests.md)・[OrdTfMessages](./test3-testfirst-OrdTfMessages-mvc-core-tests.md)・[OrdTfDoubleSubmit](./test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md)・[OrdTfSubmitGuard](./test3-testfirst-OrdTfSubmitGuard-mvc-core-tests.md)。
同じケース 1 の前の回：[OrdTfDetailCase13](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)（詳細。書式の手本）・[OrdTfLayoutGuard](./test3-testfirst-OrdTfLayoutGuard-mvc-tests.md)（メインボタンの確かめの形）。

## 0. 進め方の前提

- **作るのは E2E だけ**（`MVC_Sample\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`。新しいクラス）。B層（`OrdTfEditInit`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfSave`）は `Shared\` に作成済みで、`Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` が確かめている。**B層・SQL・`Shared\` は変えない見込み**。検証の全項目・金額の丸め・明細の行ごとの適用とロールバックは B層で確かめるので、E2E は繰り返さない（画面の表示・活性・遷移・確認ダイアログ・メッセージの区別・再計算の画面への反映・二重送信の防止だけ）。
- 変えるコード：`Controllers\OrdTfController.cs`（`Edit`・`Save`・`CustomerInfo`・`ProductInfo` などのアクションを足す。今は無く、新規登録の遷移先は 404）、`Views\OrdTf\Edit.cshtml`（新規）、`Views\OrdTf\Detail.cshtml`（`#btnEdit` に動きを足す）、ViewModel。**`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない**（変えたら止まって報告）。
- 共通の前提（ケース 2 と同じ）：`[SetUp]` でログイン、E2E の日付は 2198 年、操作の前に `Expect` で要素を待つ（Red を `Expect` の失敗にする）、入力は `FillAsync`・選択は `SelectOptionAsync`（change が発火する）・確定は `BlurAsync`、確認ダイアログは `page.Dialog` で受けて記録し承認か取り消し。`[SetUp]` で `SetDefaultTimeout(5000)` の直後に `SetDefaultNavigationTimeout(60000)`（16 回目の揃え）。
- **メインボタンは 16 回目の形で確かめる**：`#footer-buttons #btnMainN` の `ToBeVisibleAsync`（N = 1〜5）。
- **テストのデータ**：テストが自分で顧客・担当者・配送業者・商品・受注・明細を入れ、`[TearDown]` で消す（落ちても消える）。既存の Northwind2 の行は書き換えない。**この回は登録・編集がデータを書き換える**ので、**テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1` で件数を確かめる**。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と違えば止まって報告する（受注 ID の最大 11077 は IDENTITY が進むので比べない）。確かめるのは、段 2・3・4 のテストを流す前と後（流すたびの後）。段 1 は流さない。
- 接続先は `Northwind2`。**環境の事故で後片付けが流れて残ったテストのデータは、自分で消さずに止まって報告する**。

### 0.1 ケース 2 との違い（ケース 1 の作り）

| 項目 | ケース 1（net48 MVC 5） |
| --- | --- |
| フッタのメインボタン | `@section FooterButtonsSection` の中（`<form>` の外）。保存の `#btnMain1` は **`form="OrdTfEditForm"`** で紐付ける |
| 二重送信の防止 | フォームの `onsubmit` で `Fx_OnSubmit()`（スキル `opentouryo-layer-p-mvc`）。画面の script の検証（日付の入力途中）は**それより先**に行い、止めたときは呼ばず、止めないときは必ず呼ぶ（規約「画面共通」） |
| CSRF | POST は `[ValidateAntiForgeryToken]`（QUALITY.md 4 節。E2E の期待にはせず、5 章 5-3・段 3 のレビューの観点） |
| 一覧へ戻る | `/OrdTf/Back`（保持した一覧状態。14 回目に作成済み）と同じ状態で戻る |
| E2E の補助 | `TestData`・`DateInput`・`MessageRows` に、ケース 2 にあってケース 1 に無いものを足す（1.3） |

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 1.1 P層（MVC）の URL と動き

| 対象 | 指定 |
| --- | --- |
| 登録モード | GET `/OrdTf/Edit?mode=new`（**14 回目の約束。変えない**。受注 ID は付けない） |
| 編集モード | GET `/OrdTf/Edit?mode=edit&id=<受注 ID>`（**このテストが固定する**。受注詳細の `#btnEdit` はここへ遷移する） |
| 保存 | POST（`[ValidateAntiForgeryToken]`）。成功は `/OrdTf/Detail?id=<受注 ID>` へリダイレクトし、`#messageArea` に完了メッセージ（情報）を出す。**成功後の再読み込みで二重登録しない** |
| 確認ダイアログ | `window.confirm`（出荷先の上書き〔`EV-ORD-302`〕・キャンセル〔`EV-ORD-309`〕）。キャンセルの文言は「入力内容は保存されません。よろしいですか？」。上書きの文言は期待にしない（DEC-ORD-33） |
| 金額の再計算・行の追加削除・商品の反映・顧客の反映 | 実装は自由（画面内の script でも往復でもよい）。**テストは操作の後に `Expect` で待って確かめる**（画面の振る舞いだけを見る） |
| `ERR-NOTFOUND`（読み込み・顧客選択・商品選択・保存） | 受注一覧へ戻り（保持された一覧状態。直接開いて状態が無ければ既定の一覧。DEC-ORD-28・40）、`#messageArea` に「対象のデータは存在しません。」（エラー） |
| 編集の読み込みで出荷済 | 受注詳細 `/OrdTf/Detail?id=…` へ戻り、`#messageArea` に「出荷済の受注は編集できません。」（エラー） |
| 詳細の `#btnEdit`（`EV-ORD-202`） | 押すと、遷移の前に出荷日を読み直す。出荷済なら遷移せず詳細のまま「出荷済の受注は編集できません。出荷を取り消してから編集してください。」（エラー）。未出荷なら編集モードの URL へ遷移する。**仕組み（GET の中継・POST・Ajax）は実装の決定**（テストは遷移の結果だけを見る） |
| キャンセル（`#btnCancel`） | 編集：`/OrdTf/Detail?id=<受注 ID>`、登録：保持された一覧状態の一覧（`/OrdTf/Back` と同じ）。未保存の変更があれば先に確認（F-3・DEC-ORD-37） |

### 1.2 画面の id・class（E2E が決める。段 4 の実装が付ける。ケース 2 と同じ名前にする）

| 対象 | 指定 |
| --- | --- |
| 受注 ID（I01） | `#orderId`（テキスト。登録は「（登録時に採番）」、編集は受注 ID） |
| 受注情報の入力（I02・I05〜I09） | `<select id="CustomerID">`・`<select id="EmployeeID">`・`<input id="OrderDate">`・`<input id="RequiredDate">`・`<select id="ShipVia">`・`<input id="Freight">`。顧客・担当者・配送業者の先頭の `<option value="">` が空白。必須の表示名の末尾は「＊」。日付は `<input type="date">`（決定 1：D-1。値は `yyyy-MM-dd`） |
| 顧客情報（I03・I04） | `#customerPhone`・`#customerAddress`（テキスト。顧客が空なら空） |
| 出荷先（I10〜I15） | `<input id="ShipName">`・`ShipAddress`・`ShipCity`・`ShipRegion`・`ShipPostalCode`・`ShipCountry` |
| 項目単位のエラー（`DEC-CMN-05`） | `#<入力の id>Error`（例 `#OrderDateError`・`#FreightError`・`#ShipNameError`）。違反が無いときは空。class に `text-danger` |
| 明細入力表（I16） | `<table id="lineList">`。`tbody tr` が行。行の中：`.line-product`（`<select>`。先頭に空白の option）・`.line-unitprice`・`.line-discount`・`.line-quantity`（`<input>`）・`.line-price`・`.line-stock`・`.line-amount`（テキスト）・`.line-remove`（「行削除」。B02）・行内の項目単位のエラー `.line-product-error`・`.line-unitprice-error`・`.line-discount-error`・`.line-quantity-error`（空か `text-danger`） |
| 必須の見出し（C-1） | 顧客・担当者・受注日の見出しは `<label for="CustomerID">`・`for="EmployeeID"`・`for="OrderDate"`。明細の列見出しは `#lineList thead th` |
| 小計・合計（I17・I18） | `#subtotal`・`#total`（通貨記号なしの千区切り＋小数 2 桁。価格・明細金額も同じ） |
| 共通メッセージ領域 | `#messageArea`（直下の子要素 1 つが 1 件。種類は行の class：エラー `text-danger`・警告 `text-warning`・情報 `text-info`。領域自身は class を持たない） |
| 明細行追加（B01。明細表の上部） | `#btnAddLine`（「明細行追加」。常時活性。フッタの外） |
| メインボタン（フッタ 5 つ） | `#footer-buttons #btnMain1` =「保存」（B03。活性。`form="OrdTfEditForm"`）。`#btnMain2`〜`#btnMain5` は非活性。5 つとも `#footer-buttons` の中で見える |
| キャンセル（B04。画面下部） | `#btnCancel`（「キャンセル」。常時活性。フッタの外） |
| 商品マスタに無い明細の選択肢 | 該当の行の `.line-product` に限り `（商品マスタに無い：ID n）` の `option`（value = n）を足して選択状態にする。ほかの行の選択肢には足さない |
| 詳細の編集ボタン | `#btnEdit`（14 回目に作成済み。フッタの外） |

### 1.3 E2E の補助（ケース 1 の `MVC_Sample.E2ETests` に足す。既存の呼び出しは変えない）

| 足すもの | 内容（ケース 2 の同名のものと同じ形） |
| --- | --- |
| `TestData`（static） | `GetOrder(orderId)`（`OrderRow`：`CustomerID`・`EmployeeID`・`OrderDate`・`RequiredDate`・`ShippedDate`・`ShipVia`・`Freight`・`Ship*`・`RowVersion`）、`GetDetails(orderId)`（`DetailRow`：`ProductID`・`UnitPrice`・`Quantity`・`Discount`・`RowVersion`。ProductID 昇順）、`BumpDetail`・`ShipOrder`（`ShippedDate` を設定し `RowVersion + 1`）・`SetDiscontinued`・`GetUnitsInStock`・`SetUnitsInStock`・`GetProductRowVersion`・`CountOrdersOfCustomer`・`CountOrdersOfShipName`・`DeleteCustomer`（受注は消さない。後片付けは無い行の削除でも落ちない） |
| `TestData.CleanUp`（拡張） | 記録した受注に加え、記録した顧客を持つ受注とその明細、保存で採番された受注 ID（`Track`。詳細の `#orderId` を読んだ直後に呼ぶ）を、落ちても消す |
| `DateInput.cs`（新規。`namespace MVC_Sample.E2ETests`） | `IsBadInputAsync`・`TypePartialAsync`（入力途中の値を作り、`badInput = true`・`value = ""` を前提として確かめる）・`RecordPosts`・`ExpectNoPostAsync` |

## 2. 期待値の変更

**無い**（足すだけ）。既存の `OrdTfDetailScreenTests`・`OrdTfScreenTests` の期待は変えない。14 回目の `新規登録_…`（`/OrdTf/Edit?mode=new` への遷移の確かめ）は変えない。受注詳細の `#btnEdit` の期待（活性・非活性・フッタの外）は変えず、**押したときの遷移の期待を足す**（4 章 C-26〜C-28）。
`.claude/`・`tools/`・`.githooks/`（仕組み）は変えない。

## 3. 決定記録の洗い出し（`LLD/Decisions/Orders.md`・`Common.md`）

### 3.1 当たるもの（4 章のケースに当てた）

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-ORD-01 | 送料の空欄の保存 | B層（確かめ済み）。E2E は作らない（5-1） |
| DEC-ORD-09・29 | 日付は `yyyy/MM/dd`。空白だけは未指定 | C-44〜C-48（`type="date"` の形式違反）。空白だけは B層 |
| DEC-ORD-18・45 | 顧客住所の連結（区切りは定めない） | C-3・C-7（要素が順に含まれることだけ） |
| DEC-ORD-19・20・23・28・86 | 一覧状態の保持と復帰 | C-10・C-29・C-37・C-42（保持した一覧状態で戻る。86 は「最後に実行した検索の条件」） |
| DEC-ORD-24・73・75・76・82・83 | 商品マスタに無い明細（選択状態・付記・警告・消す時機・選び直し） | C-51〜C-57・C-64〜C-69 |
| DEC-ORD-30・31・33 | 文言は定めない（空でない文言が正しい場所にあること） | C-33・C-70（文言を期待にしない） |
| DEC-ORD-32 | 出荷先の上書きの確認（自動設定のままなら確認しない） | C-4〜C-7 |
| DEC-ORD-34 | ERR-CONFLICT は入力を捨てて最新を再表示 | C-36・C-67 |
| DEC-ORD-35 | 完了メッセージは情報 | C-31・C-35・C-68 |
| DEC-ORD-36 | 空の出荷先・要求納期・配送業者は NULL | B層。E2E は作らない（5-1） |
| DEC-ORD-37 | 「変更あり」は読み込み値と違うこと | C-39〜C-41（キャンセルの確認） |
| DEC-ORD-38・47 | 数値の上限・1753 年より前 | 定めない・サンプルの操作で起きにくい。作らない（5-2） |
| DEC-ORD-39 | 登録の初期の行は割引 0・数量 1 | C-1 |
| DEC-ORD-40 | 顧客・商品選択の ERR-NOTFOUND は保持した一覧状態の一覧へ | C-10・C-20 |
| DEC-ORD-41 | 編集の廃番商品の行の選択肢に「（廃番）」を付けるか | C-25（付けるかは期待にしない。選択状態で残ることだけ） |
| DEC-ORD-42 | 単価が NULL の商品の初期値 | B層。作らない（5-1） |
| DEC-ORD-43 | 商品が空の行も 1 行に数える（`VAL-REQUIRED`） | C-34（検証エラーの項目の行。DEC-ORD-48 も同じ） |
| DEC-ORD-44 | 在庫超過の警告（共通メッセージ領域に 1 行。超える行が残る間は消さない。読み込みと変更のたびに判定。NULL は数えない） | C-21・C-58〜C-62・C-65〜C-66 |
| DEC-ORD-46 | 価格の丸めは四捨五入 | C-22（画面の確かめ。丸めの全パターンは B層） |
| DEC-ORD-48 | 編集でも必須 | C-34 |
| DEC-ORD-84 | 重複のエラーと既存の警告が両方出る（エラーが先。エラーが消える時機は定めない） | C-63・C-64 |
| DEC-CMN-01 | メッセージは文言で定める（ID は期待にしない） | 文言を期待にするすべてのケース（C-10・C-18・C-27・C-36・C-39・C-63〜C-71 ほか） |
| DEC-CMN-02・03 | 明細が無い受注の小計は 0・送料 NULL は 0 として足す | DEC-CMN-03 は B層 `OrdTfEditInit_編集で送料がNULLなら0として足す` で確かめ済み（E2E は作らない。5-1）。DEC-CMN-02 は編集の読み込みを C-77（DEC-ORD-90）で E2E として確かめる。B層は変えないので B層のテストは足さない（決定 6） |
| DEC-CMN-04・05 | 関連チェックは共通メッセージ領域だけ・項目単位は項目の直下だけ | C-12・C-23・C-33・C-34・C-70・C-71 |
| DEC-CMN-07 | `ERR-DB`・`PRE-DB`・システム エラーは定めない（基盤のエラー画面） | 期待にしない（5-7） |
| DEC-ORD-87 | 出荷済になっていた受注の ERR-CONFLICT の再表示は受注詳細へ戻し、ERR-CONFLICT と出荷済のエラーの 2 行（順は問わない） | C-74b（DB の状態は C-74） |
| DEC-ORD-88 | 単価・割引率の列見出しにも「＊」 | C-1 |
| DEC-ORD-89 | 保存の検証エラーで描き直すとき、廃番になった商品の選択を残す（その行の選択肢だけに足す） | C-70（登録）・C-76（編集で足した行）・C-78（編集で商品を替えた行） |
| DEC-ORD-90 | 明細が 0 件の受注を編集で開いたら空行を 1 行（小計 0.00・合計は送料だけ） | C-77 |
| DEC-ORD-49 | 編集の保存で、読み込み時の明細を名乗るのに DB に無い行の扱いは定めない。ただし画面が送る読み込み時の商品 ID を信じて検証を外さない | B層で確かめ済み（`OrdTfBusinessTests` の `[Basis("DEC-ORD-49")]` の 5 件。2508・2901・2954・2974・4886 行）。P層は読み込み時の値を画面の主張として B層に渡すだけで、P層で検証を外す判断をしない（段 4 のレビューの観点） |
| 規約「画面共通」：同時に当たるメッセージ（決定記録でなく規約。全部出す・エラー → 警告 → 情報・script は自分の行だけ足し引き・サーバの行は消さない） | 決定記録 DEC-ORD-44・73・82・84 と合わせて | C-63〜C-71 |

### 3.2 当たらないもの（理由）

| 決定 | 理由 |
| --- | --- |
| DEC-ORD-02〜08・10〜17・21・22 | 一覧の検索・並び・ページング・詳細の URL・削除の完了メッセージ（登録・編集の対象外） |
| DEC-ORD-25〜27 | 照会（SC-ORD-02）の割引の表記・価格の丸め・状況の判定 |
| DEC-ORD-50〜65 | 出荷ダイアログ（範囲外） |
| DEC-CMN-06 | 取り消し済み |
| DEC-CMN-09〜13・15 | 受注一覧のページ番号・0 件の知らせ・検証エラーと 0 件の知らせの重なり・前の検索のエラー（一覧の決定。登録・編集に当たらない） |
| DEC-ORD-66〜72・74 | 帳票（範囲外） |
| DEC-ORD-77・79 | 出荷ダイアログの商品マスタに無い明細（範囲外） |
| DEC-ORD-78・80・81 | 受注の削除・出荷済の削除の非活性（詳細。14 回目に作成済み）。編集の非活性（`#btnEdit`）は 14 回目に確かめ済み |
| DEC-ORD-85 | 登録・編集に当たらない（範囲外） |
| DEC-CMN-08 | 一覧のページ番号の入力 |
| DEC-CMN-14 | 対象は DEC-CMN-12（一覧の「入力欄は入れた値のまま」）の文脈：日付の入力途中の値で項目単位の違反が出た後の、次の操作（ページ移動・ページ番号の入力・並べ替え）の後の日付欄。登録・編集にはページ移動などの操作が無く、当たらない（登録・編集の入力途中は C-45〜C-48 で別に確かめる） |

## 4. 画面の E2E（`MVC_Sample\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`。新しいクラス。C-26〜C-28・C-73 は `OrdTfDetailScreenTests.cs` に足す）

### 4.0 前提の略称（ケース 2 と同じ。テストが入れて消す）

- **Ctx**：顧客 K（電話 `03-1111-1111`・住所 `A1`・市 `C1`・地域 `R1`・郵便番号 `P1`・国 `Jp`）・K2（`03-2222-2222`・`A2`・`C2`・`R2`・`P2`・`Us`）、担当者 E、配送業者 S、商品 P1（単価 `10.00`・在庫 100）・P2（`20.00`・在庫 100）。
- **編集用の受注**：K・E・S、受注日 `2198/03/05`、要求納期 `2198/04/01`、送料 `5.00`、Ship* = `ShipTo Co`・`4-5-6 Ginza`・`Chuo`・`Tokyo`・`104-0061`・`Japan`。明細は各ケースで指定。
- **一覧状態を作る**：顧客 K の受注 N 件（i 番目 = `2198/01/01` + i 日）を入れ、`/OrdTf` で K を検索 → 必要なら次へ。
- 日付の入力値は `yyyy-MM-dd`（決定 1：D-1）。「確認ダイアログ」は `page.Dialog` の記録。
- 列「写し元との違い」：写し元（ケース 2 の同名のケース）と突き合わせて、変えたところ・足したところ。無いものは「同じ」。

### 4.1 登録の表示・顧客選択（EV-ORD-301・302）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-1 | 登録_初期表示 | EV-ORD-301 手順 2・4・5, SC-ORD-03-I01・I06・I09・I16・I17・I18・B01・B03・B04, DEC-ORD-39, SC-ORD-03-B01・B02・B04, 共通仕様 4 節（必須の＊）, DEC-ORD-88, cmn-framework.md の画面共通 | Ctx | `/OrdTf/Edit?mode=new` を開く | `#orderId` =「（登録時に採番）」。`#OrderDate` = 今日（`yyyy-MM-dd`）。`#Freight` が数値 0（`0`・`0.00` どちらでもよい）。`#CustomerID`・`#EmployeeID`・`#ShipVia` の選択が空白。`#RequiredDate` と `#ShipName`〜`#ShipCountry` が空。`#customerPhone`・`#customerAddress` が空。`#lineList tbody tr` が 1 行（商品の選択が空・`.line-discount` = 0・`.line-quantity` = 1・`.line-remove` は非活性）。`#subtotal`・`#total` = `0.00`。`#btnAddLine` が活性。`#btnMain1` が活性でキャプション「保存」、`#btnMain2`〜`#btnMain5` が非活性。**`#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ見える**（`ToBeVisibleAsync`）。`#btnCancel` が活性で `#footer-buttons` の外（`#footer-buttons #btnCancel` が 0 件）。`#messageArea` が空。`#contents` の入力（`input`〔`hidden`・`button`・`submit` を除く〕・`select`・`textarea`）が、受注情報 6・出荷先 6・明細の各行 4 の計 16 個だけ（ほかに入力欄を置かない）。**配置**：`#footer-buttons #btnAddLine` が 0 件。`ExpectBeforeAsync("#btnAddLine", "#lineList")`（B01 は明細表の上部）・`ExpectBeforeAsync("#lineList", "#btnCancel")`（B04 は画面下部）。`#lineList tbody tr .line-remove` の数が行の数と同じ（B02 は明細表の各行）。**必須の「＊」**：顧客・担当者・受注日の見出しと、明細の商品・数量の列見出しの末尾が「＊」（単価・割引率の列見出しの末尾も「＊」。DEC-ORD-88） | 同じ。**メインボタンの見える確かめは 16 回目の形**（ケース 2 の C-E と同じ）。ケース 1 は `#btnMain1` が `form=` 付きなので、見える確かめで本文でなくフッタにあることを見る |
| C-2 | 登録_選択肢 | EV-ORD-301 手順 1, OD-T3, SC-ORD-03-I02・I05・I08・I16 列 1 | Ctx と廃番の商品 Q | 登録を開く | `#CustomerID` の最初の option が空白で K・K2 の会社名がある。`#EmployeeID`・`#ShipVia` も先頭が空白で E・S がある。`.line-product` の選択肢に P1・P2 があり Q が無い | 同じ |
| C-3 | 顧客選択_顧客情報と出荷先の既定値 | EV-ORD-302 手順 3・4, ORD-T6, DEC-ORD-45・18 | Ctx | 登録を開き `#CustomerID` で K を選ぶ | `#customerPhone` = 電話。`#customerAddress` が K の住所・市・地域・郵便番号・国の要素を含む（区切り・順の細部は期待にしない）。`#ShipName` = K の会社名、`#ShipAddress`・`#ShipCity`・`#ShipRegion`・`#ShipPostalCode`・`#ShipCountry` = K の各項目。確認ダイアログが出ない | 同じ |
| C-4 | 顧客選択_自動設定のままなら確認なしで上書き | EV-ORD-302 手順 4, DEC-ORD-32 | Ctx | 登録を開く → K → K2 | 2 回目も確認ダイアログが出ない。`#ShipName` と他の出荷先が K2 の値 | 同じ |
| C-5 | 顧客選択_検証エラーの後も自動設定のままなら確認なしで上書き | EV-ORD-302 手順 4, DEC-ORD-32, EV-ORD-308 手順 1 | Ctx | 登録を開く → K を選ぶ → `#Freight` に `-1` → `#btnMain1`（検証エラーで留まる）→ K2 を選ぶ | 確認ダイアログが出ない。出荷先が K2 の値（検証エラーの描き直しの後も、自動で入った値を変えていなければ「手入力」とみなさない） | 同じ。**ケース 1 はサーバの描き直しの後の状態の持ち方（hidden か Session か）が実装の決定**（テストは見えるふるまいだけ） |
| C-6 | 顧客選択_手入力があれば確認して承認なら上書き | EV-ORD-302 手順 4, DEC-ORD-32・33 | Ctx | 登録を開く → `#ShipName` に `手入力` → K を選ぶ → 確認を承認 | 確認ダイアログが 1 回出る（文言は期待にしない）。`#ShipName` = K の会社名。`#customerPhone` = K の電話 | 同じ |
| C-7 | 顧客選択_手入力があれば確認して取り消しなら上書きしない | EV-ORD-302 手順 3・4 | Ctx | 同上で確認を取り消す | `#ShipName` = `手入力` のまま。`#ShipAddress` などは空のまま。`#customerPhone` は K の電話に変わる（顧客情報の反映は上書きと別）。`#customerAddress` が K の住所の要素を含む | 同じ。**`#customerAddress` の確かめを足した**（DEC-ORD-45。取り消しでも顧客情報は反映される） |
| C-8 | 顧客選択_空に戻すと顧客情報だけ消える | EV-ORD-302 手順 1 | Ctx | 登録を開く → K → 空白 | `#customerPhone`・`#customerAddress` が空。`#ShipName` は K の会社名のまま。確認ダイアログが出ない | 同じ |
| C-9 | 顧客選択_編集では出荷先を変えない | EV-ORD-302 手順 5 | 編集用の受注（K・Ship* あり）、顧客 K2 | 編集を開く → `#CustomerID` で K2 | `#customerPhone` が K2 の電話に変わる。`#ShipName`〜`#ShipCountry` が受注の値のまま。確認ダイアログが出ない | 同じ |
| C-10 | 顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ | EV-ORD-302 手順 2, ERR-NOTFOUND, DEC-ORD-40・28・86, 画面遷移 F-4 | 顧客 K2（受注 25 件）と、受注の無い顧客 K1。`/OrdTf` で K2 を検索 → 次へ（「2 / 2 ページ」）→ `#btnNew` | 登録を開く（K1 が選択肢にある）→ テストが `DeleteCustomer(K1)` → `#CustomerID` で K1 | 一覧が表示される（`#orderList` が見え `#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。保持された一覧状態：`#CustomerID` = K2・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 25 件」・一覧 5 行 | 同じ。一覧へ戻るのは `/OrdTf/Back` と同じ状態（ケース 1 の復帰の仕組みを使う） |

### 4.2 送料・明細行・商品選択・再計算（EV-ORD-303〜307）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-11 | 送料_変更で合計が変わる | EV-ORD-303 手順 2, 共通仕様 3 節 | 登録。行 1：P1（`10.00`・割引 0・数量 2。小計 `20.00`） | `#Freight` に `5.5` を入れて確定 | `#total` = `25.50`・`#subtotal` = `20.00`。`#FreightError` が空 | 同じ |
| C-12 | 送料_不正値はエラーで合計を変えない（TestCase：`-1`／`abc`） | EV-ORD-303 手順 1, VAL-NUMERIC, DEC-CMN-05 | C-11 の後（合計 `25.50`） | `#Freight` に各値を入れて確定 | `#FreightError` が空でなく `text-danger`。`#total` = `25.50` のまま。`#messageArea` が空 | 同じ。**`type=number` でなく text の入力欄で `abc` が入る前提**（欄の型は実装の決定。`abc` が入らない型にしない） |
| C-13 | 明細行追加_空行が足され既存の入力は残る | EV-ORD-304 手順 1〜3, SC-ORD-03-B01 | 登録。行 1 に P1・数量 3 | `#btnAddLine` | 2 行。行 2：商品の選択が空・`.line-discount` = 0・`.line-quantity` = 1・単価が空。行 1 の入力（P1・数量 3）が残る。行 1・行 2 の `.line-remove` が活性 | 同じ |
| C-14 | 明細行削除_行が減り金額が再計算される | EV-ORD-305 手順 2〜4 | 登録。行 1：P1（`10.00`・0・数量 2）、行 2：P2（`20.00`・0・数量 1）。小計 `40.00` | 行 1 の `.line-remove` | 1 行（P2）。`#subtotal` = `20.00`。`.line-remove` が非活性 | 同じ |
| C-15 | 明細行削除_1行のときは削除できない | EV-ORD-305 手順 1, SC-ORD-03-B02 | 登録（1 行） | 行 1 の `.line-remove` の活性を見る | 非活性 | 同じ |
| C-16 | 商品選択_単価と在庫と金額が反映される | EV-ORD-306 手順 4・5, OD-T2, 共通仕様 3 節 | 商品 P（単価 `12.50`・在庫 20） | 登録 → 行 1 で P を選ぶ（数量は既定 1） | `.line-unitprice` = `12.50`・`.line-stock` = `20`・`.line-price` = `12.50`・`.line-amount` = `12.50`。`#subtotal`・`#total` = `12.50`。`#messageArea` が空（警告が出ない） | 同じ。`ExpectNoRowsAsync` で確かめる（`text-warning` を持たない、より厳しい） |
| C-17 | 商品選択_在庫がNULLの商品は在庫を空にする | EV-ORD-306 手順 4, 共通仕様 4 節 | 商品 P（在庫 NULL） | 行 1 で P を選ぶ | `.line-stock` が空。`#messageArea` が空 | 同じ |
| C-18 | 商品選択_重複は元に戻してエラーを出す | EV-ORD-306 手順 2, OD-T1, ERR-BIZ | 行 1：P1 を選択済み、行 2 を追加 | 行 2 で P1 | 行 2 の商品の選択が空に戻る。`#messageArea` が「この商品は既に明細に存在します。数量を変更してください。」のエラー 1 行。`#subtotal` は行 1 だけの値 | 同じ |
| C-19 | 商品選択_空に戻すと行の値が消える | EV-ORD-306 手順 1 | 行 1：P（`12.50`・数量 2）選択済み | 行 1 の商品を空白に戻す | `.line-unitprice`・`.line-stock`・`.line-price`・`.line-amount` が空。`#subtotal` = `0.00`・`#total` = 送料だけ | 同じ |
| C-20 | 商品選択_他の利用者が消した商品はERR_NOTFOUNDで一覧へ | EV-ORD-306 手順 3, ERR-NOTFOUND, DEC-ORD-40 | 商品 P | 登録を開く → テストが `DeleteProduct(P)` → 行 1 で P を選ぶ | 一覧が表示される（`#orderList` が見え `#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行 | 同じ |
| C-21 | 在庫超過_警告が出て入力は妨げない | EV-ORD-306 手順 6, EV-ORD-307 手順 3, 共通仕様 4 節, DEC-ORD-44 | 商品 P（在庫 5） | 行 1 で P を選び `.line-quantity` を `6` → 続けて `5` に直す | `6` の後：`#messageArea` が「在庫数を超えています。」の警告 1 行。`.line-quantity` = 6 のまま。`5` に直した後：`#messageArea` が空（超える行が無くなったら消す。DEC-ORD-44） | **ケース 2 の元の期待（直した後は期待にしない）でなく、決定後の形**（Revise の足した確認と合わせた） |
| C-22 | 明細の再計算_単価・割引率・数量の変更 | EV-ORD-307 手順 2, 共通仕様 3 節, DEC-ORD-46 | 商品 P（`0.50`） | 行 1 で P → `.line-unitprice` = `0.50`・`.line-discount` = `0.15`・`.line-quantity` = `3` | `.line-price` = `0.43`（`0.425` を四捨五入。切り捨て・偶数丸めなら `0.42`）・`.line-amount` = `1.28`・`#subtotal` = `1.28`。数量 `1`・割引 0・単価 `100` にすると `.line-amount` = `100.00` | 同じ（根拠は DEC-ORD-46。DEC-ORD-26 は照会だけ） |
| C-23 | 明細の再計算_不正値は項目にエラーを出して再計算しない（TestCase：単価 `-1`／割引率 `1.5`／数量 `0`） | EV-ORD-307 手順 1, VAL-NUMERIC, DEC-CMN-05 | 行 1：P（`10.00`・0・数量 2。`.line-amount` = `20.00`） | 該当項目に各値を入れて確定 | 該当の `.line-*-error` が空でなく `text-danger`。`.line-amount`・`#subtotal` が `20.00` のまま。`#messageArea` が空 | 同じ |

### 4.3 編集の読み込み・詳細の編集（EV-ORD-301・202）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-24 | 編集_読み込み | EV-ORD-301 手順 3, SC-ORD-03-I01〜I18 | 編集用の受注（送料 `34.50`）。明細は A（`100.00`・割引 0.15・数量 10）・M（`50.00`・0.25・数量 2）・X（`20.00`・0.05・数量 3）を **M・X・A の順に入れる** | `/OrdTf/Edit?mode=edit&id=<受注>` を開く | `#orderId` = 受注 ID。`#CustomerID`・`#EmployeeID`・`#ShipVia` の選択が K・E・S。`#OrderDate` = `2198-03-05`・`#RequiredDate` = `2198-04-01`・`#Freight` = 34.5・`#ShipName`〜`#ShipCountry` が受注の値。`#customerPhone` = K の電話。3 行で A・M・X の順（商品名順）、各行の商品・単価・割引（`0.15`・`0.25`・`0.05`）・数量・価格（`85.00`・`37.50`・`19.00`）・明細金額（`850.00`・`75.00`・`57.00`）。`#subtotal` = `982.00`・`#total` = `1,016.50`。`#btnMain1` が活性。`.line-remove` が活性。**`#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ見える**（`ToBeVisibleAsync`） | **明細の数量・金額をこのケースで計算して起こし直した**（`100.00 × (1-0.15) × 10 = 850.00`・`50.00 × 0.75 × 2 = 75.00`・`20.00 × 0.95 × 3 = 57.00`。写し元の `1,020.00`・`1,152.00`・`1,186.50` は写し元の別の数量の値で、写さない）。並びは `EV-ORD-301` 手順 3-4「並び順は商品名の昇順」（登録は M・X・A の順で、表示は A・M・X の順になる）。**メインボタンの見える確かめを足す** |
| C-25 | 編集_廃番の既存明細は選択状態で残り他の行の選択肢には無い | EV-ORD-301 手順 3-5, OD-T3, DEC-ORD-41 | 受注 1 件に廃番でない P と廃番の Q の明細 | 編集を開く | 2 行。Q の行の `.line-product` の選択が Q（選択肢に Q を含む。**「（廃番）」の付記の有無は期待にしない**）。P の行の `.line-product` の選択肢に Q が無い | 同じ。付記の有無を期待にしないことを明記（DEC-ORD-41） |
| C-26 | 詳細の編集_編集画面へ遷移する（`OrdTfDetailScreenTests`） | EV-ORD-202 手順 2, SC-ORD-02-B01 | 未出荷の受注 1 件（K・E） | 詳細を開き `#btnEdit` | URL が `/OrdTf/Edit`・`mode=edit`・`id` = 受注 ID。`#orderId` = 受注 ID。`#CustomerID` が受注の顧客 | 同じ。置き場所は `OrdTfDetailScreenTests`（対象の仕様「詳細・一覧に足すケースは作成済みのクラスに」） |
| C-27 | 詳細の編集_表示後に出荷確定されたら遷移せずエラー（`OrdTfDetailScreenTests`） | EV-ORD-202 手順 1, ORD-T4, ERR-BIZ | 未出荷の受注 1 件 | 詳細を開く（`#btnEdit` が活性）→ テストが `ShipOrder` → `#btnEdit` | 詳細のまま（`#orderId` = 受注 ID・編集の `#CustomerID` が無い）。`#messageArea` が「出荷済の受注は編集できません。出荷を取り消してから編集してください。」のエラー 1 行 | 同じ |
| C-28 | 詳細の編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る（`OrdTfDetailScreenTests`） | 規約：同時に当たるメッセージ, EV-ORD-202 手順 1, ORD-T4, ERR-BIZ, DEC-ORD-73 | 未出荷の受注に、存在する商品 A と消した商品 Za の明細 | 詳細を開く（警告が出る）→ `ShipOrder` → `#btnEdit` | 詳細に留まり、行は 2 件：エラー「出荷済の受注は編集できません。出荷を取り消してから編集してください。」が先、続いて警告「商品マスタに無い商品の明細があります。」 | 同じ |
| C-29 | 編集_存在しない受注はERR_NOTFOUNDで一覧へ | EV-ORD-301 手順 3-1, ERR-NOTFOUND, F-4, DEC-ORD-28 | `DeleteOrder` で消した ID | 編集を開く | 一覧が表示される（`#orderList` が見え `#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行 | 同じ |
| C-30 | 編集_出荷済は編集させず詳細へ戻す | EV-ORD-301 手順 3-2, ORD-T4, ERR-BIZ | 出荷日ありの受注 1 件 | 編集を直接開く | 詳細が表示される（`#orderId` = 受注 ID・`#detailList` が見える）。`#messageArea` が「出荷済の受注は編集できません。」のエラー 1 行 | 同じ |

### 4.4 保存（EV-ORD-308）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-31 | 保存_登録に成功すると詳細へ遷移する | EV-ORD-308 手順 3・5・6, SC-ORD-02, DEC-ORD-35 | Ctx | 登録を開く → K・E・S を選ぶ、`#OrderDate` に `2198-03-05`、`#RequiredDate` に `2198-04-01`、`#Freight` に `10`、行 1：P1（単価 `10.00`・割引 `0.15`・数量 2）、`#btnAddLine`、行 2：P2（数量 1）→ `#btnMain1` | 詳細（`/OrdTf/Detail?id=<採番>`）が表示される。`#messageArea` が「受注 ID nnn を保存しました。」（nnn = `#orderId`）の情報 1 行。`#customerName` = K、`#orderDate` = `2198/03/05`、`#shipName` が K の会社名（自動設定）、`#detailList tbody tr` が 2 行、`#freight` = `10.00`。DB：K の受注が 1 件・明細 2 行 | 同じ（日付の入力値の形だけ `yyyy-MM-dd`）。**`#btnMain1` は `form=` 付きのフッタのボタン** |
| C-32 | 保存_登録の後に詳細を再読み込みしても二重登録しない | EV-ORD-308 手順 6, EV-ORD-201 | C-31 の後 | 詳細で `page.ReloadAsync` | K の受注が 1 件のまま。詳細の表示が変わらない | 同じ |
| C-33 | 保存_検証エラーは項目の直下と共通メッセージ領域に出て画面に留まる | EV-ORD-308 手順 1, ERR-VALIDATION, DEC-CMN-04・05, 規約：送信を止めたときは送信の処理を呼ばない | Ctx | 登録を開く → K・E を選び、`#OrderDate` `2198-04-02`、`#RequiredDate` `2198-04-01`（関連チェックの違反）、`#Freight` `-1`、行 1 の商品を空、`#ShipName` に `手入力` → `#btnMain1` | 登録に留まる（`#orderId` =「（登録時に採番）」）。`#FreightError`・`.line-product-error` が空でなく `text-danger`。`#OrderDateError`・`#RequiredDateError` は空。`#messageArea` がエラー（`text-danger`）の 1 行で、文言は空でない（関連チェックの 1 件。DEC-ORD-31：文言は定めない。項目単位の文言を含めない。`MessageRows.ExpectRowsAsync` で確かめる）。入力値（`#ShipName` = `手入力`・`#OrderDate` など）が保持される。DB：K の受注が 0 件。**`#btnMain1` の後、`SubmitGuard.ExpectNoProgressDialogAsync`（3000 ms を過ぎても `#AjaxProgressDialog`・`.dialog-mask` が 0 件）**。続けて `#Freight` を `10`・`#RequiredDate` を `2198-04-10`・行 1 の商品を P1 に直して `#btnMain1` → 詳細が表示され、K の受注が 1 件（サーバで止める作りでも script で止める作りでも通る） | 同じ（メッセージ領域は写し元の ED-10 と同じ `ExpectRowsAsync` の 1 行で確かめる）。**`type="date"` では日付の値が `yyyy-MM-dd` で保持される**（決定 1）。根拠に規約「画面共通」（送信を止めたら呼ばない）を足し、ダイアログの確かめと「直して保存」を足した |
| C-34 | 保存_必須の項目は編集でも検証される | EV-ORD-308 手順 1, VAL-REQUIRED, DEC-ORD-43・48, DEC-CMN-05 | 編集用の受注（明細 1 行：P1・数量 1） | 編集を開く → `#EmployeeID` を空白に変える → 行 1 の `.line-product` を空白に変える → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#EmployeeIDError` と `.line-product-error`（商品が空の行を 1 行に数えるので ORD-T5 でなく `VAL-REQUIRED`）が空でなく `text-danger`。DB：受注の `RowVersion` = 1・担当者が元のまま | **このケース 1 の足すケース**（根拠：DEC-ORD-43・48 は編集の必須も定める。ケース 2 の `保存_検証エラー…` は登録だけ） |
| C-35 | 保存_編集に成功すると詳細へ遷移し最新が出る | EV-ORD-308 手順 4・6, ORD-T4 | 編集用の受注（明細 A・M）、商品 X（`10.00`・在庫 20） | 編集を開く → `#Freight` `9`、`#ShipCity` `Osaka`、M の数量 `5`、A の行を削除、`#btnAddLine` で X を足す（`10.00`・0・数量 1）→ `#btnMain1` | 詳細が表示され `#messageArea` が「受注 ID nnn を保存しました。」の情報 1 行。`#freight` = `9.00`・`#shipCity` = `Osaka`・`#detailList tbody tr` が M・X の 2 行（M の数量 5）。`#shippedDate` が空。DB：`GetOrder` の `RowVersion` = 2 | 同じ |
| C-36 | 保存_他の利用者が更新していたらERR_CONFLICTで最新を再表示する | EV-ORD-308 手順 4-2, ERR-CONFLICT, DEC-ORD-34 | 編集用の受注（明細 1 行） | 編集を開く → `#ShipCity` に `Osaka` → テストが `BumpOrder`（送料 `99.00`）→ `#btnMain1` →（再表示の後）`#ShipCity` に `Kyoto` → `#btnMain1` | 1 回目の後：編集に留まり（`#orderId` = 受注 ID）、`#messageArea` が「他の利用者によって更新されています。最新の内容を読み込み直してください。」のエラー 1 行。`#Freight` = 99・`#ShipCity` が元の値（`Osaka` を捨てる）。DB の `ShipCity` は元のまま。2 回目の後：詳細が表示され、情報「受注 ID nnn を保存しました。」・`#shipCity` = `Kyoto`・`#freight` = `99.00` | 同じ |
| C-37 | 保存_編集で消されていたらERR_NOTFOUNDで一覧へ | EV-ORD-308 手順 1・4-2, ERR-NOTFOUND, F-4, DEC-ORD-28・86 | K の受注 25 件（担当者 E）。`/OrdTf` で K を検索 → 次へ → 先頭行 → 詳細 → `#btnEdit` | 編集画面で入力を変える → テストがその受注を `DeleteOrder` → `#btnMain1` | 一覧が表示される。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。保持された一覧状態：`#CustomerID` = K・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 24 件」・一覧 4 行 | 同じ |

### 4.5 キャンセル（EV-ORD-309）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-38 | キャンセル_編集で変更が無ければ確認なしで詳細へ | EV-ORD-309 手順 1・2, F-3, DEC-ORD-37 | 編集用の受注 | 編集を開く → `#btnCancel` | 確認ダイアログが出ない。詳細（`#orderId` = 受注 ID・`#detailList`）が表示される。`#messageArea` が空 | 同じ |
| C-39 | キャンセル_編集で変更があれば確認し取り消すと何もしない | EV-ORD-309 手順 1, F-3, DEC-ORD-37 | 編集用の受注 | 編集を開く → `#ShipCity` を変える → `#btnCancel` → 取り消す | ダイアログの文言が「入力内容は保存されません。よろしいですか？」の 1 回。編集のまま（`#ShipCity` が変えた値）。DB の受注（`ShipCity`・`RowVersion` = 1）が変わらない | 同じ |
| C-40 | キャンセル_編集で変更があり承認すると詳細へ戻る | EV-ORD-309 手順 1・2・3 | 編集用の受注 | 上のあと、もう一度 `#btnCancel` → 承認 | 詳細が表示される（`#shipCity` が元の値）。DB の受注・`RowVersion` が変わらない | 同じ |
| C-41 | キャンセル_変更を元の値に戻せば確認なしで戻る | EV-ORD-309 手順 1, DEC-ORD-37（読み込み値と違うことが「変更あり」） | 編集用の受注 | 編集を開く → `#ShipCity` を `Osaka` に変えてから元の `Chuo` に戻す → `#btnCancel` | 確認ダイアログが出ない。詳細が表示される | **足すケース**（DEC-ORD-37 は「変更あり」を読み込み値との違いと決めている。ケース 2 は確かめていない） |
| C-42 | キャンセル_登録で変更があり承認すると保持した一覧状態の一覧へ戻る | EV-ORD-309 手順 2, F-2・F-3, DEC-ORD-86 | K の受注 45 件 | `/OrdTf` で K を検索 → 次へ（「2 / 3 ページ」）→ `#btnNew` → `#Freight` に `5` → `#btnCancel` → 承認 | ダイアログの文言が「入力内容は保存されません。よろしいですか？」。一覧が表示され `#CustomerID` = K・`#pageInfo` =「2 / 3 ページ」・先頭行 = i = 25。K の受注が 45 件のまま | 同じ |
| C-43 | キャンセル_登録で変更が無ければ確認なしで一覧へ | EV-ORD-309 手順 1・2 | 受注 1 件 | `/OrdTf` を開き `#btnNew` → `#btnCancel` | 確認ダイアログが出ない。一覧が表示される | 同じ |

### 4.6 日付の入力欄（規約「画面共通」。決定 1：D-1 = `type="date"`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-44 | 編集_日付の入力欄はdate型 | 規約：画面共通（日付の入力項目は `<input type="date">`） | — | `/OrdTf/Edit?mode=new` を開く | `#OrderDate`・`#RequiredDate` の `type` 属性が `date` | 同じ。**ケース 1 の一覧は text のまま**（5 回目の作者判断。D-1） |
| C-45 | 保存_受注日の入力途中は形式の違反として扱い保存しない | 規約：画面共通（入力途中は形式の違反。未入力として扱わない）, VAL-DATE, DEC-CMN-05, DEC-ORD-29・30 | Ctx | 登録を開く → K・E、行 1 に P1 → `#OrderDate` に入力途中の値（`DateInput.TypePartialAsync`）→ `#btnMain1` | 登録に留まる（`#orderId` =「（登録時に採番）」）。`#OrderDateError` が空でなく `text-danger`。`#RequiredDateError` は空。`#messageArea` は空。操作の後も `#OrderDate` の `validity.badInput` が true のまま。**保存の POST が 0 件**（必須の日付は空として送られても必須エラーが出て DB が変わらないので、送信を止めたことを直に確かめる）。DB：K の受注が 0 件 | 同じ |
| C-46 | 保存_要求納期の入力途中は形式の違反として扱い保存しない | 規約：画面共通, VAL-DATE, DEC-ORD-29・30 | Ctx | 登録を開く → K・E、`#OrderDate` に `2198-03-05`、行 1 に P1 → `#RequiredDate` に入力途中の値 → `#btnMain1` | 登録に留まる。`#RequiredDateError` が空でなく `text-danger`。`#OrderDateError` は空。保存の POST が 0 件。K の受注が 0 件（要求納期を未入力として保存していない） | 同じ |
| C-47 | 保存_形式違反で止めても処理中ダイアログは出ない | 規約：送信を止めたときは送信の処理を呼ばない, VAL-DATE, DEC-CMN-05 | Ctx（入力は C-45 のとおり） | 入力途中の値で `#btnMain1` →（`SubmitGuard.ExpectNoProgressDialogAsync`） | 3000 ms を過ぎても `#AjaxProgressDialog`・`.dialog-mask` が 0 件。`#OrderDateError` が空でない | 同じ。**ケース 1 は `onsubmit` で「日付の検査 → `Fx_OnSubmit`」の順にする**（先に `Fx_OnSubmit` を呼ぶと、送信済みの印とダイアログが残る） |
| C-48 | 保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する | 規約：送信を止めたときは呼ばない（送信済みの印を残さない）, VAL-DATE, DEC-ORD-30, EV-ORD-308 | Ctx | 登録の入力まで行い、`#OrderDate` に入力途中の値 → `#btnMain1`（止まる。`ExpectNoProgressDialogAsync`）→ `#OrderDate` に `2198-03-05` → `#btnMain1`（POST を記録し直す） | 止めた後：ダイアログとマスクが 0 件。直した後：POST が 1 件。詳細が出て `#orderId` が採番され、情報「受注 ID n を保存しました。」の 1 行。K の受注が 1 件 | 同じ |

### 4.7 二重送信の防止（規約「画面共通」・スキル `opentouryo-layer-p-mvc`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-49 | 保存_正しい入力は送信され処理中ダイアログが出る（TestCase：`登録`／`編集`） | 規約：送信を止めないときは送信の処理を呼ぶ（二重送信の防止を外さない）, EV-ORD-308 | 登録：Ctx と入力。編集：編集用の受注（`#Freight` を 9 に変える） | `HoldAndCountPostsAsync(3500)` → `WatchProgressDialogAsync` → `#btnMain1` を `NoWaitAfter = true` で 1 回押す → `ExpectProgressDialogAsync` | 応答を待つ間に `#AjaxProgressDialog` が足される（4000 ms 以内）。応答の後、詳細が出て情報「受注 ID n を保存しました。」の 1 行（`登録`：K の受注が 1 件。`編集`：n = 受注 ID・`#freight` = `9.00`） | 同じ。**ケース 1 は `form="OrdTfEditForm"` の外にあるボタンを押す**（フッタ） |
| C-50 | 保存_送信中の2回目の送信は止める（TestCase：`登録`／`編集`） | スキル opentouryo-layer-p-mvc：多重クリックの抑止（2 回目の `Fx_OnSubmit` が `false`）, EV-ORD-308 | 同上 | `HoldAndCountPostsAsync(3500)` の後、`#btnMain1` を `ClickTwiceWhileSendingAsync` で 2 回 | 応答の後、詳細が出て情報の 1 行（編集：n = 受注 ID）。**route を通った POST の件数 = 1**。登録：K の受注が 1 件。編集：`GetOrder(o).RowVersion` = 2 | 同じ |

### 4.8 商品マスタに無い明細・在庫超過の警告（DEC-ORD-24・44・73・75・76・82・83）

共通の前提：**Za・Zb を先に作る**（ID は名前のある商品より小さく、Za < Zb）。名前のある商品が複数なら M を A より先に作る（ID の順と名前の順を逆にする）。受注は K・E。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-51 | 編集_商品マスタに無い明細は選択状態で残り付記し警告を出す | EV-ORD-301 手順 3-4・3-5, DEC-ORD-76・73・75・24 | 受注（送料 `5.00`）：A（在庫 20・`10.00`・数量 2）・消した Za（`100.00`・数量 1）・Zb（`20.00`・数量 3）。A・Zb・Za の順に登録 | 編集を開く | 3 行で A・Za・Zb の順。Za の行：`.line-product` の選択が Za の ID・その `option` のテキストが `（商品マスタに無い：ID n）`・`.line-stock` が空・`.line-unitprice` = `100`。A の行の選択肢に Za・Zb が無い。`#subtotal` = `180.00`・`#total` = `185.00`。`#messageArea` が「商品マスタに無い商品の明細があります。」の警告 1 行。`#btnMain1` が活性 | 同じ |
| C-52 | 編集_商品マスタに無い明細の数量を変えて保存できる | EV-ORD-308 手順 4-3, VAL-EXISTS, DEC-ORD-76・82 | 受注：A・Za の 2 行 | 編集を開く → Za の `.line-quantity` を `5` → `#btnMain1` | 詳細が表示される。Za の数量のセルが `5`。数量を `5` に変えた後、保存の前に `#messageArea` が「在庫数を超えています。」を含まない。DB：`GetDetails` の Za：Quantity = 5・RowVersion = 2。**保存の後の `#messageArea` は、このケースでは期待にしない**（完了メッセージと警告の重なりは C-68 で確かめる） | 同じ |
| C-53 | 編集_商品マスタに無い明細の行を削除して保存できる | EV-ORD-305, EV-ORD-308 手順 4-3, DEC-ORD-76・82 (b) | 同上 | 編集を開く → Za の行の `.line-remove` → `#subtotal` が A だけになるのを待つ → `#messageArea` が空 → `#btnMain1` | 詳細が表示される。1 行（A）。DB：`GetDetails` が A の 1 行 | 同じ |
| C-54 | 編集_商品マスタに無い明細の行を存在する商品に付け替えて保存できる | EV-ORD-306, EV-ORD-308 手順 4-3, DEC-ORD-76・82 (b) | 同上と存在する商品 N（`15.00`・在庫 20） | 編集を開く → Za の行で N を選ぶ → `#messageArea` が空 → `#btnMain1` | 詳細が表示される。2 行で N の行がある（Za が無い）。DB：`GetDetails` が A・N | 同じ |
| C-55 | 編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る | DEC-ORD-83, DEC-ORD-82 (b), DEC-ORD-76, EV-ORD-301 手順 3-5 | 受注：A（在庫 20・`10.00`・数量 2）・Za（`100.00`・割引 0・数量 3）。存在する商品 N（`15.00`・在庫 20） | 編集を開く → Za の行（行 2）を N に変える（`.line-stock` が `20`・`.line-unitprice` が `15`〔`NumRe(15m)` で比べる〕になるのを待つ）→ **以後の要求を記録して**、同じ行で「（商品マスタに無い：ID n）」を選び直す | 編集に留まる（`#orderId` = 受注 ID・`#orderList` が無い）。**商品の情報を取りに行かない**（`/OrdTf/ProductInfo` への要求が 0 件）。その行：`.line-product` の選択が Za の ID・`.line-unitprice` = `15`（今の入力のまま）・`.line-discount` = 0・`.line-quantity` = `3`・`.line-stock` が空。`#messageArea` が「商品マスタに無い商品の明細があります。」の警告 1 行 | 同じ |
| C-56 | 編集_付け替えた行を商品マスタに無い商品に選び直した後も保存できる | DEC-ORD-83, DEC-ORD-76, EV-ORD-308 手順 4-3 | 同上 | 編集を開く → Za の行を N に → Za を選び直す → `.line-unitprice` `12.50`・`.line-quantity` `4` → `#btnMain1` | 詳細が表示される。2 行（A・Za）。DB：`GetDetails` の Za：UnitPrice = 12.50・Quantity = 4・RowVersion = 2。N の明細は無い。保存の後の `#messageArea` は、このケースでは期待にしない（重なりは C-68 で確かめる） | 同じ |
| C-57 | 編集_商品マスタに無い行が残る間は警告を消さず無くなったら消す（TestCase：行の削除／商品の付け替え） | DEC-ORD-73, DEC-ORD-82 (b) | 受注：A（在庫 20・数量 2）・Za・Zb（数量 1・1）。存在する商品 N・N2（在庫 20。在庫超過と重ならない） | 編集を開く → 「行の削除」：Za の `.line-remove` → Zb の `.line-remove`。「付け替え」：Za を N に → Zb を N2 に | 1 つ目の後：警告「商品マスタに無い商品の明細があります。」が**残る**。2 つ目の後：**消える**（`#messageArea` が空） | 同じ |
| C-58 | 在庫超過_超える行が残る間は警告を消さない_数量の変更 | DEC-ORD-44 | 商品 P1・P2（在庫 5） | 登録 → 行 1 に P1・数量 `6`、`#btnAddLine`、行 2 に P2・数量 `6` → 行 1 の数量を `5` → 行 2 の数量を `5` | 行 1 の後：「在庫数を超えています。」の警告が**残る**。行 2 の後：**消える**（空） | 同じ |
| C-59 | 在庫超過_超える行が残る間は警告を消さない_商品の選択 | DEC-ORD-44 | 商品 P1・P2（在庫 5）・P3・P4（在庫 100） | 行 1 に P1・数量 `6`、行 2 に P2・数量 `6` → 行 1 を P3 に → 行 2 を P4 に | 行 1 の後：**残る**。行 2 の後：**消える** | 同じ |
| C-60 | 在庫超過_超える行が残る間は警告を消さない_行の削除 | DEC-ORD-44 | 商品 P1・P2・P3（在庫 5） | 行 1 に P1・`6`、行 2 に P2・`6`、行 3 に P3・`1` → 行 1 の `.line-remove` → 先頭になった P2 の行の `.line-remove` | 行 1 の後：**残る**（P2 が超える）。P2 の後：**消える** | 同じ |
| C-61 | 在庫超過_編集の読み込みで既存の明細が超えていれば警告を出す | DEC-ORD-44, EV-ORD-301 手順 3-4 | 受注：A（在庫 5・数量 6）・M（在庫 100・数量 1） | 編集を開く | `#messageArea` が「在庫数を超えています。」の警告 1 行 | 同じ |
| C-62 | 在庫超過_在庫が空の行は超える行に数えない | DEC-ORD-44 | 受注：在庫 NULL の X（数量 99）・M（在庫 100・数量 1） | 編集を開く | `#messageArea` が空。X の行の `.line-stock` が空 | 同じ |

### 4.9 同時に当たるメッセージ（規約「画面共通」の「同時に当たるメッセージ」・DEC-CMN-04・DEC-ORD-44・73・82・84）

`MessageRows.ExpectRowsAsync` で行ごとに確かめる（順を問わない組は「順は問わない」と書く）。

| # | ケース | 根拠 | 前提・操作 | 期待（編集・登録の `#messageArea`） | 写し元との違い |
| --- | --- | --- | --- | --- | --- |
| C-63 | 商品選択_重複のエラーと在庫超過の警告が両方出る | DEC-ORD-84, OD-T1, EV-ORD-306, DEC-ORD-44 | 登録。在庫 5 の商品 P・数量 `6`（警告）→ `#btnAddLine` → 追加した行で P（重複） | 重複の直後：2 件、**エラー「この商品は既に明細に存在します。数量を変更してください。」が先**、続いて警告「在庫数を超えています。」（警告は 1 行）。追加した行の商品は空に戻る。**この後のエラーの行の残り方は期待にしない**（DEC-ORD-84） | 同じ |
| C-64 | 商品選択_重複のエラーと商品マスタに無い明細の警告が両方出る | DEC-ORD-84, OD-T1, DEC-ORD-73・82 (b) | 受注：A（在庫 20・数量 2）・Za。編集を開く → `#btnAddLine` → 追加した行で A（重複） | 直後：2 件、エラー（重複）が先、続いて警告「商品マスタに無い商品の明細があります。」（1 行）。後の操作は期待にしない | 同じ |
| C-65 | 警告_在庫超過と商品マスタに無い明細が両方出る_読み込みと解消 | 規約：同時に当たるメッセージ, DEC-ORD-44・73・76・82 (b)・(c)（読み込みの 2 件は順を問わない） | 受注：A（在庫 20・数量 21）・Za。編集を開く → A の数量を 20 → Za の行を削除 | 読み込み：2 件の警告（「在庫数を超えています。」「商品マスタに無い商品の明細があります。」。順は問わない）。数量 20 の後：後者だけ。Za 削除の後：0 件 | 同じ |
| C-66 | 警告_行の削除と数量の変更で警告の行だけが増減する | 規約：同時に当たるメッセージ（script はその行だけを足し引きする）, DEC-ORD-44・73・76・82 (b) | 受注：A（在庫 20・数量 2）・Za。編集を開く → A を 21 → Za の行を削除 → A を 20 | 読み込み：「商品マスタに無い…」だけ。21：2 件（警告 2）。Za の削除：「在庫数を超えています。」だけ。20：0 件 | 同じ |
| C-67 | 保存_ERR_CONFLICTの後の編集に警告も出る | 規約：同時に当たるメッセージ（サーバの行は消さない）, ERR-CONFLICT, DEC-ORD-34・44・73・76 | 受注：A（在庫 20・数量 21）・Za。編集を開く → `BumpOrder` → `#btnMain1`。続けて A の数量を 20 → Za の行を削除 | 読み直し：3 件、**エラー「他の利用者によって更新されています。最新の内容を読み込み直してください。」が先**、続いて警告 2 件（順は問わない）。20 の後：エラーと「商品マスタに無い…」の警告（サーバのエラーの行は消えない）。Za の削除の後：エラー 1 件（消えない） | 同じ |
| C-68 | 保存_完了の情報と商品マスタに無い明細の警告が両方出る | 規約：同時に当たるメッセージ（重なりの並びは規約で決める。DEC-ORD-82 (a) は定めない）, DEC-ORD-35・73, EV-ORD-308 手順 6 | 受注：A・Za。編集を開く → Za の数量を変える → `#btnMain1` | 詳細へ遷移し 2 件：**警告「商品マスタに無い商品の明細があります。」が先**、続いて情報「受注 ID n を保存しました。」 | 同じ |
| C-69 | 編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る_編集を直接開く | 規約：同時に当たるメッセージ, ORD-T4, ERR-BIZ, EV-ORD-301 手順 3-2, DEC-ORD-73 | 出荷日ありの受注（商品マスタに無い明細あり）を `/OrdTf/Edit?mode=edit&id=n` で直接開く | 詳細へ戻り 2 件：エラー「出荷済の受注は編集できません。」が先、続いて警告 | 同じ |
| C-70 | 保存_検証エラーが複数なら1行ずつ出る | EV-ORD-308 手順 1, ERR-VALIDATION, ORD-T3, OD-T3, DEC-CMN-04, DEC-ORD-31, DEC-ORD-89 | 登録を開く。K・E、`#OrderDate` `2198-04-02`・`#RequiredDate` `2198-04-01`、在庫のある商品 P を 1 行。**保存の前に**テストが `SetDiscontinued(P)` → `#btnMain1` | 登録に留まり（`#orderId` =「（登録時に採番）」・顧客・担当者・受注日・要求納期が保持される。**廃番にした P の選択は残る**〔DEC-ORD-89〕：再描画の後、選択された `option` の value が P の ID の行があり、その行の選択肢に P がある）、2 件のエラー：一方「廃番商品は指定できません。」、他方は空でない別の文言（DEC-ORD-31。文言は定めない）。1 行にまとめない。K の受注が 0 件 | 同じ |
| C-71 | 保存_検証エラーの再描画に在庫超過の警告も出る | 規約：同時に当たるメッセージ（script はその行だけを足し引きする・サーバの行は消さない）, ERR-VALIDATION, DEC-CMN-04, DEC-ORD-44 | 登録。K・E、`#OrderDate` `2198-04-02`・`#RequiredDate` `2198-04-01`、在庫 5 の商品 P・数量 `6` → `#btnMain1` →（続けて）数量を `5` | 登録に留まり 2 件：**エラー（空でない文言）が先**、続いて警告「在庫数を超えています。」。`5` に直した後：エラー 1 件だけ | 同じ。**サーバの描き直しの後に script が警告を再判定する**（描き直しの行の扱いはケース 1 の実装の決定） |

### 4.10 出力のエンコード（対象の仕様「画面の出力」。決定 2：D-2 = 作る）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| C-72 | 編集_DBの文字列と入力の文字列はエンコードして出す | **仕様の ID は無い**（対象の仕様「画面の出力」〔OrdTfEditCase13。このリポジトリの文書〕と QUALITY.md 4 節〔Web のセキュリティ〕。決定 2） | 顧客 K（電話 `<b>1</b>`・住所 `<i>A&amp;B</i>`・市 `C<u>1</u>`）。受注（K・E・S。`ShipName` に `<s>x</s>&amp;`） | 編集を開く（`ShipName` の値）→ `#CustomerID` で K を選び直す（`#customerPhone`・`#customerAddress`）→ `#ShipCity` に `<em>y</em>` を入れて `#Freight` に `-1`、`#btnMain1`（検証エラーの描き直し） | `#ShipName` の値 = `<s>x</s>&amp;`（そのままの文字）。`#customerPhone` のテキスト = `<b>1</b>`。`#customerAddress` のテキストが `<i>A&amp;B</i>`・`C<u>1</u>` を含む。描き直しの後の `#ShipCity` の値 = `<em>y</em>`。**値を出す要素の中にタグの要素が 0 件**（`#customerPhone b`・`#customerAddress i`・`#customerAddress u`・`#ShipCity` の親の要素の中の `em` が 0 件・`#ShipCityError em` が 0 件。`#ShipName`・`#ShipCity` の値はそのまま比べる） |

### 4.11 レビューで足したケース（1 往復目）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-73 | 詳細の編集_消された受注は一覧へ（`OrdTfDetailScreenTests`） | EV-ORD-202（PRE-EXIST）, EV-ORD-301 手順 3-1, 画面遷移 F-4, DEC-ORD-28, ERR-NOTFOUND | K の受注 25 件（担当者 E） | `/OrdTf` で K を検索 → 次へ → 行から詳細 → テストが `DeleteOrder` → `#btnEdit` | 一覧が表示される（`#orderList` が見え `#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。保持した一覧状態：`#CustomerID` = K・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 24 件」 | 足すケース（ケース 2 に無い。`#btnEdit` の経路は C-29 〔編集の URL を直接開く〕と別のコードを通る） |
| C-74 | 保存_編集中に出荷確定された後の保存は受注を書き換えない | ORD-T4, EV-ORD-308 手順 4-2, ERR-CONFLICT, DEC-ORD-34 | 編集用の受注（未出荷。明細 1 行：P1・数量 1） | 編集を開く → `#ShipCity` に `Osaka` → テストが `ShipOrder` → `#btnMain1` | DB の状態だけ（メッセージ領域と、どの画面に留まるかは D-3 で決まるので、C-74b に移した）：`ShipCity` = `Chuo`・`ShippedDate` が `ShipOrder` の値・`RowVersion` が `ShipOrder` の後の値のまま（書き換わっていない）。保存の後の画面・メッセージは確かめない。**待ち方：`#btnMain1` は、保存の POST の応答を待って押す**（`page.RunAndWaitForResponseAsync` で、method が POST で URL が `/OrdTf/` の応答〔302 でよい〕を待つ。または `page.RunAndWaitForNavigationAsync`〔押した後の `WaitForURLAsync` でもよい〕で、移り終わるのを待つ。**`WaitForLoadStateAsync` は使わない**：押した直後はまだ前のページが読み込み済みの状態で、移る前にすぐ戻る）。**応答の後に `GetOrder` で DB を読む**（応答の前に読むと保存の処理より前で、必ず `Chuo` になり通ってしまう） | 足すケース（B層 `UOC_OrdTfSave` は RowVersion の一致だけを見る）。**今すぐ作る** |
| C-74b | 保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す | DEC-ORD-87, ORD-T4, ERR-CONFLICT, EV-ORD-301 手順 3-2, EV-ORD-308 手順 4-2, 規約：同時に当たるメッセージ | 編集用の受注（未出荷。明細 1 行） | C-74 と同じ操作（編集を開く → `#ShipCity` に `Osaka` → `ShipOrder` → `#btnMain1`。POST の応答を待つ） | 受注詳細（`#orderId` = 受注 ID・`#detailList` が見える。編集の `#CustomerID` が無い）。`#messageArea` がエラーの 2 行：「他の利用者によって更新されています。最新の内容を読み込み直してください。」と「出荷済の受注は編集できません。」（順は問わない。`ExpectRowsAsync`）。DB：C-74 と同じ（`ShipCity` = `Chuo`・`RowVersion` が `ShipOrder` の後の値のまま） | 足すケース（DEC-ORD-87 で決まった。ケース 2 には無い） |
| C-75 | 保存_受注日の5桁の年は形式の違反として扱い保存しない | 規約：画面共通, VAL-DATE, DEC-ORD-29, DEC-CMN-05 | Ctx | 登録の入力を済ませ、`#OrderDate` に 5 桁の年（ケース 2 の一覧 `検索_5桁の年の日付は形式の違反として扱う` と同じ入れ方。キー入力で年の欄に `12345`・月日 `01`・`02`。`value` が `yyyy-MM-dd` に合わないことを前提にする）→ `#btnMain1` →（`SubmitGuard.ExpectNoProgressDialogAsync`） | 登録に留まる。`#OrderDateError` が空でなく `text-danger`。K の受注が 0 件。3000 ms の後に `#AjaxProgressDialog`・`.dialog-mask` が 0 件。**Playwright で作れない場合は作らず、5 章 5-8 に理由を書く**（段 2 で確かめる） | 足すケース（5 桁は入力途中でなく `badInput` の検査で止まらない。利用者に何も出ずに保存できなくなる経路を塞ぐ） |
| C-76 | 保存_編集で足した行の商品が廃番になっても再描画でその行の選択を残す | DEC-ORD-89, ERR-VALIDATION, OD-T3, EV-ORD-308 手順 1・4-3 | 編集用の受注（明細 A 1 行）。商品 P（廃番でない。在庫 100） | 編集を開く → `#btnAddLine` → 2 行目の `.line-product` で P を選ぶ（数量 1）→ テストが `SetDiscontinued(P)` → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#messageArea` が「廃番商品は指定できません。」のエラー 1 行（`ExpectRowsAsync`）。**行は位置でなく選択で探す**（描き直しの後の並びは仕様に無い）：`#lineList tbody tr` が 2 行。選択された `option` の value が P の ID の行が 1 行あり、その行の選択肢に P がある。選択が A の行の選択肢に P が無い（その行の選択肢だけに足す）。DB：明細は A の 1 行・受注の `RowVersion` = 1 | 足すケース（DEC-ORD-89 は編集で足した行・商品を替えた行にも当たる） |
| C-77 | 編集_明細が0件の受注は空行を1行出す | DEC-ORD-90, DEC-CMN-02, ORD-T5, DEC-ORD-43, EV-ORD-301 手順 3-4, SC-ORD-03-I16 | 編集用の受注（送料 `5.00`。明細を入れない） | 編集を開く → そのまま `#btnMain1` | 開いた後：`#lineList tbody tr` が 1 行（`.line-product` が空・`.line-discount` = 0・`.line-quantity` = 1・`.line-remove` が非活性）。`#subtotal` = `0.00`・`#total` = `5.00`。`#btnMain1` が活性。保存の後：編集に留まる（`#orderId` = 受注 ID）。`.line-product-error` が空でなく `text-danger`（空の行は必須の検証で止まる。DEC-ORD-43）。DB：受注の `RowVersion` = 1・明細 0 行 | 足すケース（B層は変えないので、B層のテストは足さない） |
| C-78 | 保存_編集で商品を替えた行の商品が廃番になっても再描画でその行の選択を残す | DEC-ORD-89, ERR-VALIDATION, OD-T3, EV-ORD-308 手順 1・4-3, DEC-ORD-49 | 編集用の受注（明細 A・B の 2 行。A・B は廃番でない商品。在庫 100。**商品名は A =「EditTf A」・B =「EditTf B」**で、開いたときの 1 行目が A になる〔EV-ORD-301 手順 3-4：商品名の昇順〕）。商品 P（廃番でない。在庫 100） | 編集を開く → 1 行目（A の行）の `.line-product` を P に替える（数量はそのまま）→ テストが `SetDiscontinued(P)` → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#messageArea` が「廃番商品は指定できません。」のエラー 1 行（`ExpectRowsAsync`）。**行は位置でなく選択で探す**（描き直しの後の並びは仕様に無い）：`#lineList tbody tr` が 2 行。選択された `option` の value が P の ID の行が 1 行あり、その行の選択肢に P がある。もう一方の行は選択が B で、その行の選択肢に P が無い（その行の選択肢だけに足す。P の選択が失われる作りは、P を選んだ行が 0 行になり落ちる）。DB：明細は A・B のまま・受注の `RowVersion` = 1 | 足すケース（DEC-ORD-89 の「商品を替えた行」。読み込み時の商品 ID〔A〕を持ったまま送られる経路で、C-76 の足した行とは別） |

## 5. 作らないケースと理由

| # | 内容 | 理由 |
| --- | --- | --- |
| 5-1 | B層で確かめる検証の全項目・金額の丸めのパターン・DEC-ORD-01（送料の空欄）・36（空の出荷先が NULL）・42（単価 NULL の初期値）・空白だけの日付・文字数の上限 | B層（`OrdTfBusinessTests`）で確かめ済み。E2E は画面の振る舞いだけ |
| 5-2 | DEC-ORD-38（数値の上限・小数の桁）・47（1753/01/01 より前） | 定めない／サンプルの操作で起こりにくい（決定記録の決定のとおり）。期待にしない |
| 5-3 | CSRF（トークン無しの POST を拒否する） | E2E で作るには画面を通さない POST が要る。QUALITY.md 4 節のレビューの観点（段 3・4 のレビュー役が `[ValidateAntiForgeryToken]` を確かめる） |
| 5-4 | 編集モードの URL に `id` が無い・数値でない | 画面の操作からは起こらない（DEC-ORD-21 は詳細の URL。登録・編集に決定記録が無い）。期待にしない |
| 5-5 | `EV-ORD-108`・`204`・`205` と `SC-ORD-04`・`05` | 範囲外（対象の仕様） |
| 5-6 | 利用者の入力の長さ上限の画面表示（`maxlength`） | 仕様に画面の振る舞いの記述が無い（B層の `VAL-LENGTH` が確かめる）。期待にしない |
| 5-7 | `ERR-DB`・`PRE-DB`・システム エラー | DEC-CMN-07 で定めない（基盤のエラー画面。期待にしない） |
| 5-8 | C-75 が Playwright で作れない場合 | 段 2 で確かめ、作れなければここに理由を書く（今は「作る」） |

## 6. 仕様の決定（答え済み。決めた者：代行（a8772828-a0e0-485e-986e-b14dbaee1177・claude-opus-5-5）。依頼 047。判断はすべて推奨どおり。記録：[決定のレポート](./test3-testfirst-OrdTfEditCase13-decisions.md)の決定 1〜6）

| 決定 | 問い | 答え | 記録先 | 影響したケース |
| --- | --- | --- | --- | --- |
| D-1（決定 1） | ケース 1 の登録・編集の日付の入力欄の型 | 1：`type="date"`（規約「画面共通」の適用。根拠はレポートの決定 1 と規約） | 規約の適用（決定のレポート） | C-1・C-24・C-31・C-33・C-44〜C-48・C-75（保留を外した） |
| D-2（決定 2） | 出力のエンコードを確かめる E2E（C-72）の根拠 | 1：C-72 を作る。根拠は対象の仕様「画面の出力」と QUALITY.md 4 節。**仕様の ID が無いことを根拠の欄にそのまま書く** | 規約の適用（決定のレポート） | C-72（根拠の欄に書いた） |
| D-3（決定 3） | 編集中に他の利用者が出荷を確定した後の保存 | 2b：受注詳細〔照会〕へ戻し、共通メッセージ領域に ERR-CONFLICT のエラーと「出荷済の受注は編集できません。」のエラーの 2 行（順は問わない） | **DEC-ORD-87** | C-74b（期待を 1 つにした）。C-74 は DB の状態だけで変わらない |
| D-4（決定 4） | 単価・割引率の列見出しに「＊」を付けるか | 1：付ける | **DEC-ORD-88** | C-1 |
| D-5（決定 5） | 保存の検証エラーで描き直すとき、廃番になった商品の選択 | 1：その行の選択を残し、その行の選択肢だけに廃番の商品を足す（保存はそのまま廃番の検証で止まる）。登録の行・編集で足した行・商品を替えた行に当たる | **DEC-ORD-89** | C-70（期待を決めた）・C-76（編集で足した行）・C-78（編集で商品を替えた行） |
| D-6（決定 6） | 明細が 0 件の受注を編集で開いたときの明細入力表 | 2：空行を 1 行（登録の初期表示と同じ）。小計 0.00・合計は送料だけ。B層を変えないなら B層のテストは足さない | **DEC-ORD-90** | C-77（足した） |

## 7. 実装の決定（作り方だけが変わる。テストは見えるふるまいだけを見る）

- 受注詳細の `#btnEdit`（EV-ORD-202）の仕組み（GET の中継・POST・Ajax の確かめ）。`CanEdit` の判定は B層 `OrdTfDetail` を使う。
- サーバの描き直し（検証エラー・ERR-CONFLICT）の後の「出荷先を手入力しているか」の持ち方（hidden か Session か）と、描き直した後の警告の再判定の位置。
- 画面内の再計算・行の追加削除・顧客選択・商品選択を画面内の script と Ajax のどちらで行うか（テストは `Expect` で待つ）。
- `type="date"` のとき、フォームの `onsubmit` で「日付の検査 → `Fx_OnSubmit()`」の順にする。検査で止めたら `false` を返し `Fx_OnSubmit` は呼ばない。止めないなら必ず呼ぶ。
- ビューの文字列は `@Html.Encode` 相当（Razor の既定）で出し、`@Html.Raw` を使わない。ビューは UTF-8 BOM 付き（書き直すたびに確認）。`aspnet_compiler` で検証する。
- `DateInput.cs` と `TestData` の補助は、ケース 2 の同名のものの写しを net48 の書き方に合わせて足す。
- `ExpectBeforeAsync` は `OrdTfDetailScreenTests` の private のメソッドなので、`OrdTfEditScreenTests` にも同じものを足す（C-1 の配置の確かめ）。
- 計画：`docs/plan/test3-testfirst-OrdTfEditCase13-mvc.md`。

## 8. 段 2 の確かめ方（予定）

- 流す前と後に `scripts/db-counts.ps1`（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。違えば止まって報告。
- E2E は `OrdTfEditScreenTests`（C-1〜C-78。C-26〜C-28・C-73 は `OrdTfDetailScreenTests`。決定待ちのケースは無い）を流す。Red は `Expect` の失敗（要素が無い）。実装前に、既存の `OrdTfDetailScreenTests`・`OrdTfScreenTests` が合格のままであること（期待値の変更が無いこと）も確かめる。
- 最初から通るケースがあれば、実装の該当箇所を一時的に壊して落ちることを確かめる（戻したファイルは更新時刻を今にしてから流す）。
- 全件の流しでは、時間・結果・揺れの有無・ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet`）との重なりを 0 件でも報告する。

## 9. 仕様の更新への追随（NorthwindDbSampleSpec@de77dfc → @80dbe49。TESTING.md 4 節）

- **差分**：de77dfc から 80dbe49 へ、`LLD/Decisions/Orders.md` に DEC-ORD-87〜90 を足しただけ（本文の変更は無い。決定記録の本文は読んで合わせた）。規約（cmn-framework.md）の変更は無い（D-1・D-2 は規約の適用の決定）。
- **足したケース**：C-76（編集で足した行の廃番。DEC-ORD-89）・C-78（編集で商品を替えた行の廃番。DEC-ORD-89）・C-77（明細 0 件の編集。DEC-ORD-90）。
- **変えたケース**：
  - C-1：単価・割引率の列見出しの「＊」を期待に足した（DEC-ORD-88）。
  - C-70：廃番にした商品の選択が残ることを期待に決めた（DEC-ORD-89）。
  - C-74b：D-3 の答えごとの段落を消し、期待を 1 つにした（受注詳細・エラー 2 行。DEC-ORD-87）。C-74 は題名を「…書き換えない」にしただけ（期待は DB の状態のまま）。
  - C-72：根拠の欄に「仕様の ID は無い」を書いた。
  - 保留の書き方を外したもの：C-1・C-24・C-31・C-33・C-44〜C-48・C-75（D-1）。
- **期待値の変更**：無い。承認済みのケースの期待を変えた・消したものは無い（C-70・C-74b は、決定待ちで期待にしていなかった部分を足した。C-1 は足した。C-74 の題名は期待でなく名前の変更で、まだテストが無い）。
- **段 2 の見込み（HEAD の実装で確かめる。見込みで書かない）**：ケース 1 には `Edit` のアクション・ビューが無く、`/OrdTf/Edit` は 404 なので、C-1〜C-78 はどれも要素が無く `Expect` で落ちる見込み（最初から通るケースは無い見込み）。C-26〜C-28・C-73 は `#btnEdit` に動きが無く落ちる見込み。**C-74・C-77 の保存の後の確かめは、編集画面が開けないので、開いた後の最初の `Expect` で落ちる**（POST の応答を待つ操作の手前で落とす）。段 2 で実際に流して、落ち方（`But was:` など）を書く。最初から通るものがあれば、実装の該当箇所を 1 か所ずつ壊して確かめる。
