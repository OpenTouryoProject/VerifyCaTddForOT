# 計画：受注管理の残りを作り終える・ケース 2（MVC_Sample_Core。A の P 層。C は期待を足すだけ）

対象の仕様：[docs/spec/test3-testfirst-OrdTfComplete.md](../spec/test3-testfirst-OrdTfComplete.md)（A・C）。テスト仕様：[docs/spec/test3-testfirst-OrdTfComplete-mvc-core-tests.md](../spec/test3-testfirst-OrdTfComplete-mvc-core-tests.md)（NorthwindDbSampleSpec@529ce4d）。ケース 1 の計画：[test3-testfirst-OrdTfComplete-mvc.md](./test3-testfirst-OrdTfComplete-mvc.md)（P 層の作りの参考）。
テストは変えない（段 2 のとおり。`MVC_Sample_Core/MVC_Sample.E2ETests/` は編集しない）。

## 使うスキル
- `opentouryo-layer-p-mvc`（アクションメソッド・`ValidateAntiForgeryToken`・多重クリックの抑止の `Fx_OnSubmit`・`formnovalidate`・UOC は無い）
- `opentouryo-mvc-crud-screens`（本文のボタンとフッタの 5 ボタンの置き分け）
- `opentouryo-app-design`（設計事項の漏れ防止。下の表）
- `opentouryo-comment-convention`（更新履歴。ビューと .cs は UTF-8 BOM のまま）

## 設計事項の確かめ（`opentouryo-app-design`）
| 事項 | この変更での扱い |
| --- | --- |
| レイヤ分割 | P 層だけ（`OrdTfController.Clear`・`Index.cshtml`）。B 層（`OrdTfSearch` の呼び出し）・D 層・SQL は変えない。P 層から D 層を呼ばない |
| 例外・エラー | 検証は無い（EV-ORD-103）。前の検索のエラーは出さない（DEC-CMN-16。要求ごとにモデルを作り直す） |
| トランザクション | 読み取りの検索だけ（今の `ExecuteSearch`。分離レベルは今のまま） |
| セッション・状態 | Session の `OrdTfListState` を `SaveState` で条件なし・既定の並び・1 ページ目にする。hidden の `P*` も同じ。TempData には触れない（DEC-CMN-17） |
| セキュリティ（状態を変える要求） | `POST /OrdTf/Clear` に `[ValidateAntiForgeryToken]`（ビューのフォームに `@Html.AntiForgeryToken()` は既にある）。GET で状態を変えない |
| 画面設計・遷移 | 条件クリアは入力支援のボタン＝メインボタンに含めず、検索条件領域（`#searchArea`）に置く。フッタの 5 つ（`#btnMain1`〜`5`）は変えない |
| 二重送信・入力検証 | 画面の script の submit ハンドラの「検索以外」の枝（`Fx_OnSubmit()`）を通す。`#btnClear` は検証の対象に入れない・`formnovalidate`（5 桁の年・入力途中の値が残っても止められない） |
| 国際化・ログ・認証 | 変えない（`[Authorize]` のコントローラのまま） |

## 対象ファイル
- 直す：`MVC_Sample_Core/MVC_Sample/Controllers/OrdTfController.cs`（`Clear` を足す）、`MVC_Sample_Core/MVC_Sample/Views/OrdTf/Index.cshtml`（`#searchArea` と `#btnClear`）。
- 足さない：新しいファイル・SQL。B 層・`Shared/`・`Report.cshtml`・`_Layout.cshtml`・共通の JS・親クラス 1・2 は変えない。C は期待を足すだけ（作りは変えない）。

## A：条件クリア（P 層）
1. **アクション** `POST /OrdTf/Clear`（`[HttpPost][ValidateAntiForgeryToken]`、`async Task<IActionResult>`）。引数は取らず、**POST の入力値（モデル）を使わず**、要求ごとにモデルを作り直す。
2. 動き（`Index` と同じ初期状態）：出荷状況を「すべて」、`BuildChoices`、`Retain`（条件はすべて未指定）、`ExecuteSearch(model, 1)`（`PSortColumn` は null＝既定、ページ 1）、**`SaveState`**、`Display`（`ModelState.Clear()` 済み）。TempData は読まない・足さない。
3. **ビュー**：条件の 2 つの `row` を `<div id="searchArea">` で包み、その中の最後に `#btnClear`（`type="submit"`、`form="OrdTfForm"`、`formnovalidate`、`formaction="@Url.Action("Clear")"`、表示名「条件クリア」）を置く。結果（`#orderList`・`#totalCount`・`#pageInfo`・`#pageNo`）と `#footer-buttons` は領域の外。`#btnClear` は見えない検索ボタン（`#btnSearchImplicit`）より後ろ（入力欄の Enter は検索のまま）。
4. **script**：変えない。`#btnClear` は `btnMain1`・`btnSearchImplicit` ではないので、既存の「検索以外の送信」の枝で `Fx_OnSubmit()` を呼び、false なら `preventDefault` する。
5. フッタの `FooterButtonsSection` は変えない。

## 手順
1. 上のとおり直す。更新履歴を足す。BOM・改行は保つ。
2. `dotnet build`（MVC_Sample_Core の Web プロジェクトとテストのプロジェクト）。Core の `.cshtml` は build でコンパイルされる。
3. E2E を、クラスごと（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`）に 1 回に 1 つだけ起動して流す（起動の前に `dotnet run`・testhost・dotnet test と外の E2E〔`C:\MultiPurposeAuthSite`〕が無いこと。外が動いていたら起動せず待つ。30 分まで）。件数は流す前後に `scripts/db-counts.ps1`。
4. 壊す確かめ（`Clear`・ビューから 1 か所ずつ欠き、狙ったケースが落ちることを見て戻す。戻したら更新時刻を今にし `git diff` で確かめる）。テスト仕様に書く。
5. 実装を読んで確かめる（レビュー）：`Clear` の `ValidateAntiForgeryToken`、`#btnClear` が見えない検索ボタンより後ろ、`formnovalidate`、`#btnClear` が検索の検証の枝に入っていないこと。

## 仮
なし。
