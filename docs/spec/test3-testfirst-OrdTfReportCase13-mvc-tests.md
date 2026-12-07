# テスト仕様：受注帳票プレビュー・ケース 1 OrdTfReportCase13（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@1ef3ca8（ブランチ proxy/ord-management。最初に起こしたのは b8559cf で、b8559cf → 1ef3ca8 の差分は決定記録 `LLD/Decisions/Orders.md` の DEC-ORD-96・97 の追加と `LLD/Decisions.md` の件数だけ〔本文は変わらない〕。DEC-ORD-96・97 は、この文書の 5 章で上げた D-1・D-2 の答え。本文 `HLD/Common.md`・`HLD/UI_FlowList.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-01〜97〕・`LLD/Decisions/Common.md`〔DEC-CMN-01〜15〕を合わせて読んだ。食い違うときは決定記録が正。全件の題と対象を読み、帳票・その呼び出し元（詳細の `B04`・`B05`）・帳票とほかの画面の行き来に当たるものは決定の全文を読んだ。2 章に 1 件ずつ当たるか・当たらないかを書いた。`LLD/ImplementationNotes*`〔実装の記録〕はテストの根拠にしないので、期待に使っていない）
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」（VerifyCaTddForOT@a677220。`cmn-framework.md` の最後の変更は 01321ee）、`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfReportCase13.md`（対象の仕様）、`docs/plan/cmn-testfirst.md` の「B層を共用する構成」
前の回のテスト仕様：[受注一覧（ケース1）](./test3-testfirst-OrdTf-mvc-tests.md)・[受注詳細（ケース1）](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)・[受注詳細（登録・編集）（ケース1）](./test3-testfirst-OrdTfEditCase13-mvc-tests.md)・[出荷ダイアログ（ケース1）](./test3-testfirst-OrdTfShipCase13-mvc-tests.md)・[メッセージの重なり（ケース1）](./test3-testfirst-OrdTfMessagesCase13-mvc-tests.md)・[詳細へ運んだエラーの片付け（ケース1）](./test3-testfirst-OrdTfMsgCarry-mvc-tests.md)（承認・実装済み。**この文書はその上に足す**。書いていないケースは変えない）。
形の参考：ケース 2 の [帳票](./test3-testfirst-OrdTfReport-mvc-core-tests.md) と、その後に帳票を直した回の [直し](./test3-testfirst-OrdTfRevise-mvc-core-tests.md)・[メッセージの重なり](./test3-testfirst-OrdTfMessages-mvc-core-tests.md)・[宛先の連結の追随](./test3-testfirst-OrdTfEditFollowup-mvc-core-tests.md)（**形の参考だけ。期待は仕様（本文と決定記録）と規約から起こした**。写したケースは、2.2 の表で 1 件ずつ突き合わせた。**実装のファイル `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfReportScreenTests.cs` は、写し元の突き合わせのために読んだ**）。決定のレポート：[test3-testfirst-OrdTfReportCase13-decisions.md](./test3-testfirst-OrdTfReportCase13-decisions.md)（司令役が書く）

対象：`SC-ORD-05`（`I01`〜`I14`、`B01`・`B02`）、`SC-ORD-02` の `B04`・`B05`、`EV-ORD-501`〜`504`、`EV-ORD-204`、帳票と詳細・一覧の行き来（画面遷移 F-2・F-4、「一覧状態の保持」、共通メッセージ領域の古いメッセージ）。
範囲外は対象の仕様のとおり（ほかのモジュールの帳票、ブラウザの印刷のダイアログそのものの操作、ケース 2・3、Windows Forms、`_Layout.cshtml`・共通の JS・CSS の変更。21・22 回目の要レビューと、ケース 3 の一覧のクラスの揺れ）。**B層・SQL・`Shared\` は変えない**（`OrdTfReport` は `Shared\Business\OrdTfBusiness.cs` に作成済みで、`DEC-ORD-65`〜`75` まで追随済み。B層のテストは `Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` の `OrdTfReport_*`）。

> **この回の根拠の ID**：`EV-ORD-204`・`501`〜`504`・`202`・`201`・`206`・`101`（手順 3・7）、`SC-ORD-05-I01`〜`I14`・`B01`・`B02`、`SC-ORD-02-B04`・`B05`、画面遷移 F-2・F-4、`EMP-T1`、`ERR-NOTFOUND`、共通仕様 3・4・7 節、決定記録（`DEC-ORD-02`・`17`・`19`・`20`・`64`〜`70`・`73`〜`75`・`96`・`97`、`DEC-CMN-01`〜`03`）、規約（「画面共通」のメインボタン・サーバの機能トランザクションを起動しないボタン〔印刷〕・同時に当たるメッセージ）。規約を根拠にするケースは、根拠の列に「規約：…」と書く。
> **決めた者**：`DEC-ORD-64`〜`72` は代行（決定記録の「出どころ」のとおり。`66` は作者が決め直した）、`73`〜`75` は作者、`96`・`97` は代行。**この回で人に上げた仕様の決定は 5 章（D-1・D-2 の 2 件。どちらも答え済みで、DEC-ORD-96・97 に記録された）**。ケース 2 の 4 回目の決定 1（印刷をメインボタンに含めない）は、**今は規約が直接決めている**（2.1 の「規約の適用」）ので、決定として上げない。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`MVC_Sample\MVC_Sample.E2ETests\` の新しいクラス `OrdTfReportScreenTests`と、**詳細に足すケース RC-12・RC-13 は、作成済みのクラス `OrdTfDetailScreenTests` に足す**〔対象の仕様の「名前（固定）」。既存のメソッドは変えない〕）。P層の作成（`Controllers\OrdTfController.cs` に `Report` のアクション、`Views\OrdTf\Report.cshtml`、`Views\OrdTf\Detail.cshtml` に `B04`・`B05`、必要なら `Models\ViewModels\` と `Scripts\app\ordtf-report.js`）は段 4。**B層・SQL・`Shared\` は変えない**（上記。B層に足りないものは見つからなかった〔画面が使う戻り値のメンバ `ShipToText`・`IssueDate`・`DueDate`・`Lines`・`MissingProduct` などは作成済み〕ので、B層のテストは流さなくてよい。変えたときは、B層のテストを net10.0 → net48 の順に全件流す）。
- **`MVC_Sample.csproj` は非 SDK 形式**（`Compile Include`・`Content Include` を持つ）。段 2 の土台で `Views\OrdTf\Report.cshtml`（と `Scripts\app\ordtf-report.js` を作るなら）を `Content Include` に足す（足さないと発行・配備で漏れる。IIS Express の直接実行では動く）。`MVC_Sample.E2ETests.csproj` は SDK 形式なので、新しいクラスのファイルは自動で入る。
- **net48 の `.cshtml` はビルドで検証されない**（`AGENTS.md`「MS 系開発ツールの落とし穴」）。段 2 の土台・段 4 の実装のビューは、**UTF-8 BOM 付き**で書き、`aspnet_compiler` で事前検証する（段 4 の確かめ。計画に書く）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年。B層のテストは 2199 年）・並行実行は、前の回のとおり（新しいプロジェクトは作らない）。E2E は新しいクラス `OrdTfReportScreenTests`（RC-12・RC-13 だけ `OrdTfDetailScreenTests`）。補助メソッド（`Loc`・`SelectAsync`・`ClickAsync`・`OpenListAsync`・`OpenDetailAsync`・`OpenReportAsync`・`OpenAndSearchAsync`・`ClickOrderIdAsync`・`ExpectListAsync`・`ExpectPageAsync`・`ExpectBeforeAsync`・`ExpectDefaultListAsync`〔`OrdTfDetailScreenTests` の同名と同じ形。RC-4 が使う〕など）は、**既存のクラス（`OrdTfDetailScreenTests`・`OrdTfScreenTests`）の private と同じ形で、新しいクラスの中に置く**（共有の補助クラスは足さない。既存の `TestData`・`MessageRows`・`AddressGap` はそのまま使う）。
- 画面は、受注一覧のログインの後に、`/OrdTf`（一覧）・`/OrdTf/Detail?id=<受注 ID>`（詳細）・`/OrdTf/Report?id=<受注 ID>&type=<delivery｜invoice>`（帳票）で開く。
- 表示のメッセージ・文言は仕様の文言そのまま（`DEC-CMN-01`：メッセージ ID は実装で決め、テストは文言で確かめる）。この回で期待にする文言（定数にする）：
  - `MsgNotFound` =「対象のデータは存在しません。」（共通仕様 7 節 `ERR-NOTFOUND`）
  - `MsgMissing` =「商品マスタに無い商品の明細があります。」（`DEC-ORD-73`。詳細だけ）
  - `MsgShippedEdit` =「出荷済の受注は編集できません。出荷を取り消してから編集してください。」（`EV-ORD-202` 手順 1。`ERR-BIZ`）
  - `MsgNone` =「該当するデータがありません。」（`EV-ORD-101` 手順 7。RC-25）
- **この回の画面は DB を書き換えない**（`EV-ORD-501` 手順 8）。テストが期待を決めるための受注・明細・顧客・担当者・配送業者・商品は、**テストが自分で作り、後片付けで消す**（既存の `TestData`。足さない。落ちても `TearDown` の `CleanUp` で消す）。Northwind2 の既存の行は書き換えない。画面が DB を変えない確かめは B層のテスト（`OrdTfReport_読むだけで受注・明細を更新しない`）に任せ、E2E では繰り返さない。
- **件数の確かめ**（テスト仕様の範囲外。計画に書く）：**`powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`** を、**テストを流す前と後に**取る（接続文字列を読まずに取れる）。**始めの値**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と、**在庫の合計と未出荷の件数が同じか**を必ず見る（受注 ID の最大〔始め 11077〕は IDENTITY で進むので比べない）。テストが落ちても、後片付けで消えていること。
- **流し方**：全件の流しは **1 回だけ**起動する。起動の前に、同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめ、**重ねて起動しない**（重なると結果は無効。強制終了すると後片付けが流れず、テストのデータが残る）。E2E を流したら、**揺れ（`TimeoutException` など期待以外の失敗）と、その流しの間にこのリポジトリの外の E2E のプロセスと重なったか**を報告に書く。
- **期待値の変更は無い**（2.3。足すだけ。トレーラー `Expectation-Change:` は要らない）。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

仕様が決めていない「画面の URL・id・class」と、テストの補助。仕様の振る舞いは変えない。**ケース 2（net10.0）と同じ id・class・URL の形にそろえる**（ケースごとに実装が別なので、実装の決定として固定する）。

### 1.1 P層（MVC 5）の URL と動き

| 対象 | 指定 |
| --- | --- |
| 帳票プレビュー（`SC-ORD-05`） | GET `/OrdTf/Report?id=<受注 ID>&type=<delivery｜invoice>`（`delivery` = 納品書、`invoice` = 請求書。遷移パラメータ＝`EV-ORD-204` の受注 ID・帳票種別）。**URL を直接開ける**。`ERR-NOTFOUND`（`EV-ORD-501` 手順 1）は、一覧（`/OrdTf/Back` と同じ表示）へ移り、`#messageArea` にエラーを出す（既存の `BackWithMessage`。保持された一覧状態で戻る＝`DEC-ORD-70`） |
| 詳細の納品書・請求書（`SC-ORD-02-B04`・`B05`） | `<a>` か `<button>`（`#btnDelivery`＝キャプション「納品書」、`#btnInvoice`＝キャプション「請求書」。画面上部〔`#btnEdit`・`#btnShip` と同じ並び〕。`#contents` の中で `#footer-buttons` の外。常時活性）。選ぶと GET `/OrdTf/Report?id=<その受注>&type=delivery｜invoice` へ遷移する（`EV-ORD-204`。確認ダイアログは無い） |
| 戻る（`SC-ORD-05-B02`） | `#btnBack`（キャプション「戻る」）。GET `/OrdTf/Detail?id=<受注 ID>` へ遷移する（`EV-ORD-504`）。保持された一覧状態は変えない |
| 種別の切替（`EV-ORD-502`） | `#reportType` の選択の変更で、**クライアント側だけ**（JavaScript）で、帳票タイトル・出荷日・配送業者・支払期限の表示を切り替える。**サーバへ要求を出さない**（`EV-ORD-502` 手順 3：DB を読み直さない） |
| 印刷（`EV-ORD-503`） | `#btnPrint` の選択で `window.print()` を呼ぶだけ（サーバへ要求を出さない。手順 3）。**印刷の対象から除く**（手順 1）は、CSS の `@media print`（印刷メディアで `display: none`）で行う。除く対象：`#reportType`・`#btnPrint`・`#btnBack`・`#footer-buttons`・画面共通のヘッダ（`.page-header`）・メニュー（`.nav-side-menu`）。**共通のレイアウト（`_Layout.cshtml`）・共通の CSS を変えず**、この画面のビューの中（`HeaderScriptsSection`〔`_Layout.cshtml` の `<head>` で描画される〕）に置く。変えるなら報告の冒頭に書く（`QUALITY.md` 1 節） |
| 送信 | 帳票は GET だけ（状態を変える要求が無いので CSRF のトークン・`Fx_OnSubmit` の二重送信の防止は要らない） |

- 一覧状態（Session の `OrdTfListState`）は、帳票は書き換えない。`ERR-NOTFOUND` のときも、保持された一覧状態で一覧を再検索する（`Back`）。
- 受注 ID が無い・数値でない、帳票種別が `delivery`・`invoice` でないときは `DEC-ORD-71`（定めない。実装に任せ、期待にしない）。
- **TempData（詳細・一覧へ運ぶ行）に何も積まない・読まない**（帳票の通常の表示は `#messageArea` が空。`ERR-NOTFOUND` だけが一覧向けの入れ物に積む）。

### 1.2 画面の id・class

**受注帳票プレビュー（`SC-ORD-05`。`/OrdTf/Report`）**

| 対象 | 指定 |
| --- | --- |
| 帳票種別（I01） | `<select id="reportType">`。`option` は 2 つ（テキスト「納品書」`value="delivery"`、「請求書」`value="invoice"`。この順）。遷移パラメータの種別が選択されている。空の選択肢は無い。**表示名 `#reportTypeLabel`（テキスト「帳票種別＊」。必須○。DEC-ORD-97）が `#reportType` と並んで可視** |
| 帳票タイトル（I02）・発行日（I03）・受注 ID（I04）・宛先（I05）・受注日（I06） | `#reportTitle`・`#issueDate`・`#orderId`・`#shipTo`・`#orderDate`（テキスト＝値。NULL は空） |
| 出荷日（I07） | 値 `#shippedDate`。**キャプションと値を含む行 `#rowShippedDate`**（納品書のとき可視、請求書のとき不可視。**値が空でも行は可視**＝Playwright は空の要素を不可視と見なすので、表示の確かめは行で行う） |
| 配送業者（I08） | 値 `#shipperName`、行 `#rowShipper`（出荷日と同じ） |
| 担当者名（I09） | `#employeeName`（「姓 名」。`EMP-T1`。担当者が無いとき空） |
| 明細一覧（I10） | `<table id="reportLines">`（`thead th` が 6 列：商品名・単価・割引率・価格・数量・明細金額。`tbody tr` が明細 1 行。セルは左から 商品名・単価・割引率・価格・数量・明細金額）。商品名の昇順（商品マスタに無い明細は末尾に `ProductID` の昇順。`DEC-ORD-75`） |
| 小計・送料・合計（I11〜I13） | `#subtotal`・`#freight`・`#total`。金額は通貨記号なしの千区切り＋小数 2 桁（`1,186.50`）、割引率は百分率（`0.15` → `15%`）、送料 NULL は空。強調の class は期待にしない（`DEC-ORD-72`） |
| 支払期限（I14） | 値 `#dueDate`、行 `#rowDueDate`（請求書のとき可視、納品書のとき不可視） |
| 日付 | `yyyy/MM/dd`（時刻は出さない。共通仕様 4 節） |
| 印刷（B01） | `#btnPrint`（キャプション「印刷」。`#contents` の中で `#footer-buttons` の外〔画面上部。明細一覧より前〕。常時活性） |
| 戻る（B02） | `#btnBack`（キャプション「戻る」。`#contents` の中で `#footer-buttons` の外〔画面上部。明細一覧より前〕。常時活性） |
| 共通メッセージ領域 | `#messageArea`（常にある。正常な表示では空。受注一覧・詳細と同じ形：1 件 1 行、種類は行ごとの class、領域自身は class を持たない） |
| メインボタン（フッタの 5 つ。`#contents` の中の `#footer-buttons`） | `#btnMain1`〜`#btnMain5` がすべて非活性（キャプションなし）。印刷・戻るは含まない（2.1） |

**受注詳細（`SC-ORD-02`）への追加（既存の指定は変えない）**

| 対象 | 指定 |
| --- | --- |
| 納品書（B04）・請求書（B05） | `#btnDelivery`・`#btnInvoice`（1.1 のとおり。画面上部の `#btnEdit`・`#btnShip` と同じ並びで、明細一覧より前） |

## 2. 洗い出し（段 1 で行った。対象の仕様の「決定記録はすべて当てる」「画面をまたぐ扱い」「足すボタンに触れる既存の期待」）

### 2.1 決定記録の 1 件ずつ（DEC-ORD-01〜95・DEC-CMN-01〜15）

**当たる**

| 決定 | 当たり方 | ケース |
| --- | --- | --- |
| DEC-ORD-64 | 帳票の印刷で、フッタのメインボタンも印刷の対象から除く | RC-16 |
| DEC-ORD-65 | 宛先の区切りは定めない。空の要素は詰める | RC-1・RC-2（6 要素が順に含まれる。区切り・前後は期待にしない）、RC-8（空の要素を詰める） |
| DEC-ORD-66 | 商品マスタに無い明細も明細一覧に出し、小計・合計に含める（2026-11-26 に決め直した） | RC-9 |
| DEC-ORD-67 | 帳票の商品名に「（廃番）」を付記しない | RC-7 |
| DEC-ORD-68 | 割引率は百分率（端数があれば小数、整数なら `15%`・`0%`） | RC-1・RC-2・RC-6 |
| DEC-ORD-69 | 価格の小数 2 桁は四捨五入 | RC-6 |
| DEC-ORD-70 | 帳票の `ERR-NOTFOUND` で一覧へ戻るときは、保持された一覧状態で戻る | RC-5、RC-23 |
| DEC-ORD-71 | 受注 ID・帳票種別が要件に違反する URL は定めない | 作らない（4 章） |
| DEC-ORD-72 | 帳票の合計の強調は定めない | 作らない（4 章）。強調の class を期待にしない |
| DEC-ORD-73 | 商品マスタに無い明細が 1 行以上あれば、**受注詳細**の共通メッセージ領域に警告 1 つ | RC-22（帳票を挟んでも詳細の警告が 1 行だけ出る） |
| DEC-ORD-74 | 帳票の商品名の欄は `ProductID` の値だけ。注記・警告は出さない | RC-9、RC-22 |
| DEC-ORD-75 | 商品マスタに無い明細は、商品名のある明細の後に `ProductID` の昇順 | RC-9 |
| DEC-ORD-19 | 詳細へ行くときに保持する検索条件は、最後に実行した検索の条件（帳票を挟んでも保たれる） | RC-20、RC-5、RC-23 |
| DEC-ORD-20 | 一覧を直接開いたときは既定の一覧（保持が無いとき） | RC-4（一覧を開いていない状態で帳票の `ERR-NOTFOUND` → 既定の一覧） |
| DEC-ORD-96 | 帳票の `ERR-NOTFOUND` で一覧へ戻るとき、保持しているページが無くなっていたら最終ページ（保持しているページ番号も最終ページ。DEC-ORD-23 と同じ） | RC-24 |
| DEC-ORD-97 | 帳票種別の表示名「帳票種別＊」を出し、印刷では表示名もドロップダウンと一緒に除く | RC-1・RC-2（表示名）、RC-15・RC-17（印刷で除く） |
| DEC-ORD-02・17 | 0 件でも 1 ページ目は残り（「1 / 1 ページ」・「全 0 件」）、0 件の知らせ（情報）を出す。帳票の `ERR-NOTFOUND` で戻った一覧が 0 件になるとき、エラーと 0 件の知らせの 2 行が出る | RC-25 |
| DEC-CMN-01 | メッセージは文言で確かめる | 全ケース |
| DEC-CMN-02 | 明細が無い受注の小計は 0 | RC-3 |
| DEC-CMN-03 | 送料が NULL のときは 0 として合計に加える（`#freight` は空、`#total` は小計どおり） | RC-3 |

**DEC-ORD-23・06 は DEC-ORD-96 が帳票の `ERR-NOTFOUND` に当てると決めた**（上の DEC-ORD-96。RC-24）。

**当たらない**

| 決定 | 理由 |
| --- | --- |
| DEC-ORD-01・03〜05・07〜16 | 一覧の検索・ページ・並べ替え・検索条件の入力（帳票は一覧の操作を持たない） |
| DEC-ORD-18・45 | 顧客住所の連結（詳細・編集）。帳票の宛先は `DEC-ORD-65`（同じ読み） |
| DEC-ORD-21 | 詳細の URL。帳票は `DEC-ORD-71` |
| DEC-ORD-22 | 削除の完了メッセージ（帳票に削除は無い） |
| DEC-ORD-24 | 詳細の小計・合計の商品マスタに無い明細。帳票は `DEC-ORD-66` が決めた（同じ読みで決め直された） |
| DEC-ORD-25・26・46 | 詳細・編集の割引率・価格の表示。帳票は `DEC-ORD-68`・`69` |
| DEC-ORD-27 | 状況の判定（帳票に状況は出ない） |
| DEC-ORD-28 | 詳細・削除の `ERR-NOTFOUND` の一覧状態。帳票は `DEC-ORD-70`（同じ読み） |
| DEC-ORD-29〜44・47〜49・83・84・89・90 | 受注詳細（登録・編集）の入力・検証・保存・警告 |
| DEC-ORD-88 | 受注詳細（登録・編集）の単価・割引率の列見出しの「＊」。帳票種別の「＊」は `DEC-ORD-97`（同じ読み） |
| DEC-ORD-50〜63・85 | 一覧の出荷ボタン・出荷ダイアログ |
| DEC-ORD-76・77・79・82 | 編集・出荷ダイアログの商品マスタに無い明細、警告の重なりと消す時機（帳票は警告を出さない＝`DEC-ORD-74`） |
| DEC-ORD-78・80・81 | 出荷済の受注の削除（帳票に削除は無い） |
| DEC-ORD-86 | 新規登録へ行くときに保持する検索条件 |
| DEC-ORD-87・93 | 編集の保存の `ERR-CONFLICT` の再表示（帳票に更新は無い） |
| DEC-ORD-91・92・94・95 | 出荷・保存・編集の後に、詳細の表示で受注が消えていたときの一覧のメッセージ。**帳票は詳細へ行を運ばない**（帳票へ行く操作は TempData に積まない。1.1）。詳細のエラーが帳票を挟んで残らないことは RC-21 |
| DEC-CMN-04〜06・10〜15 | 一覧の検証エラー・0 件の知らせ・ページ番号の入力 |
| DEC-CMN-07 | `ERR-DB`（実装に任せ、期待にしない） |
| DEC-CMN-08・09 | ページ番号の入力 |

**規約の適用（ケース 2 の 4 回目の決定のレポートの決定のうち、決定記録に入らなかったもの）**

- **決定 1（印刷をメインボタンに含めるか）**：ケース 2 では代行が「含めない。フッタの 5 つはすべて非活性」と決め、規約を直接は書いていないので要レビューだった。**今の規約は直接決めている**（`cmn-framework.md`「画面共通」の 5 つ目の項目：「サーバの機能トランザクションを起動しないボタン（ブラウザの印刷機能を呼ぶだけの印刷など）はメインボタンに含めず、画面定義書の配置に従う。この結果、フッタの5つがすべてdisableになる画面もある」）。**ケース 1 も同じ読みにする**（RC-18。根拠は「規約：画面共通」）。戻る（B02）・詳細の B04・B05 は遷移だけのボタンで、メインボタンに含めない（同じ「画面共通」の項目）。
- **ケース 2 の「終わり」の判断**（B層のテストを net48 で流さない等）：このケースは B層を変えないので当たらない。

### 2.2 写し元との突き合わせ（ケース 2 の `OrdTfReportScreenTests` の 1 件ずつ。期待は仕様と規約から起こし直した）

| 写し元（ケース 2） | この回での扱い | 違い・理由 |
| --- | --- | --- |
| `帳票_納品書の表示` | **写した**（RC-1） | データ R の出荷日に時刻（`09:45`）を足した（`#shippedDate` の書式が `yyyy/MM/dd` で時刻が出ないことを確かめる。`SC-ORD-05-I07`・共通仕様 4 節）。宛先は 6 要素が順に含まれ、前後・区切りは期待にしない（`DEC-ORD-65`。ケース 2 の `EditFollowup` の MA-3 の直し後と同じ）。ほかは同じ |
| `帳票_請求書の表示` | 写した（RC-2） | 同じ |
| `帳票_NULLは空欄で金額は0` | 写した（RC-3） | 同じ |
| `帳票_存在しない受注は一覧へ戻りエラーを表示する` | **変えた**（RC-4） | 納品書・請求書の 2 ケースにした（`EV-ORD-501` は両方の種別。ケース 2 は納品書だけ）。一覧を開いていない状態で、既定の一覧に戻ることも期待にした（`DEC-ORD-20`。ケース 2 は `#orderList` の可視だけ） |
| `帳票_存在しない受注で保持された一覧状態で一覧へ戻る` | **変えた**（RC-5） | 納品書の `#btnDelivery`・請求書の `#btnInvoice` の 2 ケースにした（呼び出し元の B04・B05 で、種別によらず `ERR-NOTFOUND` になる） |
| `帳票_割引率と価格の表示` | 写した（RC-6） | 同じ |
| `帳票_廃番商品の商品名` | 写した（RC-7） | 同じ |
| （ケース 2 に無い。B層の `OrdTfReport_宛先は空の要素を詰めて連結する` だけ） | **足した**（RC-8） | 画面が `ShipToText` を使わず自分で連結する作りだと、B層のテストでは捕まらない。ケース 1 の詳細（`詳細_顧客住所は空の要素を詰めて連結する`）と同じ確かめ方（`AddressGap.MaxGap`）。根拠は `DEC-ORD-65` |
| `帳票_商品マスタに無い明細は商品IDだけを出し注記も警告も出さない`（OrdTfRevise の足し） | 写した（RC-9） | 同じ |
| （ケース 2 に無い） | **足した**（RC-10） | 対象の仕様「画面の出力：DB から来る文字列は、エンコードして出す」。ケース 1 の編集・出荷ダイアログに前例（`編集_DBの文字列と入力の文字列はエンコードして出す`・`SH-18`。OrdTfEditCase13 の決定 2 の答え）があるので、新しい決定として上げない |
| `帳票_種別を切り替えるとDBを読み直さずに表示が変わる` | 写した（RC-11） | 同じ |
| `詳細_帳票ボタンは常時活性`（2 ケース） | **変えた**（RC-12） | 配置（明細一覧より前＝「画面上部」。`SC-ORD-02-B04`・`B05`）の確かめを足した（ケース 2 はフッタの外だけで、上部かは見ていない。ケース 1 の `詳細_メインボタンと編集と削除の活性と状況` と同じ `ExpectBeforeAsync`） |
| `詳細_帳票ボタンで帳票へ遷移する`（2 ケース） | 写した（RC-13） | 同じ |
| `印刷_ボタンはブラウザの印刷機能を呼ぶ` | **変えた**（RC-14） | `#btnPrint` が画面上部（明細一覧より前。`SC-ORD-05-B01`）の確かめを足した |
| `印刷_印刷メディアでは操作用の要素を除く`（2 ケース） | 写した（RC-15） | 同じ（`#footer-buttons` は RC-16。ケース 1 の `.page-header`・`.nav-side-menu` が画面のメディアで可視であることは、段 2 で実測して確かめる〔6 章〕） |
| `印刷_フッタのボタンも除く` | 写した（RC-16） | 同じ |
| （ケース 2 に無い） | **足した**（RC-17） | `EV-ORD-503` の入力は「現在の表示内容」（切り替えた後の種別で印刷される）。印刷メディアの CSS が、種別による表示の規則（手順 7）を壊さないことを確かめる（`display` の上書きで請求書の出荷日が印刷に出る、などを捕まえる） |
| `帳票_メインボタン` | 写した（RC-18） | 同じ（根拠は規約。決定 1 の読みが今は規約に入っている） |
| `戻る_受注詳細へ復帰する`（2 ケース） | **変えた**（RC-19） | `#btnBack` が画面上部（明細一覧より前。`SC-ORD-05-B02`）の確かめを足した |
| `戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される` | 写した（RC-20） | 同じ |
| （ケース 2 に無い） | **足した**（RC-21〜25） | 対象の仕様「画面をまたぐ扱い（一覧へ戻るときのメッセージ・古いメッセージが残らないこと・保持された一覧状態）を帳票の `ERR-NOTFOUND` と詳細との行き来にも当てる」。2.4 で洗い出した |

### 2.3 足すボタンに触れる既存の期待（期待値の変更の洗い出し）

詳細に `#btnDelivery`・`#btnInvoice` を足す（画面上部の `#btnEdit`・`#btnShip` と同じ `<div>`）。ケース 1 の既存のテスト（`OrdTfDetailScreenTests`・`OrdTfShipScreenTests`・`OrdTfEditScreenTests`・`OrdTfScreenTests`）で、詳細のボタンに触れる期待を 1 件ずつ見た。

| 既存の期待（場所） | 触れるか | 理由 |
| --- | --- | --- |
| `詳細_メインボタンと編集と削除の活性と状況`（`OrdTfDetailScreenTests` 297〜320 行）：`#btnMain1`〜`#btnMain5`、`#btnEdit`・`#btnBack`、`ExpectBeforeAsync("#btnEdit", "#detailList")`・`("#detailList", "#btnBack")`、`#footer-buttons #btnEdit`・`#btnBack` が 0 件 | 触れない | 足すボタンは `#btnEdit` と同じ上部の `<div>` で、`#btnEdit`・`#btnBack` の id・位置・数を変えない |
| `詳細_…`（`#contents` の入力欄が 0 個。256 行ほか） | 触れない | 足すのは `<a>` か `<button type="button">`（セレクタは `input`〔`hidden`・`submit`・`button` を除く〕・`select`・`textarea`）。`<input>` で作ると触れるので、**`<a>` か `<button>` で作る**（1.1） |
| `OrdTfShipScreenTests` 368 行：`#footer-buttons #btnShip` が 0 件 | 触れない | 足すボタンはフッタの外 |
| 詳細に `button` の総数・`.btn` の総数・`#contents button` を数える期待 | 無い | `grep` で確かめた（`button` を数えるのは一覧の列見出し・`button.btn-ship` だけ） |

**期待値の変更は無い**（足すだけ）。段 4 の後に `OrdTfDetailScreenTests`・`OrdTfShipScreenTests` を全件流して、通ることで確かめる（直す必要が出たら、テストのファイルは変えず、理由を書いて止まる）。

### 2.4 画面をまたぐ扱いの洗い出し（対象の仕様「画面をまたぐ扱い」。ケース 1 のコードを読んだ）

ケース 1 は、エラー・情報を **TempData**（`OrdTfBackError`・`OrdTfBackInfo`＝一覧向け、`TempDetailMessage`＝詳細向け）で運び、`Back`・`Detail` の表示で取り出す（`Controllers\OrdTfController.cs`）。帳票を足すと、次の経路が増える。

| # | 経路 | 当て方 | ケース |
| --- | --- | --- | --- |
| X-1 | 帳票の `ERR-NOTFOUND` → 一覧（保持された一覧状態。エラー 1 行） | `DEC-ORD-70`。種別（B04・B05）によらない | RC-4（直接。既定の一覧）、RC-5（詳細から。保持された一覧状態） |
| X-2 | 帳票の `ERR-NOTFOUND` の後、**次の画面に古いエラーが残らない**（一覧のエラーは `Back` で 1 回だけ取り出される） | 規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み）。別の受注の詳細・帳票・一覧へ行って確かめる | RC-23 |
| X-3 | 詳細に運ばれたエラー（`EditStart` の出荷済。`TempDetailMessage`）→ **帳票へ行って戻った詳細に古いエラーが残らない**（詳細の表示で 1 回だけ取り出される。帳票は触らない） | `EV-ORD-202` 手順 1（その場の知らせ）、`EV-ORD-504`（戻った詳細は `EV-ORD-201` の初期表示）、規約「画面共通」 | RC-21 |
| X-4 | 詳細の警告（商品マスタに無い明細。毎回その場で算出）→ 帳票（警告を出さない。`DEC-ORD-74`）→ 戻る → 詳細（警告が 1 行だけ。重ならない・消えない） | `DEC-ORD-73`・`74`、規約「画面共通」（同じ文言は重ねて出さない） | RC-22 |
| X-5 | 一覧状態（Session の `OrdTfListState`）が、詳細 → 帳票 → 戻る → 一覧へ戻る でも保たれる | `DEC-ORD-19`、画面遷移 F-2、「一覧状態の保持」 | RC-20 |
| X-6 | 保持したページが帳票の `ERR-NOTFOUND` で消えたとき（最後のページの 1 件） | `DEC-ORD-96`（最終ページ。保持しているページ番号も最終ページ。DEC-ORD-23・06 と同じ） | RC-24 |
| X-8 | 帳票の `ERR-NOTFOUND` で戻った一覧が **0 件**になる（保持した条件の受注が、帳票を開く前に消された 1 件だけ）。エラーと 0 件の知らせが**両方**出る（0 件でも 1 ページ目は残る。D-1 には当たらない） | 規約「画面共通」（同時に当たるメッセージをすべて出す）、`EV-ORD-101` 手順 7、`EV-ORD-501` 手順 1、`DEC-ORD-70`・`02`・`17`。詳細に同じ扱いのケース（`詳細_ERR_NOTFOUNDと0件の知らせが両方出る`）がある | RC-25 |
| X-7 | 詳細から出荷ダイアログ・保存の後に消えた受注（`DEC-ORD-91`〜`95`） | 帳票は詳細へ行を運ばない（1.1）ので当たらない | 作らない |

## 3. ケース（E2E。`MVC_Sample\MVC_Sample.E2ETests\OrdTfReportScreenTests`。新しいクラス）

B層で確かめることは繰り返さない（金額の丸め・支払期限の月末・読むだけで更新しないこと・宛先の連結の細部は B層）。画面の表示・種別による表示の切替・印刷・遷移・メッセージの扱いを確かめる。
共通の前提：`[SetUp]` でログイン（既存の E2E と同じ部品。`/Home/Login` に利用者名 `e2e`）、テストが入れたデータ（2198 年）を使う。**要素が無いときに操作が待ち続けないよう、操作の前に `Expect` で要素を待つ**（Red を `Expect` の失敗にする）。**表示されていることの確かめは `ToBeVisibleAsync`、表示されないことの確かめは `ToBeHiddenAsync`**（`ToBeEnabledAsync` は不可視の要素でも通る）。共通メッセージ領域の確かめは `MessageRows` の `ExpectRowsAsync`（種類と文言。行の数まで見る）・`ExpectNoRowsAsync`。
帳票は URL を直接開くか、詳細のボタンから開く（下の各ケース）。日付・金額の書式は 1.2 のとおり。「今日」は `DateTime.Today`（テストの実行時）、「翌月末」は `new DateTime(今日.Year, 今日.Month, 1).AddMonths(2).AddDays(-1)` の `yyyy/MM/dd`。

**データ R**：顧客 K（Address `CustStreet`・City `CustCity`・Country `CustLand`）・担当者 E（姓・名）・配送業者 S。受注 1 件：K・E・S、受注日 `2198/03/05 15:30`、要求納期 `2198/04/01`、出荷日 `2198/03/10 09:45`、送料 `34.50`、ShipName `ShipTo Co`・ShipAddress `4-5-6 Ginza`・ShipCity `Chuo`・ShipRegion `Tokyo`・ShipPostalCode `104-0061`・ShipCountry `Japan`。明細 3 行（商品 A・M・X〔名前の目印 `A`・`M`・`X`。名前の昇順〕を M・X・A の順に登録）：A = 単価 `100.00`・割引 `0.15`・数量 12、M = `50.00`・`0.25`・2、X = `20.00`・`0.05`・3（A = 価格 85.00・明細金額 1,020.00、M = 37.50・75.00、X = 19.00・57.00。小計 1,152.00、合計 1,186.50）。

### 3.1 受注帳票プレビューの表示（`EV-ORD-501`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-1 | 帳票_納品書の表示 | EV-ORD-501 手順 1〜7（納品書）, SC-ORD-05-I01〜I13, EMP-T1, DEC-ORD-65・68・97, 共通仕様 3・4 節（日付・金額・空値の表示） | データ R | `/OrdTf/Report?id=<その受注>&type=delivery` を開く | `#reportTypeLabel` が可視で「帳票種別＊」（DEC-ORD-97）。`#reportType` の選択が「納品書」（value `delivery`）で、`option` が「納品書」「請求書」の 2 つ（value `delivery`・`invoice`）。`#reportTitle` = 「納品書」。`#issueDate` = 今日（`yyyy/MM/dd`）。`#orderId` = 受注 ID。`#shipTo` が `ShipTo Co`・`4-5-6 Ginza`・`Chuo`・`Tokyo`・`104-0061`・`Japan` をこの順に含み（正規表現 `ShipTo Co([\s\S]*)4-5-6 Ginza([\s\S]*)Chuo([\s\S]*)Tokyo([\s\S]*)104-0061([\s\S]*)Japan`。**区切り・前後は期待にしない**）、`CustStreet`・`CustCity`・`CustLand` を含まない（顧客マスタの住所を使わない）。`#orderDate` = `2198/03/05`（時刻は出ない）。`#rowShippedDate` が可視で `#shippedDate` = `2198/03/10`（時刻は出ない）、`#rowShipper` が可視で `#shipperName` = S の会社名。`#rowDueDate` が不可視。`#employeeName` = 「姓 名」。`#reportLines thead th` が「商品名」「単価」「割引率」「価格」「数量」「明細金額」。`#reportLines tbody tr` が 3 行で A・M・X の順、各行のセル（DEC-ORD-68：割引率は百分率）が A = [名前, `100.00`, `15%`, `85.00`, `12`, `1,020.00`]、M = [名前, `50.00`, `25%`, `37.50`, `2`, `75.00`]、X = [名前, `20.00`, `5%`, `19.00`, `3`, `57.00`]。`#subtotal` = `1,152.00`、`#freight` = `34.50`、`#total` = `1,186.50`（強調の class は期待にしない。DEC-ORD-72）。`#messageArea` は空 |
| RC-2 | 帳票_請求書の表示 | EV-ORD-501 手順 5・7（請求書）, SC-ORD-05-I01〜I03・I14, DEC-ORD-65・68・97 | データ R | `type=invoice` で開く | `#reportTypeLabel` が可視で「帳票種別＊」（DEC-ORD-97）。`#reportType` の選択が「請求書」（value `invoice`）。`#reportTitle` = 「請求書」。`#issueDate` = 今日。`#rowDueDate` が可視で `#dueDate` = 翌月末。`#rowShippedDate` と `#rowShipper` が不可視。`#orderId`・`#shipTo`（RC-1 と同じ 6 要素の順）・`#orderDate`・`#employeeName`・明細（A・M・X の順。RC-1 と同じセル）・`#subtotal`・`#freight`・`#total` は納品書のときと同じ値。`#messageArea` は空 |
| RC-3 | 帳票_NULLは空欄で金額は0 | EV-ORD-501 手順 2・4・7, 共通仕様 4 節（空値の表示）, DEC-CMN-02・03, ORD-T1 | 受注 1 件：CustomerID・EmployeeID・OrderDate・RequiredDate・ShippedDate・ShipVia・送料・Ship* がすべて NULL、明細なし | `type=delivery` で開く | `#reportTitle` = 「納品書」（`Expect` で待つ）。`#orderDate`・`#employeeName`・`#freight` が空。`#rowShippedDate` と `#rowShipper` が可視で、`#shippedDate`・`#shipperName` が空（納品書は項目を表示し、値が空）。`#reportLines tbody tr` が 0 行。`#subtotal` = `0.00`、`#total` = `0.00` |
| RC-4 | 帳票_存在しない受注は一覧へ戻りエラーを表示する（TestCase：納品書 `delivery`／請求書 `invoice`） | EV-ORD-501 手順 1, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-70, DEC-ORD-20（一覧を開いていなければ既定の一覧）, EV-ORD-101 入力・手順 3（保持が無ければ既定）, 規約：同時に当たるメッセージ | テストが受注を入れて `DeleteOrder` で消した ID。**一覧は開いていない**（保持された一覧状態が無い）。**2198 年の受注を 1 件残す**（既定の一覧に必ず出る＝0 件の知らせが出ない。詳細の同じケースと同じ） | `/OrdTf/Report?id=<その ID>&type=…` を直接開く | 一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`#messageArea` が `ExpectRowsAsync` で **エラー 1 行（`MsgNotFound`。`text-danger`）だけ**（情報・警告の行が無い）。**既定の一覧**（`ExpectDefaultListAsync`：`#orderList` が可視、`#CustomerID`・`#EmployeeID`・`#OrderDateFrom`・`#OrderDateTo` が空、`#ShippedStatus` の選択が「すべて」、`#pageInfo` が `^1 / \d+ ページ$`） |
| RC-5 | 帳票_存在しない受注で保持された一覧状態で一覧へ戻る（TestCase：納品書 `#btnDelivery`／請求書 `#btnInvoice`） | EV-ORD-501 手順 1, ERR-NOTFOUND, EV-ORD-204, 画面遷移 F-2・F-4, DEC-ORD-70, DEC-ORD-19, 規約：同時に当たるメッセージ | K の受注 25 件（i 番目 = `2198/01/01` + i 日。明細の無い受注でよい） | 一覧を開き K で検索 → 次へ（「2 / 2 ページ」。5 行、先頭行 = i = 5）→ 先頭行の受注 ID を選ぶ（詳細。`#orderId` = i = 5 の ID を待つ）→ テストがその受注を `DeleteOrder` で消す → `#btnDelivery`（または `#btnInvoice`） | 一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`#messageArea` が `ExpectRowsAsync` で **エラー 1 行（`MsgNotFound`）だけ**。`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 24 件」、一覧 4 行（i = 4 から i = 1）。保持された一覧状態で戻る |
| RC-6 | 帳票_割引率と価格の表示 | SC-ORD-05-I10（列 3・4）, DEC-ORD-68・69 | 受注 1 件に、商品 A（単価 `0.50`・割引 `0.15`・数量 3）、M（`100.00`・`0.125`・1）、X（`20.00`・0・1）を A・M・X の順に入れる | `type=delivery` で開く | `#reportLines tbody tr` が 3 行。A：割引率 `15%`、価格 **`0.43`**（`0.425` を四捨五入。切り捨て・偶数丸めなら `0.42`）、明細金額 `1.28`。M：割引率 **`12.5%`**、価格 `87.50`。X：割引率 **`0%`**、価格 `20.00` |
| RC-7 | 帳票_廃番商品の商品名 | SC-ORD-05-I10（列 1）, DEC-ORD-67 | 受注 1 件に商品 P（廃番でない）・Q（廃番）。P の名前 < Q の名前 | `type=delivery` で開く | 1 行目・2 行目の商品名のセルが、P・Q の名前と完全に一致（「（廃番）」を付記しない） |
| RC-8 | 帳票_宛先は空の要素を詰めて連結する | SC-ORD-05-I05, EV-ORD-501 手順 6, DEC-ORD-65 | 受注 4 件：o0 = ShipName `S1`・ShipAddress `A1`・ShipCity `C1`・ShipRegion NULL・ShipPostalCode NULL・ShipCountry `Jp`、o1 = 同じで ShipPostalCode が空文字、o2 = ShipName `S1`・ShipAddress `A1`・ShipCity `C1`・ShipRegion `R1`・ShipPostalCode `P1`・ShipCountry `Jp`（空の要素だけが違う全要素ありの基準）、o3 = Ship* がすべて NULL | それぞれ `type=delivery` で開き、`#shipTo` の文字（DOM の `textContent`。空白が畳まれない）を取る | 要素が順に含まれ（o0・o1 は `S1`・`A1`・`C1`・`Jp`、o2 は `S1`・`A1`・`C1`・`R1`・`P1`・`Jp`。`AddressGap.MaxGap` が要素の欠けを `Assert.Fail` にする）、**区切りの長さの最大が、o0・o1 とも o2 以下**（空の要素の分の区切りが残らない。区切りの文字は期待にしない。DEC-ORD-65）。o3 の `#shipTo` は空 |
| RC-9 | 帳票_商品マスタに無い明細は商品IDだけを出し注記も警告も出さない | EV-ORD-501 手順 3・4, DEC-ORD-66, DEC-ORD-74, DEC-ORD-75, 規約：同時に当たるメッセージ | 商品 Za・Zb（名前の目印 `Z`。Za の ProductID < Zb。在庫 5）・商品 A。受注 1 件（送料 `5.00`）に、A（`10.00`・割引 0・数量 2）・Zb（`20.00`・0・3）・Za（`100.00`・0・1）の順に明細を登録し、**Za・Zb を `DeleteProduct` で消す**（商品マスタに無い明細にする） | `type=delivery` で開く | `#reportLines tbody tr` が 3 行。1 行目の商品名 = A の名前、2 行目 = Za の ProductID（数字だけ）、3 行目 = Zb の ProductID（商品名のある明細の後に `ProductID` の昇順。DEC-ORD-75）。`#reportLines` が「商品マスタに無い」を含まない（注記を付けない）。`#subtotal` = `180.00`、`#total` = `185.00`（商品マスタに無い明細も含む。DEC-ORD-66）。`#messageArea` は空（警告を出さない。DEC-ORD-74） |
| RC-10 | 帳票_DBの文字列はエンコードして出す | 対象の仕様 OrdTfReportCase13「画面の出力」（仕様の ID は無い。OrdTfEditCase13 の決定 2 と同じ読み）, QUALITY.md 4 節（Web のセキュリティ） | 配送業者 S（会社名 `<i>Sh</i>&amp;` + 目印）、担当者（姓 `<b>E</b>&amp;`・名 `<i>F</i>`。nvarchar(20)・(10) に収める）、商品 P（名前 `<u>P</u>&amp;` + 目印）。受注 1 件：S・その担当者・ShipName `<s>x</s>&amp;`・ShipAddress `<em>a</em>`・ShipCity `c`・ShipRegion `r`・ShipPostalCode `p`・ShipCountry `j`。明細 1 行（P） | `type=delivery` で開く | `#shipTo` が `<s>x</s>&amp;` と `<em>a</em>` を**文字のまま**含み（`&amp;` が `&` にならない＝1 回だけエンコード）、`#shipTo s`・`#shipTo em` が 0 件。`#shipperName` = S の会社名（文字のまま）で `#shipperName i` が 0 件。`#employeeName` = `<b>E</b>&amp; <i>F</i>` で `#employeeName b`・`#employeeName i` が 0 件。`#reportLines` の商品名のセル = P の名前（文字のまま）で `#reportLines u` が 0 件 |

### 3.2 帳票種別の切替（`EV-ORD-502`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-11 | 帳票_種別を切り替えるとDBを読み直さずに表示が変わる | EV-ORD-502 手順 1〜3, SC-ORD-05-I01・I02・I07・I08・I14 | データ R | `type=delivery` で開く（`#reportTitle` = 「納品書」、`#freight` = `34.50` を待つ）→ テストが `BumpOrder`（送料 `99.00`）→ ネットワークが落ち着いてから `page.Request` の記録を始める → `#reportType` で「請求書」を選ぶ → 落ち着いてから確かめる → 「納品書」を選ぶ → 落ち着いてから確かめる | 請求書に切り替えた後：`#reportTitle` = 「請求書」。`#rowDueDate` が可視で `#dueDate` = 翌月末。`#rowShippedDate` と `#rowShipper` が不可視。**`#freight` = `34.50` のまま（`99.00` でない＝DB を読み直していない）**。納品書に戻した後：`#reportTitle` = 「納品書」。`#rowShippedDate`・`#rowShipper` が可視で、値が元のとおり（`2198/03/10`・S の会社名）。`#rowDueDate` が不可視。`#freight` = `34.50` のまま。**切り替えの間に、サーバへの要求が 0 件**（ページの移動もしない） |

### 3.3 詳細からの遷移（`EV-ORD-204`。RC-12・RC-13 は**作成済みのクラス `OrdTfDetailScreenTests` に足す**。データ R は同じ形で、そのクラスの private に置く）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-12 | 詳細_帳票ボタンは常時活性（TestCase：出荷日 NULL／`2198/03/10`） | EV-ORD-204 入力, SC-ORD-02-B04・B05（活性＝常時。配置＝画面上部）, 規約：画面共通（遷移だけのボタンはメインボタンに含めない） | 受注 1 件（明細 1 行。出荷日は TestCase） | 詳細（`/OrdTf/Detail?id=<その受注>`）を開く | `#btnDelivery` がキャプション「納品書」、`#btnInvoice` がキャプション「請求書」（`#contents` の中）で、どちらも可視・活性。`#footer-buttons` の中に無い（`#footer-buttons #btnDelivery`・`#btnInvoice` が 0 件）。**画面上部**：どちらも明細一覧（`#detailList`）より前（`ExpectBeforeAsync`）。`#contents` の中の入力欄（`input`〔`hidden`・`submit`・`button` を除く〕・`select`・`textarea`）は 0 個のまま |
| RC-13 | 詳細_帳票ボタンで帳票へ遷移する（TestCase：納品書 `delivery`・`#btnDelivery`／請求書 `invoice`・`#btnInvoice`） | EV-ORD-204 手順 1・2, 画面遷移（`SC-ORD-02` → `SC-ORD-05`：受注 ID、帳票種別） | データ R | 詳細を開く → `#btnDelivery`（または `#btnInvoice`）を選ぶ | URL のパスが `/OrdTf/Report`、クエリ `id` = その受注 ID・`type` = TestCase の値。`#reportTitle` = 「納品書」（または「請求書」）、`#reportType` の選択がそれに一致、`#orderId` = その受注 ID |

### 3.4 印刷（`EV-ORD-503`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-14 | 印刷_ボタンはブラウザの印刷機能を呼ぶ | EV-ORD-503 手順 2・3, SC-ORD-05-B01 | データ R | ページが読み込まれる前に `window.print` を、呼び出し回数を数える関数に差し替える（`page.AddInitScriptAsync`）→ `type=delivery` で開く → `#reportTitle` = 「納品書」・`#btnPrint` の表示を待ち、ネットワークが落ち着いてから要求の記録を始める → `#btnPrint` を選ぶ | `#btnPrint` がキャプション「印刷」で可視・活性（選ぶ前）。**画面上部**：`#btnPrint` が `#reportLines` より前（`ExpectBeforeAsync`）。選んだ後：`window.print` が 1 回呼ばれた。**サーバへの要求が 0 件**。画面は帳票のまま（`#reportTitle` = 「納品書」） |
| RC-15 | 印刷_印刷メディアでは操作用の要素を除く（TestCase：納品書 `delivery`／請求書 `invoice`） | EV-ORD-503 手順 1, SC-ORD-05-I01・B01・B02（印刷時は非表示）, DEC-ORD-97（表示名も除く）, 共通のヘッダ・メニュー | データ R | `type=…` で開く → （1）画面のメディアで確かめる → 印刷メディアに切り替える（`page.EmulateMediaAsync` の `Media = Print`）→ （2）確かめる → 画面のメディアに戻す → （3）確かめる | （1）`#reportType`・`#reportTypeLabel`・`#btnPrint`・`#btnBack`・`.page-header`・`.nav-side-menu` が可視。（2）これらが**すべて不可視**で、帳票の本体（`#reportTitle`・`#orderId`・`#reportLines`・`#total`）は**可視のまま**。（3）（1）と同じ（画面のメディアに戻せば再び見える＝除くのは印刷のときだけ） |
| RC-16 | 印刷_フッタのボタンも除く | EV-ORD-503（操作用の要素を除く）, DEC-ORD-64 | データ R | `type=delivery` で開く（`#reportTitle` と `#footer-buttons` が可視）→ 印刷メディアに切り替える | `#footer-buttons` が不可視（画面のメディアでは可視） |
| RC-17 | 印刷_切り替えた後の表示内容で印刷される | EV-ORD-503 入力（現在の表示内容）, EV-ORD-501 手順 7, EV-ORD-502 手順 2, SC-ORD-05-I07・I08・I14, DEC-ORD-97 | データ R | `type=delivery` で開く → 印刷メディアに切り替えて確かめる（A）→ 画面のメディアに戻す → `#reportType` で「請求書」を選ぶ → 印刷メディアに切り替えて確かめる（B）→ 画面のメディアに戻す → 「納品書」を選ぶ → 印刷メディアに切り替えて確かめる（C）→ 画面のメディアに戻す | （A）`#reportTitle` = 「納品書」、`#rowShippedDate`・`#rowShipper` が可視、`#rowDueDate` が不可視、`#reportType`・`#reportTypeLabel` が不可視。（B）`#reportTitle` = 「請求書」、`#rowDueDate` が可視で `#dueDate` = 翌月末、`#rowShippedDate`・`#rowShipper` が不可視（印刷メディアの CSS が種別による表示の規則を上書きしない）、`#reportType`・`#reportTypeLabel` が不可視。（C）（A）と同じ |

### 3.5 メインボタン

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-18 | 帳票_メインボタン | 規約：画面共通（サーバの機能トランザクションを起動しないボタン〔印刷など〕はメインボタンに含めず、フッタの 5 つがすべて disable になる画面もある。遷移だけのボタンは含めない） | データ R | `type=delivery` で開く | `#reportTitle` = 「納品書」（`Expect` で待つ）。`#contents` の中に `#btnMain1`〜`#btnMain5` が 5 つあり、すべて可視・非活性（キャプションなし）。**`#footer-buttons` の中にあり、見える**（`#footer-buttons #btnMain1`〜`#btnMain5` が可視）。`#btnPrint`・`#btnBack` は `#contents` の中で可視、`#footer-buttons` の外（`#footer-buttons #btnPrint`・`#btnBack` が 0 件） |

### 3.6 受注詳細への復帰（`EV-ORD-504`）と一覧状態

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-19 | 戻る_受注詳細へ復帰する（TestCase：納品書 `delivery`／請求書 `invoice`） | EV-ORD-504 手順 1, SC-ORD-05-I04・B02（配置＝画面上部）, 画面遷移（`SC-ORD-05` → `SC-ORD-02`：受注 ID） | データ R | `type=…` で開く（`#reportTitle` を待つ）→ `#btnBack` を選ぶ | 選ぶ前：`#btnBack` がキャプション「戻る」で可視・活性、`#contents` の中で `#footer-buttons` の外、**`#reportLines` より前**（`ExpectBeforeAsync`）。選んだ後：URL のパスが `/OrdTf/Detail`、クエリ `id` = その受注 ID。詳細が表示される（`#orderId` = その受注 ID、`#detailList` が可視、`#reportTitle` は DOM に無い）。`#messageArea` は空 |
| RC-20 | 戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される | EV-ORD-504, EV-ORD-206, 画面遷移 F-2, DEC-ORD-19, EventSpec「一覧状態の保持」（画面遷移をまたいで保持し、復帰時に復元する） | K の受注 25 件（i 番目 = `2198/01/01` + i 日。明細の無い受注でよい） | 一覧を開き K で検索 → 次へ（「2 / 2 ページ」。5 行、先頭行 = i = 5）→ 先頭行の受注 ID を選ぶ（詳細）→ `#btnDelivery`（帳票。`#reportTitle` = 「納品書」を待つ）→ 帳票の `#btnBack`（キャプション「戻る」）→ **詳細が表示されたこと（URL のパスが `/OrdTf/Detail`、`#detailList` が可視、`#btnBack` のキャプションが「一覧へ戻る」）を `Expect` で待ってから**、詳細の `#btnBack` | 一覧が表示される：`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 25 件」、一覧 5 行（先頭行 = i = 5 から i = 1。帳票を挟んでも、復元された一覧状態が保持されている） |

### 3.7 画面をまたぐ扱い（2.4。古いメッセージが残らない）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-21 | 横断_帳票を挟んでも詳細に古いエラーが残らない | EV-ORD-202 手順 1（`ERR-BIZ`）, EV-ORD-504, EV-ORD-201（初期表示）, SC-ORD-05（帳票は通常メッセージを出さない）, 規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み） | 未出荷の受注 o（顧客 K・担当者・明細 1 行）。ケース 1 の詳細の既存のケース（`詳細の編集_表示後に出荷確定されたら遷移せずエラー`）と同じ入り方 | 詳細を開き `#btnEdit` が活性になるのを待つ → テストが `ShipOrder(o)`（他の利用者の出荷確定）→ `#btnEdit` を選ぶ → 詳細にエラーが出る → `#btnDelivery` を選ぶ（帳票）→ `#btnBack` を選ぶ | `#btnEdit` を選んだ後：`ExpectRowsAsync` で **エラー 1 行（`MsgShippedEdit`）だけ**。帳票：`#reportTitle` = 「納品書」、`ExpectNoRowsAsync(#messageArea)`（空）。戻った詳細：**先に** URL のパスが `/OrdTf/Detail`・`#detailList` が可視・`#orderId` = o・`#btnBack` のキャプションが「一覧へ戻る」を待ってから、`ExpectNoRowsAsync(#messageArea)`（`MsgShippedEdit` が残っていない）、`#btnEdit` が非活性（出荷済。`EV-ORD-201` 手順 8） |
| RC-22 | 横断_帳票を挟んでも詳細の警告は1行だけで帳票には出ない | DEC-ORD-73（詳細の警告）, DEC-ORD-74（帳票は注記・警告を出さない）, EV-ORD-504, 規約：画面共通（同じ文言は重ねて出さない） | 商品 Z・商品 P。受注 1 件（送料 `5.00`）に、P（`10.00`・0・数量 2）・Z（`100.00`・0・1）を登録し、**Z を `DeleteProduct` で消す**（商品マスタに無い明細にする） | 詳細を開く → `#btnInvoice` を選ぶ（帳票）→ `#btnBack` を選ぶ | 最初の詳細：`ExpectRowsAsync` で **警告 1 行（`MsgMissing`）だけ**。帳票（請求書）：`#reportTitle` = 「請求書」、`#reportLines tbody tr` が 2 行（Z の行は商品名の欄が Z の ProductID）、`ExpectNoRowsAsync(#messageArea)`（警告を出さない）。戻った詳細：`ExpectRowsAsync` で **警告 1 行（`MsgMissing`）だけ**（消えず、重ならない） |
| RC-23 | 横断_帳票のERR_NOTFOUNDの後に次の画面へエラーが残らない | EV-ORD-501 手順 1, ERR-NOTFOUND, DEC-ORD-70, DEC-ORD-19, EV-ORD-206, 規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み） | K の受注 25 件（RC-5 と同じ） | 一覧を開き K で検索 → 次へ（「2 / 2 ページ」）→ 先頭行（i = 5）の受注 ID を選ぶ（詳細）→ テストがその受注を `DeleteOrder` で消す → `#btnDelivery`（一覧へ戻る）→ 一覧の先頭行（i = 4）の受注 ID を選ぶ（詳細）→ `#btnDelivery`（帳票）→ `#btnBack`（詳細）→ **詳細が表示されたことを `Expect` で待つ**→ 詳細の `#btnBack`（一覧） | `#btnDelivery`（消された受注）の後：一覧に `ExpectRowsAsync` で **エラー 1 行（`MsgNotFound`）だけ**、`#CustomerID` = K、「2 / 2 ページ」・「全 24 件」。i = 4 の詳細：`#orderId` = i = 4 の ID、`ExpectNoRowsAsync(#messageArea)`。帳票：`#reportTitle` = 「納品書」、`ExpectNoRowsAsync(#messageArea)`。戻った詳細：**先に詳細に替わったことを待つ（URL のパスが `/OrdTf/Detail`、`#detailList` が可視、`#orderId` = i = 4 の ID、`#btnBack` のキャプションが「一覧へ戻る」）。その後に** `ExpectNoRowsAsync(#messageArea)`（帳票の領域も空なので、替わったことを待たずに確かめると、帳票のままでも通る）。最後の一覧：`#orderList` が可視、`ExpectNoRowsAsync(#messageArea)`（`MsgNotFound` が残っていない）、`#CustomerID` = K、「2 / 2 ページ」・「全 24 件」、一覧 4 行（i = 4 から i = 1。保持された一覧状態のまま） |
| RC-24 | 横断_帳票のERR_NOTFOUNDで保持したページが無くなっていたら最終ページで戻る | EV-ORD-501 手順 1, ERR-NOTFOUND, 画面遷移 F-2・F-4, DEC-ORD-70, **DEC-ORD-96**, DEC-ORD-23・06（同じ読み。詳細の `一覧_詳細から戻るとページが無くなっていたら最終ページ` と同じ形） | K の受注 41 件（i 番目 = `2198/01/01` + i 日。明細の無い受注でよい。20 件ずつで 3 ページ、3 ページ目は 1 件） | 一覧を開き K で検索 → 最後へ（`#btnPageLast`。「3 / 3 ページ」・「全 41 件」、一覧 1 行 = i = 1）→ その受注 ID を選ぶ（詳細。`#orderId` を待つ）→ テストが `DeleteOrder`（最終ページの 1 件を他の利用者が消す）→ `#btnDelivery` → 一覧で `#btnPagePrev` を選ぶ | 一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（エラー 1 行だけ）、`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行（i = 21 から i = 2）。**保持しているページ番号も最終ページ**（DEC-ORD-96）：続けて `#btnPagePrev` を選ぶと「1 / 2 ページ」（画面が持つページ番号が消えた 3 のままなら「2 / 2 ページ」になる。Session の一覧状態の値は、総ページ数が同じ間は画面から見分けられないので確かめない） |
| RC-25 | 横断_帳票のERR_NOTFOUNDと0件の知らせが両方出る | 規約：画面共通（同時に当たるメッセージをすべて出す）, EV-ORD-501 手順 1, ERR-NOTFOUND, DEC-ORD-70, EV-ORD-101 手順 7, DEC-ORD-02・17 | 顧客 K（受注の無い顧客）に受注 1 件 x（`2198/03/01`） | 一覧を開き K で検索（1 行）→ x の受注 ID を選ぶ（詳細。`#orderId` = x を待つ）→ テストが `DeleteOrder(x)` → `#btnDelivery` | 一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), InfoRow(MsgNone))`（**エラーと 0 件の知らせの 2 行**。順に依らない）。`#CustomerID` = K、`#pageInfo` = 「1 / 1 ページ」、`#totalCount` = 「全 0 件」 |

- 追加：**25 メソッド・31 テストケース**（TestCase：RC-4 が 2、RC-5 が 2、RC-12 が 2、RC-13 が 2、RC-15 が 2、RC-19 が 2。残りは 1 メソッド 1 ケース）。**新しいクラス `OrdTfReportScreenTests` は 23 メソッド・27 ケース、`OrdTfDetailScreenTests` に足すのは RC-12・RC-13 の 2 メソッド・4 ケース**。ケース 2 の 17 メソッド（21 ケース）は、すべて起こした（2.2 の表。内容を変えたのは RC-4・5・12・14・19 の 5 メソッドで、RC-1 は出荷日の時刻と宛先の期待の強さも違う）。足したのは 8 メソッド（RC-8・10・17・21・22・23・24・25）。TestCase の増加は RC-4・5（納品書・請求書の両方）。

## 4. 作らないケースと理由

受注一覧の作らないケース（`ERR-DB`〔`DEC-CMN-07`〕・`PRE-DB`・システム エラー、未ログインの挙動など）と同じ。加えて次を作らない。

| 対象 | 理由 |
| --- | --- |
| 受注 ID が無い・数値でない・帳票種別が不正のとき（`PRE-PARAM` の違反） | DEC-ORD-71：定めない（実装に任せ、期待にしない。DEC-ORD-21 と同じ読み）。画面の操作からは起こらない |
| 帳票の合計（`#total`）の強調 | DEC-ORD-72：定めない。`#total` の class（`fw-bold` の有無）は、どのケースも期待にしない（目で見る確認に任せる） |
| ブラウザの印刷のダイアログそのものの操作、実際の印刷の結果（用紙・改ページ） | 範囲外（対象の仕様）。`window.print` を呼んだことと、印刷メディアで操作用の要素が除かれることまでを確かめる |
| 印刷の除外が `_Layout.cshtml`・共通の CSS で行われているか | 実装の決定（1.1 に条件として書いた。境界から見えない）。段 4 のレビューで見る |
| ページ下端の `<footer class="footer">`（Powered by …）が印刷に出るか | 仕様が除くと挙げていない（`EV-ORD-503` 手順 1 は「画面共通のヘッダ・メニュー」。フッタ部のメインボタンは `DEC-ORD-64` で別に決まった） |
| `#reportType` の選択を B層で確かめること | 帳票種別は B層の入力でない。表示の切替は E2E（RC-11・17） |
| 金額の丸め・支払期限の境界（月末・閏年・年またぎ）・発行日が当日・読むだけで DB を更新しない | B層のテストで確かめ済み（`OrdTfReport_*`）。E2E は当日を基準に期待する（RC-1・2・11・17）。対象の仕様「E2E で境界を確かめる必要は無い」 |
| 同じ商品名の明細の並び | 仕様が「商品名の昇順」だけで、同名の並びを決めていない。テストは名前の異なる商品を使う |
| 帳票のサーバ側の生成・保存・非同期処理が無いこと | B層は「読むだけで…」で DB の状態を見る。ファイル出力・非同期は境界から観測できない |
| 詳細の B04・B05 を押したときの確認ダイアログ | 仕様に無い（`EV-ORD-204` は確認なしで遷移） |
| `SC-ORD-05-I01` の必須の**検証** | 空の選択肢が無い（RC-1）ので、検証は起こらない。表示名「帳票種別＊」は `DEC-ORD-97` で決まり、RC-1・RC-2・RC-15・RC-17 の期待に入れた |
| 詳細の出荷ダイアログ・保存の後に消えた受注の一覧のメッセージ（`DEC-ORD-91`〜`95`） | 帳票は詳細へ行を運ばない（2.4 の X-7）。前の回のケースが守っている |

## 5. 仕様の決定（D-1・D-2 は答え済み。決めた者：代行。決定記録に記録された）

**答え**（どちらも推奨のとおり）：D-1：GO（1。最終ページ。保持しているページ番号も最終ページ）→ **DEC-ORD-96**／D-2：GO（1。表示名「帳票種別＊」を出し、印刷では表示名も除く）→ **DEC-ORD-97**。決定記録（NorthwindDbSampleSpec@1ef3ca8）の「決定」の欄を読み、この文書の期待と合うことを確かめた。下の表は問いの記録。

| # | 仕様の ID | 問い | 選択肢（間引かない） | 推奨と理由 | 影響するケース |
| --- | --- | --- | --- | --- | --- |
| D-1 | EV-ORD-501 手順 1（`ERR-NOTFOUND`）, 共通仕様 4 節「検索条件の保持」, 画面遷移 F-2・F-4, DEC-ORD-70・23・06・02 | 帳票の `ERR-NOTFOUND` で受注一覧へ戻るとき、保持した一覧状態の**ページが無くなっていたら**（最後のページの最後の 1 件の帳票を開いたときに、その受注が消えていた）、何を表示するか。DEC-ORD-70 は「保持された一覧状態で戻る（DEC-ORD-28 と同じ）」と決めたが、ページが無くなったときは書いていない。DEC-ORD-23 は「復帰・削除で一覧へ戻ったとき」に最終ページと決めたが、`ERR-NOTFOUND` の戻り（帳票）に当てるかは書いていない（詳細の `ERR-NOTFOUND` についても、ページが無くなったケースは作っていない） | 1. 最終ページ（DEC-ORD-23・06 と同じ。取り直した総ページ数の最終ページを表示する）／ 2. 1 ページ目 ／ 3. 定めない（実装に任せ、テストの期待にしない） | 1。`Back` が復元して再検索する経路は、復帰・削除・`ERR-NOTFOUND` で同じ（`EV-ORD-101` 手順 3）。DEC-ORD-70 が `ERR-NOTFOUND` の戻りを「一覧から出て戻ること」（復帰）に当たると決めており、DEC-ORD-23 の理由（表示と保持しているページ番号が食い違わない）がそのまま当たる。低リスク（今の `Back` は B層が最終ページにするので、実装は 1 の見込み） | RC-24（1 なら作る。2 なら期待を変えて作る。3 なら作らない） |
| D-2 | SC-ORD-05-I01（必須○。表示名「帳票種別」）, HLD/Common.md 4 節「必須項目：表示名の末尾に＊を付す」, EV-ORD-503 手順 1（I01 を印刷対象から除く）, DEC-ORD-88 | 帳票種別（I01）は画面定義書で必須「○」だが、表示名に「＊」が無い。画面に表示名（ラベル）を出すか、出すなら末尾に「＊」を付けるか（DEC-ORD-88 は `SC-ORD-03-I16` の単価・割引率だけを決めた）。印刷の対象から除くときに、表示名も除くか | 1. 表示名「帳票種別＊」を出す（DEC-ORD-88 と同じ読み。画面定義書の書き漏れと読む）／ 2. 表示名を出さない（ドロップダウンだけ。「＊」も無い）／ 3. 表示名「帳票種別」を出し、「＊」は付けない（画面定義書のとおり）／ 4. 定めない（実装に任せ、期待にしない） | 1。共通仕様 4 節は必須項目すべてを対象にしており、DEC-ORD-88 と同じ形（必須○で表示名に「＊」が無い）。印刷では、ドロップダウンと表示名はひとまとまりの操作用の要素なので、**表示名も印刷の対象から除く**（`EV-ORD-503` 手順 1 は I01 を除く）を推奨（ドロップダウンだけ除くと、印刷に「帳票種別＊」だけが残る） | 1 なら RC-1・RC-2 に表示名の期待を足し、RC-15・RC-17 の「除く対象」に表示名を足す。3 なら表示名の期待だけ。2・4 ならケースを足さない。いずれも、決まるまで作らない |

### 5.1 D-1・D-2 の背景・選択肢ごとの結果・記録先

- **D-1**：答え 1。RC-24 を作る（3.7）。根拠は DEC-ORD-96。DEC-ORD-96 は「保持しているページ番号も最終ページ」まで決めたので、RC-24 は「前へ」で保持ページが最終ページから動くことまで確かめる。
- **D-2**：答え 1。RC-1・RC-2 に表示名の期待、RC-15・RC-17 に印刷で除く対象の追加（3 章）。根拠は DEC-ORD-97。表示名の id `#reportTypeLabel` は実装の決定（1.2）。

## 6. 段 2 の見込み（予定。HEAD の実装で流して確かめ、実際の値は段 2 の報告に書く）

- **Red の土台**：`Controllers\OrdTfController.cs` に `Report`（GET。ビューを返すだけ。`ERR-NOTFOUND` の分岐も段 4）、`Views\OrdTf\Report.cshtml`（`@section HeaderScriptsSection`・`FooterScriptsSection` だけの空のビュー。**UTF-8 BOM 付き**。`MVC_Sample.csproj` に `Content Include`）を置く（ビルドが通り画面を開ける最小の土台。要素なし）。詳細に `#btnDelivery`・`#btnInvoice` は置かない（置くと RC-12・13 が最初から通る）。
- **最初から通りうるケース**：なし（予定）。RC-4・5 は土台の `Report` が一覧へ移らなければ最初の `Expect`（`#orderList`）で落ちる。RC-12・13（`OrdTfDetailScreenTests` に足す）は `#btnDelivery` の `Expect` で、RC-21・22・23・24・25 は帳票の `#reportTitle`（RC-25 は `#orderList` の可視か `ExpectRowsAsync` の 2 行）の `Expect` で落ちる（RC-21〜25 の詳細・一覧の確かめは、帳票の前の部分は HEAD で通る）。ケースが最初から通ってしまったら、段 2 の報告に書き、壊す確かめで実装を見ていることを確かめる（`TESTING.md` 4）。
- **不確かなこと（段 2 で実測して書く）**：(a) RC-15 の（1）で、ケース 1 のレイアウトの `.page-header`・`.nav-side-menu` が画面のメディア（既定の viewport）で可視か（可視でなければ、写し元の期待が成り立たない。ケース 2 では可視）。(b) RC-21 の `詳細の編集…` の入り方が既存のケースと同じに動くか（`#btnEdit` → `EditStart`（GET）→ 詳細へ戻り、エラーが `TempDetailMessage` で運ばれる）。(c) RC-8 の `AddressGap.MaxGap` を `#shipTo` に使う（ケース 1 の詳細の `#customerAddress` と同じ使い方）。
- **テストのファイル**：`MVC_Sample\MVC_Sample.E2ETests\OrdTfReportScreenTests.cs`（新規）と、`OrdTfDetailScreenTests.cs`（RC-12・RC-13 の 2 メソッドを**足すだけ**。既存のメソッドは変えない）。ほかの既存のテストのファイルは変えない。`TestData.cs` は足さない。
- **段 2 の流し方**：全件の流しは 1 回だけ（0 章）。Red を確かめるのは新しいクラスと、`OrdTfDetailScreenTests` の RC-12・13（`--filter "FullyQualifiedName~OrdTfReportScreenTests|FullyQualifiedName~帳票ボタン"` など。1 回だけ起動する）。段 4 の後に、`OrdTfReportScreenTests` と、詳細に触れる `OrdTfDetailScreenTests`・`OrdTfShipScreenTests`（と、ほかのクラス）を、クラスごとに 1 回ずつ流す（直列。重ねない）。
- **件数の確かめ**：段 2・段 4 の前後に `scripts/db-counts.ps1` を取る（0 章）。この段の始め（試しに流す前）の値：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値どおり。2026-12-07）。
