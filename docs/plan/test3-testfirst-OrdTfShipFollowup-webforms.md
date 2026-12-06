# 計画：出荷ダイアログの 19 回目の申し送りの片付け・ケース 3 OrdTfShipFollowup（WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：NorthwindDbSampleSpec@aa8dbca（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfShipFollowup-webforms-tests.md](../spec/test3-testfirst-OrdTfShipFollowup-webforms-tests.md)（FU-1・FU-2）。
新しい画面は作らない。B層・SQL・`Shared\`・マスタ ページ・`.aspx`・JS・CSS・設定・親クラス 1・2 は変えない。テストは変えない。

## 1. 直すもの（P層の 2 ファイルだけ）

| # | 今（段 2 の Red） | 直す |
| --- | --- | --- |
| 1 | 保存の `ERR-CONFLICT` の後、最新の読み直し（`CallEditInit("edit", id)`）が `ERR-NOTFOUND` で一覧へ戻るとき、`ERR-CONFLICT` を捨てる。一覧は `ERR-NOTFOUND` の 1 行だけ（FU-2 `削除`が行の数で落ちる） | **DEC-ORD-93（必ず直す）**：`OrdTfEdit.aspx.cs` の保存の処理の `fresh.ErrorFlag`（出荷済でない）の分岐で、一覧へ運ぶエラーを `fresh.ErrorMessage`（`ERR-NOTFOUND`）と `rv.ErrorMessage`（`ERR-CONFLICT`）の 2 件にする |
| 2 | 一覧へ運ぶ入れ物 `OrdTfListState.ErrorKey` は文字列 1 件（`PutMessage` が上書き・一覧が 1 行を足す） | 2 件運べるようにする（下の実装の決定） |

FU-1（DEC-ORD-92）・FU-2 `出荷済`（DEC-ORD-87）は、今の作りが満たす（段 2 で通った）。**持ち越しの型は無い**（テスト仕様 3.1。段 2 で実測）ので、持ち越しの直しは無い。

## 2. 対象と実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfEdit.aspx.cs` | 保存の `ERR-CONFLICT` の分岐の `PutMessage(ErrorKey, fresh.ErrorMessage)` を `PutMessages(ErrorKey, fresh.ErrorMessage, rv.ErrorMessage)` にする（上の 1） |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs` | `OrdTfListState` に `PutMessages(key, params string[])`（改行で区切って 1 つの Session の値にする）を足す。一覧の `UOC_FormInit`（`back=1`）は、取り出したエラーを改行で割って 1 行ずつ `AddMessage(true, …)` する（上の 2） |
| テスト・`.aspx`・B層 | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 入れ物は既存の Session のキー（`ErrorKey`）のまま、値を**改行でつないだ複数件**にする。`PutMessage`（1 件）・`TakeMessage` は変えない（既存の呼び出し〔詳細・編集・出荷〕は 1 件のまま動く。メッセージは 1 行で改行を含まない）。
  - 順は定めない（テストは同じ種類の行の順に依らない）。実装は `ERR-NOTFOUND`、`ERR-CONFLICT` の順。
  - 出荷済で詳細へ戻す分岐（`OrdTfDetailNotice.Put` ×2。DEC-ORD-87）と、詳細の `ERR-NOTFOUND` の分岐（DEC-ORD-91・92）は変えない。
- 範囲外：ケース 2 の直し（その回）、DEC-ORD-94（出荷済から来て消えたときの一覧の行。決まったが次の回の候補）。
- 既存の `.cs` の変更。UTF-8 BOM のまま、ファイルヘッダの更新履歴に 1 行ずつ足した。

## 3. 使用スキル・設計事項
`opentouryo-layer-p-webforms-screen`（`UOC_FormInit`・`AddMessage`）、`opentouryo-layer-p-webforms-event`（ボタンのイベントの戻り値＝遷移先の URL）、`opentouryo-exception`（`ErrorFlag`・`ErrorMessage` の受け取り）。

## 4. 手順
1. 直す（上の 1・2）。Web を MSBuild で組む（`.aspx` は変えないので `aspnet_compiler` は要らない）。BOM・制御文字を確かめる。
2. FU-1・FU-2 の 4 実行が通ることを確かめる。
3. 全件をクラスごとに流す（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`）。流しの前後に `scripts/db-counts.ps1`。
4. **壊す確かめ**：(a) 1 の直しを外す（`PutMessages` の 2 件目 `rv.ErrorMessage` を外す）→ FU-2 `削除`が一覧の行の数（期待 2・実際 1）で落ちる。(b) 2 の直しを外す（一覧が改行で割らず 1 行で出す）→ FU-2 `削除`が落ちる（1 行に 2 つの文言が入る）。戻したファイルは更新時刻を今にして組み直してから流す。
