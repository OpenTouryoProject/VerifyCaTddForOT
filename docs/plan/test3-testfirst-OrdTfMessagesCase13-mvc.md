# 計画：受注一覧のメッセージの重なり・ケース 1 OrdTfMessagesCase13（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：[docs/spec/test3-testfirst-OrdTfMessagesCase13.md](../spec/test3-testfirst-OrdTfMessagesCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfMessagesCase13-mvc-tests.md](../spec/test3-testfirst-OrdTfMessagesCase13-mvc-tests.md)（NorthwindDbSampleSpec@2f00255。段 2 承認済み・コミット d04c75f）。規約：`docs/spec/cmn-framework.md`「画面共通」（共通メッセージ領域）・「MVC」（二重送信の防止）。

## 1. 直す点（P層だけ。B層・SQL・共通の部分は変えない）

| # | 今 | 直し |
| --- | --- | --- |
| 1 | `#messageArea` は 1 つの文字列と、領域自身の class（`text-danger`・`text-info`）。メッセージを 1 つに絞る（`Message` が空のときだけ 0 件の知らせを入れる）ので、関連チェックの違反と直前の 0 件の知らせが重ならない | 領域を 1 件 1 行にし、種類は行ごとの class、並びはエラー → 情報。領域自身は class を持たない。同じ文言は 1 行だけ。0 件の知らせは、検証エラーのときも直前の一覧が 0 件なら残す（`DEC-CMN-10`・`DEC-CMN-11`） |
| 2 | フォームの `onsubmit="Fx_OnSubmit();"`（`return` が無く、2 回目の送信を止めない） | `onsubmit="return Fx_OnSubmit();"`（規約「MVC」） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Models\ViewModels\OrdTfViewModel.cs` | `Message`・`MessageIsError`（1 つの文言と種類）を、`ErrorMessages`・`InfoMessages`（`List<string>`。コンストラクタで空に初期化）に替える。警告は、受注一覧に出す仕様が無いので持たない（`OrdTfMessages` のケース 2 は警告を持つ。ケース1 の一覧は不要） |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` | `ShowError`：関連チェックの違反（`ErrorFields` が空）を `ErrorMessages` に足す（同じ文言は足さない）。項目単位の違反は今までどおり `ErrorFrom`・`ErrorTo`（項目の直下）。`ShowList`：`rv.ErrorFlag` でなく 0 件なら `InfoMessages` に `MsgNone` を足す（**`model.Message == null` の条件を外す**＝エラーがあっても足す。同じ文言は足さない）。検証エラーのときは直前の検索の結果で `ShowList` を呼ぶ（今の作り）ので、直前が 0 件ならエラーと並んで 0 件の知らせが出る |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Index.cshtml` | (1) `var msgClass` を消す。(2) `#messageArea` を `<div id="messageArea">` の直下に、`ErrorMessages` の各件を `<div class="text-danger">`、続けて `InfoMessages` の各件を `<div class="text-info">` で出す（行の外に文字・空白を置かない）。(3) `onsubmit = "return Fx_OnSubmit();"` |

- **実装の決定**：エラー → 情報の並びは、2 つのリストを順に出して作る（行ごとの並べ替えの仕組みは持たない）。項目単位の違反と共通メッセージ領域は混ぜない（`DEC-CMN-05`）。
- 直さない範囲：`Views\Shared\_Layout.cshtml`・`Scripts\touryo\common.js`（OpenTouryo の配布物）・CSS・親クラス 1・2（`MyBaseMVController`）、B層・SQL（B層のテストは流さない。ビルドで `WSServer_sample`・`WSIFType_sample` が再ビルドされるが、ソースは変えていない）、ケース2・3、ケース1 に無い画面、ケース2 の保存・削除のフォームの二重送信の防止（別の回）。
- 更新履歴：`.cs`・`.cshtml` のファイルヘッダの履歴表に 1 行足す（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（MVC の画面・コントローラ）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層の表示だけ） |
| 例外・メッセージ | 文言は変えない（`MsgNone`・`MsgRelation`・`MsgFormat`）。出し方だけ（1 件 1 行・並び） |
| 画面設計（二重送信の防止） | `return Fx_OnSubmit();`（規約） |
| セッション・セキュリティ | 変えない（`AntiForgeryToken`・`[ValidateAntiForgeryToken]` のまま。CSRF 対策は外さない） |
| 設定 | 変えない（`Web.config` は触らない） |
| 親クラス 1・2 | 触らない |

## 4. 前の回から引き継いだこと

- `OrdTfSubmitGuard` の決定のレポート「終わり 4」：送信を止めている間の確かめ方（POST を止めている間は画面の移動が終わらず、ロケータで見られない）→ `SubmitGuard.cs`（`HoldAndCountPostsAsync`・`WatchProgressDialogAsync`・`ExpectProgressDialogAsync`）で扱った。`NoWaitAfter` は Playwright 1.63.0 で非推奨（CS0612 の警告 4 件）で、`#pragma` で消していない（検出器の要確認に当たる）。Playwright を上げるときに、警告と既定の待ちの変化を見る。この回で分かったこと（2 回目の押し方・予定中の送信の置き換え・画面の外の位置）はテスト仕様 1.3 に書いた。
- `OrdTfMessages` の決定のレポート「終わり 4」の実装の選び方（重複のエラーを重複でない次の商品の選択で消す・画面の script の行の並べは `RANK[className]`）：ケース2 の編集画面の script の話で、この回は触れない。
- テスト側の実装の決定：領域の値の取り出しは文字列の配列（net48 に `System.Text.Json` が標準に無い）。`MsgRow` に正規表現を持たない（テスト仕様 1.2）。

## 5. 手順

1. 始めに、Northwind2 の件数を確かめる：受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件（`sqlcmd` は SQL 認証。値は `Web.config`）。ポート 8090 が未使用であることも確かめる。
2. 上の 3 ファイルを直す（BOM を確認）。MSBuild で `MVC_Sample.csproj` をビルドし、`aspnet_compiler` でビューを確かめる（net48 の `.cshtml` はビルドでは検証されない）。
3. E2E の全件（24 件）を、途中で止めずに流す。全件が合格すること。
4. 壊す確かめ（`TESTING.md` 4 の 3。N-2 の (2) が実装を見ていること）：形式の違反のとき 0 件の知らせを消すように 1 か所だけ壊し、N-2 が (2) で落ちることを確かめ、戻す。戻したファイルの更新時刻を今にして、全件を流し直す。
5. 終わりに、Northwind2 の件数を同じ値で確かめ、8090 が未使用であることを確かめる。
6. テストのファイル（`MVC_Sample.E2ETests\`）は変えない。直す必要があれば理由を書いて止まる。

## 6. 仮・未決

なし（仕様の決定は `DEC-CMN-11` で決まっている）。
