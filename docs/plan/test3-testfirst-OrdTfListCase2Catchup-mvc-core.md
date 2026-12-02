# 計画：受注一覧の 10 回目の決定への追随・ケース 2 OrdTfListCase2Catchup（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

テスト仕様：[docs/spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md](../spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md)（NorthwindDbSampleSpec@40d235c）。決定のレポート：[docs/spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-decisions.md](../spec/test3-testfirst-OrdTfListCase2Catchup-mvc-core-decisions.md)。段 2（Red）の結果は、テスト仕様の 9 章。

## 1. 直す点（P層だけ。B層・SQL・共通の部分は変えない）

| # | 今 | 直し |
| --- | --- | --- |
| 1 | 検索条件の日付に 5 桁の年（`12345-01-02`）が残っていると、次へ・並べ替え・`#pageNo` の Enter で、フレームワークの送信の処理（`Fx_OnSubmit`）は通る（処理中ダイアログ・送信済みの印が立つ）のに、そのあと jQuery Validation（`jquery.validate`。フォームの `novalidate` は標準の検証だけを止める）が送信を止める。移れず、画面が固まる（段 2 の Red 4 件） | `Index.cshtml` の script の `submit` の受け口を**捕捉の段階**（`addEventListener("submit", ..., true)）にし、検索以外の送信（`btnMain1`・`btnSearchImplicit` 以外）では `stopImmediatePropagation()` で、ほかの `submit` の処理（jQuery Validation）に渡さない。そのうえで今までどおり `Fx_OnSubmit()` を呼び、`false`（2 回目の送信）なら `preventDefault`。検索の送信は今までどおり（script が検証し、止めるときは `Fx_OnSubmit` を呼ばない） |
| 2 | そのほか（並べ替えの維持・ページ番号・0 件・前の検索のエラー） | 変えない（段 2 で、最初から通った） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml` | 上の 1。script の `submit` の受け口だけ（UTF-8 BOM・LF のまま） |
| `OrdTfController.cs`・`OrdTfViewModel.cs` | 変えない（サーバの動きは段 2 で通った） |
| `MVC_Sample_Core\MVC_Sample\wwwroot\js\touryo\common.js`・`Views\Shared\_Layout.cshtml`・`Shared\`・B層・SQL・設定 | 直さない |
| テスト（`MVC_Sample.E2ETests\`） | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 受け口を捕捉にする理由：jQuery Validation は同じフォームの `submit` に付く（unobtrusive が DOM の準備ができたときに付けるので、画面の script より後に登録される）。画面の受け口が先に動いて `Fx_OnSubmit` を呼んだ後に、jQuery Validation が送信を止めていた。検索以外の送信では `stopImmediatePropagation()` で後の処理に渡さない（直しが効いた決め手）。捕捉の段階で受けるのは、登録の順に依らず先に動かすため。検索以外の操作では、入力欄の値を使わない（直前の保持した条件で動く。`DEC-CMN-12`・`14`、`DEC-ORD-03`・`04`）ので、入力欄の検証に止められてはならない。jQuery Validation を外す（`data-val` を消す）案は、検索の項目検証の挙動まで変わるので採らない。
  - 検索の送信は、捕捉の段階で受けても、`stopImmediatePropagation` を呼ばない（今までの挙動のまま）。
  - 5 桁の年を入力欄に残したままの検索は、今までどおり script が止めて、項目の直下に形式の違反を出す（`Fx_OnSubmit` は呼ばない）。
- 更新履歴：`Index.cshtml` のファイルヘッダの履歴表に 1 行足した。script 内のコメントにも理由を書いた（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（多重クリックの抑止・送信を止めたら送信の処理を呼ばない）、`opentouryo-test-e2e-web`（E2E の流し方）、`opentouryo-comment-convention`。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層の script だけ） |
| 例外・メッセージ | 変えない（検索の形式の違反の文言も同じ） |
| 画面設計（二重送信の防止） | 検索以外の送信は `Fx_OnSubmit` を通す。止めたときは呼ばない（検索の検証） |
| セッション・セキュリティ | 変えない（`AntiForgeryToken` はフォームのまま） |
| 設定 | 変えない |

## 4. 手順

1. 着手の確かめ：Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）、コンテナの稼働、`git status`。
2. `Index.cshtml` を直す。組み直し（`dotnet build MVC_Sample.E2ETests`）。
3. Red の 4 件（`5桁の年`）を流して通ることを確かめる。N-3 の 5 桁の年の後ろの期待（次の操作の後も `#OrderDateFrom` = `12345-01-02`）まで通ること。落ちたら、緩めずに、テストの誤りか仕様の決定かを切り分けて報告して止まる。
4. E2E の全件（279 件）を、クラスで分けて流す（10 分の上限があるため。途中で止めない）。
5. 直した箇所を一時的に戻して Red の 4 件が落ちることを確かめ、戻す（更新時刻を今にしてから流す）。戻した後の全件の結果を書く。
6. 終わりの件数の確かめ。実装のファイルの差分が `Index.cshtml` だけであることを `git diff` で確かめる。

## 5. 環境の事故への扱い（前の回の決定のレポート `docs/spec/test3-testfirst-OrdTfListCase13-decisions.md` の終わり 2・終わり 4）

- **テストのデータが残っていたら、消さずに止まって報告する**（残った行と、消す SQL の案を書く。司令役が確かめて記録してから消す）。
- **SQL Server のコンテナが止まっていたら、起こさずに止まって報告する。**
- **`dotnet run` の起動直後に最初の画面が時間切れで落ちたら、流し直して、環境の揺れかを報告する**（待ちを延ばして隠さない）。
- 既存の `保存_登録の後に詳細を再読み込みしても二重登録しない` が落ちたら、単独で流し直して結果を書く。
