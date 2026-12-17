# 受注詳細（登録・編集）の明細入力表を、編集できる DataGridView に作り直す・ケース 5（OrdTfEditGridCase5）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 5（WSClientWin_sample。3 層 C/S の Windows Forms）の受注詳細（登録・編集。`SC-ORD-03`）の明細入力表（`SC-ORD-03-I16`）を、**データ バインディングした編集できる `DataGridView`** に作り直す（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 36 回目）。

## なぜ作り直すか
35 回目（[OrdTfEditCase5](./test3-testfirst-OrdTfEditCase5.md)）は、明細入力表を**行ごとのコントロール**（行ごとに `ComboBox`・`TextBox`・`Label`・`Button`）で作った（規約「WindowsForms」の 35 回目の決定 1）。理由は「編集できる `DataGridView` だと、選択肢・行ごとの活性・セルの違反を E2E が UIA で読めない」だった。
作者はこれを NG とした：**テストの都合で画面の作りを変えない**。行ごとのコントロールは、大量のデータで性能が落ち、データ バインディングを前提に書けない。
**この回の決まり：作り（コントロール・バインディング）は、仕様・規約・性能・保守で決める。E2E で読めるかを、作りを選ぶ理由にしない。読めない所は、目で見る確認に回す**（`opentouryo-test-e2e-desktop` の `references/inputs-and-grids.md`）。

## 作るケース
**ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`・net48）だけ。** ケース 1〜3 は直さない。
B層は変えない見込み（`OrdTfEditInit`・`OrdTfProduct`・`OrdTfSave` などは作成済み）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**振る舞い（仕様）は 35 回目から変えない。変えるのは明細入力表の作りと、それを確かめる E2E。**
- 画面：`SC-ORD-03-I16`（明細入力表。商品・単価・割引率・数量・価格・在庫・明細金額・行削除）と、明細に関わる `B01`（明細行の追加）・`B02`（明細行の削除）。
- イベント：`EV-ORD-304`〜`307`（明細行の追加・削除・商品選択・単価等の変更）と、明細を含む `EV-ORD-301`（読み込み）・`308`（保存）・`309`（キャンセルの「変更あり」の判定）。
- 作り：
  - 明細入力表は、**`DataTable`（か `BindingSource`）をバインドした編集できる `DataGridView`** にする。商品は `DataGridViewComboBoxColumn`、単価・割引率・数量は文字の列、価格・在庫・明細金額は読み取り専用の列、行削除はボタン列（か、行を選んで押す外のボタン）。
  - 再計算・自動入力（`EV-ORD-306`・`307`）は、`DataGridView` のイベント（`CellValueChanged`・`CellValidating`・`CurrentCellDirtyStateChanged` など）とバインドしたデータで行う。
- **規約の 35 回目の決定 1 を取り消し、書き直す**（`cmn-framework.md`「WindowsForms」）：「入力のある表も、編集できる `DataGridView`（データ バインディング）で作る」。決定 2（項目の直下の `Label`）は、明細の外の項目（受注日・送料など）には残し、明細のセルの違反の出し方は下の段 1 の決定で決める。決定 3（呼び出しの間の 2 回目の選択）は残す。
- **Windows Forms で決まっていない作り**：次は、段 1 で、仕様（`DEC-CMN-05`・`EV-ORD-305`・`306`）と規約から決まるかを確かめ、決まらなければ決定に上げる。**選択肢の推奨の理由に「E2E で読めるか」を使わない**（作りは仕様・利用者に見える振る舞い・性能・保守で比べる）。
  - 明細のセルの項目単位の違反（`DEC-CMN-05`「該当入力項目の直下」）を、`DataGridView` でどう出すか（例：セルの `ErrorText`、行の `ErrorText`、表の下の領域）
  - 行削除の活性（明細が 2 行以上のとき。`EV-ORD-305`）を、ボタン列でどう表すか（例：1 行のときは押しても何もしない・描画で非活性に見せる・外のボタンにする）
  - 商品の選択で B層を呼ぶ間（`EV-ORD-306`）の、表の操作の扱い（規約の 35 回目の決定 3 を、コンボボックス列に当てはめる）
  決定の記録先は、Windows Forms の作り方なら規約（`cmn-framework.md`「WindowsForms」）、仕様の決定なら決定記録。
- **E2E**：書き方はスキル `opentouryo-test-e2e-desktop`（`references/inputs-and-grids.md`。セルの読み書き・値の確定・コンボボックス列の選択）に従う。
  - 35 回目の明細のケース（テスト仕様の EI・LN・WR・SV・MS・CN・RC・XD-3 など）を、1 件ずつ「そのまま確かめる（読み方だけ替える）／読めないので目で見る確認に回す（理由）」に仕分ける。**読めるもの（セルの値・合計・共通メッセージ領域・DB の値・中継の件数）は、引き続き E2E で確かめる。**
  - 目で見る確認に回すものは、目で見る確認の一覧（`docs/plan/test3-testfirst-OrdTf-visual-check.md`）に 36-x として足す。
- あわせて読む：35 回目の範囲・テスト仕様（`test3-testfirst-OrdTfEditCase5-winforms-tests.md`。1.5 の `DataGridView` の実測）・決定のレポート、規約「WindowsForms」、スキル `opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`・`opentouryo-winforms-crud-screens`・`opentouryo-test-e2e-desktop`。
- **テストの期待は仕様と規約から起こす。`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：明細の外の項目（受注情報・出荷先・顧客）の作り、振る舞い（仕様）の変更、`SC-ORD-04`・`05`、ケース 1〜3、B層の変更、WCF での確かめ、Web の E2E。

## 期待値の変更
**ある見込み。** 読めなくなる期待（例：商品の選択肢の並び・廃番を出さないこと、行削除の非活性、セルの直下の違反の文言）を E2E から外して目で見る確認に回すのは、検証の削除に当たる。
- 外す Assert は、ケースごとにテスト仕様に「外す理由（何が UIA で読めないか）と、代わりの確かめ（目で見る確認の項目）」を書く。
- コミットには `Expectation-Change:`（理由に `OpenTouryoProject/OpenTouryoCodingAgentAssets#22` を入れる）を付け、突き合わせ役（`opentouryo-expectation-reviewer`）に通して `Reviewed-with:` を書く。
- 読み方を替えるだけで期待が同じケース（例：セルの値の読み方）は、期待値の変更ではない。

## データを書き換えるテスト
- 35 回目と同じ。登録・編集のテストは、**テストが自分で作った受注（と明細）だけを書き換える・消す**。既存の受注（Northwind2 の 830 件）・顧客・商品は書き換えない。作った行は、テストが落ちても後片付けで消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。受注 ID の最大は進むので比べない。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（全件の流しは、段 4 のレビュー役の 1 回だけ）。**Windows Forms の E2E は、RDP の窓を出したまま（最小化・切断しない）流す**（切断・最小化の間は約 2.4 倍遅い。`opentouryo-test-e2e-desktop`）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 5・Windows Forms） | 作成済みの `WS_sample\WSClient_sample\WSClientWin_sample\OrdTfEdit`（明細入力表の部分を作り直す） |
| B層 | `Shared\Business\OrdTfBusiness.cs`（作成済み。変えない見込み） |
| テストのクラス | 作成済みの `OrdTfEdit*Tests`（`WSClientWin_sample.E2ETests\`）を直す |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfEditGridCase5-winforms-tests.md`（35 回目のテスト仕様から、明細の章を書き直す） |
| 計画 | `docs/plan/test3-testfirst-OrdTfEditGridCase5-winforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfEditGridCase5-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
