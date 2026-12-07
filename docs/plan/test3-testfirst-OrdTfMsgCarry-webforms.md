# 計画：詳細へ運んだエラーの片付け・ケース 3 OrdTfMsgCarry（WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：NorthwindDbSampleSpec@b8559cf（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfMsgCarry-webforms-tests.md](../spec/test3-testfirst-OrdTfMsgCarry-webforms-tests.md)（MC-1・MC-2。MC-3 相当〔EV-ORD-202〕はこのケースでは起きないので作らない）。
新しい画面は作らない。B層・SQL・`Shared\`・`.aspx`・マスタ ページ・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。

## 1. 直すもの（P層の 1 ファイル、1 か所）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| 1 | `OrdTfDetail.aspx.cs` の `UOC_FormInit` が `ERR-NOTFOUND` で一覧へ戻るとき、`OrdTfDetailNotice.Take()` で取り出した行のうち**情報の行だけ**を一覧へ移し、エラーの行を捨てる。(i) の `ERR-CONFLICT` も捨てるので、一覧は `ERR-NOTFOUND` の 1 行（MC-1 が期待 2／実際 1 で落ちる） | `ERR-NOTFOUND` に加えて、取り出したエラーの行のうち文言が `ERR-CONFLICT`（`OrdTfBusiness.MsgConflict`）のものを、`OrdTfListState.PutMessages(ErrorKey, …)` で一覧へ移す。出荷済のエラーは移さない（DEC-ORD-94 (ii)） |

## 2. 対象と実装の決定

- 対象：`WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfDetail.aspx.cs` の `UOC_FormInit` の `rv.ErrorFlag` の分岐。
- **実装の決定（作り方。人に上げない）**
  - 見分け方は、行の文言が `OrdTfBusiness.MsgConflict` かで見る（ケース 1 と同じ。詳細向けに積まれるエラーは、`OrdTfEdit.aspx.cs` の保存の `ERR-CONFLICT` 分岐が積む `ERR-CONFLICT`・出荷済の 2 種だけで、種類を持つ入れ物〔`OrdTfDetailNotice` の行は種類 1 文字＋文言〕を変えずに済む）。
  - 一覧へは既存の `PutMessages`（DEC-ORD-93 で足したもの。複数件を改行でつなぐ）を使う。新しいキーは足さない。`PutMessage` は 1 キー 1 つで上書きするので、足すときは `PutMessages` に配列で渡す（段 2 の壊す確かめで実測）。
  - 並びは `ERR-NOTFOUND`、`ERR-CONFLICT`（保存の分岐 `OrdTfEdit.aspx.cs` の DEC-ORD-93 の積み方と同じ）。
  - 詳細を表示できるとき（受注がある）の動きは変えない。
- 範囲外：ケース 2（MVC_Sample_Core）、`OrdTfEdit.aspx.cs` の積み方、既存の `HookSaveAsync` の例外の扱い。
- 既存の `.cs` の変更。UTF-8 BOM のまま、ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-webforms-screen`（`UOC_FormInit`・`FxRedirect`）、`opentouryo-exception`（業務エラーの扱いは変えない）、`opentouryo-comment-convention`。`Session` の「1 回だけ出す値」は `Take()` が取り出して消す。

## 4. 手順
1. 直す（上の 1）。Web を msbuild で組む。
2. MC-1・MC-2 が通ることを確かめる。
3. 全件をクラスごとに流す（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`）。
4. **壊す確かめ**（テスト仕様 4 章。直した後の形）：(a) `ERR-CONFLICT` を移す処理を外す → MC-1 だけが落ちる。(b) `Take()` の `Session.Remove` を外す → MC-1・MC-2 が o2 の詳細で落ちる。(c) 移す行の条件を「運んだエラーのすべて」にする → MC-2 が落ちる。(d) 保存の `ERR-CONFLICT` 分岐が積む `Put(true, rv.ErrorMessage)` を外す → MC-1 と既存の `C-74b`・`FU-2 出荷済` が落ちる。戻して更新時刻を今にし、組み直して流す。
