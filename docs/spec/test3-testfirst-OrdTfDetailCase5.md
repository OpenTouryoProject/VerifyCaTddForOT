# 受注詳細（照会・削除）と一覧からの遷移・ケース 5（OrdTfDetailCase5）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 5（WSClientWin_sample。3 層 C/S の Windows Forms）に受注詳細画面（照会・削除）と、受注一覧からの遷移・一覧への復帰を、テスト先行で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 32 回目）。
ケース 5 の受注管理は、画面ごとに 1 回ずつ回す（31 回目：受注一覧〔[OrdTfListCase5](./test3-testfirst-OrdTfListCase5.md)〕。この回：受注詳細。後の回：編集・出荷ダイアログ・帳票）。

## 作るケース
**ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`・net48）だけ。** ケース 1〜3 は直さない。
B層は変えない見込み（`OrdTfDetail`・`OrdTfDelete` は `Shared\` の `OrdTfBusiness` に作成済み）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**`SC-ORD-02` と受注一覧の遷移・復帰の、今の仕様（本文と、これまでのすべての決定記録）から起こす。**
- 画面：`SC-ORD-02`（`I01`〜`I20`、`B01`、`B02`、`B06`）。`SC-ORD-01`（31 回目に作成済み）に、`I06` の受注 ID の選択（`EV-ORD-106`）を足す。
- イベント：
  - `EV-ORD-106`（受注詳細への遷移）
  - `EV-ORD-201`（受注詳細のページ読み込み。`ERR-NOTFOUND` を含む）・`EV-ORD-203`（受注の削除。確認・`ERR-CONFLICT`・`ERR-NOTFOUND` を含む）・`EV-ORD-206`（受注一覧への復帰）
  - 受注一覧に戻ったときの一覧状態の復元（画面遷移 F-2、`EV-ORD-101` の復元、`LLD/EventSpec/Orders.md`「共通の処理」の一覧状態の保持。並べ替え・ページ番号を含む）。31 回目に範囲外にした `EV-ORD-101` 手順 3 の保持された状態・`DEC-ORD-19`・`23`・`28`・`51`・`DEC-CMN-17` はこの回で当てる
- **決定記録はすべて当てる**：`LLD/Decisions/Orders.md`・`Common.md` のうち、受注詳細・削除・一覧への復帰に当たるもの（例：`DEC-ORD-18`〜`28`・`66`・`73`〜`78`〔出荷済の受注は削除できない〕、`DEC-CMN-*`）。段 1 で洗い出し、1 件ずつ「ケースにする／当たらない（理由）／Windows Forms で読みが分かれるので決定に上げる」に仕分ける。当たらないものは理由をテスト仕様に書く。
- **多重クリックの抑止**：削除・一覧への復帰は、31 回目の決定 2（規約「WindowsForms」。サーバの呼び出しの間の 2 回目を送らない）に従う。確かめ方はスキル `opentouryo-test-e2e-desktop` の「送信中の 2 回目の操作」。
- **Windows Forms の画面の E2E**：書き方はスキル `opentouryo-test-e2e-desktop`（31 回目のテスト仕様 1 章をスキルにしたもの）に従う。この回で新しく決める書き方（**期待するダイアログ**〔削除の確認の `MessageBox`〕の操作と読み方、**画面の遷移**〔Form の切り替え・閉じ方〕の待ち方）は、テスト仕様の 1 章に、スキルに足せる形で書く。31 回目の E2E のクラス（`OrdTf*Tests`）と道具（`Ui`・`ClientApp`・`E2EFixture`・`CountingProxy`）は使い回し、変えるときは段 2 で（変えた理由を書く）。
- **Windows Forms で仕様の読みが分かれる所**：次は、段 1 で、仕様と規約から期待が決まるかを確かめ、決まらなければ決定に上げる（ほかにも見つけたら同じ）。
  - 一覧から詳細への遷移と、詳細から一覧への復帰の作り（Form を開き直すか・同じ Form を隠すか・モーダルか）と、一覧状態の保持の置き場所（Web の Session に当たるもの）
  - 受注 ID の選択のコントロール（`DataGridView` のリンクの列か、セルのダブルクリックか、行の選択とボタンか）
  - 削除の確認（規約は `MessageBox`）の文言・ボタンと、確認でキャンセルしたときの振る舞い
  - 削除の後・`ERR-NOTFOUND` のときの戻り先と、一覧に出すメッセージ
  決定の記録先は、仕様の決定なら決定記録、Windows Forms の作り方なら規約（`cmn-framework.md`「WindowsForms」）。
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」（受注検索クエリ・状況の判定・金額の再計算・一覧状態の保持）、`LLD/TableSchema/Orders.md` の業務ルール（`ORD-T4`・`ORD-T7`・`ORD-T8`）、
  `HLD/Common.md`（3 節の金額の算出式・メッセージ表示・`PRE-*`・`ERR-*`・楽観排他の 9.1 節）、`HLD/UI_FlowList.md`（F-2・F-4）、[規約](./cmn-framework.md)「画面共通」・「WindowsForms」、
  スキル `opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`・`opentouryo-winforms-crud-screens`・`opentouryo-screen-transition`・`opentouryo-transmission`・`opentouryo-p-call-business`・`opentouryo-test-e2e-desktop`。
- **テストの期待はケース 1〜3 の実装ではなく、仕様と規約から起こす**。ケース 1・3 の受注詳細のテスト仕様（[OrdTfDetailCase13](./test3-testfirst-OrdTfDetailCase13.md) と、その後に詳細を直した回）は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
- **`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

## まだ無い画面への遷移
ケース 5 には `SC-ORD-03`〜`05` が無い（後の回で作る）。この回では、31 回目と同じく、**動かない（押せない）ボタンを置いて仕様と食い違わせない**：
- `SC-ORD-02-B01`（編集）は、`EV-ORD-201` 手順 8 の活性（出荷済で非活性。`ORD-T4`）を確かめるために置くかを段 1 で決める（置くなら、押したときの振る舞いはテストの期待にしない。`EV-ORD-202` は作らない）。決めたことと理由をテスト仕様に書く。
- `SC-ORD-01-B03`（新規登録）・`B04`（出荷更新）・`SC-ORD-02-B03`〜`B05` は置かない（遷移先の画面の回で足す）。

範囲外（作らない）：`EV-ORD-107`・`108`・`202`・`204`・`205`、`SC-ORD-03`〜`05`、他のモジュールから `SC-ORD-02` へ来る遷移、ケース 1〜3、B層の変更（足りないものが見つかったら、B層のテストから足す）、WCF（`protocol="4"`）での確かめ、Web の E2E。

## 期待値の変更
無い見込み（足すだけ）。受注一覧に受注 ID の選択を足し、一覧の作り（遷移・復帰）を変えるので、段 1 で、31 回目の E2E（89 件）のうち期待が変わるケースが無いかを確かめる。変わるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
削除（`EV-ORD-203`）のテストは、**テストが自分で作った受注（と明細）だけを消す**。既存の受注（Northwind2 の 830 件）は消さない・書き換えない。
作った行は、テストが落ちても後片付けで消す。**件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（足した受注の ID は 11077 より大きい）。
流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」。ホストの設定で確かめる）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（B層・引数・戻り値のクラスは作成済みのものを使う）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 5・Windows Forms） | `WS_sample\WSClient_sample\WSClientWin_sample\` の下に受注詳細の Form（`OrdTfDetail`）。BaseForm は 31 回目の `OrdTfBaseForm` を使う。一覧は `OrdTfList`（作成済み） |
| B層 | `Shared\Business\OrdTfBusiness.cs`（作成済み。変えない見込み） |
| テストのクラス | `WS_sample\WSClient_sample\WSClientWin_sample.E2ETests\OrdTfDetailScreenTests.cs`（全件の時間を見てクラスを分けてよい）。一覧に足すケースは作成済みの `OrdTf*Tests` に |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfDetailCase5-winforms-tests.md` |
| 計画 | `docs/plan/test3-testfirst-OrdTfDetailCase5-winforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfDetailCase5-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
