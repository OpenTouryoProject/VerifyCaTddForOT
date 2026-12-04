# テスト仕様：受注詳細（照会・削除）と一覧からの遷移・ケース 3 OrdTfDetailCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@de77dfc（ブランチ proxy/ord-management。本文 `HLD/Common.md`・`HLD/UI_FlowList.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md`〔DEC-CMN-01〜15・DEC-ORD-01〜86。全件の題・対象・決定を読み、受注詳細・削除・一覧への復帰に当たるものは決定の全文を読んだ。3 章に 1 件ずつ当たるか・当たらないかを書いた〕を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）はテストの根拠にしないので、期待に使っていない）
規約：`docs/spec/cmn-framework.md` の「画面共通」「WebForms」（VerifyCaTddForOT@f6e82d2。`cmn-framework.md` の最後の変更は a71046b）、`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfDetailCase13.md`（対象の仕様）、`docs/plan/cmn-testfirst.md` の「B層を共用する構成」、スキル `opentouryo-webforms-dialog`（確認ダイアログ）・`opentouryo-screen-transition`（遷移）・`opentouryo-layer-p-webforms-screen`・`-event`
前の回のテスト仕様：[受注一覧（ケース3）](./test3-testfirst-OrdTf-webforms-tests.md)・[メッセージの重なり（ケース3）](./test3-testfirst-OrdTfMessagesCase13-webforms-tests.md)・[受注一覧の追随（ケース3）](./test3-testfirst-OrdTfListCase13-webforms-tests.md)・[受注一覧の直し（ケース3）](./test3-testfirst-OrdTfListCmn15-webforms-tests.md)（承認・実装済み。**この文書はその上に足す**。書いていないケースは変えない）。
形の参考：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)（**形の参考だけ。期待は仕様（本文と決定記録）と規約から起こした。ケース 1・2 の実装は根拠にしていない**。写したケースは、4 章の表の「ケース 1 との違い」の列で、このケースの仕様・規約に照らして 1 件ずつ突き合わせた）。決定のレポート：[test3-testfirst-OrdTfDetailCase13-decisions.md](./test3-testfirst-OrdTfDetailCase13-decisions.md)（司令役が書く。決定 1・2 はケース 1 の段 1 で決まり、この文書に当てた）

対象：`SC-ORD-02`（`I01`〜`I20`、`B01`、`B02`、`B06`）、`SC-ORD-01` の `B03` と `I06` の受注 ID 列の選択、`EV-ORD-106`・`EV-ORD-107`・`EV-ORD-201`・`EV-ORD-203`・`EV-ORD-206`、受注一覧に戻ったときの一覧状態の復元（画面遷移 F-2、`EV-ORD-101` 手順 3、「一覧状態の保持」。並べ替え・ページ番号を含む）。
範囲外は対象の仕様のとおり（`EV-ORD-108`・`202`・`204`・`205`、`SC-ORD-03`〜`05`、`SC-ORD-02` の `B03`〜`B05`、他のモジュールから `SC-ORD-02` への遷移、ケース 2、Windows Forms、`footerScreen.master`・共通の JS・CSS の変更、B層・SQL の変更）。

> **この回の根拠の ID**：`EV-ORD-106`・`107`・`201`・`203`・`206`、`SC-ORD-01-B03`・`I06`、`SC-ORD-02-I01`〜`I20`・`B01`・`B02`・`B06`、画面遷移 F-2・F-4、`ORD-T4`・`ORD-T7`、`EMP-T1`、`ERR-NOTFOUND`・`ERR-CONFLICT`・`ERR-BIZ`、共通仕様 3・4・7・9.1 節、決定記録（`DEC-ORD-02`・`03`・`04`・`06`・`17`・`18`・`19`・`20`・`22`・`23`・`24`・`25`・`26`・`28`・`73`・`75`・`78`・`80`・`81`・`86`、`DEC-CMN-01`・`02`・`03`・`08`）、規約（「画面共通」のメインボタン・遷移だけのボタン・同時に当たるメッセージ、「WebForms」の確認ダイアログ・二重送信の防止）。規約・スキルを根拠にするケースは、根拠の列に「規約：…」と書く。
> **決めた者**：決定記録の `DEC-ORD-73`〜`78` は作者、`DEC-ORD-18`〜`28`・`80`〜`82`・`86` ほかは代行（決定記録の「出どころ」のとおり）。この回の決定のレポートの決定 1（`DEC-ORD-86`）・決定 2 は代行が選んだ。**この文書で新しく人に上げる仕様の決定は無い**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\`。新しいクラス `OrdTfDetailScreenTests` と、作成済みの `OrdTfScreenTests` への追加）。P層の作成（`Aspx\OrdTf\OrdTfDetail.aspx`・`.aspx.cs`・`.aspx.designer.cs`〔新規〕、`Aspx\OrdTf\OrdTf.aspx`・`.aspx.cs`・`.aspx.designer.cs`〔`#btnNew`・受注 ID のリンクを足す〕、`WebForms_Sample.csproj` への登録）は段 4。**B層・SQL・`Shared\`・`footerScreen.master` は変えない**（`OrdTfDetail`・`OrdTfDelete` は `Shared\Business\OrdTfBusiness.cs` に作成済み。B層のテストは `Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` の `OrdTfDetail_*`・`OrdTfDelete_*` で、ケース 3 は `MVC_Sample.Tests`〔net48〕を通して流す〔`docs/plan/cmn-testfirst.md`「B層を共用する構成」〕。B層に足りないものは見つからなかった〔ケース 1 の段 1 と同じ読み。画面が使う戻り値のメンバ `Status`・`CanEdit`・`RowVersion`・`Lines`・`MissingProduct` などは作成済み〕ので、B層のテストは足さない・流さない）。
- テストのプロジェクト・アプリの起動（IIS Express・空きポート）・ログイン（`/Aspx/start/login.aspx`）・ブラウザ（Edge）・日付の範囲（E2E は 2198 年。B層のテストは 2199 年）・並行実行・待ち時間（`Expect` は 5 秒、ナビゲーションは 60 秒）は、前の回のとおり（新しいプロジェクトは作らない）。
- **設定（`WebForms_Sample\WebForms_Sample\app.config`・`Web.config` の実物を読んだ）**：
  - `FxDoubleTransmissionCheck` = `on`（app.config 41 行）：基底クラスがフォームの `onSubmit` に `return Fx_OnSubmit();` を付ける（規約「WebForms」）。
  - `FxScreenTransitionMode` = `off`（同 51 行）：**`FxScreenTransitionCheck` = `on`（53 行）は効かない**（主スイッチが `off`。`opentouryo-screen-transition`）。UOC が返す文字列は URL。`ScreenTransitionMethod` = `2`（147 行。Redirect）なので、遷移すると**アドレスが変わる**。この回は遷移の制御を使わない（`SCDefinition.xml` は読まれない）。
  - `FxButtonhistoryMaxQueueLength` = `100`（45 行。確認ダイアログの後処理が `ButtonID` を判別できる前提。`opentouryo-webforms-dialog`）。`FxYesNoMessageDialogPath` = `~/Aspx/FrameWork/myYesNoMessageDialog.aspx`（25 行）。`FxPrefixOfButton` = `btn`（9 行。`btn` で始まる id のボタンは `Click` が自動結線される）。
  - `Web.config`：`sessionState` は `mode="StateServer"`（65 行。`tcpip=127.0.0.1:42424`。**Session に入れる値は直列化できること**）。`customErrors` は `RemoteOnly`（194 行）。
- 画面は、受注一覧のログインの後に、`/Aspx/OrdTf/OrdTf.aspx`（一覧）と `/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>`（詳細）で開く。
- 表示のメッセージ・文言は仕様の文言そのまま（`DEC-CMN-01`：メッセージ ID は実装で決め、テストは文言で確かめる）。この回で期待にする文言（定数にする）：
  - `MsgNotFound` =「対象のデータは存在しません。」（共通仕様 7 節 `ERR-NOTFOUND`）
  - `MsgConflict` =「他の利用者によって更新されています。最新の内容を読み込み直してください。」（同 `ERR-CONFLICT`）
  - `MsgShipped` =「出荷済の受注は削除できません。」（`DEC-ORD-78`）
  - `MsgMissing` =「商品マスタに無い商品の明細があります。」（`DEC-ORD-73`）
  - `MsgNone` =「該当するデータがありません。」（`EV-ORD-101` 手順 7）
  - 状況（`#status`）の文言：「未出荷」「出荷済」「納期遅延」（`SC-ORD-02-I02`・`EV-ORD-201` 手順 5・`ORD-T7`。定数 `MsgLate` =「納期遅延」）
  - 削除の確認 =「受注 ID nnn を削除します。よろしいですか？」・完了 =「受注 ID nnn を削除しました。」（`EV-ORD-203` 手順 1・6。nnn は受注 ID。桁区切りなし）
- **データを書き換えるテスト**（削除。`EV-ORD-203`）は、**テストが自分で作った受注と明細だけ**を消す。Northwind2 の既存の受注（830 件）は消さない・書き換えない。後片付けは落ちても行う（`TearDown` の `CleanUp`）。**始めと終わりに、受注 830・明細 2155・顧客 91・商品 77・既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 が同じか確かめる手順は、計画に入れる**（テスト仕様の範囲外。段 1 の始めに同じ値を確かめた）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章。足すだけ。トレーラー `Expectation-Change:` は要らない）。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

仕様が決めていない「画面の URL・id・class」と、テストの補助。仕様の振る舞いは変えない。**Web Forms は ViewState の画面なので、一覧状態は遷移をまたぐために Session に持つ（1.1）**。

### 1.1 P層（Web Forms）の URL と、一覧状態の保持

| 対象 | 指定 |
| --- | --- |
| 受注一覧（`SC-ORD-01`） | `/Aspx/OrdTf/OrdTf.aspx`（既存。**クエリなしで直接開く＝メニューからと同じ。保持した一覧状態を使わず、既定の一覧**。`DEC-ORD-20`） |
| 受注詳細（`SC-ORD-02`） | GET `/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>`。**URL を直接開ける・再読み込みできる**（一覧の受注 ID の選択・`ERR-NOTFOUND` の確かめが、再読み込みを使う）。一覧からの遷移は Redirect（`ScreenTransitionMethod` = 2）で、**画面のアドレスが詳細の URL になる** |
| 一覧への復帰 | GET `/Aspx/OrdTf/OrdTf.aspx?back=1`。**`back=1` のときだけ**、保持された一覧状態があれば復元して再検索した一覧を表示し、無ければ既定の一覧を表示する（`EV-ORD-101` 手順 3）。詳細の「一覧へ戻る」・削除の完了（`EV-ORD-203` 手順 6）・`ERR-NOTFOUND` の後（`DEC-ORD-28`）は、この URL の一覧を表示する（テストは URL でなく `#orderList` の有無・内容で確かめる） |
| 受注登録（`SC-ORD-03`）の URL（`EV-ORD-107`。**この回は画面が無い**。テストは URL だけを確かめる） | `/Aspx/OrdTf/OrdTfEdit.aspx?mode=new`（受注 ID は付けない）。遷移先が無いこと（404）はテストの期待にしない。URL のパスは大文字小文字を区別せずに比べる |
| 一覧の受注 ID（`EV-ORD-106`） | 各行の 1 列目のセルに `<a>`（テキスト＝受注 ID）。選ぶと、現在の一覧状態を保持して、最終的な URL が `/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>` になる（送り方〔見えない送信元のポストバックの後の Redirect など〕は実装の決定） |
| 削除 | `#btnMain1`（メインボタン）。確認は OpenTouryo の YES/NO 確認ダイアログ（規約「WebForms」：確認ダイアログは `ShowYesNoMessageDialog`。1.2「確認ダイアログ」）。**押すと 1 回目のポストバック（確認を出す）、「はい」で 2 回目のポストバック（削除）**。「いいえ」も 2 回目のポストバック（何もしない） |

- **一覧状態（最後に実行した検索の条件・現在ページ・並べ替え列・方向）は、実行した検索のたびに Session に保持する**（`EV-ORD-102` 手順 5。検索・ページ移動・並べ替え・ページ番号の入力の後。直接開いた既定の一覧も同じ）。理由：詳細へ**URL の直接入力**で行く（10・9）と、一覧の遷移の操作を通らないので、遷移の時に集めるのでは保持されない。保持するのは**最後に実行した検索の条件**（一覧の ViewState の `P*` と同じ値。入力欄の今の値でない。`DEC-ORD-19`・`DEC-ORD-86`）。
- 一覧の ViewState は今までどおり（Session は、遷移をまたぐ一覧状態の保持にだけ使う）。**テストは画面の振る舞いだけを見る。**
- 一覧状態を Session のどのキーにどの形で持つか・`back=1` で復元するときの扱い・`ERR-NOTFOUND`／削除の完了の後のメッセージを一覧へ運ぶ方法（1 回だけ出す値を Session に置く、など）は計画で決める。

### 1.2 画面の id・class

**受注詳細（`SC-ORD-02`。`/Aspx/OrdTf/OrdTfDetail.aspx`）**。サーバ コントロールは `ClientIDMode="Static"` で、画面定義の id のまま出す（受注一覧と同じ）。

| 対象 | 指定 |
| --- | --- |
| 受注情報（I01〜I10） | `#orderId`・`#status`・`#customerName`・`#customerPhone`・`#customerAddress`・`#employeeName`・`#orderDate`・`#requiredDate`・`#shippedDate`・`#shipperName`（テキスト＝値。NULL は空） |
| 出荷先情報（I11〜I16） | `#shipName`・`#shipAddress`・`#shipCity`・`#shipRegion`・`#shipPostalCode`・`#shipCountry` |
| 明細一覧（I17。規約「WebForms」：一覧は `GridView`） | `<table id="detailList">`（`thead th` が 7 列：商品名・単価・割引率・価格・数量・在庫・明細金額。`tbody tr` が明細 1 行）。1 行のセルは左から 商品名・単価・割引率・価格・数量・在庫・明細金額。**空のセルは、空白だけ**（`GridView` は空文字を `&nbsp;` で出す。テストは `^\s*$` で確かめる。受注一覧の `Empty` と同じ） |
| 小計・送料・合計（I18〜I20） | `#subtotal`・`#freight`・`#total`。**`#total` は class に `fw-bold` を持つ**（強調表示。`SC-ORD-02-I20`。このプロジェクトの Bootstrap は `Content\bootstrap.css` の 5.3.6 で `fw-bold` がある）。金額は通貨記号なしの千区切り＋小数 2 桁（`1,186.50`）、割引率は百分率（`0.15` → `15%`）、日付は `yyyy/MM/dd`、数量・在庫は整数 |
| 共通メッセージ領域 | `#messageArea`（受注一覧と同じ形：`<div id="messageArea" runat="server">`。1 件 1 行〔領域の直下の子要素 1 つが 1 件〕、種類は行ごとの class〔エラー `text-danger`・警告 `text-warning`・情報 `text-info`〕、領域自身は class を持たない。規約「画面共通」「WebForms」） |
| メインボタン（フッタに 5 つ。`footerScreen.master` の `#btnMain1`〜`#btnMain5`。`#contents` の中の `#footer-buttons`） | `#btnMain1` = 「削除」（B02）。**`Orders.ShippedDate` が NULL のとき活性、NULL でないとき非活性**（`DEC-ORD-78`。編集と同じ条件）。`#btnMain2`〜`#btnMain5` は非活性（キャプションは既定の「－」のまま）。遷移だけのボタン（編集 B01・一覧へ戻る B06）はメインボタンに含めず、画面定義書の配置に従う（規約「画面共通」）。キャプションの確かめは、要素の種類によらずアクセシブル名で見る（受注一覧と同じ） |
| 編集（B01。画面上部） | `#btnEdit`（キャプション「編集」。`#contents` の中でフッタ `#footer-buttons` の外。**明細一覧 `#detailList` より前**。`ShippedDate` が NULL でないとき非活性）。押したときの振る舞いは作らない（`EV-ORD-202` は範囲外）。「非活性」を `disabled` で確かめられる要素にする（実装の決定） |
| 一覧へ戻る（B06。画面下部） | `#btnBack`（キャプション「一覧へ戻る」。`#contents` の中で `#footer-buttons` の外。**明細一覧 `#detailList` より後**。常時活性。`/Aspx/OrdTf/OrdTf.aspx?back=1` へ移る。リンクかボタンかは実装の決定。**決定のレポートの決定 2：どちらでも二重送信のケースは作らない**） |
| 確認ダイアログ（削除の確認。OpenTouryo のフレームワーク機能。`Scripts\touryo\common.js`・`Aspx\Framework\myYesNoMessageDialog.aspx` の実物を読んだ） | モダンブラウザでは擬似ダイアログ：画面に `<div id="AjaxYesNoPseudoDialog">`（`body` の直下）が足され、その直下の `iframe#FxIFrame` の中に、メッセージ `#lblmessage`（テキスト＝確認の文言）・ボタン `#btnYes`（「はい」）・`#btnNo`（「いいえ」）がある（画面の外に `.dialog-mask` も足される）。**ダイアログを出すのは、削除の 1 回目のポストバックの応答の画面の読み込み後**。「はい」・「いいえ」を押すと、擬似ダイアログを閉じて**フォームを送信する**（`submitFlag` を 2・3 にし、`Fx_SetProgressDialog()` の後 `form.submit()`。基底クラスの後処理 `UOC_YesNoDialog_Yes_Click`・`UOC_YesNoDialog_No_Click`）。この配布物の id・形をテストの契約とする（変えない） |
| 照会モード | 画面に入力欄（`input`〔`hidden`・`submit`・`button`・`image`・`reset` を除く〕・`select`・`textarea`）を置かない（I01〜I20 はすべて「ラベル」「表」で「出」。ViewState・`HiddenField` の `hidden` とボタンは入力欄に数えない）。テストの選択子：`#contents input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=image]):not([type=reset]), #contents select, #contents textarea` |

**受注一覧（`SC-ORD-01`。`/Aspx/OrdTf/OrdTf.aspx`）への追加**（既存の指定は変えない）

| 対象 | 指定 |
| --- | --- |
| 新規登録（B03。一覧の上部） | `#btnNew`（キャプション「新規登録」。常時活性〔検索の前も後も〕。`#contents` の中で `#footer-buttons` の外の、一覧の上部〔**`#orderList` より前**〕）。メインボタンは変えない（`#btnMain1` が「検索」で活性、`#btnMain2`〜`#btnMain5` は非活性のまま）。選ぶと、現在の一覧状態を保持して `/Aspx/OrdTf/OrdTfEdit.aspx?mode=new` へ遷移する（`EV-ORD-107`） |
| 受注 ID（I06 の 1 列目） | 1.1 のとおり `<a>`（テキスト＝受注 ID）。見出し `thead` は変えない |
| 壊さないこと（既存のケースが守る） | ページ移動の並び（`#btnPageFirst`・`#btnPagePrev`・`#pageNo`・`#btnPageNext`・`#btnPageLast`）の間に何も入れない。`#pageNo` の Enter（ページ番号の移動）・並べ替え・検索の二重送信の防止（フォームの `onSubmit`＝`FxDoubleTransmissionCheck`）・`#messageArea` の形・見出しの並べ替えのリンクを変えない。マスタのフォームの `defaultbutton="btnMain1"`（検索）のまま、入力欄の Enter が新規登録・受注 ID の選択に向かない（実装の決定 7 章） |

### 1.3 テストのデータ（E2E 用 `WebForms_Sample\WebForms_Sample.E2ETests\TestData.cs` に足す。既存の呼び出しは変えない。ケース 1 の `TestData` と同名の部品と同じ形）

| 足すもの | 内容 |
| --- | --- |
| `NewCustomer` の引数 | `phone`・`address`・`city`・`region`・`postalCode`・`country`（既定は NULL） |
| `NewOrder` の引数 | `shipName`・`shipAddress`・`shipCity`・`shipRegion`・`shipPostalCode`・`shipCountry`（既定は NULL。既存の引数の順は変えない） |
| `NewProduct(name = null, discontinued = false, unitsInStock = 0, mark = null, unitPrice = null)`（`unitsInStock` は `int?`。null で NULL） | 商品を入れて `ProductID` を返す。名前の既定は `"Tf" + GUID 8 桁`、`mark` 指定時は `"Tf" + 目印 + GUID 8 桁`。`ProductNames`（ProductID → 名前）に記録する。後始末は明細・受注の後に消す |
| `DeleteProduct(productId)` | 商品を消す（明細は消さない。商品マスタに無い明細を作る。後始末は、無い行の削除でも落ちない） |
| `NewOrdersSequence` の引数 | `employeeId`（既定は NULL。全受注に設定する） |
| `CountOrders(orderId)`・`CountDetails(orderId)`・`GetRowVersion(orderId)` | DB の状態を直接読む |
| `BumpOrder(orderId, freight)` | 他の利用者の更新を模す：`UPDATE Orders SET Freight = @f, RowVersion = RowVersion + 1 WHERE OrderID = @o` |
| `DeleteOrder(orderId)` | 他の利用者の削除を模す（明細 → 受注。後始末は、無い行の削除でも落ちない） |
| `SetShippedDate(orderId, date)` | 他の利用者が `ShippedDate` だけを設定したことを模す：`UPDATE Orders SET ShippedDate = @d WHERE OrderID = @o`（**`RowVersion` は変えない**。画面の活性・送る値でなく DB の値を根拠にする `DEC-ORD-78` の確かめで、`ERR-CONFLICT` でなく `ERR-BIZ` に当てるため） |

### 1.4 テストの補助

- 既存の `MessageRows`（`ExpectRowsAsync(ILocator area, params MsgRow[] expected)`・`ExpectNoRowsAsync`・`ErrorRow`・`WarningRow`・`InfoRow`）と `SubmitGuard`（`HoldAndCountPostsAsync`・`ClickTwiceWhileSendingAsync`・`WatchProgressDialogAsync`・`ExpectProgressDialogAsync`・`ExpectNoProgressDialogAsync`・`PostCounter`・`HoldMs`）を使う（変えない）。
- **POST の記録だけ**したいとき（止めたことの確かめ）は、`HoldAndCountPostsAsync(page, 0)`（待たずに数える）。
- **確認ダイアログの操作**（`OrdTfDetailScreenTests` の中の部品）：
  - `AskDeleteAsync()`：`#btnMain1` が活性なのを `Expect` で待ってから押し、**ポストバックの応答を待ち**（受注一覧の `ClickAsync` と同じ）、`#AjaxYesNoPseudoDialog` が見えるのを待つ。
  - `ConfirmFrame`：`page.FrameLocator("#AjaxYesNoPseudoDialog > #FxIFrame")`。確認の文言は `ConfirmFrame.Locator("#lblmessage")`。
  - `AnswerAsync(bool yes)`：`#btnYes`／`#btnNo` が見えるのを待ってから押し、**フォームの送信の応答（POST）を待ち**、読み込みの完了まで待つ（待たないと、押す前の画面に対する `Expect` が古い画面で通る）。応答が Redirect のとき（一覧へ戻る）の待ちは、押した後の URL・要素で見る（段 2 の実測で決める）。
  - `DeleteAsync(bool yes = true)`：`AskDeleteAsync` → `AnswerAsync(yes)`。
- 画面の操作の部品は `OrdTfDetailScreenTests` の中に置く（`OrdTfScreenTests` の `OpenAndSearchAsync` と同じ形の `OpenAndSearchAsync`、一覧の行の受注 ID を選ぶ `ClickOrderIdAsync(row)`〔押して、詳細の URL へ移るのを待つ〕、詳細を開く `OpenDetailAsync(orderId)`、`#btnBack` を押して一覧の `#orderList` が見えるのを待つ `BackAsync()`）。**要素が無いときに操作が待ち続けないよう、操作の前に `Expect` で要素を待つ**（Red を `Expect` の失敗にする）。一覧の並びは行の受注 ID で見る。
- 受注登録の URL へ遷移した後に一覧へ戻る確かめ（31・33）は、**`/Aspx/OrdTf/OrdTf.aspx?back=1` を直接開く**（遷移先の画面が無いので）。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

受注一覧に `B03`（`#btnNew`）と、受注 ID 列の `<a>` を足す。ケース 3 の既存の E2E（`OrdTfScreenTests`。**81 テストケース**〔`[Test]` 26 + `[TestCase]` 55 を数えた。46 メソッド〕）のうち、期待が変わるものが無いかを、テストのコードと `OrdTf.aspx(.cs)` を読んで確かめた。

| 既存のケースの群 | 足すものとの関係 | 結果 |
| --- | --- | --- |
| 行の受注 ID を読む（`Cell(i, 0)` の `ToHaveText`。`ExpectListAsync` を使う並びの確かめ） | 1 列目のセルの中に `<a>` が入る。`ToHaveText` はセルのテキスト（`<a>` の中も含む）を比べ、空白を正規化する | 変わらない（受注 ID のテキストは同じ） |
| `初期表示_一覧とページ情報`（`#orderList thead th` が 9 列の表示名） | 列を足さない（「操作」列〔`B04`〕は範囲外） | 変わらない |
| `初期表示_ボタン`（`#contents #btnMain1`〜`#btnMain5`。`ToHaveAccessibleNameAsync("検索")`） | 遷移だけのボタン `B03` はメインボタンに含めず、`#btnNew`（フッタの外）に置く（規約「画面共通」）。`#btnMain2`〜`#btnMain5` の id・活性は変えない | 変わらない |
| `並べ替え_不可の列の見出しは処理しない`（`thead th` の中の `button, a, input` を数える） | `<a>` は `tbody` のセルに足す。`thead` は変えない | 変わらない |
| ページ移動・`#pageNo`・並べ替え・検索・二重送信の防止・メッセージの重なり（残りのすべて） | 触れない（`#btnNew`・見えない送信元はページ移動の並びの外。送信元を増やしても、フォームの `onSubmit`・`#messageArea` の形を変えない） | 変わらない |
| 一覧を `/Aspx/OrdTf/OrdTf.aspx` で直接開くすべてのケース | 一覧状態を Session に保持しても、**`back=1` を付けず直接開いたときは既定の一覧**（`DEC-ORD-20`）。保持した状態を使わない | 変わらない |
| 一覧の ViewState（`P*`）を使う既存のケース（入力欄だけ変えてのページ移動・並べ替えなど） | ViewState は今までどおり。Session への保持は、実行した検索の後に**書くだけ**で、一覧の動きは変えない | 変わらない |

- 結論：**変わるケースは無い**。足すだけなので、`Expectation-Change:` は要らない。段 2（土台を置いた後）と段 4（実装の後）に、既存の 81 テストケースを全件流して、1 件も落ちないことを確かめる（4 章の追加と合わせて 116 テストケース）。

## 3. 決定記録（DEC-CMN-01〜15・DEC-ORD-01〜86）の洗い出し

受注詳細・削除・一覧への復帰に当たるものを洗い出した。**当たらないものは理由を書く。**

### 3.1 当たるもの（ケースの根拠にする）

| ID | 決まっていること（要約） | 使うケース（4 章。番号は 4.1・4.2 の表の左端の通し番号） |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは文言で定める（ID は実装で決める） | 文言を確かめるすべて |
| DEC-CMN-02 | 明細が無い受注の小計は 0 | 6 |
| DEC-CMN-03 | 送料が NULL のときは 0 として足す（表示は空） | 6 |
| DEC-ORD-02 | 0 件のページ情報は「1 / 1 ページ」 | 24（削除で 0 件になった一覧）、10（0 件の一覧へ戻る） |
| DEC-CMN-08 | ページ番号の入力（`#pageNo` に番号を入れて Enter。送信の口は `#btnPageGo`）によるページ移動。移ったページも一覧状態として保持される（`EV-ORD-104` 手順 4） | 32 |
| DEC-ORD-86 | 新規登録へ行くときに保持する検索条件は、最後に実行した検索の条件（入力欄の今の値でない）。決めた者：代行（決定のレポートの決定 1 の GO） | 33 |
| DEC-ORD-03 | 検証エラーで検索を中断したとき、一覧状態の保持は更新しない（直前のまま） | 14 |
| DEC-ORD-04・19 | 保持する検索条件は、最後に実行した検索の条件（入力欄の今の値でない） | 13、14 |
| DEC-ORD-06・23 | 保持したページが無くなっていたら、取り直した総ページ数の最終ページ（復帰・削除とも） | 17、20 |
| DEC-ORD-17 | 0 件の一覧は 0 件の知らせ（情報）を出す | 10、24 |
| DEC-ORD-18 | 顧客住所の区切りは定めない（空の要素を詰める） | 2 |
| DEC-ORD-20 | 復帰のときだけ復元し、直接開いたときは既定の一覧 | 15、16、21 |
| DEC-ORD-22 | 削除の完了メッセージは情報 | 19、20、21、24 |
| DEC-ORD-24 | 商品マスタに無い明細も明細一覧に出し、小計・合計に含める | 7 |
| DEC-ORD-25 | 割引率の百分率は、端数があれば小数（`12.5%`）、整数なら `15%`・`0%` | 5 |
| DEC-ORD-26 | 価格の 2 桁の表示は四捨五入（`0.425` → `0.43`） | 5 |
| DEC-ORD-27 | 状況の判定は日付の単位で比べる | 画面は B層の戻り値の `Status` を表示するだけ。**判定は B層のテスト（`OrdTfDetail_状況の判定`。作成済み）で確かめ済み**。E2E で繰り返さない（5 章） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは、保持された一覧状態で戻る | 8、9、10、22 |
| DEC-ORD-73 | 商品マスタに無い明細は商品名の欄に「（商品マスタに無い：ID n）」、在庫は空、警告「商品マスタに無い商品の明細があります。」を 1 つ | 7、25、26 |
| DEC-ORD-75 | 商品名のある明細を商品名の昇順 → 商品マスタに無い明細を `ProductID` の昇順 | 7 |
| DEC-ORD-78 | 出荷済の受注は削除できない（削除ボタンを非活性。B層が DB の `ShippedDate` を確かめて `ERR-BIZ`） | 3、23、25 |
| DEC-ORD-80 | 出荷済かつ版も古いときの `ERR-BIZ` と `ERR-CONFLICT` の先後は**定めない** | **ケースを作らない**（出荷済かつ版が古い受注の削除を作らない。23 は `RowVersion` を変えず `ShippedDate` だけを設定する） |
| DEC-ORD-81 | 削除が出荷済で止まったら、詳細を最新（出荷日あり・削除と編集が非活性）に読み直す | 23、25 |
| 規約「画面共通」（同時に当たるメッセージをすべて出す）、DEC-CMN-10 の考え | 領域には同時に当たるメッセージを 1 件 1 行で、エラー → 警告 → 情報の順に出す。同じ文言は重ねない | 8〜10、22〜26（25・26 は、最初の表示の警告が確認の再送信で重ならないことを含む） |
| 規約「WebForms」（確認ダイアログは `ShowYesNoMessageDialog`） | 削除の確認は OpenTouryo の YES/NO 確認ダイアログ。後処理は別のポストバック | 18〜29（削除のケースすべて） |
| 規約「WebForms」（二重送信の防止：`FxDoubleTransmissionCheck` を on にする） | 基底クラスがフォームの `onSubmit` に `return Fx_OnSubmit();` を付ける。送信中の 2 回目を止め、送信すると処理中ダイアログが出る | 27、28、29 |

### 3.2 当たらないもの（理由）

| ID | 理由 |
| --- | --- |
| DEC-CMN-04・05・11・12・14 | 受注一覧の検索の検証エラーの表示先・重なり・持ち越し。この回は検索を変えない。受注詳細に検証する入力が無い。14 のケースは、検索の違反の後に詳細へ行ったときの**保持**（`DEC-ORD-03`）を見る。`DEC-CMN-12`（次の操作の後に前のエラーを残さない）は、ページ移動・ページ番号の入力・並べ替えの後の話で、この回の操作（遷移・削除・復帰）は新しい画面を出すので当たらない（ViewState で持ち越される詳細の `#messageArea` は、ケース 25・26 の「重ならない」で見る） |
| DEC-CMN-06 | 取り消し（`DEC-CMN-10` に置き換わった） |
| DEC-CMN-07 | `ERR-DB` の画面の扱いは定めない（実装に任せ、期待にしない） |
| DEC-CMN-09・13・15 | ページ番号の入力の検証・エラーの扱い（受注一覧。変えない）。この回は検証を確かめない（ページ番号の入力で移ったページの**復元**は、`DEC-CMN-08` として 3.1 に移し、ケース 32 で確かめる） |
| DEC-ORD-67 | 帳票（`SC-ORD-05`）の決定（帳票は廃番を付記しない）。受注詳細の廃番の付記は本文 `SC-ORD-02-I17` による（ケース 4 の根拠は本文） |
| DEC-ORD-72 | 帳票（`SC-ORD-05`）の決定（帳票の合計の強調は定めない）。受注詳細の合計の強調は本文 `SC-ORD-02-I20` による（ケース 1 の根拠は本文） |
| DEC-CMN-10 | 一覧の検索の検証エラーと 0 件の知らせの重なり。この回の重なり（削除の完了＋0 件、`ERR-NOTFOUND`＋0 件、`ERR-BIZ`・`ERR-CONFLICT`＋警告）は規約「画面共通」を根拠にする |
| DEC-ORD-01 | 送料の欄が空のまま保存されたとき（保存・出荷。この回は保存しない）。表示は `DEC-CMN-03` |
| DEC-ORD-05 | `DEC-CMN-08` に置き換わる（ページ番号の入力。受注一覧。変えない） |
| DEC-ORD-07・08・12・13・14・15・16 | 受注一覧の受注日の範囲・並べ替え・並べ替えの表示。復元で確かめるのは並べ替えの列・方向の保持だけ（受注日はケースごとに一意な値で、同じ値の並びに頼らない）。`DEC-ORD-16`（並べ替えの印の形）は期待にしない |
| DEC-ORD-09・10・11 | 受注一覧の検索入力の形式・下限・他の利用者の更新（変えない。`DEC-ORD-11` は定めない） |
| DEC-ORD-21 | 受注 ID が無い・数値でない詳細の URL は定めない（実装に任せ、期待にしない）。ケースを作らない（5 章） |
| DEC-ORD-29〜49 | 受注詳細（登録・編集。`SC-ORD-03`）。範囲外 |
| DEC-ORD-50・51 | 一覧の「出荷更新」「出荷変更」ボタン（`SC-ORD-01-B04`）と、出荷ダイアログを閉じた後の一覧。範囲外（「操作」列は作らない） |
| DEC-ORD-52〜65 | 出荷ステータス更新ダイアログ（`SC-ORD-04`）・帳票の印刷。範囲外 |
| DEC-ORD-66・68・69・70・71・74 | 帳票（`SC-ORD-05`）。範囲外 |
| DEC-ORD-76・77・79 | 編集・出荷ダイアログでの商品マスタに無い明細。範囲外（詳細の表示は `DEC-ORD-73`・`75`） |
| DEC-ORD-82 | 商品マスタに無い明細の警告の重なり・消す時機。(a) は保存の完了後（編集）、(b)・(c) は編集。範囲外（詳細は読み込み時の警告だけで、消す時機が無い） |
| DEC-ORD-83・84・85 | 編集・出荷ダイアログ（Ajax）。範囲外。`DEC-ORD-85` の送信中の 2 回目の扱いは出荷ダイアログの決定で、削除の二重送信は規約「WebForms」（`FxDoubleTransmissionCheck`）による |
| 共通仕様 4 節「画面モード」の「照会モードでは更新系ボタンを非表示にする」 | `SC-ORD-02` の画面定義書が、編集・削除ボタンを置き、活性の条件を書いている（`DEC-ORD-78` は削除の**非活性**を決める）。個別の画面定義書に従い、ボタンは表示して活性・非活性で扱う（ケース 1・2 と同じ読み。申告に書く） |

## 4. 画面の E2E

B層で確かめることは繰り返さない（状況の判定・金額の丸め・削除の範囲とロールバックは B層）。画面の表示・活性・遷移・一覧状態の復元・確認ダイアログ・メッセージの区別・二重送信の防止を確かめる。
共通の前提：`[SetUp]` でログイン（受注一覧の E2E と同じ部品）、テストが入れたデータ（2198 年）を使う。詳細は URL を直接開くか、一覧の受注 ID を選んで開く。**削除の確認は OpenTouryo の確認ダイアログ**（1.2。`#btnMain1` を押して応答を待ち、`#AjaxYesNoPseudoDialog` の中の `#btnYes`／`#btnNo` を押す。`DeleteAsync(yes)`）。

- 「K」はテストが入れた顧客、「E」は担当者、「S」は配送業者。`i 番目` は `NewOrdersSequence`（受注日 = `2198/01/01` + i 日）の i 番目（1 から）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。
- 一覧の検索は、`/Aspx/OrdTf/OrdTf.aspx` を開き、`#CustomerID` に K を選び、`#btnMain1` を押す（`OpenAndSearchAsync(k)`）。日付の入力欄はテキスト（`yyyy/MM/dd`。`type="date"` でない）。
- 「別に残す受注」は、`NewOrder` で受注日 `2198/12/31` の受注 1 件（E2E のほかのケースの受注日〔2198 年の 1 月〜5 月ほか〕より後なので、既定の並び〔受注日の降順〕の先頭に来て、既定の一覧に必ず出る）。
- 「根拠」の列の「規約：…」は 0 章・3 章の規約。「ケース 1 との違い」の列は、ケース 1 の同じ番号のケースと突き合わせた所（ケース 3 の作り・規約による違い）。

### 4.1 `OrdTfDetailScreenTests`（新しいクラス）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 詳細_受注情報と明細と金額の表示 | EV-ORD-201 手順 1〜5, SC-ORD-02-I01〜I04・I06〜I20, EMP-T1, 共通仕様 3・4 節（日付・空値・金額・割引率の表示）（I20 の強調を含む）, DEC-ORD-73（警告が無いこと） | K（電話 `03-1234-5678`）・E・S。受注 1 件：K・E・S・受注日 `2198/03/05 15:30`・要求納期 `2198/04/01`・出荷日 NULL・送料 `34.50`・Ship* の値（`ShipTo Co`・`4-5-6 Ginza`・`Chuo`・`Tokyo`・`104-0061`・`Japan`）。明細 3 行（商品 A・M・X。名前の目印 `A`・`M`・`X` で名前の昇順 A < M < X。**M・X・A の順に登録**）：A = 単価 `100.00`・割引 0.15・数量 12・在庫 5、M = `50.00`・0.25・2・在庫 17、X = `20.00`・0.05・3・在庫 0 | `/Aspx/OrdTf/OrdTfDetail.aspx?id=<その受注>` を開く | `#orderId` = 受注 ID、`#status` = 「未出荷」、`#customerName` = K の会社名、`#customerPhone` = `03-1234-5678`、`#employeeName` = 「姓 名」（姓 + 半角空白 + 名）、`#orderDate` = `2198/03/05`（時刻は出ない）、`#requiredDate` = `2198/04/01`、`#shippedDate` = 空、`#shipperName` = S の会社名、`#shipName`〜`#shipCountry` = Ship* の値。`#detailList thead th` が「商品名」「単価」「割引率」「価格」「数量」「在庫」「明細金額」。`#detailList tbody tr` が 3 行で A・M・X の順、セルは A = [名前, `100.00`, `15%`, `85.00`, `12`, `5`, `1,020.00`]、M = [名前, `50.00`, `25%`, `37.50`, `2`, `17`, `75.00`]、X = [名前, `20.00`, `5%`, `19.00`, `3`, `0`, `57.00`]。`#subtotal` = `1,152.00`、`#freight` = `34.50`、`#total` = `1,186.50` で class に `fw-bold` を持つ。`#contents` の中に、入力欄（1.2 の選択子）が 0 個。`#messageArea` が空（`ExpectNoRowsAsync`。商品マスタに無い明細が無ければ警告を出さない） | 同じ値・同じ計算（A = 100 × 0.85 = 85.00 → × 12 = 1,020.00。M = 37.50 × 2 = 75.00。X = 19.00 × 3 = 57.00。小計 1,152.00、合計 = + 34.50 = 1,186.50。共通仕様 3 節）。URL がケース 3 のもの。入力欄の選択子は、Web Forms の `hidden`（ViewState）とボタンを除く形（1.2）。在庫 0 のセルは `0`（空でない） |
| 2 | 詳細_顧客住所は空の要素を詰めて連結する | SC-ORD-02-I05（空の要素を詰めて連結）, DEC-ORD-18（区切りは定めない） | 顧客 K：Address = `A1`・City = `C1`・Region = NULL・PostalCode = 空文字・Country = `Jp`。K の受注 1 件 | 詳細を開く | `#customerAddress` が正規表現 `^A1([\s\S]*)C1\1Jp$` に一致する（**区切りの文字は期待にしない**。要素が順に並び、空の要素〔NULL・空文字〕の分の区切りが残らない） | 同じ |
| 3 | 詳細_メインボタンと編集と削除の活性と状況（TestCase：出荷日 NULL／`2198/03/10`／`2198/04/02`） | EV-ORD-201 手順 5・8, SC-ORD-02-I02, ORD-T7, ORD-T4, SC-ORD-02-B01・B02・B06, DEC-ORD-78, 規約：画面共通（メインボタンのフッタ 5 つ・遷移だけのボタンはメインボタンに含めない） | 受注 1 件（要求納期 `2198/04/01`。出荷日は TestCase） | 詳細を開く | `#status` = 出荷日 NULL は「未出荷」、`2198/03/10`（要求納期 `2198/04/01` 以前）は「出荷済」、`2198/04/02`（要求納期より後。`ShippedDate > RequiredDate`）は **「MsgLate」**（0 章の定数）。`#contents` の中に `#btnMain1`〜`#btnMain5` が 5 つ（すべて見える）。`#btnMain1` はキャプション「削除」（アクセシブル名）で、**出荷日 NULL のとき活性・出荷日あり（納期遅延を含む）のとき非活性**。`#btnMain2`〜`#btnMain5` は非活性。`#btnEdit` が見えて、キャプション「編集」で、出荷日 NULL のとき活性・出荷日ありのとき非活性。`#btnBack` が見えて、キャプション「一覧へ戻る」で活性。`#btnEdit`・`#btnBack` はフッタ（`#footer-buttons`）の外にあり、**`#btnEdit` は `#detailList` より前、`#btnBack` は `#detailList` より後**（文書の順。画面上部・画面下部。`compareDocumentPosition`）。**文書の順の確かめは、`FOLLOWING` が立つことに加え、包含の関係が無いこと（子孫でないこと）も求める**（`OrdTfLayoutGuard` で強めた。`#btnBack` が `#detailList` の中にあっても `FOLLOWING` だけでは通ってしまうため。[テスト仕様](./test3-testfirst-OrdTfLayoutGuard-webforms-tests.md)） | 同じ（根拠は規約）。**足したのは、見えること（`ToBeVisibleAsync`）と、画面上部・下部の文書の順**（`SC-ORD-02-B01`・`B06` の配置。ケース 1 の表は外にあることだけ）。`#btnBack` がリンクでも、アクセシブル名・可視・活性は同じ書き方で見える。「活性」の確かめは `ToBeEnabledAsync` だけで、可視と分けて書いた |
| 4 | 詳細_廃番商品は商品名に付記し在庫がNULLなら空 | EV-ORD-201 手順 6, SC-ORD-02-I17（列 1「廃番商品は付記」・列 6）, 共通仕様 4 節（空値の表示） | 受注 1 件に商品 P（廃番でない・在庫 5）・Q（廃番・**在庫 NULL**）。P の名前 < Q の名前（目印 `P`・`Q`） | 詳細を開く | `#detailList tbody tr` が 2 行。1 行目の商品名のセルが P の名前（「（廃番）」を含まない）、在庫のセルが `5`。2 行目の商品名のセルが Q の名前を含み「（廃番）」を含み、**在庫のセルが空**（`^\s*$`） | 同じ（空のセルの比べ方だけ、`GridView` の `&nbsp;` に合わせた） |
| 5 | 詳細_割引率と価格の表示 | DEC-ORD-25, DEC-ORD-26, SC-ORD-02-I17（列 3・4・7）, 共通仕様 3 節（明細金額は小数第 3 位を四捨五入・画面表示は小数 2 桁） | 受注 1 件に、商品 A（単価 `0.50`・割引 0.15・数量 3）、M（`100.00`・0.125・1）、X（`20.00`・0・1）を A・M・X の順（名前の昇順）に入れる | 詳細を開く | `#detailList tbody tr` が 3 行。A：割引率 `15%`、価格 **`0.43`**（価格 `0.425` を小数第 3 位で四捨五入。切り捨て・偶数丸めなら `0.42`）、明細金額 **`1.28`**（`0.425 × 3 = 1.275` を丸める。価格を先に丸めると `1.29`）。M：割引率 **`12.5%`**、価格 `87.50`。X：割引率 **`0%`**、価格 `20.00` | 同じ |
| 6 | 詳細_NULLは空欄で金額は0 | EV-ORD-201 手順 2, 共通仕様 4 節（空値の表示）, DEC-CMN-02, DEC-CMN-03, ORD-T7 | 受注 1 件：CustomerID・EmployeeID・OrderDate・RequiredDate・ShippedDate・ShipVia・Ship*・送料がすべて NULL、明細なし | 詳細を開く | `#customerName`〜`#shipperName`（`#status` を除く）・`#shipName`〜`#shipCountry`・`#freight` がすべて空。`#status` = 「未出荷」（`RequiredDate` が NULL は遅延としない。ORD-T7）。`#detailList tbody tr` が 0 行。`#subtotal` = `0.00`、`#total` = `0.00` | 同じ。**明細が無い受注でも、`#subtotal`・`#total` の欄は出る**（明細の表だけが空） |
| 7 | 詳細_商品マスタに無い明細は付記して小計に含め警告を出す | EV-ORD-201 手順 3・4・6, DEC-ORD-24, DEC-ORD-73, DEC-ORD-75, 規約：同時に当たるメッセージ（警告の 1 行） | 受注 1 件（送料 `5.00`）に、存在する商品 A（在庫 7。単価 `10.00`・割引 0・数量 2）と、消した商品 Za・Zb（`DeleteProduct`。`Za` < `Zb`。`100.00`・0・数量 1／`20.00`・0・数量 3）。**Za・Zb を先に作り**（ID は A より小さく Za < Zb）、A・Zb・Za の順に明細へ登録する（ID の順・登録の順・名前の順を食い違わせる） | 詳細を開く | `#detailList tbody tr` が 3 行で A・Za・Zb の順（商品名のある明細 → 商品マスタに無い明細を `ProductID` の昇順）。Za・Zb の行：商品名のセルが `（商品マスタに無い：ID n）`（n = その `ProductID`。「（廃番）」を含まない）、**在庫のセルが空**。A の在庫のセル = `7`。`#subtotal` = `180.00`、`#total` = `185.00`（商品マスタに無い明細の金額も含める）。`#messageArea` が `ExpectRowsAsync((警告, MsgMissing))` の 1 行（`text-warning`。`text-danger`・`text-info` を持たない） | 同じ（直した後の期待〔含める〕から起こした） |
| 8 | 詳細_存在しない受注は一覧へ戻りエラーを表示する | EV-ORD-201 手順 1, ERR-NOTFOUND, 画面遷移 F-2・F-4, DEC-ORD-28, 規約：同時に当たるメッセージ | K の受注 25 件 | K で検索 → `#btnPageNext`（「2 / 2 ページ」。5 行）→ 先頭行（i = 5）の受注 ID を選ぶ（詳細。URL が詳細になる）→ テストがその受注を `DeleteOrder` で消す → ページを再読み込みする（`page.ReloadAsync()`。詳細は GET の URL なので、再読み込みは GET） | 一覧が表示される（`#orderList` が見える、`#orderId` は無い）。`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))`（`text-danger`・`text-info` を持たない）。**保持された一覧状態で戻る**：`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 24 件」、一覧 4 行（i = 4 から i = 1。消えた i = 5 を含まない） | 同じ（詳細へ入るのが、一覧の ViewState でなく Session に保持した状態を通る） |
| 9 | 詳細_存在しない受注を直接開くと既定の一覧にエラーを表示する | EV-ORD-201 手順 1, ERR-NOTFOUND, 画面遷移 F-4, EV-ORD-101 手順 3（保持された一覧状態が無い場合は既定）, DEC-ORD-20, DEC-ORD-28 | テストが受注を入れて `DeleteOrder` で消した ID（X）。**別に、残す受注を 1 件**（上の定義。既定の一覧の先頭に来る）。**このブラウザでは一覧を開いていない**（保持された一覧状態が無い。Session は新しい） | `/Aspx/OrdTf/OrdTfDetail.aspx?id=X` を直接開く | 一覧が表示される（`#orderList` が見える、`#orderId` は無い）。`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ（残した受注が既定の一覧に必ず出るので、0 件の知らせは出ない）。既定の一覧：`#CustomerID` = 空、`#EmployeeID` = 空、`#OrderDateFrom`・`#OrderDateTo` = 空、`#ShippedStatus` の選択 = 「すべて」、`#pageInfo` = `1 / \d+ ページ` | 同じ |
| 10 | 詳細_ERR_NOTFOUNDと0件の知らせが両方出る | 規約：同時に当たるメッセージ, DEC-ORD-28, EV-ORD-201 手順 1, ERR-NOTFOUND, EV-ORD-101 手順 7, DEC-ORD-17, DEC-ORD-02, EV-ORD-102 手順 5（検索の後に一覧状態を保持する） | 受注の無いテスト用の顧客 K。別の受注 X を作って消しておく（存在しない ID） | `/Aspx/OrdTf/OrdTf.aspx` を開き K で検索（0 件）→ `/Aspx/OrdTf/OrdTfDetail.aspx?id=X` を**直接開く**（一覧の遷移の操作を通らない。`ERR-NOTFOUND`） | 保持された一覧状態（K・0 件）の一覧に戻り、`#messageArea` は行が 2 件：**エラー「MsgNotFound」が先**、続いて情報「MsgNone」（`ExpectRowsAsync`）。`#CustomerID` = K、`#totalCount` = 「全 0 件」、`#pageInfo` = 「1 / 1 ページ」 | 同じ。**この操作が、一覧状態を「検索のたびに」保持することを要る**（Web Forms の一覧は ViewState の画面で、直接開いた詳細へ行く前に遷移の操作が無い。1.1） |
| 11 | 一覧_詳細から戻ると検索条件・ページ・並べ替えが復元される | EV-ORD-106 手順 1, EV-ORD-206, EV-ORD-101 手順 3, 画面遷移 F-2, EventSpec「一覧状態の保持」, 共通仕様 4 節（検索条件の保持） | K の受注 45 件（i 番目 = `2198/01/01` + i 日。**すべて E・出荷日 NULL〔未出荷〕**。`NewOrdersSequence(k, 45, Start2198, employeeId: e)`）に加えて、**受注日が範囲（i = 5〜44）の中の K の受注 2 件**：(x) 担当者 E2（E と別）・未出荷・受注日 `2198/01/20`、(y) 担当者 E・出荷済（出荷日 `2198/02/11`）・受注日 `2198/02/10`（x・y は 5 つの条件のうち担当者・出荷状況で除かれる） | `/Aspx/OrdTf/OrdTf.aspx` を開き、K・E・開始 `2198/01/06`（i = 5）・終了 `2198/02/14`（i = 44）・「未出荷」を選ぶ（入れる）→ 検索（40 件）→ 見出しの `#sortOrderDate`（昇順）→ `#btnPageNext`（「2 / 2 ページ」。先頭行 = i = 25）→ 先頭行の受注 ID を選ぶ（詳細）→ `#btnBack` → `#btnPageFirst` | `#btnBack` の直後：`#CustomerID` = K、`#EmployeeID` = E、`#OrderDateFrom` = `2198/01/06`、`#OrderDateTo` = `2198/02/14`（テキストの入力欄）、`#ShippedStatus` の選択 = 「未出荷」。`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行で先頭行 = i = 25 から昇順に i = 44 まで（x・y を含まない。含むと「全 42 件」になる＝復元した担当者・出荷状況が再検索に効いていない）。`#btnPageFirst` の後：「1 / 2 ページ」、20 行で i = 5 から昇順に i = 24 まで（並べ替えも保持）。どの時点でも `#messageArea` は空 | 同じ。並べ替えは見出しのリンク `#sort<列のキー>`（`#sortOrderDate`。前の回の `ClickAsync("#sortOrderDate")` と同じ）。i の対応は `NewOrdersSequence` の定義で確かめた（i = 5 → `2198/01/06`、i = 44 → `2198/02/14`） |
| 12 | 一覧_詳細から戻ると再検索される | EV-ORD-206 手順 2, EV-ORD-101 手順 4 | K の受注 25 件 | K で検索 → `#btnPageNext`（「2 / 2 ページ」。5 行、先頭行 = i = 5）→ 先頭行を選ぶ（詳細）→ テストが i = 1 の受注を `DeleteOrder` で消す → `#btnBack` | `#totalCount` = 「全 24 件」、`#pageInfo` = 「2 / 2 ページ」、一覧 4 行（i = 5 から i = 2。消えた受注を含まない） | 同じ |
| 13 | 一覧_入力欄だけ変えて詳細へ行っても最後に検索した条件で復元される | EV-ORD-106 手順 1, EV-ORD-102 手順 5, DEC-ORD-04, DEC-ORD-19 | K の受注 3 件、別の顧客 L の受注 1 件 | K で検索 → `#CustomerID` を L に変えるだけ（検索しない）→ K の行の受注 ID を選ぶ（詳細）→ `#btnBack` | `#CustomerID` = K（L ではない）、一覧が K の 3 行、`#totalCount` = 「全 3 件」 | 同じ。**Web Forms は、遷移のポストバックが入力欄の今の値（L）も送る**ので、サーバが ViewState の「最後に実行した検索の条件」を使い、送られた L を使わないことを確かめる |
| 14 | 一覧_検証エラーの直後に詳細へ行っても直前に実行した検索の条件で復元される | DEC-ORD-03（検証エラーで中断したとき、一覧状態の保持は更新しない）, DEC-ORD-19, EV-ORD-102 手順 5, EventSpec「一覧状態の保持」（保持するのは検索条件・ページ・並べ替え）, EV-ORD-206, EV-ORD-101（出力 I01〜I08。メッセージは手順 7 の 0 件の知らせだけ＝エラーを持ち越さない） | K の受注 3 件、別の顧客 L の受注 1 件 | K で検索（3 行）→ `#CustomerID` を L に、`#OrderDateFrom` に `abc` を入れて `#btnMain1`（検索。形式の違反で中断。`#OrderDateFromError` に文言が出て、一覧は K の 3 行のまま）→ 直前の一覧の行の受注 ID を選ぶ（詳細）→ `#btnBack` | 復帰した一覧：`#CustomerID` = K（L ではない）、`#OrderDateFrom` = 空（`abc` を保持していない）、一覧が K の 3 行、`#totalCount` = 「全 3 件」。`#OrderDateFromError` は空、`#messageArea` は空（前の検索のエラーを持ち越さない） | 同じ（違反の検索は「実行した検索」に数えない。Web Forms は、違反のエラーが一覧の ViewState に残るが、別の画面を通るので復帰した一覧には出ない） |
| 15 | 一覧_詳細を直接開いて戻ると既定の一覧 | EV-ORD-101 手順 3（保持された一覧状態が無い場合は既定）, EV-ORD-206, DEC-ORD-20 | 受注 1 件（このブラウザでは一覧を開いていない＝保持された一覧状態が無い） | `/Aspx/OrdTf/OrdTfDetail.aspx?id=<その受注>` を直接開く → `#btnBack` | 一覧が表示される。`#CustomerID` = 空、`#EmployeeID` = 空、`#OrderDateFrom`・`#OrderDateTo` = 空、`#ShippedStatus` の選択 = 「すべて」、`#pageInfo` = `1 / \d+ ページ` | 同じ |
| 16 | 一覧_復帰以外で直接開くと保持した状態は使わない | EV-ORD-101 入力（保持された一覧状態は他画面からの復帰時のみ）, DEC-ORD-20 | K の受注 3 件 | K で検索 → 1 行目の受注 ID を選ぶ（詳細）→ `/Aspx/OrdTf/OrdTf.aspx` を**クエリなしで**直接開く（メニューからと同じ。`#btnBack`・`back=1` を使わない） | `#CustomerID` = 空、`#pageInfo` = `1 / \d+ ページ`（保持した条件を使わない） | 同じ。Session に保持した状態があっても、`back=1` が無ければ使わない |
| 17 | 一覧_詳細から戻るとページが無くなっていたら最終ページ | EV-ORD-206 手順 2, DEC-ORD-23（復帰・削除で保持したページが無くなっていたら最終ページ）, DEC-ORD-06, DEC-ORD-02 | K の受注 41 件（i 番目 = `2198/01/01` + i 日） | K で検索 → `#btnPageLast`（「3 / 3 ページ」。1 行 = i = 1）→ その行の受注 ID を選ぶ（詳細）→ テストが i = 1 の受注を `DeleteOrder` で消す → `#btnBack` | 一覧が表示される：`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行（最終ページ。i = 21 から i = 2）。`#messageArea` は空 | 同じ |
| 18 | 削除_確認を取り消すと何も起きない | EV-ORD-203 手順 1（取り消された場合は何もしない）, 共通仕様 4 節（削除の確認）, 規約：WebForms 確認ダイアログ | 受注 1 件（明細 1 行） | 詳細を開く → `AskDeleteAsync`（`#btnMain1`）→ 確認ダイアログの文言を読む → 「いいえ」（`#btnNo`）を押す | 確認ダイアログの `#lblmessage` が「受注 ID nnn を削除します。よろしいですか？」（nnn = 受注 ID）。「いいえ」の応答の後も詳細のまま（URL のパスが詳細、`#orderId` = 受注 ID）、`#AjaxYesNoPseudoDialog` が無い（0 件）、`#messageArea` は空（`ExpectNoRowsAsync`）。**ネットワークが落ち着いてから**（`WaitForLoadStateAsync(NetworkIdle)`）確かめて、`CountOrders` = 1、`CountDetails` = 1 | **取り消しも、フォームの送信（2 回目のポストバック）を伴う**（確認ダイアログの後処理 `UOC_YesNoDialog_No_Click`）。ケース 1 の `window.confirm` の取り消しは送信しない。期待は「何もしない」（受注・明細が残り、詳細のまま）で、同じ |
| 19 | 削除_承認すると削除して保持された一覧状態で一覧へ戻る | EV-ORD-203 手順 1〜6, EV-ORD-206, 共通仕様 4 節（削除の確認・メッセージの区別）, DEC-ORD-22, 規約：同時に当たるメッセージ, 規約：WebForms 確認ダイアログ | K の受注 45 件（i 番目 = `2198/01/01` + i 日）。**25 番目の受注に明細 1 行** | K で検索 → `#btnPageNext`（「2 / 3 ページ」。先頭行 = i = 25）→ 先頭行の受注 ID を選ぶ（詳細）→ `AskDeleteAsync` → 確認の文言 →「はい」（`#btnYes`） | 確認ダイアログの `#lblmessage` が「受注 ID nnn を削除します。よろしいですか？」。「はい」の後、一覧が表示される：`#messageArea` が `ExpectRowsAsync((情報, "受注 ID nnn を削除しました。"))` の 1 行（`text-info`。`text-danger` を持たない。一覧は 44 件で 0 件の知らせは重ならない）。`#CustomerID` = K、`#pageInfo` = 「2 / 3 ページ」、`#totalCount` = 「全 44 件」、一覧 20 行（i = 24 から i = 5。削除した受注を含まない）。`CountOrders` = 0、`CountDetails` = 0 | 確認が擬似ダイアログ（ポストバック 2 回）。期待は同じ |
| 20 | 削除_最後のページの最後の1件を消すと最終ページを表示する | EV-ORD-203 手順 6, DEC-ORD-06, DEC-ORD-02, DEC-ORD-23, DEC-ORD-22 | K の受注 41 件（i 番目 = `2198/01/01` + i 日） | K で検索 → `#btnPageLast`（「3 / 3 ページ」。1 行 = i = 1）→ その行の受注 ID を選ぶ → `DeleteAsync(yes)` | 一覧が表示される：`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行（最終ページ。i = 21 から i = 2。削除した i = 1 は含まない）。`#messageArea` が `ExpectRowsAsync((情報, "受注 ID nnn を削除しました。"))` | 同じ |
| 21 | 削除_他の利用者が更新していたらERR_CONFLICTで最新を再表示する | EV-ORD-203 手順 4, ERR-CONFLICT, 共通仕様 9.1 節, 共通仕様 7 節（最新を再表示）, EV-ORD-201 手順 7（保持する RowVersion も更新）, EV-ORD-101 手順 3（保持された一覧状態が無ければ既定の一覧。直接開いた詳細から削除した後。DEC-ORD-20 と並べる）, DEC-ORD-20, 規約：同時に当たるメッセージ | 受注 1 件（送料 `5.00`、明細 1 行）。**別に、残す受注を 1 件**（上の定義） | 詳細を直接開く → テストが `BumpOrder`（送料 `99.00`）→ `DeleteAsync(yes)` → 続けて `DeleteAsync(yes)` | 1 回目の後：詳細のまま（`#orderId` = 受注 ID）、`#messageArea` が `ExpectRowsAsync((エラー, MsgConflict))`（`text-danger`・`text-info` を持たない）、`#freight` = `99.00`（最新の再表示）、`CountOrders` = 1・`CountDetails` = 1。2 回目の後：一覧が表示され、`#messageArea` が `ExpectRowsAsync((情報, "受注 ID nnn を削除しました。"))`（残した受注が既定の一覧に必ず出るので、0 件の知らせは出ない。**1 回目のエラーは持ち越されない**）、`CountOrders` = 0 | 同じ（前提に、残す受注を足した）。2 回目の削除が通ることで、ViewState の保持値〔RowVersion〕が最新に更新されたことを見る（`EV-ORD-201` 手順 7） |
| 22 | 削除_既に消されていたらERR_NOTFOUNDで一覧へ戻る | EV-ORD-203 手順 4, ERR-NOTFOUND（他の利用者による削除を含む）, 画面遷移 F-2・F-4, DEC-ORD-28, 規約：同時に当たるメッセージ | K の受注 25 件 | K で検索 → `#btnPageNext`（「2 / 2 ページ」）→ 先頭行（i = 5）の受注 ID を選ぶ（詳細）→ テストがその受注を `DeleteOrder` で消す → `DeleteAsync(yes)`（確認を出す 1 回目のポストバックは DB を読まない。「はい」で DB を見て `ERR-NOTFOUND`） | 一覧が表示される（`#orderList` が見える、`#orderId` は無い）。`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))`（`text-danger`・`text-info` を持たない。`ERR-CONFLICT` の文言ではない）。保持された一覧状態で戻る：`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 24 件」、一覧 4 行（i = 4 から i = 1） | 同じ |
| 23 | 削除_表示の後に出荷されていたらERR_BIZで詳細に留まる | EV-ORD-203, ERR-BIZ, DEC-ORD-78（画面の活性でなく DB の値を根拠にする）, DEC-ORD-81, DEC-ORD-80（先後は定めない＝版が古いケースを作らない）, 規約：同時に当たるメッセージ | 受注 1 件（未出荷。要求納期 `2198/04/01`。明細 1 行） | 詳細を開く（`#btnMain1` が活性）→ テストが `SetShippedDate`（`2198/03/10`。要求納期以前。**`RowVersion` は変えない**）→ `DeleteAsync(yes)` | 詳細のまま（`#orderId` = 受注 ID、`#detailList` が可視）。`#messageArea` が `ExpectRowsAsync((エラー, MsgShipped))`（`text-danger`・`text-info` を持たない）。`CountOrders` = 1・`CountDetails` = 1。**詳細が最新に読み直される**（DEC-ORD-81：`#shippedDate` = `2198/03/10`、`#status` =「出荷済」〔出荷日が要求納期以前〕、`#btnMain1` と `#btnEdit` が非活性） | 同じ（出荷日が要求納期以前なので `#status` は納期遅延でない。ORD-T7・DEC-ORD-27）。**活性は ViewState で持ち越される前の値でなく、読み直した値**（画面の主張を根拠にしない） |
| 24 | 削除_削除の完了と0件の知らせが両方出る | 規約：同時に当たるメッセージ, DEC-ORD-22, EV-ORD-203 手順 6, EV-ORD-101 手順 7, DEC-ORD-17, DEC-ORD-02, DEC-ORD-23 | テスト用の顧客 K の受注が 1 件だけ（明細あり） | 一覧で顧客 K を検索（1 件）→ その受注を開く → `DeleteAsync(yes)` | 一覧に戻り、`#messageArea` は行が 2 件：情報「受注 ID nnn を削除しました。」と情報「MsgNone」（`ExpectRowsAsync`。同じ種類の中の順は問わない。`text-danger` を持たない）。`#totalCount` = 「全 0 件」、`#pageInfo` = 「1 / 1 ページ」、`#CustomerID` = K | 同じ |
| 25 | 削除_出荷済のERR_BIZと商品マスタに無い明細の警告が両方出る | 規約：同時に当たるメッセージ, DEC-ORD-78, DEC-ORD-81, DEC-ORD-73, ERR-BIZ | 受注 1 件（未出荷）に、存在する商品 A の明細と、**消した商品 Z の明細**（`NewProduct`→`NewDetail`→`DeleteProduct`） | 詳細を開く（警告が 1 行出ている）→ テストが `SetShippedDate`（`RowVersion` は変えない）→ `DeleteAsync(yes)` | 詳細のまま、最新（`#status` が出荷済、`#btnMain1`・`#btnEdit` が非活性）で、`#messageArea` は行が 2 件：**エラー「MsgShipped」が先**、続いて警告「MsgMissing」（`ExpectRowsAsync`。**警告が 2 行にならない**＝最初の表示の警告が ViewState で持ち越されて、再び足されない） | 同じ。行の数 2 で、ViewState の持ち越しによる警告の重なりを見る（規約：同じ文言は重ねない） |
| 26 | 削除_ERR_CONFLICTと商品マスタに無い明細の警告が両方出る | 規約：同時に当たるメッセージ, ERR-CONFLICT, EV-ORD-203, DEC-ORD-73 | 25 と同じ受注（A と消した商品 Z の明細） | 詳細を開く → テストが `BumpOrder`（他の利用者の更新）→ `DeleteAsync(yes)` | 詳細のまま最新（`#freight` が更新後の値）で、`#messageArea` は行が 2 件：**エラー「MsgConflict」が先**、続いて警告「MsgMissing」（警告は 1 行） | 同じ |
| 27 | 削除_送信中の2回目の送信は止める | 規約：WebForms 二重送信の防止（`FxDoubleTransmissionCheck`。送信中の 2 回目はフォームの `onSubmit` が止める）, EV-ORD-203 | 顧客 K の受注 2 件（`NewOrdersSequence(k, 2, Start2198)`）。`/Aspx/OrdTf/OrdTf.aspx` を開き K で検索 → 1 行目の受注 ID を選んで詳細へ。削除する受注を `t`、残る受注を `r` とする | `HoldAndCountPostsAsync(SubmitGuard.HoldMs)` の後、`#btnMain1`（削除）を `ClickTwiceWhileSendingAsync` で 2 回押す（1 回目の応答は待たない）。応答が届いて確認ダイアログが出たら（`#AjaxYesNoPseudoDialog` が見える。待ちは 10 秒）、`ConfirmFrame` の `#btnYes` を押す | 確認ダイアログが出た時点で、**route を通った POST の件数 = 1**（2 回目の `#btnMain1` の送信が止められた）、`#AjaxYesNoPseudoDialog` が 1 つ。「はい」の後、一覧が出る：領域は `ExpectRowsAsync((情報, "受注 ID t を削除しました。"))` の 1 行だけ（K に受注 `r` が残るので 0 件の知らせは重ならない）。`#totalCount` = 「全 1 件」。**POST の件数の合計 = 2**（確認を出す 1 件 + 「はい」の 1 件）。受注 `t` は 0 件、`r` は 1 件（`CountOrders`） | **`window.confirm` でなく擬似ダイアログ**なので、確認が送信の前でなく後（応答の画面）に出る。止める対象は、`#btnMain1` の 2 回の押下（確認を出す POST）。確認のダイアログの回数は期待に入れる（1。2 回目の送信が通れば 2 つめの POST が出る） |
| 28 | 削除_押すと処理中ダイアログが出る | 規約：WebForms 二重送信の防止（送信を止めないときは、送信の処理 `Fx_OnSubmit` を呼ぶ。処理中ダイアログ）, EV-ORD-203 | 27 と同じ | `HoldAndCountPostsAsync(SubmitGuard.HoldMs)` → `WatchProgressDialogAsync` → `#btnMain1` を `NoWaitAfter = true` で 1 回押す → `ExpectProgressDialogAsync` → 応答を待ち、確認ダイアログが出たら「はい」を押す → 結果を待つ | 応答を待つ間に `#AjaxProgressDialog` が body に足される（4000 ms 以内）。応答が届くと確認ダイアログが出る（`#AjaxYesNoPseudoDialog`）。「はい」の後、一覧が出て、領域は `ExpectRowsAsync((情報, "受注 ID t を削除しました。"))` の 1 行。受注 `t` は 0 件 | 処理中ダイアログが出るのは、**確認を出す 1 回目の送信**（`#btnMain1` の押下。フォームの `onSubmit`）。「はい」の送信（`form.submit()`）の処理中ダイアログは、フレームワーク（`Fx_CallbackOfYesNoMessageDialog`）が出すので、ここでは見ない |
| 29 | 削除_確認で「いいえ」の後に、もう一度削除すると削除される | EV-ORD-203 手順 1（取り消された場合は何もしない）・手順 2〜6, 規約：WebForms 二重送信の防止（送信済みの印を残さない。取り消しの後の送信が止められない）, 規約：WebForms 確認ダイアログ | 27 と同じ | 詳細を開く → `DeleteAsync(no)`（「いいえ」）→ 詳細のまま → `HoldAndCountPostsAsync(page, 0)`（POST を数える。待たない）→ `DeleteAsync(yes)` | 「いいえ」の後：`#orderId` は `t` のまま、`#AjaxYesNoPseudoDialog` が無い、受注 `t` は 1 件。2 回目の削除の後：一覧が出て、領域は `ExpectRowsAsync((情報, "受注 ID t を削除しました。"))` の 1 行、**POST の件数 = 2**（確認を出す 1 件 + 「はい」の 1 件。2 回目の削除の `#btnMain1` が、前の操作の送信済みの印で止められていない）、受注 `t` は 0 件 | ケース 1 の「確認を取り消したら処理中ダイアログは出ず、送信を止める」は、`window.confirm` の取り消しが送信を止める話で、擬似ダイアログには当たらない（「いいえ」も送信する。決定のレポートの決定 2 とは別）。ここは、「いいえ」の送信の後の画面（読み込み直し）が、その次の削除を止めないことを見る |

### 4.2 `OrdTfScreenTests`（作成済み。ケースを足す。既存のケースは変えない）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| 30 | 一覧_受注IDを選ぶと詳細へ遷移する | EV-ORD-106, SC-ORD-01-I06（列 1） | K の受注 1 件 | `/Aspx/OrdTf/OrdTf.aspx` を開き、K を選んで検索 → 1 行目の受注 ID（セルの `<a>`）を選ぶ | 選ぶ前：1 行目の 1 列目のセルの `<a>` のテキストが受注 ID。選んだ後：URL のパスが `/Aspx/OrdTf/OrdTfDetail.aspx`（大文字小文字を区別しない）、クエリ `id` = その受注 ID。`#orderId` = その受注 ID | 同じ（URL が違う。遷移は Redirect で、アドレスが変わる） |
| 31 | 新規登録_一覧状態を保持して登録のURLへ遷移する | EV-ORD-107 手順 1・2, SC-ORD-01-B03, 規約：画面共通（遷移だけのボタンはメインボタンに含めず、画面定義書の配置〔一覧の上部〕に従う）, EV-ORD-206 | K の受注 45 件（i 番目 = `2198/01/01` + i 日） | `/Aspx/OrdTf/OrdTf.aspx` を開く（`#btnNew` がキャプション「新規登録」で見えて活性）→ K で検索 → `#btnPageNext`（「2 / 3 ページ」）→ `#btnNew` を押す → 遷移後に `/Aspx/OrdTf/OrdTf.aspx?back=1` を開く | `#btnNew` は見えて活性（検索の前も後も）で、フッタ（`#footer-buttons`）の外にあり、**`#orderList` より前**（文書の順）。`#btnMain2`〜`#btnMain5` は非活性のまま。押した後：URL のパスが `/Aspx/OrdTf/OrdTfEdit.aspx`（大文字小文字を区別しない）、クエリに `mode=new` を持ち `id` を持たない。`?back=1` の後：`#CustomerID` = K、`#pageInfo` = 「2 / 3 ページ」、先頭行 = i = 25（既定の並びの 2 ページ目） | 同じ（遷移先の画面が無いこと〔404〕は期待にしない。`#btnNew` を押した後の URL だけを見る）。**足したのは、見えること・一覧の上部（文書の順）**（`SC-ORD-01-B03` の配置） |
| 32 | 一覧_ページ番号の入力で移ったページが詳細から戻ると復元される | EV-ORD-104 手順 4（移ったページを一覧状態として保持）, DEC-CMN-08, EV-ORD-206, 画面遷移 F-2, 共通仕様 4 節（検索条件の保持） | K の受注 45 件（i 番目 = `2198/01/01` + i 日。既定の並びは i の降順で、3 ページ目 = i = 5 から i = 1 の 5 行） | K で検索 → `#pageNo` に `3` を入れて Enter（`#btnPageGo`。「3 / 3 ページ」。先頭行 = i = 5）→ 先頭行の受注 ID を選ぶ（詳細）→ `#btnBack` | `#btnBack` の直後：`#CustomerID` = K、`#pageInfo` = 「3 / 3 ページ」、`#totalCount` = 「全 45 件」、一覧 5 行で先頭行 = i = 5（i = 5 から i = 1）、`#pageNo` = `3`。`#messageArea` は空 | 同じ（ページ番号の入力は、見えない送信元 `#btnPageGo` を通るポストバックで、ViewState の現在ページが更新され、Session に保持される） |
| 33 | 新規登録_入力欄だけ変えても最後に検索した条件で復元される | DEC-ORD-86（決定のレポートの決定 1 の GO）, EV-ORD-107 手順 1, EV-ORD-206, DEC-ORD-04, DEC-ORD-19 | K の受注 3 件、別の顧客 L の受注 1 件 | `/Aspx/OrdTf/OrdTf.aspx` を開き K で検索（3 行）→ `#CustomerID` を L に変えるだけ（検索しない）→ `#btnNew` を押す → URL のパスが `/Aspx/OrdTf/OrdTfEdit.aspx`・クエリが `mode=new` になった後に `/Aspx/OrdTf/OrdTf.aspx?back=1` を開く | `?back=1` の後：`#CustomerID` = K（L ではない）、一覧が K の 3 行、`#totalCount` = 「全 3 件」、`#messageArea` は空 | 13 と同じ形（遷移先が詳細でなく新規登録。送るのが `#btnNew` で、戻る経路が `?back=1` の直接指定）。**Web Forms は、`#btnNew` のポストバックが入力欄の今の値（L）も送る**ので、サーバが「最後に実行した検索の条件」を使うことを見る。遷移先の画面は無い（404 は期待にしない） |

### 4.3 数

- **追加：E2E のメソッド 33・テストケース 35**（`OrdTfDetailScreenTests` が 29 メソッド・31 テストケース〔3 が 3 ケース〕、`OrdTfScreenTests` が 4 メソッド・4 テストケース〔30〜33〕）。既存の `OrdTfScreenTests`（46 メソッド・81 テストケース）と合わせて、E2E は 79 メソッド・116 テストケース。見込み。段 2 の報告で実数を書く。
- B層のテストの追加は無い（0 章）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| `EV-ORD-202`（編集への遷移）、編集ボタン（`#btnEdit`）を押したときの振る舞い | 範囲外。この回は活性（`EV-ORD-201` 手順 8）だけを確かめる（3） |
| `EV-ORD-108`・`204`・`205`、`SC-ORD-02` の B03〜B05、一覧の「操作」列（`SC-ORD-01-B04`） | 範囲外。置かない（一覧は 9 列のまま） |
| `SC-ORD-03` の画面そのもの | 範囲外。`EV-ORD-107` は URL への遷移と一覧状態の保持まで（31・33） |
| 遷移パラメータの受注 ID が無い・数値でないとき（`PRE-PARAM` の違反） | `DEC-ORD-21`：定めない（実装に任せ、テストの期待にしない）。画面の操作からは起こらない |
| 出荷済かつ版が古い受注の削除（`ERR-BIZ` と `ERR-CONFLICT` の先後） | `DEC-ORD-80`：定めない。23 は `ShippedDate` だけを設定し `RowVersion` を変えない（先後の違いが出ない） |
| 状況の判定で、同じ日で出荷日の時刻が要求納期より後のとき、時刻まで比べるか | `DEC-ORD-27`：日付の単位。B層のテストで確かめ済み（`OrdTfDetail_状況の判定`）。画面は `Status` の表示で、E2E で繰り返さない |
| 状況・納期遅延の画面の強調（`#status`） | 仕様は `SC-ORD-02-I02` に強調を求めていない（一覧の強調は `SC-ORD-01-I06` 列 9 の備考） |
| `ERR-DB`・`PRE-DB`・システム エラー・未ログインの挙動 | `DEC-CMN-07`：定めない。受注一覧の 5 章と同じ |
| `Back`（一覧への復帰）の二重送信の防止 | **決定のレポート 決定 2（GO・選択肢 1「外す」。決めた者：代行）。** `#btnBack` をリンクにするか、ポストバックのボタンにするか（`FxDoubleTransmissionCheck` が自ずとかかる）に依らず、ケースは作らない（ポストバックでも期待にしない）。復帰は状態を変えない遷移で、2 回開いても同じ一覧が出る。規約「画面共通」も戻るを遷移だけのボタンとする。対象の仕様の「一覧への復帰」は範囲を書いた側の誤りと判断された |
| 一覧の受注 ID の選択・新規登録の二重送信の防止 | 遷移だけで機能トランザクションを起動しない。見えない送信元のポストバックでも、フォームの `onSubmit`（`FxDoubleTransmissionCheck`）を外さない（1.2「壊さないこと」。実装の決定。ケースは作らない） |
| 確認ダイアログの「はい」の送信（`form.submit()`）の二重送信の防止・処理中ダイアログ | 擬似ダイアログは「はい」を押すと閉じる（`document.body.removeChild`）ので、続けて押せない。送信の処理（処理中ダイアログ）は OpenTouryo の配布物（`Fx_CallbackOfYesNoMessageDialog`）の動きで、この回の画面コードの責務でない。ケース 27 は止める対象を `#btnMain1` の押下に置く |
| 詳細の Enter（マスタのフォームの `defaultbutton="btnMain1"`＝削除）の扱い | 仕様（本文・決定記録・規約）に無い。実装の決定（7 章の 6）で、テストの期待にしない（仕様に無い期待値は書かない） |
| 削除の CSRF 対策（Web Forms は ViewState の MAC・イベントの検証） | 仕様（本文・決定記録）に無い。`QUALITY.md` 4 節のレビューの観点（Web のセキュリティ）で見る |
| 詳細・削除のトランザクションの分離レベル | 実装の決定（`ReadCommitted`）で、境界から観測できない |
| 検証エラー・復元の組み合わせ（ページ・並べ替えの全パターン） | 一覧状態の保持は受注一覧のページ切替・並べ替えのケースで確かめ済み。ここは遷移をまたぐ復元の代表（5 条件・ページ・並べ替え〔11〕、入力欄だけ変更〔13〕、検証エラー直後〔14〕、ページ消滅〔17〕）に絞る |
| 受注一覧の日付の入力が `type="date"` でない（規約「画面共通」） | ケース 1・3 の一覧は、作者判断（5 回目）で入れていない（13・10 回目の決定のレポートの判断。この回の範囲外） |

## 6. 仕様の決定（人に上げる）

**この文書で新しく人に上げる仕様の決定は無い。**

- ケース 1 の段 1 で上がった 2 件は、決定のレポートで GO になり、ケース 3 に次のように当てた。
  - **決定 1（`DEC-ORD-86`。新規登録へ行くときに保持する一覧状態＝最後に実行した検索の条件）**：ケース 33 を足した（4.2）。根拠は `DEC-ORD-86`（NorthwindDbSampleSpec@de77dfc。本文を読んだ）。
  - **決定 2（一覧への復帰を二重送信の防止の対象から外す）**：**`#btnBack` をリンクにするか、ポストバックのボタンにするかに依らず**、復帰の二重送信のケースを作らない（5 章）。決定のレポートに「ケース 3 も同じに当て、戻るの作り方に依らず、復帰の二重送信のケースは作らない（ポストバックで `FxDoubleTransmissionCheck` がかかっても期待にしない）」と書かれている。
- ほかに、仕様から決められず推測で補った所は無い（0〜5 章の期待はすべて、本文・決定記録・規約の ID に結んである）。次の 3 点は、決める必要があるか迷ったが、**実装の決定**と判断した（7 章）：
  1. 詳細へ URL を直接入力して行ったとき（10・9）に、保持された一覧状態が要る：`EV-ORD-102` 手順 5 が「検索の後に保持」と定めるので、検索のたびに保持する（1.1）。振る舞いが変わる決定ではなく、仕様の読み。
  2. 一覧への復帰の URL（`?back=1`）・新規登録の URL（`OrdTfEdit.aspx?mode=new`）の形：本文は遷移先の ID だけを定める。URL の形は仕様が定めない画面の id・URL（ケース 1 の `/OrdTf/Back`・`/OrdTf/Edit?mode=new` と同じ扱い）。
  3. Web Forms の確認ダイアログは、取り消し（「いいえ」）もフォームを送信する。「取り消された場合は何もしない」（`EV-ORD-203` 手順 1）は、受注・明細が残り、詳細のまま、メッセージが出ないこと、と読んだ（18）。

## 7. 実装の決定（人に上げない。段 3 の計画に書く）

1. **一覧状態の保持の場所**：Session。保持するのは「最後に実行した検索の条件・現在ページ・並べ替え列・方向」（一覧の ViewState の `P*` と同じ値。入力欄の今の値でない）。**実行した検索のたび**（検索・ページ移動・並べ替え・ページ番号の入力・初期表示）に書く（1.1）。`Web.config` の `sessionState` は StateServer なので、保持する型は直列化できること（`[Serializable]` の小さなクラスか、文字列の値の集まり）。`back=1` のときだけ使い、クエリなしで直接開いたときは使わない（`DEC-ORD-20`・`28`）。
2. **受注 ID の選択・新規登録の送り方**：見えない送信元（`btnSortGo` と同じ形。`ClientIDMode="Static"` の隠しボタンと `HiddenField`）か `#btnNew` のポストバックで、サーバが ViewState の `P*` を Session に書き（すでに検索のたびに書いてあるので、確認の意味）、UOC が返す URL（`FxScreenTransitionMode` = `off` なので URL。Redirect）で詳細・登録へ移る。**入力欄の Enter はマスタのフォームの `defaultbutton="btnMain1"`（検索）のまま**で、新規登録・受注 ID の選択に向かない。受注 ID のリンクの `href`・`onclick` は並べ替えの見出しのリンクと同じ書き方（`javascript:void(0)` と script）。
3. **一覧状態を持たずに復帰・`ERR-NOTFOUND` で戻る**：既定の一覧を表示する（`EV-ORD-101` 手順 3）。
4. **削除の送信**：`#btnMain1` の `UOC_footerScreen_btnMain1_Click` で `ShowYesNoMessageDialog` を呼び（確認を出す 1 回目のポストバック。DB は読まない）、`UOC_YesNoDialog_Yes_Click` で `OrdTfDelete` を呼ぶ（2 回目）。`UOC_YesNoDialog_No_Click` は何もしない。後処理は `void` で、一覧への遷移は `FxRedirect`（`ScreenTransitionMethod` = 2）を呼んで行う（`opentouryo-webforms-dialog`）。削除する受注 ID と `RowVersion` は ViewState で持つ（`EV-ORD-201` 手順 7。ダイアログの後処理は別のポストバックなので、ローカル変数に頼らない）。`ErrorFlag` の分けは P層で行い、`BusinessApplicationException` は `catch` しない。
5. **メッセージ**：`#messageArea` は受注一覧と同じ形（`div runat="server"` の `InnerHtml` に、1 件 1 行の `div`＋行ごとの class）。ViewState で持ち越される前の表示は、ハンドラの先頭で消してから足す（同じ文言は足さない。25・26 の「警告は 1 行」）。`ERR-NOTFOUND`・削除の完了を一覧へ運ぶ 1 回だけの値は Session に置く（読んだら消す）。警告は P層が `OrdTfDetailLine.MissingProduct` の行の有無から出す（B層の戻り値に警告の文は無い）。
6. **詳細の `defaultbutton`**：詳細は入力欄が無いが、マスタのフォームの `defaultbutton="btnMain1"` は削除になる。Enter で削除の確認が出ないよう、画面コード（`UOC_FormInit`・`UOC_FormInit_PostBack`）で、フォームの既定のボタンを外すことを検討する（`footerScreen.master` は変えない）。仕様に無いのでテストにしない（5 章）。
7. **`#btnEdit`・`#btnNew`・`#btnBack` の作り**：`btn` で始まる id は、サーバ コントロールなら `Click` が自動結線される（`FxPrefixOfButton`）。`#btnEdit` は押したときの振る舞いを作らない（結線される UOC が無いときの基底クラスの動きは、段 3 で確かめる。必要なら結線されない作りにする）。`#btnBack` はリンクかポストバックのボタンかを段 3 で決める（決定 2 により、どちらでもケースは同じ）。
8. **分離レベル**：読み取り・削除とも `ReadCommitted`（受注一覧と同じ。B層のテストの呼び出しと同じ）。
9. **ビューの検証**：`OrdTfDetail.aspx`・`OrdTf.aspx` はビルドで検証されない。段 2・4 で `aspnet_compiler` により事前に確かめる（新規の `.aspx`・`.aspx.cs`・`.aspx.designer.cs` には UTF-8 の BOM を付ける）。非 SDK の `WebForms_Sample.csproj` は、新しい `.aspx`・`.aspx.cs`・`.aspx.designer.cs` を `Content Include`・`Compile Include` で登録する（登録を忘れると、ビルドは通るが画面が出ない）。`.aspx.designer.cs` は手で追随する（受注一覧の前の回と同じ）。
10. **ファイル名**：`Aspx\OrdTf\OrdTfDetail.aspx(.cs, .designer.cs)`（新規）、`Aspx\OrdTf\OrdTf.aspx(.cs, .designer.cs)`（`#btnNew`・受注 ID のリンク・一覧状態の Session への保持・`back=1`）。新規の `.cs` にはファイルヘッダ（`opentouryo-comment-convention`）、既存の `.cs` は更新履歴の表に 1 行足す。

## 8. 段 2 の確かめ方（予定）

- **土台**（ビルドが通り、`/Aspx/OrdTf/OrdTfDetail.aspx` を開ける最小。要素なし）：`OrdTfDetail.aspx`（マスタ ページを使う、コンテンツがほぼ空のページ）と、`.aspx.cs`（`UOC_FormInit`・`UOC_FormInit_PostBack` を空に近く実装）・`.aspx.designer.cs`、`WebForms_Sample.csproj` への登録。一覧の `#btnNew`・受注 ID の `<a>`・Session への保持・`back=1` は**足さない**（id を付けるのは段 4。`opentouryo-test-e2e-web`）。新しい `.aspx` はビルドで検証されないので、`aspnet_compiler` で確かめる。
- **Red**：テストは `Expect` で落ちる（要素が無い・値が違う。`PlaywrightException: Locator expected to …`）。アプリが起動しない・ログインできない・`net::ERR_…` で落ちるのは Red でない。新しいクラス・メソッドのファイルヘッダを付ける。確認ダイアログを使うケース（18〜29）は、土台に `#btnMain1` が無いので、`AskDeleteAsync` の `Expect`（活性）で落ちる。
- **最初から通りうるケース**：なし（見込み。すべての新ケースが、土台に無い要素〔`#orderId`・`#btnNew`・受注 ID の `<a>` など〕を先に `Expect` で待つ）。**通ったケースがあれば段 2 の報告に書き、実装の該当箇所を 1 か所ずつ壊して失敗を確かめる**（`TESTING.md` 4）。
- **既存のケース**：土台を置いた後に、既存の 81 テストケースを全件流す（`WebForms_Sample.E2ETests`。2 章の結論〔変わらない〕の実測）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs`（新規）・`OrdTfScreenTests.cs`（4 ケースを足す）・`TestData.cs`（足す）。`MessageRows.cs`・`SubmitGuard.cs` は変えない。`WebForms_Sample.E2ETests.csproj` は SDK 形式（`Microsoft.NET.Sdk`）なので、新しい `.cs` の登録は要らない。
