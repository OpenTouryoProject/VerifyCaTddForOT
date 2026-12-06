﻿# テスト仕様：出荷ステータス更新ダイアログ・ケース 3（WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@348509b（ブランチ proxy/ord-management。決定記録 `LLD/Decisions` を含む）。本文 `HLD/Common.md`・`HLD/UI_FlowList.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md`・`LLD/TableSchema/Products.md` と、決定記録 `LLD/Decisions/Common.md`〔DEC-CMN-01〜15〕・`LLD/Decisions/Orders.md`〔DEC-ORD-01〜92〕を合わせて読んだ（`SC-ORD-04`・`EV-ORD-401`〜`404` を直接決めた決定記録は DEC-ORD-50〜63・77・79・85。洗い出しは 2 章）。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は根拠にしない。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT@e68375d。最後の変更は 01321ee）の「画面共通」（ダイアログのメインボタン・日付の入力・入力途中の値・同時に当たるメッセージ）・「WebForms」（確認ダイアログ `ShowYesNoMessageDialog`・子画面表示 `ShowModalScreen`・二重送信の防止 `FxDoubleTransmissionCheck`・共通メッセージ領域の class・`GridView`）、[cmn-testfirst.md](./cmn-testfirst.md)。スキル `opentouryo-webforms-dialog`・`opentouryo-test-e2e-web`・`opentouryo-layer-p-webforms-screen`・`-event`。
対象の仕様：[OrdTfShipCase13](./test3-testfirst-OrdTfShipCase13.md)（ケース 1・3 のうち**ケース 3 だけ**）。決定のレポート：[test3-testfirst-OrdTfShipCase13-decisions.md](./test3-testfirst-OrdTfShipCase13-decisions.md)（司令役が書く。決定 1〜3 はケース 1 の段で決まった）。
写し元（形の参考。**期待は仕様と規約から起こし、写したものは 1.1 の表で 1 件ずつ、ケース 3 の作りと突き合わせた**）：ケース 1 の[テスト仕様](./test3-testfirst-OrdTfShipCase13-mvc-tests.md)（SH-01〜SH-59）。ケース 3 の前の回の作り・補助：[登録・編集](./test3-testfirst-OrdTfEditCase13-webforms-tests.md)（YES/NO 擬似ダイアログ・日付の入力途中・二重送信）・[受注詳細](./test3-testfirst-OrdTfDetailCase13-webforms-tests.md)（削除の確認・一覧状態・メッセージを運ぶ入れ物）・[メッセージの重なり](./test3-testfirst-OrdTfMessagesCase13-webforms-tests.md)。**これらのテスト仕様は変えない**（承認済みの記録）。

対象：`SC-ORD-04`（`I01`〜`I08`、`B01`〜`B03`）、`EV-ORD-401`〜`404`、`EV-ORD-108`（一覧の `SC-ORD-01-B04` から）、`EV-ORD-205`（詳細の `SC-ORD-02-B03` から）。
範囲外：`SC-ORD-05`（帳票）とそこへの遷移（`EV-ORD-204`）、配送管理の出荷追跡画面（`SC-SHP-04`）、ケース 1・2、Windows Forms、`footerScreen.master`・共通の JS・CSS の変更、B層・SQL の変更。

> **仕様の決定は 6 章に 2 件で、どちらも答えが出た**（決定 A：ダイアログの形＝`ShowModalScreen` が開く別のウィンドウを F-5 のダイアログと読む〔決定のレポートの決定 4。GO：1。開き方はクリックの中で開く `GetScriptToShowModalScreen`〕。決定 B：出荷日が入力途中のまま取消を押して「いいえ」にしたとき、出荷日の直下に形式の違反を出す〔決定 5。GO：1。SH-61 を足した〕）。決めた者：代行。どちらも規約の適用で、決定記録は足していない（仕様の版は 348509b のまま）。
> ケース 1 で決まったことは同じ読みにした：出荷日が入力途中でも取消は止めない（決定 1。SH-59）、`DEC-ORD-91`（確定・取消の後の再読み込みで受注が消えていたら、一覧にエラーと完了の 2 行。SH-54）、`DEC-ORD-92`（詳細の分岐が詳細向けの情報行を絞らず一覧へ移す。2 章。**編集の E2E のケースは足さない**）。

## 0. 進め方の前提

- **B層・D層・SQL・`Shared\` は変えない**（`OrdTfBusiness` の `OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel`、`resource\Sql\` は作成済みで、net10.0・net48 の B層のテストが承認済み）。**B層のテストは足さない**（この回は変えないので流さない。段 4 の終わりに `git status` で変えていないことを確かめる）。足りないものが見つかったら、止まって報告する。
- **作るもの**：
  - E2E：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs`（**新規のクラス**。4 章）。既存の `OrdTfScreenTests.cs` の 1 か所を変える（3 章）。`TestData.cs` に 2 つ足す（下記）。
  - 実装（段 4。見込み）：`Aspx\OrdTf\OrdTfShip.aspx`・`.aspx.cs`・`.aspx.designer.cs`（新規。`footerScreen.master`。ダイアログの中身）、`Aspx\OrdTf\OrdTf.aspx`・`.cs`（操作列・行のボタン・ダイアログを閉じた後の処理）、`Aspx\OrdTf\OrdTfDetail.aspx`・`.cs`（`#btnShip`・閉じた後の処理・ERR-NOTFOUND の分岐〔DEC-ORD-91・92〕）、`WebForms_Sample.csproj` への登録、必要なら `Scripts\app\` に script。**`footerScreen.master`・`Scripts\touryo\common.js`・CSS・`app.config`・`Web.config`・親クラス 1・2 は変えない**。
- **設定（`WebForms_Sample\WebForms_Sample\app.config`・`Web.config` の実物を読んだ）**：
  - `FxDoubleTransmissionCheck` = `on`（app.config 41 行）：基底クラスがフォームの `onSubmit` に `return Fx_OnSubmit();` を付ける（規約「WebForms」）。送信すると処理中ダイアログ（`#AjaxProgressDialog`。2000 ms の後）が出る。
  - `FxScreenTransitionMode` = `off`（同 51 行）：**`FxScreenTransitionCheck` = `on`（53 行）は効かない**。UOC が返す文字列は URL。`ScreenTransitionMethod` = `2`（147 行。Redirect）なので、遷移するとアドレスが変わる。**この回は遷移の制御を使わない**（`SCDefinition.xml` は読まれない）。
  - `FxButtonhistoryMaxQueueLength` = `100`（45 行）、`FxYesNoMessageDialogPath` = `~/Aspx/FrameWork/myYesNoMessageDialog.aspx`（25 行。YES/NO の擬似ダイアログ。iframe で、`#AjaxYesNoPseudoDialog > #FxIFrame` の中に `#lblmessage`・`#btnYes`・`#btnNo`）、`FxPrefixOfButton` = `btn`（9 行。`btn` で始まる id のボタンは `Click` が `UOC_<id>_Click` に自動結線される。コントロールは `cc1:WebCustomButton`）。
  - **`FxDefaultBusinessDialogStyle` = `dialogWidth:640px;dialogHeight:480px;status:no;`（同 34 行）**：`ShowModalScreen(url)` が使う既定のスタイル（子画面の大きさ）。テストは大きさを確かめない。
  - `Web.config`：`sessionState` は `mode="StateServer"`（65 行。`tcpip=127.0.0.1:42424`。**Session に入れる値は直列化できること**）。`httpRuntime targetFramework="4.8"`（215 行。要求の検証は既定のまま。**`<` を含む入力は、何もしないと要求の検証で例外になる**。1.2）。
- **E2E のブラウザ・ログイン・待ち時間**は、ケース 3 の前の回のとおり（`AppHost`・`TestData`・`MessageRows`・`SubmitGuard`・`DateInput`・`QualityAttributes` は作成済み。IIS Express は空きポート。ログインは `/Aspx/start/login.aspx`。日付は 2198 年。`Expect` は 5 秒〔ダイアログの開閉を待つところは 10 秒。親の再読み込みは、新しい画面への替わりを 15 秒まで待ち、その後の Expect は既定〕、ナビゲーションは 60 秒。操作の前に `Expect` で要素を待つ）。**新しいプロジェクトは作らない**。
- **`TestData` に足すのは 2 つだけ**（`MVC_Sample.E2ETests\TestData.cs` と同じ中身。`WebForms_Sample.E2ETests\TestData.cs` に無いことを、2 つのファイルの差分で確かめた）：`UnshipOrder(orderId)`（他の利用者の出荷取消を模す。`ShippedDate = NULL`・`RowVersion + 1`・その受注の明細の数量だけ `Products.UnitsInStock` を戻す〔テストが作った商品だけ〕。SH-58）と、`NewCustomer` の任意の引数 `companyName`（既定は今の「Tf＋目印＋GUID 8 桁」。SH-18）。既存の呼び出しは変わらない。この回の準備に要るほかのもの（`NewCustomer`・`NewShipper`・`NewProduct(unitsInStock:)`・`NewOrder`・`NewDetail`・`NewOrdersSequence`・`GetOrder`・`GetUnitsInStock`・`SetUnitsInStock`・`BumpOrder`・`ShipOrder`・`DeleteOrder`・`DeleteProduct`・`CountOrders`・`CleanUp`）は既にある（確かめた）。後片付けは落ちても行う（`TearDown` の `CleanUp`。商品は明細・受注より後に消す）。
- **データを書き換えるテスト**は、**テストが作った顧客・受注・明細・配送業者・商品だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は比べない）と終わりが違えば止まって報告。**段 1 は流さない**（この文書を書く前後の値：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`）。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）。本文に文言があるものだけを期待にし、文言が無いもの（項目単位の検証）は「空でない」「`text-danger`」だけ確かめる（`DEC-ORD-56`）。
- **段 1 で、ダイアログの作りを確かめた**（スキル `opentouryo-webforms-dialog`・フレームワークの実物 `BaseController.ShowModalScreen`・`common.js` の `Fx_ShowModalScreen`〔`TimeLag4BusinessPseudoModelDialog` = 300〕、**およびサンプルの `WebForm0.aspx` の「画面１（dialog）」ボタン〔`btnButton22`〕を実際に開いて Playwright で確かめた**）：
  1. **`ShowModalScreen` は、現在のブラウザでは `window.open` で別のウィンドウ（ポップアップ）を開く**。子画面の URL に `ParentScreenGUID`・`BrowserWindowGUID` が付く。Playwright では `page.RunAndWaitForPopupAsync(…)` で子画面の `IPage`（同じブラウザ コンテキスト。Cookie・Session を共有する）が得られ、`context.Pages` が 2 件になる。
  2. **開いている間、親画面はマスク（`.dialog-mask`）で覆われ**（1 件）、親の URL は変わらず、親の要素は残る。
  3. **子画面が閉じると、親は約 300 ms ごとに `window.closed` を見て、閉じたら親のフォームを `SubmitFlag = 4` で送信し、`UOC_ModalDialog_End` が呼ばれる**（確かめた：子画面を閉じた後、親の POST が 1 件、マスクが消えた）。**子画面を閉じる経路が何であれ（`CloseModalScreen`・ウィンドウの ×・`window.close()`）、親は同じ後処理に入る**。
  4. 子画面を開く作りは 2 つある（スキル `opentouryo-webforms-dialog`、`common.js` 922〜975 行）：(a) サーバ側の処理の中の `ShowModalScreen` ＝ポストバックの後、ページの読み込みで走る `window.open`（**ブラウザのポップアップ ブロックに止められうる**）、(b) `GetScriptToShowModalScreen`（`OnClientClick`）＝クリックの中で開く。**決定 4（決定のレポート）で (b) にする**（(a) は、利用者のブラウザのポップアップ ブロックに止められうるので使わない）。(b) で後処理 `UOC_ModalDialog_End` や一覧の各行のボタンが作れないと分かったら、計画の段で上げる。テストが見るのは、ボタンを押すと子画面が開くことだけ（開き方そのものは契約にしない）。**Playwright の Chromium はポップアップ ブロックを再現しない**ので、E2E ではブロックの下で開くかは確かめられない（5 章）。
  - これは F-5 の「ダイアログは元画面の上に重ねて表示し、閉じたときは元画面へ戻って一覧を再読み込みする」と、**『重ねる』の作りが違う**（別のウィンドウ＋親のマスク。元画面の中に重ねるのではない）。**仕様の決定 A（6 章）に上げた**。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

ケース 1 の契約（[ケース 1 のテスト仕様](./test3-testfirst-OrdTfShipCase13-mvc-tests.md) 1.2〜1.5）を、Web Forms の作りに合わせて書き直した。**ダイアログの取得・確定・取消・閉じるのコード上の名前は固定しない**（画面の操作だけで確かめる）。

### 1.1 写し元（ケース 1）との突き合わせ

| 写し元の項目 | ケース 3 での扱い | 理由 |
| --- | --- | --- |
| ダイアログは元画面の上に重ねる（`#shipDialog`。部分ビューを差し込む） | **別のウィンドウ（`ShowModalScreen`。ポップアップ）の子画面 `OrdTfShip.aspx`**。ダイアログ ＝ ポップアップの `IPage`。「開いている」＝ `context.Pages` が 2 件で、子画面の `#shipOrderId` が見える。「閉じた」＝ 子画面の `IsClosed`。元画面の要素が残る・URL が変わらない・親がマスクで覆われる、を確かめる | 規約「WebForms」（子画面表示は `ShowModalScreen`）。**決定 A の推奨に依る** |
| 部品の id `#shipDialog`・`#shipMessage`・`#shipMain1`〜`#shipMain5` | `#shipDialog` は無し。**共通メッセージ領域は子画面の `#messageArea`**（`footerScreen.master` には無く、各ページが置く〔`OrdTf.aspx` 15 行・`OrdTfDetail.aspx` 14 行・`OrdTfEdit.aspx` 21 行〕ので、**子画面の `.aspx` に、ほかの OrdTf の画面と同じく `#messageArea`（`ClientIDMode="Static"`）を置く**。規約「画面共通」・「WebForms」の class）。**メインボタンは子画面の `#btnMain1`〜`#btnMain5`**（マスタの `#footer-buttons`）。閉じるは `#btnShipClose`（`#footer-buttons` の外） | 規約「画面共通」（ダイアログも画面。メインボタンはダイアログのフッタ部に 5 つ、閉じるは含めない）。子画面はマスタの別のページなので、マスタのボタンの id をそのまま使う（親と子は別のウィンドウなので id は重ならない） |
| 取消の確認は `window.confirm` | **YES/NO 擬似ダイアログ（`ShowYesNoMessageDialog`。子画面の中の iframe）**。確認を出すのは `#btnMain2` の**ポストバック 1 回目**（DB は読まない・書かない）で、「はい」の後処理が 2 回目のポストバック（`UOC_YesNoDialog_Yes_Click`）として取消を実行する | 規約「WebForms」（確認ダイアログは `ShowYesNoMessageDialog`）、スキル `opentouryo-webforms-dialog`。ケース 3 の削除（OrdTfDetail）と同じ型。**規約の適用で、仕様の決定ではない** |
| 確定・取消は Ajax の POST に固定。二重送信は `DEC-ORD-85` | **フォームの送信（ポストバック）**。二重送信の防止は `FxDoubleTransmissionCheck`（`Fx_OnSubmit`。送信中の 2 回目は止める。送信すると処理中ダイアログ）。`DEC-ORD-85` の読みは、**同じ型の期待（送信が 1 件・在庫と出荷日が 1 回分・1 回目の結果だけが見える）** | `DEC-ORD-85` の表題は Ajax だが、Web Forms は Ajax にしない（`HLD` の決定ではなく、規約「WebForms」の二重送信の防止が当たる。OrdTfDetail の削除と同じ読み） |
| 出荷日 `<input type="date">`（値 `yyyy-MM-dd`） | 同じ。**`TextBox` の `TextMode="Date"`**（規約「画面共通」）。値の形は `yyyy-MM-dd` | 規約「画面共通」 |
| 日付の入力途中で止める（`SH-28`・`SH-29`・`SH-51`・`SH-56`） | 同じ。**止めるのは `#btnMain1` の押下（確定）だけ**。`#btnMain2`（取消）・確認の「はい」・`#btnShipClose` は止めない（決定 1）。**画面の script の検査は `Fx_OnSubmit` の前**（先に呼ぶと送信済みの印と処理中ダイアログが残る） | 規約「画面共通」・決定 1。OrdTfEditCase13 の C-45〜C-48 と同じ型 |
| 完了メッセージを `TempData` で一覧・詳細へ運ぶ | **一覧：`OrdTfListState.PutMessage(InfoKey, …)`、詳細：`OrdTfDetailNotice.Put(false, …)`**（Session の「一度だけ取り出す」値。作成済みの入れ物）。**作りは固定しない**（画面の結果だけを見る）。**詳細の ERR-NOTFOUND の分岐は、今は取り出した情報行を捨てる**ので、段 4 で一覧へ移す（`DEC-ORD-91`・`92`。SH-54） | DEC-ORD-91・92・28・52 |
| 親の再読み込み（確定・取消・閉じるの後） | **子画面が閉じると親がフォームを送信し（`UOC_ModalDialog_End`）、親は一覧状態の一覧（`OrdTf.aspx?back=1`）か詳細（`OrdTfDetail.aspx?id=`）へ Redirect する**（GET。1.2）。親の再読み込みは、**子画面の POST を再送しない** | `SubmitFlag = 4` の仕組み（0 章の 3）。F-5・`EV-ORD-108` 手順 2・`EV-ORD-205` 手順 2 |
| 元画面の URL が変わらない・元画面の要素が残る（SH-04・SH-06） | **開いている間、親の URL が変わらず要素が残り、親が `.dialog-mask` で覆われる**。閉じた後は Redirect で URL が（一覧：`OrdTf.aspx?back=1`、詳細：同じ詳細）になることがある（URL は期待にしない） | 0 章の 2・3 |
| `ERR-NOTFOUND` は「ダイアログを閉じ、一覧へ戻りエラー」 | **子画面が閉じ、親が一覧へ移りエラー**。親は存在確認をせず、子画面を開く（子画面の初期処理 `OrdTfShipInit` が `ERR-NOTFOUND` を知り、子画面が自分を閉じる）。**テストは、子画面が開いたかに頼らず**（開く前に閉じる作りもありうる）、**親の画面の結果と「子画面が残っていない」だけを確かめる** | DEC-ORD-52・28。実装に幅を持たせる |
| 一覧の `操作` 列を足す前の 9 列の期待 | **変える（期待値の変更）**（3 章） | `SC-ORD-01-I06`・`B04` |
| 画面の出力のエンコード（`SH-18`） | 同じ。**Web Forms は `Label` の `Text` がエンコードされない**ので、顧客名・DB の文字列・エラーの文は、エンコードして出す。**`<` を含む入力は要求の検証で止まらずに受け取る**（`ValidateRequest="false"` を子画面のページの指令に付ける。`Web.config` は変えない。OrdTfEdit と同じ） | 対象の仕様「画面の出力」。OrdTfEditCase13 の C-72 と同じ型 |
| 二重送信の確かめ（`SH-52`・`SH-53`） | **子画面で**、`SubmitGuard`（`HoldAndCountPostsAsync`・`ClickTwiceWhileSendingAsync`）を**子画面の `IPage` に**使う（route は `IPage` ごと） | `references/submit-guard.md`。OrdTfDetail の削除（27・28）と同じ型 |
| 処理中ダイアログ（ケース 1 は Ajax に固定したので無し） | **足す**（`SH-60`：確定を押すと処理中ダイアログが出る） | 規約「WebForms」（送信を止めないときは送信の処理を呼ぶ）。OrdTfEdit C-49・OrdTfDetail 28 と同じ型 |
| ダイアログを閉じる経路は B03 だけ（背景・Esc を無効に） | **子画面のウィンドウの ×・Alt+F4 で閉じる経路は、フレームワークが親の後処理（再読み込み）に入れる**（0 章の 3）。**テストは固定しない**（5 章） | 仕様の経路は B03 だけ。ほかの経路の振る舞いは本文に無い |

### 1.2 P層（Web Forms）の動き

| 対象 | 指定 |
| --- | --- |
| 一覧の出荷更新（`SC-ORD-01-B04`） | 各行の「操作」列（10 列目。`td` の 10 番目）の `<button type="button" class="btn-ship">`。表示名「出荷更新」。**`ShippedDate` が NULL でない行は「出荷変更」**（DEC-ORD-50）。常時活性。**`type="button"`**（フォームを送信しない）。押すと子画面が開く。**開き方は、クリックの中で開く `GetScriptToShowModalScreen`（`OnClientClick`）にする**（決定 4。0 章の 4。テストは固定せず、押すと開くことだけを見る。作れないと分かったら計画の段で上げる）。**閉じる・開くとき、親のメッセージ・一覧状態・並べ替えを壊さない** |
| 詳細の出荷更新（`SC-ORD-02-B03`） | `cc1:WebCustomButton` の `#btnShip`（キャプション「出荷更新」。画面上部＝`#detailList` より前。`#contents` の中で `#footer-buttons` の外。常時活性。開き方はクリックの中で開く（`OnClientClick`）。子画面を開いた後に親がポストバックしないように作るかは計画で決める。子画面が閉じたのを見張る処理〔`Fx_SetWatcherOfBusinessModalScreen`〕が切れるおそれがある）。押すと子画面が開く（`EV-ORD-205`。開き方は一覧の `btn-ship` と同じ＝クリックの中で開く）。**照会モードの `#contents` の入力欄の確かめ**（hidden・submit・button の `input` を除く `input`・`select`・`textarea` が 0）は変えない（`#btnShip` は submit の `input`） |
| 子画面（`SC-ORD-04`） | `/Aspx/OrdTf/OrdTfShip.aspx?id=<受注 ID>`（ほかに `ShowModalScreen` が付けるクエリ文字列）。`footerScreen.master`。**子画面の開き方・受注 ID の渡し方（クエリか Session か）は実装の決定**。**閉じる経路は B03（`#btnShipClose`）を仕様の経路とする** |
| 確認（取消の） | **YES/NO 擬似ダイアログ**。確認を出す送信（`#btnMain2` の 1 回目）は**DB を読まず書かない**（確認の後の「はい」で初めて取消を実行し、`ERR-CONFLICT`・`ERR-NOTFOUND` を判定する）。メッセージは `MsgCancelConfirm`。「いいえ」は何もしない（子画面に留まる）。**出荷の確定・情報更新には確認を出さない**。**閉じる（B03）にも出さない** |
| 確定・取消の成功 | 子画面が閉じ（`CloseModalScreen` か `window.close()`）、親が再読み込みされる（一覧は `OrdTfListState` の条件・ページ・並べ替えで再検索〔DEC-ORD-51〕、詳細は `EV-ORD-201`）。親の `#messageArea` に完了メッセージ（情報 `text-info`。DEC-ORD-55）。**親の終わりの処理は Redirect（GET）で終える**（親の再読み込みで親の送信が再送されない・子画面の POST は再送されない。SH-20・SH-40） |
| 閉じる（`EV-ORD-404`） | `#btnShipClose`：子画面が閉じ、親が、変更がなくても再読み込みされる。DB は更新しない。`#messageArea`（親）は空。**確認を出さない。入力途中の日付があっても止めない**。実装はサーバのポストバックでも `window.close()` でもよい（日付の検査の対象にしない。ポストバックで閉じるなら `FxDoubleTransmissionCheck` が on なので `Fx_OnSubmit` は通ってよい） |
| 検証の違反（`ERR-VALIDATION`） | 子画面に留まり（ポストバックの描き直し）、入力値を保持し、項目の直下に違反を出す（DEC-CMN-05。出荷日の受注日以前も項目の直下：DEC-ORD-57）。**項目単位は子画面の `#messageArea` に出さない** |
| 業務エラー・競合・消された | 在庫不足（`ERR-BIZ`）は子画面に留まり入力値を保持し、子画面の `#messageArea` にエラー（DEC-ORD-54）。`ERR-CONFLICT` は子画面に留まり DB の最新で再表示（入力は捨てる。モード・ボタン・内訳も最新。DEC-ORD-53）。`ERR-NOTFOUND` は子画面が閉じ、保持された一覧状態の一覧へ戻りエラー（DEC-ORD-52・28）。**詳細から開いて確定・取消が成功した後の再読み込みで消えていたら、一覧にエラーと完了の 2 行**（DEC-ORD-91。詳細の ERR-NOTFOUND の分岐は、取り出した情報行も一覧へ移す。**編集の保存の後も同じ**：DEC-ORD-92。ケースは足さない） |
| 送信 | **フォームのポストバック**（`FxDoubleTransmissionCheck` が `onSubmit` に `Fx_OnSubmit` を付ける）。送信中の 2 回目は止める。**出荷日の入力途中の値は、画面の script が `#btnMain1` の送信を止める**（`Fx_OnSubmit` を呼ばずに止める）。取消（`#btnMain2`）と確認の「はい」は止めない。**「表示時点の出荷済／未出荷の別」と `RowVersion` を子画面が保持する方法（ViewState か Session か）は計画で決める**（どちらでも、B層は DB の `Orders` の行で業務の検証をする。DEC-ORD-60。**Session に入れる値は直列化できること**） |
| 要求の検証 | `<` を含む入力（送料）を、要求の検証で止めずに受け取る（`ValidateRequest="false"`。子画面の `.aspx` の指令）。出力は必ずエンコードする（1.1） |

### 1.3 子画面の id・class（E2E が決める。段 4 の実装が付ける。`ClientIDMode="Static"`）

| 対象 | 指定 |
| --- | --- |
| 表示項目（I01〜I04） | `#shipOrderId`・`#shipCustomerName`・`#shipStatus`・`#shipRequiredDate`（テキスト。日付は `yyyy/MM/dd`、NULL は空） |
| 入力（I05〜I07） | `TextBox` の `#shipShippedDate`（`TextMode="Date"`。値は `yyyy-MM-dd`）・`DropDownList` の `#shipShipVia`（先頭に value が空の空白の選択肢。会社名の昇順。option の value は `ShipperID`）・`TextBox` の `#shipFreight`（**`type="number"` にしない**：不正値〔`abc`〕を入れて違反を確かめるため）。表示名は `<label for>`（`asp:Label` の `AssociatedControlID`）。必須の表示名の末尾は「＊」 |
| 項目の直下のエラー | `#shipShippedDateError`・`#shipShipViaError`・`#shipFreightError`（違反が無いときは空。違反のときは class に `text-danger`） |
| 在庫引落の内訳（I08） | `GridView` の `<table id="shipStockList">`（**見出しは `thead`**〔一覧 `#orderList` と同じ。`tbody tr` がデータの行だけになる〕）。行の中：`.ship-product`・`.ship-qty`・`.ship-stock`（テキスト。在庫が NULL・商品マスタに無いは空）。**在庫が足りない行（`Quantity > UnitsInStock`）の `tr` は class に `table-danger`**。出荷済のときは表示しない（`ToBeHiddenAsync`。DOM に無いのでもよい） |
| 共通メッセージ領域 | `#messageArea`（子画面の `.aspx` が置く。ほかの OrdTf の画面と同じ。`ClientIDMode="Static"`。1 件 1 行。エラーは `text-danger`、情報は `text-info`、領域自身は種類の class を持たない）。子画面に留まったときのエラーだけがここに出る（完了メッセージは親の `#messageArea`）。**親と子で `#messageArea` は別のページの別の要素**（テストは `page` と `dlg` で分ける） |
| ボタン | `#btnMain1`（B01。キャプション：未出荷は「出荷確定」、出荷済は「出荷情報を更新」。**常に活性**〔`EV-ORD-401` 手順 6-3〕）・`#btnMain2`（B02。キャプション「出荷取消」。出荷済のとき活性、未出荷は非活性）・`#btnMain3`〜`#btnMain5`（常に非活性。キャプションは既定の「－」）。**5 つとも常に見える**。B03 は別に `#btnShipClose`（キャプション「閉じる」。常時活性。メインボタンに含めない）。6 つとも子画面の下部。親のフッタ（`#footer-buttons`）の `#btnMain1`〜`#btnMain5` は、子画面が開いている間も変えない |

### 1.4 一覧・詳細への追加

- 一覧：`#orderList thead th` の 10 番目に「操作」（並べ替えない。`button`・`a`・`input` を持たない）。各行の 10 番目の `td` に `button.btn-ship`。
- 詳細：`#contents` の中に `#btnShip`（`#footer-buttons` の外。`#detailList` より前）。

### 1.5 テストの共通の部品（`OrdTfShipScreenTests` の private）

- 親（`page`）：`Loc`・`ListRows`（`#orderList tbody tr`）・`ListCell(row, col)`・`RowOf(orderId)`（受注 ID のリンク `td:first-child a:text-is('<id>')` を持つ行）・`ListSearchAsync(customerId)`（`/Aspx/OrdTf/OrdTf.aspx` を開き、`#CustomerID` で選び、`#btnMain1`）・`OpenDetailAsync(orderId)`（`/Aspx/OrdTf/OrdTfDetail.aspx?id=`）・`ExpectListMessageAsync(orderId, 末尾, 種類)`・`ExpectBeforeAsync(first, second)`（`OrdTfDetailScreenTests` の同名を写す）・`ClickOrderIdAsync`（`OrdTfDetailScreenTests` の同名を写す）。
- **子画面（`dlg`。`IPage`）**：`OpenRowDialogAsync(orderId)`（その行の `button.btn-ship` を、`page.RunAndWaitForPopupAsync` の中で押し、子画面の `WaitForLoadStateAsync` の後、`#shipOrderId` が見えるのを待って `dlg` を返す。**押す前に `Expect(button).ToBeEnabledAsync`**）・`OpenFromDetailAsync()`（`#btnShip` を同じに押す）・`StockRows(dlg)`（`#shipStockList tbody tr`）・`StockRowOf(dlg, 商品名)`・`SelectAsync(dlg, …)`・`SetAsync(dlg, …)`（`FillAsync` の後に `BlurAsync`）・`FillShipAsync(dlg, date, shipVia, freight)`（null は変えない。**日付は `yyyy-MM-dd`**）・`ClickAsync(dlg, selector)`（`Expect(..).ToBeEnabledAsync` の後に押す）・`NumRe(decimal)`（`12.5` と `12.50` のどちらでもよい）。
- **開閉の部品**：`ExpectDialogClosedAsync(dlg)`（`dlg.IsClosed` が真になるまで、最大 10 秒、50 ms ごとに確かめる。固定の待ちにしない。真にならなければ失敗）・`ExpectNoDialogAsync()`（`context.Pages` が親の 1 件だけになるまで、最大 10 秒。SH-16・SH-17・SH-33・SH-44 用）・`CloseDialogAsync(dlg)`（`#btnShipClose` を押す。**押した瞬間にウィンドウが閉じるので、`PlaywrightException` のうち `dlg.IsClosed` が真のものは無視する**）。
- **YES/NO 擬似ダイアログ（子画面の中）**：`ConfirmFrame(dlg)` ＝ `dlg.FrameLocator("#AjaxYesNoPseudoDialog > #FxIFrame")`。`AskCancelAsync(dlg)`（`#btnMain2` を押し、**POST の応答を待ち**〔`RunAndWaitForResponseAsync`〕、`#AjaxYesNoPseudoDialog` が見えるのを待ち、`#lblmessage` が `MsgCancelConfirm` であること）。`AnswerAsync(dlg, yes)`：**「はい」は押して、子画面が閉じるのを待つ**（`ExpectDialogClosedAsync`。成功すれば閉じる）、**ただし、子画面に留まる結果（`ERR-CONFLICT`・在庫不足）の SH-43・SH-58 は、POST の応答を待つ**（`yes: stay` の別の部品 `AnswerAndStayAsync`）。「いいえ」は押して、POST の応答と NetworkIdle を待つ。
- **親の再読み込みを待つ**：子画面が閉じた後は、親の `Expect` を `Timeout = 10000` にする（親は 300 ms ごとに見て送信する）。
- 文言の定数：`MsgNotFound`・`MsgConflict`・`MsgShort`（「在庫が不足しています：」）・`MsgCancelConfirm`（「出荷を取り消し、在庫を戻します。よろしいですか？」）・`MsgBeforeOrder`（「出荷日は受注日以降を指定してください。」）・`MsgNone`（「該当するデータがありません。」）・`MsgMissing`（「商品マスタに無い商品の明細があります。」）。
- **`Es`（E2E の共通の受注）**：顧客 K、配送業者 S0（`mark: 'A'`）・S1（`'B'`）、商品 P1（在庫 10）・P2（在庫 5。`mark: 'A'`・`'B'`）。受注 o：K・受注日 `2198/03/01`・要求納期 `2198/12/31`・未出荷・配送業者 S0・送料 `12.50`・Ship* に値。明細：P1（単価 `10.00`・割引 0・数量 3）、P2（`10.00`・0・数量 2）。小計 `50.00`、合計 `62.50`。`Es 不足`：P2 の在庫が 1。`Es 出荷済`：出荷日 `2198/04/05`・送料 `7.25`・P1 在庫 7・P2 在庫 3。
- 「一覧を開く」＝`ListSearchAsync(K)`。「ダイアログを開く」＝一覧の o の行の `button.btn-ship`、または詳細の `#btnShip` を押し、子画面が開いて `#shipOrderId` が見えるのを待つ。「**ダイアログが閉じる**」＝`ExpectDialogClosedAsync(dlg)` の後、**親の再読み込みの結果を待つ**。

## 2. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜92）・`Common.md`（DEC-CMN-01〜15）を 1 件ずつ見た。**規約を当てるケースで、同じ規約に触れる逆の向きの決定記録**（重なりを「定めない」とした DEC-ORD-44・82 (a)・(c)、検証エラーの文言を「定めない」とした DEC-ORD-30・56、ダイアログの種類を決めた DEC-ORD-33）も洗い出した。ケース 1 の洗い出し（[ケース 1 の 2 章](./test3-testfirst-OrdTfShipCase13-mvc-tests.md)）を、ケース 3 の作りに照らして 1 件ずつ当て直した。

| 決定 | 内容（要点） | ケース 3 |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま。本文に文言が無いものは期待にしない | 全ケース（0 章） |
| DEC-CMN-02 | 明細が無い受注の小計は 0 | SH-35 |
| DEC-CMN-05 | 項目単位の違反は項目の直下だけ | SH-23〜SH-29・SH-56 |
| DEC-CMN-10 | 同時に当たるメッセージを両方出す（規約の根拠）。「定めない」の DEC-ORD-44・82 (a)・(c) の重なりも規約が決める | SH-36・SH-37 |
| DEC-CMN-14 | 入力途中の値で違反が出た後、次の操作の後のその日付欄の値は定めない | SH-28（送信しないので入力途中のまま。次の操作の後の値は期待にしない）・SH-51（閉じて開き直すと初期値） |
| DEC-ORD-01 | 送料が空なら 0 で保存 | B層。E2E は作らない |
| DEC-ORD-04・19・23 | 一覧状態の保持（最後に実行した検索の条件・ページ・保持したページが無くなっていたら最終ページ） | SH-35・SH-48・SH-49 |
| DEC-ORD-16 | 並べ替え列の `aria-sort` | SH-48 |
| DEC-ORD-17 | 0 件の知らせ | SH-36 |
| DEC-ORD-22・35 | 削除・保存の完了は情報 | SH-42・SH-47（削除の完了） |
| DEC-ORD-24・73・75・77 | 商品マスタに無い明細は内訳に出す（「（商品マスタに無い：ID n）」・在庫は空・強調しない・商品名のある明細の後に `ProductID` の昇順）。確定できる | SH-15・SH-37 |
| DEC-ORD-27 | 状況の判定は日付の単位 | B層・SH-07・SH-10・SH-11（状況の文言だけ） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | SH-17・SH-54・SH-55 |
| DEC-ORD-50 | 一覧のボタンは `ShippedDate` が NULL でない行で「出荷変更」 | SH-02・SH-19・SH-38 |
| DEC-ORD-51 | ダイアログを閉じた後の一覧の再検索は保持された一覧状態 | SH-19・SH-35・SH-48・SH-49 |
| DEC-ORD-52 | `ERR-NOTFOUND` はダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラー | SH-16・SH-17・SH-33・SH-44・SH-54・SH-55 |
| DEC-ORD-53 | `ERR-CONFLICT` はダイアログに留まり最新で再表示 | SH-31・SH-32・SH-43・SH-58 |
| DEC-ORD-54 | 在庫不足はダイアログに留まり入力値を保持 | SH-30 |
| DEC-ORD-55 | 完了メッセージは情報 | SH-19・SH-21・SH-38・SH-41 ほか |
| DEC-ORD-56 | 項目単位の文言は定めない。日付の形式・空白だけは B層 | SH-23・SH-24・SH-56（空でない・`text-danger`） |
| DEC-ORD-57 | 出荷日が受注日より前は出荷日の直下だけ | SH-25 |
| DEC-ORD-58 | 未来の出荷日も受け付ける | B層。上端 `9999-12-31` は SH-57 |
| DEC-ORD-59 | 在庫の更新で `Products.RowVersion` も +1 | B層 |
| DEC-ORD-60 | 表示時点の別を使わず DB を正とする | B層。SH-32・SH-58（画面の側） |
| DEC-ORD-61・62・63 | 複数の不足の区切り・在庫 NULL・受注日 NULL は定めない | 作らない（5 章） |
| DEC-ORD-78 | 出荷済の受注は削除できない（詳細の `#btnMain1` が非活性） | SH-22・SH-42・SH-46・SH-47 |
| DEC-ORD-79 | 出荷ダイアログに商品マスタに無い明細の警告を出すかは定めない | SH-15（`#messageArea`〔子画面〕は期待にしない） |
| DEC-ORD-85 | 確定・取消（Ajax）の送信中の 2 回目を送らない | SH-52・SH-53（Web Forms は `FxDoubleTransmissionCheck`。1.1） |
| DEC-ORD-91 | 確定・取消が成功した後、**詳細から開いたとき**の再読み込みで受注が消えていたら、一覧に `ERR-NOTFOUND` のエラーと完了の情報の 2 行を出す（一覧から開いたときは一覧に留まる） | SH-54（詳細から開く。エラー → 情報の 2 行）。**WF の詳細は今、ERR-NOTFOUND で取り出した情報行を捨てる**（`OrdTfDetail.aspx.cs` の `UOC_FormInit`）ので、段 4 で移す |
| DEC-ORD-92 | 編集（登録）の保存が成功した後、受注詳細の表示で受注が消えていたときも、戻った一覧に `ERR-NOTFOUND` のエラーと保存の完了の 2 行を出す | **当たる。ただし編集の保存の流れで、この回の範囲（出荷）の外なので、編集の E2E のケースは足さない**（次の回の候補）。**詳細の ERR-NOTFOUND の分岐を、詳細向けの情報行を絞らず一覧へ移す作りにするので、満たす**（段 4。SH-54 が確かめるのは出荷の経路） |
| DEC-ORD-30・33・43・44・82・83・84・87〜90 | 登録・編集の決定 | 当たらない（出荷ダイアログに該当する項目・画面が無い）。重なりの「定めない」は DEC-CMN-10 の行のとおり規約が決める |
| DEC-ORD-02・03・05〜15・18・20・21・25・26・29・31・32・34・36〜42・45〜49・64〜72・74・76・80・81・86 | 一覧の検索・ページ・並べ替えの細部、詳細の表示の丸め・住所、編集の保存、帳票、削除の ERR-BIZ など | 当たらない（DEC-ORD-21 の `PRE-PARAM` は 5 章）。DEC-ORD-49 の考え方は DEC-ORD-60 として B層で確かめ済み |
| DEC-CMN-03・04・06〜09・11〜13・15 | 送料 NULL の合計・関連チェックの表示先・ERR-DB・ページ番号・一覧の検索の重なり | 当たらない（DEC-CMN-07〔ERR-DB〕は 5 章） |

## 3. 期待値の変更（既存のケースの期待を変えるもの）

**1 件ある**。受注一覧の E2E `初期表示_一覧とページ情報`（`WebForms_Sample.E2ETests\OrdTfScreenTests.cs` の 168〜186 行。`#orderList thead th` の期待〔182〜185 行〕が 9 個の見出し「受注 ID」〜「状況」）。`SC-ORD-01-I06` の 10 列目「操作」（`SC-ORD-01-B04`）が足されるので、**期待の配列の末尾に `"操作"` を足す**（今あるケースの期待を変える変更で、期待値の変更に当たる）。変わったのは仕様ではなく**作る範囲**：前の回（[受注一覧（ケース 3）](./test3-testfirst-OrdTf-webforms-tests.md)）は範囲外の「操作」列を置かないとし、この回の範囲の文書 `test3-testfirst-OrdTfShipCase13.md`「作る範囲」が `SC-ORD-01` に `B04` を足す。ケース 1 の同じ変更（`OrdTfShipCase13-mvc-tests.md` 3 章）と、ケース 2 の OrdTfShip の回の同じ直しと同じ。

- コミットのトレーラー（案）：`Expectation-Change: SC-ORD-01 の 10 列目「操作」（SC-ORD-01-I06・B04。範囲の変更：test3-testfirst-OrdTfShipCase13.md「作る範囲」。前の回の範囲外の記述を置き換える。NorthwindDbSampleSpec@348509b）`。突き合わせ役（`opentouryo-expectation-reviewer`）に通す。
- **変えない既存のテスト**（確かめた）：`OrdTfDetailScreenTests` の照会モードの確かめ（`#contents` の入力欄が 0。`#btnShip` は submit の `input` で除かれる）。同じクラスの明細一覧の `th`・`td` の確かめ（`#detailList`。`#btnShip` は外）。`OrdTfScreenTests` の並べ替えの確かめ（896〜899 行：`ths.Nth(i)`〔i < 7〕が 1 つずつ、`Nth(7)`・`Nth(8)` が button・a・input を持たない。10 番目は `SH-01` が確かめる）。`詳細_メインボタンと編集の活性`（`#btnEdit`・`#btnBack`）。`OrdTfEditScreenTests` の `ListCell`（一覧の `td` の列は 9 までの添字）。
- 段 2 では、これらが今のまま（足したボタンが無い HEAD で）通ること、足したケースで落ちることを流して確かめる（7 章）。

## 4. 画面の E2E（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests`。新しいクラス）

B層で確かめることは繰り返さない（検証の全項目・在庫の加減算の値の細部・複数の不足の列挙・版数は B層）。画面の表示・活性・開閉（別のウィンドウ・親のマスク・閉じた後の再読み込み）・確認ダイアログ（YES/NO 擬似）・メッセージの区別・子画面に留まるときの入力の扱い・出力のエンコード・二重送信の防止を確かめる。DB の確認は、画面の操作の結果が DB に届いたか（届いていないか）を見る最小限にする。
**クラスの先頭に `[Basis]` は付けず、メソッドごとに付ける**（根拠の列の ID を `[Basis("<ID>")]` で）。以下、**「ダイアログ」＝子画面（`dlg`）**、**「親」＝`page`**。**決定 A（答えは 1）の読みで書いた**。

### 4.1 一覧の B04・詳細の B03（`EV-ORD-108`・`EV-ORD-205`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| SH-01 | 一覧_操作列と出荷更新ボタン | SC-ORD-01-I06（列 10）, SC-ORD-01-B04, EV-ORD-108 | K の受注 2 件（a：未出荷で要求納期 `2198/12/31`＝「未出荷」、b：未出荷で要求納期 `2001/01/01`＝「納期遅延」） | 一覧を開く | `#orderList thead th` が 10 個で、10 番目が「操作」で `button`・`a`・`input` を持たない。a・b の行の `td` 10 番目の `button.btn-ship` が 1 つずつ、`type` 属性が `button`、表示名「出荷更新」、活性 | 同じ |
| SH-02 | 一覧_出荷済の行は出荷変更 | SC-ORD-01-B04, ORD-T2, DEC-ORD-50 | K の受注 2 件（c：出荷日 `2198/03/05`・要求納期 `2198/12/31`＝「出荷済」、d：出荷日 `2198/03/05`・要求納期 `2198/03/01`＝出荷が遅れた「納期遅延」） | 一覧を開く | c・d の行の `button.btn-ship` の表示名が「出荷変更」。活性 | 同じ |
| SH-03 | 一覧_出荷更新は行ごとに対象が違う | EV-ORD-108 入力（選択された行の `OrderID`） | K の受注 2 件 a・b（未出荷） | 一覧を開く → b の行の `.btn-ship` | **子画面が開き**、`dlg` の `#shipOrderId` = b の受注 ID（a ではない） | 開く先が子画面（ポップアップ） |
| SH-04 | 一覧_出荷更新で別のウィンドウの子画面が開き親は覆われる | EV-ORD-108 手順 1, F-5（決定 A）, 規約：画面共通（ダイアログのメインボタンはダイアログのフッタ部に 5 つ。閉じるはメインボタンに含めない）, 規約「WebForms」（`ShowModalScreen`） | `Es` | 一覧を開く（検索し終えたときのパス `/Aspx/OrdTf/OrdTf.aspx` を覚える）→ ダイアログを開く | `context.Pages` が 2 件。`dlg` の URL のパスが `/Aspx/OrdTf/OrdTfShip.aspx`。**親**：URL のパスが覚えたパスのまま。`#orderList` が 1 つで o の行が見える。`#btnMain1` の名前が「検索」で活性、`#btnMain2`〜`#btnMain5` が非活性。**`.dialog-mask` が 1 件以上**（親が覆われている）。`#footer-buttons` の中に `#btnShipClose` が無い。**子画面**：`#btnMain1`〜`#btnMain5`・`#btnShipClose` が 1 つずつ。`#btnMain1`・`#btnMain2`・`#btnMain3`〜`#btnMain5` が見え、`#btnMain3`〜`#btnMain5` は非活性。`#btnMain1`〜`#btnMain5` は子画面の `#footer-buttons` の中、`#btnShipClose` は外 | **別のウィンドウ・親のマスク**（決定 A）。ボタンは子画面のマスタのボタン |
| SH-05 | 詳細_出荷更新ボタン（TestCase：未出荷／出荷済） | SC-ORD-02-B03（画面上部・常時活性）, EV-ORD-205 | 受注 1 件（未出荷、または出荷日 `2198/04/05`。要求納期 `2198/12/31`） | 詳細を開く | `#contents #btnShip` の名前が「出荷更新」で活性。`#footer-buttons #btnShip` が無い。**`#btnShip` が `#detailList` より前**（`ExpectBeforeAsync`）。`#btnEdit` の活性は出荷日の有無のまま（未出荷＝活性、出荷済＝非活性） | 同じ（`#btnShip` は `WebCustomButton`） |
| SH-06 | 詳細_出荷更新で子画面が開き親は覆われる | EV-ORD-205 手順 1, F-5（決定 A）, 規約：画面共通 | `Es` | 詳細を開く → ダイアログを開く | `context.Pages` が 2 件。`dlg` の URL のパスが `/Aspx/OrdTf/OrdTfShip.aspx`。**親**：URL のパスが `/Aspx/OrdTf/OrdTfDetail.aspx` のまま。`#orderId` = o と `#detailList` が詳細のまま残る。`#btnMain1` の名前が「削除」のまま。`.dialog-mask` が 1 件以上。**子画面**：`#btnMain1`〜`#btnMain5`（`#footer-buttons` の中）・`#btnShipClose` が 1 つずつ | 同じ（SH-04 と同じ読み替え） |

### 4.2 表示（`EV-ORD-401`）

**表示の確かめは、すべて子画面（`dlg`）の要素**。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| SH-07 | 表示_未出荷 | EV-ORD-401 手順 1〜5, SC-ORD-04-I01〜I08・B01〜B03, 規約：画面共通（ダイアログのメインボタン）, 規約：日付の入力 | `Es 不足` | 一覧を開く → ダイアログを開く | `#shipOrderId` = o、`#shipCustomerName` = K の会社名、`#shipStatus` =「未出荷」、`#shipRequiredDate` = `2198/12/31`、`#shipShippedDate` の値 = 今日（`yyyy-MM-dd`）、`#shipShipVia` の選択が S0、`#shipFreight` が数値 12.5。`#shipStockList tbody tr` が 2 行：P1（`.ship-qty` = 3・`.ship-stock` = 10・`table-danger` なし）、P2（2・1・**`table-danger` あり**）。`#btnMain1` の名前が「出荷確定」で活性、`#btnMain2` が非活性、`#btnMain3`〜`#btnMain5` が見えて非活性、`#btnShipClose` が活性。`#messageArea`・3 つの `…Error` が空 | `#shipMessage` → `#messageArea`、`#shipMain*` → `#btnMain*` |
| SH-08 | 表示_未出荷で配送業者が未設定なら未選択 | EV-ORD-401 手順 5-2 | 未出荷の受注（ShipVia NULL。明細 1 行） | 一覧を開く → ダイアログを開く | `#shipShipVia` の選択の value が空 | 同じ |
| SH-09 | 表示_配送業者の選択肢 | EV-ORD-401 手順 4, SC-ORD-04-I06（会社名の昇順）, 手順 5-2・6-1（空白の選択肢） | 配送業者 s1（`mark: 'Z'`）・s2（`mark: 'A'`）、受注 1 件 | 一覧を開く → ダイアログを開く | `#shipShipVia` の最初の option が空白（value が空）で、s1・s2 の会社名があり、s2 が s1 より前 | 同じ |
| SH-10 | 表示_出荷済 | EV-ORD-401 手順 6, SC-ORD-04-I05〜I08・B01・B02 | 受注（出荷日 `2198/04/05`・要求納期 `2198/04/01`＝「納期遅延」・配送業者 S0・送料 `7.25`。明細 1 行） | 一覧を開く → ダイアログを開く | `#shipStatus` =「納期遅延」、`#shipShippedDate` の値 = `2198-04-05`、`#shipShipVia` の選択が S0、`#shipFreight` が数値 7.25。**`#shipStockList` が見えない**。`#btnMain1` の名前が「出荷情報を更新」で活性、`#btnMain2` の名前が「出荷取消」で活性、`#btnMain3`〜`#btnMain5` が非活性 | 同じ |
| SH-11 | 表示_出荷済で納期内は出荷済 | EV-ORD-401 手順 3 | 受注（出荷日 `2198/03/05`・要求納期 `2198/12/31`） | 一覧を開く → ダイアログを開く | `#shipStatus` =「出荷済」 | 同じ |
| SH-12 | 表示_詳細から開いても同じ内容 | EV-ORD-205 手順 1, EV-ORD-401 | `Es 不足` | 詳細を開く → ダイアログを開く | SH-07 と同じ：`#shipOrderId`・`#shipStatus`・`#shipShippedDate`（今日）・`#shipStockList` が 2 行で P2 だけ `table-danger`・`#btnMain1`「出荷確定」・`#btnMain2` 非活性 | 同じ |
| SH-13 | 表示_必須の印 | 共通仕様 4 節, SC-ORD-04-I05〜I07 | `Es` | 一覧を開く → ダイアログを開く | `label[for=shipShippedDate]` が「出荷日＊」、`label[for=shipShipVia]` が「配送業者＊」、`label[for=shipFreight]` が「送料」 | 同じ |
| SH-14 | 表示_出荷日の入力欄はdate型 | 規約：日付の入力 | `Es` | 一覧を開く → ダイアログを開く | `#shipShippedDate` の `type` 属性が `date` | 同じ（`TextMode="Date"`） |
| SH-15 | 表示_商品マスタに無い明細は内訳に出て強調しない | EV-ORD-401 手順 5-4, DEC-ORD-77, 73, 75, 79 | 受注（未出荷。`Es` の形）に、P1（在庫 10・数量 3）と消した商品 Za・Zb（数量 5・2。`Za` < `Zb`）の明細。P1・Zb・Za の順に登録（Za・Zb を先に作り、名前のある商品が複数なら M を A より先に作る。登録の後に Za・Zb を `DeleteProduct`） | 一覧を開く → ダイアログを開く | `#shipStockList tbody tr` が 3 行で P1・Za・Zb の順。Za・Zb の行：`.ship-product` が `（商品マスタに無い：ID n）`、`.ship-qty` = 数量、`.ship-stock` が空、**`table-danger` なし**。`#btnMain1` が活性。**子画面の `#messageArea` は期待にしない**（DEC-ORD-79） | 同じ |
| SH-16 | 表示_消された受注は一覧へERR_NOTFOUND_一覧から | EV-ORD-401 手順 1, ERR-NOTFOUND, F-4, DEC-ORD-51・52, 規約：同時に当たるメッセージ | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷） | 一覧で K を検索 → 次へ（「2 / 2 ページ」）→ 2 ページ目の先頭の行（i = 5）を確かめた後、テストがその受注を `DeleteOrder` → その行の `.btn-ship`（活性を待ってから押す。**ポップアップの開閉は待たない**） | 親が一覧で、`#messageArea` が `ExpectRowsAsync` で「対象のデータは存在しません。」のエラー 1 行。保持された一覧状態：`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 24 件」、一覧 4 行。**その後に** `ExpectNoDialogAsync`（子画面が残っていない。押した直後は子画面が開く前でも 1 件なので、親の結果の後に確かめる） | 子画面が開かない（開いてすぐ閉じる）作りでもよい。親の結果だけを見る（1.1） |
| SH-17 | 表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から | EV-ORD-401 手順 1, ERR-NOTFOUND, F-4, DEC-ORD-28・52, 規約：同時に当たるメッセージ | K の受注 25 件（上と同じ）。一覧で K を検索 → 次へ → 先頭行の受注 ID のリンクを押す（詳細。`#orderId` = i = 5 の受注。`#btnShip` が活性） | テストがその受注を `DeleteOrder` → `#btnShip`（ポップアップの開閉は待たない） | 一覧が表示される（`#orderList` が見え、`#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 24 件」、一覧 4 行。**その後に** `ExpectNoDialogAsync` | 同じ（SH-16 と同じ読み替え） |
| SH-18 | 表示_DBの文字列と入力の文字列はエンコードして出す | 対象の仕様 OrdTfShipCase13「画面の出力」（仕様の ID は無い。OrdTfEditCase13 の決定 2 と同じ読み）, QUALITY.md 4 節（Web のセキュリティ） | 配送業者 S（会社名 `<i>Sh</i>&amp;` + 目印）、商品 P1（名前 `<u>P1</u>&amp;` + 目印。在庫 10・数量 3）・P2（名前 `<b>P2</b>` + 目印。在庫 1・数量 2＝不足）。受注（未出荷。配送業者 S。明細 P1・P2）。顧客 K は `NewCustomer(companyName: "<s>K</s>&amp;" + 目印)`。名前は `NewShipper(name:)`・`NewProduct(name:)` で作り、目印（GUID 8 桁）を付けて他のテストと重ねない | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipFreight` に `<em>y</em>` → `#btnMain1`（検証エラー）→ `#shipFreight` に `5` → `#btnMain1`（在庫不足） | 開いた直後：`#shipShipVia` の選択された option のテキストが S の会社名の文字そのまま、`.ship-product` のテキストが P1・P2 の名前の文字そのまま。`#shipCustomerName` のテキストが K の会社名の文字そのままで、子要素が 0 件。`#shipStockList` の中に `u`・`b` が 0 件、`#shipShipVia` の `option` の中に要素が 0 件。検証エラーの後：**ポストバックの応答が要求の検証で落ちず**（子画面が `/Aspx/OrdTf/OrdTfShip.aspx` のまま。`#shipFreight` が見える）、`#shipFreightError` が空でなく、その中の `em` が 0 件。`#shipFreight` の値 = `<em>y</em>`（そのままの文字）で、その親の要素の中の `em` が 0 件。在庫不足の後：`ExpectRowsAsync(#messageArea, ErrorRow("在庫が不足しています：" + P2 の名前の文字そのまま))`（行の textContent の完全一致）、`#messageArea` の中に `b` が 0 件 | **Web Forms は `Label` がエンコードされない・`<` が要求の検証で止まる**（1.2・1.1）。確かめる箇所は同じで、「要求の検証で落ちない」を足す |

### 4.3 確定（`EV-ORD-402`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| SH-19 | 確定_未出荷から確定して一覧へ戻る | EV-ORD-402 手順 6・8・9, EV-ORD-108 手順 2, OD-T5, DEC-ORD-55, 規約：同時に当たるメッセージ, 規約：日付の入力 | `Es` | 一覧を開く → ダイアログを開く → `HoldAndCountPostsAsync(dlg, 0)`（子画面の POST を数える。待たせない）→ `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S1、`#shipFreight` に `20` → `#btnMain1` | **確認が出ない**：子画面の `page.Dialog`（ネイティブ）が 0 件、**子画面の POST が 1 件で、その応答で DB が確定されている**（確認を挟めば 1 件目の POST では DB が変わらない）。子画面が閉じる。親の一覧が表示され、`#messageArea` が「受注 ID nnn の出荷情報を更新しました。」（nnn = o）の情報 1 行（`text-info`）。o の行：出荷日 = `2198/05/01`、配送業者 = S1 の会社名、合計金額 = `70.00`、状況 =「出荷済」、`.btn-ship` の表示名「出荷変更」。DB：ShippedDate = `2198/05/01`・ShipVia = S1・Freight = 20.00・RowVersion = 2、P1 の在庫 = 7、P2 = 3 | 確認が出ないことは、擬似ダイアログ・ネイティブの両方が出ないこと＋POST が 1 件（閉じる子画面では「出なかった」を直に見られない） |
| SH-20 | 確定_成功の後に親を再読み込みしても二重に確定しない | EV-ORD-402 手順 9, 引き継ぎ（POST の再送） | SH-19 の確定の後 | 親（`page`）を `ReloadAsync` | 一覧が表示される（`#orderList` が見える）。DB：P1 の在庫 = 7・P2 = 3 のまま、o の RowVersion = 2 のまま | **親の終わりの処理を Redirect（GET）にする**契約（1.2）で、再読み込みが親の POST の再送にならない。確定の POST は子画面の中だけで、親は再送できない |
| SH-21 | 確定_詳細から確定すると詳細が最新になる | EV-ORD-402 手順 9, EV-ORD-205 手順 2・EV-ORD-201, 規約：同時に当たるメッセージ | `Es` | 詳細を開く → ダイアログを開く → SH-19 と同じ入力 → `#btnMain1` | 子画面が閉じる。親は詳細のまま：`#orderId` = o。`#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 1 行。`#shippedDate` = `2198/05/01`、`#shipperName` = S1 の会社名、`#freight` = `20.00`、`#status` =「出荷済」、`#btnEdit` が非活性 | 同じ |
| SH-22 | 確定_詳細から確定すると削除は非活性になる | EV-ORD-205 手順 2, EV-ORD-203, DEC-ORD-78 | `Es` | 詳細を開く → ダイアログを開く → SH-19 と同じ入力 → `#btnMain1` | 子画面が閉じる。`#status` =「出荷済」、`#shippedDate` = `2198/05/01`。**親の `#btnMain1`（削除）が非活性**・`#btnEdit` が非活性。DB に o がある（`CountOrders` = 1） | 同じ |
| SH-23 | 確定_検証エラーは子画面に留まり項目の直下に出る | EV-ORD-402 手順 1, ERR-VALIDATION, VAL-REQUIRED・VAL-NUMERIC, DEC-CMN-05 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空、`#shipShipVia` を空白、`#shipFreight` に `-1` → `#btnMain1` | **子画面が開いたまま**（`dlg.IsClosed` が偽。`#shipOrderId` が見える）。`#shipShippedDateError`・`#shipShipViaError`・`#shipFreightError` がどれも空でなく `text-danger`。子画面の `#messageArea` が空。入力値が保持される（`#shipFreight` = `-1`、`#shipShippedDate` が空、`#shipShipVia` の選択が空白）。**親の `#messageArea` が空**（親は変わらない）。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 5 | 子画面のポストバックの描き直し（入力値は ViewState から戻る） |
| SH-24 | 確定_送料の不正値（TestCase：`-1`／`abc`） | VAL-NUMERIC, DEC-CMN-05, DEC-ORD-56 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01` → `#shipFreight` に各値 → `#btnMain1` | `#shipFreightError` が空でなく `text-danger`。`#shipShippedDateError`・`#shipShipViaError` は空。子画面が開いたまま。DB：ShippedDate が NULL | 同じ |
| SH-25 | 確定_出荷日が受注日より前は出荷日の直下 | VAL-DATE, ORD-T3, DEC-ORD-57 | `Es`（受注日 `2198/03/01`） | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-02-28` → `#btnMain1` | `#shipShippedDateError` が「出荷日は受注日以降を指定してください。」で `text-danger`。子画面の `#messageArea` が空。子画面が開いたまま。DB：ShippedDate が NULL・P1 = 10 | 同じ |
| SH-26 | 確定_検証エラーの後に直せば確定できる | EV-ORD-402 手順 1・6, 規約：同時に当たるメッセージ | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空にして `#btnMain1`（エラー）→ `#shipShippedDate` に `2198-05-01` → `#btnMain1` | 1 回目は `#shipShippedDateError` が空でなく、子画面に留まる。2 回目で子画面が閉じ、親の一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 1 行。DB：ShippedDate = `2198/05/01`・P1 = 7 | 同じ |
| SH-27 | 確定_直した項目のエラーは消える | ERR-VALIDATION, 共通仕様 4 節, DEC-CMN-05 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空、`#shipFreight` に `-1` → `#btnMain1`（2 つのエラー）→ `#shipShippedDate` に `2198-05-01`（`#shipFreight` は `-1` のまま）→ `#btnMain1` → `#shipFreight` に `20` → `#btnMain1` | 1 回目：`#shipShippedDateError`・`#shipFreightError` がどちらも空でなく `text-danger`、`#shipShipViaError` は空。2 回目：**`#shipShippedDateError` が空**、`#shipFreightError` が空でなく `text-danger`、子画面に留まる（DB：ShippedDate が NULL）。3 回目：子画面が閉じ、親の一覧の `#messageArea` が完了の情報 1 行。DB：ShippedDate = `2198/05/01`・Freight = 20.00 | 同じ。**ポストバックのたびに、違反の無くなった項目のエラーを描き直しで消す**（前の描き直しのエラーが ViewState に残らない） |
| SH-28 | 確定_出荷日の入力途中は形式の違反として扱い確定しない | 規約：日付の入力, VAL-DATE, DEC-CMN-05, DEC-ORD-56, DEC-CMN-14（次の操作の後の欄の値は期待にしない） | `Es` | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync(dlg, "#shipShippedDate")` → `DateInput.RecordPosts(dlg)` を始める → `#btnMain1` | 子画面が開いたまま。`#shipShippedDateError` が空でなく `text-danger`。`#shipShipViaError`・`#shipFreightError` は空。子画面の `#messageArea` が空。**操作の後も `#shipShippedDate` の `validity.badInput` が true のまま**。**確定の POST が 0 件**（`DateInput.ExpectNoPostAsync(dlg, …)`）。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 5 | **止めるのは子画面の画面の script（`#btnMain1` の押下）**。OrdTfEditCase13 の C-45 と同じ型 |
| SH-29 | 確定_入力途中で止めた後に直せば確定できる | 規約：画面共通（止めたときは `Fx_OnSubmit` を呼ばない）, `references/submit-guard.md` の 1・2, EV-ORD-402 手順 6・8 | `Es` | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync` → `#btnMain1`（止まる）→ `SubmitGuard.ExpectNoProgressDialogAsync(dlg)` → `#shipShippedDate` に `2198-05-01` → `#btnMain1` | 止めたとき：`#shipShippedDateError` が空でなく、子画面に留まる。**子画面に処理中ダイアログ・マスクが無い**。直した後：子画面が閉じ、親の一覧の `#messageArea` が完了の情報 1 行（送信できた）。DB：ShippedDate = `2198/05/01`・P1 = 7 | **`Fx_OnSubmit` を呼んで止めると、送信済みの印が残り以後の送信もできない**（規約）。OrdTfEditCase13 の C-47・C-48 と同じ型 |
| SH-30 | 確定_在庫不足は子画面に留まりエラーを出す | EV-ORD-402 手順 4-2, PRD-T5, ERR-BIZ, DEC-ORD-54, 規約：同時に当たるメッセージ | `Es 不足`（P2 の在庫 1・数量 2） | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01` → `#btnMain1` →（テストが P2 の在庫を 5 にする `SetUnitsInStock`）→ もう一度 `#btnMain1` | 1 回目：子画面が開いたまま。`ExpectRowsAsync(子画面の #messageArea, ErrorRow("在庫が不足しています：" + P2 の商品名))`。`#shipStockList` が見える。`#shipShippedDate` の値 = `2198-05-01`（入力が保持される）。**親の `#messageArea` が空**。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 1。2 回目：子画面が閉じ、親の一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」。DB：P1 = 7・P2 = 3 | 同じ（共通メッセージ領域が子画面の `#messageArea`） |
| SH-31 | 確定_競合は最新を再表示する | EV-ORD-402 手順 3, ERR-CONFLICT, 共通仕様 7 節, DEC-ORD-53, 規約：同時に当たるメッセージ | `Es` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `#shipShippedDate` に `2198-05-01`、`#shipFreight` に `20` → `#btnMain1` → 再表示された `#shipShippedDate` に `2198-05-01` を入れ直し（検証が先に走る）→ `#btnMain1` | 1 回目：子画面が開いたまま。`ExpectRowsAsync(子画面の #messageArea, ErrorRow(MsgConflict))`。`#shipFreight` が数値 99（最新）、`#shipShippedDate` の値 = 今日（入力した `2198-05-01` を捨てる）。DB：ShippedDate が NULL・Freight = 99.00・RowVersion = 2・P1 = 10。2 回目：子画面が閉じ、親の一覧の `#messageArea` が完了の情報 1 行。DB：ShippedDate = `2198/05/01`・RowVersion = 3・P1 = 7 | 同じ。**入力を捨てて最新で再表示する**（ViewState の入力値を DB の値で上書きする。段 4 の注意） |
| SH-32 | 確定_他の利用者が先に出荷確定したら出荷済として再表示する | EV-ORD-402 手順 3, ERR-CONFLICT, DEC-ORD-53・60, OD-T5 | `Es` | 一覧を開く → ダイアログを開く →（テストが `ShipOrder`）→ `#shipShippedDate` に `2198-05-01` を入れる → `#btnMain1` | 子画面が開いたまま。`ExpectRowsAsync(子画面の #messageArea, ErrorRow(MsgConflict))`。`#shipStatus` =「出荷済」、`#btnMain1` の名前が「出荷情報を更新」、`#btnMain2` が活性、`#shipStockList` が見えない。DB：P1 = 10・P2 = 5（引いていない）・RowVersion = 2 | 同じ |
| SH-33 | 確定_消されていたら一覧へERR_NOTFOUND | EV-ORD-402 手順 3, ERR-NOTFOUND, F-4, DEC-ORD-51・52, 規約：同時に当たるメッセージ | `Es` と、同じ K の受注 o2（未出荷。明細なし） | 一覧を開く → ダイアログを開く →（テストが `DeleteOrder`：o）→ `#shipShippedDate` に `2198-05-01` を入れる → `#btnMain1` | **子画面が閉じる**（`ExpectDialogClosedAsync`）。親の一覧が表示され、`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。`#CustomerID` = K、`#totalCount` =「全 1 件」、o の行が無く o2 の行がある。DB：P1 = 10・P2 = 5 | 同じ |
| SH-34 | 確定_出荷済の情報を更新する | EV-ORD-402 手順 5・6, SC-ORD-04-B01 | `Es 出荷済` | 一覧を開く → ダイアログを開く（`#btnMain1` の名前が「出荷情報を更新」）→ `#shipShippedDate` に `2198-04-10`、`#shipShipVia` で S1、`#shipFreight` に `30` → `#btnMain1` | 子画面が閉じ、親の一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 1 行。DB：ShippedDate = `2198/04/10`・ShipVia = S1・Freight = 30.00・RowVersion = 2。**P1 = 7・P2 = 3 のまま** | 同じ |
| SH-35 | 確定_一覧状態を保って一覧へ戻る | EV-ORD-108 手順 2, F-5, DEC-ORD-51, DEC-ORD-04・19・23, DEC-CMN-02 | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷。確定する 1 件〔i = 5〕だけ明細 1 行〔テストが作った商品 P・在庫 10・数量 1〕。ほかの 24 件は明細なし）、配送業者 S0 | 一覧で K を検索 → 次へ（「2 / 2 ページ」）→ 2 ページ目の i = 5 の行のダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S0 → `#btnMain1` | 親の一覧が表示され、`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 25 件」、一覧 5 行。確定した受注の行の出荷日 = `2198/05/01`。DB：P の在庫 = 9 | 同じ |
| SH-36 | 確定_一覧から確定すると完了と0件の知らせが両方出る | 規約：同時に当たるメッセージ, DEC-CMN-10, DEC-ORD-55・51, EV-ORD-402, EV-ORD-101 手順 7, DEC-ORD-17 | `Es` | `ListSearchAsync(K)` → `#ShippedStatus` で「未出荷」→ `#btnMain1`（1 行）→ o のダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S1、`#shipFreight` に `20` → `#btnMain1` | 子画面が閉じる。未出荷の絞り込みのまま再検索されて 0 件：`#ShippedStatus` =「未出荷」。`ExpectRowsAsync(親の #messageArea, InfoRow("受注 ID nnn の出荷情報を更新しました。"), InfoRow(MsgNone))`（2 行。順は問わない）。`#totalCount` =「全 0 件」。DB：ShippedDate が NULL でない | 同じ |
| SH-37 | 確定_詳細から確定すると完了の情報と商品マスタに無い明細の警告が両方出る | 規約：同時に当たるメッセージ, DEC-ORD-55, EV-ORD-402, EV-ORD-205 手順 2, DEC-ORD-77・73, DEC-ORD-82 (a) | `Es` ＋ 消した商品 Z の明細（単価 `100.00`・数量 1。`DeleteProduct` で Z を消す） | 詳細を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S1、`#shipFreight` に `20` → `#btnMain1` | 子画面が閉じ、親の詳細のまま `#status` =「出荷済」。`ExpectRowsAsync(親の #messageArea, WarningRow(MsgMissing), InfoRow("受注 ID nnn の出荷情報を更新しました。"))`（**警告が先、続いて情報**） | 同じ |
| SH-56 | 確定_出荷日の5桁の年は形式の違反として扱い確定しない | 規約：画面共通（日付の入力）, VAL-DATE, DEC-ORD-56 ①, DEC-CMN-05 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` に 5 桁の年（OrdTfEditScreenTests の `C-75` と同じ入れ方：`FillAsync("12345-01-02")`、だめなら script で value を入れて input・change を出す。value が `12345-01-02` であることを前提として確かめる）→ `#btnMain1` →（`SubmitGuard.ExpectNoProgressDialogAsync(dlg)`） | 子画面が開いたまま。`#shipShippedDateError` が空でなく `text-danger`。子画面の `#messageArea` が空。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 5。待った後に子画面に `#AjaxProgressDialog`・`.dialog-mask` が 0 件。**Playwright で作れない場合は作らず、5 章に理由を書く**（段 2 で確かめる） | 同じ |
| SH-57 | 確定_出荷日の上端9999-12-31は通る | VAL-DATE, DEC-ORD-58, DEC-ORD-56 ①, 規約：日付の入力 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `9999-12-31` → `#btnMain1` | 子画面が閉じ、親の一覧の `#messageArea` が完了の情報 1 行。DB：ShippedDate = `9999/12/31`・RowVersion = 2・P1 = 7・P2 = 3 | 同じ |
| SH-60 | 確定_押すと処理中ダイアログが出る | 規約「WebForms」（送信を止めないときは送信の処理 `Fx_OnSubmit` を呼ぶ。処理中ダイアログ）, EV-ORD-402 手順 6 | `Es` | 一覧を開く → ダイアログを開く → `FillShipAsync(dlg, "2198-05-01", S1, "20")` → `HoldPostsAsync(dlg, SubmitGuard.HoldMs)` → `WatchProgressDialogAsync(dlg)` → `#btnMain1` を `NoWaitAfter = true` で 1 回押す | **子画面に**処理中ダイアログ `#AjaxProgressDialog` が足される（4000 ms 以内。`ExpectProgressDialogAsync`）。応答の後、子画面が閉じ、親の一覧の `#messageArea` が完了の情報 1 行。DB：ShippedDate = `2198/05/01`・P1 = 7・P2 = 3 | **ケース 1 に無い**（ケース 1 は Ajax で `Fx_OnSubmit` を呼ばない）。OrdTfEditCase13 の C-49・OrdTfDetail の 28 と同じ型 |

### 4.4 取消（`EV-ORD-403`）

取消の確認は YES/NO 擬似ダイアログ（子画面の中。`AskCancelAsync`）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| SH-38 | 取消_確認して承認すると未出荷に戻る | EV-ORD-403 手順 1・5〜9, OD-T5, DEC-ORD-55, 規約：同時に当たるメッセージ, 規約「WebForms」（確認ダイアログ） | `Es 出荷済`（出荷日 `2198/04/05`・要求納期 `2198/12/31`・配送業者 S0・送料 `7.25`。P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く → `AskCancelAsync(dlg)`（`#btnMain2` → 確認が出て、`#lblmessage` = `MsgCancelConfirm`）→ **確認が出た時点の DB：変わっていない**（ShippedDate = `2198/04/05`・RowVersion = 1・P1 = 7）→ `AnswerAsync(dlg, yes: true)` | 確認は 1 回。子画面が閉じ、親の一覧の `#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行。o の行：出荷日が空、配送業者 = S0 の会社名（変えない）、状況 =「未出荷」、`.btn-ship` の表示名「出荷更新」。DB：ShippedDate が NULL・ShipVia = S0・Freight = 7.25・RowVersion = 2、P1 = 10・P2 = 5 | 確認が `window.confirm` でなく YES/NO 擬似ダイアログ。**確認を出す送信は DB を変えない**（1.2）を足す |
| SH-39 | 取消_確認でいいえなら何もしない | EV-ORD-403 手順 1（取り消された場合は何もしない）, 規約「WebForms」（確認ダイアログ） | `Es 出荷済` | 一覧を開く → ダイアログを開く → `#shipFreight` に `30`、`#shipShipVia` で S1 → `AskCancelAsync(dlg)` → `AnswerAsync(dlg, yes: false)` | 確認は 1 回（`MsgCancelConfirm`）。**「いいえ」の後も `#shipFreight` が数値 30、`#shipShipVia` の選択が S1 のまま**（往復で入力を描き直さない・DB で読み直さない。EV-ORD-403 手順 1）。擬似ダイアログが消える（`#AjaxYesNoPseudoDialog` が見えない）。**子画面が開いたまま**。子画面の `#messageArea`・親の `#messageArea` が空。DB：ShippedDate = `2198/04/05`・RowVersion = 1・P1 = 7・P2 = 3 のまま | 同じ（確認の作りだけ違う） |
| SH-40 | 取消_成功の後に親を再読み込みしても二重に戻さない | EV-ORD-403 手順 9, 引き継ぎ（POST の再送） | SH-38 の承認の後 | 親（`page`）を `ReloadAsync` | 一覧が表示される。DB：P1 = 10・P2 = 5 のまま（13・7 ではない）、RowVersion = 2 | SH-20 と同じ読み替え |
| SH-41 | 取消_詳細から取り消すと詳細が最新になる | EV-ORD-403 手順 9, EV-ORD-205 手順 2・EV-ORD-201, 規約：同時に当たるメッセージ | `Es 出荷済` | 詳細を開く → ダイアログを開く → `AskCancelAsync` → `AnswerAsync(yes)` | 子画面が閉じる。親は詳細のまま：`#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行。`#shippedDate` が空、`#status` =「未出荷」、`#btnEdit` が活性 | 同じ |
| SH-42 | 取消_詳細から取り消した後の削除は競合しない | EV-ORD-403 手順 9, EV-ORD-205 手順 2（保持していた `RowVersion` も更新される）, EV-ORD-203 手順 4, DEC-ORD-78, DEC-ORD-22 | `Es 出荷済` | 詳細を開く（`#btnMain1` が非活性）→ ダイアログを開く → `AskCancelAsync` → `AnswerAsync(yes)` →（取消の後）親の `#btnMain1`（削除。親の YES/NO 擬似ダイアログ。OrdTfDetail の `AskDeleteAsync`・`AnswerAsync`）→ はい | 取消の後：詳細のまま、`#status` =「未出荷」、`#btnMain1` が活性。削除の後：一覧が表示され、`#messageArea` が「受注 ID nnn を削除しました。」の情報 1 行（`ERR-CONFLICT` にならない）。DB に o が無い | 削除の確認は親の擬似ダイアログ（OrdTfDetail の作成済みの型） |
| SH-43 | 取消_競合は最新を再表示する | EV-ORD-403 手順 3, ERR-CONFLICT, DEC-ORD-53, 規約：同時に当たるメッセージ | `Es 出荷済` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `AskCancelAsync` → `AnswerAndStayAsync(dlg)`（「はい」を押し、POST の応答を待つ） | 子画面が開いたまま。`ExpectRowsAsync(子画面の #messageArea, ErrorRow(MsgConflict))`。`#shipFreight` が数値 99、`#btnMain2` が活性（出荷済のまま）。DB：ShippedDate = `2198/04/05` のまま・P1 = 7・P2 = 3（戻していない）・RowVersion = 2 | **競合の判定は「はい」の後**（確認を出す送信は DB を読まない。1.2） |
| SH-44 | 取消_消されていたら一覧へERR_NOTFOUND | EV-ORD-403 手順 3, ERR-NOTFOUND, DEC-ORD-51・52, 規約：同時に当たるメッセージ | 出荷済の受注 o・o2（K。`Es 出荷済` の形） | 一覧を開く → o のダイアログを開く →（テストが `DeleteOrder`：o）→ `AskCancelAsync`（確認が出る。**確認の送信は DB を読まない**）→ `AnswerAsync(yes)` | **子画面が閉じる**。親の一覧が表示され、`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。`#CustomerID` = K、`#totalCount` =「全 1 件」、o2 の行がある | 同じ（確認の後に判定する） |
| SH-58 | 確定・取消_他の利用者が先に出荷を取り消したら未出荷として再表示し在庫を二重に動かさない（TestCase：`確定`／`取消`） | EV-ORD-402 手順 3・EV-ORD-403 手順 3, ERR-CONFLICT, DEC-ORD-53・60, OD-T5 | `Es 出荷済`（P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く（出荷済のモード）→ **テストが `TestData.UnshipOrder(o)`**（P1 = 10・P2 = 5）→ `確定`：`#shipShippedDate` に `2198-05-01` を入れて `#btnMain1`／`取消`：`AskCancelAsync` → `AnswerAndStayAsync` | 子画面が開いたまま。`ExpectRowsAsync(子画面の #messageArea, ErrorRow(MsgConflict))`。**未出荷のモードで再表示**：`#shipStatus` =「未出荷」、`#btnMain1` の名前が「出荷確定」、`#btnMain2` が非活性、`#shipStockList` が見えて 2 行（P1・P2）。DB：ShippedDate が NULL・RowVersion = 2・**P1 = 10・P2 = 5 のまま** | 確定は `#shipShippedDate` が既にあるので入れ直さなくてよい（出荷済の初期値の `2198-04-05` でも `ORD-T3` に違反しない）。`確定` では日付を入れずに押してよい |
| SH-59 | 取消_出荷日が入力途中でも確認して取り消せる | 規約：画面共通（日付の入力。決定のレポートの決定 1）, EV-ORD-403 手順 1・5〜9, OD-T5, DEC-ORD-55 | `Es 出荷済`（P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync(dlg, "#shipShippedDate")` → `AskCancelAsync`（**入力途中でも止められず確認が出る**）→ `AnswerAsync(yes)` | 確認は 1 回（`MsgCancelConfirm`）。子画面が閉じ、親の一覧の `#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行。DB：ShippedDate が NULL・RowVersion = 2・P1 = 10・P2 = 5 | **「はい」の送信（確認の後のポストバック）も止めない**（1.2）。入力途中の値は空として送られるが、取消は使わない |
| SH-61 | 取消_出荷日が入力途中のまま確認でいいえなら出荷日の直下に形式の違反を出す | 規約：画面共通（日付の入力。「WebForms のように確認をサーバが出し、項目が空で描き直される作りでも、黙って消さない」。**決定のレポートの決定 5 で、そう読んだ**）, EV-ORD-403 手順 1（取り消された場合は何もしない）, VAL-DATE, DEC-CMN-05 | `Es 出荷済` | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync(dlg, "#shipShippedDate")` → `AskCancelAsync(dlg)`（入力途中でも止められず確認が出る）→ `AnswerAsync(dlg, yes: false)` | 確認は 1 回（`MsgCancelConfirm`）。擬似ダイアログが消える。**子画面が開いたまま**。**`#shipShippedDateError` が空でなく `text-danger`**（黙って消さない）。`#shipShipViaError`・`#shipFreightError` は空。子画面の `#messageArea`・親の `#messageArea` が空。**`#btnMain2` が活性**（もう一度押せる）。DB：ShippedDate = `2198/04/05`・RowVersion = 1・P1 = 7・P2 = 3 のまま。（描き直しで欄の値が空になること自体は期待にしない。DEC-CMN-14 と同じ読み） | ケース 1 に無い（ケース 1 の確認は `window.confirm` で、欄は描き直されない）。OrdTfEditCase13 の決定 9 と同じ作り |

### 4.5 閉じる（`EV-ORD-404`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| SH-45 | 閉じる_一覧は変更がなくても再読み込みする | EV-ORD-404 手順 1・2, F-5, EV-ORD-108 手順 2 | `Es`（合計金額 `62.50`） | 一覧を開く → ダイアログを開く（o の行の合計金額 `62.50` を確かめる）→（テストが `BumpOrder`：送料 99）→ `CloseDialogAsync(dlg)` | 子画面が閉じる（`ExpectDialogClosedAsync`）。親の o の行の合計金額 = `149.00`（再読み込みされた）。`#messageArea` が空。**確認が出ない**（子画面の `page.Dialog` が 0 件・`#AjaxYesNoPseudoDialog` を見られないので、閉じる前に子画面に擬似ダイアログが 0 件であること）。DB：ShippedDate が NULL・RowVersion = 2・P1 = 10 | **子画面が閉じたことが親の再読み込みの合図**（0 章の 3）。確認は出さない |
| SH-46 | 閉じる_詳細は再読み込みする | EV-ORD-404 手順 2, EV-ORD-205 手順 2・EV-ORD-201, DEC-ORD-78 | `Es` | 詳細を開く → ダイアログを開く →（テストが `ShipOrder`）→ `CloseDialogAsync` | 子画面が閉じる。詳細のまま：`#shippedDate` = 今日（`yyyy/MM/dd`）、`#status` が「未出荷」でない、`#btnEdit` が非活性。`#messageArea` が空。**`#btnMain1`（削除）が非活性**。DB に o がある | 同じ |
| SH-47 | 閉じる_詳細の再読み込みの後の削除は競合しない | EV-ORD-404 手順 2, EV-ORD-205 手順 2・EV-ORD-201, EV-ORD-203 手順 4, DEC-ORD-22 | `Es`（未出荷） | 詳細を開く → ダイアログを開く →（テストが `BumpOrder`：送料 `99.00`）→ `CloseDialogAsync` → 親の `#btnMain1`（削除）→ はい | 閉じた後：`#freight` = `99.00`（再読み込みされた）・`#btnMain1` が活性。削除の後：一覧が表示され、`#messageArea` が「受注 ID nnn を削除しました。」の情報 1 行（保持していた `RowVersion` も最新）。DB に o が無い | 同じ |
| SH-48 | 閉じる_一覧の条件・ページ・並べ替えを保って再読み込みする | EV-ORD-404 手順 2, F-5, 共通の処理「一覧状態の保持」, DEC-ORD-51, DEC-ORD-16 | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷） | 一覧で K を検索 → 受注 ID の見出し（`#sort` + 受注 ID の列のキー。既存の並べ替えのテストの操作と同じ）を押す → 次へ（「2 / 2 ページ」）→ このときの一覧 5 行の受注 ID の並びと、並べ替え列の `aria-sort` を覚える → 2 ページ目の 1 件のダイアログを開く → `CloseDialogAsync` | 子画面が閉じる。`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 25 件」。一覧 5 行の受注 ID の並びと並べ替え列の `aria-sort` が、覚えた値と同じ | 同じ |
| SH-49 | 閉じる_出荷状況で絞った一覧は同じ条件で再検索する | EV-ORD-108 手順 2, EV-ORD-404 手順 2, DEC-ORD-51 | K の受注 3 件 a・b・c（未出荷） | 一覧で K・出荷状況「未出荷」を検索（3 行）→ a のダイアログを開く →（テストが `ShipOrder`：a）→ `CloseDialogAsync` | 一覧が 2 行（b・c）。`#totalCount` =「全 2 件」。a の行が無い | 同じ |
| SH-50 | 閉じる_入力は破棄され開き直すと初期値 | EV-ORD-404 手順 1, EV-ORD-401 手順 5, SC-ORD-04-I05〜I07 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空、`#shipFreight` に `-1` → `#btnMain1`（エラー）→ `#shipShippedDate` に `2198-05-01`、`#shipFreight` に `99` → `CloseDialogAsync` → もう一度ダイアログを開く | DB：ShippedDate が NULL・Freight = 12.50・RowVersion = 1・P1 = 10。開き直した**新しい子画面**の `#shipShippedDate` の値 = 今日、`#shipFreight` が数値 12.5。**3 つの `…Error`・`#messageArea`（子画面）が空**（前のエラーが残らない） | 開き直しは新しいウィンドウの新しい子画面（ViewState・Session に前の入力が残らない） |
| SH-51 | 閉じる_日付が入力途中でも確認なしで閉じて入力を捨てる | EV-ORD-404 手順 1・2, 規約：日付の入力（入力を捨てる操作は止めない）, DEC-CMN-14 | `Es` | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync(dlg, "#shipShippedDate")` →（テストが `BumpOrder`：送料 99）→ `CloseDialogAsync` → もう一度ダイアログを開く | **確認が出ない**。子画面が閉じる（閉じるが止められない）。**親の o の行の合計金額 = `149.00`（再読み込みされた）**。親の `#messageArea` が空。DB：ShippedDate が NULL・RowVersion = 2。開き直した後：`#shipShippedDate` の値 = 今日で `validity.badInput` が false、`#shipShippedDateError` が空 | 同じ |

### 4.6 二重送信（`FxDoubleTransmissionCheck`）と、古い完了メッセージ

**二重送信**：確定・取消はフォームのポストバック（1.1）で、規約「WebForms」の `FxDoubleTransmissionCheck`（送信中の 2 回目の `Fx_OnSubmit` が `false`）が当たる。期待は `DEC-ORD-85` と同じ範囲（送信が 1 件・在庫と出荷日が 1 回分だけ変わる・1 回目の結果だけが見える）。**route は子画面の `IPage` に付ける**（`HoldAndCountPostsAsync(dlg, SubmitGuard.HoldMs)`）。ダイアログを開いた**後**に付ける（開くのが親の POST の作りでも、子画面の POST だけを数える）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| SH-52 | 出荷_確定の送信中の2回目の押下は送らない | DEC-ORD-85, 規約「WebForms」（`FxDoubleTransmissionCheck`）, EV-ORD-402, OD-T5 | `Es` | 一覧を開く → ダイアログを開く → `FillShipAsync(dlg, "2198-05-01", S1, "20")` → `HoldAndCountPostsAsync(dlg, 3500)` → `#btnMain1` を `ClickTwiceWhileSendingAsync(dlg, …)` で 2 回押す | 応答が届くと子画面が閉じ（待ちの上限 10 秒）、親の一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 **1 行だけ**（`ERR-CONFLICT` の行が無い）。**route を通った子画面の POST の件数 = 1**。DB：ShippedDate = `2198/05/01`・RowVersion = 2・P1 = 7・P2 = 3 | Ajax でなくポストバックの二重送信の防止 |
| SH-53 | 出荷_取消の送信中の2回目の押下は送らない | DEC-ORD-85, 規約「WebForms」（`FxDoubleTransmissionCheck`）, EV-ORD-403, OD-T5 | `Es 出荷済` | 一覧を開く → ダイアログを開く → `HoldAndCountPostsAsync(dlg, 3500)` → `#btnMain2` を `ClickTwiceWhileSendingAsync(dlg, …)` で 2 回押す | **確認を出す送信の応答が届くと、確認ダイアログが 1 つ出て（`#AjaxYesNoPseudoDialog` が 1 件）、その時点の POST は 1 件**（2 回目は止められた。OrdTfDetail の 27 と同じ）。DB：変わっていない（RowVersion = 1・P1 = 7）。続けて `AnswerAsync(dlg, yes: true)` → 子画面が閉じ、親の一覧の `#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行だけ。**POST の合計 = 2**（確認を出す 1 件と「はい」の 1 件）。DB：ShippedDate が NULL・RowVersion = 2・P1 = 10・P2 = 5 | 取消は 2 回のポストバック（確認を出す送信と、「はい」の後処理）。確認が何回出るかを見ない（ケース 1）でなく、**確認が 1 回だけ出て POST が 1 件**を見る（OrdTfDetail の 27） |

**古い完了メッセージが次の画面に残らない**：ケース 3 は完了メッセージを Session の「一度だけ取り出す」入れ物（一覧：`OrdTfListState`、詳細：`OrdTfDetailNotice`）で運ぶので、「運んだ後、取り出す前に、別の画面へ戻す分岐（詳細の `ERR-NOTFOUND`。**今は取り出した情報行を捨てる**）」で、古いメッセージが次に開いた画面に出ることがある（17 回目の MC-2 と同じ型。**今の詳細の分岐は、取り出した情報行を一覧へ移さず捨てるので、DEC-ORD-91 に反する**）。**画面の結果だけで確かめる**（仕組みは固定しない）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| SH-54 | 確定・取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない（TestCase：`確定`／`取消`） | EV-ORD-402 手順 9・EV-ORD-403 手順 9, EV-ORD-205 手順 2, EV-ORD-201（`ERR-NOTFOUND`）, F-4, DEC-ORD-28・52・**91**, 規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない） | `確定`：`Es` と、同じ K の受注 o2（未出荷。`Es` の形。明細なし）。`取消`：`Es 出荷済` の o と、同じ K の o2（出荷済。同じ形） | 一覧で K を検索 → o の受注 ID のリンクを押す（詳細。`#orderId` = o）→ ダイアログを開く → `確定`：`FillShipAsync(dlg, "2198-05-01", S1, "20")`／`取消`：入力なし → **`dlg.RouteAsync("**/*", …)` で、子画面の POST のうち、`確定` は 1 回目、`取消` は 2 回目（1 回目は確認を出す送信。「はい」の後の POST）だけを捕まえる**：ハンドラの中で `var r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });`（サーバに確定・取消をコミットさせる）→ `TestData.DeleteOrder(o)` → `await route.FulfillAsync(new RouteFulfillOptions { Response = r });`。それ以外の要求は `route.ContinueAsync`。→ `確定`：`#btnMain1`／`取消`：`AskCancelAsync` → 「はい」→ 子画面が閉じたら、親の一覧が表示され、o2 の行の受注 ID のリンクを押す → 詳細が表示されたら `#btnBack` | 確定・取消は成功した（DB：`確定`＝P1 = 7・P2 = 3、`取消`＝P1 = 10・P2 = 5）。**子画面が閉じ、親が一覧になる**（`#orderList` が見え `#orderId` は無い。再読み込みで受注が無いので `ERR-NOTFOUND`）。`ExpectRowsAsync(親の #messageArea, ErrorRow(MsgNotFound), InfoRow(完了の文言))` の 2 行（エラー → 情報。`確定`は「受注 ID nnn の出荷情報を更新しました。」、`取消`は「受注 ID nnn の出荷を取り消しました。」）。`#CustomerID` = K。**o2 の詳細（`#orderId` = o2）の `#messageArea` が空**（`ExpectNoRowsAsync`。o の完了メッセージが残らない）。`#btnBack` の後の一覧の `#messageArea` も空 | 捕まえる POST が `取消` は 2 回目。route は子画面に付ける（親の送信は子画面が閉じた後に始まるので、route を通らない）。**今の WF の詳細の分岐は完了の情報行を捨てる**ので、実装の前は完了の情報が一覧に出ず落ちる（段 4 の仕事） |
| SH-55 | 閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND | EV-ORD-404 手順 2, EV-ORD-205 手順 2, EV-ORD-201（`ERR-NOTFOUND`）, F-4, DEC-ORD-28, 規約：同時に当たるメッセージ | `Es` と、同じ K の受注 o2（未出荷。明細なし） | 一覧で K を検索 → o のリンクを押す（詳細）→ ダイアログを開く →（テストが `DeleteOrder`：o）→ `CloseDialogAsync` | 子画面が閉じる。親が一覧になる（`#orderList` が見え `#orderId` は無い）。`ExpectRowsAsync(親の #messageArea, ErrorRow(MsgNotFound))`（1 行。閉じるは更新しないので、ほかのメッセージは出ない）。`#CustomerID` = K、`#totalCount` =「全 1 件」、o の行が無く o2 の行がある | 同じ |

- 追加：**E2E 61 メソッド**（表の SH-01〜SH-61。SH-05・SH-24・SH-54・SH-58 は TestCase 2 件ずつで、実行数は 65。段 2 の報告で実数を書く）。**既存のケースの変更は 3 章の 1 か所**。
- **すべて作る**（決定 A・B は答えが出た）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| B層（検証の全項目・在庫の加減算・版数・DB の状態と表示時点の別の食い違い・不足の列挙など） | 作成済みの B層のテスト。この回は B層を変えない |
| `ERR-DB`・`PRE-DB`・システム エラー | `DEC-CMN-07`：定めない |
| 項目単位の検証の文言・数値の上限と桁・出荷日が `1753/01/01` より前・取消の加算で在庫が `smallint` を超える | DEC-ORD-56（定めない） |
| 在庫が NULL の商品の確定・取消・受注日が NULL の受注の確定・不足の商品名を列挙するときの区切りと並び | DEC-ORD-62・63・61（定めない） |
| 未出荷の受注の取消（`ERR-BIZ`）の E2E | `B02` は未出荷で非活性で、画面の操作からは起こらない。B層 `OrdTfShipCancel_未出荷の受注はERR-BIZ` で確かめる |
| 確定の更新件数が 0 件（`EV-ORD-402` 手順 6 の分岐） | 手順 3 で行を取得した後は、順次の呼び出しでは起こらない。B層で確かめる |
| 呼び出し元（画面 ID）・受注 ID が無い・不正（`PRE-PARAM`） | 本文に扱いが無い。`DEC-ORD-21` と同じ（定めない） |
| **子画面を、ウィンドウの ×・Alt+F4・ブラウザの戻るなど、B03（`#btnShipClose`）以外で閉じる／離れる** | 仕様の経路は B03（`EV-ORD-404`）だけで、ほかの経路の振る舞いは本文に無い。**ケース 3 の作りでは、子画面が閉じれば経路に依らず親が再読み込みされる**（0 章の 3）。テストは固定しない |
| 子画面のウィンドウの大きさ・位置・タイトル | 仕様に無い（`FxDefaultBusinessDialogStyle` の既定値〔app.config 34 行〕。0 章） |
| 親が覆われている間に親の要素を操作できないこと（`.dialog-mask` の中身の挙動） | フレームワークの機能（`Fx_DialogMaskOn`）。テストは覆われていること（`.dialog-mask` が 1 件以上）だけ確かめる（SH-04・SH-06） |
| ※ SH-56（5桁の年）が Playwright で作れない場合 | 段 2 で確かめ、作れなければここに理由を書く（今は「作る」） |
| 行の `button.btn-ship` を、子画面が開く前に連打したとき（サーバ側で開く作りなら、隠しのポストバック）の二重送信 | 仕様に無い。ダイアログを開くだけ（機能トランザクションでない遷移のボタン）。OrdTf の `OrdTfOpen` と同じ扱い |
| ポップアップ ブロックの下で子画面が開くか | **E2E で確かめられない（人の目の確認。任意）**：Playwright の Chromium はポップアップ ブロックを再現しない。クリックの中で開く作りに決めた（決定 4）ので、人が Chrome・Edge の既定の設定で見る |
| 配送管理の出荷追跡画面（`SC-SHP-04`）から | 対象の仕様の範囲外 |
| 確定・取消の CSRF 対策、分離レベル、在庫の更新が `UnitsInStock ± Quantity` の SQL の加減算か | 仕様に無い（`QUALITY.md` 4 節のレビューの観点）／境界から観測できない |
| 編集（登録）の保存の後に受注が消えていたときの一覧の 2 行（`DEC-ORD-92`） | 編集の保存の流れで、この回の範囲（出荷）の外（指示：編集の E2E のケースは足さない）。実装は詳細の ERR-NOTFOUND の分岐を、情報行を絞らず移す作りにして満たす |

## 6. 仕様の決定（人に上げた。**2 件とも答えが出た**）

本文（`EV-ORD-108`・`205`・`401`〜`404`、`SC-ORD-04`、`HLD/Common.md`、`HLD/UI_FlowList.md` F-5、`TableSchema`）と決定記録（`DEC-CMN-01`〜`15`・`DEC-ORD-01`〜`92`）、規約（`cmn-framework.md`「画面共通」・「WebForms」）を合わせて読み、**どれにも決まりが無く、期待が変わるもの**を上げた。ケース 1 の決定 1〜3（決まった）は、同じ読みを使い、決めなおさない。ケース 2 の 3 回目の決定 1〜15 は、決定記録（DEC-ORD-50〜63）か規約（決定 1＝ダイアログのメインボタン）に入っているので、同じ読みを使う（6.1）。**決定 A は規約の適用**（記録先は決定のレポート）。

| # | 仕様の ID | 問い | 選択肢（間引かない） | 推奨と理由 | 影響するケース | 答え |
| --- | --- | --- | --- | --- | --- | --- |
| A | `HLD/UI_FlowList.md` F-5（「ダイアログは元画面の上に重ねて表示し、閉じたときは元画面へ戻って一覧を再読み込みする」）、規約「画面共通」（ダイアログも「画面」）、規約「WebForms」（子画面表示は `ShowModalScreen`）、`OrdTfShipCase13`「ダイアログの作り」 | ケース 3（Web Forms）のダイアログを、規約どおり `ShowModalScreen` で作ると、**子画面は元画面の上に重なる部品でなく、別のブラウザ ウィンドウ（ポップアップ）になり、元画面はマスク（`.dialog-mask`）で覆われ、子画面が閉じると元画面がフォームを送信して後処理（`UOC_ModalDialog_End`）に入る**（0 章の確かめ：サンプルの「画面１（dialog）」ボタンを実際に開いた）。F-5 の「重ねて表示」を、これで満たしたと読むか | 1. **満たしたと読む**（別のウィンドウ＋親のマスクを、「元画面を操作できない形で上に出す」ダイアログとみなす。閉じたら親が再読み込みされるのは、フレームワークが保証する。**ただし、サーバ側の処理の後に開く作り〔`ShowModalScreen`〕は、ページの読み込みのときの `window.open` になり、ブラウザのポップアップ ブロックに止められうる。避けるには、クリックの中で開く `GetScriptToShowModalScreen`〔`OnClientClick`〕にする。E2E〔Playwright〕はブロックを再現しない**）／ 2. **満たさないと読む**：ケース 3 も元画面の中に重ねる作り（`ShowModalScreen` を使わず、ページの中の `div` を出す・ブラウザ組み込みの `dialog`・Bootstrap の modal・`iframe` に子画面を載せる、など）にする。規約「WebForms」の「子画面表示は `ShowModalScreen`」から外れるので、**規約の改訂（例外）も要る** ／ 3. 定めない（ケース 3 の E2E は、ダイアログが開く・閉じる・内容・結果だけを確かめ、「別のウィンドウか重ねるか」「親がマスクで覆われるか」は期待にしない） | **1**。規約「WebForms」が `ShowModalScreen` を指定し、スキル `opentouryo-webforms-dialog` が同じ。F-5 の本質（元画面を操作できない状態で出し、閉じたら元画面の一覧・詳細を再読み込みする）はフレームワークが満たす。2 はフレームワークの作りに逆らい、仕様の `ShowModalScreen` 指定と食い違う。3 は SH-04・SH-06（元画面が残る・覆われる）を空にし、F-5 の確かめが弱くなる。1 でも、E2E は別のウィンドウを `RunAndWaitForPopupAsync` で扱える（確かめた） | **SH-01〜SH-61 のほぼ全部**（ダイアログを開く・閉じる・確かめるのすべて）。特に SH-04・SH-06（元画面が残る・親が `.dialog-mask` で覆われる＝選択肢 1・3 で内容が変わる）、SH-16・SH-17・SH-33・SH-44・SH-54・SH-55（子画面が閉じる経路）、1.1・1.2・1.3（契約）。答えが 2 なら、ケース 3 の契約・テストを全面的に書き直す。3 なら、SH-04・SH-06 の「覆われる」「ウィンドウが 2 件」「URL のパス」を外す | **GO：1（満たしたと読む）**。決めた者：代行（決定のレポートの決定 4。規約の適用）。**開き方はクリックの中で開く `GetScriptToShowModalScreen`**（サーバの往復の後に開く `ShowModalScreen` は、ポップアップ ブロックに止められうるので使わない。(b) で後処理や一覧の各行のボタンが作れないと分かったら、計画の段で上げる）。E2E は元画面が残り・マスクで覆われ・URL が変わらないこと（SH-04・SH-06）を期待にし、ブロックの下で開くかは人の目の確認（任意）に回す |
| B | 規約「画面共通」（日付の入力。「WebForms のように確認をサーバが出し、項目が空で描き直される作りでも、黙って消さない」）、`EV-ORD-403` 手順 1、決定 1（取消は止めない） | 出荷日が入力途中（`validity.badInput`）のまま出荷取消（`#btnMain2`）を押し、確認で「いいえ」を選んだとき、出荷日の欄をどう見せるか。ケース 3 の確認はサーバが出す往復で、入力途中の値は空として送られ、描き直しで欄が黙って空になる（決定 1 が決めたのは「はい」の経路だけ） | 1. 規約どおり、出荷日の直下に形式の違反を出す（黙って消さない。欄は空でもよい）／ 2. 入力途中の値を残す（往復の前に script が値を保つ。ブラウザの入力途中の値は script で保持しにくい）／ 3. 定めない（期待にしない） | 1。規約の文言そのもので、実装も単純（往復の後に、送る前の入力途中の印から違反を出す）。2 は技術的に難しい | SH-61（答えが出たら作る。入力途中 → `#btnMain2` → 確認 → 「いいえ」→ 期待：1 なら `#shipShippedDateError` が空でなく `text-danger`、子画面に留まり、`#btnMain2` は押せる、DB 変更なし）。SH-59（「はい」）は影響しない | **GO：1（出荷日の直下に形式の違反を出す。黙って消さない）**。決めた者：代行（決定のレポートの決定 5。規約の適用。17 回目 OrdTfEditCase13 の決定 9 と同じ作り）。SH-61 を足した |

### 6.1 決定を待たずに決めたこと（本文・決定記録・規約から読めるので、期待にした）

- **ダイアログのメインボタン**：規約「画面共通」が、ダイアログのメインボタンはダイアログのフッタ部に 5 つ、閉じるは遷移だけでメインボタンに含めないと書く。子画面は `footerScreen.master` の別のページなので、**マスタの `#btnMain1`〜`#btnMain5`** と、別に `#btnShipClose`（`#footer-buttons` の外）。ケース 1・2 と同じ読みで、決定に上げない。
- **取消の確認は YES/NO 擬似ダイアログ（`ShowYesNoMessageDialog`）**：規約「WebForms」が確認ダイアログに `ShowYesNoMessageDialog` を指定する（規約の適用）。確認を出す送信は、DB を読まず書かない。
- **B01 は出荷済でも活性**（`EV-ORD-401` 手順 6-3。ケース 1・2 と同じ）。
- **出荷の確定・取消では `ERR-NOTFOUND` は子画面が閉じ、一覧へ**（DEC-ORD-52。詳細から開いた場合も一覧へ）。**詳細から開いて確定・取消が成功した後に消えていたら、エラー → 情報の 2 行**（DEC-ORD-91）。
- **完了メッセージと 0 件の知らせ・警告が重なるとき**は、規約が決める（両方出す。エラー → 警告 → 情報。DEC-CMN-10）。
- **`EV-ORD-404` は、入力途中の値があっても確認を出さず閉じ、親を再読み込みする**（検証内容なし。規約：入力を捨てる送信は止めない）。
- **出荷日が入力途中でも、取消は止めない**（ケース 1 の決定 1 の答え：GO）。子画面の script が止めるのは `#btnMain1` の押下だけ。
- **確認の「はい」の後の取消を止めない**：入力途中の日付があっても、確認の後のポストバックは止めない（SH-59。決定 1 の読みの Web Forms での適用）。
- **子画面のウィンドウを閉じる経路は、フレームワークが親の後処理に入れる**（0 章の 3）。本文が決める経路は B03 だけなので、×・Alt+F4 の振る舞いは期待にしない（5 章）。

### 6.2 実装の決定（人に上げない。計画に書く）

- 子画面の開き方は、**クリックの中で開く `GetScriptToShowModalScreen`（`OnClientClick`）に決まった**（決定 4。サーバの往復の後に開く `ShowModalScreen` は使わない。後処理や行のボタンが作れなければ計画の段で上げる）。受注 ID の渡し方（クエリ文字列か Session。**Session に入れる値は直列化できること**）、行のボタンから親をポストバックする見えない送信元の作り（`OrdTfOpen` と同じ型）。
- 子画面を閉じる呼び方（サーバの `CloseModalScreen` か、クライアントの `window.close()`）。閉じるボタン（`#btnShipClose`）の作り（日付の検査・`Fx_OnSubmit` の対象にしない）。
- 親の終わりの処理（`UOC_ModalDialog_End`）の作り：一覧は `OrdTf.aspx?back=1`、詳細は `OrdTfDetail.aspx?id=` へ Redirect（GET）。**完了メッセージを運ぶ入れ物は、一覧は `OrdTfListState.PutMessage(InfoKey, …)`、詳細は `OrdTfDetailNotice.Put(false, …)`**。詳細の ERR-NOTFOUND の分岐は、取り出した情報行を一覧の InfoKey へ移す（DEC-ORD-91・92）。
- `RowVersion` と「表示時点の出荷済／未出荷の別」の保持の方法（ViewState か Session か）。どちらでも B層は DB の行で検証する（DEC-ORD-60）。`ERR-CONFLICT` の再表示では、ViewState の入力値を DB の値で上書きする。
- 取消の確認の実装：`#btnMain2` の 1 回目のポストバックで `ShowYesNoMessageDialog` を出し、`UOC_YesNoDialog_Yes_Click` で `OrdTfShipCancel` を呼ぶ（`FxButtonhistoryMaxQueueLength` = `100`・app.config 45 行で、後処理が `ButtonID` を判別できる）。
- 日付の入力途中の判定（`validity.badInput`）と、止めるときに `Fx_OnSubmit` を呼ばない順序（規約）。**止める対象は `#btnMain1` の押下だけ**（取消・「はい」・閉じるは止めない）。
- 子画面は `ValidateRequest="false"`（`Web.config` は変えない）。顧客名・DB の文字列・エラーの文は、`Label` に入れる前にエンコードする。
- 在庫の更新の SQL・D層は変えない（B層は作成済み）。

## 7. 段 2 の確かめ方（予定）

- **Red**：実装が無い HEAD（`OrdTfShip.aspx`・`button.btn-ship`・`#btnShip` が無い）で、E2E が **`Expect` の失敗**で落ちること（`button.btn-ship`・`#btnShip`・「操作」の見出しの `Expect` で落ちる。ビルドや `TimeoutException`・`RunAndWaitForPopupAsync` のタイムアウト・操作の失敗で落ちるのは Red ではない。**ポップアップを待つケースは、押す前に `Expect(button).ToBeVisibleAsync` で、ボタンが無いことを `Expect` の失敗にする**）。**最初から通りうるケースは無い**（すべてダイアログまたは追加のボタンを前提にする）。通るケースがあれば、実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめる（戻したファイルは更新時刻を今にしてから流す。TESTING.md 4）。
- **既存のケース**：`OrdTfScreenTests`（`初期表示_一覧とページ情報` は 3 章の期待で落ちる。ほかはすべて通る）、`OrdTfDetailScreenTests`・`OrdTfEditScreenTests` は変えずに通る。段 2 では、足した 1 行以外の既存の期待を変えていないことを `git diff` で確かめる。
- **SH-54 の仕掛け**：段 2 にはダイアログの実装が無く確かめられない。**段 4 の実装の後に、SH-54 が仕掛けどおり（`FetchAsync` → `DeleteOrder` → `FulfillAsync`）に受注を消して ERR-NOTFOUND の経路を通ることを確かめる**。**足した確かめが効くこと**：実装を一時的に、詳細の ERR-NOTFOUND の分岐が取り出した完了の情報行を捨てる作り（今の作り）に戻して、SH-54 が落ちる（一覧に完了の情報が出ない）ことを見る（戻したファイルは更新時刻を今にしてから流す）。
- **子画面の route**：`dlg.RouteAsync` は子画面が開いた後に付ける（`RunAndWaitForPopupAsync` の戻りを受け取ってから）。SH-52・SH-53・SH-54・SH-60 は、子画面の最初の読み込み（GET）を route が通らないことを前提にする（POST だけ数える・捕まえる）。
- **テストを流す前後**に `scripts/db-counts.ps1` を流し、始めの値と比べる。E2E は新しいクラス `OrdTfShipScreenTests` のあとに、`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests` を、**アプリのプロセス（`iisexpress`）が残っていないこと**を確かめてから流す。全件の流しでは、時間・結果・揺れの有無・ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet`・ブラウザ）との重なりを 0 件でも報告する。**ポップアップを開くので、ブラウザのプロセスが残っていないことも確かめる**。
