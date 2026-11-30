# 計画：受注一覧の送信の止め方の直し OrdTfSubmitGuard（ケース2：MVC_Sample_Core）

仕様：[docs/spec/test3-testfirst-OrdTfSubmitGuard.md](../spec/test3-testfirst-OrdTfSubmitGuard.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfSubmitGuard-mvc-core-tests.md](../spec/test3-testfirst-OrdTfSubmitGuard-mvc-core-tests.md)（NorthwindDbSampleSpec@3a62475。段 2 承認済み・コミット 17a07b2）。規約：`docs/spec/cmn-framework.md`「画面共通」の日付の入力。

## 1. 原因

`Views\OrdTf\Index.cshtml` のフォームに `onsubmit="Fx_OnSubmit();"`（属性）があり、画面の script の検証（`form.addEventListener("submit", …)`）は後から登録した listener。**属性のハンドラが先に動く**ので、検証が送信を止める（`preventDefault`）前に `Fx_OnSubmit` が処理中ダイアログのタイマ（2000 ms）と、ブラウザによっては送信済みの印を立てる。止めた後は応答が来ず、ダイアログとマスクが残って以後の操作が効かなくなる。

## 2. 対象ファイルと直し方（実装の決定）

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml`（更新履歴の行も足す） | (1) `Html.BeginForm` の `onsubmit = "Fx_OnSubmit();"` を外す。(2) 画面の script の `submit` の listener を、**検証 → 止めるなら `preventDefault` して return（`Fx_OnSubmit` を呼ばない）→ 止めないなら最後に `Fx_OnSubmit()` を呼ぶ**形にする。検索（`#btnMain1`・`#btnSearchImplicit`）以外の送信（ページ移動・並べ替え・`#btnPageGo`・submitter が無い送信）は、検証せずに `Fx_OnSubmit()` を呼ぶ（今までどおり二重送信の防止を働かせる） |

直さない範囲：`wwwroot\js\touryo\common.js`・`Views\Shared\_Layout.cshtml`（OpenTouryo の配布物。すべての画面に効く）、B層・SQL（変えないので B層のテストは流さない）、`Edit.cshtml`（`Fx_OnSubmit` を呼ばないので不具合が無い。G-7 が見張る）、ケース1・3、二重送信の防止そのものの見直し（`onsubmit` の戻り値を使わない作りなど）。

`Fx_OnSubmit` の戻り値は、元の `onsubmit="Fx_OnSubmit();"`（`return` 無し）でも使っていないので、今までの振る舞い（戻り値を無視）と同じにする。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（MVC の画面・フィルタ）、`opentouryo-screen-transition`（画面遷移の設定が `FxScreenTransitionMode` で変わらないことの確認）、`opentouryo-comment-convention`（更新履歴の行）、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層の script だけ） |
| 例外・メッセージ | 変えない（文言 `MsgFormat` のまま。項目の直下の出し方も同じ） |
| 画面設計（入力検証・二重送信の防止） | 検証を `Fx_OnSubmit` より先にし、止めたときは呼ばない（規約） |
| セッション・セキュリティ | 変えない（`AntiForgeryToken` のフォームのまま。CSRF 対策は外さない） |
| 設定 | 変えない（`app.config`・`appsettings.json` は触らない） |
| 親クラス 1・2 | 触らない |

## 4. 前の回から引き継いだ実装の選び方への影響

`docs/spec/test3-testfirst-OrdTfMessages-mvc-core-decisions.md`「終わり 4」の実装の選び方（重複のエラーを重複でない次の商品の選択で消す・画面の script の行の並べは class の完全一致 `RANK[className]`）には、**この回は触れない**。どちらも `Edit.cshtml` の共通メッセージ領域の script の話で、この回は `Index.cshtml` の送信の script だけを直す。

## 5. 手順

1. 始めに、Northwind2 の件数を確かめる：受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件（`sqlcmd -S localhost,1433 -U sa …`。接続文字列は `appsettings.json`）。
2. `Index.cshtml` を 2 章のとおり直す（BOM を確認）。
3. 新しいケース（G-1〜G-7）を流して通ることを確かめる。
4. E2E の全件を、途中で止めずに流す（約 9 分。時間の上限は全件より長く）。前の回までの期待は変えていないので、全件が合格すること。
5. 終わりに、Northwind2 の件数を同じ値で確かめる（テストのデータが残っていないこと）。
6. テストのファイル（`MVC_Sample.E2ETests\`）は変えない。直す必要があれば理由を書いて止まる。

## 6. 仮・未決

なし（仕様の決定は無い）。
