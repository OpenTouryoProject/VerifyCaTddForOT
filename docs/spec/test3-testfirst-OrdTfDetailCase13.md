# 受注詳細（照会・削除）と一覧からの遷移・ケース 1・3（OrdTfDetailCase13）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 1・3 に受注詳細画面（照会・削除）と、受注一覧からの遷移・一覧への復帰を、テスト先行で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 14 回目）。
ケース 2 は 1 回目（[OrdTfDetail](./test3-testfirst-OrdTfDetail.md)）で作り、その後の回で直した。ケース 1・3 は受注一覧だけがある。

## 作るケース
**ケース1（MVC_Sample・net48）→ ケース3（WebForms_Sample・net48）の順**に、ケースごとに段 1〜4 を回す（同時にでなく。10 回目と同じ）。ケース 2 は直さない。
B層は変えない見込み（`OrdTfDetail`・`OrdTfDelete` は `Shared\` の `OrdTfBusiness` に作成済み）。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 作る範囲（仕様の ID）
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。
- 画面：`SC-ORD-02`（`I01`〜`I20`、`B01`、`B02`、`B06`）。`SC-ORD-01` に `B03` と、`I06` の受注 ID 列の選択（`EV-ORD-106`）を足す。
- イベント：
  - `EV-ORD-106`（受注詳細への遷移）・`EV-ORD-107`（受注新規登録への遷移。下の「まだ無い画面への遷移」）
  - `EV-ORD-201`（受注詳細のページ読み込み。`ERR-NOTFOUND` を含む）・`EV-ORD-203`（受注の削除。`ERR-CONFLICT`・`ERR-NOTFOUND` を含む）・`EV-ORD-206`（受注一覧への復帰）
  - 受注一覧に戻ったときの一覧状態の復元（画面遷移 F-2、`EV-ORD-101` の復元、`LLD/EventSpec/Orders.md`「共通の処理」の一覧状態の保持）。並べ替え・ページ番号を含む（ケース 1・3 の一覧は 10 回目に並べ替え・ページ番号の入力を足した）
- **決定記録はすべて当てる**：`LLD/Decisions/Orders.md`・`Common.md` のうち、受注詳細・削除・一覧への復帰に当たるもの（例：`DEC-ORD-18`〜`28`・`24`・`66`・`73`〜`78`〔出荷済の受注は削除できない〕、`DEC-CMN-*`）。段 1 で洗い出し、当たらないものは理由をテスト仕様に書く。
- 二重送信の防止：削除・一覧への復帰の送信は、ケース 1 はスキル `opentouryo-layer-p-mvc` の多重クリックの抑止に、ケース 3 は `FxDoubleTransmissionCheck`（規約「Web Forms」）に合わせる。確かめ方は E2E のスキルの `references/submit-guard.md`。
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」（受注検索クエリ・状況の判定・金額の再計算・一覧状態の保持）、`LLD/TableSchema/Orders.md` の業務ルール（`ORD-T4`・`ORD-T7`・`ORD-T8`）、
  `HLD/Common.md`（3 節の金額の算出式・メッセージ表示・`PRE-*`・`ERR-*`・楽観排他の 9.1 節）、`HLD/UI_FlowList.md`（F-2・F-4）、[規約](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
- **テストの期待はケース 2 の実装ではなく、仕様と規約から起こす**。ケース 2 のテスト仕様（`test3-testfirst-OrdTfDetail-mvc-core-tests.md` と、その後に詳細を直した回のテスト仕様〔`OrdTfRevise`・`OrdTfMessages`・`OrdTfDoubleSubmit`〕）は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる。
- **`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

## まだ無い画面への遷移
ケース 1・3 には `SC-ORD-03`〜`05` が無い（作る回は後で決める）。この回では、ケース 2 の 1 回目と同じにする：
- `SC-ORD-01-B03`（新規登録）を置き、`EV-ORD-107` は「一覧状態を保持し、登録モードで `SC-ORD-03` の URL へ遷移する」ところまでを作って確かめる（遷移先の URL・パラメータは計画で決める。遷移先が無いことはテストの期待にしない）。
- `SC-ORD-02-B01`（編集）を置き、`EV-ORD-201` 手順 8 の活性（出荷済で非活性。`ORD-T4`）を確かめる。**`EV-ORD-202`（編集への遷移）は作らない**。押したときの振る舞いはテストの期待にしない。

範囲外（作らない）：`EV-ORD-108`（出荷ダイアログ）、`EV-ORD-202`・`204`・`205`、`SC-ORD-03`〜`05`、`SC-ORD-02-B03`（出荷更新）・`B04`（納品書）・`B05`（請求書）、他のモジュールから `SC-ORD-02` へ来る遷移、ケース 2 の変更、Windows Forms、`_Layout.cshtml`・マスタ ページ・共通の JS・CSS の変更。

## 期待値の変更
無い見込み（足すだけ）。受注一覧に `B03` と受注 ID 列の選択を足すので、段 1 で、前の回までのケース 1・3 の E2E（各 81 件）のうち期待が変わるケースが無いかを確かめる。変わるなら、`Expectation-Change:` を付けて突き合わせ役に通す。

## データを書き換えるテスト
削除（`EV-ORD-203`）のテストは、**テストが自分で作った受注（と明細）だけを消す**。既存の受注（Northwind2 の 830 件）は消さない・書き換えない。
作った行は、テストが落ちても後片付けで消す。始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 を確かめる手順を、計画に入れる（足した受注の ID は 11077 より大きい）。
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま（B層・引数・戻り値のクラスは作成済みのものを使う）。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 1・MVC 5） | `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` にアクションを足し、ビューは `Views\OrdTf\Detail.cshtml`。一覧は `Views\OrdTf\Index.cshtml`（作成済み） |
| P層（ケース 3・Web Forms） | `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfDetail.aspx`・`.aspx.cs`。一覧は `OrdTf.aspx`（作成済み） |
| テストのクラス | E2E `OrdTfDetailScreenTests`（`MVC_Sample\MVC_Sample.E2ETests\`・`WebForms_Sample\WebForms_Sample.E2ETests\`）。一覧に足すケースは作成済みの `OrdTfScreenTests` に。補助は作成済みの `SubmitGuard.cs` を使う |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfDetailCase13-mvc-tests.md`（ケース 1）・`docs/spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md`（ケース 3） |
| 計画 | `docs/plan/test3-testfirst-OrdTfDetailCase13-mvc.md`・`-webforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfDetailCase13-decisions.md`（ケース 1・3 で 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
