# 詳細へ運んだエラーの片付け（OrdTfMsgCarry）
[共通の決まり](./cmn-testfirst.md)に従い、20 回目（OrdTfShipFollowup）の終わり 3 の (a)（DEC-ORD-94）を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 21 回目）。
**新しい画面は作らない。仕様（本文・決定記録）は変えない見込み。**

## 作るケース
**ケース1（MVC_Sample）→ ケース3（WebForms_Sample）→ ケース2（MVC_Sample_Core）の順**に、ケースごとに段 1〜4 を回す（同時にでなく）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

範囲を書く前に、代行役が 3 ケースの今の作りを確かめた：3 ケースとも、受注詳細の表示（`EV-ORD-201`）が `ERR-NOTFOUND` で一覧へ戻るとき、詳細向けに運んだ行のうち**情報の行（完了）だけ**を一覧へ移し、**エラーの行は捨てる**（ケース 1・2 は `OrdTfController.cs` の `Detail`、ケース 3 は `OrdTfDetail.aspx.cs` のページ読み込み）。DEC-ORD-94 に合っていない。E2E も無い。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。

1. **DEC-ORD-94 に合わせる**：詳細へ戻すエラーを運んだが、詳細の表示の前に受注が消えていて一覧へ戻るとき、
   - (i) 編集の保存が `ERR-CONFLICT` で、再表示で出荷済と分かって詳細へ戻した（DEC-ORD-87）なら、一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行（順は問わない）。
   - (ii) 編集を開いた時点で出荷済と分かって詳細へ戻した（`EV-ORD-301` 手順 3-2）なら、一覧に `ERR-NOTFOUND` の 1 行。
   - どちらも、出荷済のエラー（「出荷済の受注は編集できません。」）は出さない。あわせて、その後に開いた詳細・編集・一覧に古い行が残らない。
   - 詳細へエラーを運ぶ経路はほかにもある（例：詳細の「編集」〔`EV-ORD-202`〕で出荷済と分かったとき）。段 1 で 3 ケースの経路を洗い出し、DEC-ORD-94 の (i)(ii) のどちらに当たるか（どちらにも当たらないなら仕様の決定として上げるか）をテスト仕様に書く。
   - 受注を消す仕掛けは、20 回目のケース（各ケースの FU-1・FU-2）を参考に、ケースごとに段 1 で決める。テストが作った受注だけを消す。
2. 既存の DEC-ORD-87・91・92・93 のケースが通り続けること（情報の行は今までどおり移す）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md`（20 回目の後に足した 4 つを含む）と、この回の観点。

あわせて読む：`LLD/Decisions/Orders.md` の DEC-ORD-28・34・87・91〜94、`LLD/EventSpec/Orders.md`（`EV-ORD-201`・`202`・`301`・`308`）、`HLD/Common.md` 7 節、[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」、20 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfShipFollowup-decisions.md`。決定 2、終わり 3）。
**テストの期待はほかのケースの実装ではなく、仕様と規約から起こす。`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：19 回目の終わり 2 の (c)（記録だけ）、`SC-ORD-05`（帳票）、ほかの画面の直し、Windows Forms、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み（足すだけ）。既存のケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 保存・削除は `Orders`・`Order Details` などを書き換える。**テストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。作った行は、テストが落ちても後片付けで消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。受注 ID の最大は進む（IDENTITY）ので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- 全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセスが残っていないことを確かめる（`docs/plan/cmn-testfirst.md`。20 回目の事故）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| テストのクラス | 作成済みの `OrdTfEditScreenTests`・`OrdTfDetailScreenTests`（各ケースの `*.E2ETests\`）に足す |
| P層 | 作成済みのもの（ケース 1・2 は `Controllers\OrdTfController.cs`、ケース 3 は `Aspx\OrdTf\OrdTfDetail.aspx.cs` ほか） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfMsgCarry-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3）・`-mvc-core-tests.md`（ケース 2） |
| 計画 | `docs/plan/test3-testfirst-OrdTfMsgCarry-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfMsgCarry-decisions.md`（3 ケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
