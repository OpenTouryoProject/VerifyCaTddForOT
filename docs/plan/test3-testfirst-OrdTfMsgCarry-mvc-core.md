# 計画：詳細へ運んだエラーの片付け・ケース 2 OrdTfMsgCarry（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：NorthwindDbSampleSpec@b8559cf（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfMsgCarry-mvc-core-tests.md](../spec/test3-testfirst-OrdTfMsgCarry-mvc-core-tests.md)（MC-1〜MC-3）。
新しい画面は作らない。B層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。

## 1. 直すもの（P層の 1 ファイル、1 か所）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| 1 | `Detail`（GET）が `ERR-NOTFOUND` で一覧へ戻るとき、詳細向けに運んだ行（`TempDetailMessage`）のうち**情報の行だけ**を一覧（`TempMessage`）へ移し、エラーの行は捨てる。(i) の `ERR-CONFLICT` も捨てるので、一覧は `ERR-NOTFOUND` の 1 行（MC-1 が期待 2／実際 1 で落ちる） | 運んだ行のうち、**文言が `OrdTfBusiness.MsgConflict` のエラーの行**も `TempMessage` へ移す。出荷済のエラー（`MsgShipped`・`MsgShippedFromDetail`）は移さない（DEC-ORD-94 (ii)・DEC-ORD-95） |

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs` の `Detail` の `ERR-NOTFOUND` の分岐 | ループに `else if (r.Css == OrdTfMessageRow.ClassError && r.Text == OrdTfBusiness.MsgConflict) PushMessage(TempMessage, r);` を足す。`TempData.Remove(TempDetailMessage)` と `BackWithMessage(rv.ErrorMessage, true)` は残す |
| テスト・ビュー・B層 | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 見分け方は、行の文言が `OrdTfBusiness.MsgConflict` かで見る（ケース 1 と同じ）。詳細向けに積まれるエラーは、`Edit` の出荷済の分岐が積む `carried`（保存の `ERR-CONFLICT`）・出荷済（`Edit` の `MsgShipped`）と、`EditStart` の `MsgShippedFromDetail` の 3 種だけで、行の形（`Css`・`Text`）を変えずに済む。
  - 一覧への運び方は、既存の `PushMessage(TempMessage, r)`（情報の行と同じ。TempData は Cookie）。`BackWithMessage` が `ERR-NOTFOUND` を同じ `TempMessage` に足すので、上書きされない（2 行になる。順は定めない）。新しいキーは足さない。
  - `Detail` が詳細を表示できるとき（受注がある）の動きは変えない（`dm.Messages.AddRange(PopMessages(TempDetailMessage))` で 2 行を詳細に出す。DEC-ORD-87）。
- 範囲外：ケース 1・3 の直し（済）、`Edit`・`EditStart` の積み方。
- 既存の `.cs` の変更。UTF-8 BOM のまま、ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-mvc`（アクション・リダイレクト・TempData）、`opentouryo-exception`（業務エラーの扱いは変えない）、`opentouryo-comment-convention`。ASP.NET Core では `RedirectToActionResult` が `IKeepTempDataResult` を実装し、読んだキーもリダイレクトで残す（20 回目に確かめた）ので、`TempData.Remove(TempDetailMessage)` は残す。

## 4. 手順
1. 直す（上の 1）。
2. MC-1〜MC-3 が通ることを確かめる（MC-1 は o2 の 4 画面まで届く。Cookie の TempData の引き継ぎの確かめ直し）。
3. 全件をクラスごとに流す（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`）。
4. **壊す確かめ**（テスト仕様 4 章。直した後の形）：(a) `ERR-CONFLICT` を移す行を外す → MC-1 だけが落ちる。(b) `TempData.Remove(TempDetailMessage)` を外す → MC-1〜MC-3 が o2 の画面で落ちる。(c) 移す行の条件を「エラーの行すべて」にする → MC-1〜MC-3 が落ちる。(d) `Edit` の出荷済の分岐の `carried` の積み直しを外す → MC-1 と既存の `C-74b`・`FU-2 出荷済` が落ちる。戻して更新時刻を今にし、組み直して流す。
