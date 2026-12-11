# ケース 1〜3 の受注詳細を DEC-ORD-104・105 に合わせる（OrdTfDetailCatchup）
[共通の決まり](./cmn-testfirst.md)に従い、32 回目（OrdTfDetailCase5）の終わり 3 で次の回へ引き継いだ、ケース 1〜3 の受注詳細の食い違いとテストの不足を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 33 回目）。
**新しい画面は作らない。仕様（本文・決定記録）は変えない見込み。**

## 作るケース
**ケース1（MVC_Sample）→ ケース3（WebForms_Sample）→ ケース2（MVC_Sample_Core）の順**に、ケースごとに段 1〜4 を回す（同時にでなく）。ケース 5 は直さない（32 回目に DEC-ORD-104・105 のケースを作成済み）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

範囲を書く前に、代行役が 3 ケースの今の作りを確かめた（2026-12-12。`verify` の `5d35a59`）：
- **削除が止まった後の読み直し**（`EV-ORD-203` 手順 4・DEC-ORD-81）：3 ケースとも、削除が `ERR-CONFLICT`・出荷済の `ERR-BIZ` で止まると、**同じ要求の中で**詳細を読み直し、受注が無ければ読み直しの `ERR-NOTFOUND` **の 1 行だけ**を持って一覧へ戻る（止まった理由のエラーは捨てる）。ケース 1 は `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` の `Delete`、ケース 2 は `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs` の `Delete`、ケース 3 は `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfDetail.aspx.cs` の `UOC_YesNoDialog_Yes_Click`。
  - DEC-ORD-105 (i)（`ERR-CONFLICT` → 消失：`ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行）に**合っていない**。
  - DEC-ORD-105 (ii)（出荷済 → 消失：`ERR-NOTFOUND` の 1 行）には合っている見込み。
  - どちらの道も、どのケースにもテストが無い。
- **ページが無くなっていたときの戻り**（DEC-ORD-104）：ケース 1 は、一覧の復元で保持したページが無くなっていれば B層が最終ページにする（`OrdTfController.cs` の一覧の復元。DEC-ORD-23 のコメント）。詳細の読み込み・削除の `ERR-NOTFOUND` の戻りも同じ復元を通る見込みだが、**確かめていない**。ケース 2・3 は読んでいない。どのケースにもこの道のテストが無い。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。

1. **DEC-ORD-105 に合わせる**：削除が止まり、最新の読み直しの前に受注が消えていて一覧へ戻るとき、
   - (i) `ERR-CONFLICT` で止まったなら、一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行（順は問わない）。**3 ケースの実装を直す見込み。**
   - (ii) 出荷済の `ERR-BIZ` で止まったなら、一覧に `ERR-NOTFOUND` の 1 行だけ。出荷済のエラー（「出荷済の受注は削除できません。」）は出さない。
   - どちらも、一覧は保持された一覧状態で表示する（DEC-ORD-28）。その後に開いた詳細・一覧に古い行が残らない。
2. **DEC-ORD-104 を確かめる**：詳細の読み込み（`EV-ORD-201` 手順 1）と削除（`EV-ORD-203` 手順 4）の `ERR-NOTFOUND` で一覧へ戻るとき、保持したページが無くなっていたら、取り直した総ページ数の最終ページを表示し、保持しているページ番号も最終ページになる（次の操作で分かる）。合っていなければ直す。
3. 既存のケース（削除の完了・`ERR-CONFLICT`・出荷済・`ERR-NOTFOUND`、DEC-ORD-23・28・81・93〜95 の型）が通り続けること。

**受注を消す仕掛け（段 1 で決める。決まらなければ決定に上げる）**：
- (i)(ii) の道は、「B層が削除を止めた後、詳細を読み直す前に受注が消える」ときだけ通る。**3 ケースとも、削除と読み直しは 1 つの要求の中**で、20・21 回目の仕掛け（Playwright の route でリダイレクトの間に消す）は使えない見込み。
- ケース 5 は、中継（`CountingProxy`）で B層の応答を止めて間に消した（32 回目のテスト仕様 1.4。`Responded`）。Web のケースは B層を InProcess で呼ぶので、同じ手は使えない見込み。
- 段 1 で、**期待を弱めず・実装に仕様に無い振る舞いを足さず**に間に入る方法を探す（例：テストのときだけ効く、読み直しの前の差し込み口。DB の側の仕掛け）。どれも実装か DB に手を入れるなら、**選択肢を並べて決定に上げる**（実装の決定。記録先は計画か規約）。B層を変える案は避ける（B層は 4 ケースで共用）。
- 仕掛けが働いたこと（消したのが B層の削除の後・読み直しの前であること）を、テストで確かめる（早く消すと `ERR-NOTFOUND` の道〔既存のケース〕を通り、(ii) は期待が同じ 1 行なので意図しない道でも通ってしまう。32 回目の DEL-15 と同じ注意）。
- ページが無くなる道（2）は、一覧の最後のページの最後の 1 件を、詳細を開いた後に消す・削除する形で作れる見込み（32 回目の T-4・DEL-12 に当たるもの）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点（`docs/plan/test3-testfirst-OrdTfDetailCatchup-review.md`）。

あわせて読む：`LLD/Decisions/Orders.md` の DEC-ORD-06・23・28・78・81・93〜96・102・104・105、`LLD/EventSpec/Orders.md`（`EV-ORD-101` 手順 3・`201`・`203`・`206`）、`HLD/Common.md` 7 節、[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」、32 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfDetailCase5-decisions.md`。決定 1・8、終わり 3）と、32 回目のテスト仕様（`docs/spec/test3-testfirst-OrdTfDetailCase5-winforms-tests.md`。T-4・DEL-12・DEL-14・DEL-15。参考。写すときは 1 件ずつ突き合わせる）、21 回目（OrdTfMsgCarry）のテスト仕様（仕掛けの書き方）。
**テストの期待はほかのケースの実装ではなく、仕様と規約から起こす。`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース 5、ほかの画面の直し、`SC-ORD-03`〜`05`、Windows Forms、32 回目の決定 4〜7（Windows Forms の作り）、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更、B層の変更（足りないものが見つかったら、B層のテストから足す）。

## 期待値の変更
無い見込み（足すだけ）。既存のケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 削除は `Orders`・`Order Details` を書き換える。**テストは、テストが自分で作った受注・明細（と顧客・商品）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。作った行は、テストが落ちても後片付けで消す。
- ページが無くなる道は、**テストが作った受注だけで最後のページを作る**（既存の受注を消してページを減らさない）。条件で絞った一覧にし、ほかのテストと並行して流さない。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。受注 ID の最大は進む（IDENTITY）ので比べない。
- 全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセスが残っていないことを確かめる（`docs/plan/cmn-testfirst.md`）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| テストのクラス | 作成済みの `OrdTfDetailScreenTests`（各ケースの `*.E2ETests\`）に足す（仕掛けが別のクラスにあり、写すと二重になるなら、段 1 でクラスの選び方を決めて理由を書く） |
| P層 | 作成済みのもの（ケース 1・2 は `Controllers\OrdTfController.cs`、ケース 3 は `Aspx\OrdTf\OrdTfDetail.aspx.cs` ほか） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfDetailCatchup-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3）・`-mvc-core-tests.md`（ケース 2） |
| 計画 | `docs/plan/test3-testfirst-OrdTfDetailCatchup-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfDetailCatchup-decisions.md`（3 ケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
