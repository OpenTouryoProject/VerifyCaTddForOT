# 配置の確かめの穴とナビゲーションの待ちの片付け・ケース 1・3・2（OrdTfLayoutGuard）の仕様の決定

対象：[対象の仕様](./test3-testfirst-OrdTfLayoutGuard.md)。ケース 1（MVC_Sample。[テスト仕様](./test3-testfirst-OrdTfLayoutGuard-mvc-tests.md)・[計画](../plan/test3-testfirst-OrdTfLayoutGuard-mvc.md)）→ ケース 3（WebForms_Sample。[テスト仕様](./test3-testfirst-OrdTfLayoutGuard-webforms-tests.md)・[計画](../plan/test3-testfirst-OrdTfLayoutGuard-webforms.md)）→ ケース 2（MVC_Sample_Core。[テスト仕様](./test3-testfirst-OrdTfLayoutGuard-mvc-core-tests.md)・[計画](../plan/test3-testfirst-OrdTfLayoutGuard-mvc-core.md)）。
仕様：NorthwindDbSampleSpec@de77dfc（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 16 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面の E2E（ケース 1・2：全クラスの準備に `SetDefaultNavigationTimeout(60000)`。ケース 3：`OrdTfDetailScreenTests.cs` の順の補助メソッド。3 ケース：メインボタンが `#footer-buttons` の中にあることの確かめ） | 中 | 期待を弱めていないこと（足す・強めるだけ）。作り（P層の画面のコード・ビュー）は変えない見込み |
| B層（`Shared\` の `OrdTfBusiness`） | 高 | 変えない見込み。変えたら B層のテストを net10.0 → net48 の順に全件流す |
| 共通の部分（`_Layout.cshtml`・マスタ ページ・共通の JS・CSS・設定） | 中〜高 | 変えない（対象の仕様「範囲外」）。触れていないこと、親クラス 1・2 を直していないこと |

期待値の変更：無い見込み（強めるか、足すだけ）。段 2 でレビュー役が元の期待が残っていることを確かめる。

テストのデータ：書き換えるテストは無い見込み。Northwind2 の始めの値：受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の `UnitsInStock` の合計 3119、未出荷 21 件、受注 ID の最大 11077（2026-12-04 17:58 に確かめた。SQL Server はコンテナ `localservicesondocker-sqlserver-1`。Up 2 時間。Northwind2 に接続しているほかのセッションは無し）。

## 前の回から引き継ぐこと（[OrdTfDetailFollowup の決定のレポート](./test3-testfirst-OrdTfDetailFollowup-decisions.md)）

- 終わり 2（ケース 3 の順の補助メソッドの穴）・終わり 3（ケース 1 のメインボタンがフッタの中にあることの確かめ）：この回の範囲（対象の仕様「直す範囲」2・3）。
- 終わり 4（E2E の揺れ。ケース 1 の `/OrdTf` の `GotoAsync` 5000 ms が 14・15 回目と続けて揺れた）：この回の範囲（「直す範囲」1。ナビゲーションの待ちを 60000 ms にする）。この回も、全件を流す前後に動いているテストのプロセス（このリポジトリの外のものも）を記録し、揺れが出たら重なりとあわせて書く。
- 前の回までの引き継ぎ（各段の始めにコンテナと件数を確かめる・テストのデータが残っていたら実装役は止まって報告する・実装役とレビュー役が同時にテストを流さない・使用量の上限から戻ったら止まったエージェントを確かめる・30 分進まなければ人に知らせる・プロセスの重なりは止まる対象を絞って時刻を書く・trx を付けて流す）は、そのまま続ける。

## 仕様の決定

ケース 1 の段 1（[テスト仕様](./test3-testfirst-OrdTfLayoutGuard-mvc-tests.md)）で、仕様の決定は無し（実装役が「なし」と挙げ、レビュー役が決定記録〔`LLD/Decisions/Common.md` の全文・`Orders.md` を「フッタ」「メインボタン」「配置」で〕を探して妥当と確かめた）。
画面定義書は検索（`SC-ORD-01-B01`）を「検索条件領域」、削除（`SC-ORD-02-B02`）を「画面上部」に置くとするが、規約「画面共通」（cmn-framework.md:15）が「画面定義書が別の領域に置いていても、フッタ部に配置する」と決めているので、仕様の決定にはならない。

## E2E の揺れ

（流したら書く）

## 段ごとの指摘（レビュー役）

- ケース 1 段 1：1 回目 承認で低 4 件（メソッド数 88 は誤りで 79〔14 回目から引き継いだ誤り〕・手本の行番号 :60 → :60〜61・60 秒に従う呼び出し〔`ReloadAsync`・`WaitForLoadStateAsync`〕を書いていない・C-1 の置き場所の書き方が揃わない）。レビュー役でだけ：4 件（どれも実装役のセルフレビューに無かった）。直しを確かめさせて承認。セルフレビューの残り 4 件：問題なし 4（壊し方 1・3 の移す位置〔`@section` の外は RenderBody＝`#footer-buttons` の外〕・一覧の C-2 を初期表示だけに足す〔検索の後も同じビュー・section に分岐無し〕・規約とスキルの版・画面定義書の ID を引き直さない）。見ていない範囲に根拠の ID〔EV-ORD-101・201・203、DEC-ORD-78、ORD-T4・T7、`LLD/Decisions/Common.md` の全文〕が残っていたので 2 回指定して回し直した（食い違い無し・新しい指摘無し）。往復：差し戻し 0 回。

## 終わりの判断

（終わりに書く）

## 要レビュー（決定記録に入らないもの）

（終わりに書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-04 17:57:43 → 17:59 | 手順・取り決め・対象の仕様・前の回の決定のレポート（E2E の揺れ・終わり 4）を読む → コンテナ（Up 2 時間）・件数（始めの値どおり）・Northwind2 のほかのセッション無し → テストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet test`）は無し（`dotnet` は MSBuild のノード 1 つ〔17:43 起動〕だけ）。ほかのリポジトリの E2E のコンテナ（`mpas-e2e-*` 4 つ。Up 53 分）が動いていた（このリポジトリのパスでも Northwind2 でもない） |
| ケース 1 段 0・1（テスト仕様） | 12-04 17:59 → 18:06 | 実装役 17:59〜18:00（モデル claude-sonnet-5-5。ナビゲーションの待ちを 2 クラスに、メインボタンのフッタの確かめを既存の詳細 #3〔C-1〕・一覧 `初期表示_ボタン`〔C-2〕に足す形〔ケースは増やさない〕、壊す確かめ 6 件、仕様の決定の候補 無し）→ レビュー役 18:00〜18:03（モデル claude-opus-5-5。承認・低 4）→ 実装役の直し 18:03 → レビュー役が確かめた・セルフレビューの残り 4 件の判定 18:03〜18:04（問題なし 4）→ 見ていない範囲の根拠の ID を 2 回指定して回し直した 18:04〜18:05（承認。見ていない範囲 無し）→ コミット |
