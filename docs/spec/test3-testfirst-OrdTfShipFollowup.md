# 出荷ダイアログの 19 回目の申し送りの片付け（OrdTfShipFollowup）
[共通の決まり](./cmn-testfirst.md)に従い、19 回目（OrdTfShipCase13）の終わり 2 の (a)(b) を片付ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 20 回目）。
**新しい画面は作らない。仕様（本文・決定記録）は変えない見込み。**

## 作るケース
**ケース1（MVC_Sample）→ ケース3（WebForms_Sample）→ ケース2（MVC_Sample_Core）の順**に、ケースごとに段 1〜4 を回す（同時にでなく）。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

範囲を書く前に、代行役が 3 ケースの今の作りを確かめた（18 回目の反省）：
- ケース 1・3：受注詳細の表示（`EV-ORD-201`）が `ERR-NOTFOUND` で一覧へ戻るとき、詳細向けに運んだ完了の情報を一覧へ移す（19 回目に DEC-ORD-91・92 に合わせて作った）。E2E は、出荷の確定・取消の後（DEC-ORD-91）にはある（ケース 1 の `SH-54`・`SH-55` など）が、編集の保存の後（DEC-ORD-92）には無い。
- ケース 2：受注詳細の表示が `ERR-NOTFOUND` のとき、エラーだけを一覧へ運び、詳細向けの完了の情報（保存の完了・出荷の確定・取消の完了）を移さず、取り出しもしない（`MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs` の `Detail`）。DEC-ORD-91・92 に合っていない見込み。E2E は DEC-ORD-91・92 のどちらも無い。

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。

1. **DEC-ORD-92 のケースを 3 ケースに足す**：受注詳細（登録・編集）の保存（`EV-ORD-308`）が成功した後、詳細の表示の前に受注が消えていたら、戻った一覧に `ERR-NOTFOUND` のエラーと「受注 ID nnn を保存しました。」の 2 行が出る。あわせて、その後に開いた詳細・編集の画面に古い完了・エラーが残らない。
   - 登録（新規）と編集の両方で成り立つかは、段 1 で仕様から決める（DEC-ORD-92 の問いは「登録・編集の保存」）。
   - 保存の後に受注を消す作り方は、19 回目の `SH-54`（確定・取消の POST を `page.RouteAsync` で捕まえ、応答の後・遷移の前に消す）を参考に、ケースごとに段 1 で決める。テストが作った受注だけを消す。
   - ケース 1・3 は今の作りが満たす見込み（Red にならない）。**壊す確かめ**：一覧へ移す処理を外すと、足したケースが落ちること。
2. **ケース 2 を DEC-ORD-91・92 に合わせる**：ケース 2 に、DEC-ORD-91（出荷の確定・取消の後）と DEC-ORD-92（保存の後）のケースを足し（Red）、詳細の表示の `ERR-NOTFOUND` の分岐で完了の情報を一覧へ移すように直す（Green）。ケース 1・3 のテスト仕様（`test3-testfirst-OrdTfShipCase13-mvc-tests.md` の `SH-54`・`SH-55` など）は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
3. **ケース 1：受注詳細（登録・編集）の `Edit` の TempData の残り**：`MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` の `Edit`（GET）は、保存の `ERR-CONFLICT` から来たときに運んだ行を読んだ後、出荷済（詳細へ）・削除（一覧へ）でリダイレクトするとき、その行を TempData から消していない。MVC 5 はリダイレクトで終わる要求で読んだ TempData を残すことがあるので、古い `ERR-CONFLICT` が次の画面に出うる（19 回目のレビュー役の推測。実行していない）。
   - **再現するケースを先に書いて確かめ、出たときだけ直す**（テスト先行のとおり）。出なければ、出ない理由（MVC 5 の TempData の扱いを実物で確かめた結果）をテスト仕様に書き、ケースは回帰の確かめとして残すかを段 1 で決める。
   - ケース 2（ASP.NET Core）・ケース 3（Session で運ぶ）に同じ型があるかも段 1 で確かめ、あれば同じく扱う。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md`（19 回目の後に足した 2 つを含む）と、この回の観点。

あわせて読む：`LLD/Decisions/Orders.md` の DEC-ORD-28・34・52・87・91・92、`LLD/EventSpec/Orders.md`（`EV-ORD-201`・`301`・`308`・`402`・`403`）、`HLD/Common.md` 7 節（`ERR-NOTFOUND`・`ERR-CONFLICT`）、[規約](./cmn-framework.md)「画面共通」（同時に当たるメッセージをすべて出す）・「MVC」・「Web Forms」、19 回目の決定のレポート（`docs/spec/test3-testfirst-OrdTfShipCase13-decisions.md`。決定 2・3、終わり 2）。
**テストの期待はほかのケースの実装ではなく、仕様と規約から起こす。`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：終わり 2 の (c)（ダイアログに留まるときの出荷済／未出荷の表示。記録だけ）、`SC-ORD-05`（帳票）、ほかの画面の直し、Windows Forms、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み（足すだけ）。既存のケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 保存・出荷・削除は `Orders`・`Order Details`・`Products.UnitsInStock` を書き換える。**テストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。作った行は、テストが落ちても後片付けで消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。受注 ID の最大は進む（IDENTITY）ので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものを直す）。

| 対象 | 名前 |
| --- | --- |
| テストのクラス | 作成済みの `OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfDetailScreenTests`（各ケースの `*.E2ETests\`）に足す |
| P層 | 作成済みのもの（ケース 2 は `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`。ケース 1 は直すときだけ `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs`） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfShipFollowup-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3）・`-mvc-core-tests.md`（ケース 2） |
| 計画 | `docs/plan/test3-testfirst-OrdTfShipFollowup-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfShipFollowup-decisions.md`（3 ケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
