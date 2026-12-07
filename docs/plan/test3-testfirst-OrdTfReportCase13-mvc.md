# 計画：受注帳票プレビュー（SC-ORD-05）・ケース 1 OrdTfReportCase13（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：[docs/spec/test3-testfirst-OrdTfReportCase13.md](../spec/test3-testfirst-OrdTfReportCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfReportCase13-mvc-tests.md](../spec/test3-testfirst-OrdTfReportCase13-mvc-tests.md)（NorthwindDbSampleSpec@1ef3ca8。段 2 承認済み・Red のコミット 5016273）。形の参考：ケース 2 の実装（`MVC_Sample_Core`。`Views\OrdTf\Report.cshtml`・`wwwroot\js\app\ordtf-report.js`）。**形の参考だけ。net48 の MVC 5（Razor 3・同期の `DoBusinessLogic`）に合わせて作る。**

## 1. 作るもの（P層だけ。B層・SQL・`Shared\` は変えない）

| # | 今（Red の土台） | 作る |
| --- | --- | --- |
| 1 | `Report` はビューを返すだけ | `Report(id, type)`：`OrdTfReport` を `new OrdTfBusiness().DoBusinessLogic(pv, Iso)` で直呼び。`ErrorFlag`（`ERR-NOTFOUND`）なら既存の `BackWithMessage`（TempData のエラーを積んで `Back` へ Redirect。保持された一覧状態で戻る＝`DEC-ORD-70`・ページが無くなれば最終ページ＝`DEC-ORD-96`）。それ以外は `OrdTfReportViewModel` を渡す |
| 2 | `Report.cshtml` は要素なし | 帳票種別（`#reportTypeLabel`「帳票種別＊」・`#reportType`）・印刷（`#btnPrint`）・戻る（`#btnBack`）を画面上部に、帳票本体（I02〜I14・`#reportLines`・小計・送料・合計）、共通メッセージ領域（`#messageArea`。空）、メインボタン 5 つ（すべて非活性） |
| 3 | 詳細に B04・B05 が無い | `Detail.cshtml` の上部（`#btnEdit`・`#btnShip` と同じ `<div>`）に `#btnDelivery`・`#btnInvoice`（`<button type="button">`。GET `/OrdTf/Report?id=&type=` へ遷移） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | `Report` を上のとおり実装。履歴に 1 行 |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfReportViewModel.cs`（新規） | `Data`（B層の戻り値）・`Type`・`IsInvoice`。書式は `OrdTfDetailViewModel` の静的メソッド（`Date`・`Money`・`Percent`）を使い回す（同じ共通仕様 3・4 節） |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Report.cshtml` | 上の 2。UTF-8 BOM |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Detail.cshtml` | 上の 3 |
| `MVC_Sample\MVC_Sample\Scripts\app\ordtf-report.js`（新規） | 種別の切替（クライアントだけ。`reportTitle` の文字と `rowShippedDate`・`rowShipper`・`rowDueDate` の `d-none` を切り替える。サーバへ要求を出さない） |
| `MVC_Sample\MVC_Sample\MVC_Sample.csproj` | `Compile`（`OrdTfReportViewModel.cs`）・`Content`（`ordtf-report.js`）を足す（`Report.cshtml` は Red で足した） |
| テスト（`MVC_Sample.E2ETests\`）・B層・`Shared\` | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 印刷の除外：ビューの `HeaderScriptsSection`（`_Layout.cshtml` の `<head>` に描画される）に `@@media print { … { display: none !important; } }`。対象は `#reportType`・`#reportTypeLabel`・`#btnPrint`・`#btnBack`・`.page-header`・`.nav-side-menu`・`#footer-buttons`（`DEC-ORD-64`・`97`）。種別の切替による行の表示は `d-none`（印刷メディアでは触らない）なので、切り替えた後の表示内容で印刷される。**`_Layout.cshtml`・共通の JS・CSS は変えない。**
  - `#btnPrint`：`onclick="window.print();"` だけ（サーバへ要求を出さない）。`#btnBack`：`<a href="/OrdTf/Detail?id=">`（GET。保持された一覧状態は触らない）。
  - URL：`Url.Action` は既定のルートで `/OrdTf/Report/<id>?type=` の形になりテスト仕様 1.1 の URL（`?id=&type=`）と合わないので、既存の詳細・編集と同じく `Url.Content("~/OrdTf/…?id=")` で組む（段 4 の 1 回目の流しで分かった）。
  - 帳票は GET だけ（`Fx_OnSubmit`・CSRF のトークンは要らない）。TempData は積まない・読まない（`ERR-NOTFOUND` が一覧向けの入れ物に積むのを除く）。
  - 出荷日・配送業者・支払期限の行：納品書は出荷日・配送業者を可視、請求書は支払期限を可視。値が空でも行は可視（`d-none` の有無で切り替える）。
  - DB から来る文字列（宛先・配送業者・担当者・商品名）は Razor の `@` で HTML エンコードして出す（`Html.Raw` を使わない）。
  - 受注 ID・種別の不正（`DEC-ORD-71`）：`int` で受けるのでルーティングが拒否する。種別が `invoice` 以外は納品書として扱う（定めない）。
  - 分離レベル：`ReadCommitted`（一覧・詳細と同じ `Iso`）。
- 直さない範囲：`Views\Shared\_Layout.cshtml`・`Scripts\touryo\common.js`・CSS・親クラス 1・2、`Web.config`、B層・SQL・`Shared\`（B層のテストは流さない）、ケース 2・3。
- 更新履歴：`.cs`・`.cshtml`・`.js` のファイルヘッダの履歴表に 1 行足す（新規は新規作成）。新規のファイルは UTF-8 BOM。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（アクション・フッタのメインボタン）、`opentouryo-p-call-business`（引数クラスと `DoBusinessLogic`・`ErrorFlag`）、`opentouryo-exception`（業務例外は `ErrorFlag` で受ける。`catch` しない）、`opentouryo-screen-transition`（MVC は `RedirectToAction`・`Url.Action` で遷移）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止（`opentouryo-app-design`）：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。B層 `OrdTfReport` は作成済みで、読むだけ） |
| 例外・メッセージ | `ERR-NOTFOUND` は B層の `ErrorMessage` を一覧のエラーに運ぶ（既存の `BackWithMessage`）。帳票自身はメッセージを出さない |
| 画面設計（遷移・二重送信の防止・ダイアログ） | 帳票・遷移は GET。印刷は `window.print()` のみ。確認ダイアログなし |
| セッション・セキュリティ | 一覧状態の Session は読むだけ（`Back` 経由）。出力は Razor が HTML エンコード。状態を変える要求が無いので CSRF は不要 |
| 設定・親クラス | 変えない |

## 4. 手順

1. 始めに、件数（`scripts\db-counts.ps1`）とテストのプロセスの有無を確かめる。
2. 上のファイルを作る・直す（BOM を確認）。MSBuild で `MVC_Sample.csproj`・E2E のプロジェクトを組み、`aspnet_compiler` でビューを確かめる。
3. E2E をクラスごとに 1 回ずつ直列に流す（`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfScreenTests`〔一覧〕・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。前後に `db-counts.ps1`、揺れと外の E2E との重なり（時刻つき）を記録する。
4. テストのファイルは変えない（直す必要が出たら理由を書いて止まる）。
