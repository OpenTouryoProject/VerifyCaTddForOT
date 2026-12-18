# 出荷ステータス更新ダイアログ・ケース 5（OrdTfShipCase5）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 5（WSClientWin_sample。3 層 C/S の Windows Forms）に出荷ステータス更新ダイアログ（`SC-ORD-04`）と、受注一覧・受注詳細からの呼び出しを、テスト先行で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 38 回目）。
ケース 5 の受注管理は、画面ごとに 1 回ずつ回している（31 回目：一覧。32 回目：詳細。35・36 回目：登録・編集。37 回目：B層を呼ぶイベントの結線の直し。この回：出荷ダイアログ。後の回：帳票）。ケース 1〜3 の出荷ダイアログは 3・19 回目に作成済み。

## 作るケース
**ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`・net48）だけ。** ケース 1〜3 は直さない。
B層は変えない見込み（`OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel` は `Shared\` の `OrdTfBusiness` に作成済み）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**`SC-ORD-04` と、一覧・詳細からの呼び出しの、今の仕様（本文と、これまでのすべての決定記録）から起こす。**
- 画面：`SC-ORD-04`（`I01`〜`I08`、`B01`〜`B03`）。`SC-ORD-01`（作成済み）に `B04`（一覧の各行の出荷更新）を、`SC-ORD-02`（作成済み）に `B03`（出荷更新）を足す。
- イベント：`EV-ORD-401`〜`404`（表示・確定と情報更新・取消・閉じる）と、`EV-ORD-108`（一覧から。閉じた後に同じ条件で再検索。F-5）・`EV-ORD-205`（詳細から。閉じた後に詳細を最新化）。
- **35 回目までの引き継ぎ**：`SC-ORD-01-B04`・`SC-ORD-02-B03` は、動かないボタンを置かないために置いていない。この回で置く（帳票の `SC-ORD-02-B04`・`B05` は置かない）。
- **決定記録はすべて当てる**：`LLD/Decisions/Orders.md`・`Common.md` のうち、出荷ダイアログ・その呼び出し元に当たるもの（ケース 1〜3 の 19 回目の後に決まったものを含む）。段 1 で洗い出し、1 件ずつ「ケースにする／当たらない（理由）／Windows Forms で読みが分かれるので決定に上げる」に仕分ける。
- **規約「WindowsForms」をすべて当てる**（31〜37 回目の決定）。特に：
  - B層を呼ぶ所は、フレームワークの結線（`UOC_btn…_Click`）に載せる。自動結線の対象外のイベント（一覧の行のボタンの列など）から呼ぶなら隠しボタン（36 回目の決定 7・37 回目。スキル `opentouryo-layer-p-winforms-event`「隠しボタンで B層を呼ぶときの作り」）。
  - 確認（`MessageBox`）の後に B層を呼ぶボタン（確定・取消）は、UOC の中で確認してから呼ぶ。`BeginInvoke` で遅らせない（37 回目の決定 1）。
  - 多重クリックの抑止（31 回目の決定 2）、日付の入力（31 回目の決定 3。出荷日 `I05`）、画面の遷移と復帰（32 回目の決定 4〜7）。
- **Windows Forms で仕様の読みが分かれる所**：次は、段 1 で、仕様と規約から期待が決まるかを確かめ、決まらなければ決定に上げる（ほかにも見つけたら同じ）。**推奨の理由に「E2E で読めるか」を使わない**（作りは仕様・利用者に見える振る舞い・性能・保守で比べる）。
  - ダイアログの作り（F-5「元画面の上に重ねて表示」に当たるもの。子フォームの `ShowDialog(this)` など。スキル `opentouryo-winforms-crud-screens`・`opentouryo-layer-p-winforms-screen`）と、閉じた後の元画面の再検索・最新化（`EV-ORD-108`・`205`）の作り
  - 一覧の各行の出荷更新（`SC-ORD-01-B04`）を、表のボタン列にするか、行を選んで押す外のボタンにするか
  - 在庫の明細（`I06`〜`I08` など。表示だけの一覧）のコントロール
  - 確定・取消の確認の文言・ボタン（F-5。規約は `MessageBox`）と、確認で戻ったときの振る舞い
  決定の記録先は、仕様の決定なら決定記録、Windows Forms の作り方なら規約（`cmn-framework.md`「WindowsForms」）。
- **E2E**：書き方はスキル `opentouryo-test-e2e-desktop` に従う（`references/dialogs-and-navigation.md`：確認を出すボタンは `PostMessage` で押す・子フォームの待ち方。`references/inputs-and-grids.md`：表の読み方。読めない所は目で見る確認〔38-x〕に回し、作りは変えない）。B層の呼び出しが結線を通ったことは、アクセスログで確かめてよい（同スキル）。
- **ついでに直す**：`OrdTfDetail.cs` の先頭の BOM の 2 重（`EF BB BF EF BB BF`。37 回目の終わり 3）を 1 つに直す（この回で詳細に `B03` を足すため）。
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」、`LLD/TableSchema/Orders.md`（`ORD-T2`・`T3`・`T7`、`OD-T5`・`OD-T6`）、`LLD/TableSchema/Products.md`（`UnitsInStock`、`PRD-T5`）、`HLD/Common.md`（4 節、5〜7 節の `PRE-*`・`VAL-*`・`ERR-*`、9.1 節）、`HLD/UI_FlowList.md`（F-5）、[規約](./cmn-framework.md)「画面共通」・「WindowsForms」、スキル `opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`・`opentouryo-winforms-crud-screens`・`opentouryo-screen-transition`・`opentouryo-p-call-business`・`opentouryo-test-e2e-desktop`。
- **テストの期待はケース 1〜3 の実装ではなく、仕様と規約から起こす**。ケース 1〜3 の出荷のテスト仕様（`test3-testfirst-OrdTfShip-mvc-core-tests.md`・`test3-testfirst-OrdTfShipCase13-*-tests.md` と、その後に出荷を直した回）・ケース 5 の 31〜37 回目のテスト仕様は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
- **`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：`SC-ORD-05`（帳票）と、そこへの遷移（`EV-ORD-204`。詳細の `B04`・`B05` は置かない）。配送管理の出荷追跡画面（`SC-SHP-04`）からの表示。ケース 1〜3、B層の変更（足りないものが見つかったら、B層のテストから足す）、WCF（`protocol="4"`）での確かめ、Web の E2E。

## 期待値の変更
無い見込み（足すだけ）。一覧・詳細にボタンを足すので、段 1 で、31〜37 回目の E2E のうち期待が変わるケース（ボタンの並び・数・列の数、アクセスログの行の数え方など）が無いかを確かめる。変わるなら、`Expectation-Change:`（理由に `OpenTouryoProject/OpenTouryoCodingAgentAssets#22`）を付けて突き合わせ役（`opentouryo-expectation-reviewer`）に通す。

## データを書き換えるテスト
- 出荷の確定・取消は `Orders` と `Products.UnitsInStock` を書き換える。**テストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。
- 在庫の不足・ちょうど 0 になる・明細が複数の商品にまたがる、なども、テストが作った商品で作る。
- 作った行は、テストが落ちても後片付けで消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（全件の流しは、段 4 のレビュー役の 1 回だけ。流しをつながない。1 回の起動で 1 組だけ）。**Windows Forms の E2E は、RDP の窓を出したまま（最小化・切断しない）流す。**
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（B層・引数・戻り値のクラスは作成済みのものを使う）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 5・Windows Forms） | `WS_sample\WSClient_sample\WSClientWin_sample\` の下に出荷ダイアログの Form（`OrdTfShip`）。BaseForm は `OrdTfBaseForm`、一覧状態は `OrdTfState`。一覧 `OrdTfList`・詳細 `OrdTfDetail` に呼び出しを足す |
| B層 | `Shared\Business\OrdTfBusiness.cs`（作成済み。変えない見込み） |
| テストのクラス | `WS_sample\WSClient_sample\WSClientWin_sample.E2ETests\OrdTfShipScreenTests.cs`（全件の時間を見てクラスを分けてよい）。一覧・詳細に足すケースは作成済みの `OrdTf*Tests` に |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfShipCase5-winforms-tests.md` |
| 計画 | `docs/plan/test3-testfirst-OrdTfShipCase5-winforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfShipCase5-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
