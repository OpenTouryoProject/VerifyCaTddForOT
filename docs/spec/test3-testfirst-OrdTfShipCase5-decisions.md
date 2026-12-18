# 出荷ステータス更新ダイアログ・ケース 5（OrdTfShipCase5）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfShipCase5.md)。ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`。3 層 C/S の Windows Forms・net48）に、出荷ステータス更新ダイアログ（`SC-ORD-04`。`OrdTfShip`）と、受注一覧（`SC-ORD-01-B04`。`EV-ORD-108`）・受注詳細（`SC-ORD-02-B03`。`EV-ORD-205`）からの呼び出しを作る。
段 1〜4。B 層は作成済み（`Shared\` の `OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel`。変えない見込み）。ケース 1〜3 は直さない。
仕様：NorthwindDbSampleSpec@5c92f0d（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「WindowsForms」（31〜37 回目の決定）。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 38 回目）。代行が決めたことは「決めた者：代行」と書く。

**この回の決まり（作者の方針）**：画面の作りは、仕様・規約・性能・保守で決める。**E2E で読めるかを、作りを選ぶ理由にしない。** 読めない所は目で見る確認（38-x）に回す。決定の推奨の理由にも「E2E で読めるか」を使わない。B層を呼ぶ所はフレームワークの結線に載せ（対象外のイベントは隠しボタン）、確認の後に B層を呼ぶボタンは UOC の中で確認する（`BeginInvoke` で遅らせない。37 回目）。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面（WSClientWin_sample の出荷ダイアログ `OrdTfShip`〔新規〕と、受注一覧 `OrdTfList`・受注詳細 `OrdTfDetail` への出荷更新ボタンの追加） | 中 | 入力の検証（`VAL-*`。出荷日）、更新（確定・取消）の前の YES/NO の確認、エラーの表示（`ERR-*`。在庫の不足・楽観排他） |
| すべての画面に効く共通の部分（規約 `cmn-framework.md`「WindowsForms」に決定を足すなら。WSClientWin_sample の BaseForm `OrdTfBaseForm`・`app.config`・`Program.cs` は変えない見込み） | 中〜高 | 設定の既定値・接続先の変更、**親クラス 1・2 を直していないか** |
| テストの補助（`WSClientWin_sample.E2ETests`。FlaUI の E2E） | 低 | 原則として見ない |
| B層の業務ロジック（`Shared\Business\OrdTfBusiness.cs`。出荷の確定・取消は `Orders`・`Products.UnitsInStock` を更新する） | **高** | 変えない見込み（変えたら、B層のテストから足し、net10.0 → net48 の順に全件流す） |

期待値の変更：**無い見込み**（足すだけ）。一覧・詳細にボタンを足すので、31〜37 回目の E2E のうち期待が変わるもの（ボタンの数・列の数・アクセスログの行の数え方〔`OrdTfTestBase.VisibleButtons`〕）を段 1 で洗い出す。変わるものは、理由と代わりの確かめをテスト仕様に書き、コミットに `Expectation-Change:`（理由に OpenTouryoProject/OpenTouryoCodingAgentAssets#22）と、突き合わせ役 `opentouryo-expectation-reviewer` の `Reviewed-with:` を付ける。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（2026-12-18 16:00 に `scripts/db-counts.ps1` で確かめた。コンテナ `localservicesondocker-sqlserver-1` は Up 23 時間）。出荷の確定・取消は在庫を動かすので、**在庫の合計と未出荷の件数が始めと同じか**を流しの前後に必ず見る。

## 前の回から引き継ぐこと（[OrdTfHiddenBtnCase5 の決定のレポート](./test3-testfirst-OrdTfHiddenBtnCase5-decisions.md)）

- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。件数は上の始めの値。
- 全件の流しを重ねて起動させない。外の E2E と外のリポジトリの組み立てが動いていたら終わるまで待つ（手順の決まり文句を実装役・レビュー役に渡す）。
- 全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ（手順の「全件を流す回数」の表と箇条を実装役・レビュー役に渡す）。
- コンテナの再起動の方針：`no` のまま（作者の指示）。止まっていたら `docker start localservicesondocker-sqlserver-1` で起こし、件数を確かめる。`Start-Services.ps1`・`Reboot-Services.ps1` は使わない。コンテナ・Northwind2 が無いときは人に上げる。
- Windows Forms の E2E の流しの前後に、このセッションに知らせる。**RDP の窓は出したまま（最小化・切断しない）で流す**。揺れは、流しごとに、外の作業・デスクトップの操作との重なりとあわせて書く。
- `OrdTfDetail.cs` の先頭の BOM の 2 重を、この回で 1 つに直す（37 回目の終わり 3）。
- UOC の中で `MessageBox` を出すボタンは、E2E では `ButtonPress`（`PostMessage`）で押す。アクセスログを読む E2E は `OrdTfTestBase.VisibleButtons` に頼るので、画面にボタンを足す回はその一覧も直す（37 回目の「次の回へ引き継ぐこと」）。
- 37 回目の後に直したもの（push 済み）：スキル `opentouryo-layer-p-winforms-event`（隠しボタンで B層を呼ぶときの作り）・`opentouryo-test-e2e-desktop`（確認を出すボタンは `PostMessage` で押す・アクセスログの読み方・中継の失敗の注入。E2E の都合の「確認の MessageBox は BeginInvoke から出す」を外した）。手順の段 3・4 と実装役の定義に「計画を書いてから実装に着手する。計画を書き終えた時刻を、実装の前に報告に書く」を足した。

## 仕様の決定

（段 1 の後に書く）

## 既知の揺れ

（流しの後に書く）

## 終わりの判断

（段 4 の後に書く）

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-18 16:00:11 → | 手順・取り決め・対象の仕様・観点・37 回目の決定のレポートを読む → コンテナ Up 23 時間・restart=no（変えない。作者の指示）→ 件数は始めの値どおり → テストのプロセス（iisexpress・testhost・vstest・dotnet）・外の E2E：無し。**このリポジトリの `WSClientWin_sample.exe`（PID 13176、15:23:38 起動）が 1 つ残っている**（テストの実行のプロセスは無い。37 回目の後の人の目で見る確認と見て、記録して進めた。E2E を流す前に閉じてもらう）。物理メモリの空き約 4.5 GB。仕様のクローンは proxy/ord-management の 5c92f0d（origin と一致）。verify は fdbf4a9（この回の範囲・観点。未 push）→ 決定のレポートを書き始め、コミット・push（fdbf4a9 と一緒に） |
