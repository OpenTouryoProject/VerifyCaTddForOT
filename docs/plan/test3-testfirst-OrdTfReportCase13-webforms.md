# 計画：受注帳票プレビュー（SC-ORD-05）・ケース 3 OrdTfReportCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfReportCase13.md](../spec/test3-testfirst-OrdTfReportCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfReportCase13-webforms-tests.md](../spec/test3-testfirst-OrdTfReportCase13-webforms-tests.md)（NorthwindDbSampleSpec@1ef3ca8）。ケース 1 の計画：[test3-testfirst-OrdTfReportCase13-mvc.md](./test3-testfirst-OrdTfReportCase13-mvc.md)（形の参考）。

## 1. 作るもの（P層だけ。B層・SQL・`Shared\`・マスタ ページは変えない）

| # | 今（Red の土台） | 作る |
| --- | --- | --- |
| 1 | `OrdTfReport.aspx(.cs)` は要素なし・空の UOC | `UOC_FormInit`：`id`・`type` を読み、B層 `OrdTfReport` を `new OrdTfBusiness().DoBusinessLogic(pv, Iso)` で直呼び（詳細と同じ `CallDetail` の形）。`ErrorFlag`（`ERR-NOTFOUND`）なら `OrdTfListState.PutMessage(ErrorKey, rv.ErrorMessage)` して `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")`（保持された一覧状態で戻る＝`DEC-ORD-70`・`96`。復元・最終ページは一覧の `back=1` の既存の処理）。成功なら画面に出す |
| 2 | 要素なし | 画面上部に `#reportTypeLabel`「帳票種別＊」・`#reportType`・`#btnPrint`・`#btnBack`、帳票本体（`#reportTitle`・`#issueDate`・`#orderId`・`#shipTo`・`#orderDate`・`#rowShippedDate`/`#shippedDate`・`#rowShipper`/`#shipperName`・`#employeeName`・`#reportLines`〔`GridView`〕・`#subtotal`・`#freight`・`#total`・`#rowDueDate`/`#dueDate`）、`#messageArea`（空）。印刷の除外の `<style>`（`cphHeaderScripts`）、種別の切替の `<script>`（`cphFooterScripts`） |
| 3 | 詳細に B04・B05 が無い | `OrdTfDetail.aspx` の上部（`#btnEdit`・`#btnShip` と同じ `<div class="mb-2">`）に `#btnDelivery`・`#btnInvoice`（`<a class="btn btn-primary" href="OrdTfReport.aspx?id=<受注 ID>&type=delivery｜invoice">`。GET のリンク。ポストバックしない＝詳細は受注を読み直さない） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfReport.aspx` | 上の 2。UTF-8 BOM |
| `...\OrdTfReport.aspx.cs` | 上の 1。DB の文字列は `HttpUtility.HtmlEncode` を通して `Label.Text` に入れる（`GridView` の `BoundField` は既定でエンコードするので、明細の商品名は生の値を渡す）。ファイルヘッダの履歴に 1 行 |
| `...\OrdTfReport.aspx.designer.cs` | 自動生成の形でコントロールを宣言（`messageArea`・`reportTitle` ほか `Label`、`reportLines`） |
| `...\OrdTfDetail.aspx`・`OrdTfDetail.aspx.cs` | `#btnDelivery`・`#btnInvoice`（`<a>`。`href` は `<%= %>` で `POrderId` を出す）。`.cs` に `protected int ReportOrderId` を足し履歴に 1 行 |
| `WebForms_Sample.csproj` | Red で登録済み（足すファイルは無い） |
| テスト（`WebForms_Sample.E2ETests\`）・B層・`Shared\`・`footerScreen.master`・共通の CSS・JS・`Web.config` | 変えない |

**実装の決定（作り方。人に上げない）**

- **種別の切替（EV-ORD-502）はクライアントだけ（ポストバックしない）**。理由：仕様は「受注データを再取得しない」〔手順 3〕。ポストバックにすると、ViewState に帳票の全項目を持つ・`Fx_OnSubmit` の二重送信の防止と並ぶ・切替のたびに POST を出す、が増えるだけで、画面の状態を持ち越す利点が無い（帳票に入力は無い）。クライアントだけなら DB に触れず、`BumpOrder` の後も送料は変わらない（RC-11）。種別によらない項目は変わらない。`#reportType` は `runat="server"` でない素の `<select>`（`DropDownList` にしない＝ビューステート・`SelectedIndexChanged` の自動結線を持ち込まない）。`<script>` は `cphFooterScripts` に置き、`select` の `change` と `pageshow`（ブラウザが選択を復元したとき）で、`#reportTitle` の文字と `#rowShippedDate`・`#rowShipper`・`#rowDueDate` の `d-none` を切り替える（EV-ORD-501 手順 7 と同じ規則。サーバへ要求を出さない）。ケース 1 と同じ作り（Bootstrap 5.3.6 の `d-none`）。
- **印刷の除外は画面の中**：コンテンツ ページの `cphHeaderScripts`（マスタの `<head>` で描画される）に `<style>@media print { #reportType, #reportTypeLabel, #btnPrint, #btnBack, .page-header, .nav-side-menu, #footer-buttons { display: none !important; } }</style>`。マスタ ページ・共通の CSS・共通の JS は変えない（マスタが `.page-header`・`.nav-side-menu`・`#footer-buttons` を持つことを確かめた。できる）。`#btnPrint`：`<button type="button" onclick="window.print();">`（サーバ コントロールにしない＝`btn` 接頭辞の型検査に当たらず、ポストバックしない。EV-ORD-503 手順 3）。
- **`#btnBack` は GET のリンク**：`<a id="btnBack" href="OrdTfDetail.aspx?id=<受注 ID>">`（詳細の「一覧へ戻る」と同じ。保持された一覧状態は触らない）。詳細の `#btnDelivery`・`#btnInvoice` も `<a>`（GET のリンク。`href` に受注 ID を出す。`POrderId` は詳細の初期表示で ViewState に入る）。**詳細は受注を読み直さない**（EV-ORD-204 は検証なし。帳票が `ERR-NOTFOUND` を扱う）。
- **`#messageArea`**：`<div id="messageArea" runat="server">`（常にある。通常は空）。
- **行の表示（出荷日・配送業者・支払期限）**：素の `<tr id=… class="d-none">`（種別に応じて初期の `d-none` をサーバが出す。値が空でも行は可視）。
- **明細**：`GridView`（`ShowHeaderWhenEmpty`・`UseAccessibleHeader`。`HeaderRow.TableSection = TableHeader`）に、表示用の行クラス（商品名・単価・割引率・価格・数量・明細金額。値は書式の文字列）をバインドする。書式は詳細と同じ（`Money`：千区切り・小数 2 桁・四捨五入、`Percent`：`15%`・`12.5%`・`0%`、日付 `yyyy/MM/dd`）。送料 NULL は空。
- **宛先は B層の `ShipToText` をそのまま出す**（連結は B層。`DEC-ORD-65`）。
- **`type` が `invoice` 以外は納品書**として扱う。`id` が数値でないとき（`DEC-ORD-71`：定めない）は、メッセージなしで一覧（`back=1`）へ戻す（詳細の `DEC-ORD-21` と同じ作り）。
- **メインボタン**：マスタの既定のまま（すべて非活性）。この画面は機能トランザクションを起動するボタンが無い（規約「画面共通」）。
- **分離レベル**：`ReadCommitted`（詳細・一覧と同じ `Iso`）。
- 帳票は GET だけ。ポストバックの要求は想定しないが、`UOC_FormInit_PostBack` は空（表示は ViewState の `Label` が持つ。`IsInvoice` は ViewState に持ち、行の `d-none` の描画が `Page` の再構築で外れない）。
- 直さない範囲：`footerScreen.master`・共通の CSS・JS・`Web.config`・親クラス 1・2、B層・SQL・`Shared\`（B層のテストは流さない）、ケース 1・2、テストのファイル。
- 更新履歴：変更する `.cs` のファイルヘッダに 1 行足す。新規の `.aspx`・`.cs` は UTF-8 BOM。

## 3. 使用スキル

`opentouryo-layer-p-webforms-screen`（画面コード・UOC）、`opentouryo-layer-p-webforms-event`（`btn` 接頭辞の自動結線・サーバ コントロールの型検査）、`opentouryo-p-call-business`（`DoBusinessLogic`・`ErrorFlag`）、`opentouryo-exception`（業務例外は `ErrorFlag` で受ける。`catch` しない）、`opentouryo-comment-convention`（ファイルヘッダ・XML doc）、`opentouryo-screen-transition`（`FxRedirect`。`FxScreenTransitionMode` は `off`）、`opentouryo-test-e2e-web`（E2E の流し方）。

| 設計事項（`opentouryo-app-design`） | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。B層 `OrdTfReport` は作成済みで、読むだけ） |
| 例外・メッセージ | `ERR-NOTFOUND` は B層の `ErrorMessage` を、Session の一覧向けの入れ物（`OrdTfListState.PutMessage`）で一覧へ運ぶ（一覧が取り出して消す）。帳票自身はメッセージを出さない |
| 画面設計（遷移・二重送信の防止・ダイアログ） | 帳票・遷移は GET。印刷は `window.print()` のみ。確認ダイアログなし。二重送信の防止は要らない（ポストバックしない） |
| セッション・セキュリティ | 一覧状態の Session は読むだけ（`back=1` の一覧が復元）。DB の文字列は `HtmlEncode`（`Label`）か `BoundField` の既定のエンコード。状態を変える要求が無い |
| 設定・親クラス | 変えない |

## 4. 手順

1. 始めに、件数（`scripts\db-counts.ps1`）とテストのプロセスの有無を確かめる。
2. 上のファイルを作る・直す（BOM を確認）。`msbuild WebForms_Sample.csproj` で組み、`aspnet_compiler` で `.aspx` を事前検証する。
3. E2E をクラスごとに 1 回ずつ直列に流す（`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfScreenTests`〔一覧〕・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。前後に `db-counts.ps1`、揺れと外の E2E との重なりを時刻つきで記録する。テスト仕様 6 章の不確かな点（(a)・(e)・帳票の要求の中身）を実測する。
4. テストのファイルは変えない（直す必要が出たら理由を書いて止まる）。
