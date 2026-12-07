﻿# テスト仕様：受注帳票プレビュー・ケース 3 OrdTfReportCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@1ef3ca8（ブランチ proxy/ord-management。決定記録の DEC-ORD-96・97 を含む。本文 `HLD/Common.md`・`HLD/UI_FlowList.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-01〜97〕・`LLD/Decisions/Common.md`〔DEC-CMN-01〜15〕を合わせて読んだ。食い違うときは決定記録が正。全件の題と対象を読み、帳票・その呼び出し元（詳細の `B04`・`B05`）・帳票とほかの画面の行き来に当たるものは決定の全文を読んだ。2 章に 1 件ずつ当たるか・当たらないかを書いた。`LLD/ImplementationNotes*`〔実装の記録〕はテストの根拠にしないので、期待に使っていない）
規約：`docs/spec/cmn-framework.md` の「画面共通」「WebForms」（VerifyCaTddForOT@e7d1d40。`cmn-framework.md` の最後の変更は 01321ee）、`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfReportCase13.md`（対象の仕様）、`docs/plan/cmn-testfirst.md` の「B層を共用する構成」、スキル `opentouryo-layer-p-webforms-screen`・`-event`・`opentouryo-screen-transition`
前の回のテスト仕様：[受注一覧（ケース3）](./test3-testfirst-OrdTf-webforms-tests.md)・[受注詳細（ケース3）](./test3-testfirst-OrdTfDetailCase13-webforms-tests.md)・[受注詳細（登録・編集）（ケース3）](./test3-testfirst-OrdTfEditCase13-webforms-tests.md)・[出荷ダイアログ（ケース3）](./test3-testfirst-OrdTfShipCase13-webforms-tests.md)・[メッセージの重なり（ケース3）](./test3-testfirst-OrdTfMessagesCase13-webforms-tests.md)（承認・実装済み。**この文書はその上に足す**。書いていないケースは変えない）。
形の参考：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfReportCase13-mvc-tests.md)（**形の参考だけ。期待は仕様（本文と決定記録）と規約から起こした。ケース 1・2 の実装は根拠にしていない**。写したケースは、2.2 の表で、このケースの仕様・規約・Web Forms の作りに照らして 1 件ずつ突き合わせた）。決定のレポート：[test3-testfirst-OrdTfReportCase13-decisions.md](./test3-testfirst-OrdTfReportCase13-decisions.md)（司令役が書く。決定 1・2 はケース 1 の段 1 で決まり〔DEC-ORD-96・97〕、この文書に当てた）

対象：`SC-ORD-05`（`I01`〜`I14`、`B01`・`B02`）、`SC-ORD-02` の `B04`・`B05`、`EV-ORD-501`〜`504`、`EV-ORD-204`、帳票と詳細・一覧の行き来（画面遷移 F-2・F-4、「一覧状態の保持」、共通メッセージ領域の古いメッセージ）。
範囲外は対象の仕様のとおり（ほかのモジュールの帳票、ブラウザの印刷のダイアログそのものの操作、ケース 1・2、Windows Forms、`footerScreen.master`・共通の JS・CSS の変更）。**B層・SQL・`Shared\` は変えない**（`OrdTfReport` は `Shared\Business\OrdTfBusiness.cs` に作成済みで、`DEC-ORD-65`〜`75` まで追随済み。B層のテストは `Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` の `OrdTfReport_*`）。

> **この回の根拠の ID**：`EV-ORD-204`・`501`〜`504`・`202`・`201`・`206`・`101`（手順 3・7）、`SC-ORD-05-I01`〜`I14`・`B01`・`B02`、`SC-ORD-02-B04`・`B05`、画面遷移 F-2・F-4、`EMP-T1`、`ERR-NOTFOUND`、共通仕様 3・4・7 節、決定記録（`DEC-ORD-02`・`17`・`19`・`20`・`64`〜`70`・`73`〜`75`・`96`・`97`、`DEC-CMN-01`〜`03`）、規約（「画面共通」のメインボタン・サーバの機能トランザクションを起動しないボタン〔印刷〕・同時に当たるメッセージ）。規約を根拠にするケースは、根拠の列に「規約：…」と書く。
> **決めた者**：`DEC-ORD-64`〜`72` は代行（`66` は作者が決め直した）、`73`〜`75` は作者、`96`・`97` は代行。**この文書で新しく人に上げる仕様の決定は無い**（5 章。種別の切替と印刷の除外は、規約・仕様の適用で足りた）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\` の新しいクラス `OrdTfReportScreenTests` と、**詳細に足すケース RC-12・RC-13 は、作成済みのクラス `OrdTfDetailScreenTests` に足す**〔対象の仕様の「名前（固定）」。既存のメソッドは変えない〕）。あわせて、温め（WU-1）に帳票の 1 画面を足す（0 章の最後の項目）。P層の作成（`Aspx\OrdTf\OrdTfReport.aspx`・`.aspx.cs`・`.aspx.designer.cs`〔新規〕、`Aspx\OrdTf\OrdTfDetail.aspx`・`.aspx.cs`・`.aspx.designer.cs`〔`#btnDelivery`・`#btnInvoice` を足す〕、`WebForms_Sample.csproj` への登録）は段 4。**B層・SQL・`Shared\`・`footerScreen.master` は変えない**（B層に足りないものは見つからなかった〔画面が使う戻り値のメンバ `ShipToText`・`IssueDate`・`DueDate`・`Lines`・`MissingProduct` などは作成済み〕ので、B層のテストは流さなくてよい。変えたときは、B層のテストを net10.0 → net48 の順に全件流す）。
- **`WebForms_Sample.csproj` は非 SDK 形式**（`Content Include` に `.aspx`、`Compile Include` に `.aspx.cs`・`.aspx.designer.cs`〔`DependentUpon`〕を持つ）。段 2 の土台で `OrdTfReport.aspx`（と `.aspx.cs`・`.aspx.designer.cs`）を登録する（登録しないと、ビルドに入らず、`CodeBehind` が見つからない）。`WebForms_Sample.E2ETests.csproj` は SDK 形式なので、新しいクラスのファイルは自動で入る。
- **新規の `.aspx`・`.aspx.cs` は UTF-8 BOM 付き**で書き（`AGENTS.md`「MS 系開発ツールの落とし穴」）、**書いた後に BOM を確かめる**。`.aspx` はビルドで検証されないので、段 4 は `aspnet_compiler` で事前検証する（計画に書く）。
- テストのプロジェクト・アプリの起動（IIS Express・空きポート）・ログイン（`/Aspx/start/login.aspx`）・ブラウザ（Edge）・日付の範囲（E2E は 2198 年。B層のテストは 2199 年）・並行実行・待ち時間（`Expect` は 5 秒、ナビゲーションは 60 秒）は、前の回のとおり（新しいプロジェクトは作らない）。補助メソッド（`Loc`・`SelectAsync`・`ClickAsync`・`OpenListAsync`・`OpenDetailAsync`・`OpenReportAsync`・`OpenAndSearchAsync`・`ClickOrderIdAsync`・`ClickEditAsync`・`ExpectListAsync`・`ExpectPageAsync`・`ExpectBeforeAsync`・`ExpectDefaultListAsync`・`Long`〔60 秒の待ち〕など）は、**既存のクラス（`OrdTfDetailScreenTests`・`OrdTfScreenTests`）の private と同じ形で、新しいクラスの中に置く**（共有の補助クラスは足さない。既存の `TestData`・`MessageRows`・`AddressGap`・`QualityAttributes.Basis` はそのまま使う）。
- 画面は、受注一覧のログインの後に、`/Aspx/OrdTf/OrdTf.aspx`（一覧）・`/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>`（詳細）・`/Aspx/OrdTf/OrdTfReport.aspx?id=<受注 ID>&type=<delivery｜invoice>`（帳票）で開く。
- **設定（`WebForms_Sample\WebForms_Sample\app.config`・`Web.config` の実物を読んだ）**：
  - `FxDoubleTransmissionCheck` = `on`（app.config 41 行）：基底クラスがフォームの `onSubmit` に `return Fx_OnSubmit();` を付ける（ポストバックする帳票・詳細のボタンが対象）。
  - `FxScreenTransitionMode` = `off`（同 51 行）：**`FxScreenTransitionCheck` = `on`（53 行）は効かない**（主スイッチが `off`）。UOC が返す文字列は URL。`ScreenTransitionMethod` = `2`（147 行。Redirect）なので、ポストバックの後の遷移は**アドレスが変わる**。この回は遷移の制御を使わない。
  - `FxPrefixOfButton` = `btn`（9 行）：`btn` で始まる id の**サーバ コントロール**のボタンは `Click` が自動結線される（`WebCustomButton` でないと `ControlTypeError`）。サーバ コントロールでない `<a>`・`<button type="button">` は結線されない。
  - `Web.config`：`sessionState` は `mode="StateServer"`（65 行。**Session に入れる値は直列化できること**）。`customErrors` は `RemoteOnly`（194 行）。
- 表示のメッセージ・文言は仕様の文言そのまま（`DEC-CMN-01`：メッセージ ID は実装で決め、テストは文言で確かめる）。この回で期待にする文言（定数にする）：
  - `MsgNotFound` =「対象のデータは存在しません。」（共通仕様 7 節 `ERR-NOTFOUND`）
  - `MsgMissing` =「商品マスタに無い商品の明細があります。」（`DEC-ORD-73` の決定の文言そのまま。詳細だけ）
  - `MsgShippedEdit` =「出荷済の受注は編集できません。出荷を取り消してから編集してください。」（`EV-ORD-202` 手順 1。`ERR-BIZ`）
  - `MsgNone` =「該当するデータがありません。」（`EV-ORD-101` 手順 7。RC-25）
- **この回の画面は DB を書き換えない**（`EV-ORD-501` 手順 8）。テストが期待を決めるための受注・明細・顧客・担当者・配送業者・商品は、**テストが自分で作り、後片付けで消す**（既存の `TestData`。足さない。落ちても `TearDown` の `CleanUp` で消す）。Northwind2 の既存の行は書き換えない。画面が DB を変えない確かめは B層のテストに任せ、E2E では繰り返さない。
- **件数の確かめ**（テスト仕様の範囲外。計画に書く）：**`powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`** を、**テストを流す前と後に**取る。**始めの値**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と、**在庫の合計と未出荷の件数が同じか**を必ず見る（受注 ID の最大〔始め 11077〕は IDENTITY で進むので比べない）。テストが落ちても、後片付けで消えていること。段 1 の始めの値：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（2026-12-07。読むだけで、テストは流していない）。
- **流し方**：全件の流しは **1 回だけ**起動する。起動の前に、同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめ、**重ねて起動しない**（重なると結果は無効。強制終了すると後片付けが流れず、テストのデータが残る。残ったら自分で消さず、残った行と消す SQL の案を書いて止まる）。**Web Forms の E2E は、始めに温め（WU-1）が走る**。E2E を流したら、**揺れ（`TimeoutException` など期待以外の失敗。Web の組み直しの直後の温めの時間切れを含む）と、その流しの間にこのリポジトリの外の E2E のプロセスと重なったか**を、時刻付きで報告に書く。
- **温め（WU-1）に帳票を足す**（テストの補助。`AppHost.cs` の `WarmUpAsync` の画面の一覧に 1 行足す。既存の 4 行は変えない）：「帳票」`/Aspx/OrdTf/OrdTfReport.aspx?id=0&type=delivery`（存在しない受注 ID。一覧へ戻る）。**待つ要素の選択子は付けず、読み込み（`GotoAsync`）の完了だけを待つ**（段 2 の土台の `OrdTfReport.aspx` は要素の無い空の画面で、一覧へ移らない。選択子を付けると、土台のままでは温めが落ちて Red が全件の別の理由で落ちる）。目的：帳票の最初のアクセスの動的コンパイル（`.aspx`・コード ビハインド）を、各テストの待ちの外へ出す（コンパイルの待ちで `Expect` の 5 秒が切れるのを防ぐ。各テストの待ちの値は変えない）。
- **期待値の変更は無い**（2.3。足すだけ。トレーラー `Expectation-Change:` は要らない）。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

仕様が決めていない「画面の URL・id・class」と、テストの補助。仕様の振る舞いは変えない。**ケース 1・2 とは別の実装なので、Web Forms の作りに合わせて固定する**（id は同じ形にそろえる）。

### 1.1 P層（Web Forms）の URL と動き

| 対象 | 指定 |
| --- | --- |
| 帳票プレビュー（`SC-ORD-05`） | GET `/Aspx/OrdTf/OrdTfReport.aspx?id=<受注 ID>&type=<delivery｜invoice>`（`delivery` = 納品書、`invoice` = 請求書。遷移パラメータ＝`EV-ORD-204` の受注 ID・帳票種別）。**URL を直接開ける**。`ERR-NOTFOUND`（`EV-ORD-501` 手順 1）は、**エラーを Session の一覧向けの入れ物へ積んで、`/Aspx/OrdTf/OrdTf.aspx?back=1` へ Redirect する**（既存の詳細の `ERR-NOTFOUND`〔`DEC-ORD-28`〕と同じ運び方。保持された一覧状態で戻る＝`DEC-ORD-70`。メッセージの運び方は計画で決める。テストは `#messageArea` の表示で確かめる） |
| 詳細の納品書・請求書（`SC-ORD-02-B04`・`B05`） | `#btnDelivery`＝キャプション「納品書」、`#btnInvoice`＝キャプション「請求書」。**`<a>`（`href` に帳票の URL）か、`WebCustomButton`（ポストバックして Redirect）のどちらでもよい**（実装の決定。`btn` で始まる id なので、サーバ コントロールにするなら `WebCustomButton`。`<input>` の入力欄は足さない〔1.2 の入力欄 0 個の確かめが入力欄としない `submit`・`button` 以外は数える〕）。画面上部（`#btnEdit`・`#btnShip` と同じ `<div>`）。`#contents` の中で `#footer-buttons` の外。常時活性。選ぶと `/Aspx/OrdTf/OrdTfReport.aspx?id=<その受注>&type=delivery｜invoice` へ移る（`EV-ORD-204`。確認ダイアログは無い）。**詳細は受注を読み直さない**（`EV-ORD-204` は検証なし。`ERR-NOTFOUND` は遷移先の `EV-ORD-501`＝帳票が扱う。ボタンを選んだ後に、帳票の URL への GET が出る。`<a>` でも、`WebCustomButton` から Redirect する作りでも出る。**詳細のポストバックで受注を読み直して一覧へ戻す作りは仕様に合わない**）。**テストは POST の有無・回数を期待にしない**（どちらでも通る） |
| 戻る（`SC-ORD-05-B02`） | `#btnBack`（キャプション「戻る」）。`/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>` へ移る（`EV-ORD-504`）。`<a>`（`href`）か `WebCustomButton` のどちらでもよい。保持された一覧状態は変えない |
| 種別の切替（`EV-ORD-502`） | `#reportType` の選択の変更で、帳票タイトル・出荷日・配送業者・支払期限の表示を切り替える。**クライアント側（JavaScript）だけで切り替えてもよいし、ポストバックして画面の状態（ViewState など）から再描画してもよい**（実装の決定。仕様は「受注データは再取得しない（DB アクセスを行わない）」〔`EV-ORD-502` 手順 3〕。**サーバへの要求の有無は決めていない**）。**どちらでも通る確かめにする**：切替の間に他の利用者が DB を書き換えても、表示の値が変わらない（RC-11）。**要求の数は期待にしない**（ケース 1 は JavaScript だけの作りで 0 件を確かめたが、それは仕様が決めたことでなく、そのケースの作り）。URL のパスは帳票のまま。切替後に、種別によらない項目（受注 ID・宛先・明細・金額）は変わらない |
| 印刷（`EV-ORD-503`） | `#btnPrint` の選択で `window.print()` を呼ぶだけ。**サーバへ要求を出さない**（手順 3「サーバ側での帳票生成・保存・非同期処理は行わない」。`<button type="button">`・`OnClientClick="window.print(); return false;"` など。**ポストバックする `WebCustomButton` をそのまま置かない**）。**印刷の対象から除く**（手順 1）は、CSS の `@media print`（印刷メディアで `display: none`）で行う。除く対象：`#reportType`・`#reportTypeLabel`・`#btnPrint`・`#btnBack`・`#footer-buttons`・画面共通のヘッダ（`.page-header`）・メニュー（`.nav-side-menu`）。**マスタ ページ（`footerScreen.master`）・共通の CSS・共通の JS を変えず**、この画面の中（コンテンツ ページの `cphHeaderScripts`〔マスタの `<head>` で描画される〕）に `<style>` で置く。変えるなら報告の冒頭に書く（`QUALITY.md` 1 節）。**できないときは、規約の適用として人に上げる**（できる見込み：マスタが `.page-header`・`.nav-side-menu`・`#footer-buttons` を持つことを確かめた） |
| 送信 | 帳票は GET が基本（状態を変える要求が無い）。種別の切替をポストバックにするなら、その POST は DB を読まない |

- 一覧状態（Session の保持）は、帳票は書き換えない。`ERR-NOTFOUND` のときも、保持された一覧状態で一覧を再検索する（`back=1`）。
- 受注 ID が無い・数値でない、帳票種別が `delivery`・`invoice` でないときは `DEC-ORD-71`（定めない。実装に任せ、期待にしない）。
- **詳細向けの Session の入れ物（`OrdTfDetailNotice`）には、帳票の操作で何も積まない・読まない**（帳票の通常の表示は `#messageArea` が空。`ERR-NOTFOUND` だけが一覧向けの入れ物に積む）。

### 1.2 画面の id・class

**受注帳票プレビュー（`SC-ORD-05`。`/Aspx/OrdTf/OrdTfReport.aspx`）**。サーバ コントロールは `ClientIDMode="Static"` で、画面定義の id のまま出す（詳細と同じ）。マスタ ページは `footerScreen.master`。

| 対象 | 指定 |
| --- | --- |
| 帳票種別（I01） | `<select id="reportType">`（`DropDownList`）。`option` は 2 つ（テキスト「納品書」`value="delivery"`、「請求書」`value="invoice"`。この順）。遷移パラメータの種別が選択されている。空の選択肢は無い。**表示名 `#reportTypeLabel`（テキスト「帳票種別＊」。必須○。DEC-ORD-97）が `#reportType` と並んで可視** |
| 帳票タイトル（I02）・発行日（I03）・受注 ID（I04）・宛先（I05）・受注日（I06） | `#reportTitle`・`#issueDate`・`#orderId`・`#shipTo`・`#orderDate`（テキスト＝値。NULL は空。**DB から来る文字列は `HtmlEncode` して出す**〔`Label.Text` はエンコードしない〕） |
| 出荷日（I07） | 値 `#shippedDate`。**キャプションと値を含む行 `#rowShippedDate`**（納品書のとき可視、請求書のとき不可視。**値が空でも行は可視**＝Playwright は空の要素を不可視と見なすので、表示の確かめは行で行う）。種別による不可視は、`display:none`・`hidden`・要素を出さない（`Visible="false"`）のどれでもよい（テストは `ToBeHiddenAsync`〔無い要素も通る〕と `ToBeVisibleAsync` で確かめる） |
| 配送業者（I08） | 値 `#shipperName`、行 `#rowShipper`（出荷日と同じ） |
| 担当者名（I09） | `#employeeName`（「姓 名」。`EMP-T1`。担当者が無いとき空） |
| 明細一覧（I10。規約「WebForms」：一覧は `GridView`） | `<table id="reportLines">`（`thead th` が 6 列：商品名・単価・割引率・価格・数量・明細金額。`tbody tr` が明細 1 行。セルは左から 商品名・単価・割引率・価格・数量・明細金額）。商品名の昇順（商品マスタに無い明細は末尾に `ProductID` の昇順。`DEC-ORD-75`）。**空のセルは空白だけ**（`GridView` は空文字を `&nbsp;` で出す。テストは `^\s*$` で確かめる）。明細が 0 行のとき `#reportLines` を出すか（`GridView` は空のデータ ソースだと表を出さない）は決めない（RC-3 は `tbody tr` の数 0 だけを見る） |
| 小計・送料・合計（I11〜I13） | `#subtotal`・`#freight`・`#total`。金額は通貨記号なしの千区切り＋小数 2 桁（`1,186.50`）、割引率は百分率（`0.15` → `15%`）、送料 NULL は空。強調の class は期待にしない（`DEC-ORD-72`） |
| 支払期限（I14） | 値 `#dueDate`、行 `#rowDueDate`（請求書のとき可視、納品書のとき不可視） |
| 日付 | `yyyy/MM/dd`（時刻は出さない。共通仕様 4 節） |
| 印刷（B01） | `#btnPrint`（キャプション「印刷」。`#contents` の中で `#footer-buttons` の外〔画面上部。明細一覧より前〕。常時活性。1.1） |
| 戻る（B02） | `#btnBack`（キャプション「戻る」。`#contents` の中で `#footer-buttons` の外〔画面上部。明細一覧より前〕。常時活性） |
| 共通メッセージ領域 | `#messageArea`（常にある。正常な表示では空。受注一覧・詳細と同じ形：`<div id="messageArea" runat="server">`、1 件 1 行、種類は行ごとの class、領域自身は class を持たない） |
| メインボタン（フッタの 5 つ。`footerScreen.master` の `#btnMain1`〜`#btnMain5`。`#contents` の中の `#footer-buttons`） | すべて非活性（マスタの既定のまま。**キャプションは期待にしない**〔既定の「－」でも空でもよい〕）。印刷・戻るは含まない（2.1） |

**受注詳細（`SC-ORD-02`。`/Aspx/OrdTf/OrdTfDetail.aspx`）への追加（既存の指定は変えない）**

| 対象 | 指定 |
| --- | --- |
| 納品書（B04）・請求書（B05） | `#btnDelivery`・`#btnInvoice`（1.1 のとおり。画面上部の `#btnEdit`・`#btnShip` と同じ並びで、明細一覧より前） |

## 2. 洗い出し（段 1 で行った。対象の仕様の「決定記録はすべて当てる」「画面をまたぐ扱い」「足すボタンに触れる既存の期待」）

### 2.1 決定記録の 1 件ずつ（DEC-ORD-01〜97・DEC-CMN-01〜15）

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
| DEC-ORD-73 | 商品マスタに無い明細が 1 行以上あれば、**受注詳細**の共通メッセージ領域に警告 1 つ | RC-22 |
| DEC-ORD-74 | 帳票の商品名の欄は `ProductID` の値だけ。注記・警告は出さない | RC-9、RC-22 |
| DEC-ORD-75 | 商品マスタに無い明細は、商品名のある明細の後に `ProductID` の昇順 | RC-9 |
| DEC-ORD-19 | 詳細へ行くときに保持する検索条件は、最後に実行した検索の条件（帳票を挟んでも保たれる） | RC-20、RC-5、RC-23 |
| DEC-ORD-20 | 一覧を直接開いたときは既定の一覧（保持が無いとき） | RC-4 |
| DEC-ORD-96 | 帳票の `ERR-NOTFOUND` で一覧へ戻るとき、保持しているページが無くなっていたら最終ページ（保持しているページ番号も最終ページ。DEC-ORD-23 と同じ） | RC-24 |
| DEC-ORD-97 | 帳票種別の表示名「帳票種別＊」を出し、印刷では表示名もドロップダウンと一緒に除く | RC-1・RC-2、RC-15・RC-17 |
| DEC-ORD-02・17 | 0 件でも 1 ページ目は残り、0 件の知らせ（情報）を出す。帳票の `ERR-NOTFOUND` で戻った一覧が 0 件になるとき、エラーと 0 件の知らせの 2 行が出る | RC-25 |
| DEC-CMN-01 | メッセージは文言で確かめる | 全ケース |
| DEC-CMN-02 | 明細が無い受注の小計は 0 | RC-3 |
| DEC-CMN-03 | 送料が NULL のときは 0 として合計に加える（`#freight` は空、`#total` は小計どおり） | RC-3 |

**当たらない**（ケース 1 の表と同じ読み。Web Forms の作りで変わるものは無い）

| 決定 | 理由 |
| --- | --- |
| DEC-ORD-01・03〜05・07〜16 | 一覧の検索・ページ・並べ替え・検索条件の入力（帳票は一覧の操作を持たない） |
| DEC-ORD-18・45 | 顧客住所の連結（詳細・編集）。帳票の宛先は `DEC-ORD-65` |
| DEC-ORD-21 | 詳細の URL。帳票は `DEC-ORD-71` |
| DEC-ORD-22 | 削除の完了メッセージ（帳票に削除は無い） |
| DEC-ORD-24・25・26・46 | 詳細・編集の小計・割引率・価格の表示。帳票は `DEC-ORD-66`・`68`・`69` が決めた |
| DEC-ORD-23・06 | 復帰・削除の最終ページ。帳票の `ERR-NOTFOUND` には `DEC-ORD-96` が当てると決めた（RC-24） |
| DEC-ORD-27・28 | 詳細の状況の判定・詳細／削除の `ERR-NOTFOUND` の一覧状態。帳票は `DEC-ORD-70` |
| DEC-ORD-29〜44・47〜49・83・84・89・90 | 受注詳細（登録・編集）の入力・検証・保存・警告 |
| DEC-ORD-88 | 登録・編集の列見出しの「＊」。帳票種別の「＊」は `DEC-ORD-97` |
| DEC-ORD-50〜63・85 | 一覧の出荷ボタン・出荷ダイアログ |
| DEC-ORD-76・77・79・82 | 編集・出荷ダイアログの商品マスタに無い明細、警告の重なりと消す時機（帳票は警告を出さない＝`DEC-ORD-74`） |
| DEC-ORD-78・80・81 | 出荷済の受注の削除（帳票に削除は無い） |
| DEC-ORD-86 | 新規登録へ行くときに保持する検索条件 |
| DEC-ORD-87・93 | 編集の保存の `ERR-CONFLICT` の再表示（帳票に更新は無い） |
| DEC-ORD-91・92・94・95 | 出荷・保存・編集の後に、詳細の表示で受注が消えていたときの一覧のメッセージ。**帳票は詳細へ行を運ばない**（1.1）。詳細のエラーが帳票を挟んで残らないことは RC-21 |
| DEC-CMN-04〜06・10〜15 | 一覧の検証エラー・0 件の知らせ・ページ番号の入力 |
| DEC-CMN-07 | `ERR-DB`（実装に任せ、期待にしない） |
| DEC-CMN-08・09 | ページ番号の入力 |

**規約の適用**

- **印刷をメインボタンに含めない**：規約「画面共通」の 5 つ目の項目が直接決めている（ブラウザの印刷機能を呼ぶだけのボタンはメインボタンに含めず、フッタの 5 つがすべて disable になる画面もある）。戻る（B02）・詳細の B04・B05 は遷移だけのボタンで、メインボタンに含めない（同じ項目）。決定として上げない（RC-18）。
- **種別の切替（`EV-ORD-502`）がサーバへ要求を出すか**：仕様は DB アクセスをしないことだけを決めている。Web Forms は、JavaScript だけで切り替えても、ポストバックして ViewState から再描画しても、手順 1〜3 を満たす。**仕様と Web Forms の作りは合うので、仕様の決定として上げない**。テストは両方で通る確かめ（DB の書き換えに追随しない）にした（RC-11）。
- **印刷の除外を画面の中で行う**：マスタ ページが `.page-header`・`.nav-side-menu`・`#footer-buttons` を持ち、コンテンツ ページが `cphHeaderScripts`（マスタの `<head>`）を持つので、`footerScreen.master`・共通の CSS を変えずに画面の中の `<style media="print">` か `@media print` で除ける。**できるので、規約の適用として上げることは無い**（できなければ段 4 で止まって上げる）。

### 2.2 写し元との突き合わせ（ケース 1 の `OrdTfReportScreenTests` の 1 件ずつ。期待は仕様と規約から起こし直した）

| 写し元（ケース 1） | この回での扱い | 違い・理由 |
| --- | --- | --- |
| RC-1 納品書の表示 | **写した** | URL を `/Aspx/OrdTf/OrdTfReport.aspx` に。空の値は `^\s*$`（`Label`・`GridView` の `&nbsp;`）で確かめる。ほかは同じ |
| RC-2 請求書の表示 | 写した | 同じ |
| RC-3 NULL は空欄で金額は 0 | 写した | 空の確かめを `^\s*$` に。明細 0 行は `tbody tr` が 0 件（`GridView` が表を出さなくても通る） |
| RC-4 存在しない受注は一覧へ戻りエラー（納品書・請求書） | 写した | 一覧は `/Aspx/OrdTf/OrdTf.aspx?back=1` へ Redirect。保持が無いので既定の一覧。既存の WebForms の `ExpectDefaultListAsync` と同じ |
| RC-5 保持された一覧状態で戻る（`#btnDelivery`・`#btnInvoice`） | 写した（**帳票の要求の確かめを足した**） | ボタンを選んでから一覧が出るまでに、帳票の URL（`/Aspx/OrdTf/OrdTfReport.aspx`）への GET が、id = 消した受注 ID・type = 種別で出たことを `page.Request` の記録で確かめる（`EV-ORD-204` のエラーハンドリングは「遷移先の `EV-ORD-501` で扱う」。詳細で読み直して一覧へ戻す作りだと、帳票の `ERR-NOTFOUND` の処理〔`DEC-ORD-70`・`96`・古いメッセージの扱い〕が一度も通らず、RC-5・23・24・25 が帳票の実装を確かめなくなる）。`<a>` でも `WebCustomButton` からの Redirect でも通り、詳細で読み直す作りでは落ちる。RC-4 は直接開く経路（保持が無い）を確かめる |
| RC-6〜RC-7 割引率・価格・廃番 | 写した | 同じ |
| RC-8 宛先は空の要素を詰めて連結する | 写した | `AddressGap.MaxGap`（WebForms の E2ETests にある）で `#shipTo` の `textContent`。`Label` は空白を畳まない |
| RC-9 商品マスタに無い明細 | 写した | 同じ |
| RC-10 DB の文字列はエンコード | 写した | Web Forms は `Label.Text`・`TemplateField` の `Label` が**エンコードしない**ので、実装が `HttpUtility.HtmlEncode` を通すことを確かめる意味が大きい（詳細に前例）。`BoundField` は既定でエンコードする（2 重にしない＝`&amp;` が `&` にならない） |
| RC-11 種別を切り替えると DB を読み直さずに表示が変わる | **変えた** | ケース 1 の「サーバへの要求が 0 件」を外した（2.1 の規約の適用。ポストバックの作りで通らなくなる。仕様が決めていない）。DB を読み直さないことは `BumpOrder` の後の送料で確かめる。**切替の後の値は `Expect` で待つ**（ポストバックの作りで応答が遅れても、先に古い画面で通らないよう、切替の結果が先に変わる項目＝`#reportTitle` から確かめる） |
| RC-12 詳細の帳票ボタンは常時活性 | 写した | 入力欄 0 個の確かめは WebForms の既存と同じ選択子 |
| RC-13 詳細の帳票ボタンで遷移する | 写した | URL の待ちは長い（60 秒。ポストバックの後の Redirect か `<a>` の遷移かを問わない） |
| RC-14 印刷はブラウザの印刷機能を呼ぶ | 写した | `AddInitScriptAsync` で `window.print` を差し替える。**要求が 0 件**は印刷には当てる（`EV-ORD-503` 手順 3。ポストバックする `WebCustomButton` では落ちる） |
| RC-15・16・17 印刷メディア | 写した | `.page-header`・`.nav-side-menu` の可視は、段 2 で実測（6 章）。RC-17 は、切替がポストバックでも `Expect` で結果を待ってから印刷メディアにする |
| RC-18 メインボタン | **変えた** | キャプションを期待にしない（マスタの既定の「－」でも空でもよい。詳細・一覧の既存の確かめは、画面で決めたキャプションを見る）。ほかは同じ |
| RC-19 戻る（納品書・請求書） | 写した | `#btnBack` のキャプション「戻る」はアクセシブル名で確かめる（`<a>`・`<input>` どちらも）。遷移後の URL は詳細 |
| RC-20 戻った詳細から一覧へ戻ると一覧状態が復元 | 写した | 詳細の `#btnBack` は `<a href="OrdTf.aspx?back=1">` で、一覧へ GET で戻る |
| RC-21 帳票を挟んでも詳細に古いエラーが残らない | **変えた** | 詳細の `#btnEdit`（ポストバック）でエラーが**同じ応答で**出る（Web Forms は TempData でなく、ポストバックの応答の `#messageArea`）。ケース 1 の「詳細へ運んだエラーを取り出す」経路ではないが、**古いエラーが帳票・戻った詳細に残らない**ことは同じく期待になる（`OrdTfDetailNotice` を通さないので、残るとすれば Session の取り出し漏れ）。操作は詳細の既存のケース（`詳細の編集_表示後に出荷確定されたら遷移せずエラー`）と同じ `ClickEditAsync` |
| RC-22 詳細の警告は 1 行だけで帳票には出ない | 写した | 同じ |
| RC-23 帳票の `ERR_NOTFOUND` の後に次の画面へエラーが残らない | 写した（帳票の要求の確かめを足した） | 運び方は Session（`OrdTfListState` の一覧向けのエラー）で、取り出して消す作りが要る（取り出さないと、次の一覧に残る） |
| RC-24 保持したページが無くなっていたら最終ページ | 写した（帳票の要求の確かめを足した） | `back=1` の復元の経路は、詳細の同じケース（`一覧_詳細から戻るとページが無くなっていたら最終ページ`）にある。帳票の `ERR-NOTFOUND` が同じ経路を通ることを確かめる |
| RC-25 `ERR_NOTFOUND` と 0 件の知らせが両方出る | 写した（帳票の要求の確かめを足した） | 同じ（詳細の `詳細_ERR_NOTFOUNDと0件の知らせが両方出る` と同じ形） |

### 2.3 足すボタンに触れる既存の期待（期待値の変更の洗い出し）

詳細に `#btnDelivery`・`#btnInvoice` を足す（画面上部の `#btnEdit`・`#btnShip` と同じ `<div>`）。ケース 3 の既存のテスト（`OrdTfDetailScreenTests`・`OrdTfShipScreenTests`・`OrdTfEditScreenTests`・`OrdTfScreenTests`）で、詳細のボタンに触れる期待を、実物の `.cs` を `grep` して 1 件ずつ見た。

| 既存の期待（場所） | 触れるか | 理由 |
| --- | --- | --- |
| `OrdTfDetailScreenTests` の `詳細_メインボタンと編集と削除の活性と状況`（約 336〜370 行）：`#btnMain1`〜`#btnMain5`、`#btnEdit`・`#btnBack` のキャプション・活性、`ExpectBeforeAsync("#btnEdit", "#detailList")`・`("#detailList", "#btnBack")`、`#footer-buttons #btnEdit`・`#btnBack` が 0 件 | 触れない | 足すボタンは `#btnEdit` と同じ上部の `<div>` で、`#btnEdit`・`#btnBack` の id・位置・数を変えない |
| 同クラスの入力欄 0 個（305 行。`#contents input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=image]):not([type=reset]), #contents select, #contents textarea`） | 触れない | `WebCustomButton` は `<input type="submit">`（除かれる）、`<a>` は入力欄でない。**`<input type="text">` などで作らない** |
| `OrdTfShipScreenTests` の `#footer-buttons #btnShipClose`・`button.btn-ship` | 触れない | 足すボタンはフッタの外、`btn-ship` は一覧の行のボタン |
| `OrdTfEditScreenTests` の `#btnEdit`・`#btnBack`・`ClickNoPostAsync` | 触れない | 足すボタンの id は別 |
| ボタンの総数・`.btn` の総数・`#contents button`・`input[type=submit]` を数える期待 | 無い | `grep`（`type=submit`・`input[type`・`#contents button`・`.btn\b`・`GetByRole`）で確かめた。数えるのは一覧の行の `button.btn-ship` だけ |
| ポストバックの回数を数える期待（`SubmitGuard`・`HoldAndCountPostsAsync`） | 触れない | 詳細の削除の二重送信の確かめだけ。足すボタンは使わない |

**期待値の変更は無い**（足すだけ）。**候補なし**。段 4 の後に `OrdTfDetailScreenTests`・`OrdTfShipScreenTests`・`OrdTfEditScreenTests`・`OrdTfScreenTests` を全件流して、通ることで確かめる（直す必要が出たら、テストのファイルは変えず、理由を書いて止まる）。

### 2.4 画面をまたぐ扱いの洗い出し（対象の仕様「画面をまたぐ扱い」。ケース 3 のコードを読んだ）

ケース 3 は、メッセージを **Session** で運ぶ：一覧向け（`OrdTfListState.PutMessage(ErrorKey／InfoKey, …)`。一覧が表示で取り出す）・詳細向け（`OrdTfDetailNotice.Put／Take`。StateServer のため文字列で直列化）。保持した一覧状態も Session。帳票を足すと、次の経路が増える。

| # | 経路 | 当て方 | ケース |
| --- | --- | --- | --- |
| X-1 | 帳票の `ERR-NOTFOUND` → 一覧（保持された一覧状態。エラー 1 行） | `DEC-ORD-70`。種別（B04・B05）によらない | RC-4（直接。既定の一覧）、RC-5（詳細から。保持された一覧状態） |
| X-2 | 帳票の `ERR-NOTFOUND` の後、**次の画面に古いエラーが残らない**（Session の一覧向けのエラーを取り出して消す） | 規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み） | RC-23 |
| X-3 | 詳細で出たエラー（`#btnEdit` の出荷済）→ **帳票へ行って戻った詳細に古いエラーが残らない** | `EV-ORD-202` 手順 1、`EV-ORD-504`（戻った詳細は `EV-ORD-201` の初期表示）、規約「画面共通」 | RC-21 |
| X-4 | 詳細の警告（商品マスタに無い明細。表示のたびに算出）→ 帳票（警告を出さない。`DEC-ORD-74`）→ 戻る → 詳細（警告が 1 行だけ） | `DEC-ORD-73`・`74`、規約「画面共通」 | RC-22 |
| X-5 | 一覧状態（Session）が、詳細 → 帳票 → 戻る → 一覧へ戻る でも保たれる | `DEC-ORD-19`、画面遷移 F-2、「一覧状態の保持」 | RC-20 |
| X-6 | 保持したページが帳票の `ERR-NOTFOUND` で消えたとき（最後のページの 1 件） | `DEC-ORD-96` | RC-24 |
| X-8 | 帳票の `ERR-NOTFOUND` で戻った一覧が 0 件になる。エラーと 0 件の知らせが**両方**出る | 規約「画面共通」、`EV-ORD-101` 手順 7、`EV-ORD-501` 手順 1、`DEC-ORD-70`・`02`・`17` | RC-25 |
| X-7 | 詳細から出荷ダイアログ・保存の後に消えた受注（`DEC-ORD-91`〜`95`） | 帳票は詳細へ行を運ばない（1.1）ので当たらない | 作らない |

## 3. ケース（E2E。`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfReportScreenTests`。新しいクラス）

B層で確かめることは繰り返さない（金額の丸め・支払期限の月末・読むだけで更新しないこと・宛先の連結の細部は B層）。画面の表示・種別による表示の切替・印刷・遷移・メッセージの扱いを確かめる。
共通の前提：`[SetUp]` でログイン（既存の WebForms の E2E と同じ部品。`/Aspx/start/login.aspx` の `[id$='txtUserID']` に利用者名 `e2e`、`[id$='btnButton1']`。ナビゲーションの待ちは 60 秒）、テストが入れたデータ（2198 年）を使う。**要素が無いときに操作が待ち続けないよう、操作の前に `Expect` で要素を待つ**（Red を `Expect` の失敗にする）。**表示されていることの確かめは `ToBeVisibleAsync`、表示されないことの確かめは `ToBeHiddenAsync`**（`ToBeEnabledAsync` は不可視の要素でも通る）。**画面の移動の後の確かめは、長い待ち（60 秒。`Long`）で行う**（初回のコンパイル）。共通メッセージ領域の確かめは `MessageRows` の `ExpectRowsAsync`（種類と文言。行の数まで見る）・`ExpectNoRowsAsync`。
帳票は URL を直接開くか、詳細のボタンから開く（下の各ケース）。日付・金額の書式は 1.2 のとおり。「今日」は `DateTime.Today`（テストの実行時）、「翌月末」は `new DateTime(今日.Year, 今日.Month, 1).AddMonths(2).AddDays(-1)` の `yyyy/MM/dd`。

**データ R**：顧客 K（Address `CustStreet`・City `CustCity`・Country `CustLand`）・担当者 E（姓・名）・配送業者 S。受注 1 件：K・E・S、受注日 `2198/03/05 15:30`、要求納期 `2198/04/01`、出荷日 `2198/03/10 09:45`、送料 `34.50`、ShipName `ShipTo Co`・ShipAddress `4-5-6 Ginza`・ShipCity `Chuo`・ShipRegion `Tokyo`・ShipPostalCode `104-0061`・ShipCountry `Japan`。明細 3 行（商品 A・M・X〔名前の目印 `A`・`M`・`X`。名前の昇順〕を M・X・A の順に登録）：A = 単価 `100.00`・割引 `0.15`・数量 12、M = `50.00`・`0.25`・2、X = `20.00`・`0.05`・3（A = 価格 85.00・明細金額 1,020.00、M = 37.50・75.00、X = 19.00・57.00。小計 1,152.00、合計 1,186.50）。

### 3.1 受注帳票プレビューの表示（`EV-ORD-501`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-1 | 帳票_納品書の表示 | EV-ORD-501 手順 1〜7（納品書）, SC-ORD-05-I01〜I13, EMP-T1, DEC-ORD-65・68・97, 共通仕様 3・4 節（日付・金額・空値の表示） | データ R | `/Aspx/OrdTf/OrdTfReport.aspx?id=<その受注>&type=delivery` を開く | `#reportTypeLabel` が可視で「帳票種別＊」（DEC-ORD-97）。`#reportType` の選択が「納品書」（value `delivery`）で、`option` が「納品書」「請求書」の 2 つ（value `delivery`・`invoice`）。`#reportTitle` = 「納品書」。`#issueDate` = 今日（`yyyy/MM/dd`）。`#orderId` = 受注 ID。`#shipTo` が `ShipTo Co`・`4-5-6 Ginza`・`Chuo`・`Tokyo`・`104-0061`・`Japan` をこの順に含み（正規表現 `ShipTo Co([\s\S]*)4-5-6 Ginza([\s\S]*)Chuo([\s\S]*)Tokyo([\s\S]*)104-0061([\s\S]*)Japan`。**区切り・前後は期待にしない**）、`CustStreet`・`CustCity`・`CustLand` を含まない（顧客マスタの住所を使わない）。`#orderDate` = `2198/03/05`（時刻は出ない）。`#rowShippedDate` が可視で `#shippedDate` = `2198/03/10`（時刻は出ない）、`#rowShipper` が可視で `#shipperName` = S の会社名。`#rowDueDate` が不可視。`#employeeName` = 「姓 名」。`#reportLines thead th` が「商品名」「単価」「割引率」「価格」「数量」「明細金額」。`#reportLines tbody tr` が 3 行で A・M・X の順、各行のセル（DEC-ORD-68：割引率は百分率）が A = [名前, `100.00`, `15%`, `85.00`, `12`, `1,020.00`]、M = [名前, `50.00`, `25%`, `37.50`, `2`, `75.00`]、X = [名前, `20.00`, `5%`, `19.00`, `3`, `57.00`]。`#subtotal` = `1,152.00`、`#freight` = `34.50`、`#total` = `1,186.50`（強調の class は期待にしない。DEC-ORD-72）。`#messageArea` は空 |
| RC-2 | 帳票_請求書の表示 | EV-ORD-501 手順 5・7（請求書）, SC-ORD-05-I01〜I03・I14, DEC-ORD-65・68・97 | データ R | `type=invoice` で開く | `#reportTypeLabel` が可視で「帳票種別＊」（DEC-ORD-97）。`#reportType` の選択が「請求書」（value `invoice`）。`#reportTitle` = 「請求書」。`#issueDate` = 今日。`#rowDueDate` が可視で `#dueDate` = 翌月末。`#rowShippedDate` と `#rowShipper` が不可視。`#orderId`・`#shipTo`（RC-1 と同じ 6 要素の順）・`#orderDate`・`#employeeName`・明細（A・M・X の順。RC-1 と同じセル）・`#subtotal`・`#freight`・`#total` は納品書のときと同じ値。`#messageArea` は空 |
| RC-3 | 帳票_NULLは空欄で金額は0 | EV-ORD-501 手順 2・4・7, 共通仕様 4 節（空値の表示）, DEC-CMN-02・03, ORD-T1 | 受注 1 件：CustomerID・EmployeeID・OrderDate・RequiredDate・ShippedDate・ShipVia・送料・Ship* がすべて NULL、明細なし | `type=delivery` で開く | `#reportTitle` = 「納品書」（`Expect` で待つ）。`#orderDate`・`#employeeName`・`#freight` が空（`^\s*$`）。`#rowShippedDate` と `#rowShipper` が可視で、`#shippedDate`・`#shipperName` が空（納品書は項目を表示し、値が空）。`#reportLines tbody tr` が 0 行。`#subtotal` = `0.00`、`#total` = `0.00` |
| RC-4 | 帳票_存在しない受注は一覧へ戻りエラーを表示する（TestCase：納品書 `delivery`／請求書 `invoice`） | EV-ORD-501 手順 1, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-70, DEC-ORD-20（一覧を開いていなければ既定の一覧）, EV-ORD-101 入力・手順 3（保持が無ければ既定）, 規約：同時に当たるメッセージ | テストが受注を入れて `DeleteOrder` で消した ID。**一覧は開いていない**（保持された一覧状態が無い）。**2198 年の受注を 1 件残す**（既定の一覧に必ず出る＝0 件の知らせが出ない。詳細の同じケースと同じ） | `/Aspx/OrdTf/OrdTfReport.aspx?id=<その ID>&type=…` を直接開く | 一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`#messageArea` が `ExpectRowsAsync` で **エラー 1 行（`MsgNotFound`。`text-danger`）だけ**（情報・警告の行が無い）。**既定の一覧**（`ExpectDefaultListAsync`：`#CustomerID`・`#EmployeeID`・`#OrderDateFrom`・`#OrderDateTo` が空、`#ShippedStatus` の選択が「すべて」、`#pageInfo` が `^1 / \d+ ページ$`） |
| RC-5 | 帳票_存在しない受注で保持された一覧状態で一覧へ戻る（TestCase：納品書 `#btnDelivery`／請求書 `#btnInvoice`） | EV-ORD-204（エラーハンドリング：遷移先の EV-ORD-501）, EV-ORD-501 手順 1, ERR-NOTFOUND, 画面遷移 F-2・F-4, DEC-ORD-70, DEC-ORD-19, 規約：同時に当たるメッセージ | K の受注 25 件（i 番目 = `2198/01/01` + i 日。明細の無い受注でよい） | 一覧を開き K で検索 → 次へ（`#btnPageNext`。「2 / 2 ページ」。5 行、先頭行 = i = 5）→ 先頭行の受注 ID を選ぶ（詳細。`#orderId` = i = 5 の ID を待つ）→ テストがその受注を `DeleteOrder` で消す → `#btnDelivery`（または `#btnInvoice`） | 一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`#messageArea` が `ExpectRowsAsync` で **エラー 1 行（`MsgNotFound`）だけ**。`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 24 件」、一覧 4 行（i = 4 から i = 1）。保持された一覧状態で戻る。**ボタンを選んでから一覧が出るまでに、帳票の GET の要求が出ている**（下の「帳票の要求」。種別は TestCase の値） |
| RC-6 | 帳票_割引率と価格の表示 | SC-ORD-05-I10（列 3・4）, DEC-ORD-68・69 | 受注 1 件に、商品 A（単価 `0.50`・割引 `0.15`・数量 3）、M（`100.00`・`0.125`・1）、X（`20.00`・0・1）を A・M・X の順に入れる | `type=delivery` で開く | `#reportLines tbody tr` が 3 行。A：割引率 `15%`、価格 **`0.43`**（`0.425` を四捨五入。切り捨て・偶数丸めなら `0.42`）、明細金額 `1.28`。M：割引率 **`12.5%`**、価格 `87.50`。X：割引率 **`0%`**、価格 `20.00` |
| RC-7 | 帳票_廃番商品の商品名 | SC-ORD-05-I10（列 1）, DEC-ORD-67 | 受注 1 件に商品 P（廃番でない）・Q（廃番）。P の名前 < Q の名前 | `type=delivery` で開く | 1 行目・2 行目の商品名のセルが、P・Q の名前と完全に一致（「（廃番）」を付記しない） |
| RC-8 | 帳票_宛先は空の要素を詰めて連結する | SC-ORD-05-I05, EV-ORD-501 手順 6, DEC-ORD-65 | 受注 4 件：o0 = ShipName `S1`・ShipAddress `A1`・ShipCity `C1`・ShipRegion NULL・ShipPostalCode NULL・ShipCountry `Jp`、o1 = 同じで ShipPostalCode が空文字、o2 = ShipName `S1`・ShipAddress `A1`・ShipCity `C1`・ShipRegion `R1`・ShipPostalCode `P1`・ShipCountry `Jp`（全要素ありの基準）、o3 = Ship* がすべて NULL | それぞれ `type=delivery` で開き、`#shipTo` の文字（DOM の `textContent`。空白が畳まれない）を取る | 要素が順に含まれ（o0・o1 は `S1`・`A1`・`C1`・`Jp`、o2 は `S1`・`A1`・`C1`・`R1`・`P1`・`Jp`。`AddressGap.MaxGap` が要素の欠けを `Assert.Fail` にする）、**区切りの長さの最大が、o0・o1 とも o2 以下**（空の要素の分の区切りが残らない。区切りの文字は期待にしない。DEC-ORD-65）。o3 の `#shipTo` は空 |
| RC-9 | 帳票_商品マスタに無い明細は商品IDだけを出し注記も警告も出さない | EV-ORD-501 手順 3・4, DEC-ORD-66, DEC-ORD-74, DEC-ORD-75, 規約：同時に当たるメッセージ | 商品 Za・Zb（名前の目印 `Z`。Za の ProductID < Zb。在庫 5）・商品 A。受注 1 件（送料 `5.00`）に、A（`10.00`・割引 0・数量 2）・Zb（`20.00`・0・3）・Za（`100.00`・0・1）の順に明細を登録し、**Za・Zb を `DeleteProduct` で消す**（商品マスタに無い明細にする） | `type=delivery` で開く | `#reportLines tbody tr` が 3 行。1 行目の商品名 = A の名前、2 行目 = Za の ProductID（数字だけ）、3 行目 = Zb の ProductID（商品名のある明細の後に `ProductID` の昇順。DEC-ORD-75）。`#reportLines` が「商品マスタに無い」を含まない（注記を付けない）。`#subtotal` = `180.00`、`#total` = `185.00`（商品マスタに無い明細も含む。DEC-ORD-66）。`#messageArea` は空（警告を出さない。DEC-ORD-74） |
| RC-10 | 帳票_DBの文字列はエンコードして出す | 対象の仕様 OrdTfReportCase13「画面の出力」（仕様の ID は無い。OrdTfEditCase13 の決定 2 と同じ読み）, QUALITY.md 4 節（Web のセキュリティ） | 配送業者 S（会社名 `<i>Sh</i>&amp;` + 目印）、担当者（姓 `<b>E</b>&amp;`・名 `<i>F</i>`。nvarchar(20)・(10) に収める）、商品 P（名前 `<u>P</u>&amp;` + 目印）。受注 1 件：S・その担当者・ShipName `<s>x</s>&amp;`・ShipAddress `<em>a</em>`・ShipCity `c`・ShipRegion `r`・ShipPostalCode `p`・ShipCountry `j`。明細 1 行（P） | `type=delivery` で開く | `#shipTo` が `<s>x</s>&amp;` と `<em>a</em>` を**文字のまま**含み（`&amp;` が `&` にならない＝1 回だけエンコード）、`#shipTo s`・`#shipTo em` が 0 件。`#shipperName` = S の会社名（文字のまま）で `#shipperName i` が 0 件。`#employeeName` = `<b>E</b>&amp; <i>F</i>` で `#employeeName b`・`#employeeName i` が 0 件。`#reportLines` の商品名のセル = P の名前（文字のまま）で `#reportLines u` が 0 件 |

### 3.2 帳票種別の切替（`EV-ORD-502`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-11 | 帳票_種別を切り替えるとDBを読み直さずに表示が変わる | EV-ORD-502 手順 1〜3, SC-ORD-05-I01・I02・I07・I08・I14 | データ R | `type=delivery` で開く（`#reportTitle` = 「納品書」、`#freight` = `34.50` を待つ）→ テストが `BumpOrder`（送料 `99.00`）→ `#reportType` で「請求書」を選ぶ → 結果を待って確かめる → 「納品書」を選ぶ → 結果を待って確かめる | 請求書に切り替えた後（**`#reportTitle` = 「請求書」を先に待つ**）：`#rowDueDate` が可視で `#dueDate` = 翌月末。`#rowShippedDate` と `#rowShipper` が不可視。**`#freight` = `34.50` のまま（`99.00` でない＝DB を読み直していない）**。`#reportType` の選択が「請求書」。URL のパスが `/Aspx/OrdTf/OrdTfReport.aspx` のまま。納品書に戻した後（**`#reportTitle` = 「納品書」を先に待つ**）：`#rowShippedDate`・`#rowShipper` が可視で、値が元のとおり（`2198/03/10`・S の会社名）。`#rowDueDate` が不可視。`#freight` = `34.50` のまま。`#messageArea` は空のまま。**サーバへの要求の数は期待にしない**（クライアントだけの作りでもポストバックの作りでも通る。1.1） |

### 3.3 詳細からの遷移（`EV-ORD-204`。RC-12・RC-13 は**作成済みのクラス `OrdTfDetailScreenTests` に足す**。データ R は同じ形で、そのクラスの private に置く）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-12 | 詳細_帳票ボタンは常時活性（TestCase：出荷日 NULL／`2198/03/10`） | EV-ORD-204 入力, SC-ORD-02-B04・B05（活性＝常時。配置＝画面上部）, 規約：画面共通（遷移だけのボタンはメインボタンに含めない） | 受注 1 件（明細 1 行。出荷日は TestCase） | 詳細（`/Aspx/OrdTf/OrdTfDetail.aspx?id=<その受注>`）を開く | `#btnDelivery` がキャプション「納品書」、`#btnInvoice` がキャプション「請求書」（`#contents` の中。アクセシブル名で確かめる）で、どちらも可視・活性。`#footer-buttons` の中に無い（`#footer-buttons #btnDelivery`・`#btnInvoice` が 0 件）。**画面上部**：どちらも明細一覧（`#detailList`）より前（`ExpectBeforeAsync`）。`#contents` の中の入力欄（`input`〔`hidden`・`submit`・`button`・`image`・`reset` を除く〕・`select`・`textarea`）は 0 個のまま |
| RC-13 | 詳細_帳票ボタンで帳票へ遷移する（TestCase：納品書 `delivery`・`#btnDelivery`／請求書 `invoice`・`#btnInvoice`） | EV-ORD-204 手順 1・2, 画面遷移（`SC-ORD-02` → `SC-ORD-05`：受注 ID、帳票種別） | データ R | 詳細を開く → `#btnDelivery`（または `#btnInvoice`）を選ぶ | URL のパスが `/Aspx/OrdTf/OrdTfReport.aspx`（大文字小文字は区別しない）、クエリ `id` = その受注 ID・`type` = TestCase の値（`ToHaveURLAsync` を 60 秒で待つ）。`#reportTitle` = 「納品書」（または「請求書」）、`#reportType` の選択がそれに一致、`#orderId` = その受注 ID |

### 3.4 印刷（`EV-ORD-503`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-14 | 印刷_ボタンはブラウザの印刷機能を呼ぶ | EV-ORD-503 手順 2・3, SC-ORD-05-B01 | データ R | ページが読み込まれる前に `window.print` を、呼び出し回数を数える関数に差し替える（`page.AddInitScriptAsync`）→ `type=delivery` で開く → `#reportTitle` = 「納品書」・`#btnPrint` の表示を待ち、ネットワークが落ち着いてから要求の記録を始める → `#btnPrint` を選ぶ | `#btnPrint` がキャプション「印刷」で可視・活性（選ぶ前）。**画面上部**：`#btnPrint` が `#reportLines` より前（`ExpectBeforeAsync`。明細 3 行の表が出ている）。選んだ後：`window.print` が 1 回呼ばれた。**サーバへの要求が 0 件**（`EV-ORD-503` 手順 3。ポストバックしない）。画面は帳票のまま（`#reportTitle` = 「納品書」） |
| RC-15 | 印刷_印刷メディアでは操作用の要素を除く（TestCase：納品書 `delivery`／請求書 `invoice`） | EV-ORD-503 手順 1, SC-ORD-05-I01・B01・B02（印刷時は非表示）, DEC-ORD-97（表示名も除く）, 共通のヘッダ・メニュー | データ R | `type=…` で開く → （1）画面のメディアで確かめる → 印刷メディアに切り替える（`page.EmulateMediaAsync` の `Media = Print`）→ （2）確かめる → 画面のメディアに戻す → （3）確かめる | （1）`#reportType`・`#reportTypeLabel`・`#btnPrint`・`#btnBack`・`.page-header`・`.nav-side-menu` が可視。（2）これらが**すべて不可視**で、帳票の本体（`#reportTitle`・`#orderId`・`#reportLines`・`#total`）は**可視のまま**。（3）（1）と同じ（画面のメディアに戻せば再び見える＝除くのは印刷のときだけ） |
| RC-16 | 印刷_フッタのボタンも除く | EV-ORD-503（操作用の要素を除く）, DEC-ORD-64 | データ R | `type=delivery` で開く（`#reportTitle` と `#footer-buttons` が可視）→ 印刷メディアに切り替える | `#footer-buttons` が不可視（画面のメディアでは可視） |
| RC-17 | 印刷_切り替えた後の表示内容で印刷される | EV-ORD-503 入力（現在の表示内容）, EV-ORD-501 手順 7, EV-ORD-502 手順 2, SC-ORD-05-I07・I08・I14, DEC-ORD-97 | データ R | `type=delivery` で開く → 印刷メディアに切り替えて確かめる（A）→ 画面のメディアに戻す → `#reportType` で「請求書」を選ぶ（**`#reportTitle` = 「請求書」を待つ**）→ 印刷メディアに切り替えて確かめる（B）→ 画面のメディアに戻す → 「納品書」を選ぶ（**`#reportTitle` = 「納品書」を待つ**）→ 印刷メディアに切り替えて確かめる（C）→ 画面のメディアに戻す | （A）`#reportTitle` = 「納品書」、`#rowShippedDate`・`#rowShipper` が可視、`#rowDueDate` が不可視、`#reportType`・`#reportTypeLabel` が不可視。（B）`#reportTitle` = 「請求書」、`#rowDueDate` が可視で `#dueDate` = 翌月末、`#rowShippedDate`・`#rowShipper` が不可視（印刷メディアの CSS が種別による表示の規則を上書きしない）、`#reportType`・`#reportTypeLabel` が不可視。（C）（A）と同じ |

### 3.5 メインボタン

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-18 | 帳票_メインボタン | 規約：画面共通（サーバの機能トランザクションを起動しないボタン〔印刷など〕はメインボタンに含めず、フッタの 5 つがすべて disable になる画面もある。遷移だけのボタンは含めない） | データ R | `type=delivery` で開く | `#reportTitle` = 「納品書」（`Expect` で待つ）。`#contents` の中に `#btnMain1`〜`#btnMain5` が 5 つあり、すべて可視・非活性（**キャプションは期待にしない**）。**`#footer-buttons` の中にあり、見える**（`#footer-buttons #btnMain1`〜`#btnMain5` が可視）。`#btnPrint`・`#btnBack` は `#contents` の中で可視、`#footer-buttons` の外（`#footer-buttons #btnPrint`・`#btnBack` が 0 件） |

### 3.6 受注詳細への復帰（`EV-ORD-504`）と一覧状態

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-19 | 戻る_受注詳細へ復帰する（TestCase：納品書 `delivery`／請求書 `invoice`） | EV-ORD-504 手順 1, SC-ORD-05-I04・B02（配置＝画面上部）, 画面遷移（`SC-ORD-05` → `SC-ORD-02`：受注 ID） | データ R | `type=…` で開く（`#reportTitle` を待つ）→ `#btnBack` を選ぶ | 選ぶ前：`#btnBack` がキャプション「戻る」（アクセシブル名）で可視・活性、`#contents` の中で `#footer-buttons` の外、**`#reportLines` より前**（`ExpectBeforeAsync`）。選んだ後：URL のパスが `/Aspx/OrdTf/OrdTfDetail.aspx`（60 秒で待つ）、クエリ `id` = その受注 ID。詳細が表示される（`#orderId` = その受注 ID、`#detailList` が可視、`#reportTitle` は DOM に無い）。`#messageArea` は空 |
| RC-20 | 戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される | EV-ORD-504, EV-ORD-206, 画面遷移 F-2, DEC-ORD-19, EventSpec「一覧状態の保持」 | K の受注 25 件（i 番目 = `2198/01/01` + i 日。明細の無い受注でよい） | 一覧を開き K で検索 → 次へ（「2 / 2 ページ」。5 行、先頭行 = i = 5）→ 先頭行の受注 ID を選ぶ（詳細）→ `#btnDelivery`（帳票。`#reportTitle` = 「納品書」を待つ）→ 帳票の `#btnBack`（キャプション「戻る」）→ **詳細が表示されたこと（URL のパスが `/Aspx/OrdTf/OrdTfDetail.aspx`、`#detailList` が可視、`#btnBack` のキャプションが「一覧へ戻る」）を `Expect` で待ってから**、詳細の `#btnBack` | 一覧が表示される：`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 25 件」、一覧 5 行（先頭行 = i = 5 から i = 1。帳票を挟んでも、復元された一覧状態が保持されている） |

### 3.7 画面をまたぐ扱い（2.4。古いメッセージが残らない）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| RC-21 | 横断_帳票を挟んでも詳細に古いエラーが残らない | EV-ORD-202 手順 1（`ERR-BIZ`）, EV-ORD-504, EV-ORD-201（初期表示）, SC-ORD-05（帳票は通常メッセージを出さない）, 規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み） | 未出荷の受注 o（顧客 K・担当者・明細 1 行。詳細の既存のケース `詳細の編集_表示後に出荷確定されたら遷移せずエラー` と同じ入り方） | 詳細を開き `#btnEdit` が活性になるのを待つ → テストが `ShipOrder(o)`（他の利用者の出荷確定）→ `#btnEdit` を選ぶ（`ClickEditAsync`。POST の応答と、新しい文書に替わるのを待つ）→ 詳細にエラーが出る → `#btnDelivery` を選ぶ（帳票）→ `#btnBack` を選ぶ | `#btnEdit` を選んだ後：`ExpectRowsAsync` で **エラー 1 行（`MsgShippedEdit`）だけ**。帳票：`#reportTitle` = 「納品書」、`ExpectNoRowsAsync(#messageArea)`（空）。戻った詳細：**先に** URL のパスが `/Aspx/OrdTf/OrdTfDetail.aspx`・`#detailList` が可視・`#orderId` = o・`#btnBack` のキャプションが「一覧へ戻る」を待ってから、`ExpectNoRowsAsync(#messageArea)`（`MsgShippedEdit` が残っていない）、`#btnEdit` が非活性（出荷済。`EV-ORD-201` 手順 8） |
| RC-22 | 横断_帳票を挟んでも詳細の警告は1行だけで帳票には出ない | DEC-ORD-73（詳細の警告）, DEC-ORD-74（帳票は注記・警告を出さない）, EV-ORD-504, 規約：画面共通（同じ文言は重ねて出さない） | 商品 Z・商品 P。受注 1 件（送料 `5.00`）に、P（`10.00`・0・数量 2）・Z（`100.00`・0・1）を登録し、**Z を `DeleteProduct` で消す**（商品マスタに無い明細にする） | 詳細を開く → `#btnInvoice` を選ぶ（帳票）→ `#btnBack` を選ぶ | 最初の詳細：`ExpectRowsAsync` で **警告 1 行（`MsgMissing`）だけ**。帳票（請求書）：`#reportTitle` = 「請求書」、`#reportLines tbody tr` が 2 行（Z の行は商品名の欄が Z の ProductID）、`ExpectNoRowsAsync(#messageArea)`（警告を出さない）。戻った詳細：`ExpectRowsAsync` で **警告 1 行（`MsgMissing`）だけ**（消えず、重ならない） |
| RC-23 | 横断_帳票のERR_NOTFOUNDの後に次の画面へエラーが残らない | EV-ORD-204（エラーハンドリング：遷移先の EV-ORD-501）, EV-ORD-501 手順 1, ERR-NOTFOUND, DEC-ORD-70, DEC-ORD-19, EV-ORD-206, 規約：画面共通（同時に当たるメッセージをすべて出す。の読みとして、当たらないメッセージは出さない。OrdTfMsgCarry と同じ読み） | K の受注 25 件（RC-5 と同じ） | 一覧を開き K で検索 → 次へ（「2 / 2 ページ」）→ 先頭行（i = 5）の受注 ID を選ぶ（詳細）→ テストがその受注を `DeleteOrder` で消す → `#btnDelivery`（一覧へ戻る）→ 一覧の先頭行（i = 4）の受注 ID を選ぶ（詳細）→ `#btnDelivery`（帳票）→ `#btnBack`（詳細）→ **詳細が表示されたことを `Expect` で待つ**→ 詳細の `#btnBack`（一覧） | `#btnDelivery`（消された受注）の後：**帳票の GET の要求が出ている**（下の「帳票の要求」。`type=delivery`）。一覧に `ExpectRowsAsync` で **エラー 1 行（`MsgNotFound`）だけ**、`#CustomerID` = K、「2 / 2 ページ」・「全 24 件」。i = 4 の詳細：`#orderId` = i = 4 の ID、`ExpectNoRowsAsync(#messageArea)`。帳票：`#reportTitle` = 「納品書」、`ExpectNoRowsAsync(#messageArea)`。戻った詳細：**先に詳細に替わったことを待つ（URL のパスが `/Aspx/OrdTf/OrdTfDetail.aspx`、`#detailList` が可視、`#orderId` = i = 4 の ID、`#btnBack` のキャプションが「一覧へ戻る」）。その後に** `ExpectNoRowsAsync(#messageArea)`（帳票の領域も空なので、替わったことを待たずに確かめると、帳票のままでも通る）。最後の一覧：`#orderList` が可視、`ExpectNoRowsAsync(#messageArea)`（`MsgNotFound` が残っていない）、`#CustomerID` = K、「2 / 2 ページ」・「全 24 件」、一覧 4 行（i = 4 から i = 1。保持された一覧状態のまま） |
| RC-24 | 横断_帳票のERR_NOTFOUNDで保持したページが無くなっていたら最終ページで戻る | EV-ORD-204（エラーハンドリング：遷移先の EV-ORD-501）, EV-ORD-501 手順 1, ERR-NOTFOUND, 画面遷移 F-2・F-4, DEC-ORD-70, **DEC-ORD-96**, DEC-ORD-23・06（同じ読み。詳細の `一覧_詳細から戻るとページが無くなっていたら最終ページ` と同じ形） | K の受注 41 件（i 番目 = `2198/01/01` + i 日。明細の無い受注でよい。20 件ずつで 3 ページ、3 ページ目は 1 件） | 一覧を開き K で検索 → 最後へ（`#btnPageLast`。「3 / 3 ページ」・「全 41 件」、一覧 1 行 = i = 1）→ その受注 ID を選ぶ（詳細。`#orderId` を待つ）→ テストが `DeleteOrder`（最終ページの 1 件を他の利用者が消す）→ `#btnDelivery` → 一覧で `#btnPagePrev` を選ぶ | **`#btnDelivery` を選んでから一覧が出るまでに、帳票の GET の要求が出ている**（下の「帳票の要求」。`type=delivery`）。一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（エラー 1 行だけ）、`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行（i = 21 から i = 2）。**保持しているページ番号も最終ページ**（DEC-ORD-96）：続けて `#btnPagePrev` を選ぶと「1 / 2 ページ」（画面が持つページ番号が消えた 3 のままなら「2 / 2 ページ」になる）。Session の一覧状態の値は、画面から見分けられないので確かめない |
| RC-25 | 横断_帳票のERR_NOTFOUNDと0件の知らせが両方出る | 規約：画面共通（同時に当たるメッセージをすべて出す）, EV-ORD-204（エラーハンドリング：遷移先の EV-ORD-501）, EV-ORD-501 手順 1, ERR-NOTFOUND, DEC-ORD-70, EV-ORD-101 手順 7, DEC-ORD-02・17 | 顧客 K（受注の無い顧客）に受注 1 件 x（`2198/03/01`） | 一覧を開き K で検索（1 行）→ x の受注 ID を選ぶ（詳細。`#orderId` = x を待つ）→ テストが `DeleteOrder(x)` → `#btnDelivery` | **帳票の GET の要求が出ている**（下の「帳票の要求」。`type=delivery`）。一覧が表示される（`#orderList` が可視、`#reportTitle` は DOM に無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), InfoRow(MsgNone))`（**エラーと 0 件の知らせの 2 行**。順に依らない）。`#CustomerID` = K、`#pageInfo` = 「1 / 1 ページ」、`#totalCount` = 「全 0 件」 |

**帳票の要求（RC-5・23・24・25 共通）**：消された受注の帳票へ移るボタンを選ぶ前に `page.Request` の記録を始め（ネットワークが落ち着いてから）、一覧が出るまでに、メソッド GET・パス `/Aspx/OrdTf/OrdTfReport.aspx`（大文字小文字は区別しない）・クエリ `id` = 消した受注 ID・`type` = 選んだ種別（`delivery`｜`invoice`）の要求が出たことを `Assert` する（`Expect` の後で確かめる。詳細で読み直して一覧へ戻す作りでは、この要求が出ない）。

- 追加：**25 メソッド・31 テストケース**（TestCase：RC-4 が 2、RC-5 が 2、RC-12 が 2、RC-13 が 2、RC-15 が 2、RC-19 が 2。残りは 1 メソッド 1 ケース）。**新しいクラス `OrdTfReportScreenTests` は 23 メソッド・27 ケース、`OrdTfDetailScreenTests` に足すのは RC-12・RC-13 の 2 メソッド・4 ケース**。ケース 1 と同数（内容を変えたのは RC-11・RC-18・RC-21 の 3 メソッド。**写したうえで帳票の要求の確かめを足したのは RC-5・23・24・25 の 4 メソッド**〔1.1・2.2 の表。EV-ORD-204 のエラーハンドリングを帳票の実装について確かめるため〕）。

## 4. 作らないケースと理由

受注一覧の作らないケース（`ERR-DB`〔`DEC-CMN-07`〕・`PRE-DB`・システム エラー、未ログインの挙動など）と同じ。加えて次を作らない。

| 対象 | 理由 |
| --- | --- |
| 受注 ID が無い・数値でない・帳票種別が不正のとき（`PRE-PARAM` の違反） | DEC-ORD-71：定めない（実装に任せ、期待にしない）。画面の操作からは起こらない |
| 帳票の合計（`#total`）の強調 | DEC-ORD-72：定めない。`#total` の class は、どのケースも期待にしない |
| ブラウザの印刷のダイアログそのものの操作、実際の印刷の結果（用紙・改ページ） | 範囲外（対象の仕様）。`window.print` を呼んだことと、印刷メディアで操作用の要素が除かれることまでを確かめる |
| 印刷の除外がマスタ ページ・共通の CSS で行われているか | 実装の決定（1.1 に条件として書いた。境界から見えない）。段 4 のレビューで見る |
| ページ下端のマスタ ページの要素が印刷に出るか | 仕様が除くと挙げていない（`EV-ORD-503` 手順 1 は「画面共通のヘッダ・メニュー」。フッタ部のメインボタンは `DEC-ORD-64`） |
| 種別の切替がサーバへ要求を出すか（要求の数） | 仕様が決めていない（2.1 の規約の適用）。ケース 1 の 0 件の期待を、このケースには写さなかった |
| 金額の丸め・支払期限の境界・読むだけで DB を更新しない | B層のテストで確かめ済み。E2E は当日を基準に期待する |
| 同じ商品名の明細の並び | 仕様が「商品名の昇順」だけで、同名の並びを決めていない |
| 詳細の B04・B05 を押したときの確認ダイアログ | 仕様に無い（`EV-ORD-204` は確認なしで遷移） |
| `SC-ORD-05-I01` の必須の**検証** | 空の選択肢が無い（RC-1）ので、検証は起こらない。表示名「帳票種別＊」は `DEC-ORD-97` で決まり、RC-1・RC-2・RC-15・RC-17 に入れた |
| 詳細の出荷ダイアログ・保存の後に消えた受注の一覧のメッセージ（`DEC-ORD-91`〜`95`） | 帳票は詳細へ行を運ばない（2.4 の X-7）。前の回のケースが守っている |
| 二重送信の防止（`Fx_OnSubmit`）で、帳票・詳細の新しいボタンを 2 回押す | 決定のレポートの決定 2（ケース 1 の詳細）と同じ読み：`<a>` か `WebCustomButton` かは実装の決定で、どちらでも二重送信のケースは作らない（`EV-ORD-204`・`504` に、二重送信の要求は無い） |
| ブラウザの戻る・再読み込みの挙動 | 仕様に無い（帳票は GET で再読み込みでき、`DEC-ORD-71` の範囲外の入力を含まない） |

## 5. 仕様の決定

**この文書で新しく人に上げる仕様の決定は無い。** ケース 1 の段 1 で上げた 2 件は、どちらも答え済みで、決定記録に入った（NorthwindDbSampleSpec@1ef3ca8）。この文書は、決定記録の「決定」の欄を読み、期待と合うことを確かめた。

| 決定 | 答え | この回での当て方 |
| --- | --- | --- |
| DEC-ORD-96（帳票の `ERR-NOTFOUND` で保持したページが無くなっていたら） | 最終ページ（保持しているページ番号も最終ページ） | RC-24。`back=1` の復元の経路は、復帰・削除・`ERR-NOTFOUND` で同じ（`EV-ORD-101` 手順 3）。Web Forms は一覧の ViewState と Session の一覧状態の両方を最終ページに合わせる作りが要る（段 4）。画面から見分けられるのは、続けて「前へ」を選んだときのページ |
| DEC-ORD-97（帳票種別の表示名と、印刷での表示名の扱い） | 「帳票種別＊」を出し、印刷では表示名も除く | RC-1・RC-2（表示名）、RC-15・RC-17（印刷で除く） |

**規約の適用として扱ったこと（決定として上げない。2.1）**：印刷をメインボタンに含めない（規約「画面共通」が直接決めている）／種別の切替がサーバへ要求を出すか（仕様は DB アクセスをしないことだけを決めている。Web Forms はどちらの作りでも仕様を満たす。テストは両方で通る確かめにした）／印刷の除外を画面の中で行うこと（マスタ ページの構造から、できる）。**仕様と Web Forms の作りが合わないと分かったものは無い**。

## 6. 段 2 の見込み（予定。HEAD の実装で流して確かめ、実際の値は段 2 の報告に書く）

- **Red の土台**：`Aspx\OrdTf\OrdTfReport.aspx`（`footerScreen.master` を使うコンテンツ ページ。`cphHeaderScripts`・`ContentPlaceHolder_A`・`cphFooterScripts` を持つが、**要素は置かない**）と `.aspx.cs`（`MyBaseController` の派生。`UOC_FormInit`・`UOC_FormInit_PostBack` は空）・`.aspx.designer.cs`、`WebForms_Sample.csproj` への登録（`Content Include` と `Compile Include`〔`DependentUpon`〕）。**UTF-8 BOM 付き**。ビルドが通り画面を開ける最小の土台。詳細に `#btnDelivery`・`#btnInvoice` は置かない（置くと RC-12・13 が最初から通る）。
- **最初から通りうるケース**：なし（予定）。RC-4・5・25 は土台の `OrdTfReport.aspx` が一覧へ移らなければ最初の `Expect`（`#orderList`）で落ちる。RC-12・13（`OrdTfDetailScreenTests` に足す）は `#btnDelivery` の `Expect` で、RC-21・22・23・24 は帳票の `#reportTitle`（RC-21 は `#btnDelivery` の `Expect`）で落ちる（帳票の前の部分は HEAD で通る）。ケースが最初から通ってしまったら、段 2 の報告に書き、壊す確かめで実装を見ていることを確かめる（`TESTING.md` 4）。**RC-3 の `tbody tr` が 0 行・RC-14 の要求 0 件は、要素が無くても通りうる**ので、同じケースの前の `Expect`（`#reportTitle` など）で落ちることを確かめる。
- **不確かなこと（段 2 で実測して書く）**：(a) RC-15 の（1）で、マスタ ページの `.page-header`・`.nav-side-menu` が画面のメディア（Playwright の既定の viewport）で可視か（`.nav-side-menu` は `col-sm-4 col-md-3`。可視でなければ、期待が成り立たない。ケース 1・2 では可視）。(b) RC-21 の入り方（`ClickEditAsync` → ポストバックでエラーが同じ応答に出る）が、詳細の既存のケースと同じに動くか。(c) RC-8 の `AddressGap.MaxGap` を `#shipTo` に使う（ケース 3 の詳細の `#customerAddress` と同じ使い方）。(d) 温め（WU-1）に足す帳票の行が、土台の空の画面で落ちないこと。(e) RC-11・17 の切替が、実装によってポストバックになっても、待ちの順（`#reportTitle` を先に待つ）で安定するか（段 4 の流しで確かめる）。
- **テストのファイル**：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfReportScreenTests.cs`（新規）と、`OrdTfDetailScreenTests.cs`（RC-12・RC-13 の 2 メソッドを**足すだけ**。既存のメソッドは変えない）、`AppHost.cs`（温めの画面の一覧に帳票の 1 行を**足すだけ**）。ほかの既存のテストのファイルは変えない。`TestData.cs` は足さない（`NewOrder`・`NewProduct`・`NewDetail`・`NewOrdersSequence`・`DeleteOrder`・`DeleteProduct`・`BumpOrder`・`ShipOrder` で足りる）。
- **段 2 の流し方**：全件の流しは 1 回だけ（0 章）。Red を確かめるのは新しいクラスと、`OrdTfDetailScreenTests` の RC-12・13（`--filter` で絞る。1 回だけ起動する）。段 4 の後に、`OrdTfReportScreenTests` と、詳細に触れる `OrdTfDetailScreenTests`・`OrdTfShipScreenTests`・`OrdTfEditScreenTests`・`OrdTfScreenTests` を、クラスごとに 1 回ずつ流す（直列。重ねない）。net48 の E2E は、先に Web を `msbuild` で組む（テストはビルドしない。`opentouryo-test-e2e-web`）。
- **件数の確かめ**：段 2・段 4 の前後に `scripts/db-counts.ps1` を取る（0 章）。
