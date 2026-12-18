# B層を呼ぶ標準のイベントを、隠しボタン経由に直す・ケース 5（OrdTfHiddenBtnCase5）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfHiddenBtnCase5.md)。ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`。3 層 C/S の Windows Forms・net48）の受注一覧（`OrdTfList`）・受注詳細（登録・編集。`OrdTfEdit`）で、B層を呼ぶ標準の .NET のイベントを、隠しボタン（`HiddenButton.DoClick()`）経由でフレームワークの結線に載せる（規約「WindowsForms」36 回目の決定 7）。
段 1〜4。B 層は作成済み（`Shared\`。変えない見込み）。ケース 1〜3 は直さない。
仕様：NorthwindDbSampleSpec@5c92f0d（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 37 回目）。代行が決めたことは「決めた者：代行」と書く。

**この回の決まり（作者の方針）**：画面の作りは、仕様・規約・性能・保守で決める。**E2E で読めるかを、作りを選ぶ理由にしない。** 読めない所は目で見る確認に回す。決定の推奨の理由にも「E2E で読めるか」を使わない。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| すべての画面に効く共通の部分（規約 `cmn-framework.md`「WindowsForms」36 回目の決定 7 の書き直し。`Program.cs` の `Application.ThreadException` を残すかを段 1 で決める。WSClientWin_sample の BaseForm・`app.config` は変えない見込み） | 中〜高 | 設定の既定値・接続先の変更、**親クラス 1・2 を直していないか** |
| P層の画面（WSClientWin_sample の受注一覧 `OrdTfList`・受注詳細〔登録・編集〕`OrdTfEdit` の、B層を呼ぶイベントの受け方） | 中 | 入力の検証（`VAL-*`）、更新（保存）の前の YES/NO の確認、エラーの表示（`ERR-*`） |
| テストの補助（`WSClientWin_sample.E2ETests`。FlaUI の E2E） | 低 | 原則として見ない |
| B層の業務ロジック（`Shared\Business\OrdTfBusiness.cs`） | **高** | 変えない見込み（変えたら、B層のテストから足し、net10.0 → net48 の順に全件流す） |

期待値の変更：**無い見込み**（隠しボタン経由でも、利用者に見える振る舞い・DB・中継の件数は変わらない）。Assert を外す・弱める必要が出たら、外す Assert ごとに理由と代わりの確かめ（目で見る確認 37-x）をテスト仕様に書き、コミットに `Expectation-Change:`（理由に OpenTouryoProject/OpenTouryoCodingAgentAssets#22）と、突き合わせ役 `opentouryo-expectation-reviewer` の `Reviewed-with:` を付ける。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（2026-12-18 09:32 に `scripts/db-counts.ps1` で確かめた。コンテナ `localservicesondocker-sqlserver-1` は Up 16 時間）。

## 前の回から引き継ぐこと（[OrdTfEditGridCase5 の決定のレポート](./test3-testfirst-OrdTfEditGridCase5-decisions.md)）

- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。件数は上の始めの値。
- 全件の流しを重ねて起動させない。外の E2E と外のリポジトリの組み立てが動いていたら終わるまで待つ（手順の決まり文句を実装役・レビュー役に渡す）。
- 全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ（手順の「全件を流す回数」の表と箇条を実装役・レビュー役に渡す）。流しをスクリプト・ループ・`&&` でつながない（1 回の起動で 1 組。36 回目の後に手順と役の定義に足した）。
- コンテナの再起動の方針：`no` のまま（作者の指示）。止まっていたら `docker start localservicesondocker-sqlserver-1` で起こし、件数を確かめる。`Start-Services.ps1`・`Reboot-Services.ps1` は使わない。コンテナ・Northwind2 が無いときは人に上げる。
- Windows Forms の E2E の流しの前後に、このセッションに知らせる。**RDP の窓は出したまま（最小化・切断しない）で流す**。揺れは、流しごとに、外の作業・デスクトップの操作との重なりとあわせて書く。
- 36 回目の後に直したもの：スキル `opentouryo-test-e2e-desktop`（`references/inputs-and-grids.md`：実クライアントの測り）・`opentouryo-winforms-crud-screens`（表を無効にした後のフォーカスの戻しなど）。目で見る確認の一覧の 35-3 を消し、35-4 を送料の違反だけにした（作者の指示。明細の分は 36-3・36-4 に置き換わった）。
- 既知の揺れの候補：XD-1（36 回目の「既知の揺れ」）。

## 仕様の決定

（段 1 の後に書く）

## 既知の揺れ

- **XD-1**（`OrdTfEditMessageTests`。保存の多重クリック）：36 回目の揺れの候補（直す前のコードで連続して落ち、その後は通った。原因不明）。全件で落ちたら、手順の決まり（そのテストだけを流し直す）で扱う。

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-18 09:32:14 → | 手順・取り決め・対象の仕様・観点・36 回目の決定のレポートを読む → コンテナ Up 16 時間・restart=no（変えない。作者の指示）→ 件数は始めの値どおり（09:32:28）→ テストのプロセス・外の E2E：無し。物理メモリの空き約 8.1 GB。仕様のクローンは proxy/ord-management の 5c92f0d（origin と一致）。verify は 8a65e7d（この回の範囲・観点。未 push）→ 目で見る確認の一覧の 35-3・35-4 を直した（作者の指示） |
