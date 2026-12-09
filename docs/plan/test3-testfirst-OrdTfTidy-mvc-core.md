# 計画：後の回の候補を片付ける・ケース 2 OrdTfTidy（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：NorthwindDbSampleSpec@80fc706（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy-mvc-core-tests.md](../spec/test3-testfirst-OrdTfTidy-mvc-core-tests.md)（A-1・A-2、B-1〜B-4、C）。
B 層・SQL・`Shared\`・ビュー・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。ケース 1 の計画：[test3-testfirst-OrdTfTidy-mvc.md](./test3-testfirst-OrdTfTidy-mvc.md)、ケース 3：[test3-testfirst-OrdTfTidy-webforms.md](./test3-testfirst-OrdTfTidy-webforms.md)。

## 1. 直すもの（P層の 1 ファイル、1 か所）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| A | `Save` は、`ERR-CONFLICT`・`ERR-NOTFOUND` 以外のエラーを入力の検証エラーの扱いに回す。保存が出荷済の `ERR-BIZ`（`DEC-ORD-100`。`ErrorMessageID` = `MsgIdShipped`）で止まると、編集の画面に留まり、行が出ない（A-1・A-2 が `#messageArea` の確かめで落ちる） | **DEC-ORD-101**：`ERR-NOTFOUND` の分岐の次に、`MsgIdShipped` の分岐を足す。`TempDetailMessage` にエラーの行（`rv.ErrorMessage`）を 1 行積み（`PushMessage`）、`RedirectToDetail(model.OrderID)` で受注詳細（照会）へ戻す。詳細は DB の今の受注を出す（入力は捨てる） |
| B | 今の作りで通る（段 2 の壊す確かめで、操作ごとに落ちることを確かめ済み） | 変えない |
| C | コメントの版（段 2 で消した） | 済み |

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs` の `Save` | 上の A。既存の `PushMessage`・`RedirectToDetail` を使う（新しいキー・部品を足さない） |
| テスト・ビュー・B層 | 変えない（ビューを変えないので `dotnet build` の確かめも不要。ビルドは通す） |

- **実装の決定（作り方。人に上げない）**
  - 見分け方は `rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped`（`ERR-CONFLICT`・`ERR-NOTFOUND` と同じ作り）。検証のエラーは `ErrorMessageID` が違い、この分岐に入らない。`ERR-CONFLICT`・`ERR-NOTFOUND` の分岐より後ろに置くので、版が古いときの `ERR-CONFLICT` を奪わない。
  - 行は 1 行。`Detail` の ERR-NOTFOUND の移し替え（情報と `ERR-CONFLICT` の行だけを一覧へ移す）に、この出荷済の行は当たらない（既定は「移さない」。`DEC-ORD-95`）。
- 既存の `.cs` の変更。UTF-8 BOM・LF のまま、ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-mvc`（アクション・リダイレクト・TempData）、`opentouryo-exception`（業務エラーの扱いは変えない）、`opentouryo-comment-convention`。

## 4. 手順
1. 直す（上の 1）。Web を `dotnet build` で組む。
2. E2E のプロジェクトを組み（組んだ後は MSBuild の常駐を止める）、A-1・A-2 が通ることを確かめる。
3. E2E の全件を、クラスごと（一覧・詳細・編集・出荷・帳票）に、**1 クラスごと別のコマンドで**流す。B 層のテスト（`MVC_Sample_Core\MVC_Sample.Tests`。net10.0）を全件流す。重ねず、長い 1 本にまとめない。起動の前に、テストのプロセスが無いことを別のコマンドで確かめる。
