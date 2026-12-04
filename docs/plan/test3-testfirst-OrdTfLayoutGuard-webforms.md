# 計画：配置の確かめの穴とナビゲーションの待ちの片付け・ケース 3 OrdTfLayoutGuard（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfLayoutGuard.md](../spec/test3-testfirst-OrdTfLayoutGuard.md)（「直す範囲」2・3）、テスト仕様：[docs/spec/test3-testfirst-OrdTfLayoutGuard-webforms-tests.md](../spec/test3-testfirst-OrdTfLayoutGuard-webforms-tests.md)（承認済み。段 2 は e421531）。規約：[docs/spec/cmn-framework.md](../spec/cmn-framework.md)「画面共通」「WebForms」。使うスキル：`opentouryo-test-e2e-web`（テストの流し方）、`opentouryo-layer-p-webforms-screen`（`.aspx`・`.master`。変えない見込み）。

## 1. 作るもの：**変えるコードは無い**

段 2 で、強めた `ExpectBeforeAsync`・足した確かめ（C-1・C-2）が HEAD の実装で**最初から通った**。今の作りが画面定義書の配置（`SC-ORD-02-B01`・`B06`）と規約「画面共通」（メインボタンはコンテンツのフッタ部）を満たしている（`footerScreen.master` の `<div id="footer-buttons">` の中に `btnMain1`〜`btnMain5`。`OrdTfDetail.aspx` の `#btnBack` は `#detailList` の後ろの `<div>` の中）。ナビゲーションの待ちは、ケース 3 には既にある（テスト仕様 0 章）。

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\`（`.aspx`・`.master`・コードビハインド・設定）、B層・SQL・`Shared\` | **変えない** |
| テスト（`WebForms_Sample.E2ETests\`） | 変えない（段 2 で承認済み） |

- 壊す確かめ（5 通り。1x を含む）は段 2 で済み（テスト仕様 9 章）。`.aspx`・`.master` は壊した後に元へ戻してあり、`git status` で未変更を確かめてある。

## 2. 設計事項（`opentouryo-app-design` の漏れ防止）

変更が無いので、新しく決めることは無い。レイヤ分割・例外・トランザクション・データアクセス・セッション・セキュリティ・設定・親クラスは、14・15 回目のまま。

## 3. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077。`sqlcmd` は SQL 認証）と、動いているテストのプロセス（iisexpress・testhost・dotnet test・vstest。このリポジトリの外のものも）を確かめる。
2. `.aspx`・`.master` は変えないので、ビルドは要らない（`git status` で、`WebForms_Sample\WebForms_Sample\` に変更が無いことを確かめる）。
3. E2E の全件を、クラスで分けて（`OrdTfDetailScreenTests` 31 件・`OrdTfScreenTests` 85 件。合計 116 テストケース）、trx 付きで、途中で止めずに流す。全件が合格することを確かめる。揺れ（時間切れ）が出たら、待ちを延ばさず単独で流し直し、時刻と重なっていたプロセスを書く。
4. 終わりに、Northwind2 の件数（始めと同じ）と、テストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
5. テストのファイルは変えない。直す必要があれば理由を書いて止まる。

## 4. 仮・未決

なし（仕様の決定は無い。テスト仕様 7 章）。
