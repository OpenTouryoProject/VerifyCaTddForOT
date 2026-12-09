# 計画：受注管理の残りを作り終える・ケース 3（WebForms_Sample ＝ net48 ASP.NET Web Forms）

対象の仕様：[docs/spec/test3-testfirst-OrdTfComplete.md](../spec/test3-testfirst-OrdTfComplete.md)（A だけ。B はケース 1 で 3 ケース共通の B 層に作った）。テスト仕様：[docs/spec/test3-testfirst-OrdTfComplete-webforms-tests.md](../spec/test3-testfirst-OrdTfComplete-webforms-tests.md)（NorthwindDbSampleSpec@529ce4d）。
テストは変えない（`WebForms_Sample.E2ETests/` は編集しない）。B層・SQL・`Shared\`・マスタページ（`footerScreen.master`）・共通の JS・CSS・親クラス 1・2 は変えない。

## 使うスキル
- `opentouryo-layer-p-webforms-event`（接頭辞 `btn` による Click の自動結線・`UOC_btnClear_Click` の命名・`.aspx` に `OnClick` を書かない）
- `opentouryo-layer-p-webforms-screen`（画面コード・`UOC_FormInit`／`UOC_FormInit_PostBack`・`GetMasterWebControl`）
- `opentouryo-comment-convention`（更新履歴の行）。`.aspx`・`.cs` は UTF-8 BOM のまま（既存ファイルの直しなので BOM・改行は保つ）
- `opentouryo-app-design`（設計事項の確かめは下の表）

## 対象ファイル
- 直す：`WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx`（`#searchArea` と `btnClear`）、`OrdTf.aspx.designer.cs`（`btnClear` のフィールドを手で足す）、`OrdTf.aspx.cs`（`UOC_btnClear_Click`・更新履歴）。
- 足さない：新しいファイル。

## 実装（テスト仕様 1.1・1.2）
1. **`.aspx`**：条件の 2 つの `row` を `<div id="searchArea">` で包み、その中の末尾に `<cc1:WebCustomButton ID="btnClear" ClientIDMode="Static" runat="server" Text="条件クリア" CssClass="btn btn-outline-secondary btn-sm" />` を置く。`#orderList`・`#totalCount`・`#pageInfo`・`#pageNo`・フッタ（`#footer-buttons`）の外・内には置かない（メインボタンにしない）。`OnClick` は書かない（接頭辞 `btn`〔`app.config` 9 行 `FxPrefixOfButton`〕で結線される）。マスタのフォームは `defaultbutton="btnMain1"` のままなので、Enter は検索（DOM の位置は関係しない）。
2. **`.designer.cs`**：`btnClear`（`WebCustomButton`）のフィールドを足す（`searchArea` はサーバ コントロールにしないので足さない）。
3. **`.cs` `UOC_btnClear_Click`**（`UOC_btnNew_Click` の後ろ）：
   - (1) `ClearMessages()`（経路 M・B：`#messageArea` の `InnerHtml`・項目の下のエラーの Label は ViewState で持ち越される。`DEC-CMN-16`・`DEC-CMN-17`）。
   - (2) 入力欄：`CustomerID`・`EmployeeID` は先頭の空白の選択肢（`SelectIfExists(.., "")`）、`OrderDateFrom`・`OrderDateTo` は空、`ShippedStatus` は `StatusValues[0]`（経路 I）。
   - (3) ViewState：`Retain("", "", "", "", StatusValues[0])`、`PSortColumn = ""`、`PSortDescending = false`（経路 V）。
   - (4) `ExecuteSearch(1)`：条件なしで今の検索をページ 1 で呼び、`ShowList`（`#pageNo` を今のページ番号で上書き＝経路 P）、`RetainPage`（`PPageNo`・`PTotalPages` と **Session の `OrdTfListState` の保存**＝経路 S）。検証はしない。
   - 戻り値は `string.Empty`（遷移しない）。
4. **経路 H**（`sortKey`・`openId`）は直さない（読むのは押す直前に画面の script が値を入れるハンドラだけ。テスト仕様 1.2・8 章）。
5. **更新履歴**：`.cs` のヘッダの表に 1 行。

## 設計事項の確かめ（`opentouryo-app-design`）
| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。B層は既存の検索 `OrdTfSearch` を条件なしで呼ぶ） |
| 例外・メッセージ | 新しい文言は無い。出し方：クリアの応答では、前の検索のエラー・戻ったときの知らせを出さない（`ClearMessages`）。0 件のときだけ `ShowList` が 0 件の知らせを足す |
| 共有情報（Session・ViewState） | クリアで ViewState の `P*` と Session の `OrdTfListState` を初期にする（上の 3） |
| 画面設計（ボタンの配置・遷移） | 入力支援のボタンなので、メインボタン（フッタの 5 つ）に含めず、検索条件の領域に置く（規約「画面共通」）。遷移しない |
| 二重送信・セキュリティ | `FxDoubleTransmissionCheck` = on（`app.config` 41 行）のまま。submit ボタンなので基底クラスがフォームの onSubmit に `Fx_OnSubmit` を付ける。CSRF は既存のボタンと同じ水準（`GET` で状態を変えない・DB を書き換えない） |
| 認証・ログ・国際化・コメント | 変えない。コメント規約は更新履歴の行だけ |

## 手順（確かめ）
1. 直す。Web アプリを MSBuild で組む。`aspnet_compiler` で `.aspx`・マスタを事前検証する。
2. E2E を、クラスごとに 1 つずつ、1 回だけ起動して全件流す（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`）。起動の前に iisexpress・testhost・dotnet test・vstest.console が残っていないこと、外の E2E（`C:\MultiPurposeAuthSite`）が動いていないことを確かめる。流しの前後に `scripts/db-counts.ps1`。
3. 壊す確かめ（テスト仕様 5 章の表）：`UOC_btnClear_Click` から 1 か所ずつ欠いて流し、狙ったケースが落ちることを見て戻す（戻したら更新時刻を今にし、`git diff` で確かめる）。落ちた例をテスト仕様 5 章の表の下に書く。
4. B 層は変えない（B 層のテスト・カバレッジは要らない）。

## 仮
なし。
