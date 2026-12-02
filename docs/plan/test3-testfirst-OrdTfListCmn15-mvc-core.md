# 計画：受注一覧の 11 回目の決定への追随・ケース 2 OrdTfListCmn15（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：[docs/spec/test3-testfirst-OrdTfListCmn15.md](../spec/test3-testfirst-OrdTfListCmn15.md)「直す範囲」2（NorthwindDbSampleSpec@40d235c。**仕様は変えていない**）。決定のレポート：[docs/spec/test3-testfirst-OrdTfListCmn15-decisions.md](../spec/test3-testfirst-OrdTfListCmn15-decisions.md)。段 1・2 は無い（テストは足さない・変えない）。前の回の計画：[OrdTfListCase2Catchup](./test3-testfirst-OrdTfListCase2Catchup-mvc-core.md)（16caf49）。

## 1. 直す点（P層のビューだけ。B層・SQL・共通の部分は変えない）

| # | 今（11 回目・16caf49） | 直し |
| --- | --- | --- |
| 1 | 検索以外の送信（ページ移動・並べ替え・ページ番号の Enter）を jQuery Validation に止めさせないために、画面の script の `submit` の受け口を**捕捉の段階**（`addEventListener(…, true)`）に移し、`stopImmediatePropagation()` を呼ぶ | 送信元のボタンに **`formnovalidate`** を付け、捕捉の段階の受け口と `stopImmediatePropagation()` をやめる（`submit` の受け口は 11 回目より前の形：バブリング、`if (!s || (s.id !== "btnMain1" && s.id !== "btnSearchImplicit")) { if (!Fx_OnSubmit()) { e.preventDefault(); } return; }`） |

`formnovalidate` を付けるボタン（6 か所）：先頭 `#btnPageFirst`・前へ `#btnPagePrev`・次へ `#btnPageNext`・末尾 `#btnPageLast`・ページ番号の Enter で押す見えないボタン `#btnPageGo`・並べ替えの見出しの 7 つのボタン（`@foreach` の 1 か所）。**検索のボタン（`#btnMain1`・見えない `#btnSearchImplicit`）には付けない**（検索は script が日付を検証し、jQuery Validation も通す）。

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml` | 上の 1（UTF-8 BOM・LF のまま。BOM を確認した）。ファイルヘッダの履歴表に 1 行足した。script のコメントを直した |
| `OrdTfController.cs`・`OrdTfViewModel.cs`・`wwwroot\js\touryo\common.js`・`Views\Shared\_Layout.cshtml`・`Shared\`・B層・SQL・設定 | 変えない |
| テスト（`MVC_Sample.E2ETests\`） | 変えない |

- **実装の決定（作り方。人に上げない）**
  - `formnovalidate` は、押された送信ボタンに付いていれば jQuery Validation（`jquery.validate` の送信ボタンの `click` の扱い）が検証を飛ばす（スキル `opentouryo-layer-p-mvc` の規則。この回の実測で裏を取る：5 桁の年の 4 件。下の 5）。
  - 画面の script の受け口は、`Fx_OnSubmit` を呼ぶだけ（二重送信の防止。2 回目は `false` で `preventDefault`）。検索では今までどおり日付を検証し、止めたときは `Fx_OnSubmit` を呼ばない。
- 更新履歴：履歴表に 1 行（11 回目の行は残し、差し替えを足した）。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（直前の条件で動く送信の送信元ボタンに `formnovalidate`・多重クリックの抑止）、`opentouryo-test-e2e-web`（E2E の流し方・`references/submit-guard.md`）、`opentouryo-comment-convention`。設計事項（`opentouryo-app-design`）：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層のビューだけ） |
| 例外・メッセージ | 変えない |
| 画面設計（二重送信の防止） | 検索以外の送信は `Fx_OnSubmit` を通す（受け口の役目は変えない）。検索で止めたときは呼ばない |
| セッション・セキュリティ | 変えない（`AntiForgeryToken` はフォームのまま） |
| 設定 | 変えない（`OT_RESOURCE_ROOT` はシェルから引き継ぐ） |

## 4. 手順

1. 着手の確かめ：Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119〔`ProductID <= 77`〕・未出荷 21・受注 ID の最大 11077）、コンテナの稼働、`git status`。変わっていたら消さずに止まって報告する。
2. `Index.cshtml` を直す。組み直し（`dotnet build MVC_Sample.E2ETests.csproj`）。
3. 5 桁の年の 4 件（`ページ番号_検証エラーの後も直前の検索条件で移る("5桁の年")`・`メッセージ_前の検索のエラーは次の操作の後に消える("5桁の年_次へ"・"5桁の年_並べ替え"・"5桁の年_ページ番号")`。`--filter "FullyQualifiedName~5桁の年"` は、検索の 2 件〔`検索_5桁の年の日付は形式の違反として扱う`・`検索_5桁の年の形式違反で止めたら処理中ダイアログは出ない`〕を含む 6 件）が通ること。
4. 壊す確かめ：`formnovalidate` を 6 か所とも外し（捕捉の受け口は戻さない）、5 桁の年の 4 件が落ちることを確かめる。戻し、更新時刻を今にし、`git diff` で戻したことを確かめる。
5. E2E の全件を、クラス（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfReportScreenTests`・`OrdTfShipScreenTests`）で分けて流す。trx を付け、結果はリポジトリの外（`%TEMP%\core-cmn15-trx`）。時間の上限で止めない。特に二重送信の防止（`送信_*`）と 5 桁の年の 4 件。
6. 終わりの件数の確かめ。実装のファイルの差分が `Index.cshtml` だけであることを `git status`・`git diff` で確かめる。

## 5. 実測の結果

- **壊す確かめ（`formnovalidate` を 6 か所とも外し、捕捉の受け口は 11 回目より前の形のまま）**：5 桁の年の 6 件のうち 4 件が落ち、検索の 2 件は通った（`dotnet test --no-build --filter "FullyQualifiedName~5桁の年"`。`dotnet run` で組み直される）。落ち方（実際の値）：
  - `ページ番号_検証エラーの後も直前の検索条件で移る("5桁の年")`：`Locator expected to have text '2 / 3 ページ' / But was: '1 / 3 ページ'`
  - `メッセージ_前の検索のエラーは次の操作の後に消える("5桁の年_次へ")`：`expected to have text '2 / 3 ページ' / But was: '1 / 3 ページ'`
  - 同 `("5桁の年_並べ替え")`：`expected to have text '150442' / But was: '150486'`（並べ替えが効かず、先頭行の受注 ID が違う）
  - 同 `("5桁の年_ページ番号")`：`expected to have text '2 / 3 ページ' / But was: '1 / 3 ページ'`
  - 戻した後は同じ 6 件が合格（作った状態と同じファイル。`cmp` で一致を確認）。
- `formnovalidate` を付けた状態（捕捉の受け口なし）：5 桁の年の 6 件すべて合格。**`formnovalidate` で足りた**（スキルの規則どおり）。
- **全件**（`dotnet test MVC_Sample.E2ETests.csproj --no-build --filter "FullyQualifiedName~.<クラス>." --logger trx`。結果は `%TEMP%\core-cmn15-trx`。壊す確かめの後、戻した状態で流した）：`OrdTfScreenTests` 103 件・`OrdTfDetailScreenTests` 29 件・`OrdTfEditScreenTests` 75 件・`OrdTfReportScreenTests` 21 件・`OrdTfShipScreenTests` 51 件、**計 279 件すべて合格・失敗 0**（11 回目と同じ件数）。落ちたテストは無く、単独の流し直しは無し（編集の画面の揺れも出なかった）。5 桁の年の 6 件と二重送信の防止（`送信_*`）を含む。
- Northwind2 の件数は、流す前も後も始めの値のまま。B層・SQL は変えていない（B層のテストは流していない）。

## 6. 環境の事故への扱い（前の回の計画 5 章と同じ）

- **テストのデータが残っていたら、消さずに止まって報告する**（残った行と、消す SQL の案を書く）。
- **SQL Server のコンテナが止まっていたら、起こさずに止まって報告する。**
- **起動直後（`dotnet run` で組み直した直後）の最初の画面が時間切れで落ちたら、待ちを延ばさず、単独で流し直して、環境の揺れかを報告する**（`opentouryo-test-e2e-web`「最初の画面」の注意）。
- 編集の画面のテスト（`保存_*`）が全件の実行で落ちたら、待ちを延ばさず、単独で流し直した結果を書く（前の回の終わり 3）。ほかのテストが落ちたときも同じ。
- **差し替えで既存のテストが通らない、または `formnovalidate` では足りない場面が見つかったときは、作りを 11 回目のまま戻し**（捕捉の受け口と `stopImmediatePropagation()`）、何が足りないかを報告する。
