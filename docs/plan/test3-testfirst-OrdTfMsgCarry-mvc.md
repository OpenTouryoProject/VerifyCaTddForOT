# 計画：詳細へ運んだエラーの片付け・ケース 1 OrdTfMsgCarry（MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：NorthwindDbSampleSpec@b8559cf（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfMsgCarry-mvc-tests.md](../spec/test3-testfirst-OrdTfMsgCarry-mvc-tests.md)（MC-1〜MC-3）。
新しい画面は作らない。B層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。

## 1. 直すもの（P層の 1 ファイル、1 か所）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| 1 | `Detail`（GET）が `ERR-NOTFOUND` で一覧へ戻るとき、詳細向けに運んだ行（`TempDetailMessage`）のうち**情報の行だけ**を一覧へ移し、エラーの行は捨てる。(i) の `ERR-CONFLICT` も捨てるので、一覧は `ERR-NOTFOUND` の 1 行（MC-1 が行の数で落ちる） | **DEC-ORD-94 (i)**：`ERR-NOTFOUND` の分岐で、運んだ行のうち **`ERR-CONFLICT` のエラーの行**を一覧のエラーに足し、2 行にする。**出荷済のエラーは移さない**（(ii)・DEC-ORD-95 は今のまま 1 行。MC-2・MC-3 が守る） |

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` の `Detail` | `ERR-NOTFOUND` の分岐を、`BackWithMessage` から `BackWithErrors`（既存。DEC-ORD-93 で足した private）に替える。`PopRows(TempDetailMessage)` の行を、情報は今までどおり `TempData[TempInfo]` へ（DEC-ORD-91・92）、**エラーのうち文言が `OrdTfBusiness.MsgConflict` の行だけ**を一覧のエラーの一覧に足す。`TempData.Remove(TempDetailMessage)` は残す |
| テスト・ビュー・B層 | 変えない |

- **実装の決定（作り方。人に上げない）**
  - **どの行を移すかの見分け方**：行の文言が `ERR-CONFLICT`（`OrdTfBusiness.MsgConflict`）のものだけを移す。**理由**：詳細向けに積まれるエラーの行は、`ERR-CONFLICT`（`Edit` が `carried` を積み直す）と出荷済（`Edit` の `MsgShipped`・`EditStart` の `MsgShippedFromDetail`）の 3 種類だけで（`PushRow(TempDetailMessage, …)` の全呼び出しを確かめた。テスト仕様 1.1）、移すのは DEC-ORD-94 の `ERR-CONFLICT` だけだから。入れ物（行の形式）を変えず、積む側（`Edit`・`EditStart`）も変えない。**新しい出荷済の種類が増えても出さない**（既定は「移さない」）。
  - 一覧へ運ぶ入れ物は、DEC-ORD-93 で作った `BackWithErrors`（`TempData[TempError]` に改行でつないだ複数件）を使う。新しいキーを足さない。
  - 詳細を表示できるとき（受注がある）の動きは変えない（2 行〔`ERR-CONFLICT`・出荷済〕を詳細に出す。DEC-ORD-87）。
- 範囲外：ケース 2・3 の直し（それぞれの回）、`EditStart`・`Edit` の積み方。
- 既存の `.cs` の変更。UTF-8 BOM のまま、ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-mvc`（アクション・リダイレクト・TempData）、`opentouryo-exception`（業務エラーの扱いは変えない）、`opentouryo-comment-convention`。MVC 5 の `RedirectResult`・`RedirectToRouteResult` が `TempData.Keep()` を呼ぶため、読んだキーはリダイレクトで終わる要求では残る（20 回目に実測。`TempData.Remove(TempDetailMessage)` を残す理由）。

## 4. 手順
1. 直す（上の 1）。Web を msbuild で組む。
2. MC-1〜MC-3 が通ることを確かめる（MC-1 は o2 の 4 画面まで届く）。
3. 全件をクラスごとに流す（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`）。
4. **壊す確かめ**（テスト仕様 4 章。直した後の形）：(a) `ERR-CONFLICT` を移す処理を外す → MC-1 だけが落ちる。(b) `TempData.Remove(TempDetailMessage)` を外す → MC-1・MC-2・MC-3 が o2 の画面で落ちる。(c) 移す行の条件を「運んだエラーの行すべて（出荷済を含む）」にする → MC-2・MC-3 が `実際 2`、MC-1 が `実際 3` で落ちる。(d) `Edit` の `carried` の積み直しを外す → MC-1・既存の C-74b・FU-2 `出荷済`が落ちる。戻したファイルは更新時刻を今にしてから流す。
