# 受注詳細（登録・編集）・ケース 1・3（OrdTfEditCase13）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 1・3 に受注詳細画面（登録・編集。`SC-ORD-03`）を、テスト先行で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 17 回目）。
ケース 2 は 2 回目（[OrdTfEdit](./test3-testfirst-OrdTfEdit.md)）で作り、その後の回で直した。ケース 1・3 は受注一覧と受注詳細（照会・削除。14 回目）がある。

## 作るケース
**ケース1（MVC_Sample・net48）→ ケース3（WebForms_Sample・net48）の順**に、ケースごとに段 1〜4 を回す（同時にでなく）。ケース 2 は直さない。
B層は変えない見込み（`OrdTfEditInit`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfSave` は `Shared\` の `OrdTfBusiness` に作成済み）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。
- 画面：`SC-ORD-03`（`I01`〜`I18`、`B01`〜`B04`）。
- イベント：`EV-ORD-301`〜`309`（ケース 2 の 2 回目と同じ。読み込み・顧客選択・送料・明細行の追加と削除・商品選択・単価等の変更・保存・キャンセル）と、`EV-ORD-202`（受注詳細の「編集」から編集モードへ。14 回目に作らなかったもの）。
- **14 回目の遷移の約束を変えない**：新規登録はケース 1 が `/OrdTf/Edit?mode=new`、ケース 3 が `OrdTfEdit.aspx?mode=new`。14 回目の E2E（`新規登録_…`）が確かめているので変えない（変えるなら期待値の変更）。編集モードの URL は計画で決める。キャンセル（`EV-ORD-309`）で一覧へ戻るときの一覧状態は `DEC-ORD-86`。
- **決定記録はすべて当てる**：`LLD/Decisions/Orders.md`・`Common.md` のうち、登録・編集に当たるもの（ケース 2 の 2 回目の後に決まったもの〔例：`DEC-ORD-73`〜`77`・`79`〜`85`、`DEC-CMN-09`〜`15`〕を含む）。段 1 で洗い出し、当たらないものは理由をテスト仕様に書く。
- 二重送信の防止：保存（機能トランザクション）は、ケース 1 はスキル `opentouryo-layer-p-mvc` の多重クリックの抑止に、ケース 3 は `FxDoubleTransmissionCheck`（規約「Web Forms」）に合わせる。送信を止める画面の script の検証は、規約「画面共通」のとおり送信の処理より先に行い、止めたときは呼ばず、止めないときは必ず呼ぶ。確かめ方は E2E のスキルの `references/submit-guard.md`。
- メインボタン：保存（`B03`）はメインボタン（フッタの中。16 回目に揃えた確かめと同じ形で確かめる）。キャンセル（`B04`）は遷移だけ、明細行追加（`B01`）・行削除（`B02`）は入力支援なので、画面定義書の配置。
- 画面の出力：DB・利用者の入力から来る文字列は、エンコードして出す（共通のレビューの観点の段 4）。
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」（金額の再計算・選択肢の構築・一覧状態の保持）、`LLD/TableSchema/Orders.md` の業務ルールと桁数、`HLD/Common.md`（3 節、4 節、5〜7 節の `PRE-*`・`VAL-*`・`ERR-*`、9.1 節）、`HLD/UI_FlowList.md`（F-3・F-4）、[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
- **テストの期待はケース 2 の実装ではなく、仕様と規約から起こす**。ケース 2 のテスト仕様（`test3-testfirst-OrdTfEdit-mvc-core-tests.md` と、その後に編集を直した回のテスト仕様〔`OrdTfRevise`・`OrdTfMessages`・`OrdTfDoubleSubmit`〕）は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
- **`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：`SC-ORD-04`（出荷ダイアログ）・`SC-ORD-05`（帳票）と、そこへの遷移（`EV-ORD-108`・`204`・`205`）。F-3 の確認はキャンセル（`EV-ORD-309`）だけに作る。ケース 2 の変更、Windows Forms、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み（足すだけ）。受注詳細の編集ボタン（14 回目は「押したときの振る舞いはテストの期待にしない」）に遷移の期待を足すのは、期待を足す変更。既存のケースの期待を変えるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
- 登録・編集のテストは、**テストが自分で作った受注（と明細）だけを書き換える・消す**。既存の受注（Northwind2 の 830 件）は書き換えない。
- テストが作る顧客・商品が要るときも、テストが作って後で消す（既存の `Customers`・`Products` を書き換えない）。廃番の商品・在庫の少ない商品なども、テストが作る。
- 作った行は、テストが落ちても後片付けで消す。登録のテストは、採番された受注 ID を控えて消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。テストが登録した受注の分、受注 ID の最大は進む（IDENTITY）ので、終わりの確かめでは受注 ID の最大は比べない。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（B層・引数・戻り値のクラスは作成済みのものを使う）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 1・MVC 5） | `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` に `Edit` などのアクションを足す（今は無く、新規登録の遷移先は 404）。ビューは `Views\OrdTf\Edit.cshtml` |
| P層（ケース 3・Web Forms） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfEdit.aspx`・`.aspx.cs` |
| テストのクラス | E2E `OrdTfEditScreenTests`（`MVC_Sample\MVC_Sample.E2ETests\`・`WebForms_Sample\WebForms_Sample.E2ETests\`）。詳細・一覧に足すケースは作成済みのクラスに |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfEditCase13-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3） |
| 計画 | `docs/plan/test3-testfirst-OrdTfEditCase13-mvc.md`・`-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfEditCase13-decisions.md`（ケース 1・3 で 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
