# 受注詳細（登録・編集）と一覧・詳細からの遷移・ケース 5（OrdTfEditCase5）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 5（WSClientWin_sample。3 層 C/S の Windows Forms）に受注詳細画面（登録・編集。`SC-ORD-03`）と、受注一覧・受注詳細（照会）からの遷移を、テスト先行で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 35 回目）。
ケース 5 の受注管理は、画面ごとに 1 回ずつ回す（31 回目：受注一覧〔[OrdTfListCase5](./test3-testfirst-OrdTfListCase5.md)〕。32 回目：受注詳細〔[OrdTfDetailCase5](./test3-testfirst-OrdTfDetailCase5.md)〕。この回：登録・編集。後の回：出荷ダイアログ・帳票）。

## 作るケース
**ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`・net48）だけ。** ケース 1〜3 は直さない。
B層は変えない見込み（`OrdTfEditInit`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfSave` は `Shared\` の `OrdTfBusiness` に作成済み）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**`SC-ORD-03` と、一覧・詳細からの遷移の、今の仕様（本文と、これまでのすべての決定記録）から起こす。**
- 画面：`SC-ORD-03`（`I01`〜`I18`、`B01`〜`B04`）。`SC-ORD-01`（31 回目に作成済み）に `B03`（新規登録）を、`SC-ORD-02`（32 回目に作成済み）に `B01`（編集）を足す。
- イベント：
  - `EV-ORD-107`（受注新規登録への遷移）・`EV-ORD-202`（受注編集への遷移）
  - `EV-ORD-301`〜`309`（読み込み・顧客選択・送料・明細行の追加と削除・商品選択・単価等の変更・保存・キャンセル）。保存・キャンセルの後の戻り先と、戻った画面の状態（一覧状態の保持を含む）
- **32 回目の引き継ぎ**：`SC-ORD-02-B01` は 32 回目に置いていない（押しても動かないボタンを置かない）。この回で置き、受注詳細のテスト（D-3 など）に活性の確認（出荷済で非活性。`EV-ORD-201` 手順 8・`ORD-T4`）を足す。
- **決定記録はすべて当てる**：`LLD/Decisions/Orders.md`・`Common.md` のうち、登録・編集・その遷移に当たるもの（ケース 1・3 の 17 回目の後に決まったものを含む）。段 1 で洗い出し、1 件ずつ「ケースにする／当たらない（理由）／Windows Forms で読みが分かれるので決定に上げる」に仕分ける。
- **多重クリックの抑止**：保存（機能トランザクション）・顧客や商品の選択で B層を呼ぶ操作・遷移は、規約「WindowsForms」の 31 回目の決定 2（サーバの呼び出しの間の 2 回目を送らない）に従う。確かめ方はスキル `opentouryo-test-e2e-desktop` の「送信中の 2 回目の操作」。
- **画面の遷移と復帰**：規約「WindowsForms」の 32 回目の決定 4〜7 に従う。主画面を切り替え、一覧状態とサービス論理名は静的な保持 1 か所に置く。受注 ID の選択はリンク列。作りが決まらない強調は目で見る確認にする。
- **日付の入力**：受注日・納期・出荷日などは、規約「WindowsForms」の 31 回目の決定 3（`TextBox` に `yyyy/MM/dd`）に従う。
- **Windows Forms の画面の E2E**：書き方はスキル `opentouryo-test-e2e-desktop` に従う。期待するダイアログ（キャンセルの確認など）・Form の遷移と復帰の待ち方は、スキルの `references/dialogs-and-navigation.md` に従う。
  この回で新しく決める書き方（明細の一覧の行・セルの入力、選択肢のコントロールの選び方、非同期の自動入力の待ち方など）は、テスト仕様の 1 章にまとめ、スキルに足せる形で書く。
- **Windows Forms で仕様の読みが分かれる所**：次は、段 1 で、仕様と規約から期待が決まるかを確かめ、決まらなければ決定に上げる（ほかにも見つけたら同じ）。
  - 登録・編集のモードの渡し方（Form を開くときの引数など）と、保存・キャンセルの後の戻り先の作り（32 回目の決定 4 の主画面の切り替えに当てはめる）
  - 明細の入力のコントロール（編集できる `DataGridView` か、行ごとのコントロールか）と、商品・顧客の選択のコントロール（`ComboBox` など）
  - 項目の検証の違反の表示先（Web の「項目の直下」に当たるもの。`DEC-CMN-05`・`12`）と、共通メッセージ領域との分け方
  - 顧客・商品を選んだときの B層の呼び出し（自動入力）の間の入力・操作の扱い（多重クリックの抑止との関係）
  - キャンセルの確認（F-3。規約は `MessageBox`）の文言・ボタンと、確認で戻ったときの振る舞い
  決定の記録先は、仕様の決定なら決定記録、Windows Forms の作り方なら規約（`cmn-framework.md`「WindowsForms」）。
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」（金額の再計算・選択肢の構築・一覧状態の保持）、`LLD/TableSchema/Orders.md` の業務ルールと桁数、
  `HLD/Common.md`（3 節の金額の算出式、4 節、5〜7 節の `PRE-*`・`VAL-*`・`ERR-*`、楽観排他の 9.1 節）、`HLD/UI_FlowList.md`（F-2〜F-4）、[規約](./cmn-framework.md)「画面共通」・「WindowsForms」、
  スキル `opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`・`opentouryo-winforms-crud-screens`・`opentouryo-screen-transition`・`opentouryo-transmission`・`opentouryo-p-call-business`・`opentouryo-test-e2e-desktop`。
- **テストの期待はケース 1〜3 の実装ではなく、仕様と規約から起こす**。ケース 1・3 の登録・編集のテスト仕様（[OrdTfEditCase13](./test3-testfirst-OrdTfEditCase13.md) と、その後に編集を直した回）・ケース 5 の 31・32 回目のテスト仕様は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
- **`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

## まだ無い画面への遷移
ケース 5 には `SC-ORD-04`（出荷ダイアログ）・`05`（帳票）が無い（後の回で作る）。31・32 回目と同じく、**動かない（押せない）ボタンを置いて仕様と食い違わせない**：`SC-ORD-01-B04`（出荷更新）・`SC-ORD-02-B03`〜`B05` は置かない（遷移先の画面の回で足す）。

範囲外（作らない）：`EV-ORD-108`・`204`・`205`、`SC-ORD-04`・`05`、他のモジュールから `SC-ORD-03` へ来る遷移、ケース 1〜3、B層の変更（足りないものが見つかったら、B層のテストから足す）、WCF（`protocol="4"`）での確かめ、Web の E2E。

## 期待値の変更
無い見込み（足すだけ）。受注一覧に新規登録、受注詳細に編集のボタンを足すので、段 1 で、31・32 回目の E2E のうち期待が変わるケース（例：ボタンの並び・数を確かめるケース）が無いかを確かめる。変わるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 登録・編集のテストは、**テストが自分で作った受注（と明細）だけを書き換える・消す**。既存の受注（Northwind2 の 830 件）は書き換えない。
- テストが作る顧客・商品が要るときも、テストが作って後で消す（既存の `Customers`・`Products` を書き換えない）。廃番の商品・在庫の少ない商品なども、テストが作る。
- 作った行は、テストが落ちても後片付けで消す。登録のテストは、採番された受注 ID を控えて消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。テストが登録した受注の分、受注 ID の最大は進む（IDENTITY）ので比べない。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（全件の流しは、段 4 のレビュー役の 1 回だけ）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」。ホストの設定で確かめる）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（B層・引数・戻り値のクラスは作成済みのものを使う）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 5・Windows Forms） | `WS_sample\WSClient_sample\WSClientWin_sample\` の下に受注詳細（登録・編集）の Form（`OrdTfEdit`）。BaseForm は 31 回目の `OrdTfBaseForm`、一覧状態は 32 回目の `OrdTfState` を使う。一覧は `OrdTfList`、詳細は `OrdTfDetail`（作成済み） |
| B層 | `Shared\Business\OrdTfBusiness.cs`（作成済み。変えない見込み） |
| テストのクラス | `WS_sample\WSClient_sample\WSClientWin_sample.E2ETests\OrdTfEditScreenTests.cs`（全件の時間を見てクラスを分けてよい）。一覧・詳細に足すケースは作成済みの `OrdTf*Tests` に |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfEditCase5-winforms-tests.md` |
| 計画 | `docs/plan/test3-testfirst-OrdTfEditCase5-winforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfEditCase5-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
