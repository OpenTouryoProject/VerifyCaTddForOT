# 出荷ステータス更新ダイアログ・ケース 1・3（OrdTfShipCase13）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 1・3 に出荷ステータス更新ダイアログ（`SC-ORD-04`）を、テスト先行で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 19 回目）。
ケース 2 は 3 回目（[OrdTfShip](./test3-testfirst-OrdTfShip.md)）で作り、その後の回で直した。ケース 1・3 は受注一覧・受注詳細（照会・削除・登録・編集）がある。

## 作るケース
**ケース1（MVC_Sample・net48）→ ケース3（WebForms_Sample・net48）の順**に、ケースごとに段 1〜4 を回す（同時にでなく）。ケース 2 は直さない。
B層は変えない見込み（`OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel` は `Shared\` の `OrdTfBusiness` に作成済み。SQL 定義は `resource\Sql\`）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

範囲を書く前に、代行役が 3 ケースの今の作りを確かめた（18 回目の範囲の書き漏れの反省）：ケース 1・3 には、一覧の各行の出荷更新（`SC-ORD-01-B04`）・詳細の出荷更新（`SC-ORD-02-B03`）・ダイアログのどれも無い。ケース 1・3 の既存の E2E に、出荷のボタンの有無の期待は無い。ケース 2 は作成済み（`Views\OrdTf\Ship.cshtml`・`wwwroot\js\app\ordtf-ship.js`）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。
- 画面：`SC-ORD-04`（`I01`〜`I08`、`B01`〜`B03`）。`SC-ORD-01` に `B04`（一覧の各行）、`SC-ORD-02` に `B03`（詳細）を足す。
- イベント：`EV-ORD-401`〜`404`（表示・確定と情報更新・取消・閉じる）と、`EV-ORD-108`（一覧から。閉じた後に同じ条件で再検索。F-5）・`EV-ORD-205`（詳細から。閉じた後に詳細を最新化）。
- **決定記録はすべて当てる**：`LLD/Decisions/Orders.md`・`Common.md` のうち、出荷ダイアログ・その呼び出し元に当たるもの（ケース 2 の 3 回目の後に決まったものを含む）。段 1 で洗い出し、当たらないものは理由をテスト仕様に書く。ケース 2 の 3 回目の決定のレポート（`test3-testfirst-OrdTfShip-mvc-core-decisions.md`）の決定のうち、決定記録に入らなかったもの（規約の適用など）は、このケースでも同じ読みにするかを段 1 で確かめる。
- ダイアログの作り：
  - ケース 1（MVC）：規約「MVC」（ダイアログは JavaScript 機能）。元画面の上に重ねて表示する作り（`HLD/UI_FlowList.md` F-5）は計画で決める。
  - ケース 3（Web Forms）：規約「Web Forms」（子画面表示は `ShowModalScreen`）と、スキル `opentouryo-webforms-dialog`。子画面が別のウィンドウか重ねて表示かは、スキルと実物で確かめて計画に書く。E2E での扱い（ポップアップ・フレームなど）も、スキル `opentouryo-test-e2e-web` で確かめる。仕様（F-5 の「重ねて表示」）とフレームワークの作りが合わないときは、規約の適用として決定のレポートに上げる。
- メインボタン：規約「画面共通」のとおり、ダイアログのメインボタンはダイアログのフッタ部に 5 つ。一覧の `B04`・詳細の `B03` はダイアログを開くだけ（遷移だけ）なので、画面定義書の配置。
- 二重送信の防止：確定（`B01`）・取消（`B02`）は機能トランザクション。ケース 1 はスキル `opentouryo-layer-p-mvc` の多重クリックの抑止に、ケース 3 は `FxDoubleTransmissionCheck`（規約「Web Forms」）に合わせる。送信を止める画面の script の検証（出荷日の入力途中の値など）は、規約「画面共通」のとおり。確かめ方は E2E のスキルの `references/submit-guard.md`。
- 入力途中の値：出荷日（`I05`）は規約「画面共通」の入力途中の値の扱い（値を反映・保存する送信は止める。閉じる〔`B03`〕は入力を捨てる操作で止めない。`EV-ORD-404` は確認を出さずに入力を破棄する）。
- 画面の出力：DB・利用者の入力から来る文字列は、エンコードして出す（共通のレビューの観点の段 4）。
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」、`LLD/TableSchema/Orders.md`（`ORD-T2`・`T3`・`T7`、`OD-T5`・`OD-T6`）、`LLD/TableSchema/Products.md`（`UnitsInStock`、`PRD-T5`）、`HLD/Common.md`（4 節、5〜7 節の `PRE-*`・`VAL-*`・`ERR-*`、9.1 節）、`HLD/UI_FlowList.md`（F-5）、[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
- **テストの期待はケース 2 の実装ではなく、仕様と規約から起こす**。ケース 2 のテスト仕様（`test3-testfirst-OrdTfShip-mvc-core-tests.md` と、その後に出荷を直した回のテスト仕様）は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
- **`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：`SC-ORD-05`（帳票）と、そこへの遷移（`EV-ORD-204`。詳細の `B04`・`B05` は置かない）。配送管理の出荷追跡画面（`SC-SHP-04`）からの表示。ケース 2 の変更、Windows Forms、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み（足すだけ）。一覧・詳細にボタンを足すので、既存のケースの期待（列の数・ボタンの数・配置の確かめなど）が変わるなら、`Expectation-Change:` を付けて突き合わせ役に通す。段 1 で、足すボタンに触れる既存の期待を洗い出す。

## データを書き換えるテスト
- 出荷の確定・取消は `Orders` と `Products.UnitsInStock` を書き換える。**テストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。
- 在庫の不足・ちょうど 0 になる・明細が複数の商品にまたがる、なども、テストが作った商品で作る。
- 作った行は、テストが落ちても後片付けで消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。テストが登録した受注の分、受注 ID の最大は進む（IDENTITY）ので、終わりの確かめでは受注 ID の最大は比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（B層・引数・戻り値のクラスは作成済みのものを使う）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 1・MVC 5） | `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` にアクションを足す。ダイアログの中身のビューは `Views\OrdTf\Ship.cshtml` |
| P層（ケース 3・Web Forms） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfShip.aspx`・`.aspx.cs` |
| テストのクラス | E2E `OrdTfShipScreenTests`（`MVC_Sample\MVC_Sample.E2ETests\`・`WebForms_Sample\WebForms_Sample.E2ETests\`）。一覧・詳細に足すケースは作成済みのクラスに |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfShipCase13-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3） |
| 計画 | `docs/plan/test3-testfirst-OrdTfShipCase13-mvc.md`・`-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfShipCase13-decisions.md`（ケース 1・3 で 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
