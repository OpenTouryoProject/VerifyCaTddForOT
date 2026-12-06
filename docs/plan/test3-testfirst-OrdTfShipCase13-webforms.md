# 計画：出荷ステータス更新ダイアログ（SC-ORD-04）・ケース 3 OrdTfShipCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：NorthwindDbSampleSpec@348509b（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfShipCase13-webforms-tests.md](../spec/test3-testfirst-OrdTfShipCase13-webforms-tests.md)（段 2 承認済み・Red のコミット 3074f06）、決定のレポート：[decisions](../spec/test3-testfirst-OrdTfShipCase13-decisions.md)（決定 1・3・4・5）。
形の参考：ケース 1 の計画（[MVC](./test3-testfirst-OrdTfShipCase13-mvc.md)）の振る舞い、Web Forms の既存の画面（`OrdTfDetail`＝YES/NO 確認・Session で運ぶメッセージ・ViewState、`OrdTfEdit`＝日付の入力途中の検査・`ValidateRequest="false"`）。

## 1. 作るもの（P層だけ。B層・SQL・`Shared\` は変えない。B層の `OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel` は既存）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `OrdTfShip.aspx` が無い | 子画面 `Aspx\OrdTf\OrdTfShip.aspx`（`.cs`・`.designer.cs`。`footerScreen.master`）。表示・確定・取消（YES/NO 確認）・閉じる |
| 2 | 一覧に「操作」列が無い | 10 列目「操作」（`BoundField`）と各行の `button.btn-ship`（出荷済は「出荷変更」＝DEC-ORD-50）。押すとクリックの中で子画面を開く（`GetScriptToShowModalScreen`） |
| 3 | 詳細に出荷更新が無い | `#btnShip`（`WebCustomButton`。`#detailList` より前。`OnClientClick` で子画面を開く） |
| 4 | 子画面を閉じた後の親の後処理が無い | 一覧・詳細に `UOC_ModalDialog_End`：一覧は `OrdTf.aspx?back=1`、詳細は `OrdTfDetail.aspx?id=` へ Redirect（`FxRedirect`。GET で終える） |
| 5 | 詳細の ERR-NOTFOUND で、持たせた完了の情報が捨てられる（DEC-ORD-91・92） | `OrdTfDetail.UOC_FormInit` の NOTFOUND の分岐で、取り出した情報行を `OrdTfListState.PutMessage(InfoKey, …)` へ移す |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfShip.aspx`（新規） | `ValidateRequest="false"`（送料の `<` を受ける）。`#messageArea`（子画面が自分で置く）、`#shipOrderId`・`#shipStatus`・`#shipCustomerName`・`#shipRequiredDate`（`asp:Label`）、`#shipShippedDate`（`TextBox TextMode="Date"`）・`#shipShipVia`（`DropDownList`）・`#shipFreight`（`TextBox`）、項目の直下 `#shipShippedDateError`・`#shipShipViaError`・`#shipFreightError`（`asp:Label` `text-danger`）、`GridView #shipStockList`（見出しは thead。`BoundField` の `ItemStyle CssClass` で `.ship-product`・`.ship-qty`・`.ship-stock`、不足の行は `table-danger`）、`#btnShipClose`（`WebCustomButton`。`#footer-buttons` の外＝コンテンツの末尾）。画面の script：`#btnMain1`・`#btnMain2` の click を捕捉の段階で受け、出荷日の入力途中・`yyyy-MM-dd` に合わない値を見つけて hidden `dateBad` で送る。`#btnMain1` だけは、該当すれば止めて `#shipShippedDateError` に形式の違反を出す（`Fx_OnSubmit` を呼ばない）。取消・閉じるは止めない（決定 1） |
| `...\OrdTfShip.aspx.cs`・`.designer.cs`（新規） | `MyBaseController`。受注 ID・呼び出し元（`from=list｜detail`）はクエリ。受注 ID・RowVersion・表示時点の出荷済／未出荷・呼び出し元・取消の確認の前の入力途中の日付の印は **ViewState** で持つ（Session にしない。B層は DB の行を正とする＝DEC-ORD-60）。`UOC_FormInit`：`OrdTfShipInit` を呼んで表示、NOTFOUND なら `PutMessage(ErrorKey)` ＋ `CloseModalScreen()`。`btnMain1`：`OrdTfShipSave`。`btnMain2`：確認を出すだけ（DB に触れない。`ShowYesNoMessageDialog`）。`UOC_YesNoDialog_Yes_Click`：`OrdTfShipCancel`。`No`：入力途中の日付があれば項目の直下に形式の違反（決定 5）。成功は完了メッセージを持たせて `CloseModalScreen()`（一覧から＝`OrdTfListState.PutMessage(InfoKey)`、詳細から＝`OrdTfDetailNotice.Put(false, …)`）。ERR-NOTFOUND は同じく一覧へのエラー＋ `CloseModalScreen()`。ERR-CONFLICT は最新で組み直し（入力は捨てる）、検証の違反・ERR-BIZ は入力を残す。`btnShipClose`：`CloseModalScreen()`。出力はエンコード（`Label` に入れる DB の文字列は `HtmlEncode`、メッセージ領域も同様） |
| `...\OrdTf.aspx`・`.cs` | 10 列目「操作」の `BoundField`。`ShowList` で各行の 10 番目のセルに `<button type="button" class="btn btn-sm btn-outline-primary btn-ship" onclick="…">` を入れる（`onclick` は `GetScriptToShowModalScreen("~/Aspx/OrdTf/OrdTfShip.aspx?id=n&from=list") + "; return false;"` を属性エンコード）。`UOC_ModalDialog_End` で `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")`（保持された一覧状態で再検索。DEC-ORD-51）。子画面のウィンドウの大きさは、マスタの hidden `NormalScreenStyle` に config の `FxDefaultNormalScreenStyle` を入れる（`GetScriptToShowModalScreen` は起動用の script だけを返し、この hidden を設定しないため） |
| `...\OrdTfDetail.aspx`・`.cs` | `#btnShip`（上部の `div` に `btnEdit` と並べる）。`OnClientClick` を `Show` と `UOC_FormInit_PostBack` で設定（`from=detail`）。`UOC_btnShip_Click` は結線のための空の実装（`return false` で送信されない）。`UOC_ModalDialog_End` で `FxRedirect(詳細の URL)`。NOTFOUND の分岐で情報行を一覧へ移す（#5） |
| `WebForms_Sample.csproj` | `OrdTfShip.aspx` を `Content`、`.cs`・`.designer.cs` を `Compile`（`DependentUpon`）に足す |
| テスト（`WebForms_Sample.E2ETests\`） | **変えない** |

- **実装の決定（作り方。人に上げない）**
  - **開き方（決定 4）**：クリックの中で開く `GetScriptToShowModalScreen`（`OnClientClick`／`onclick`）。子画面を閉じたのを見張る処理（`Fx_SetWatcherOfBusinessModalScreen`）は、`Fx_ShowModalScreen` の中で仕掛けられ、親が子画面を開いた後に再送信（ポストバック）しない作りなので切れない。**(b) で後処理も一覧の各行のボタンも作れる**ので、計画の段で上げることは無い。
  - **子画面の閉じ方**：`CloseModalScreen()`（サーバのポストバックの後、`Fx_CloseModalScreen` が cookie に `1` を入れて `window.close()`）。親は `window.closed` を見て SubmitFlag = 4 で送信し、`UOC_ModalDialog_End` が走る。ボタン履歴（`Buttonhistory_Stack`）は親の画面 GUID で共有され、子画面の初回表示で 1 件積み、ボタンの押下で入れ替わるので、`UOC_ModalDialog_End` の `Pop`・`Peek` は成り立つ。
  - **確認（取消）**：`btnMain2` の 1 回目のポストバックは確認の表示だけ（DB を読まず書かない）。「はい」＝ `UOC_YesNoDialog_Yes_Click` が取消を実行する。入力途中の日付は、確認の前の送信で hidden `dateBad` として受け、ViewState に印として持つ（「いいえ」の後に項目の直下へ形式の違反を出す）。
  - **完了メッセージ**：子画面は呼び出し元（`from`）で持たせ先を分ける（一覧＝`OrdTfListState` の情報、詳細＝`OrdTfDetailNotice`）。親は Redirect で再読み込みされるので、子画面の POST は再送されない。
  - **要求の検証**：子画面の `.aspx` に `ValidateRequest="false"`（`Web.config` は変えない）。出力は必ずエンコード。
  - **分離レベル**：`ReadCommitted`（既存の `Iso`）。`BusinessApplicationException` は `catch` しない（B層が `ErrorFlag` に変える）。
  - **二重送信**：`FxDoubleTransmissionCheck`＝on（`app.config` の `FxDoubleTransmissionCheck`）に任せる（独自の印は作らない）。
  - **日付の検査の置き場所**：画面の script（子画面の `.aspx` の `cphFooterScripts`）。OrdTfEdit と同じ型（`Fx_OnSubmit` の前に止める）。
- 直さない範囲：`footerScreen.master`・`common.js`・CSS・`app.config`・`Web.config`・親クラス 1・2、B層・SQL・`Shared\`、ケース 1・2。
- 新規・変更の `.cs`・`.aspx`・`.designer.cs` は UTF-8 BOM。ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項

`opentouryo-layer-p-webforms-screen`、`opentouryo-layer-p-webforms-event`、`opentouryo-webforms-dialog`、`opentouryo-p-call-business`、`opentouryo-exception`、`opentouryo-test-e2e-web`、`opentouryo-comment-convention`、`opentouryo-app-design`。設計事項（レイヤ分割・トランザクション・Dao・設定・親クラス）は変えない。セッション・セキュリティ：状態を変える操作は B層で DB の行を正として検証（表示時点の値を信用しない）。Session に入れる値は直列化できる文字列（StateServer）。出力のエンコード。

## 4. 手順

1. `scripts/db-counts.ps1`（基準：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。
2. 上を作る。MSBuild で `WebForms_Sample.csproj` を組み、`aspnet_compiler` で `.aspx` を確かめる。BOM・制御文字を確かめる。
3. E2E をクラスで分けて流す（`OrdTfShipScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`）。揺れは待ちを延ばさず単独で流し直す。
4. SH-54 の確かめ：詳細の NOTFOUND の分岐を一時的に今の作り（情報行を捨てる）へ戻して SH-54 が落ちることを見る（戻したファイルは更新時刻を今にして流す）。
5. 終わりに件数と残ったプロセスを確かめる。残ったデータは自分で消さず報告する。
6. テストのファイルは変えない（`git diff 3074f06 -- '*E2ETests*'` が空）。B層・`Shared\` は変えない（`git status`）。

## 5. 仮・未決

- 子画面を開いた後に親がポストバックしない作りにしたかは、E2E の「親の URL・画面が替わらない」（SH-04）で確かめる。
- 2 回開くケース（SH-37 など）の待ちは、`OpenByAsync` が付ける印（`window.__shipBefore`）が、2 回目の開く前に新しい親の画面に付け直されることを段 4 の流しで確かめる。
