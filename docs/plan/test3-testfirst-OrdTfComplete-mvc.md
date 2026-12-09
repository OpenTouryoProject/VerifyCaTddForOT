# 計画：受注管理の残りを作り終える・ケース 1（MVC_Sample。B 層を含む）

対象の仕様：[docs/spec/test3-testfirst-OrdTfComplete.md](../spec/test3-testfirst-OrdTfComplete.md)（A・B）。テスト仕様：[docs/spec/test3-testfirst-OrdTfComplete-mvc-tests.md](../spec/test3-testfirst-OrdTfComplete-mvc-tests.md)（NorthwindDbSampleSpec@d535620）。
テストは変えない（段 2 のとおり。`MVC_Sample.E2ETests/`・`Shared/WSServer_sample.Tests/` は編集しない）。

## 使うスキル
- `opentouryo-layer-p-mvc`（アクションメソッド・`ValidateAntiForgeryToken`・多重クリックの抑止の `Fx_OnSubmit`）、`opentouryo-mvc-crud-screens`（フッタの 5 ボタンと本文のボタンの置き分け）
- `opentouryo-layer-b`・`opentouryo-exception`（業務例外 `BusinessApplicationException` はフレームワークが捕捉し、ロールバックして `ErrorFlag = true` に変える）
- `opentouryo-dao-common`（共通 Dao のまま、ロックを取る読み取り）、`opentouryo-transaction-control`（B 層がトランザクション境界）
- `opentouryo-comment-convention`（更新履歴）。ビューは UTF-8 BOM（`aspnet_compiler` で事前検証）

## 対象ファイル
- 直す：`MVC_Sample/MVC_Sample/Controllers/OrdTfController.cs`（`Clear` を足す）、`MVC_Sample/MVC_Sample/Views/OrdTf/Index.cshtml`（`#searchArea` と `#btnClear`）、`Shared/Business/OrdTfBusiness.cs`（`UOC_OrdTfSave` に出荷済の確かめ）。
- 足さない：新しい SQL・新しいファイル（確かめの読み取りは既存の `resource/Sql/OrdTfLockOrderShipped.sql` を使う）。`OrdTfSearch.xml`・`OrdTfCount.xml`・ほかの画面・親クラス 1・2・`_Layout.cshtml` は変えない。

## A：条件クリア（P 層）
1. **アクション** `POST /OrdTf/Clear`（`[HttpPost][ValidateAntiForgeryToken]`。状態を変える要求の CSRF 対策。ビューの `@Html.AntiForgeryToken()` は既にある）。引数は取らず、**要求ごとにモデルを作り直す**（前の検索のエラーは出ない＝DEC-CMN-16。POST の入力値・ModelState に頼らない）。
2. 動き（`Index` と同じ初期状態）：出荷状況を「すべて」、`BuildChoices`、`Retain`（条件はすべて未指定）、`ExecuteSearch(model, 1)`（並べ替えの `PSortColumn` は null＝既定、ページ 1）、**`SaveState`（Session の `OrdTfListState` を条件なし・既定の並び・1 ページ目にする）**、`Display`（`ModelState.Clear()` 済み）。hidden（`P*`）は `Retain`・`RetainPage` で同じ状態になる（ページ移動・並べ替えが hidden の条件で動くので、ここを戻さないと次の操作が古い条件で動く＝CL-2 (5)・CL-3 (5)）。
3. **ビュー**：条件の 2 つの `row` を `<div id="searchArea">` で包み、その中に `#btnClear`（`type="submit"`、`form="OrdTfForm"`、`formaction="@Url.Action("Clear")"`、表示名「条件クリア」）を置く。**結果（`#orderList`・`#totalCount`・`#pageInfo`・`#pageNo`）と `#footer-buttons` の外**。フォーム `OrdTfForm` の `onsubmit="return Fx_OnSubmit();"` を通る（二重送信の防止・処理中ダイアログ。変えない）。
4. **暗黙の送信（実装の決定）**：`#btnClear` は、文書の順で最初の submit である見えない検索ボタンより**後ろ**（`#searchArea` はその後）。条件の入力欄の Enter は今までどおり検索に行く。
5. フッタの `FooterButtonsSection`（`#btnMain1`〜`5`）は変えない（条件クリアはメインボタンに含めない）。

## B：出荷済の受注の編集の保存を止める（B 層。3 ケース共通）
**1.2 の (a)/(b)：(b) にする**（実装の決定。人に上げない）。
- 編集の保存で、受注を `S3_Update`（`PK_OrderID`・`RowVersion` を渡す。今のまま）した**後**に、**更新が 1 件以上のとき**だけ、`OrdTfLockOrderShipped.sql`（`WITH (UPDLOCK, ROWLOCK)`・`WHERE OrderID = @OrderID`。共通 Dao。削除の `DEC-ORD-78` と同じ）で `ShippedDate` を読む。NULL でなければ `BusinessApplicationException(MsgIdShipped, MsgShipped)`（既存の「出荷済の受注は編集できません。」と ID）。フレームワークがロールバックするので、受注の更新も、続く明細の更新・削除・挿入も無い。
- 理由：更新が 0 件（版が古い・受注が無い）の分岐が先に走るので、`ERR-CONFLICT`・`ERR-NOTFOUND` を奪わない（B-2・既存の NOTFOUND のケース。`DEC-ORD-87`）。更新の前に出荷日だけを読んで止める作りは B-2 で落ちる（段 2 の壊す確かめの MUT 1）。更新で行ロックを取った後の読み取りなので、ほかの処理が間に入らない。(a)（版を一緒に読んで比べる）は SQL を増やすので採らない。
- 検証（手順 1）は先のまま（B-4）。登録（`!isEdit`）は確かめない（B-5）。画面の `ERR-BIZ` の扱い（P 層）は変えない。
- 主キーの設定：新しい `Dao` 呼び出しは無い（確かめは `CmnDao` の `OrderID` パラメタ）。

## 手順
1. 上のとおり直す。コメントの更新履歴（`opentouryo-comment-convention`）。新しい .cs・.cshtml は無い。既存の BOM・改行は保つ。
2. net48（MSBuild）・net10（`dotnet build`）が組める。ビューは `aspnet_compiler` で事前検証する。
3. B 層のテストを net48・net10 の両方で全件。件数は流す前後に `scripts/db-counts.ps1`。
4. E2E はケース 1 の全件を、クラスごと（出荷・編集・一覧・詳細・帳票）に、1 回だけ起動して流す（起動の前に iisexpress・testhost・dotnet test・vstest が残っていないこと。前の流しの iisexpress が終わるのを待つ。外の E2E が動いていたら起動しない）。
5. 実装を読んで確かめる（レビュー）：`Clear` の `ValidateAntiForgeryToken`、`#btnClear` が見えない検索ボタンより後ろ、確かめが `isEdit` の枝の中・`updated == 0` の後。

## 仮
なし。
