# 受注管理の後の回の候補を片付ける 3（OrdTfTidy3）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfTidy3.md)。A（Web Forms の E2E の SetUp のログインで、ボタンを押した後の画面の移りを、操作の待ち〔5 秒〕でなくナビゲーションの待ち〔60 秒〕で待つ）・B（温めのやり直しで、ブラウザの起こし直しが落ちたときの例外の文言の括弧が空になるのを直す）。どちらも 28 回目の要レビュー（[OrdTfTidy2 の決定のレポート](./test3-testfirst-OrdTfTidy2-decisions.md)の終わり 6）。
ケース 3（WebForms_Sample）だけ、段 1〜4。
仕様：NorthwindDbSampleSpec@afa8439（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 29 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| テストの補助（`WebForms_Sample/WebForms_Sample.E2ETests/` の 5 つの E2E のクラスの `[SetUp]` と `AppHost.cs`） | 低 | 原則として見ない（変えるのは SetUp のログインの待ちと、温めの例外の文言だけ。期待を確かめる行・`[Basis]`・温めの待ち〔180 秒〕・やり直しの回数を変えていないこと） |
| P層の画面・B層の業務ロジック・D層・すべての画面に効く共通の部分 | 中〜**高** | 変えない（変えたら差し戻す） |

期待値の変更：無い見込み（A・B はテストの準備の変更で、期待を確かめる行と `[Basis]` は変えない）。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（2026-12-10 08:49 に `scripts/db-counts.ps1` で確かめた。コンテナ `localservicesondocker-sqlserver-1` は Up 8 時間）。終わりの確かめでは受注 ID の最大は比べない。

## 前の回から引き継ぐこと（[OrdTfTidy2 の決定のレポート](./test3-testfirst-OrdTfTidy2-decisions.md)）

- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。
- 全件の流しを重ねて起動させない。外の E2E が動いていたら終わるまで待つ（30 分待って終わらなければもう 30 分。合わせて 60 分で人に上げる）。流し方の決まり文句（1 クラスごとに別のコマンド・大きいクラスは 1 回 2 分ほどに分ける・起動の前の確かめを別のコマンドで・メモリの空き 2 GB・止められたら流し直さず残ったデータを消さずに返す）を実装役・レビュー役に渡す。
- コンテナの再起動の方針：着手のとき既に `unless-stopped`（26 回目に変えた）。変えていない。
- E2E の揺れは、全件の流しごとに重なりとあわせて書く（Web Forms の温めの時間切れ・このリポジトリの外の E2E との重なりも見る）。

## 仕様の決定

（まだ無い）

## E2E の揺れ

（全件の流しごとに書く）

## 終わりの判断

（完了の前に書く）

## 要レビュー（決定記録に入らないもの）

（完了の前に書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-10 08:48:44 → 08:50 | 手順・取り決め・対象の仕様を読む → コンテナ Up 8 時間・restart=unless-stopped（変えていない）・件数は始めの値どおり。このリポジトリのパスと Northwind2 を使うテストのプロセスは無し。外の E2E が動いていた：`C:\MultiPurposeAuthSite` の `2_RunAllTests.ps1`（dotnet test・testhost・iisexpress・node・MultiPurposeAuthSite.exe。DB は UserStore）と、`C:\OpenTouryo` の WebForms_Sample の iisexpress（別のセッションの ExternalLoginE2E。08:48:20 起動。DB は Northwind）。物理メモリの空き約 2.3 GB。仕様のクローンは proxy/ord-management の afa8439・作業ツリーに変更無し |
| ケース 3 段 0・1（テスト仕様） | 12-10 08:50 → 08:55:27 | 実装役 08:50〜08:51（モデル claude-sonnet-5-5。準備 SU-1〔A〕・WU-2〔B〕・仕様の決定の候補 0）→ レビュー役（モデル claude-opus-5-5。差し戻し：中 3〔B の壊す確かめの後にブラウザ・Playwright のプロセスを、このリポジトリの E2E に絞って数えていない／URL のある画面の文言が今と同じかを確かめる手段が無い／SU-1 に待ちの上限 60 秒と menu.aspx の確かめが書かれていない〕・低 2〔例外とログの直した後の形を分ける・起こし直しを落とす場所〕）→ 実装役の直し → レビュー役（承認・指摘無し）→ セルフレビューの残り 6 件（問題なし 4・直す 2〔低：60 秒の時間切れの文言が実測でないこと・node の絞りの条件を記録する〕）→ 実装役の直し → レビュー役（承認・指摘無し）→ コミット・push |
