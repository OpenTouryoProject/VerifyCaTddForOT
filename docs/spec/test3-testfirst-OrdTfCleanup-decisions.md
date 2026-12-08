# 受注管理の 3 ケースの片付け（OrdTfCleanup）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfCleanup.md)。ケース 1（MVC_Sample。[テスト仕様](./test3-testfirst-OrdTfCleanup-mvc-tests.md)・[計画](../plan/test3-testfirst-OrdTfCleanup-mvc.md)）→ ケース 3（WebForms_Sample。[テスト仕様](./test3-testfirst-OrdTfCleanup-webforms-tests.md)・[計画](../plan/test3-testfirst-OrdTfCleanup-webforms.md)）→ ケース 2（MVC_Sample_Core。[テスト仕様](./test3-testfirst-OrdTfCleanup-mvc-core-tests.md)・[計画](../plan/test3-testfirst-OrdTfCleanup-mvc-core.md)）。
仕様：NorthwindDbSampleSpec@1749953（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)（「画面共通」「WebForms」のダイアログ・子画面の枠の決まりは e2e3050）。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 24 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面（ケース 3：出荷ステータス更新の子画面 `Aspx\OrdTf\OrdTfShip.aspx` のマスタを替える〔A〕。ケース 2：帳票 `Views\OrdTf\Report.cshtml` に表示名を足す〔B〕） | 中 | 子画面の閉じる・親の再読み込み・二重送信の防止・処理中ダイアログが今までどおり動くこと（Open 棟梁の隠し項目・script を落としていないか）、印刷の対象から除く範囲 |
| すべての画面に効く共通の部分（ケース 3 の Master Page。子画面用のマスタ `Aspx\Common\Master\dialogScreen.master` を新しく作る） | 中〜高 | 既存の `footerScreen.master` とそれを使うほかの画面に差分が無いこと、**親クラス 1・2 を直していないこと** |
| テストの補助（3 ケースの `*.E2ETests` の編集・出荷のクラスの仕掛けの部品をまとめる〔C〕） | 低（ただしテストのコード。期待を確かめる行を変えないこと） | 期待を確かめる行・`[Basis]`・テストの名前に差分が無いこと |
| B層・D層 | 高・中〜高 | 変えない（この回の範囲外） |

期待値の変更：足すだけの見込み（A のケース〔ケース 3〕、B の表示名と印刷で隠す並び〔ケース 2〕）。対象の仕様は A・B に `Expectation-Change:` を付けると決めている。C で期待の行に差分があれば差し戻す。

テストのデータ：出荷・編集のクラスは `Orders`・`Order Details` などを書き換える。テストは自分で作った行だけを書き換え・消す。Northwind2 の始めの値：受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、在庫の合計 3119、未出荷 21 件、受注 ID の最大 11077（2026-12-08 14:46 に `scripts/db-counts.ps1` で確かめた。SQL Server はコンテナ `localservicesondocker-sqlserver-1`。Up 37 分・restart=no）。終わりの確かめでは受注 ID の最大は比べない（IDENTITY が進む）。

## 前の回から引き継ぐこと（[OrdTfReportCase13 の決定のレポート](./test3-testfirst-OrdTfReportCase13-decisions.md)）

- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも、テストの前後にこれで確かめるよう渡す）。
- 規約 `cmn-framework.md` の「画面共通」「WebForms」に、ダイアログ・子画面の枠の決まりを足した（e2e3050。A の根拠）。
- DB はこの回の前に初期化し直し、件数は始めの値。
- 全件の流しを重ねて起動させない（10af8f6。実装役・レビュー役への指示に入れる）。
- E2E の揺れは、20 回目の終わり 5 のとおり（Web Forms の温めの時間切れ〔Web の組み直しの直後〕・このリポジトリの外の E2E との重なり）、全件の流しごとに重なりとあわせて書く。
- 23 回目の要レビュー 1（ケース 2 の帳票種別の表示名）は、この回の B で直す。

## 仕様の決定

（段 1 のレビューの後に書く）

## E2E の揺れ

（全件の流しごとに書く）

## 段ごとの指摘（レビュー役）

（段ごとに書く）

## 終わりの判断

（完了の報告の前に書く）

## 要レビュー（決定記録に入らないもの）

（完了の報告の前に書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-08 14:45:41 → 14:48 | 手順・取り決め・対象の仕様・観点・前の回の決定のレポートを読む → コンテナ（Up 37 分・restart=no）・件数（始めの値どおり）→ テストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet test`）は無し（MSBuild のノードの dotnet 5 つと、ほかのリポジトリの `dotnet restore`〔`Samples4NetCore\Legacy\2CS_sample\TimeStamp_sample.sln`〕はテストでない）。ほかのリポジトリの E2E のコンテナ（`mpas-e2e-*` 5 つ）が Up 43 分（そのテストのプロセスは無し）。仕様のクローンは proxy/ord-management の 1749953・作業ツリーに変更無し |
