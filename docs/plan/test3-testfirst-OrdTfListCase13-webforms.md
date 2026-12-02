# 計画：受注一覧の最新の仕様への追随・ケース 3 OrdTfListCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfListCase13.md](../spec/test3-testfirst-OrdTfListCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfListCase13-webforms-tests.md](../spec/test3-testfirst-OrdTfListCase13-webforms-tests.md)（NorthwindDbSampleSpec@e88277a。段 2 承認済み・コミット 38c7a3b）。規約：`docs/spec/cmn-framework.md`「画面共通」・「WebForms」（二重送信の防止：`FxDoubleTransmissionCheck` を on）。ケース 1 の計画：[test3-testfirst-OrdTfListCase13-mvc.md](./test3-testfirst-OrdTfListCase13-mvc.md)。

## 1. 直す点（P層だけ。B層・SQL・マスタページ・共通の部分は変えない）

| # | 今 | 直し |
| --- | --- | --- |
| 1 | 列見出しに並べ替えの操作が無い | 並べ替え可の 7 列の `th` に、見出しのリンク `<a id="sort<キー>">`（表示名がテキスト）を差し込む。リンクの script が列のキーを `sortKey`（`HiddenField`）に入れて、見えない送信元 `btnSortGo`（`WebCustomButton`）を押す。`UOC_btnSortGo_Click` で、同じ列なら方向を反転・異なる列なら当該列の昇順、ページを 1 に戻し、保持された検索条件（ViewState）で検索し直す（`EV-ORD-105`）。並べ替えの指定は ViewState（`PSortColumn`・`PSortDescending`）で持ち、検索・ページ移動・ページ番号の入力・検証エラーの後も維持する |
| 2 | 0 件のとき見出しが出ない（`GridView` は 0 件で表を出さない） | `ShowHeaderWhenEmpty="true"`（見出しは出し、データの行は出さない。0 件でも並べ替えを選べる。`DEC-ORD-17`） |
| 3 | ページ移動は先頭・前・次・末尾の 4 つ | 「先頭・前・［`#pageNo`］・次・末尾」。`#pageNo`（`asp:TextBox`）は今のページ番号を出し、1 ページ以下でも活性（`DEC-CMN-08`・`13`）。Enter は画面の script が処理し、見えない送信元 `btnPageGo` を押す（`UOC_btnPageGo_Click`） |
| 4 | 前の検索のエラーは `MovePage` の先頭の `ClearMessages` で消す | 新しいハンドラ（`UOC_btnSortGo_Click`・`UOC_btnPageGo_Click`〔`MovePage`〕）も先頭で `ClearMessages` から始める（`#messageArea`・項目の直下の `Label` は ViewState で持ち越されるため。`DEC-CMN-12`） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx` | `sortKey`（`HiddenField`）・`btnSortGo`・`btnPageGo`（`WebCustomButton`。`style="display:none"`）を `#messageArea` の後に置く（`#pageNo` の隣に置かない）。`GridView` に `ShowHeaderWhenEmpty="true"`。`btnPagePrev` と `btnPageNext` の間に `pageNo`（`ClientIDMode="Static"`）。`cphFooterScripts` に script（`OrdTfSort(key)`・`#pageNo` の keydown） |
| `OrdTf.aspx.designer.cs` | 新しいコントロールのフィールド（`sortKey`・`btnSortGo`・`btnPageGo`・`pageNo`）を足す（手で追随） |
| `OrdTf.aspx.cs` | `SortCols`（許可リスト 7 つ＋表示名）。`PSortColumn`・`PSortDescending`（ViewState）。`UOC_btnSortGo_Click`・`UOC_btnPageGo_Click`。`MovePage(target, fromInput)`。`ParsePageInput`。`CallSearch` に並べ替えを渡し、**許可リストの照合を `CallSearch` の 1 か所に置く**（どの経路でも B層へ渡す前に通す。ケース 1 の段 4 のレビューの指摘のとおり）。`ShowList` で見出しのリンクを差し込み、`#pageNo` に今のページ番号を出す |
| テスト（`WebForms_Sample.E2ETests\`） | 変えない |

- **実装の決定（作り方。人に上げない）**
  - **見出しのイベントの結線**：`GridView` の見出しは `EnableViewState="false"` で毎回バインドし直す。見出しの中のサーバ コントロール（LinkButton）や `GridView` の `Sorting` は、ポストバックのときにイベントの処理より前に見出しの行が作られていないと発火しないおそれがあり、また `GridView` の id は `#orderList` のままにしたい（前の回の契約。接頭辞 `gvw` を付けると id が変わる）。そこで、**見出しは素の `<a>`（サーバ コントロールでない）にし、リンクの script が見えない送信元 `btnSortGo` を押す**。`btnSortGo` は接頭辞 `btn` でフレームワークが `Click` を自動結線する（`UOC_btnSortGo_Click`）ので、`GridView` の状態に依らず発火し、フレームワークの例外処理・ログも通る。
  - **`#pageNo` の Enter**：マスタページのフォームは `defaultbutton="btnMain1"`（`footerScreen.master`）なので、既定では検索ボタンが押される。keydown を捕まえて `preventDefault` し、整数なら `btnPageGo` を `click()`（フォームの `onSubmit` の `return Fx_OnSubmit();` を通る）。空・整数でない値は画面の script で止め、入力欄を今のページ番号（`data-current`）に戻す。**止めるときは `Fx_OnSubmit` を呼ばない**。サーバ側でも同じ判定をする（`ParsePageInput`）。
  - **二重送信の防止**：`FxDoubleTransmissionCheck` = `on`（`app.config` 41 行）のまま。新しい送信元（`btnSortGo`・`btnPageGo`）は submit ボタンなので、基底クラスが付けた `onSubmit` を通る。`theForm.submit()` は呼ばない。
  - **並べ替えの列キーの許可リスト**：`CallSearch` の 1 か所で照合し、外の値は並べ替えなし（列 null・方向 false）。`UOC_btnSortGo_Click` の選ばれた列（`sortKey`）も、許可リストの外なら並べ替えを変えない。
  - **前の検索のエラー**：ViewState で持ち越されうるので、ハンドラの先頭の `ClearMessages` が前提（テスト仕様 1.1）。
  - **0 件で Enter**（`DEC-CMN-13`）：`btnPageGo` は `MovePage` を通るので 0 件の知らせが出る。`PTotalPages` が 1 なので移動先は 1 に詰まる。`#pageNo` はコードビハインドが毎回今のページ番号に設定するので、入力値（`5` など）は残らない。
- 直さない範囲：`footerScreen.master`・`Scripts\touryo\common.js`（OpenTouryo の配布物）・CSS・親クラス 1・2、B層・SQL（B層のテストは流さない）、ケース 1・2、ケース 3 に無い画面、`app.config`（`FxDoubleTransmissionCheck` は `on` のまま）。
- 更新履歴：`.cs` のファイルヘッダの履歴表に 1 行足した（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-webforms-event`（接頭辞による自動結線・UOC の命名・見えない送信元）、`opentouryo-layer-p-webforms-screen`（画面コード）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。B層は `Shared\` のまま呼ぶ） |
| 例外・メッセージ | 文言は変えない。出し方（エラーを次の操作で出さない）は `ClearMessages` で守る |
| 画面設計（二重送信の防止） | 新しい送信元も基底クラスの `onSubmit` を通す。script で止める送信は、止めるときに `Fx_OnSubmit` を呼ばない |
| セッション・セキュリティ | Session は使わない（一覧状態は ViewState）。並べ替えの列キーは許可リストで受ける。Web Forms の `EventValidation` は外していない（`sortKey` は `HiddenField`） |
| 設定 | 変えない（`app.config`・`Web.config` は触らない） |
| 親クラス 1・2 | 触らない |

## 4. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件。`sqlcmd` は SQL 認証）と、IIS Express が残っていないことを確かめる。
2. 3 ファイルを直す（BOM を確認）。MSBuild（`-nr:false`）で `WebForms_Sample.csproj` を組み、`aspnet_compiler` で `.aspx` を確かめる。
3. E2E の全件（79 件）を、途中で止めずに流す。全件が合格すること。
4. 壊す確かめ（テスト仕様 5 章の表）：1 か所ずつ壊して該当ケースが落ちることを確かめ、戻す。戻したファイルの更新時刻を今にして、Web を組み直し、全件を流し直す。
5. 終わりに、Northwind2 の件数と IIS Express が残っていないことを確かめる。
6. テストのファイルは変えない。直す必要があれば理由を書いて止まる。**テストの途中で環境の事故（SQL Server のコンテナの再起動など）が起きてテストのデータが残ったときは、手で消す前に止まって報告する。**

## 5. 仮・未決

なし（`DEC-CMN-12` は決まった。`DEC-CMN-13` は要レビュー。作者が非活性を望むなら、`#pageNo` の活性と N-5〜N-7 を直す）。
