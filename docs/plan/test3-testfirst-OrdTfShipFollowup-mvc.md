# 計画：出荷ダイアログの 19 回目の申し送りの片付け・ケース 1 OrdTfShipFollowup（MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：NorthwindDbSampleSpec@46c2472（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfShipFollowup-mvc-tests.md](../spec/test3-testfirst-OrdTfShipFollowup-mvc-tests.md)（FU-1・FU-2）。
新しい画面は作らない。B層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。

## 1. 直すもの（P層の 1 ファイルだけ）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| 1 | `Edit`（GET）が `ERR-NOTFOUND` で一覧へ戻るとき、保存の `ERR-CONFLICT` から運んだ行（`carried`）を捨てる。一覧は `ERR-NOTFOUND` の 1 行だけ（FU-2 `削除`が行の数で落ちる） | **DEC-ORD-93（必ず直す）**：`ERR-NOTFOUND` の分岐で、`carried` のうちエラーの行を一覧のエラーに足し、2 行にする |
| 2 | `Edit`（GET）が読んだ `TempEditMessage` が、リダイレクトで終わる要求の `Keep()` で残り、次に `Edit` を開いた画面（o2 の編集）に古い `ERR-CONFLICT` が出る（FU-2 `出荷済`が最後の確かめで落ちる。実測） | **持ち越しの直し（必ず直す。FU-2 `出荷済`が落ちたので）**：読んだ直後に `TempData.Remove(TempEditMessage)` |

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | `Edit` の `PopRows(TempEditMessage)` の直後に `TempData.Remove(TempEditMessage)`（上の 2）。`ERR-NOTFOUND` の分岐は `BackWithErrors`（新規の private）で、`rv.ErrorMessage` と `carried` のエラー行を運ぶ（上の 1）。`Back` は、`TempError` を改行で割って `ErrorMessages` に足す |
| テスト・ビュー・B層 | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 一覧へ運ぶエラーの入れ物は、既存の `TempData[TempError]`（文字列）を、**改行でつないだ複数件**にする（メッセージは 1 行。`Back` が割って 1 件 1 行にする）。1 件のときの動きは変わらない（`BackWithMessage` の呼び出しはそのまま）。新しいキーを足さない。
  - 運ぶのは `carried` のエラーの行（`OrdTfMessageRow.ClassError`）だけ。順は定めない（テストは順に依らない）。
  - 出荷済で詳細へ戻す分岐は変えない（`carried` を `TempDetailMessage` へ積み直す。DEC-ORD-87）。
- 範囲外：ケース 2・3 の直し（それぞれの回）、`Detail` の `ERR-NOTFOUND` の分岐（DEC-ORD-91・92。FU-1 が満たす）。
- 既存の `.cs` の変更。UTF-8 BOM のまま、ファイルヘッダの更新履歴に 1 行足した。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-mvc`（アクション・リダイレクト・TempData）。MVC 5 の `RedirectResult`・`RedirectToRouteResult` が `TempData.Keep()` を呼ぶため、読んだキーはリダイレクトで終わる要求では残る（FU-2 `出荷済`の実測）。

## 4. 手順
1. 直す（上の 1・2）。Web を msbuild で組む。
2. FU-1・FU-2 の 4 実行が通ることを確かめる。
3. 全件をクラスごとに流す（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`）。
4. **壊す確かめ**：(a) 1 の直しを外す → FU-2 `削除`が一覧の行の数で落ちる。(b) 2 の `TempData.Remove(TempEditMessage)` だけを外す → FU-2 `削除`・`出荷済`が o2 の編集画面で落ちる。戻したファイルは更新時刻を今にしてから流す。
