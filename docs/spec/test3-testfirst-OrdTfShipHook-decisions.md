# 出荷のテストの仕掛けの例外の扱い（OrdTfShipHook）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfShipHook.md)。ケース 1（MVC_Sample。[テスト仕様](./test3-testfirst-OrdTfShipHook-mvc-tests.md)・[計画](../plan/test3-testfirst-OrdTfShipHook-mvc.md)）→ ケース 3（WebForms_Sample。[テスト仕様](./test3-testfirst-OrdTfShipHook-webforms-tests.md)・[計画](../plan/test3-testfirst-OrdTfShipHook-webforms.md)）→ ケース 2（MVC_Sample_Core。[テスト仕様](./test3-testfirst-OrdTfShipHook-mvc-core-tests.md)・[計画](../plan/test3-testfirst-OrdTfShipHook-mvc-core.md)）。
仕様：NorthwindDbSampleSpec@b8559cf（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 22 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面の E2E（3 ケースの `*.E2ETests\OrdTfShipScreenTests.cs` の確定・取消の仕掛けだけ） | 中 | 期待を確かめる行・`[Basis]`・テストの名前を変えていないこと。仕掛けのほかの例外で route を終わらせ、TearDown で失敗にすること（後片付けを飛ばさない） |
| P層の画面・B層・D層（アプリ） | 中〜高 | 変えない（対象の仕様）。差分が無いこと |
| 共通の部分（`_Layout.cshtml`・マスタ ページ・設定） | 中〜高 | 変えない。親クラス 1・2 を直していないこと |

期待値の変更：無い見込み（対象の仕様「期待値の変更」）。

テストのデータ：**この回は出荷のテストが `Orders`・`Order Details` などを書き換え、受注を消す**（テストが自分で作った受注・明細・商品・顧客だけ。後片付けで消す）。Northwind2 の始めの値：受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、在庫の合計 3119、未出荷 21 件、受注 ID の最大 11077（2026-12-07 18:30 に `scripts/db-counts.ps1` で確かめた。SQL Server はコンテナ `localservicesondocker-sqlserver-1`。Up 9 時間）。終わりの確かめでは受注 ID の最大は比べない（IDENTITY が進む）。

## 前の回から引き継ぐこと（[OrdTfMsgCarry の決定のレポート](./test3-testfirst-OrdTfMsgCarry-decisions.md)）

- この回は 21 回目の要レビュー 2（出荷のクラスの仕掛けが `PlaywrightException` だけを受ける）の片付け。
- テストのデータの件数は `scripts/db-counts.ps1` で取る。全件の流しは 1 回だけ起動する（10af8f6）。レビューの観点に 21 回目の 3 つ（ecd4e97）。
- E2E の揺れは、全件の流しごとに重なり（このリポジトリの外の E2E）とあわせて書く。Web Forms の温めの時間切れ（Web の組み直しの直後）も見る。

## 仕様の決定

ケース 1：無し（段 1 の実装役・レビュー役とも「無し」。この回は仕様から新しい期待を起こさない）。

## E2E の揺れ

（書き足していく）

## 段ごとの指摘（レビュー役）

### ケース 1（MVC_Sample）

- 段 1（テスト仕様）1 往復目：**差し戻し**（中 2・低 2）
  1. 中：壊す確かめ（3.1）の合否の目印「テスト本体の失敗が TimeoutException でないこと」では、直す前と後を見分けられない（直す前は確定・取消の fetch が返らず ExpectDialogClosedAsync の 5 秒の Expect で落ち、直した後は詳細へ移って #orderList の Expect で落ちる。どちらも TimeoutException ではない）→ 落ちる行と TearDown の失敗の有無で書き分けた。採用
  2. 中：観点が求める「落ちるまでの時間」の記録が無い → 直す前・直した後の 2 実行の所要時間を結果に書くことを足した。採用
  3. 低：一時の行と直しを消す順番が曖昧 → (1)〜(3) に書き分けた。採用
  4. 低：手本の行番号の取り違え（HookSaveAsync は FinishRouteAsync を呼ばない形）と、catch の説明のコメントの有無 → 行番号を直し、catch にコメントを付けると決めた。採用
  - 指摘 1 の行番号（1550 行）はレビュー役の誤りで、実装役が 1546 行と確かめて書いた（レビュー役も 2 往復目に認めた）
- 段 1 2 往復目：**承認**（低 1：4 章の突き合わせの表の catch の行の「一致」の列を、コメントを足す形に直す。直しの段で直す）
- セルフレビューの残り 5 件（未実測の見込み・行番号・全件の範囲・ヘッダの更新履歴と BOM・仕様のクローンを読まない）：レビュー役の判定はすべて問題なし（全件の範囲は、テストの属性を持つ 4 クラス〔Detail・Edit・Screen・Ship〕だけと確かめた。BOM は今あることを確かめた）
- レビュー役でだけ見つかった指摘（採用）：段 1 は 4 件（指摘 1〜4。セルフレビューは「見込みは未実測」とだけ書き、目印の誤りには触れていない）＋承認時の低 1 件 ＝ 5 件

## 終わりの判断

（書き足していく）

## 要レビュー（決定記録に入らないもの）

（書き足していく）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-07 18:30:01 → 18:32 | 手順・取り決め・対象の仕様・観点・前の回の決定のレポートを読む → コンテナ（Up 9 時間）・件数（始めの値どおり）→ このリポジトリのテストのプロセスは無し。**このリポジトリの外のテスト**（OpenTouryo の `TestPublic` の dotnet test・testhost.net48。DB を使わない）が動いていた。仕様のクローンは proxy/ord-management の b8559cf・作業ツリーに変更無し |
| ケース 1 段 0・1（テスト仕様） | 12-07 18:31 → 18:36 | 実装役 18:31〜18:32（モデル claude-sonnet-5-5。仕様の決定 無し）→ レビュー役 18:33〜18:35（モデル claude-opus-5-5。差し戻し・中 2・低 2）→ 実装役の直し 18:35〜18:35 → レビュー役 18:35〜18:36（承認・低 1）→ セルフレビューの残り 5 件の判定（すべて問題なし）18:36 |
