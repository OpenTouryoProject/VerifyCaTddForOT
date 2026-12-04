# 計画：受注詳細（登録・編集）と詳細の「編集」・ケース 1 OrdTfEditCase13（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：[docs/spec/test3-testfirst-OrdTfEditCase13.md](../spec/test3-testfirst-OrdTfEditCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfEditCase13-mvc-tests.md](../spec/test3-testfirst-OrdTfEditCase13-mvc-tests.md)（NorthwindDbSampleSpec@80dbe49。段 2 承認済み・Red のコミット 3286d4e）、決定のレポート：[decisions](../spec/test3-testfirst-OrdTfEditCase13-decisions.md)。
形の参考：ケース 2 の実装（`MVC_Sample_Core`。net10.0。`Controllers\OrdTfController.cs` の `Edit`・`Save`・`EditStart`・`CustomerInfo`・`ProductInfo`・`Missing`、`Views\OrdTf\Edit.cshtml`、`Models\ViewModels\OrdTfEditViewModel.cs`）。ケース 2 の仕様の版は 693e663 で、**DEC-ORD-87〜90 はケース 2 に無い**ので、ここで足す。

## 1. 作るもの（P層だけ。B層・SQL・`Shared\` は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `Edit` が無い（`/OrdTf/Edit` は 404） | `Edit`（GET。`mode=new`・`mode=edit&id=`。B層 `OrdTfEditInit`。出荷済なら詳細へ・受注が無ければ一覧へ）・`Save`（POST。B層 `OrdTfSave`）・`EditStart`（GET。詳細の「編集」の中継。`OrdTfDetail` で出荷日を読み直す）・`CustomerInfo`・`ProductInfo`（GET。Ajax の JSON）・`Missing`（GET。画面内のイベントで `ERR-NOTFOUND` のときに一覧へ戻す） |
| 2 | `Edit.cshtml` が無い | 受注情報（I01〜I09）・出荷先（I10〜I15）・明細入力表・小計・合計・メインボタン（`#btnMain1` ＝ 保存。残りは非活性）・`#btnAddLine`（表の上部）・`#btnCancel`（画面下部）・共通メッセージ領域（`#messageArea`）。画面の再計算・行の追加削除・顧客選択・商品選択・キャンセルの確認は画面内の script |
| 3 | 詳細の `#btnEdit` は活性・非活性だけ | `onclick` で `/OrdTf/EditStart?id=` へ移る（EV-ORD-202） |
| 4 | 登録・編集のビュー モデルが無い | `OrdTfEditViewModel`（ビュー モデル。明細の行 `OrdTfEditRow`・項目の違反の文言・選択肢） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | 上の 1。`BackWithMessage`・`SaveState` は既存を使う。`PushRows`・`PopRows`（TempData を文字列に直して持つ。Session は StateServer なので、型は文字列だけ）。`Save`・ビューの読み取りは `Request.Unvalidated.Form`（`<` を含む入力を受けるため。`[ValidateInput(false)]`）。リダイレクトは `Redirect("~/OrdTf/Detail?id=" + id)`（`RedirectToAction` は `/OrdTf/Detail/n` になりテストの URL に合わない） |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfEditViewModel.cs`（新規） | ケース 2 のものを net48 の書き方に合わせる（`GetValueOrDefault` を避けて `Auto(key)`、明細の選択肢は `ProductOptionsFor(row)`〔ビュー モデルのメソッド。net48 の Razor はローカル関数を避ける〕） |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Edit.cshtml`（新規） | ケース 2 の `Edit.cshtml` を net48 の書き方に合わせる。共通メッセージ領域は `<div id="messageArea">@foreach …</div>`（詳細と同じ。部分ビューを使わない） |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Detail.cshtml` | `#btnEdit` に `onclick` |
| `MVC_Sample\MVC_Sample\MVC_Sample.csproj` | 新しい `.cs` を `Compile` に、`Edit.cshtml` を `Content` に足す |
| テスト（`MVC_Sample.E2ETests\`） | **変えない** |

- **実装の決定（作り方。人に上げない）**
  - **C-1 の「＊」（DEC-ORD-88）**：顧客・担当者・受注日の見出しは `<label for="…">顧客＊</label>`（文言の末尾に「＊」）。明細の列見出しは `<th>` のテキストの末尾に「＊」（商品＊・単価＊・割引率＊・数量＊）。
  - **DEC-ORD-87（出荷確定の後の保存）**：`Save` が `ERR-CONFLICT` なら、エラーを TempData に持たせて `Edit` へ Redirect。`Edit` が出荷済（`ORDTF005`）を返したら、持たせていたエラーも取り出して、詳細（照会）へ 2 行（`ERR-CONFLICT`・出荷済）持たせて Redirect する。ケース 2 には無い連結（ケース 2 の `Edit` は持たせたエラーを取り出さず、後の画面に残る）。
  - **DEC-ORD-89（廃番の選択を残す）**：再描画で、行の選択肢に今の選択（`ProductID`）が無ければ、その行にだけ足す（文言は画面が送る `line_selName`＝送信の直前に script が選択肢の文言を入れる hidden）。読み込み時の商品（`OrigProductID`）が廃番のときの足し方は、ケース 2 のまま。
  - **DEC-ORD-90（明細 0 件）**：ケース 2 のまま（空行 1 行）。B層は変えない。
  - **日付（D-1）**：`type="date"`。送信の `onsubmit` に当たる処理は `form.addEventListener('submit', …)`（日付の検査 → `Fx_OnSubmit()`。止めたら呼ばない）。フォームの `method="post"` に `[ValidateAntiForgeryToken]`。5 桁の年は `value` が `yyyy-MM-dd` に合わないことで止める。
  - **メインボタン**：`@section FooterButtonsSection`（フォームの外）なので `form="OrdTfEditForm"`。
  - **出力**：Razor の既定のエンコード。`@Html.Raw` を使わない。
  - **分離レベル**：`ReadCommitted`（一覧と同じ `Iso`）。
  - **サンプルの B層呼び出し**：`new OrdTfBusiness().DoBusinessLogic(pv, Iso)`（Web は直呼び）。`BusinessApplicationException` は `catch` しない（`ErrorFlag` で受ける）。
- 直さない範囲：`Views\Shared\_Layout.cshtml`・`Scripts\touryo\common.js`・CSS・親クラス 1・2、B層・SQL・`Shared\`（B層のテストは流さない）、ケース 2・3、`Web.config`。B層を変える必要が出たら止まって報告する。
- 更新履歴：`.cs`・`.cshtml` のファイルヘッダの履歴表に 1 行足す（新規のファイルには新規作成）。新規のファイルには UTF-8 の BOM を付ける（`opentouryo-comment-convention`）。

## 3. 使用スキル・設計事項

`opentouryo-layer-p-mvc`（MVC のアクション・多重クリックの抑止・フッタのメインボタンと `form=`・net48 のビューの落とし穴）、`opentouryo-p-call-business`（引数クラスと `DoBusinessLogic`・`ErrorFlag`）、`opentouryo-exception`、`opentouryo-mvc-crud-screens`（アンチフォージェリ・`@section` のボタン）、`opentouryo-test-e2e-web`（`references/submit-guard.md`）、`opentouryo-comment-convention`、`opentouryo-app-design`（下の表）。

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。`Shared\` の `OrdTfEditInit`・`OrdTfSave`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfDetail` を直呼び。トランザクションの境界は B層） |
| 例外・メッセージ | 文言は B層の `ErrorMessage`・`ErrorMessages`・`ErrorFieldMessages`と、P層が出す完了・警告。1 件 1 行・エラー → 警告 → 情報（規約「同時に当たるメッセージ」） |
| 画面設計（遷移・二重送信の防止・ダイアログ） | 保存は検証（日付）の後に `Fx_OnSubmit()`。確認は `window.confirm`（顧客選択の上書き・キャンセル）。キャンセル・明細行追加は遷移・入力支援なのでメインボタンに含めない |
| セッション・セキュリティ | 一覧状態は既存の Session。保存は `[ValidateAntiForgeryToken]`。`CustomerInfo`・`ProductInfo` は GET の参照（状態を変えない）。出力は Razor が HTML エンコード。`Request.Unvalidated.Form` は入力の検証を飛ばす分岐なので、値を HTML に出すときは必ずエンコードされる（Razor の既定）ことを確かめる |
| 設定 | 変えない（`Web.config`・`app.config` は触らない） |
| 親クラス 1・2 | 触らない |

## 4. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21 件。`scripts/db-counts.ps1`）と、ポート 8090 の未使用・テストのプロセスが無いことを確かめる。
2. 上のファイルを作る・直す（BOM を確認）。MSBuild（`-nr:false`）で `MVC_Sample.csproj` を組み、`aspnet_compiler` でビューを確かめる。
3. E2E の全件を、クラスで分けて（`OrdTfEditScreenTests` 81 件・`OrdTfDetailScreenTests` 35 件・`OrdTfScreenTests` 85 件）、trx 付きで、途中で止めずに流す。全件が合格すること。揺れ（時間切れ）は、待ちを延ばさず単独で流し直す。
4. 終わりに、Northwind2 の件数（始めと同じ）と、8090 の未使用・テストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
5. テストのファイルは変えない（`git diff 3286d4e -- '*E2ETests*'` が空）。直す必要があれば理由を書いて止まる。

## 5. 仮・未決

- C-75（5 桁の年）が Playwright で作れず前提で落ちるときは、テスト仕様 5-8 の扱い（テストを変えずに止まって報告）。
- `[ValidateInput(false)]` と `[ValidateAntiForgeryToken]` の組み合わせで `<` を含む入力が通るか（C-72）：**実行して確かめた。通った**（C-72 が合格。自作フィルタは要らない）。
- 段 4 の差し戻し（1 往復目）：商品の選択の応答は、その行の単価を必ず設定する（EV-ORD-306 手順 4。条件を付けない）。FillRegisterAsync（2 行）・C-33 の直して保存（1 行）・C-35（1 行）の計 4 行に、応答の反映を待つ `Expect` を足した（司令役が許した箇所に限る）。
