# 計画：出荷ステータス更新ダイアログ（SC-ORD-04）・ケース 1 OrdTfShipCase13（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：NorthwindDbSampleSpec@348509b（`proxy/ord-management`。読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfShipCase13-mvc-tests.md](../spec/test3-testfirst-OrdTfShipCase13-mvc-tests.md)（段 2 承認済み・Red のコミット 4e37af4）、決定のレポート：[decisions](../spec/test3-testfirst-OrdTfShipCase13-decisions.md)。
形の参考：ケース 2 の実装（`MVC_Sample_Core\MVC_Sample`。`Controllers\OrdTfController.cs` の `Ship`・`ShipSave`・`ShipCancel`、`Views\OrdTf\Ship.cshtml`、`wwwroot\js\app\ordtf-ship.js`、`Models\ViewModels\OrdTfShipViewModel.cs`）。

## 1. 作るもの（P層だけ。B層・SQL・`Shared\` は変えない。B層の `OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel` は既存）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `/OrdTf/Ship` が無い | `Ship`（GET。ダイアログの中身＝部分ビュー。受注が無ければ JSON の `redirect`）・`ShipSave`（POST。確定・情報更新）・`ShipCancel`（POST。取消） |
| 2 | 一覧に「操作」列が無い | 10 列目「操作」と各行の `button.btn-ship`（出荷済は「出荷変更」＝DEC-ORD-50、未出荷は「出荷更新」） |
| 3 | 詳細に出荷更新が無い | `#btnShip`（上部。常時活性） |
| 4 | ダイアログの部分ビュー・script・ビュー モデルが無い | `Views\OrdTf\Ship.cshtml`（部分ビュー）、`Scripts\app\ordtf-ship.js`（元画面の上に重ねる・確定・取消・閉じる）、`OrdTfShipViewModel` |
| 5 | 詳細の ERR-NOTFOUND で、持たせた完了が残る（DEC-ORD-91・92） | `Detail` の NOTFOUND 分岐で、詳細向けに持たせた行（完了＝情報）を取り出して一覧向けの TempData に移す（DEC-ORD-91。一覧にエラー → 完了の 2 行。取り出さないと次の詳細に古い完了が出る） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | 上の 1・5。ケース 2 の同期版（`DoBusinessLogic`）。`Json(..., JsonRequestBehavior.AllowGet)`。完了メッセージは、一覧からなら `TempData[TempInfo]`（`Back` が読む）、詳細からなら `PushRow(TempDetailMessage, Info)`（`Detail` が `PopRows`）。ERR-NOTFOUND は `TempData[TempError]` ＋ `Back` へ |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfShipViewModel.cs`（新規） | ケース 2 と同じ |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Ship.cshtml`（新規） | ケース 2 の部分ビュー。共通メッセージ領域は `<div id="shipMessage">@foreach …</div>`（部分ビューを使わない） |
| `MVC_Sample\MVC_Sample\Scripts\app\ordtf-ship.js`（新規） | ケース 2 と同じ契約（`fetch`。確定・取消は送信中の印で 2 回目を送らない＝DEC-ORD-85。入力途中の日付・5 桁の年は送らず項目の直下に出す。取消だけ `window.confirm`。閉じるは入力を破棄して元画面を再読み込み）。`Fx_OnSubmit` は呼ばない（止めるときに送信済みの印を残さない） |
| `Views\OrdTf\Index.cshtml`・`Detail.cshtml` | 上の 2・3。`Scripts\app\ordtf-ship.js` を `FooterScriptsSection` で読む（`Site.js` のバンドルには入れない。ほかの画面に読み込まない） |
| `MVC_Sample.csproj` | 新しい `.cs` を `Compile`、`Ship.cshtml`・`ordtf-ship.js` を `Content` に足す |
| テスト（`MVC_Sample.E2ETests\`） | **変えない** |

- **実装の決定（作り方。人に上げない）**
  - ダイアログは部分ビューを `fetch` して `#shipHost`（body 直下）へ差し込む。外側クリック・Esc では閉じない（閉じるのは「閉じる」だけ。`<dialog>` を使わず、固定配置のオーバーレイの `div`）。
  - 行バージョン・出荷済／未出荷（表示時点）は hidden で持つ（Session にしない）。B層は DB の行を正とする（DEC-ORD-60）。
  - 結果の形：成功・ERR-NOTFOUND は JSON `{redirect}`、検証・ERR-CONFLICT・ERR-BIZ は部分ビュー（ダイアログに留まる）。`[ValidateAntiForgeryToken]` は POST に付ける（フォームの `__RequestVerificationToken` を `FormData` で送る）。
  - 出荷日の入力検査（`validity.badInput`・`yyyy-MM-dd` に合わない値）は、送信の印を立てる前に行う。取消・閉じるは止めない（決定 1）。
  - 分離レベル：`ReadCommitted`（既存の `Iso`）。`BusinessApplicationException` は `catch` しない。
  - `Detail` の NOTFOUND（DEC-ORD-91・92）：詳細向けの TempData（`TempDetailMessage`）の情報行を絞らずに `TempInfo` へ移し、`TempData.Remove(TempDetailMessage)` で確実に消す（読むだけでは次の詳細にも残った。実測。原因は未特定）。編集の保存の後に消えていた場合の保存の完了も同じ仕組みで一覧に出る（DEC-ORD-92。E2E のケースは次の回の候補）。
  - `ShipSave` に `[ValidateInput(false)]`：送料に `<em>y</em>` が来ても受け、B層が形式の違反にし、出力は Razor がエンコードする（SH の「エンコードして出す」ケースが要求。出荷日・配送業者にも同じ緩和がかかる）。
  - `Scripts\app\ordtf-ship.js`・`Views\OrdTf\Ship.cshtml` は csproj の `Content`、`OrdTfShipViewModel.cs` は `Compile` に入れる。
- 直さない範囲：`_Layout.cshtml`・`common.js`・CSS・`Web.config`・親クラス 1・2、B層・SQL・`Shared\`、ケース 2・3。
- 新規・変更の `.cs`・`.cshtml`・`.js` は UTF-8 BOM。ファイルヘッダの更新履歴に 1 行足す。

## 3. 使用スキル・設計事項

`opentouryo-layer-p-mvc`、`opentouryo-p-call-business`、`opentouryo-exception`、`opentouryo-test-e2e-web`（`references/submit-guard.md`）、`opentouryo-comment-convention`、`opentouryo-app-design`。設計事項（レイヤ分割・トランザクション・Dao・設定・親クラス）は変えない。セッション・セキュリティ：状態を変える POST に CSRF 対策。出力は Razor の既定のエンコード（`@Html.Raw` を使わない）。

## 4. 手順

1. `scripts/db-counts.ps1`（基準：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）、8090 の未使用を確かめる。
2. 上を作る。MSBuild（`-nr:false`）で `MVC_Sample.csproj` とテストを組み、`aspnet_compiler` でビューを確かめる。BOM・制御文字を確かめる。
3. E2E をクラスで分けて流す（`OrdTfShipScreenTests`・`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`）。揺れは待ちを延ばさず単独で流し直す。
4. 終わりに件数（在庫の合計・未出荷）と残ったプロセスを確かめる。残ったデータは自分で消さず報告する。
5. テストのファイルは変えない（`git diff 4e37af4 -- '*E2ETests*'` が空）。

## 5. 仮・未決

- SH-54（確定後の再読み込みの前に受注が消える）は、`Detail` の NOTFOUND で完了も一覧へ運ぶ作り（#5）で DEC-ORD-91 の 2 行にする。取消・確定の両方で確かめる。
