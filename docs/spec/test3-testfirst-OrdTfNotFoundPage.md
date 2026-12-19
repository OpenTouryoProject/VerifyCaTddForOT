# ケース 1〜3 の ERR-NOTFOUND の戻りの E2E の不足を埋める（OrdTfNotFoundPage）
[共通の決まり](./cmn-testfirst.md)に従い、39 回目（OrdTfEditCatchup）で範囲外として見つかった E2E の不足 2 つを、ケース 1〜3 で埋める（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 40 回目）。
**新しい画面は作らない。仕様（本文・決定記録）は変えない見込み。**

## 作るケース
**ケース1（MVC_Sample）→ ケース3（WebForms_Sample）→ ケース2（MVC_Sample_Core）の順**に、ケースごとに段を回す（同時にでなく）。ケース 5 は直さない。
B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

範囲を書く前に、代行役が今の E2E と作りを読んだ（2026-12-19。`verify` の `4559cf3`。読んだだけで、流していない）。

| 不足 | 今の E2E | 今の作り |
| --- | --- | --- |
| (a) 出荷ダイアログの `ERR-NOTFOUND`（DEC-ORD-52）で一覧へ戻るとき、保持したページが無くなっている道（DEC-ORD-51「保持された一覧状態で再検索する。保持したページが無くなっていれば最終ページ」） | 3 ケースとも `OrdTfShipScreenTests` に、表示（一覧から・詳細から）・確定・取消の `ERR-NOTFOUND` のケースはあるが、どれも**ページが残る**形（25 件で 2 ページ目を開いて 1 件消す → 「2 / 2 ページ」のまま）。ページが**無くなる**形は 3 ケースとも無い | ケース 1 は、出荷の `ERR-NOTFOUND` がどれも `Back`（一覧の復元。39 回目に、総ページ数に詰める作りと確かめた処理）を通る（`OrdTfController.ShipNotFound`）。ケース 3・2 は読んでいない（段 1 で読む） |
| (b) 詳細の「編集」の `ERR-NOTFOUND`（`EV-ORD-202`）で、**ページが残る**形 | ケース 1・3 は `OrdTfDetailScreenTests` の `詳細の編集_消された受注は一覧へ`（25 件・2 ページ目・1 件消して「2 / 2 ページ」「全 24 件」）。**ケース 2 には無い**（39 回目の EC-5 `詳細の編集_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る` は、ページが減る形） | ケース 2 は、39 回目に EC-5 が最初から通った（同じ戻りの処理） |

**作りは合っている見込み。足りないのはテスト。**

## 直す範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。

1. **(a) を 3 ケースに足す**：出荷ダイアログの `ERR-NOTFOUND` で、保持したページが無くなっていたら最終ページの一覧へ戻り、エラーを出す。
   - 道は、表示（`EV-ORD-401`。一覧から・詳細から）・確定（`402`）・取消（`403`）。ほかに、出荷ダイアログに関わる `ERR-NOTFOUND` の戻り（閉じた後の詳細の再読み込み〔`EV-ORD-205`〕・確定と取消の後の再読み込み〔DEC-ORD-91〕など）があれば、段 1 で洗い出す。
   - **どの道を確かめるかは、39 回目の DEC-ORD-106 と同じ線で選ぶ**（入口が道ごとに別なら、代表で済ませない。同じ処理を通ると作りで確かめたものだけ代表で済ませ、その理由をテスト仕様に書く。足りないと判断した道を省かない）。
   - 最終ページへ戻ったことは、39 回目と同じく、戻った後の次の操作（「前へ」など）で、保持したページ番号も最終ページになったことまで確かめる（39 回目に足した補助 `OpenLastPageAsync`・`ExpectLastPageReturnAsync` は、`OrdTfEditScreenTests`・`OrdTfDetailScreenTests` の private。`OrdTfShipScreenTests` で使うなら、写すか共通にするかを段 1 で決め、補助を変えたら Red の段で読む先が正しいことを確かめる）。
2. **(b) をケース 2 に足す**：詳細の「編集」の `ERR-NOTFOUND` で、ページが残る形（ケース 1・3 の `詳細の編集_消された受注は一覧へ` に当たるもの）。テストの期待は、ケース 1・3 のテストからでなく、仕様（`EV-ORD-202`・`ERR-NOTFOUND`・DEC-ORD-28）から起こす。
3. **足したテストが最初から通ったら、壊す確かめで、足した期待が意図した行で落ちることを示す**。段 1 のテスト仕様に「期待 → それを落とす壊し方」の対応を書く（手順の段 1。書き方は `opentouryo-test-e2e-web` の `references/break-checks.md`）。作りが合っていなかったら（テストが落ちたら）、段 3・4 で直す。
4. 既存のケースが通り続けること。

**この回の段**：段 1（テスト仕様）→ 段 2（テスト。最初から通るなら、壊す確かめで落ちることを示して承認を受ける）→ 作りが合っていなければ段 3・4。全件の流しは、ケースごとに最後のレビュー役の 1 回だけ（`docs/plan/cmn-testfirst.md`「テストだけを直す回」）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点（`docs/plan/test3-testfirst-OrdTfNotFoundPage-review.md`）。

あわせて読む：`LLD/Decisions/Orders.md` の DEC-ORD-23・28・40・51・52・91・106、`LLD/Decisions/Common.md` の DEC-CMN-17・20・21、`LLD/EventSpec/Orders.md`（`EV-ORD-102`・`108`・`202`・`205`・`401`〜`404`）、`HLD/Common.md` 7 節、[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」、39 回目（OrdTfEditCatchup）のテスト仕様（ページが無くなる道の作り方と壊す確かめ。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる）。
**テストの期待はほかのケースの実装ではなく、仕様と規約から起こす。`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：ケース 5（(a) の有無は調べていない。この回では見ない）、新しい画面、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更、B層の変更、(a)・(b) 以外の道のページの戻り（段 1 で別の不足を見つけたら、作らずに決定のレポートの「次の回へ引き継ぐこと」に書く）。

## 期待値の変更
無い見込み（足すだけ）。既存のケースの期待を弱める・外すなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- **テストは、テストが自分で作った受注・明細（と顧客・商品）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。作った行は、テストが落ちても後片付けで消す。
- ページが無くなる道は、**テストが作った受注だけで最後のページを作る**（既存の受注を消してページを減らさない。33・39 回目と同じ）。
- 出荷の確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った商品で行う。
- **件数は `scripts/db-counts.ps1` で確かめる**（実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（流しをつながない。確かめのスクリプトを流しのコマンドの前に付けない。壊す確かめでは組み立ての終了コードと `BUILD OK`／エラーの数を読んでから流す）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（作成済みのものに足す）。

| 対象 | 名前 |
| --- | --- |
| テストのクラス | 作成済みの `OrdTfShipScreenTests`（(a)）・ケース 2 の `OrdTfEditScreenTests` か `OrdTfDetailScreenTests`（(b)。39 回目の EC-5 と同じクラスに置く）に足す |
| P層 | 作成済みのもの（直すのは、作りが合っていなかったときだけ） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfNotFoundPage-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3）・`-mvc-core-tests.md`（ケース 2） |
| 計画 | 作りを直すときだけ `docs/plan/test3-testfirst-OrdTfNotFoundPage-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfNotFoundPage-decisions.md`（3 ケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
