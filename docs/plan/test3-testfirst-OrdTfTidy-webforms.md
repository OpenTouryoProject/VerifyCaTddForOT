# 計画：後の回の候補を片付ける・ケース 3 OrdTfTidy（WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：NorthwindDbSampleSpec@80fc706（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy-webforms-tests.md](../spec/test3-testfirst-OrdTfTidy-webforms-tests.md)（A-1・A-2、B-1〜B-4、C）。
B 層・SQL・`Shared\`・マスタページ・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。ケース 1 の計画：[test3-testfirst-OrdTfTidy-mvc.md](./test3-testfirst-OrdTfTidy-mvc.md)。

## 1. 直すもの（P層の 1 ファイル、1 か所）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| A | `OrdTfEdit.aspx.cs` の保存（`UOC_footerScreen_btnMain1_Click`）は、`ERR-CONFLICT`・`ERR-NOTFOUND` 以外のエラーを入力の検証エラーの扱いに回す。保存が出荷済の `ERR-BIZ`（`DEC-ORD-100`。`ErrorMessageID` = `MsgIdShipped`）で止まると、編集の画面に留まり、行が出ない（A-1・A-2 が `#messageArea` の確かめで落ちる） | **DEC-ORD-101**：`ERR-NOTFOUND` の分岐の次に、`MsgIdShipped` の分岐を足す。`OrdTfDetailNotice.Put(true, rv.ErrorMessage)` でエラーの行を 1 行持たせ、`DetailUrl(m.OrderID)` を返して受注詳細（照会）へ戻す。詳細は DB の今の受注を出す（入力は捨てる） |
| B | 今の作りで通る（段 2 の壊す確かめで、操作ごとに落ちることを確かめ済み） | 変えない |
| C | コメントの版（段 2 で消した） | 済み |

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfEdit.aspx.cs` の保存 | 上の A。既存の `OrdTfDetailNotice.Put`・`DetailUrl` を使う（`ERR-CONFLICT` の分岐が出荷済のときに使うのと同じ部品） |
| テスト・`.aspx`・マスタページ・B層 | 変えない（`.aspx` を変えないので `aspnet_compiler` は不要） |

- **実装の決定（作り方。人に上げない）**
  - 見分け方は `rv.ErrorMessageID == OrdTfBusiness.MsgIdShipped`（`ERR-CONFLICT`・`ERR-NOTFOUND` と同じ作り）。検証のエラー（明細が無い・廃番など。`ErrorMessages` に入る）は `ErrorMessageID` が違い、この分岐に入らない。`ERR-CONFLICT` の分岐より後ろに置くので、版が古いときの `ERR-CONFLICT` を奪わない。
  - 行は 1 行（`ERR-CONFLICT` は同時に起きない。`RowVersion` が進んでいれば先に `ERR-CONFLICT` になる）。
  - 持ち回りの入れ物は既存の `OrdTfDetailNotice`（Session の 1 回だけ出す値）。新しいキーを足さない。
- 既存の `.cs` の変更。UTF-8 BOM のまま、ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-webforms-event`（保存のボタンのイベント処理。戻り値の URL で遷移）、`opentouryo-exception`（業務エラーの扱いは変えない。業務例外は戻り値の `ErrorFlag` で受ける）、`opentouryo-comment-convention`。

## 4. 手順
1. 直す（上の 1）。Web を MSBuild で組む。
2. E2E のプロジェクトを組み、A-1・A-2 が通ることを確かめる。
3. E2E の全件を、クラスごと（一覧・詳細・編集・出荷・帳票）に流す。B 層のテスト（既存の `MVC_Sample.Tests`、net48）を全件流す。**1 つずつ、重ねずに**流す。
