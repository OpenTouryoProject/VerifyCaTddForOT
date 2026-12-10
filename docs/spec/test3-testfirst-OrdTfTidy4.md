# 受注管理の後の回の候補を片付ける 4（OrdTfTidy4）
[共通の決まり](./cmn-testfirst.md)に従い、実装の記録（NorthwindDbSampleSpec の `LLD/ImplementationNotes`）をコードと突き合わせたときに見つかった B層の 2 つを直す（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 30 回目。作者の指示）。

## 作るケース
**B層（`Shared/Business/OrdTfBusiness.cs`。3 つのケースで共用）だけ**を直す。テストは B層のテスト（`Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs`）に足す。画面（P層）と SQL・生成した Dao は変えない見込み。

| 作ること | 根拠 |
| --- | --- |
| A. 編集の保存の明細の重複（`VAL-DUP`・`OD-T1`）を、DB に残る既存の明細も数えて確かめる | `EV-ORD-308` の検証内容、`OD-T1`、`DEC-ORD-49` |
| B. 出荷の確定の送料に、登録・編集の保存と同じ上限の検査を入れるか決め、決めたとおりにする | `DEC-ORD-56` ③、`DEC-ORD-38`、`DEC-CMN-07` |

範囲を書く前に、代行役が今の作りを確かめた：
- **A**：
  - 編集の保存は、画面が送る行だけで重複を数える（`ValidateSave` の `seen`）。
  - 送られなかった既存の明細は、削除の印が無ければ DB に残る（`UOC_OrdTfSave` は、削除の印の付いた商品だけを消す）。
  - そのため、DB に残る既存の明細と同じ商品を、読み込み時の行と名乗らない新しい行として受け取ると、重複の検証を通り、明細の挿入（`InsertDetail`）で DB の主キーに当たって失敗する見込み（コードの読み。確かめていない）。
  - 画面の操作では起こらない（画面は読み込み時の行を必ず送り、同じ商品の 2 行は画面の重複の検証で止まる）。
  - `DEC-ORD-49` は「どの扱いでも、保存の検証（`OD-T1` の重複など）を、画面が送る読み込み時の商品 ID を信じて外さない」と決めている。`OD-T1` は、同じ受注の中で同じ商品の明細を重複させない。
- **B**：
  - 登録・編集の保存（`ValidateSave`）は、送料・単価を `money` の上限（`MaxMoney`）で検査し、超えれば数値の違反にする（`DEC-ORD-38` は上限を定めない。実装の記録 IMP-ORD-38）。
  - 出荷の確定（`UOC_OrdTfShipSave`）は、送料を「0 以上の数値」だけで検査し、上限を見ない。上限を超える値は、受注の更新で DB に当たって失敗する見込み（コードの読み。確かめていない）。
  - `DEC-ORD-56` は、出荷ダイアログの「数値の上限・桁は定めない」と決めている（③）。DB の失敗で終わってよいと書いているのは ⑤ だけ。
  - 画面の操作でも、送料の欄に大きな数を入れれば起こりうる。

## 回し方
1. **段 1（テスト仕様）**：`docs/spec/test3-testfirst-OrdTfTidy4-tests.md` に書き、レビュー役の承認を受ける。
   - A：DB に既存の明細がある受注で、その商品を、読み込み時の行と名乗らずに（名乗り無し・削除の印無し）新しい行として送る保存のケース。期待は、重複の違反（`VAL-DUP`。共通メッセージ領域の「同一商品の明細が重複しています。」）で止まり、受注・明細を何も更新しないこと（`ErrorFlag`・`RowVersion`・明細の件数）。
   - A：同じ商品の既存の明細に削除の印を付けて送る場合（今の作りで通る形）と、読み込み時の行と名乗って送る場合（通る形）が、変わらず通ることも確かめる（直しで正しい保存を止めない）。
   - B：出荷の送料の上限を、仕様の決定に上げる（`DEC-ORD-56` ③は「定めない」なので、決めるかどうかから）。選択肢の例は次の 3 つ。
     - 登録・編集と同じ上限で、項目単位の数値の違反にする。
     - 定めないまま、DB の失敗で終わってよいとする（`DEC-CMN-07`）。
     - 定めないまま、実装だけ登録・編集に揃える（テストの期待にしない）。
   - B：決まったら、その期待のケースを書く（違反にするなら、上限ちょうどは通り、それを超えると違反で、受注・在庫を何も変えないこと）。
2. **段 2（Red）**：A・B（違反にすると決まったとき）のケースが、期待どおりの理由で落ちることを確かめる。A は、今の作りで重複の違反でなく別の失敗（DB の例外など）で落ちることを記録する（落ち方の例をそのまま書く）。
3. **段 3（実装）**：
   - A：`ValidateSave` の重複の数え方に、DB に残る既存の明細（削除の印が無く、送られた行が名乗らなかったもの）を入れる。今の `ResolveOrigins`・削除の印の扱い（`DEC-ORD-49`・IMP-ORD-49）は変えない。
   - B：決まったとおりにする（違反にするなら `UOC_OrdTfShipSave` の送料の検査に上限を足し、文言は登録・編集の送料と揃える）。
4. **段 4（全件）**：
   - B層のテストを net48・net10 の両方で全件流す。
   - B層は 3 つのケースで共用なので、3 つのケースの E2E のうち、編集（`OrdTfEditScreenTests`）と出荷（`OrdTfShipScreenTests`）のクラスを流す（1 クラスずつ別のコマンド。大きいクラスは分ける。`docs/plan/cmn-testfirst.md`）。
   - レビュー役の承認の後、**司令役がコミットする**（`Tested-with:`・`Reviewed-with:`。ケースの追加だけなら `Expectation-Change:` は要らない。`TESTING.md` 4）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点（`docs/plan/test3-testfirst-OrdTfTidy4-review.md`）。

あわせて読む：
- 決定記録 `DEC-ORD-38`・`DEC-ORD-49`・`DEC-ORD-56`（NorthwindDbSampleSpec の `LLD/Decisions/Orders.md`）と、実装の記録 IMP-ORD-38・49・56（`LLD/ImplementationNotes/Orders.md`）。
- 編集の保存の B層のテスト仕様（`docs/spec/test3-testfirst-OrdTfEdit-mvc-core-tests.md`）と、DEC-ORD-49 の B層のテスト（`OrdTfSave_編集で読み込み時の行だと名乗っても…` など）。

範囲外（作らない）：
- 画面（P層）の変更。画面の即時の検査に上限を足すこと。
- 登録・編集の保存の上限の変更。
- ほかに直したい所を見つけたら、直さずに決定のレポートに書く。

## 期待値の変更
- 足す：A のケース、B のケース（決まったとき）。
- 既存の期待を確かめる行と `[Basis]` は変えない。

## データを書き換えるテスト
- B層のテストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり。

接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
| 対象 | 名前 |
| --- | --- |
| 直すファイル | `Shared/Business/OrdTfBusiness.cs` |
| テストのクラス | `Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs`（作成済み） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfTidy4-tests.md` |
| 計画 | `docs/plan/test3-testfirst-OrdTfTidy4.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfTidy4-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
