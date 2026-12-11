# ケース 1〜3 の受注詳細を DEC-ORD-104・105 に合わせる（OrdTfDetailCatchup）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfDetailCatchup.md)。ケース 1（`MVC_Sample`）→ ケース 3（`WebForms_Sample`）→ ケース 2（`MVC_Sample_Core`）の順に、受注詳細の削除を DEC-ORD-105 に合わせ、DEC-ORD-104・105 のケースを足す。
ケースごとに段 1〜4。B 層は変えない見込み（`Shared\`。4 ケースで共用）。ケース 5 は直さない。
仕様：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 33 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面（ケース 1・2 の `Controllers\OrdTfController.cs` の `Delete`・一覧の復元、ケース 3 の `Aspx\OrdTf\OrdTfDetail.aspx.cs`・一覧の復元） | 中 | エラーの表示（`ERR-*`）、更新（削除）の前の YES/NO の確認、状態を変える要求の CSRF 対策（Web） |
| テストの補助（各ケースの `*.E2ETests`。Playwright の E2E） | 低 | 原則として見ない |
| すべての画面に効く共通の部分（`_Layout.cshtml`・マスタ ページ・設定） | 中〜高 | 変えない（範囲外）。受注を消す仕掛けが設定・共通の部分に入るなら、ここに当たる。**親クラス 1・2 を直していないか** |
| B層の業務ロジック（`Shared\Business\OrdTfBusiness.cs`） | **高** | 変えない見込み（変えたら、B層のテストから足し、net10.0 → net48 の順に全件流す） |

期待値の変更：無い見込み（足すだけ）。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（2026-12-12 00:27:32 に `scripts/db-counts.ps1` で確かめた）。

## 前の回から引き継ぐこと（[OrdTfDetailCase5 の決定のレポート](./test3-testfirst-OrdTfDetailCase5-decisions.md)の終わり 3）

- ケース 1〜3 の受注詳細と DEC-ORD-104・105 の食い違い・テストの不足（この回の範囲）。
- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。件数は上の始めの値。
- 全件の流しを重ねて起動させない。外の E2E が動いていたら終わるまで待つ（手順の決まり文句を実装役・レビュー役に渡す）。
- コンテナの再起動の方針：`no` のまま（`docker update` で変えない）。止まっていたら `docker start localservicesondocker-sqlserver-1` で起こし、件数を確かめる。`Start-Services.ps1`・`Reboot-Services.ps1` は使わない。コンテナ・Northwind2 が無いときは人に上げる。
- E2E の揺れは、全件の流しごとに、外の作業・デスクトップの操作との重なりとあわせて書く。

## 仕様の決定

- ケース 1（[テスト仕様](./test3-testfirst-OrdTfDetailCatchup-mvc-tests.md)）：段 1 で仕様の決定・規約の決定は無し（レビュー役が確かめた。期待は DEC-ORD-104・105・28・78・80・81、DEC-CMN-08・17 で決まる）。
  - 受注を消す仕掛けは、実装にも DB にも手を入れず、テストの補助だけで作る（実装の決定。テスト仕様 1.2・7 章）：B層の削除の最初の読み（`Orders WITH (UPDLOCK, ROWLOCK)`）がロックを待つ間に、別の接続で受注の削除を B層の後ろに並べ、B層のロールバックの直後・読み直しの前に受注を消す。仕掛けが働いた印（B層の要求が待っている・削除が B層の接続の後ろで待っている・解放後に 1 行を消した）を Assert にする。代行には上げていない。

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-12 00:25:20 → 00:28 | 手順・取り決め・対象の仕様・観点を読む → **VM が 00:04 に再起動しており、Docker（Rancher Desktop）が起動していなかった**（docker の CLI が daemon に繋がらず、`db-counts.ps1` も失敗）。司令役が 00:26:08 に Rancher Desktop を起動（管理者の権限は要らない）→ 00:27:05 にコンテナが Exited (255) と見えたので `docker start` → 00:27:32 に件数は始めの値どおり。restart=no（変えない）。仕様のクローンは proxy/ord-management（= origin）の 401ef15。テストのプロセス：無し。外の E2E：無し。物理メモリの空き約 9.2 GB。verify は origin/verify より 1 つ先（2f9f591。未 push） |
| ケース 1 段 0・1（テスト仕様） | 12-12 00:28 → 00:46 | 実装役 00:28〜00:35（モデル claude-sonnet-5-5。E2E 4 ケース〔CU-1〜CU-4〕。仕様の決定なし。受注を消す仕掛けは DB のロックの待ち行列で作る〔tempdb の一時表で順を実測〕）→ レビュー役 00:35〜00:40（モデル claude-opus-5-5。差し戻し：中 1〔保持するページ番号が hidden と Session の 2 か所にあり、CU-1・CU-2 は Session を確かめていない。壊す確かめの見込みの誤り〕・低 3〔外部キーの理由づけの誤りとどの実装でも通る期待／DEC-CMN-08 の根拠の漏れ／B層の要求をプロセスで絞っていない・待ちの種類の決め打ち〕）→ 実装役の直し（TestCase「前へ」と「復帰」に分けた。6 テストケース）→ レビュー役（承認・低 3〔列の食い違い／AppHost.cs の漏れ／一覧の ID の漏れ〕）→ 実装役の直し → レビュー役（承認。セルフレビューの残り 4 件：直す 1〔続けての確かめを落とす壊し方が 8 章に無い〕・問題なし 3）→ 実装役の直し → レビュー役（承認・指摘無し）→ コミット・push。件数は 00:45:57 に始めの値どおり。代行の待ち：無し。人の待ち：0 |
