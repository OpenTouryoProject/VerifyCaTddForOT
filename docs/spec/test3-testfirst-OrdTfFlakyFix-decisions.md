# 既存の E2E の揺れを直す（OrdTfFlakyFix）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfFlakyFix.md)。ケース 2（`MVC_Sample_Core`）→ ケース 3（`WebForms_Sample`）→ ケース 1（`MVC_Sample`）の順に、既存の E2E の揺れ 2 つ（A 帳票の要求の記録の競合・B 編集の保存の時間切れ）を、テストだけを直して止める。
テストだけを直す回なので、ケースごとに 段 1（テスト仕様）→ 直し → 壊す確かめ → 流し（段 2 の Red・段 3 は無い）。アプリ（P層・B層・D層）・仕様・期待を確かめる行・`[Basis]` は変えない。ケース 5 は直さない。
仕様：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 34 回目）。代行が決めたことは「決めた者：代行」と書く。
この回から、全件の流しは 1 ケースにつき段 4（この回は「流し」）のレビュー役の 1 回だけ（[司令役の手順](../plan/cmn-testfirst.md)。5d61c84）。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| テストの補助（各ケースの `*.E2ETests`。Playwright の E2E。`OrdTfReportScreenTests`・`OrdTfEditScreenTests` と、洗い出しで見つかったクラス） | 低 | 原則として見ない。期待を確かめる行・`[Basis]`・テストの名前に差分が無いこと（範囲「期待値の変更」） |
| P層の画面・B層・D層・すべての画面に効く共通の部分 | 中〜**高** | 変えない（範囲外）。差分が出たら差し戻す。**親クラス 1・2 を直していないか** |

期待値の変更：無い見込み（範囲「期待値の変更」）。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（2026-12-13 04:56 に `scripts/db-counts.ps1` で確かめた）。

## 前の回から引き継ぐこと（[OrdTfDetailCatchup の決定のレポート](./test3-testfirst-OrdTfDetailCatchup-decisions.md)の「次の回へ引き継ぐこと」・終わり 2）

- 既存の E2E の揺れ 2 つ（この回の範囲）。直す前のケースの全件で A・B のテストが落ちたら「既知の揺れ」として、ほかの失敗と分けて数える。
- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。件数は上の始めの値。
- 全件の流しを重ねて起動させない。外の E2E が動いていたら終わるまで待つ（手順の決まり文句を実装役・レビュー役に渡す）。
- コンテナの再起動の方針：`no` のまま（`docker update` で変えない）。止まっていたら `docker start localservicesondocker-sqlserver-1` で起こし、件数を確かめる。`Start-Services.ps1`・`Reboot-Services.ps1` は使わない。コンテナ・Northwind2 が無いときは人に上げる。
- 各段の始めに、ケース 1・3 では `aspnet_state` が Running かを確かめる。DB にも Docker の CLI にも繋がらないときは Rancher Desktop を起動してからコンテナを起こす（手順の「着手と各段の始めの確かめ」。5d61c84）。
- E2E の揺れは、流しごとに、外の作業・デスクトップの操作との重なりとあわせて書く。

## 仕様の決定・実装の決定

（段 1 の後に書く）

## 既知の揺れ（直す前のケースの全件で落ちた A・B）

（流しの後に書く）

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。代行の待ち（依頼を書いた時刻 → 答えの時刻）は、人の判断の待ちと分けて書く。全件の流し（レビュー役の 1 回）の時間は、ケースごとに別に書く。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-13 04:56:27 → 05:00 | 手順・取り決め・対象の仕様・観点を読む → コンテナ Up 6 時間（restart=no。変えない）・件数は始めの値どおり・aspnet_state は Running（手動）・テストのプロセス無し・外の E2E 無し・物理メモリの空き約 9.2 GB・Rancher Desktop は 12-12 22:39 から動いている。仕様のクローンは proxy/ord-management（= origin）の 401ef15。verify は origin/verify より 2 つ先（5d61c84・4c1c883。未 push） |
