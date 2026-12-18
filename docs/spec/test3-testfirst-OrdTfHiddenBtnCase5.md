# B層を呼ぶ標準のイベントを、隠しボタン経由に直す・ケース 5（OrdTfHiddenBtnCase5）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 5（WSClientWin_sample。3 層 C/S の Windows Forms）の受注一覧・受注詳細（登録・編集）で、**B層を呼ぶ標準の .NET のイベント**を、**隠しボタン（`HiddenButton.DoClick()`）経由でフレームワークの結線に載せる**（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 37 回目）。

## なぜ直すか
36 回目の決定 7（人〔作者〕が決めた。規約 `cmn-framework.md`「WindowsForms」36 回目の決定 7）：自動結線の対象外のイベントから B層を呼ぶときは、スキル `opentouryo-layer-p-winforms-event` のとおり、隠しボタンでフレームワークの結線に載せ、`UOC_ABEND` とアクセスログを通す。31・32・35・36 回目の画面は、標準のイベントから直接 B層を呼んでいる（`RunGuarded` で多重を止め、例外は `Program.cs` の `Application.ThreadException` で受ける）ので、規約と違う作りのまま残っている。この回で直す。
**作りは仕様・規約・保守で決める。E2E で読めるかを、作りを選ぶ理由にしない**（36 回目と同じ決まり）。

## 作るケース
**ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`・net48）だけ。** ケース 1〜3 は直さない。B層は変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 作る範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**振る舞い（仕様）は変えない。変えるのは、B層を呼ぶイベントの受け方だけ。**
- 対象（36 回目の決定のレポート「次の回へ引き継ぐこと」）：
  - 受注一覧 `OrdTfList.cs`：見出しの押下（並べ替え）と受注 ID の押下（`dgvOrderList_MouseDown`・`MouseUp`・`CellContentClick` など、B層を呼ぶもの）
  - 受注詳細（登録・編集）`OrdTfEdit.cs`：顧客の選択（`ddlCustomer.SelectedIndexChanged`）と、明細の商品の選択（`CellValueChanged` から `BeginInvoke` で呼ぶ商品の取得）
  - ほかに、標準のイベントから B層を呼ぶ所が見つかれば、段 1 で一覧に足す（見つけ方：`CallController`・B層の呼び出しを含むメソッドを、結線の経路〔`UOC_*` か標準のイベントか〕で仕分ける）
- 作り：
  - 標準のイベント → 隠しボタンの `DoClick()` → `UOC_btn…_Click`（フレームワークの結線）で B層を呼ぶ。書き方はスキル `opentouryo-layer-p-winforms-event`（`references/snippets.md`）と、OpenTouryo のサンプル `WSClientWin2_sample`（`btnHdnBtn1.DoClick()`）。隠しボタンは**コンストラクタ（`InitializeComponent()` の直後）かデザイナで足す**（`UOC_FormInit` で足すと結線されない。同スキル）。
  - **組み直すもの**：多重の抑止（`RunGuarded`・`IsBusy`）、2 回目の選択の戻し（規約 35 回目の決定 3）、呼び出しの間の表の停止とフォーカスの戻し（36 回目の決定 4・`SetGridBusy`）、行の識別の受け渡し（`DoClick()` は引数を渡せないので、フィールドで受け渡す）。
  - 例外は `UOC_ABEND` を通る形にする。`Program.cs` の `ThreadException` は、フレームワークの外の例外の受け皿として残すかを、段 1 で確かめる（規約・スキルから決まらなければ決定に上げる。推奨の理由は作りの側だけで書く）。
  - **規約**（`cmn-framework.md`「WindowsForms」36 回目の決定 7）の「今の画面はまだ直していない」を、直した後の状態に書き直す。35 回目の決定 3・36 回目の決定 4 が隠しボタンの前提で書き直しを要するなら、あわせて直す（決定の中身を変えるなら決定に上げる）。
- **E2E**：**期待は変えない見込み。** 次を確かめ直す。
  - 36 回目の LN-12・LN-13・LN-15・EI-8（商品の取得の経路）
  - 31・32・35 回目の、見出しの並べ替え・受注 ID の押下・一覧との行き来・顧客の選択・多重クリック（XD 系）のケース
  - 中継の件数・アクセスログを読むケースがあれば、隠しボタン経由で件数や順が変わらないかを段 1 で確かめる。**アクセスログに B層の呼び出しが残ること**（直す目的）を E2E で読むかは、段 1 で、読めるかを測ってから決める（読めなければ目で見る確認に回す）。
- あわせて読む：36 回目の決定のレポート（決定 7・「次の回へ引き継ぐこと」）、31・32・35・36 回目のテスト仕様、規約「WindowsForms」、スキル `opentouryo-layer-p-winforms-event`・`opentouryo-layer-p-winforms-screen`・`opentouryo-winforms-crud-screens`・`opentouryo-test-e2e-desktop`。
- **テストの期待は仕様と規約から起こす。`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：振る舞い（仕様）の変更、B層を呼ばない標準のイベント（入力の検証・再計算・表の編集など。スキルのとおり標準のままでよい）、`SC-ORD-04`・`05`（出荷のダイアログ）、ケース 1〜3、B層の変更、WCF での確かめ、Web の E2E。

## 期待値の変更
**無い見込み。** 隠しボタン経由でも、利用者に見える振る舞いと DB・中継の件数は変わらない。待ち方・読み方を替えるだけなら期待値の変更ではない。外す・弱める Assert が出たら、`Expectation-Change:`（理由に `OpenTouryoProject/OpenTouryoCodingAgentAssets#22`）と突き合わせ役（`opentouryo-expectation-reviewer`）の `Reviewed-with:` を付け、代わりの確かめを目で見る確認の一覧（37-x）に足す。

## データを書き換えるテスト
- 31〜36 回目と同じ。登録・編集のテストは、**テストが自分で作った受注（と明細）だけを書き換える・消す**。既存の受注（Northwind2 の 830 件）・顧客・商品は書き換えない。作った行は、テストが落ちても後片付けで消す。
- **件数は `scripts/db-counts.ps1` で確かめる**（実装役・レビュー役とも、テストの前後に）。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（全件の流しは、段 4 のレビュー役の 1 回だけ。**流しをスクリプト・ループ・`&&` でつながない。1 回の起動で 1 組だけ**）。**Windows Forms の E2E は、RDP の窓を出したまま（最小化・切断しない）流す。**
接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
ProgramID は **`OrdTf`** のまま。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 5・Windows Forms） | 作成済みの `WS_sample\WSClient_sample\WSClientWin_sample\OrdTfList`・`OrdTfEdit`（イベントの受け方を直す） |
| B層 | `Shared\Business\OrdTfBusiness.cs`（作成済み。変えない見込み） |
| テストのクラス | 作成済みの `OrdTf*Tests`（`WSClientWin_sample.E2ETests\`）。期待は変えない見込み |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfHiddenBtnCase5-winforms-tests.md`（確かめ直すケースの一覧と、直す前後の経路の対応） |
| 計画 | `docs/plan/test3-testfirst-OrdTfHiddenBtnCase5-winforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfHiddenBtnCase5-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
