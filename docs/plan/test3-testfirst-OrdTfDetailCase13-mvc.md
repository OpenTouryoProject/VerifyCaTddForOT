# 計画：受注詳細（照会・削除）と一覧からの遷移・復帰・ケース 1 OrdTfDetailCase13（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：[docs/spec/test3-testfirst-OrdTfDetailCase13.md](../spec/test3-testfirst-OrdTfDetailCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfDetailCase13-mvc-tests.md](../spec/test3-testfirst-OrdTfDetailCase13-mvc-tests.md)（NorthwindDbSampleSpec@de77dfc。段 2 承認済み・Red のコミット 0983a35）。形の参考：ケース 2 の実装（`MVC_Sample_Core`。net10.0。`Controllers\OrdTfController.cs` の `Detail`・`Delete`・`Back`、`Views\OrdTf\Detail.cshtml`）。**形の参考だけ。net48 の MVC 5（Razor 3・同期の `DoBusinessLogic`）に合わせて作る。**

## 1. 作るもの（P層だけ。B層・SQL・`Shared\` は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `Detail`・`Back` は土台（ビューを返すだけ・Index へ Redirect するだけ） | `Detail`（`OrdTfDetail` の呼び出し。`ErrorFlag` なら一覧へ戻る）・`Delete`（`OrdTfDelete`。`[HttpPost]`・`[ValidateAntiForgeryToken]`）・`Back`（保持された一覧状態を復元して再検索。無ければ既定の一覧） |
| 2 | 一覧状態は hidden だけ（一覧の中でしか持てない） | 一覧の操作（初期表示・検索・ページ移動・並べ替え）のたびに、最後に実行した検索の条件・現在ページ・並べ替え（`P*`）を Session に保持する。`Index`（`/OrdTf` の直接）は既定の一覧状態で上書きする（`DEC-ORD-20`）。検証エラーの検索は保持を更新しない（`DEC-ORD-03`） |
| 3 | 一覧に受注 ID の選択・新規登録が無い | 1 列目のセルに `<a>`（`/OrdTf/Detail?id=`）。上部に `#btnNew`（`/OrdTf/Edit?mode=new`。メインボタンに含めない） |
| 4 | `Detail.cshtml` は要素なし | 受注情報（I01〜I10）・出荷先（I11〜I16）・明細（I17）・小計・送料・合計（I18〜I20）・メインボタン（`#btnMain1` = 削除、残りは非活性）・`#btnEdit`（上部）・`#btnBack`（下部）・共通メッセージ領域（`#messageArea`。1 件 1 行・エラー → 警告 → 情報）・削除のフォーム |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | `Detail`・`Delete`・`Back` を作る。`SaveState`・`LoadState`（Session）、`BackWithMessage`（TempData にメッセージを持たせて `Back` へ Redirect）、`CallDetail`。`Index`・`Search`・`Move`・`Sort` の成功時に `SaveState` |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfListState.cs`（新規） | 一覧状態（顧客・担当者・受注日・出荷状況・並べ替え・ページ）。`[Serializable]`（Session は StateServer） |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfMessageRow.cs`（新規） | 共通メッセージ領域の 1 行（種類の class・文言。エラー 0・警告 1・情報 2 の順位） |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfDetailViewModel.cs`（新規） | 詳細のビュー モデル（B層の戻り値・メッセージの行）と、表示の書式（日付 `yyyy/MM/dd`・金額 千区切り小数 2 桁〔小数第 3 位を四捨五入〕・割引率の百分率）。**net48 の Razor はローカル関数を避け、書式はビュー モデルのメソッドに置く** |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Detail.cshtml` | 上の 4 |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Index.cshtml` | `#btnNew`、1 列目の `<a>` |
| `MVC_Sample\MVC_Sample\MVC_Sample.csproj` | 新しい 3 つの `.cs` を `Compile` に足す（`Detail.cshtml` は Red で足した） |
| テスト（`MVC_Sample.E2ETests\`） | 変えない |

- **実装の決定（作り方。人に上げない）**
  - 一覧状態の保持：Session（キー `OrdTfListState`）。**受注 ID の選択・`#btnNew` は、状態を送らない GET の遷移**（状態は検索・ページ移動・並べ替えのたびに Session に入っているので、送る必要がない）。`#btnNew` は `<button type="button">`（フォームの外の遷移。入力欄の Enter の暗黙の送信が向かない）。入力欄だけ変えた値は Session に入らない（`DEC-ORD-19`・`DEC-ORD-86`）。
  - 一覧へ戻る（`Back`）・削除の完了・`ERR-NOTFOUND` の後：Session の一覧状態で復元して再検索する（`DEC-ORD-28`）。ページが無くなっていれば B層が最終ページを返す（`DEC-ORD-23`・`DEC-ORD-06`）。メッセージは TempData（Session 基盤）に持たせて、Redirect をまたぐ（エラー 1 件・情報 1 件）。戻った一覧の 0 件の知らせは `ShowList` が足す（完了・エラーの後ろ）。
  - `#btnBack`：GET `/OrdTf/Back` のリンク（決定のレポート 決定 2：二重送信の防止の対象外）。
  - 削除：`<form method="post" id="OrdTfDeleteForm" onsubmit="return Fx_OnSubmit();">`＋アンチフォージェリ トークン＋hidden（`id`・`rowVersion`）。`#btnMain1`（フッタ。`form="OrdTfDeleteForm"`）の `onclick` は `return window.confirm('受注 ID n を削除します。よろしいですか？');`（取り消しは送信しない＝`Fx_OnSubmit` を呼ばない）。出荷済は非活性（`CanEdit`。`DEC-ORD-78`）。
  - 失敗の扱い：`ErrorFlag` の削除は最新を読み直す。受注が無ければ `ERR-NOTFOUND` で一覧へ、あれば詳細を最新で再表示し、エラーを出す（`ERR-CONFLICT`・`ERR-BIZ`）。`BusinessApplicationException` は `catch` しない。
  - 警告：商品マスタに無い明細（`MissingProduct`）があれば「商品マスタに無い商品の明細があります。」を 1 行足す（`DEC-ORD-73`）。
  - 分離レベル：`ReadCommitted`（一覧と同じ `Iso`）。
  - 編集ボタン（`#btnEdit`）：活性・非活性だけ（`CanEdit`）。押したときの振る舞いは作らない（`EV-ORD-202` は範囲外）。`/OrdTf/Edit` の画面は作らない（`#btnNew` の遷移先は無い。テストは URL だけを見る）。
- 直さない範囲：`Views\Shared\_Layout.cshtml`・`Scripts\touryo\common.js`（OpenTouryo の配布物）・CSS・親クラス 1・2、B層・SQL・`Shared\`（B層のテストは流さない）、ケース 2・3、`Web.config`。
- 更新履歴：`.cs`・`.cshtml` のファイルヘッダの履歴表に 1 行足す（新規のファイルには新規作成）。新規のファイルには UTF-8 の BOM を付ける（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（MVC のアクション・多重クリックの抑止・フッタのメインボタンと `form=`）、`opentouryo-p-call-business`（引数クラスと `DoBusinessLogic`・`ErrorFlag`）、`opentouryo-exception`（業務例外は `ErrorFlag` で受ける）、`opentouryo-screen-transition`（MVC には画面遷移制御が無い＝`RedirectToAction`・`Url.Action` で遷移する）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。B層は `Shared\` の `OrdTfDetail`・`OrdTfDelete` を `new OrdTfBusiness().DoBusinessLogic(pv, Iso)` で直呼び。トランザクションの境界は B層） |
| 例外・メッセージ | 文言は B層の `ErrorMessage`（`ERR-NOTFOUND`・`ERR-CONFLICT`・`ERR-BIZ`）と、P層が出す完了・警告。1 件 1 行・エラー → 警告 → 情報 |
| 画面設計（遷移・二重送信の防止・ダイアログ） | 削除は確認（`window.confirm`）の後に送信し、`onsubmit="return Fx_OnSubmit();"`。復帰・受注 ID の選択・新規登録は GET の遷移 |
| セッション・セキュリティ | 一覧状態は Session（StateServer。`[Serializable]`）。削除は `[ValidateAntiForgeryToken]`。詳細の `id` は `int` で受ける（数値でない値はルーティングで受け付けない＝`DEC-ORD-21` は定めない）。出力は Razor が HTML エンコード |
| 設定 | 変えない（`Web.config`・`app.config` は触らない） |
| 親クラス 1・2 | 触らない |

## 4. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077。`sqlcmd` は SQL 認証）と、ポート 8090 の未使用・テストのプロセスが無いことを確かめる。
2. 上のファイルを作る・直す（BOM を確認）。MSBuild（`-nr:false`）で `MVC_Sample.csproj` を組み、`aspnet_compiler` でビューを確かめる。
3. E2E の全件を、クラスで分けて（`OrdTfScreenTests` 85 件・`OrdTfDetailScreenTests` 31 件）、trx 付きで、途中で止めずに流す。全件が合格すること。揺れ（時間切れ）は、待ちを延ばさず単独で流し直す。
4. 終わりに、Northwind2 の件数（始めと同じ）と、8090 の未使用・テストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
5. テストのファイルは変えない。直す必要があれば理由を書いて止まる。壊す確かめは、段 2 に最初から通ったケースが無かったので要らない。

## 5. 仮・未決

なし（決定のレポート 決定 1〔`DEC-ORD-86`〕・決定 2〔復帰の二重送信の防止は対象外〕は決まった）。
