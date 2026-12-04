# テスト仕様：受注詳細（登録・編集）・ケース 3（WebForms_Sample・net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@80dbe49（ブランチ proxy/ord-management。本文 `HLD/Common.md`・`HLD/UI_FlowList.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。食い違うときは決定記録が正。決定記録 DEC-ORD-87〜90 を含む。`LLD/ImplementationNotes*`〔実装の記録〕はテストの根拠にしないので、期待に使っていない）。
対象の仕様：[OrdTfEditCase13](./test3-testfirst-OrdTfEditCase13.md)（`SC-ORD-03` I01〜I18・B01〜B04、`EV-ORD-301`〜`309`、`EV-ORD-202`）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「WebForms」（VerifyCaTddForOT のこの時点の版）。
形の参考（**写し元。形の参考だけ**。期待は仕様（本文と決定記録）と規約から起こし、写したケースは 4 章の列「ケース 1 との違い」で、このケースの仕様・規約・Web Forms の作りに照らして 1 件ずつ突き合わせた）：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfEditCase13-mvc-tests.md)（承認済み・実装済み）。
Web Forms の前の回（書式と、Web Forms の確かめ方の手本。**この文書はその上に足す**。書いていないケースは変えない）：[受注一覧](./test3-testfirst-OrdTf-webforms-tests.md)・[メッセージの重なり](./test3-testfirst-OrdTfMessagesCase13-webforms-tests.md)・[受注一覧の追随](./test3-testfirst-OrdTfListCase13-webforms-tests.md)・[受注一覧の直し](./test3-testfirst-OrdTfListCmn15-webforms-tests.md)・[受注詳細（照会・削除）](./test3-testfirst-OrdTfDetailCase13-webforms-tests.md)（YES/NO 確認ダイアログ・`FxDoubleTransmissionCheck`・Session の一覧状態の確かめの手本）・[メインボタンの確かめ](./test3-testfirst-OrdTfLayoutGuard-webforms-tests.md)。
決定のレポート：[test3-testfirst-OrdTfEditCase13-decisions.md](./test3-testfirst-OrdTfEditCase13-decisions.md)（決定 1〜6 はケース 1 の段 1 で代行が答え、ケース 3 にも同じ答えを当てた。6 章）。

## 0. 進め方の前提

- **作るのは E2E だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfEditScreenTests.cs`。新しいクラス。C-26〜C-28・C-73 は作成済みの `OrdTfDetailScreenTests.cs` に足す）。B層（`OrdTfEditInit`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfSave`）は `Shared\` に作成済みで、`Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` が確かめている。**B層・SQL・`Shared\`・`footerScreen.master`・共通の JS・CSS・設定・親クラス 1・2 は変えない**（変えたら止まって報告）。画面が使う B層の戻り値のメンバ・`OrdTfParameterValue` の項目はケース 1・2 が使っているものを使う（足りないものは見つからなかった。計画で確かめる）。B層は変えないので、B層のテストは流さない。
- 変えるコード（段 4。計画で決める）：`Aspx\OrdTf\OrdTfEdit.aspx`・`.aspx.cs`・`.aspx.designer.cs`（新規）、`Aspx\OrdTf\OrdTfDetail.aspx`・`.aspx.cs`（`#btnEdit` に動きを足す。受け取るメッセージを足す）、`WebForms_Sample.csproj` への登録、`Aspx\OrdTf\OrdTf.aspx.cs` の `OrdTfListState`（詳細へ運ぶメッセージの口が要るなら、足すだけ）。
- 共通の前提（前の回と同じ）：`[SetUp]` でログイン（`/Aspx/start/login.aspx`）、E2E の日付は 2198 年、操作の前に `Expect` で要素を待つ（Red を `Expect` の失敗にする）、入力は `FillAsync`・選択は `SelectOptionAsync`（change が発火する）・確定は `BlurAsync`。`[SetUp]` で `SetDefaultTimeout(5000)` の直後に `SetDefaultNavigationTimeout(60000)`。画面の移動が済んだ後の確かめは、初回のコンパイルを待つので長い待ち（60 秒。前の回の `Long`）にする。
- **設定（`WebForms_Sample\WebForms_Sample\app.config`・`Web.config` の実物を読んだ）**：
  - `FxDoubleTransmissionCheck` = `on`（app.config 41 行）：基底クラスがフォームの `onSubmit` に `return Fx_OnSubmit();` を付ける（規約「WebForms」）。**ポストバックはすべてこれを通る**（値を変える操作の自動ポストバックも含む）。
  - `FxScreenTransitionMode` = `off`（同 51 行）：**`FxScreenTransitionCheck` = `on`（53 行）は効かない**（主スイッチが `off`）。UOC が返す文字列は URL。`ScreenTransitionMethod` = `2`（147 行。Redirect）なので、遷移すると**アドレスが変わる**。この回は遷移の制御（`SCDefinition.xml`）を使わない。
  - `FxButtonhistoryMaxQueueLength` = `100`（45 行。確認ダイアログの後処理が、確認を出したボタンの `ButtonID` を判別できる前提）。`FxYesNoMessageDialogPath` = `~/Aspx/FrameWork/myYesNoMessageDialog.aspx`（25 行）。`FxPrefixOfButton` = `btn`（9 行。`btn` で始まる id のボタンは `Click` が自動結線される）。
  - `Web.config`：`sessionState` は `mode="StateServer"`（65 行。`tcpip=127.0.0.1:42424`。**Session に入れる値は直列化できること**）。`httpRuntime targetFramework="4.8"`（215 行。要求の検証は既定のまま。**`<` を含む入力は、何もしないと要求の検証で例外になる**。7 章）。`customErrors` は `RemoteOnly`（194 行）。
- **テストのデータ**：テストが自分で顧客・担当者・配送業者・商品・受注・明細を入れ、`[TearDown]` で消す（落ちても消える）。既存の Northwind2 の行は書き換えない。**この回は登録・編集がデータを書き換える**ので、**テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1` で件数を確かめる**。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と違えば止まって報告する（受注 ID の最大は IDENTITY が進むので比べない）。確かめるのは、段 2・3・4 のテストを流す前と後（流すたびの後）。段 1 は流さない。
- 接続先は `Northwind2`。**環境の事故で後片付けが流れて残ったテストのデータは、自分で消さずに止まって報告する**。

### 0.1 ケース 1（MVC 5）との違い（ケース 3 の作り）

| 項目 | ケース 3（net48 Web Forms） |
| --- | --- |
| 画面の作り | `OrdTfEdit.aspx`（マスタページ `footerScreen.master`）。サーバ コントロールは `ClientIDMode="Static"` で、画面定義の id のまま出す（明細の行の中は CSS の class で指す）。明細入力表は `GridView`（規約「WebForms」：一覧は `GridView`） |
| フッタのメインボタン | マスタ上の `#btnMain1`〜`#btnMain5`（同じフォームの中）。`form=` の紐付けは要らない。保存は `#btnMain1` |
| 値を変える操作 | **サーバへのポストバック**（顧客・商品の選択、単価・割引率・数量・送料の確定、明細行追加・行削除）。ViewState の画面なので、サーバが再計算して描き直す（1.4）。ケース 1 の「画面内の script か往復か」は実装の決定だったが、ケース 3 は**ポストバックに決める**（テストの待ちの形が決まるため。7 章） |
| 確認ダイアログ | `window.confirm` でなく、OpenTouryo の YES/NO 擬似ダイアログ（`ShowYesNoMessageDialog`。規約「WebForms」）。**ダイアログを出すのは、確認を出すポストバックの応答の画面の読み込み後**。「はい」・「いいえ」でフォームを送信する（別のポストバック）。確かめ方は前の回（受注詳細）の `AskDeleteAsync`・`ConfirmFrame`・`AnswerAsync` と同じ（1.4） |
| 二重送信の防止 | `FxDoubleTransmissionCheck`（規約「WebForms」）。画面の script の検証（日付の入力途中）は**それより先**に行い、止めたときは呼ばず、止めないときは必ず呼ぶ（規約「画面共通」）。確かめ方は E2E のスキルの `references/submit-guard.md` と前の回の `SubmitGuard`（変えない） |
| CSRF | Web Forms は ViewState の MAC・イベントの検証。E2E の期待にはしない（5 章 5-3。QUALITY.md 4 節のレビューの観点） |
| 一覧へ戻る | `/Aspx/OrdTf/OrdTf.aspx?back=1`（保持した一覧状態の復元。14 回目に作成済み）と同じ状態で戻る |
| 詳細へ運ぶメッセージ | 保存の成功の情報・出荷済のエラーなどを詳細の `#messageArea` に出す（Redirect をまたぐので、Session の 1 回だけ出す値で運ぶ。実装の決定。7 章） |

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 1.1 P層（Web Forms）の URL と動き

| 対象 | 指定 |
| --- | --- |
| 登録モード | GET `/Aspx/OrdTf/OrdTfEdit.aspx?mode=new`（**14 回目の約束。変えない**。受注 ID は付けない） |
| 編集モード | GET `/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=<受注 ID>`（**このテストが固定する**。受注詳細の `#btnEdit` はここへ遷移する）。URL を直接開ける |
| 保存 | 成功は `/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>` へ Redirect（`ScreenTransitionMethod` = 2）し、詳細の `#messageArea` に完了メッセージ（情報）を出す。**成功後の再読み込み（GET）で二重登録しない**（POST の結果を直接描かず、Redirect する） |
| 確認ダイアログ | OpenTouryo の YES/NO 擬似ダイアログ（出荷先の上書き〔`EV-ORD-302`〕・キャンセル〔`EV-ORD-309`〕）。キャンセルの文言は「入力内容は保存されません。よろしいですか？」。上書きの文言は期待にしない（DEC-ORD-33） |
| 金額の再計算・行の追加削除・商品の反映・顧客の反映 | **ポストバックで反映する**（1.4）。テストは操作の後に反映の完了を待ち、`Expect` で確かめる（画面の振る舞いだけを見る） |
| `ERR-NOTFOUND`（読み込み・顧客選択・商品選択・保存） | 受注一覧へ戻り（`/Aspx/OrdTf/OrdTf.aspx?back=1`。保持された一覧状態。直接開いて状態が無ければ既定の一覧。DEC-ORD-28・40）、`#messageArea` に「対象のデータは存在しません。」（エラー） |
| 編集の読み込みで出荷済 | 受注詳細 `/Aspx/OrdTf/OrdTfDetail.aspx?id=…` へ戻り、`#messageArea` に「出荷済の受注は編集できません。」（エラー） |
| 詳細の `#btnEdit`（`EV-ORD-202`） | 押すと**ポストバック**し、遷移の前に出荷日を読み直す。出荷済なら遷移せず詳細のまま「出荷済の受注は編集できません。出荷を取り消してから編集してください。」（エラー）。未出荷なら編集モードの URL へ遷移する。14 回目の `#btnEdit` の確かめ（活性・非活性・配置・キャプション）は変えない |
| キャンセル（`#btnCancel`） | 編集：`/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>`、登録：`/Aspx/OrdTf/OrdTf.aspx?back=1`。未保存の変更があれば先に確認（F-3・DEC-ORD-37） |

### 1.2 画面の id・class（E2E が決める。段 4 の実装が付ける。ケース 1・2 と同じ名前にする）

| 対象 | 指定 |
| --- | --- |
| 受注 ID（I01） | `#orderId`（テキスト。登録は「（登録時に採番）」、編集は受注 ID） |
| 受注情報の入力（I02・I05〜I09） | `<select id="CustomerID">`・`<select id="EmployeeID">`・`<input id="OrderDate">`・`<input id="RequiredDate">`・`<select id="ShipVia">`・`<input id="Freight">`。顧客・担当者・配送業者の先頭の `<option value="">` が空白。必須の表示名の末尾は「＊」。日付は `<input type="date">`（`TextBox` の `TextMode="Date"`。決定 1：D-1。値は `yyyy-MM-dd`） |
| 顧客情報（I03・I04） | `#customerPhone`・`#customerAddress`（テキスト。顧客が空なら空） |
| 出荷先（I10〜I15） | `<input id="ShipName">`・`ShipAddress`・`ShipCity`・`ShipRegion`・`ShipPostalCode`・`ShipCountry` |
| 項目単位のエラー（`DEC-CMN-05`） | `#<入力の id>Error`（例 `#OrderDateError`・`#FreightError`・`#ShipNameError`）。違反が無いときは空。class に `text-danger` |
| 明細入力表（I16） | `<table id="lineList">`（`GridView`）。`thead th` が見出し、`tbody tr` が行。行の中：`.line-product`（`<select>`。先頭に空白の option）・`.line-unitprice`・`.line-discount`・`.line-quantity`（`<input>`）・`.line-price`・`.line-stock`・`.line-amount`（テキスト）・`.line-remove`（「行削除」。B02）・行内の項目単位のエラー `.line-product-error`・`.line-unitprice-error`・`.line-discount-error`・`.line-quantity-error`（空か `text-danger`）。**空のセルは、空白だけ**（`GridView` は空文字を `&nbsp;` で出す。テストは `^\s*$` で確かめる） |
| 必須の見出し（C-1） | 顧客・担当者・受注日の見出しは `<label for="CustomerID">`・`for="EmployeeID"`・`for="OrderDate"`（Web Forms は `Label` の `AssociatedControlID`）。明細の列見出しは `#lineList thead th` |
| 小計・合計（I17・I18） | `#subtotal`・`#total`（通貨記号なしの千区切り＋小数 2 桁。価格・明細金額も同じ） |
| 共通メッセージ領域 | `#messageArea`（`<div id="messageArea" runat="server">`。直下の子要素 1 つが 1 件。種類は行の class：エラー `text-danger`・警告 `text-warning`・情報 `text-info`。領域自身は class を持たない） |
| 明細行追加（B01。明細表の上部） | `#btnAddLine`（「明細行追加」。常時活性。`#contents` の中で `#footer-buttons` の外） |
| メインボタン（フッタ 5 つ） | `#footer-buttons #btnMain1` =「保存」（B03。活性）。`#btnMain2`〜`#btnMain5` は非活性。5 つとも `#footer-buttons` の中で見える |
| キャンセル（B04。画面下部） | `#btnCancel`（「キャンセル」。常時活性。`#contents` の中で `#footer-buttons` の外） |
| 商品マスタに無い明細の選択肢 | 該当の行の `.line-product` に限り `（商品マスタに無い：ID n）` の `option`（value = n）を足して選択状態にする。ほかの行の選択肢には足さない |
| 詳細の編集ボタン | `#btnEdit`（14 回目に作成済み。フッタの外） |
| 確認ダイアログ（OpenTouryo のフレームワーク機能。14 回目の契約と同じ） | `<div id="AjaxYesNoPseudoDialog">` の直下の `iframe#FxIFrame` の中に、メッセージ `#lblmessage`・ボタン `#btnYes`（「はい」）・`#btnNo`（「いいえ」）。「はい」・「いいえ」を押すと、ダイアログを閉じてフォームを送信する（別のポストバック） |
| 入力欄（C-1 の数え方） | `#contents input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=image]):not([type=reset]), #contents select, #contents textarea`（ViewState・`HiddenField` の `hidden` とボタンは数えない。14 回目の選択子と同じ） |

### 1.3 E2E の補助（ケース 3 の `WebForms_Sample.E2ETests` に足す。既存の呼び出しは変えない。ケース 1 の同名のものと同じ形。**足すものはこの表のものだけ**）

| 足すもの | 内容 |
| --- | --- |
| `TestData`（static） | `GetOrder(orderId)`（`OrderRow`：`CustomerID`・`EmployeeID`・`OrderDate`・`RequiredDate`・`ShippedDate`・`ShipVia`・`Freight`・`Ship*`・`RowVersion`）、`GetDetails(orderId)`（`DetailRow`：`ProductID`・`UnitPrice`・`Quantity`・`Discount`・`RowVersion`。ProductID 昇順）、`ShipOrder`（`ShippedDate` を設定し `RowVersion + 1`）・`SetDiscontinued`・`GetUnitsInStock`・`SetUnitsInStock`・`CountOrdersOfCustomer`・`CountOrdersOfShipName`・`DeleteCustomer`（受注は消さない。後片付けは無い行の削除でも落ちない）。**作成済みの `NewCustomer`・`NewOrder`・`NewProduct`・`DeleteProduct`・`NewDetail`・`NewOrdersSequence`・`CountOrders`・`CountDetails`・`GetRowVersion`・`BumpOrder`・`DeleteOrder`・`SetShippedDate` は変えない（そのまま使う）** |
| `TestData.CleanUp`（拡張） | 記録した受注に加え、記録した顧客を持つ受注とその明細、保存で採番された受注 ID（`Track`。詳細の `#orderId` を読んだ直後に呼ぶ）を、落ちても消す |
| `DateInput.cs`（新規。`namespace WebForms_Sample.E2ETests`） | `IsBadInputAsync`・`TypePartialAsync`（入力途中の値を作り、`badInput = true`・`value = ""` を前提として確かめる）・`RecordPosts`・`ExpectNoPostAsync`（ケース 1 の `DateInput` と同じ形） |
| `MessageRows`（拡張） | `MsgRow` に `Pattern`（`Regex`）を足し、`ErrorRow(Regex)` を足す（ケース 1 の同名のものと同じ形。`Matches` は `Pattern` があれば `IsMatch`、無ければ従来どおり文言の一致）。**既存の `ErrorRow(string)`・`WarningRow`・`InfoRow`・`ExpectRowsAsync`・`ExpectNoRowsAsync` の呼び出しと照合は変えない**（足すだけ。2 章の「期待値の変更は無い」と矛盾しない）。C-33・C-70・C-71 の「空でない文言」（DEC-ORD-31）に使う |
| `SubmitGuard`（作成済み・変えない） | `HoldAndCountPostsAsync`・`ClickTwiceWhileSendingAsync`・`WatchProgressDialogAsync`・`ExpectProgressDialogAsync`・`ExpectNoProgressDialogAsync`。作成済みの `MessageRows` の `ErrorRow(string)`・`WarningRow`・`InfoRow`・`ExpectRowsAsync`・`ExpectNoRowsAsync` も使う |

### 1.4 操作の待ち方（Web Forms のポストバック。ケース 1 で起きた揺れを、最初から防ぐ）

**値を変える操作は、ポストバックの応答と、結果の反映を待ってから、次の入力をする。** ポストバックは画面全体を差し替えるので、反映の前に入力すると、入力が消えるか、古い画面に入る（ケース 1 の段 4 で、商品の選択の応答の前に単価を入れる・保存を押すテストが揺れた。同じ形の揺れを防ぐ）。

- **`PostbackAsync(action)`（`OrdTfEditScreenTests` の中の部品）**：対象の要素が見えて操作できる（`ToBeEnabledAsync`）のを `Expect` で待ち、**押す前に `page.EvaluateAsync("() => window.__pbOld = true")` で今の文書に印を付け**、`page.RunAndWaitForResponseAsync(action, 応答の method が POST, 待ち 60 秒)` の後、**`page.WaitForFunctionAsync("() => !window.__pbOld")` で印が消える（新しい文書に替わった）のを待つ**（応答が届いた時点では前のページが読み込み済みのまま残っていることがあり、`WaitForLoadStateAsync` だけでは、「変わらない」「〜のまま」「0 件」の期待が、ポストバックの前の古い画面で先に通る。「いいえで上書きしてしまう」「不正値でも再計算する」作りが通りうる）。
  - **Redirect する操作**は印が消えるのを待たず、遷移先の要素・URL を長い待ちで `Expect` する（下の「ポストバックの後に Redirect する操作」）。
  - 「変わらない・〜のまま・0 件」の期待は、印が消えた後（新しい文書）で確かめる。C-7・C-12・C-23・C-39 もこの待ちを通した後の期待である。
  - 使う操作：`SelectOptionAsync`（顧客・商品。`.line-product`・`#CustomerID`）、`BlurAsync` による確定（`#Freight`・`.line-unitprice`・`.line-discount`・`.line-quantity`。`FillAsync` の後に確定）、`#btnAddLine`・`.line-remove`・`#btnCancel`・`#btnMain1`・`#btnEdit` を押す。**ポストバックしない入力**（`#EmployeeID`・`#ShipVia`・`#OrderDate`・`#RequiredDate`・`#ShipName`〜`#ShipCountry` の入力）は `PostbackAsync` に通さない。
  - 値が変わらない確定（同じ値の入力）は change が起きずポストバックしないので、テストは必ず**違う値**を入れる。
- **反映の待ちは `Expect` で結果を見る**：商品の選択の後は、`.line-unitprice` の `ToHaveValueAsync(NumRe(単価))` で反映を待ってから、単価・数量を入れる・保存を押す（**`LineSelectAsync(row, product)` は `PostbackAsync` の印の待ち〔新しい文書に替わる〕だけを含む。単価の反映を `Expect` で待つのは、続けて入力・保存する所だけ**：`FillRegisterAsync`・C-22・C-33・C-35・C-55・C-56（`SwapToNAsync`）・C-70。C-16・C-17・C-24・C-51 は値の期待として確かめる。C-78 は `.line-product` の値で待つ。商品を空白に戻す操作は印の待ちだけで、C-19 は単価が空になることを期待として確かめる）。顧客の選択の後は `#customerPhone` を待つ（空に戻す操作は空になるのを待つ）。行の追加・削除の後は `#lineList tbody tr` の行数を待つ。
- **ポストバックの後に Redirect する操作**（保存の成功・`ERR-NOTFOUND`・キャンセルの承認・確認ダイアログの「はい」で遷移するもの・`#btnEdit`）：応答（302）まで `PostbackAsync` で待ち、その後の画面は **`Expect` で遷移先の要素・URL を長い待ち（60 秒）で待つ**。DB を読むのは、保存の POST の応答の後（応答の前に読むと、保存の処理より前で、必ず元の値になり通ってしまう）。
- **確認ダイアログの操作**（`OrdTfEditScreenTests` の中の部品。前の回の `AskDeleteAsync`・`AnswerAsync` と同じ形）：確認を出すポストバック（`PostbackAsync`）の後に、`#AjaxYesNoPseudoDialog` が見えるのを待つ（10 秒）。確認の文言は `page.FrameLocator("#AjaxYesNoPseudoDialog > #FxIFrame").Locator("#lblmessage")`。`AnswerAsync(yes)` は `#btnYes`／`#btnNo` が見えるのを待ってから、フォームの送信の応答（POST）を待って押す（Redirect のときは遷移先を `Expect` で待つ）。**「確認ダイアログが出ない」の確かめ**：直前のポストバックの結果（例：`#ShipName` が K の会社名に変わった）を `Expect` で待ってから、`#AjaxYesNoPseudoDialog` が 0 件であること。
- **日付の入力は `yyyy-MM-dd`**（決定 1：D-1）。
- 「操作 → 期待」に書いた順は、この待ちを通した順である（4 章の表では「（待つ）」を省く）。

## 2. 期待値の変更

**無い**（足すだけ）。既存の `OrdTfDetailScreenTests`・`OrdTfScreenTests` の期待は変えない。14 回目の `新規登録_…`（`/Aspx/OrdTf/OrdTfEdit.aspx?mode=new` への遷移の URL の確かめ。`OrdTfScreenTests.cs` の `EditUrl`）は URL だけを見るので変えない（編集の画面が実在するようになっても、URL の期待は変わらない）。受注詳細の `#btnEdit` の期待（活性・非活性・フッタの外・キャプション・配置）は変えず、**押したときの遷移の期待を足す**（4 章 C-26〜C-28）。
`#btnEdit` を押したときにポストバックするようになるが、14 回目のケースに `#btnEdit` を**押す**ものは無い（`btnEdit` を参照する箇所は活性・非活性・配置・キャプションの確かめだけ。実物を `grep` で確かめた）。
`.claude/`・`tools/`・`.githooks/`（仕組み）は変えない。

## 3. 決定記録の洗い出し（`LLD/Decisions/Orders.md`・`Common.md`）

ケース 1 と同じ洗い出し（版は同じ 80dbe49。全件の題・対象・決定を読み、当たるものは全文を読んだ）。Web Forms での当たり方の違いは「ケース」の列に書いた。

### 3.1 当たるもの（4 章のケースに当てた）

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-ORD-01 | 送料の空欄の保存 | B層（確かめ済み）。E2E は作らない（5-1） |
| DEC-ORD-09・29 | 日付は `yyyy/MM/dd`。空白だけは未指定 | C-44〜C-48・C-75（`type="date"` の形式違反）。空白だけは B層 |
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
| DEC-ORD-43 | 商品が空の行も 1 行に数える（`VAL-REQUIRED`） | C-34（検証エラーの項目の行。DEC-ORD-48 も同じ）・C-77 |
| DEC-ORD-44 | 在庫超過の警告（共通メッセージ領域に 1 行。超える行が残る間は消さない。読み込みと変更のたびに判定。NULL は数えない） | C-21・C-58〜C-62・C-65〜C-66 |
| DEC-ORD-46 | 価格の丸めは四捨五入 | C-22（画面の確かめ。丸めの全パターンは B層） |
| DEC-ORD-48 | 編集でも必須 | C-34 |
| DEC-ORD-84 | 重複のエラーと既存の警告が両方出る（エラーが先。エラーが消える時機は定めない） | C-63・C-64 |
| DEC-CMN-01 | メッセージは文言で定める（ID は期待にしない） | 文言を期待にするすべてのケース |
| DEC-CMN-02・03 | 明細が無い受注の小計は 0・送料 NULL は 0 として足す | DEC-CMN-03 は B層で確かめ済み（E2E は作らない。5-1）。DEC-CMN-02 は編集の読み込みを C-77（DEC-ORD-90）で E2E として確かめる（B層は変えないので B層のテストは足さない。決定 6） |
| DEC-CMN-04・05 | 関連チェックは共通メッセージ領域だけ・項目単位は項目の直下だけ | C-12・C-23・C-33・C-34・C-70・C-71 |
| DEC-CMN-07 | `ERR-DB`・`PRE-DB`・システム エラーは定めない（基盤のエラー画面） | 期待にしない（5-7） |
| DEC-ORD-87 | 出荷済になっていた受注の ERR-CONFLICT の再表示は受注詳細へ戻し、ERR-CONFLICT と出荷済のエラーの 2 行（順は問わない） | C-74b（DB の状態は C-74） |
| DEC-ORD-88 | 単価・割引率の列見出しにも「＊」 | C-1 |
| DEC-ORD-89 | 保存の検証エラーで描き直すとき、廃番になった商品の選択を残す（その行の選択肢だけに足す） | C-70（登録）・C-76（編集で足した行）・C-78（編集で商品を替えた行） |
| DEC-ORD-90 | 明細が 0 件の受注を編集で開いたら空行を 1 行（小計 0.00・合計は送料だけ） | C-77 |
| DEC-ORD-49 | 編集の保存で、読み込み時の明細を名乗るのに DB に無い行の扱いは定めない。ただし画面が送る読み込み時の商品 ID を信じて検証を外さない | B層で確かめ済み（`OrdTfBusinessTests` の `[Basis("DEC-ORD-49")]`）。P層は読み込み時の値（ViewState）を画面の主張として B層に渡すだけで、P層で検証を外す判断をしない（段 4 のレビューの観点） |
| 規約「画面共通」：同時に当たるメッセージ（全部出す・エラー → 警告 → 情報・script は自分の行だけ足し引き・サーバの行は消さない） | 決定記録 DEC-ORD-44・73・82・84 と合わせて | C-63〜C-71。**ケース 3 は再計算がサーバ側（ポストバック）なので、「script は自分の行だけ」は、サーバが今回の表示の警告を作り直し、完了・エラーの行を重ねることで満たす**（見える結果は同じ） |
| 規約「画面共通」：日付の入力途中の値（段 4 のレビューの指摘 1・決定 8） | 値を反映・保存する送信は画面の script で止めて形式の違反を出す。入力を捨てる送信（キャンセル）は止めず、確認の変更の判定は「変更あり」とみなす | C-79〜C-83（C-45〜C-48・C-75 は保存の経路） |
| 規約「WebForms」（確認ダイアログは `ShowYesNoMessageDialog`・二重送信の防止は `FxDoubleTransmissionCheck`） | 確認は擬似ダイアログ・保存の二重送信の防止 | C-6・C-7・C-39〜C-43（確認）、C-33・C-45〜C-50（送信の防止） |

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

## 4. 画面の E2E（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfEditScreenTests.cs`。新しいクラス。C-26〜C-28・C-73 は `OrdTfDetailScreenTests.cs` に足す）

### 4.0 前提の略称（ケース 1 と同じ。テストが入れて消す）

- **Ctx**：顧客 K（電話 `03-1111-1111`・住所 `A1`・市 `C1`・地域 `R1`・郵便番号 `P1`・国 `Jp`）・K2（`03-2222-2222`・`A2`・`C2`・`R2`・`P2`・`Us`）、担当者 E、配送業者 S、商品 P1（単価 `10.00`・在庫 100）・P2（`20.00`・在庫 100）。
- **編集用の受注**：K・E・S、受注日 `2198/03/05`、要求納期 `2198/04/01`、送料 `5.00`、Ship* = `ShipTo Co`・`4-5-6 Ginza`・`Chuo`・`Tokyo`・`104-0061`・`Japan`。明細は各ケースで指定。
- **一覧状態を作る**：顧客 K の受注 N 件（i 番目 = `2198/01/01` + i 日）を入れ、`/Aspx/OrdTf/OrdTf.aspx` で K を検索 → 必要なら次へ。
- 日付の入力値は `yyyy-MM-dd`。「確認ダイアログ」は擬似ダイアログ（1.4）。**操作の待ちは 1.4 のとおり**（表では省く）。
- 列「ケース 1 との違い」：ケース 1 の同名のケースと突き合わせて、変えたところ・足したところ。無いものは「同じ」。

### 4.1 登録の表示・顧客選択（EV-ORD-301・302）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-1 | 登録_初期表示 | EV-ORD-301 手順 2・4・5, SC-ORD-03-I01・I06・I09・I16・I17・I18・B01・B03・B04, DEC-ORD-39, SC-ORD-03-B01・B02・B04, 共通仕様 4 節（必須の＊）, DEC-ORD-88, cmn-framework.md の画面共通 | Ctx | `/Aspx/OrdTf/OrdTfEdit.aspx?mode=new` を開く | `#orderId` =「（登録時に採番）」。`#OrderDate` = 今日（`yyyy-MM-dd`）。`#Freight` が数値 0（`0`・`0.00` どちらでもよい）。`#CustomerID`・`#EmployeeID`・`#ShipVia` の選択が空白。`#RequiredDate` と `#ShipName`〜`#ShipCountry` が空。`#customerPhone`・`#customerAddress` が空。`#lineList tbody tr` が 1 行（商品の選択が空・`.line-discount` = 0・`.line-quantity` = 1・`.line-remove` は非活性）。`#subtotal`・`#total` = `0.00`。`#btnAddLine` が活性。`#btnMain1` が活性でキャプション「保存」、`#btnMain2`〜`#btnMain5` が非活性。**`#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ見える**（`ToBeVisibleAsync`）。`#btnCancel` が活性で `#footer-buttons` の外（`#footer-buttons #btnCancel` が 0 件）。`#messageArea` が空。`#contents` の入力（1.2 の選択子）が、受注情報 6・出荷先 6・明細の各行 4 の計 16 個だけ（ほかに入力欄を置かない）。**配置**：`#footer-buttons #btnAddLine` が 0 件。`ExpectBeforeAsync("#btnAddLine", "#lineList")`（B01 は明細表の上部）・`ExpectBeforeAsync("#lineList", "#btnCancel")`（B04 は画面下部）。`#lineList tbody tr .line-remove` の数が行の数と同じ（B02 は明細表の各行）。**必須の「＊」**：顧客・担当者・受注日の見出しと、明細の商品・数量の列見出しの末尾が「＊」（単価・割引率の列見出しの末尾も「＊」。DEC-ORD-88） | 同じ。**メインボタンはマスタ上のボタン**（`form=` の紐付けは無い）。`#lineList` は `GridView`（見出しは `thead`）。入力欄の数え方は 14 回目の選択子（1.2） |
| C-2 | 登録_選択肢 | EV-ORD-301 手順 1, OD-T3, SC-ORD-03-I02・I05・I08・I16 列 1 | Ctx と廃番の商品 Q | 登録を開く | `#CustomerID` の最初の option が空白で K・K2 の会社名がある。`#EmployeeID`・`#ShipVia` も先頭が空白で E・S がある。`.line-product` の選択肢に P1・P2 があり Q が無い | 同じ |
| C-3 | 顧客選択_顧客情報と出荷先の既定値 | EV-ORD-302 手順 3・4, ORD-T6, DEC-ORD-45・18 | Ctx | 登録を開き `#CustomerID` で K を選ぶ | `#customerPhone` = 電話。`#customerAddress` が K の住所・市・地域・郵便番号・国の要素を含む（区切り・順の細部は期待にしない）。`#ShipName` = K の会社名、`#ShipAddress`・`#ShipCity`・`#ShipRegion`・`#ShipPostalCode`・`#ShipCountry` = K の各項目。確認ダイアログが出ない | 同じ。**「出ない」は 1.4 の形**（反映を待ってから `#AjaxYesNoPseudoDialog` が 0 件） |
| C-4 | 顧客選択_自動設定のままなら確認なしで上書き | EV-ORD-302 手順 4, DEC-ORD-32 | Ctx | 登録を開く → K → K2 | 2 回目も確認ダイアログが出ない。`#ShipName` と他の出荷先が K2 の値 | 同じ |
| C-5 | 顧客選択_検証エラーの後も自動設定のままなら確認なしで上書き | EV-ORD-302 手順 4, DEC-ORD-32, EV-ORD-308 手順 1 | Ctx | 登録を開く → K を選ぶ → `#Freight` に `-1` → `#btnMain1`（検証エラーで留まる）→ K2 を選ぶ | 確認ダイアログが出ない。出荷先が K2 の値（検証エラーの描き直しの後も、自動で入った値を変えていなければ「手入力」とみなさない） | 同じ。**Web Forms は「自動で入れた値」を ViewState で持つ**（持ち方は実装の決定。テストは見えるふるまいだけ） |
| C-6 | 顧客選択_手入力があれば確認して承認なら上書き | EV-ORD-302 手順 4, DEC-ORD-32・33 | Ctx | 登録を開く → `#ShipName` に `手入力` → K を選ぶ → 確認の「はい」 | 確認ダイアログが 1 回出る（`#AjaxYesNoPseudoDialog` が見える。文言は期待にしない）。「はい」の後、`#ShipName` = K の会社名。`#customerPhone` = K の電話 | **確認が `window.confirm` でなく擬似ダイアログ**（`#btnYes` を押すとフォームを送信する別のポストバック）。確認を出す 1 回目のポストバックで `#customerPhone` は反映される（顧客情報の反映は上書きと別。C-7） |
| C-7 | 顧客選択_手入力があれば確認して取り消しなら上書きしない | EV-ORD-302 手順 3・4 | Ctx | 同上で確認の「いいえ」 | `#ShipName` = `手入力` のまま。`#ShipAddress` などは空のまま。`#customerPhone` は K の電話に変わる（顧客情報の反映は上書きと別）。`#customerAddress` が K の住所の要素を含む | 同じ（取り消しは `#btnNo`）。**`#customerAddress` の確かめを足した**（DEC-ORD-45。取り消しでも顧客情報は反映される） |
| C-8 | 顧客選択_空に戻すと顧客情報だけ消える | EV-ORD-302 手順 1 | Ctx | 登録を開く → K → 空白 | `#customerPhone`・`#customerAddress` が空。`#ShipName` は K の会社名のまま。確認ダイアログが出ない | 同じ |
| C-9 | 顧客選択_編集では出荷先を変えない | EV-ORD-302 手順 5 | 編集用の受注（K・Ship* あり）、顧客 K2 | 編集を開く → `#CustomerID` で K2 | `#customerPhone` が K2 の電話に変わる。`#ShipName`〜`#ShipCountry` が受注の値のまま。確認ダイアログが出ない | 同じ |
| C-10 | 顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ | EV-ORD-302 手順 2, ERR-NOTFOUND, DEC-ORD-40・28・86, 画面遷移 F-4 | 顧客 K2（受注 25 件）と、受注の無い顧客 K1。`/Aspx/OrdTf/OrdTf.aspx` で K2 を検索 → 次へ（「2 / 2 ページ」）→ `#btnNew` | 登録を開く（K1 が選択肢にある）→ テストが `DeleteCustomer(K1)` → `#CustomerID` で K1 | 一覧が表示される（`#orderList` が見え `#orderId` は無い。長い待ち）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。保持された一覧状態：`#CustomerID` = K2・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 25 件」・一覧 5 行 | 同じ。一覧へ戻るのは `/Aspx/OrdTf/OrdTf.aspx?back=1`（14 回目の復帰の仕組み。メッセージは Session の 1 回だけ出す値で運ぶ） |

### 4.2 送料・明細行・商品選択・再計算（EV-ORD-303〜307）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-11 | 送料_変更で合計が変わる | EV-ORD-303 手順 2, 共通仕様 3 節 | 登録。行 1：P1（`10.00`・割引 0・数量 2。小計 `20.00`） | `#Freight` に `5.5` を入れて確定 | `#total` = `25.50`・`#subtotal` = `20.00`。`#FreightError` が空 | 同じ（確定のポストバックを待つ） |
| C-12 | 送料_不正値はエラーで合計を変えない（TestCase：`-1`／`abc`） | EV-ORD-303 手順 1, VAL-NUMERIC, DEC-CMN-05 | C-11 の後（合計 `25.50`） | `#Freight` に各値を入れて確定 | `#FreightError` が空でなく `text-danger`。`#total` = `25.50` のまま。`#messageArea` が空 | 同じ。**`#Freight` は `TextMode` が単一行のテキスト**（`abc` が入る型にする。`type=number` にしない） |
| C-13 | 明細行追加_空行が足され既存の入力は残る | EV-ORD-304 手順 1〜3, SC-ORD-03-B01 | 登録。行 1 に P1・数量 3 | `#btnAddLine` | 2 行。行 2：商品の選択が空・`.line-discount` = 0・`.line-quantity` = 1・単価が空。行 1 の入力（P1・数量 3）が残る。行 1・行 2 の `.line-remove` が活性 | 同じ。**ポストバックで描き直しても、行 1 の入力（ViewState に持つ今の値）が残ること**（Web Forms で起きやすい不具合の確かめ） |
| C-14 | 明細行削除_行が減り金額が再計算される | EV-ORD-305 手順 2〜4 | 登録。行 1：P1（`10.00`・0・数量 2）、行 2：P2（`20.00`・0・数量 1）。小計 `40.00` | 行 1 の `.line-remove` | 1 行（P2）。`#subtotal` = `20.00`。`.line-remove` が非活性 | 同じ |
| C-15 | 明細行削除_1行のときは削除できない | EV-ORD-305 手順 1, SC-ORD-03-B02 | 登録（1 行） | 行 1 の `.line-remove` の活性を見る | 非活性 | 同じ |
| C-16 | 商品選択_単価と在庫と金額が反映される | EV-ORD-306 手順 4・5, OD-T2, 共通仕様 3 節 | 商品 P（単価 `12.50`・在庫 20） | 登録 → 行 1 で P を選ぶ（数量は既定 1） | `.line-unitprice` = `12.50`・`.line-stock` = `20`・`.line-price` = `12.50`・`.line-amount` = `12.50`。`#subtotal`・`#total` = `12.50`。`#messageArea` が空（警告が出ない） | 同じ。`ExpectNoRowsAsync` で確かめる |
| C-17 | 商品選択_在庫がNULLの商品は在庫を空にする | EV-ORD-306 手順 4, 共通仕様 4 節 | 商品 P（在庫 NULL） | 行 1 で P を選ぶ | `.line-stock` が空。`#messageArea` が空 | 同じ |
| C-18 | 商品選択_重複は元に戻してエラーを出す | EV-ORD-306 手順 2, OD-T1, ERR-BIZ | 行 1：P1 を選択済み、行 2 を追加 | 行 2 で P1 | 行 2 の商品の選択が空に戻る。`#messageArea` が「この商品は既に明細に存在します。数量を変更してください。」のエラー 1 行。`#subtotal` は行 1 だけの値 | 同じ |
| C-19 | 商品選択_空に戻すと行の値が消える | EV-ORD-306 手順 1 | 行 1：P（`12.50`・数量 2）選択済み | 行 1 の商品を空白に戻す | `.line-unitprice`・`.line-stock`・`.line-price`・`.line-amount` が空。`#subtotal` = `0.00`・`#total` = 送料だけ | 同じ |
| C-20 | 商品選択_他の利用者が消した商品はERR_NOTFOUNDで一覧へ | EV-ORD-306 手順 3, ERR-NOTFOUND, DEC-ORD-40 | 商品 P | 登録を開く → テストが `DeleteProduct(P)` → 行 1 で P を選ぶ | 一覧が表示される（`#orderList` が見え `#orderId` は無い。長い待ち）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行 | 同じ |
| C-21 | 在庫超過_警告が出て入力は妨げない | EV-ORD-306 手順 6, EV-ORD-307 手順 3, 共通仕様 4 節, DEC-ORD-44 | 商品 P（在庫 5） | 行 1 で P を選び `.line-quantity` を `6` → 続けて `5` に直す | `6` の後：`#messageArea` が「在庫数を超えています。」の警告 1 行。`.line-quantity` = 6 のまま。`5` に直した後：`#messageArea` が空（超える行が無くなったら消す。DEC-ORD-44） | 同じ |
| C-22 | 明細の再計算_単価・割引率・数量の変更 | EV-ORD-307 手順 2, 共通仕様 3 節, DEC-ORD-46 | 商品 P（`0.50`） | 行 1 で P → `.line-unitprice` = `0.50`・`.line-discount` = `0.15`・`.line-quantity` = `3` | `.line-price` = `0.43`（`0.425` を四捨五入。切り捨て・偶数丸めなら `0.42`）・`.line-amount` = `1.28`・`#subtotal` = `1.28`。数量 `1`・割引 0・単価 `100` にすると `.line-amount` = `100.00` | 同じ（根拠は DEC-ORD-46。DEC-ORD-26 は照会だけ）。**値を 1 つ入れるたびにポストバックなので、1 つずつ反映を待ってから次を入れる**（1.4。`0.50` は既に反映された値と同じなので、`.line-unitprice` は変えずに残す） |
| C-23 | 明細の再計算_不正値は項目にエラーを出して再計算しない（TestCase：単価 `-1`／割引率 `1.5`／数量 `0`） | EV-ORD-307 手順 1, VAL-NUMERIC, DEC-CMN-05 | 行 1：P（`10.00`・0・数量 2。`.line-amount` = `20.00`） | 該当項目に各値を入れて確定 | 該当の `.line-*-error` が空でなく `text-danger`。`.line-amount`・`#subtotal` が `20.00` のまま。`#messageArea` が空 | 同じ |

### 4.3 編集の読み込み・詳細の編集（EV-ORD-301・202）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-24 | 編集_読み込み | EV-ORD-301 手順 3, SC-ORD-03-I01〜I18 | 編集用の受注（送料 `34.50`）。明細は A（`100.00`・割引 0.15・数量 10）・M（`50.00`・0.25・数量 2）・X（`20.00`・0.05・数量 3）を **M・X・A の順に入れる** | `/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=<受注>` を開く | `#orderId` = 受注 ID。`#CustomerID`・`#EmployeeID`・`#ShipVia` の選択が K・E・S。`#OrderDate` = `2198-03-05`・`#RequiredDate` = `2198-04-01`・`#Freight` = 34.5・`#ShipName`〜`#ShipCountry` が受注の値。`#customerPhone` = K の電話。3 行で A・M・X の順（商品名順）、各行の商品・単価・割引（`0.15`・`0.25`・`0.05`）・数量・価格（`85.00`・`37.50`・`19.00`）・明細金額（`850.00`・`75.00`・`57.00`）。`#subtotal` = `982.00`・`#total` = `1,016.50`。`#btnMain1` が活性。`.line-remove` が活性。**`#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ見える**（`ToBeVisibleAsync`） | 同じ（ケース 1 で起こし直した数量・金額。`100.00 × (1-0.15) × 10 = 850.00`・`50.00 × 0.75 × 2 = 75.00`・`20.00 × 0.95 × 3 = 57.00`。並びは `EV-ORD-301` 手順 3-4「商品名の昇順」）。URL が Web Forms |
| C-25 | 編集_廃番の既存明細は選択状態で残り他の行の選択肢には無い | EV-ORD-301 手順 3-5, OD-T3, DEC-ORD-41 | 受注 1 件に廃番でない P と廃番の Q の明細 | 編集を開く | 2 行。Q の行の `.line-product` の選択が Q（選択肢に Q を含む。**「（廃番）」の付記の有無は期待にしない**）。P の行の `.line-product` の選択肢に Q が無い | 同じ |
| C-26 | 詳細の編集_編集画面へ遷移する（`OrdTfDetailScreenTests`） | EV-ORD-202 手順 2, SC-ORD-02-B01 | 未出荷の受注 1 件（K・E） | 詳細を開き `#btnEdit` | URL が `/Aspx/OrdTf/OrdTfEdit.aspx`・`mode=edit`・`id` = 受注 ID（パスは大文字小文字を区別しない）。`#orderId` = 受注 ID。`#CustomerID` が受注の顧客 | 同じ。**`#btnEdit` はポストバックして Redirect する**（押すと 14 回目の「何もしない」でなくなる。遷移は長い待ちで見る） |
| C-27 | 詳細の編集_表示後に出荷確定されたら遷移せずエラー（`OrdTfDetailScreenTests`） | EV-ORD-202 手順 1, ORD-T4, ERR-BIZ | 未出荷の受注 1 件 | 詳細を開く（`#btnEdit` が活性）→ テストが `ShipOrder` → `#btnEdit` | 詳細のまま（`#orderId` = 受注 ID・編集の `#CustomerID` が無い）。`#messageArea` が「出荷済の受注は編集できません。出荷を取り消してから編集してください。」のエラー 1 行 | 同じ。**詳細は ViewState の `PCanEdit` でなく、押したときに DB を読み直した値で判定する**（表示後の出荷を検出するため。テストの期待は同じ） |
| C-28 | 詳細の編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る（`OrdTfDetailScreenTests`） | 規約：同時に当たるメッセージ, EV-ORD-202 手順 1, ORD-T4, ERR-BIZ, DEC-ORD-73 | 未出荷の受注に、存在する商品 A と消した商品 Za の明細 | 詳細を開く（警告が出る）→ `ShipOrder` → `#btnEdit` | 詳細に留まり、行は 2 件：エラー「出荷済の受注は編集できません。出荷を取り消してから編集してください。」が先、続いて警告「商品マスタに無い商品の明細があります。」 | 同じ |
| C-29 | 編集_存在しない受注はERR_NOTFOUNDで一覧へ | EV-ORD-301 手順 3-1, ERR-NOTFOUND, F-4, DEC-ORD-28 | `DeleteOrder` で消した ID | 編集を開く | 一覧が表示される（`#orderList` が見え `#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行 | 同じ |
| C-30 | 編集_出荷済は編集させず詳細へ戻す | EV-ORD-301 手順 3-2, ORD-T4, ERR-BIZ | 出荷日ありの受注 1 件 | 編集を直接開く | 詳細が表示される（`#orderId` = 受注 ID・`#detailList` が見える）。`#messageArea` が「出荷済の受注は編集できません。」のエラー 1 行 | 同じ |

### 4.4 保存（EV-ORD-308）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-31 | 保存_登録に成功すると詳細へ遷移する | EV-ORD-308 手順 3・5・6, SC-ORD-02, DEC-ORD-35 | Ctx | 登録を開く → K・E・S を選ぶ、`#OrderDate` に `2198-03-05`、`#RequiredDate` に `2198-04-01`、`#Freight` に `10`、行 1：P1（単価 `10.00`・割引 `0.15`・数量 2）、`#btnAddLine`、行 2：P2（数量 1）→ `#btnMain1` | 詳細（`/Aspx/OrdTf/OrdTfDetail.aspx?id=<採番>`）が表示される。`#messageArea` が「受注 ID nnn を保存しました。」（nnn = `#orderId`）の情報 1 行。`#customerName` = K、`#orderDate` = `2198/03/05`、`#shipName` が K の会社名（自動設定）、`#detailList tbody tr` が 2 行、`#freight` = `10.00`。DB：K の受注が 1 件・明細 2 行 | 同じ。**詳細への完了メッセージは Redirect をまたいで運ぶ**（Session の 1 回だけ出す値）。URL が Web Forms |
| C-32 | 保存_登録の後に詳細を再読み込みしても二重登録しない | EV-ORD-308 手順 6, EV-ORD-201 | C-31 の後 | 詳細で `page.ReloadAsync` | K の受注が 1 件のまま。詳細の表示が変わらない | 同じ |
| C-33 | 保存_検証エラーは項目の直下と共通メッセージ領域に出て画面に留まる | EV-ORD-308 手順 1, ERR-VALIDATION, DEC-CMN-04・05, 規約：送信を止めたときは送信の処理を呼ばない | Ctx | 登録を開く → K・E を選び、`#OrderDate` `2198-04-02`、`#RequiredDate` `2198-04-01`（関連チェックの違反）、`#Freight` `-1`、行 1 の商品を空、`#ShipName` に `手入力` → `#btnMain1` | 登録に留まる（`#orderId` =「（登録時に採番）」）。`#FreightError`・`.line-product-error` が空でなく `text-danger`。`#OrderDateError`・`#RequiredDateError` は空。`#messageArea` がエラー（`text-danger`）の 1 行で、文言は空でない（関連チェックの 1 件。DEC-ORD-31：文言は定めない。項目単位の文言を含めない。`MessageRows.ExpectRowsAsync` で確かめる）。入力値（`#ShipName` = `手入力`・`#OrderDate` など）が保持される。DB：K の受注が 0 件。**`#btnMain1` の後、`SubmitGuard.ExpectNoProgressDialogAsync`（3000 ms を過ぎても `#AjaxProgressDialog`・`.dialog-mask` が 0 件）**。続けて `#Freight` を `10`・`#RequiredDate` を `2198-04-10`・行 1 の商品を P1 に直して `#btnMain1` → 詳細が表示され、K の受注が 1 件（サーバで止める作りでも script で止める作りでも通る） | 同じ。**Web Forms は、ポストバックで描き直したとき、入力欄が送った値のまま保持される**（`TextBox`・`DropDownList` の送信値。ViewState から上書きしない）こと |
| C-34 | 保存_必須の項目は編集でも検証される | EV-ORD-308 手順 1, VAL-REQUIRED, DEC-ORD-43・48, DEC-CMN-05 | 編集用の受注（明細 1 行：P1・数量 1） | 編集を開く → `#EmployeeID` を空白に変える → 行 1 の `.line-product` を空白に変える → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#EmployeeIDError` と `.line-product-error`（商品が空の行を 1 行に数えるので ORD-T5 でなく `VAL-REQUIRED`）が空でなく `text-danger`。DB：受注の `RowVersion` = 1・担当者が元のまま | 同じ（ケース 1 で足したケース） |
| C-35 | 保存_編集に成功すると詳細へ遷移し最新が出る | EV-ORD-308 手順 4・6, ORD-T4 | 編集用の受注（明細 A・M）、商品 X（`10.00`・在庫 20） | 編集を開く → `#Freight` `9`、`#ShipCity` `Osaka`、M の数量 `5`、A の行を削除、`#btnAddLine` で X を足す（`10.00`・0・数量 1）→ `#btnMain1` | 詳細が表示され `#messageArea` が「受注 ID nnn を保存しました。」の情報 1 行。`#freight` = `9.00`・`#shipCity` = `Osaka`・`#detailList tbody tr` が M・X の 2 行（M の数量 5）。`#shippedDate` が空。DB：`GetOrder` の `RowVersion` = 2 | 同じ。**X の選択の応答（`.line-unitprice` の反映）を待ってから保存を押す**（1.4。ケース 1 の段 4 の揺れ） |
| C-36 | 保存_他の利用者が更新していたらERR_CONFLICTで最新を再表示する | EV-ORD-308 手順 4-2, ERR-CONFLICT, DEC-ORD-34 | 編集用の受注（明細 1 行） | 編集を開く → `#ShipCity` に `Osaka` → テストが `BumpOrder`（送料 `99.00`）→ `#btnMain1` →（再表示の後）`#ShipCity` に `Kyoto` → `#btnMain1` | 1 回目の後：編集に留まり（`#orderId` = 受注 ID）、`#messageArea` が「他の利用者によって更新されています。最新の内容を読み込み直してください。」のエラー 1 行。`#Freight` = 99・`#ShipCity` が元の値（`Osaka` を捨てる）。DB の `ShipCity` は元のまま。2 回目の後：詳細が表示され、情報「受注 ID nnn を保存しました。」・`#shipCity` = `Kyoto`・`#freight` = `99.00` | 同じ。**Web Forms では、描き直しで入力欄が送った値（`Osaka`）のまま残らず、最新の値に置き換わること**（ポストバックの送信値が `TextBox` に残る罠。2 回目の保存は最新の `RowVersion` で通る） |
| C-37 | 保存_編集で消されていたらERR_NOTFOUNDで一覧へ | EV-ORD-308 手順 1・4-2, ERR-NOTFOUND, F-4, DEC-ORD-28・86 | K の受注 25 件（担当者 E）。`/Aspx/OrdTf/OrdTf.aspx` で K を検索 → 次へ → 先頭行 → 詳細 → `#btnEdit` | 編集画面で入力を変える → テストがその受注を `DeleteOrder` → `#btnMain1` | 一覧が表示される。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。保持された一覧状態：`#CustomerID` = K・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 24 件」・一覧 4 行 | 同じ |

### 4.5 キャンセル（EV-ORD-309）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-38 | キャンセル_編集で変更が無ければ確認なしで詳細へ | EV-ORD-309 手順 1・2, F-3, DEC-ORD-37 | 編集用の受注 | 編集を開く → `#btnCancel` | 確認ダイアログが出ない（`#AjaxYesNoPseudoDialog` が 0 件のまま）。詳細（`#orderId` = 受注 ID・`#detailList`）が表示される。`#messageArea` が空 | 同じ。確認の有無は、押した POST の応答の後の画面で見る |
| C-39 | キャンセル_編集で変更があれば確認し取り消すと何もしない | EV-ORD-309 手順 1, F-3, DEC-ORD-37 | 編集用の受注 | 編集を開く → `#ShipCity` を変える → `#btnCancel` → 「いいえ」 | 確認ダイアログの文言が「入力内容は保存されません。よろしいですか？」の 1 回。「いいえ」の後、編集のまま（`#ShipCity` が変えた値）。DB の受注（`ShipCity`・`RowVersion` = 1）が変わらない | 同じ（擬似ダイアログ。取り消しは `#btnNo`）。**「いいえ」のポストバックの後も、変えた入力が残る** |
| C-40 | キャンセル_編集で変更があり承認すると詳細へ戻る | EV-ORD-309 手順 1・2・3 | 編集用の受注 | 上のあと、もう一度 `#btnCancel` → 「はい」 | 詳細が表示される（`#shipCity` が元の値）。DB の受注・`RowVersion` が変わらない | 同じ |
| C-41 | キャンセル_変更を元の値に戻せば確認なしで戻る | EV-ORD-309 手順 1, DEC-ORD-37（読み込み値と違うことが「変更あり」） | 編集用の受注 | 編集を開く → `#ShipCity` を `Osaka` に変えてから元の `Chuo` に戻す → `#btnCancel` | 確認ダイアログが出ない。詳細が表示される | 同じ（ケース 1 で足したケース）。ポストバックしない入力なので、`#btnCancel` の POST で初めて比べる |
| C-42 | キャンセル_登録で変更があり承認すると保持した一覧状態の一覧へ戻る | EV-ORD-309 手順 2, F-2・F-3, DEC-ORD-86 | K の受注 45 件 | `/Aspx/OrdTf/OrdTf.aspx` で K を検索 → 次へ（「2 / 3 ページ」）→ `#btnNew` → `#Freight` に `5` → `#btnCancel` → 「はい」 | ダイアログの文言が「入力内容は保存されません。よろしいですか？」。一覧が表示され `#CustomerID` = K・`#pageInfo` =「2 / 3 ページ」・先頭行 = i = 25。K の受注が 45 件のまま | 同じ |
| C-43 | キャンセル_登録で変更が無ければ確認なしで一覧へ | EV-ORD-309 手順 1・2 | 受注 1 件 | `/Aspx/OrdTf/OrdTf.aspx` を開き `#btnNew` → `#btnCancel` | 確認ダイアログが出ない。一覧が表示される | 同じ |

### 4.6 日付の入力欄（規約「画面共通」。決定 1：D-1 = `type="date"`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-44 | 編集_日付の入力欄はdate型 | 規約：画面共通（日付の入力項目は `<input type="date">`。WebForms は `TextBox` の `TextMode="Date"`） | — | `/Aspx/OrdTf/OrdTfEdit.aspx?mode=new` を開く | `#OrderDate`・`#RequiredDate` の `type` 属性が `date` | 同じ。**ケース 3 の一覧は text のまま**（D-1） |
| C-45 | 保存_受注日の入力途中は形式の違反として扱い保存しない | 規約：画面共通（入力途中は形式の違反。未入力として扱わない）, VAL-DATE, DEC-CMN-05, DEC-ORD-29・30 | Ctx | 登録を開く → K・E、行 1 に P1 → `#OrderDate` に入力途中の値（`DateInput.TypePartialAsync`）→ `#btnMain1` | 登録に留まる（`#orderId` =「（登録時に採番）」）。`#OrderDateError` が空でなく `text-danger`。`#RequiredDateError` は空。`#messageArea` は空。操作の後も `#OrderDate` の `validity.badInput` が true のまま。**保存の POST が 0 件**（必須の日付は空として送られても必須エラーが出て DB が変わらないので、送信を止めたことを直に確かめる。K・E・P1 の選択のポストバックは、記録の前に済ませる）。DB：K の受注が 0 件 | 同じ。**止めるのは画面の script（フォームの送信）。Web Forms は `FxDoubleTransmissionCheck` が付ける `onSubmit` の前に検査する**（`#btnMain1` はサーバ コントロールのボタン）。`RecordPosts` は、入力途中の値を作る直前に始める |
| C-46 | 保存_要求納期の入力途中は形式の違反として扱い保存しない | 規約：画面共通, VAL-DATE, DEC-ORD-29・30 | Ctx | 登録を開く → K・E、`#OrderDate` に `2198-03-05`、行 1 に P1 → `#RequiredDate` に入力途中の値 → `#btnMain1` | 登録に留まる。`#RequiredDateError` が空でなく `text-danger`。`#OrderDateError` は空。保存の POST が 0 件。K の受注が 0 件（要求納期を未入力として保存していない） | 同じ |
| C-47 | 保存_形式違反で止めても処理中ダイアログは出ない | 規約：送信を止めたときは送信の処理を呼ばない, VAL-DATE, DEC-CMN-05 | Ctx（入力は C-45 のとおり） | 入力途中の値で `#btnMain1` →（`SubmitGuard.ExpectNoProgressDialogAsync`） | 3000 ms を過ぎても `#AjaxProgressDialog`・`.dialog-mask` が 0 件。`#OrderDateError` が空でない | 同じ。**Web Forms は、画面の script の検査 → `Fx_OnSubmit`（基底クラスが `onSubmit` に付ける）の順にする**（先に `Fx_OnSubmit` を呼ぶと、送信済みの印と処理中ダイアログが残り、以後の送信もできない）。止めたら `false` を返し `Fx_OnSubmit` を呼ばない |
| C-48 | 保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する | 規約：送信を止めたときは呼ばない（送信済みの印を残さない）, VAL-DATE, DEC-ORD-30, EV-ORD-308 | Ctx | 登録の入力まで行い、`#OrderDate` に入力途中の値 → `#btnMain1`（止まる。`ExpectNoProgressDialogAsync`）→ `#OrderDate` に `2198-03-05` → `#btnMain1`（POST を記録し直す） | 止めた後：ダイアログとマスクが 0 件。直した後：POST が 1 件。詳細が出て `#orderId` が採番され、情報「受注 ID n を保存しました。」の 1 行。K の受注が 1 件 | 同じ |

### 4.7 二重送信の防止（規約「WebForms」・`FxDoubleTransmissionCheck`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-49 | 保存_正しい入力は送信され処理中ダイアログが出る（TestCase：`登録`／`編集`） | 規約：送信を止めないときは送信の処理を呼ぶ（二重送信の防止を外さない）, 規約「WebForms」（`FxDoubleTransmissionCheck` が `onSubmit` に `Fx_OnSubmit` を付ける）, EV-ORD-308 | 登録：Ctx と入力。編集：編集用の受注（`#Freight` を 9 に変える） | 入力を済ませてから `HoldAndCountPostsAsync(3500)` → `WatchProgressDialogAsync` → `#btnMain1` を `NoWaitAfter = true` で 1 回押す → `ExpectProgressDialogAsync` | 応答を待つ間に `#AjaxProgressDialog` が足される（4000 ms 以内）。応答の後、詳細が出て情報「受注 ID n を保存しました。」の 1 行（`登録`：K の受注が 1 件。`編集`：n = 受注 ID・`#freight` = `9.00`） | 同じ。**根拠はケース 1 の `Fx_OnSubmit()`（MVC）でなく `FxDoubleTransmissionCheck`（Web Forms）**。ボタンはマスタ上の `#btnMain1` |
| C-50 | 保存_送信中の2回目の送信は止める（TestCase：`登録`／`編集`） | 規約「WebForms」（`FxDoubleTransmissionCheck`。2 回目の `Fx_OnSubmit` が `false`）, EV-ORD-308 | 同上 | 入力を済ませてから `HoldAndCountPostsAsync(3500)` の後、`#btnMain1` を `ClickTwiceWhileSendingAsync` で 2 回 | 応答の後、詳細が出て情報の 1 行（編集：n = 受注 ID）。**route を通った POST の件数 = 1**。登録：K の受注が 1 件。編集：`GetOrder(o).RowVersion` = 2 | 同じ |

### 4.8 商品マスタに無い明細・在庫超過の警告（DEC-ORD-24・44・73・75・76・82・83）

共通の前提：**Za・Zb を先に作る**（ID は名前のある商品より小さく、Za < Zb）。名前のある商品が複数なら M を A より先に作る（ID の順と名前の順を逆にする）。受注は K・E。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-51 | 編集_商品マスタに無い明細は選択状態で残り付記し警告を出す | EV-ORD-301 手順 3-4・3-5, DEC-ORD-76・73・75・24 | 受注（送料 `5.00`）：A（在庫 20・`10.00`・数量 2）・消した Za（`100.00`・数量 1）・Zb（`20.00`・数量 3）。A・Zb・Za の順に登録 | 編集を開く | 3 行で A・Za・Zb の順。Za の行：`.line-product` の選択が Za の ID・その `option` のテキストが `（商品マスタに無い：ID n）`・`.line-stock` が空・`.line-unitprice` = `100`。A の行の選択肢に Za・Zb が無い。`#subtotal` = `180.00`・`#total` = `185.00`。`#messageArea` が「商品マスタに無い商品の明細があります。」の警告 1 行。`#btnMain1` が活性 | 同じ |
| C-52 | 編集_商品マスタに無い明細の数量を変えて保存できる | EV-ORD-308 手順 4-3, VAL-EXISTS, DEC-ORD-76・82 | 受注：A・Za の 2 行 | 編集を開く → Za の `.line-quantity` を `5` → `#btnMain1` | 詳細が表示される。Za の数量のセルが `5`。数量を `5` に変えた後、保存の前に `#messageArea` が「在庫数を超えています。」を含まない。DB：`GetDetails` の Za：Quantity = 5・RowVersion = 2。**保存の後の `#messageArea` は、このケースでは期待にしない**（完了メッセージと警告の重なりは C-68 で確かめる） | 同じ |
| C-53 | 編集_商品マスタに無い明細の行を削除して保存できる | EV-ORD-305, EV-ORD-308 手順 4-3, DEC-ORD-76・82 (b) | 同上 | 編集を開く → Za の行の `.line-remove` → `#subtotal` が A だけになるのを待つ → `#messageArea` が空 → `#btnMain1` | 詳細が表示される。1 行（A）。DB：`GetDetails` が A の 1 行 | 同じ |
| C-54 | 編集_商品マスタに無い明細の行を存在する商品に付け替えて保存できる | EV-ORD-306, EV-ORD-308 手順 4-3, DEC-ORD-76・82 (b) | 同上と存在する商品 N（`15.00`・在庫 20） | 編集を開く → Za の行で N を選ぶ（`.line-unitprice` の反映を待つ）→ `#messageArea` が空 → `#btnMain1` | 詳細が表示される。2 行で N の行がある（Za が無い）。DB：`GetDetails` が A・N | 同じ |
| C-55 | 編集_付け替えた行を商品マスタに無い商品に選び直すと読み込み時の行に戻る | DEC-ORD-83, DEC-ORD-82 (b), DEC-ORD-76, EV-ORD-301 手順 3-5 | 受注：A（在庫 20・`10.00`・数量 2）・Za（`100.00`・割引 0・数量 3）。存在する商品 N（`15.00`・在庫 20） | 編集を開く → Za の行（行 2）を N に変える（`.line-stock` が `20`・`.line-unitprice` が `15`〔`NumRe(15m)` で比べる〕になるのを待つ）→ 同じ行で「（商品マスタに無い：ID n）」を選び直す | 編集に留まる（`#orderId` = 受注 ID・`#orderList` が無い。**商品を探しに行って `ERR-NOTFOUND` で一覧へ戻らない**）。その行：`.line-product` の選択が Za の ID・`.line-unitprice` = `15`（今の入力のまま）・`.line-discount` = 0・`.line-quantity` = `3`・`.line-stock` が空。`#messageArea` が「商品マスタに無い商品の明細があります。」の警告 1 行 | **ケース 1 の「`/OrdTf/ProductInfo` への要求が 0 件」は、Web Forms に商品の情報を取る URL が無いので作れない**。「商品の情報を取りに行かない」（DEC-ORD-83）の見える結果は、一覧へ戻らず編集に留まり、単価・割引率・数量が今の入力のままであることで確かめる（取りに行く作りは Za が無く `ERR-NOTFOUND` になり落ちる） |
| C-56 | 編集_付け替えた行を商品マスタに無い商品に選び直した後も保存できる | DEC-ORD-83, DEC-ORD-76, EV-ORD-308 手順 4-3 | 同上 | 編集を開く → Za の行を N に → Za を選び直す → `.line-unitprice` `12.50`・`.line-quantity` `4` → `#btnMain1` | 詳細が表示される。2 行（A・Za）。DB：`GetDetails` の Za：UnitPrice = 12.50・Quantity = 4・RowVersion = 2。N の明細は無い。保存の後の `#messageArea` は、このケースでは期待にしない（重なりは C-68 で確かめる） | 同じ。**保存では、ViewState が持つ読み込み時の商品を、読み込み時の行として B層へ渡す**（DEC-ORD-49。P層で検証を外さない） |
| C-57 | 編集_商品マスタに無い行が残る間は警告を消さず無くなったら消す（TestCase：行の削除／商品の付け替え） | DEC-ORD-73, DEC-ORD-82 (b) | 受注：A（在庫 20・数量 2）・Za・Zb（数量 1・1）。存在する商品 N・N2（在庫 20。在庫超過と重ならない） | 編集を開く → 「行の削除」：Za の `.line-remove` → Zb の `.line-remove`。「付け替え」：Za を N に → Zb を N2 に | 1 つ目の後：警告「商品マスタに無い商品の明細があります。」が**残る**。2 つ目の後：**消える**（`#messageArea` が空） | 同じ |
| C-58 | 在庫超過_超える行が残る間は警告を消さない_数量の変更 | DEC-ORD-44 | 商品 P1・P2（在庫 5） | 登録 → 行 1 に P1・数量 `6`、`#btnAddLine`、行 2 に P2・数量 `6` → 行 1 の数量を `5` → 行 2 の数量を `5` | 行 1 の後：「在庫数を超えています。」の警告が**残る**。行 2 の後：**消える**（空） | 同じ |
| C-59 | 在庫超過_超える行が残る間は警告を消さない_商品の選択 | DEC-ORD-44 | 商品 P1・P2（在庫 5）・P3・P4（在庫 100） | 行 1 に P1・数量 `6`、行 2 に P2・数量 `6` → 行 1 を P3 に → 行 2 を P4 に | 行 1 の後：**残る**。行 2 の後：**消える** | 同じ |
| C-60 | 在庫超過_超える行が残る間は警告を消さない_行の削除 | DEC-ORD-44 | 商品 P1・P2・P3（在庫 5） | 行 1 に P1・`6`、行 2 に P2・`6`、行 3 に P3・`1` → 行 1 の `.line-remove` → 先頭になった P2 の行の `.line-remove` | 行 1 の後：**残る**（P2 が超える）。P2 の後：**消える** | 同じ |
| C-61 | 在庫超過_編集の読み込みで既存の明細が超えていれば警告を出す | DEC-ORD-44, EV-ORD-301 手順 3-4 | 受注：A（在庫 5・数量 6）・M（在庫 100・数量 1） | 編集を開く | `#messageArea` が「在庫数を超えています。」の警告 1 行 | 同じ |
| C-62 | 在庫超過_在庫が空の行は超える行に数えない | DEC-ORD-44 | 受注：在庫 NULL の X（数量 99）・M（在庫 100・数量 1） | 編集を開く | `#messageArea` が空。X の行の `.line-stock` が空 | 同じ |

### 4.9 同時に当たるメッセージ（規約「画面共通」の「同時に当たるメッセージ」・DEC-CMN-04・DEC-ORD-44・73・82・84）

`MessageRows.ExpectRowsAsync` で行ごとに確かめる（順を問わない組は「順は問わない」と書く）。

| # | ケース | 根拠 | 前提・操作 | 期待（編集・登録の `#messageArea`） | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- |
| C-63 | 商品選択_重複のエラーと在庫超過の警告が両方出る | DEC-ORD-84, OD-T1, EV-ORD-306, DEC-ORD-44 | 登録。在庫 5 の商品 P・数量 `6`（警告）→ `#btnAddLine` → 追加した行で P（重複） | 重複の直後：2 件、**エラー「この商品は既に明細に存在します。数量を変更してください。」が先**、続いて警告「在庫数を超えています。」（警告は 1 行）。追加した行の商品は空に戻る。**この後のエラーの行の残り方は期待にしない**（DEC-ORD-84） | 同じ |
| C-64 | 商品選択_重複のエラーと商品マスタに無い明細の警告が両方出る | DEC-ORD-84, OD-T1, DEC-ORD-73・82 (b) | 受注：A（在庫 20・数量 2）・Za。編集を開く → `#btnAddLine` → 追加した行で A（重複） | 直後：2 件、エラー（重複）が先、続いて警告「商品マスタに無い商品の明細があります。」（1 行）。後の操作は期待にしない | 同じ |
| C-65 | 警告_在庫超過と商品マスタに無い明細が両方出る_読み込みと解消 | 規約：同時に当たるメッセージ, DEC-ORD-44・73・76・82 (b)・(c)（読み込みの 2 件は順を問わない） | 受注：A（在庫 20・数量 21）・Za。編集を開く → A の数量を 20 → Za の行を削除 | 読み込み：2 件の警告（「在庫数を超えています。」「商品マスタに無い商品の明細があります。」。順は問わない）。数量 20 の後：後者だけ。Za 削除の後：0 件 | 同じ |
| C-66 | 警告_行の削除と数量の変更で警告の行だけが増減する | 規約：同時に当たるメッセージ（今回の表示の警告だけを増減する）, DEC-ORD-44・73・76・82 (b) | 受注：A（在庫 20・数量 2）・Za。編集を開く → A を 21 → Za の行を削除 → A を 20 | 読み込み：「商品マスタに無い…」だけ。21：2 件（警告 2）。Za の削除：「在庫数を超えています。」だけ。20：0 件 | 同じ。ケース 3 は、ポストバックのたびにサーバが警告を作り直す（見える結果は同じ） |
| C-67 | 保存_ERR_CONFLICTの後の編集に警告も出る | 規約：同時に当たるメッセージ（サーバの行は消さない）, ERR-CONFLICT, DEC-ORD-34・44・73・76 | 受注：A（在庫 20・数量 21）・Za。編集を開く → `BumpOrder` → `#btnMain1`。続けて A の数量を 20 → Za の行を削除 | 読み直し：3 件、**エラー「他の利用者によって更新されています。最新の内容を読み込み直してください。」が先**、続いて警告 2 件（順は問わない）。20 の後：エラーと「商品マスタに無い…」の警告（サーバのエラーの行は消えない）。Za の削除の後：エラー 1 件（消えない） | 同じ。**ケース 3 では、エラーの行が次のポストバックの後も残ること**（今回の表示の警告だけを作り直し、前の表示のエラーを残す。残す持ち方は実装の決定） |
| C-68 | 保存_完了の情報と商品マスタに無い明細の警告が両方出る | 規約：同時に当たるメッセージ（重なりの並びは規約で決める。DEC-ORD-82 (a) は定めない）, DEC-ORD-35・73, EV-ORD-308 手順 6 | 受注：A・Za。編集を開く → Za の数量を変える → `#btnMain1` | 詳細へ遷移し 2 件：**警告「商品マスタに無い商品の明細があります。」が先**、続いて情報「受注 ID n を保存しました。」 | 同じ。**詳細の警告は詳細の表示が作り、情報は Redirect をまたいで運ばれる**（並びは詳細が決める） |
| C-69 | 編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る_編集を直接開く | 規約：同時に当たるメッセージ, ORD-T4, ERR-BIZ, EV-ORD-301 手順 3-2, DEC-ORD-73 | 出荷日ありの受注（商品マスタに無い明細あり）を `/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=n` で直接開く | 詳細へ戻り 2 件：エラー「出荷済の受注は編集できません。」が先、続いて警告 | 同じ |
| C-70 | 保存_検証エラーが複数なら1行ずつ出る | EV-ORD-308 手順 1, ERR-VALIDATION, ORD-T3, OD-T3, DEC-CMN-04, DEC-ORD-31, DEC-ORD-89 | 登録を開く。K・E、`#OrderDate` `2198-04-02`・`#RequiredDate` `2198-04-01`、在庫のある商品 P を 1 行。**保存の前に**テストが `SetDiscontinued(P)` → `#btnMain1` | 登録に留まり（`#orderId` =「（登録時に採番）」・顧客・担当者・受注日・要求納期が保持される。**廃番にした P の選択は残る**〔DEC-ORD-89〕：再描画の後、選択された `option` の value が P の ID の行があり、その行の選択肢に P がある）、2 件のエラー：一方「廃番商品は指定できません。」、他方は空でない別の文言（DEC-ORD-31。文言は定めない）。1 行にまとめない。K の受注が 0 件 | 同じ |
| C-71 | 保存_検証エラーの再描画に在庫超過の警告も出る | 規約：同時に当たるメッセージ（今回の表示の警告を判定し直す・サーバの行は消さない）, ERR-VALIDATION, DEC-CMN-04, DEC-ORD-44 | 登録。K・E、`#OrderDate` `2198-04-02`・`#RequiredDate` `2198-04-01`、在庫 5 の商品 P・数量 `6` → `#btnMain1` →（続けて）数量を `5` | 登録に留まり 2 件：**エラー（空でない文言）が先**、続いて警告「在庫数を超えています。」。`5` に直した後：エラー 1 件だけ | 同じ |

### 4.10 出力のエンコード（対象の仕様「画面の出力」。決定 2：D-2 = 作る）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-72 | 編集_DBの文字列と入力の文字列はエンコードして出す | **仕様の ID は無い**（対象の仕様「画面の出力」〔OrdTfEditCase13。このリポジトリの文書〕と QUALITY.md 4 節〔Web のセキュリティ〕。決定 2） | 顧客 K（電話 `<b>1</b>`・住所 `<i>A&amp;B</i>`・市 `C<u>1</u>`）。受注（K・E・S。`ShipName` に `<s>x</s>&amp;`） | 編集を開く（`ShipName` の値）→ `#CustomerID` で K を選び直す（`#customerPhone`・`#customerAddress`）→ `#ShipCity` に `<em>y</em>` を入れて `#Freight` に `-1`、`#btnMain1`（検証エラーの描き直し） | `#ShipName` の値 = `<s>x</s>&amp;`（そのままの文字）。`#customerPhone` のテキスト = `<b>1</b>`。`#customerAddress` のテキストが `<i>A&amp;B</i>`・`C<u>1</u>` を含む。描き直しの後の `#ShipCity` の値 = `<em>y</em>`。**値を出す要素の中にタグの要素が 0 件**（`#customerPhone b`・`#customerAddress i`・`#customerAddress u`・`#ShipCity` の親の要素の中の `em` が 0 件・`#ShipCityError em` が 0 件。`#ShipName`・`#ShipCity` の値はそのまま比べる） | 同じ。**Web Forms は `Label` の `Text` がエンコードされない**（顧客情報・エラーの文は、エンコードして入れる。14 回目の詳細と同じ）。**`<` を含む入力は、要求の検証で止まらずに受け取れること**（止まると保存の POST がエラー画面になり落ちる。7 章） |

### 4.11 レビューで足したケース（ケース 1 の 1 往復目）と、決定で足したケース

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-73 | 詳細の編集_消された受注は一覧へ（`OrdTfDetailScreenTests`） | EV-ORD-202（PRE-EXIST）, EV-ORD-301 手順 3-1, 画面遷移 F-4, DEC-ORD-28, ERR-NOTFOUND | K の受注 25 件（担当者 E） | `/Aspx/OrdTf/OrdTf.aspx` で K を検索 → 次へ → 行から詳細 → テストが `DeleteOrder` → `#btnEdit` | 一覧が表示される（`#orderList` が見え `#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。保持した一覧状態：`#CustomerID` = K・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 24 件」 | 同じ（`#btnEdit` の経路は C-29〔編集の URL を直接開く〕と別のコードを通る） |
| C-74 | 保存_編集中に出荷確定された後の保存は受注を書き換えない | ORD-T4, EV-ORD-308 手順 4-2, ERR-CONFLICT, DEC-ORD-34 | 編集用の受注（未出荷。明細 1 行：P1・数量 1） | 編集を開く → `#ShipCity` に `Osaka` → テストが `ShipOrder` → `#btnMain1` | DB の状態だけ（メッセージ領域と、どの画面に留まるかは D-3 で決まるので、C-74b に移した）：`ShipCity` = `Chuo`・`ShippedDate` が `ShipOrder` の値・`RowVersion` が `ShipOrder` の後の値のまま（書き換わっていない）。保存の後の画面・メッセージは確かめない。**待ち方：`#btnMain1` は、保存の POST の応答を待って押す**（1.4 の `PostbackAsync`。`WaitForLoadStateAsync` だけでは、押した直後はまだ前のページが読み込み済みで、移る前にすぐ戻るので使わない）。**応答の後に `GetOrder` で DB を読む**（応答の前に読むと保存の処理より前で、必ず `Chuo` になり通ってしまう） | 同じ |
| C-74b | 保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す | DEC-ORD-87, ORD-T4, ERR-CONFLICT, EV-ORD-301 手順 3-2, EV-ORD-308 手順 4-2, 規約：同時に当たるメッセージ | 編集用の受注（未出荷。明細 1 行：P1・数量 1） | C-74 と同じ操作（編集を開く → `#ShipCity` に `Osaka` → `ShipOrder` → `#btnMain1`。POST の応答を待つ） | 受注詳細（`#orderId` = 受注 ID・`#detailList` が見える。編集の `#CustomerID` が無い。長い待ち）。`#messageArea` がエラーの 2 行：「他の利用者によって更新されています。最新の内容を読み込み直してください。」と「出荷済の受注は編集できません。」（順は問わない。`ExpectRowsAsync`）。DB：C-74 と同じ（`ShipCity` = `Chuo`・`RowVersion` が `ShipOrder` の後の値のまま） | 同じ。**詳細へ 2 件のメッセージを Redirect をまたいで運ぶ**（実装の決定。7 章） |
| C-75 | 保存_受注日の5桁の年は形式の違反として扱い保存しない | 規約：画面共通, VAL-DATE, DEC-ORD-29, DEC-CMN-05 | Ctx | 登録の入力を済ませ、`#OrderDate` に 5 桁の年（ケース 1 と同じ入れ方。キー入力で年の欄に `12345`・月日 `01`・`02`。`value` が `yyyy-MM-dd` に合わないことを前提にする）→ `#btnMain1` →（`SubmitGuard.ExpectNoProgressDialogAsync`） | 登録に留まる。`#OrderDateError` が空でなく `text-danger`。K の受注が 0 件。3000 ms の後に `#AjaxProgressDialog`・`.dialog-mask` が 0 件。**Playwright で作れない場合は作らず、5 章 5-8 に理由を書く**（段 2 で確かめる） | 同じ |
| C-76 | 保存_編集で足した行の商品が廃番になっても再描画でその行の選択を残す | DEC-ORD-89, ERR-VALIDATION, OD-T3, EV-ORD-308 手順 1・4-3 | 編集用の受注（明細 A 1 行）。商品 P（廃番でない。在庫 100） | 編集を開く → `#btnAddLine` → 2 行目の `.line-product` で P を選ぶ（数量 1）→ テストが `SetDiscontinued(P)` → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#messageArea` が「廃番商品は指定できません。」のエラー 1 行（`ExpectRowsAsync`）。**行は位置でなく選択で探す**（描き直しの後の並びは仕様に無い）：`#lineList tbody tr` が 2 行。選択された `option` の value が P の ID の行が 1 行あり、その行の選択肢に P がある。選択が A の行の選択肢に P が無い（その行の選択肢だけに足す）。DB：明細は A の 1 行・受注の `RowVersion` = 1 | 同じ |
| C-77 | 編集_明細が0件の受注は空行を1行出す | DEC-ORD-90, DEC-CMN-02, ORD-T5, DEC-ORD-43, EV-ORD-301 手順 3-4, SC-ORD-03-I16 | 編集用の受注（送料 `5.00`。明細を入れない） | 編集を開く → そのまま `#btnMain1` | 開いた後：`#lineList tbody tr` が 1 行（`.line-product` が空・`.line-discount` = 0・`.line-quantity` = 1・`.line-remove` が非活性）。`#subtotal` = `0.00`・`#total` = `5.00`。`#btnMain1` が活性。保存の後：編集に留まる（`#orderId` = 受注 ID）。`.line-product-error` が空でなく `text-danger`（空の行は必須の検証で止まる。DEC-ORD-43）。DB：受注の `RowVersion` = 1・明細 0 行 | 同じ（B層は変えないので、B層のテストは足さない） |
| C-78 | 保存_編集で商品を替えた行の商品が廃番になっても再描画でその行の選択を残す | DEC-ORD-89, ERR-VALIDATION, OD-T3, EV-ORD-308 手順 1・4-3, DEC-ORD-49 | 編集用の受注（明細 A・B の 2 行。A・B は廃番でない商品。在庫 100。**商品名は A =「EditTf A」・B =「EditTf B」**で、開いたときの 1 行目が A になる〔EV-ORD-301 手順 3-4：商品名の昇順〕）。商品 P（廃番でない。在庫 100） | 編集を開く → 1 行目（A の行）の `.line-product` を P に替える（数量はそのまま。`.line-unitprice` の反映を待つ）→ テストが `SetDiscontinued(P)` → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#messageArea` が「廃番商品は指定できません。」のエラー 1 行（`ExpectRowsAsync`）。**行は位置でなく選択で探す**：`#lineList tbody tr` が 2 行。選択された `option` の value が P の ID の行が 1 行あり、その行の選択肢に P がある。もう一方の行は選択が B で、その行の選択肢に P が無い（その行の選択肢だけに足す。P の選択が失われる作りは、P を選んだ行が 0 行になり落ちる）。DB：明細は A・B のまま・受注の `RowVersion` = 1 | 同じ。**読み込み時の商品 ID（A）を ViewState に持ったまま、選択が P に替わった行**（DEC-ORD-49。読み込み時の主張を信じて検証を外さない） |

### 4.12 入力途中の日付と、値を反映するポストバック・キャンセル（段 4 のレビューの指摘 1。決定 8〔代行の答え 049〕・決定 9〔答え 050〕）

**ケース 3 だけのケース**（Web Forms は値を変える操作をポストバックで反映するので、日付が入力途中〔`validity.badInput`。ブラウザは空として送る〕のまま送られると、入力途中の値が形式の違反も出ずに消える。ケース 1 〔MVC〕は値を反映する操作が送信でなく、起きない）。規約「画面共通」（入力途中の値は画面の script で送信を止め、形式の違反として項目の直下に出す。未入力として扱わない）の「値を反映・保存する送信」への適用。**入力を捨てる送信（キャンセル）は止めない**（決定 8）。待ちの形は 1.4 のとおり。**POST が出ないことの確かめ方は C-45 と同じ位置**（`RecordPosts` は、入力途中の値を作る直前に始める。前提の選択のポストバックは、記録の前に済ませる）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| C-79 | 日付の入力途中のまま値を反映する操作をしても送信されず形式の違反が出る（TestCase 5 件。下の「欄・操作」） | 規約：画面共通（入力途中は形式の違反。未入力として扱わない）, VAL-DATE, DEC-ORD-29・30, DEC-CMN-05, 決定 8（値を反映する送信は止める） | Ctx。登録を開く → K・E、行 1 に P1（選択のポストバックの反映を待つ）。**行削除の TestCase だけ**、さらに `#btnAddLine` で 2 行にして行 2 に P2 | **`RecordPosts` を始める** → 「欄」に入力途中の値（`DateInput.TypePartialAsync`）→ 「操作」（ポストバックを待たない。`ClickNoPostAsync` の形。選択・確定は `SelectOptionAsync`・`FillAsync` + `BlurAsync`）→ 3000 ms 待つ。TestCase：① 欄 `#OrderDate`・操作 顧客の選択（`#CustomerID` を K2）、② 欄 `#RequiredDate`・操作 商品の選択（行 1 の `.line-product` を P2）、③ 欄 `#OrderDate`・操作 送料の確定（`#Freight` を `7`）、④ 欄 `#RequiredDate`・操作 `#btnAddLine`、⑤ 欄 `#OrderDate`・操作 行 1 の `.line-remove`（2 行の状態から） | **POST が 0 件**。入力途中にした欄の `#<欄>Error` が空でなく `text-danger`（もう一方の日付の `Error` は空）。入力途中にした欄の `validity.badInput` が true のまま（入力途中の値が消えない）。操作は反映されない（同じ画面のまま）：① `#customerPhone` が K の電話のまま（K2 の電話でない）、② 行 1 の `.line-unitprice` が `10.00` のまま、③ `#total` が前の値（`10.00`）のまま、④ `#lineList tbody tr` が 1 行のまま、⑤ `#lineList tbody tr` が 2 行のまま。**確認ダイアログ・`#AjaxProgressDialog`・`.dialog-mask` が 0 件**。`#orderId` =「（登録時に採番）」。DB：K の受注が 0 件 | ケース 1 に無い。**止めるのは画面の script（値を反映する送信の前）。`Fx_OnSubmit` を呼ばない**（C-47 と同じ） |
| C-80 | 日付の入力途中で止めた値を反映する操作の後に直して操作すると送信され反映される | 規約：送信を止めたときは呼ばない（送信済みの印を残さない）, VAL-DATE, DEC-ORD-30, EV-ORD-306 手順 4, 決定 8 | Ctx と商品 P3（単価 `30.00`・在庫 100。廃番でない）。登録を開く → K・E、行 1 に P1 | `#RequiredDate` に入力途中の値 → 行 1 の `.line-product` を P2（止まる。`SubmitGuard.ExpectNoProgressDialogAsync`）→ `#RequiredDate` に `2198-04-01` → 行 1 の `.line-product` を P3（`RecordPosts` を直前に始め直す。選択が前の操作の P2 と違うので change が起きる。サーバ側の選択は P1 のまま＝止めた操作が反映されていないので、P3 への変更として処理される） | 止めた後：POST が 0 件・ダイアログとマスクが 0 件・`#RequiredDateError` が空でない。直した後：POST が 1 件。行 1 の `.line-unitprice` が `30.00`（`NumRe(30m)`。止める前の `10.00` と違う値なので、商品の選択の処理が動いたことを見る）。`#RequiredDateError` が空。`#RequiredDate` = `2198-04-01`。K の受注が 0 件のまま | ケース 1 に無い。C-48 と同じ形（保存でなく、値を反映する操作） |
| C-81 | キャンセル_日付が入力途中なら変更ありとみなして確認する | EV-ORD-309 手順 1, F-3, DEC-ORD-37, 決定 8（入力途中の日付は変更ありとみなす。サーバが空として受けることに頼らない） | Ctx | 登録を開く（入力は初期のまま）→ `#RequiredDate` に入力途中の値（`TypePartialAsync`）→ `#btnCancel` | 確認ダイアログが出る（`#AjaxYesNoPseudoDialog` が見える。文言が「入力内容は保存されません。よろしいですか？」の 1 回）。**キャンセルの送信は止まらない**（`#btnCancel` の POST が 1 件）。`#RequiredDateError` は空。まだ登録の画面（`#orderId` =「（登録時に採番）」） | ケース 1 に無い（MVC のキャンセルは入力を送らない遷移）。C-43（登録で変更が無ければ確認なし）と対になる：初期の入力に入力途中の日付だけを足すと確認が出る |
| C-82 | キャンセル_日付が入力途中でも確認で承認すると送信が止まらず一覧へ戻る | EV-ORD-309 手順 2, F-2・F-3, VAL-DATE, 決定 8（入力を捨てる送信は止めない）, DEC-ORD-86 | K の受注 1 件（i = 0）。`/Aspx/OrdTf/OrdTf.aspx` を開いて `#btnNew` | `#RequiredDate` に入力途中の値 → `#btnCancel` → 確認の「はい」 | 「はい」の POST が送信される（POST が 1 件以上。`Fx_OnSubmit` の処理が通る）。一覧が表示される（`#orderList` が見え `#orderId` は無い。長い待ち）。一覧の `#messageArea` にエラーの行（`text-danger`）が 0 件（一覧に `#RequiredDateError` は無く、形式の違反の文言は定めていない〔DEC-CMN-01・DEC-ORD-30〕ので、文言でなくエラーの行の有無で見る）。K の受注が 1 件のまま・DB が変わらない（受注・明細の件数が前と同じ） | ケース 1 に無い。**C-42（登録で変更があり承認すると一覧へ）と同じ遷移**。入力途中の日付があっても、捨てる操作は止まらない |
| C-83 | キャンセル_日付が入力途中のまま確認で取り消すとその欄の直下に形式の違反が出る | 規約：画面共通（入力途中は形式の違反。未入力として扱わない）, EV-ORD-309 手順 1, F-3, VAL-DATE, DEC-ORD-30, 決定 8, 決定 9（「いいえ」の後の描き直しで、その欄の直下に形式の違反を出す。文言は画面の script と同じ） | Ctx | 登録を開く → `#RequiredDate` に入力途中の値（`TypePartialAsync`）→ **文言の取得**：`#btnMain1`（止まる。ここで画面の script が出した `#RequiredDateError` の文言を `T` として控える。C-45 と同じ形）→ `#btnCancel`（`RecordPosts` を直前に始める）→ 確認の「いいえ」 | 確認ダイアログが 1 回出て（文言は C-81 と同じ）、「いいえ」の後、登録の画面のまま（`#orderId` =「（登録時に採番）」）。`#RequiredDateError` が空でなく `text-danger` で、**文言が `T` と同じ**（同じ欄に 2 種類の文言を出さない。決定 9 の (1)）。`#OrderDateError` は空。確認の「いいえ」の後の `#messageArea` は空。DB：K の受注が 0 件（受注・明細の件数が変わらない）。**固定しないこと**：次の送信の判定（決定 9 の (2)：その時点の欄の値で判定し直す）と「はい」の経路（(3)。C-82 のとおり）は、このケースの外 | ケース 1 に無い（MVC のキャンセルは入力を送らず、確認の「いいえ」の後に描き直さない）。C-81・C-82 と同じ前提・入口で、「いいえ」の経路 |

## 5. 作らないケースと理由

| # | 内容 | 理由 |
| --- | --- | --- |
| 5-1 | B層で確かめる検証の全項目・金額の丸めのパターン・DEC-ORD-01（送料の空欄）・36（空の出荷先が NULL）・42（単価 NULL の初期値）・空白だけの日付・文字数の上限 | B層（`OrdTfBusinessTests`）で確かめ済み。E2E は画面の振る舞いだけ |
| 5-2 | DEC-ORD-38（数値の上限・小数の桁）・47（1753/01/01 より前） | 定めない／サンプルの操作で起こりにくい（決定記録の決定のとおり）。期待にしない |
| 5-3 | CSRF（偽造した POST を拒否する） | Web Forms は ViewState の MAC・イベントの検証（既定）。E2E で作るには画面を通さない POST が要る。QUALITY.md 4 節のレビューの観点（段 3・4 のレビュー役が、`ViewStateUserKey` などの扱いを確かめる。14 回目の削除と同じ） |
| 5-4 | 編集モードの URL に `id` が無い・数値でない | 画面の操作からは起こらない（DEC-ORD-21 は詳細の URL。登録・編集に決定記録が無い）。期待にしない |
| 5-5 | `EV-ORD-108`・`204`・`205` と `SC-ORD-04`・`05` | 範囲外（対象の仕様） |
| 5-6 | 利用者の入力の長さ上限の画面表示（`maxlength`） | 仕様に画面の振る舞いの記述が無い（B層の `VAL-LENGTH` が確かめる）。期待にしない |
| 5-7 | `ERR-DB`・`PRE-DB`・システム エラー | DEC-CMN-07 で定めない（基盤のエラー画面。期待にしない） |
| 5-8 | C-75 が Playwright で作れない場合 | 段 2 で確かめ、作れなければここに理由を書く（今は「作る」） |
| 5-9 | ケース 1 の C-55 の「`/OrdTf/ProductInfo` への要求が 0 件」 | Web Forms に商品の情報を取る URL が無く、作れない。見える結果（編集に留まる・今の入力のまま）で確かめる（C-55 の列「ケース 1 との違い」） |

## 6. 仕様の決定（ケース 1 の答えをそのまま当てた。決めた者：代行〔依頼 047。判断はすべて推奨どおり〕。記録：[決定のレポート](./test3-testfirst-OrdTfEditCase13-decisions.md)の決定 1〜6）

**この文書で新しく人に上げる仕様の決定は無い**（段 4 のレビューの後に足した決定 8〔D-8〕は、代行の答え 049 を当てた）（根拠の ID を付けられないケースも無い。C-72 は決定 2 により、根拠の欄に「仕様の ID は無い」と書いて作る）。

| 決定 | 問い | 答え | 記録先 | 影響したケース |
| --- | --- | --- | --- | --- |
| D-1（決定 1） | 登録・編集の日付の入力欄の型 | 1：`type="date"`（Web Forms は `TextBox` の `TextMode="Date"`。作り方は計画） | 規約の適用 | C-1・C-24・C-31・C-33・C-44〜C-48・C-75 |
| D-2（決定 2） | 出力のエンコードを確かめる E2E（C-72）の根拠 | 1：C-72 を作る。根拠の欄に「仕様の ID は無い」を書く | 規約の適用 | C-72 |
| D-3（決定 3） | 編集中に他の利用者が出荷を確定した後の保存 | 2b：受注詳細〔照会〕へ戻し、ERR-CONFLICT のエラーと「出荷済の受注は編集できません。」のエラーの 2 行（順は問わない） | **DEC-ORD-87** | C-74b（C-74 は DB の状態だけ） |
| D-4（決定 4） | 単価・割引率の列見出しに「＊」を付けるか | 1：付ける | **DEC-ORD-88** | C-1 |
| D-5（決定 5） | 保存の検証エラーで描き直すとき、廃番になった商品の選択 | 1：その行の選択を残し、その行の選択肢だけに廃番の商品を足す | **DEC-ORD-89** | C-70・C-76・C-78 |
| D-6（決定 6） | 明細が 0 件の受注を編集で開いたときの明細入力表 | 2：空行を 1 行。小計 0.00・合計は送料だけ。B層のテストは足さない | **DEC-ORD-90** | C-77 |
| D-8（決定 8） | ケース 3 で、日付が入力途中のときにキャンセルの送信も止めるか（段 4 のレビューの指摘 1） | 1：キャンセルは止めない（値を反映・保存する送信だけを止める）。入力途中の日付がある欄は、F-3 の確認ダイアログの変更の判定で「変更あり」とみなす（サーバが空として受けることに頼らない） | 規約の適用（決定のレポートの決定 8。代行の答え 049） | C-79〜C-82 |
| D-9（決定 9） | 入力途中の日付があるままキャンセルし、確認で「いいえ」を選んだときの、その欄の扱い（決定 8 の続き） | 1：その後の描き直しで、その欄の直下に形式の違反を出す。(1) 文言は画面の script が出す文言と同じ（同じ欄に 2 種類を出さない）、(2) 出すのは「いいえ」の後の描き直しだけ（次の送信は、その時点の欄の値で判定し直す。空なら未入力、入力途中ならその送信を止める）、(3)「はい」の経路は変えない（C-82） | 規約の適用（決定のレポートの決定 9。代行の答え 050） | C-83 |

## 7. 実装の決定（作り方だけが変わる。テストは見えるふるまいだけを見る。1.4 の待ちの形に合わせる）

- **値を変える操作はポストバックで反映する**（顧客・商品の選択、単価・割引率・数量・送料の確定、明細行追加・行削除。`AutoPostBack`）。担当者・配送業者・日付・出荷先の入力はポストバックしない。1.4 の待ちが前提なので、画面内の script だけで反映する作りにはしない。
- 明細入力表は `GridView`（`TemplateField` の中に `DropDownList`・`TextBox`・`Label`・行削除のボタン。CSS の class は 1.2）。**今の入力・読み込み時の明細・自動で入れた出荷先の値・読み込み時の `RowVersion`・読み込み時の入力値（キャンセルの「変更あり」の比較）は ViewState に持つ**。ポストバックで描き直すとき、**最新に置き換えるべきところ（ERR-CONFLICT の再表示）は、送られた値を残さず `Text` を入れ直す**（C-36）。
- 受注詳細の `#btnEdit`（EV-ORD-202）：`WebCustomButton` の `OnClientClick="return false;"` を外してポストバックにし、`UOC_btnEdit_Click` で B層 `OrdTfDetail` を呼んで `CanEdit` で判定する（出荷済は詳細を最新で再表示してエラーを足す。未出荷は編集の URL へ `FxRedirect`）。
- 詳細へ運ぶメッセージ（保存の成功・出荷済・ERR-CONFLICT）は、Session の「1 回だけ出す値」で運ぶ（`OrdTfListState` と同じ形。直列化できる型で、複数件を持てること）。詳細の `UOC_FormInit` が受け取って `#messageArea` に出す（並びはエラー → 警告 → 情報。詳細の警告は詳細の表示が作る）。
- 確認ダイアログ（出荷先の上書き・キャンセル）は `ShowYesNoMessageDialog`。`UOC_YesNoDialog_Yes_Click` で、確認を出したボタン（`ButtonID`）から上書きかキャンセルかを判別する（`FxButtonhistoryMaxQueueLength` = 100）。
- `type="date"` のとき、画面の script がフォームの `onSubmit` に先立って検査し、止めたら `false` を返して `Fx_OnSubmit` を呼ばない（止めないなら必ず呼ぶ）。受注一覧の script（`cphFooterScripts`）と同じ置き方。
- `<` を含む入力（C-72）を要求の検証で止めないための扱い（ページの指令など。`Web.config` は変えない）と、`Label` に入れる文字列のエンコードは計画で決める。
- 画面コードは `MyBaseController` の派生・UOC メソッド（`opentouryo-layer-p-webforms-screen`・`-event`）。B層は `new OrdTfBusiness().DoBusinessLogic(pv, iso)`（`opentouryo-p-call-business`）。`.aspx` は UTF-8 BOM 付き（書き直すたびに確認）で、`aspnet_compiler` で検証する。`.aspx.designer.cs` を作る・`WebForms_Sample.csproj` に登録する。
- `DateInput.cs` と `TestData` の補助は、ケース 1 の同名のものの写し（`namespace` を `WebForms_Sample.E2ETests` に）。`ExpectBeforeAsync` は `OrdTfDetailScreenTests` の private のメソッドなので、`OrdTfEditScreenTests` にも同じものを足す。
- 計画：`docs/plan/test3-testfirst-OrdTfEditCase13-webforms.md`。

## 8. 段 2 の確かめ方（予定）

- 流す前と後に `scripts/db-counts.ps1`（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。違えば止まって報告。
- E2E は `OrdTfEditScreenTests`（C-1〜C-83 と C-74b。C-26〜C-28・C-73 は `OrdTfDetailScreenTests`。決定待ちのケースは無い）を流す。Red は `Expect` の失敗（要素が無い）。実装前に、既存の `OrdTfDetailScreenTests`・`OrdTfScreenTests` が合格のままであること（期待値の変更が無いこと）も確かめる。
- 最初から通るケースがあれば、実装の該当箇所を一時的に壊して落ちることを確かめる（戻したファイルは更新時刻を今にしてから流す）。
- 全件の流しでは、時間・結果・揺れの有無・ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet`）との重なりを 0 件でも報告する。
- **Red の落ち方の見込み（段 2 で実測して書く。見込みで書かない）**：Web Forms は `/Aspx/OrdTf/OrdTfEdit.aspx` が無く 404 になる見込みなので、C-1〜C-83（と C-74b）は、開いた後の最初の `Expect`（`#orderId` など）で落ちる見込み。`PostbackAsync` は押す前に `Expect` で要素を待つので、待ち続けず `Expect` で落ちる。C-26〜C-28・C-73 は、`#btnEdit` が `return false` で POST しないので、遷移・メッセージの `Expect` で落ちる見込み。

## 9. 仕様の版

- この文書は NorthwindDbSampleSpec@80dbe49 から起こした（ケース 1 の文書の 9 章の追随の差分〔de77dfc → 80dbe49。DEC-ORD-87〜90〕は、最初から入っている）。
- **期待値の変更**：無い（足すだけ。2 章）。
