# 計画：出荷ダイアログの 19 回目の申し送りの片付け・ケース 2 OrdTfShipFollowup（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：NorthwindDbSampleSpec@aa8dbca（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfShipFollowup-mvc-core-tests.md](../spec/test3-testfirst-OrdTfShipFollowup-mvc-core-tests.md)（FU-1・FU-2・FU-3）。
新しい画面は作らない。B層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。

## 1. 直すもの（P層の 1 ファイルの 2 か所）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| 1 | `Detail`（GET）が `ERR-NOTFOUND` で一覧へ戻るとき、詳細向けに運んだ完了の情報（保存・確定・取消）を移さず、`TempDetailMessage` も取り出さない。一覧は `ERR-NOTFOUND` の 1 行だけ（FU-1・FU-3 が行の数で落ちる） | **DEC-ORD-91・92**：`PopMessages(TempDetailMessage)` で読み、**情報の行だけ** `TempMessage` へ積み直し、**`TempData.Remove(TempDetailMessage)`** で消してから `BackWithMessage`（エラー・警告の行は移さず捨てる。DEC-ORD-94 は範囲外） |
| 2 | `Edit`（GET）が `ERR-NOTFOUND` で一覧へ戻るとき、保存の `ERR-CONFLICT` から運んだ行（`carried`）を捨てる（FU-2 `削除`が行の数で落ちる）。読んだ `TempEditMessage` が `RedirectToAction` の `Keep()` で残る | **DEC-ORD-93**：`carried` を `TempMessage` へ積み直す。`PopMessages(TempEditMessage)` の直後に **`TempData.Remove(TempEditMessage)`** |

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs` | `Detail` の `ERR-NOTFOUND` の分岐（上の 1）と、`Edit` の `PopMessages(TempEditMessage)` の直後・`ERR-NOTFOUND` の分岐（上の 2）。ファイルヘッダの更新履歴に 1 行足した。UTF-8 BOM のまま |
| テスト・ビュー・B層 | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 運び方は既存の `PushMessage`（行の JSON を `TempData` に足す）。新しい入れ物・キーを足さない。積む順は問わない（`_OrdTfMessages.cshtml` が種類の順に並べ、同じ文言の重複を除く）。
  - **読んだ後に `TempData.Remove` する理由**：`RedirectToAction`（`RedirectToActionResult`）は `IKeepTempDataResult` で、`SaveTempDataFilter` が `Keep()` を呼び、読んだキーも残す（段 1 で ASP.NET Core 10.0.15 の IL で確かめた）。`LocalRedirect` の経路（出荷済）は残さないので、Remove は要らない。`Edit` の Remove は読んだ直後に 1 か所（出荷済の分岐でも害は無い）。
  - 出荷済で詳細へ戻す分岐は変えない（`carried` を `TempDetailMessage` へ積み直す。DEC-ORD-87）。
- 範囲外：DEC-ORD-94（詳細へ戻すエラーを運んだが、詳細の表示で受注が消えたとき）。ほかの画面の直し。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-mvc`（アクション・リダイレクト・TempData）。

## 4. 手順
1. 直す（上の 1・2）。`dotnet build`。
2. FU-1・FU-2・FU-3 の 6 実行が通ることを確かめる（クラスごとに全件）。FU-3 の DB の在庫の `Assert` と一覧の完了の行は、最初の POST が確定・取消であったことの実行での確かめでもある。
3. 全件をクラスごとに流す（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfDetailScreenTests`・`OrdTfScreenTests`・`OrdTfReportScreenTests`）。
4. **壊す確かめ**（テスト仕様 4 章の 5 行。1 か所ずつ壊し、戻し、更新時刻を今にして組み直す）。
