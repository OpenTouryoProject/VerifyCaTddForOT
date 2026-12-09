# 計画：後の回の候補を片付ける・ケース 1 OrdTfTidy（MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：NorthwindDbSampleSpec@80fc706（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy-mvc-tests.md](../spec/test3-testfirst-OrdTfTidy-mvc-tests.md)（A-1・A-2、CL-8・B-1〜B-4、C）。
B 層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。

## 1. 直すもの（P層の 1 ファイル、1 か所）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| A | `Save` は、`ERR-CONFLICT`・`ERR-NOTFOUND` 以外のエラーを入力の検証エラーの扱いに回す。保存が出荷済の `ERR-BIZ`（`DEC-ORD-100`。`ErrorMessageID` = `MsgIdShipped`）で止まると、編集の画面に留まり、行が出ない（A-1・A-2 が `#messageArea` の確かめで落ちる） | **DEC-ORD-101**：`ERR-NOTFOUND` の分岐の次に、`MsgIdShipped` の分岐を足す。`TempDetailMessage` にエラーの行（`rv.ErrorMessage`）を 1 行積み、`RedirectToDetail(model.OrderID)` で受注詳細（照会）へ戻す。詳細は DB の今の受注を出す（入力は捨てる） |
| B | 今の作りで通る（段 2 の壊す確かめで、操作ごとに落ちることを確かめ済み） | 変えない |
| C | コメントの版（段 2 で消した） | 済み |

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` の `Save` | 上の A。既存の `PushRow`・`RedirectToDetail` を使う（新しいキー・部品を足さない） |
| テスト・ビュー・B層 | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 見分け方は `rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped`（`ERR-CONFLICT`・`ERR-NOTFOUND` と同じ作り）。**検証のエラー**（明細が無い・廃番など、既存の `ERR-BIZ`。`ErrorMessages` に入る）は `ErrorMessageID` が違い（検証エラーの扱い）、この分岐に入らない。`ERR-CONFLICT`・`ERR-NOTFOUND` の分岐より後に置くので、版が古いときの `ERR-CONFLICT` を奪わない。
  - 行は 1 行（`ERR-CONFLICT` は同時に起きない。`RowVersion` が進んでいれば先に `ERR-CONFLICT` になる）。詳細の表示で受注が消えていたとき（`Detail` の `ERR-NOTFOUND`）は、この出荷済の行を一覧へ移さない（既定は「移さない」。`DEC-ORD-95`）。
- 既存の `.cs` の変更。UTF-8 BOM のまま、ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-mvc`（アクション・リダイレクト・TempData）、`opentouryo-exception`（業務エラーの扱いは変えない。業務例外は戻り値の `ErrorFlag` で受ける）、`opentouryo-comment-convention`。

## 4. 手順
1. 直す（上の 1）。Web を MSBuild で組む。ビュー（`.cshtml`）は変えないので `aspnet_compiler` は要らない。
2. E2E のプロジェクトを組み、A-1・A-2 が通ることを確かめる。
3. E2E の全件を、クラスごと（一覧・詳細・編集・出荷・帳票）に流す。B 層のテスト（`MVC_Sample.Tests`。C で `OrdTfBusinessTests.cs` のコメントを触った）を net48・net10 の両方で全件流す。**1 つずつ、重ねずに**流す。
