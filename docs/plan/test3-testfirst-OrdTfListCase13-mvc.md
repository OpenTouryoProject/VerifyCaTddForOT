# 計画：受注一覧の最新の仕様への追随・ケース 1 OrdTfListCase13（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：[docs/spec/test3-testfirst-OrdTfListCase13.md](../spec/test3-testfirst-OrdTfListCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfListCase13-mvc-tests.md](../spec/test3-testfirst-OrdTfListCase13-mvc-tests.md)（NorthwindDbSampleSpec@e88277a。段 2 承認済み・コミット 62664b0）。規約：`docs/spec/cmn-framework.md`「画面共通」・「MVC」、スキル `opentouryo-layer-p-mvc`（多重クリックの抑止）。

## 1. 直す点（P層だけ。B層・SQL・共通の部分は変えない）

| # | 今 | 直し |
| --- | --- | --- |
| 1 | 列見出しに並べ替えの操作が無い | 並べ替え可の 7 列の `th` の中に submit ボタン `#sort<キー>`（`formaction` = `Sort`）。`Sort` アクションで、同じ列なら方向を反転・異なる列なら当該列の昇順、ページを 1 に戻し、保持された検索条件で検索し直す（`EV-ORD-105`）。並べ替えの指定は hidden（`PSortColumn`・`PSortDescending`）で持ち、検索・ページ移動・検証エラーの後も維持する |
| 2 | ページ移動は先頭・前・次・末尾の 4 つ | 「先頭・前・［`#pageNo`］・次・末尾」。`#pageNo` は今のページ番号を出す text の入力欄（ページが 1 つ以下・0 件でも活性。`DEC-CMN-13`）。Enter で `Move`（`dir=goto`）へ送る |
| 3 | 前の検索のエラーは次の操作の後に出ない作り（要求ごとにモデルを作り直す） | 変えない（`DEC-CMN-12` を満たす）。`Sort`・`Move` はエラーを足さない |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfViewModel.cs` | `PSortColumn`・`PSortDescending`（保持）と `GoPage`（入力欄の値）を足す |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | `SortKeys`（許可リスト 7 つ）。`Sort` アクションを足す（許可リスト外は並べ替えを変えない。`[ValidateAntiForgeryToken]` を付ける）。`CallSearch` に並べ替えを渡し、`Search`・`Move`・`Index` の呼び出しで保持した並べ替えを渡す。`Move` に `dir=goto` を足す：`ParsePageInput`（整数＝`^-?[0-9]+$`、1 未満は 1、総ページ数より大きければ最終ページ、9 桁を超える正の整数は最終ページ、整数でなければ今のページに戻す）。移動先が保持した総ページ数の範囲内でも、B層が取り直した総ページ数で最終ページに詰め直す（`DEC-ORD-06`。今の `RetainPage(rv)`） |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Index.cshtml` | hidden（`PSortColumn`・`PSortDescending`）。見出しのボタン（`th` のテキストは表示名のまま。現在の並べ替え列は `aria-sort` と `table-active`＝`DEC-ORD-16`）。`#pageNo`（`name="GoPage"`・`data-current`）。見えない送信元 `#btnPageGo`（`Move`・`dir=goto`）は、`#pageNo` の直前・直後をボタンにするため、ページ移動の並びの外（フォームの先頭）に置く。`FooterScriptsSection` に script を足す |
| テスト（`MVC_Sample.E2ETests\`） | 変えない |

- **実装の決定（作り方。人に上げない）**
  - `#pageNo` の Enter：keydown を捕まえて `preventDefault`（検索の暗黙の送信＝先頭の見えない検索ボタンに行かない）。整数なら `#btnPageGo` を `click()`（フォームの `onsubmit` の `return Fx_OnSubmit();` を通る）。空・整数でない値は画面の script で止め、入力欄を今のページ番号に戻し、**止めるときは `Fx_OnSubmit` を呼ばない**（`cmn-framework.md` 画面共通・スキル）。サーバ側でも同じ判定をする（改竄された送信に備える）。
  - 並べ替えの列キーの許可リスト：P層で 7 つに限る（SQL の形を画面の入力で変えない。B層の SQL 定義も許可リストで照合する）。**照合は `CallSearch` の 1 か所に置く**：検索・ページ移動・並べ替え・検証エラーのときの直前の検索・初期表示のどの経路でも、画面の hidden から来た列キーを B層へ渡す前にここで許可リストに照らし、外の値は並べ替えなし（既定の並び。方向も false）にする。`Sort` アクションの選ばれた列（`sort`）は、許可リストの外なら並べ替えを変えない。段 4 のレビューの指摘で、初めは `Sort` だけが照合していたのを直した。ブラウザの操作では送れない値なので、ケースは作らない（段 4 のレビューで実装を読んで確かめる）。
  - 前の検索のエラー（`DEC-CMN-12`）：要求ごとにモデルを作り直す今の作りのまま。`Sort`・`Move` は `ErrorMessages`・`ErrorFrom`・`ErrorTo` を設定しない。
  - 0 件で Enter（`DEC-CMN-13`）：`Move` が `ShowList` を通るので 0 件の知らせが出る。`PTotalPages` が 1 なので、移動先は 1 に詰まる。
- 直さない範囲：`Views\Shared\_Layout.cshtml`・`Scripts\touryo\common.js`（OpenTouryo の配布物）・CSS・親クラス 1・2、B層・SQL（B層のテストは流さない）、ケース 2・3、ケース 1 に無い画面、`Web.config`。
- 更新履歴：`.cs`・`.cshtml` のファイルヘッダの履歴表に 1 行足した（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（MVC の画面・コントローラ・多重クリックの抑止）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。B層は `Shared\` のまま呼ぶ） |
| 例外・メッセージ | 文言は変えない。出し方（エラーを次の操作で出さない）は今のまま |
| 画面設計（二重送信の防止） | `onsubmit="return Fx_OnSubmit();"` を新しい送信元も通す。script で止める送信は、止める検証の後に呼ぶ |
| セッション・セキュリティ | `AntiForgeryToken`・`[ValidateAntiForgeryToken]`（`Sort` にも付ける）。並べ替えの列キーは許可リストで受ける |
| 設定 | 変えない（`Web.config` は触らない） |
| 親クラス 1・2 | 触らない |

## 4. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件。`sqlcmd` は SQL 認証）と、ポート 8090 の未使用を確かめる。
2. 3 ファイルを直す（BOM を確認）。MSBuild（`-nr:false`）で `MVC_Sample.csproj` を組み、`aspnet_compiler` でビューを確かめる。
3. E2E の全件（79 件）を、途中で止めずに流す。全件が合格すること。
4. 壊す確かめ（テスト仕様 5 章の表）：1 か所ずつ壊して該当ケースが落ちることを確かめ、戻す。戻したファイルの更新時刻を今にして、全件を流し直す。
5. 終わりに、Northwind2 の件数と 8090 の未使用を確かめる。
6. テストのファイルは変えない。直す必要があれば理由を書いて止まる。

## 5. 仮・未決

なし（`DEC-CMN-12` は決まった。`DEC-CMN-13` は要レビュー。作者が非活性を望むなら、`#pageNo` の活性と N-5〜N-7 を直す）。
