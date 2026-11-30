# 計画：受注管理のメッセージの重なり OrdTfMessages（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

テスト仕様：[test3-testfirst-OrdTfMessages-mvc-core-tests.md](../spec/test3-testfirst-OrdTfMessages-mvc-core-tests.md)（NorthwindDbSampleSpec@3c81084。決定は DEC-CMN-10・DEC-ORD-84、規約 `cmn-framework.md`「画面共通」）
Red のコミット：47e7c12。範囲：新しい画面は作らず、作成済みの `SC-ORD-01`〜`05` の共通メッセージ領域（`#messageArea`・`#shipMessage`）を、同時に当たるメッセージをすべて出す形（1 件 1 行・行ごとの class・エラー → 警告 → 情報）に直す。前の回の計画：[test3-testfirst-OrdTfRevise-mvc-core.md](./test3-testfirst-OrdTfRevise-mvc-core.md)

## 使うスキル
`opentouryo-app-design`（設計事項）・`opentouryo-layer-p-mvc`（コントローラ・ビュー）・`opentouryo-comment-convention`（新しいソースのヘッダ）・`opentouryo-test-e2e-web`（確かめ）。B層・D層は変えない。

## 設計事項（`opentouryo-app-design`）
| 設計事項 | 決め |
| --- | --- |
| レイヤ分割 | 変えない。直すのは P層（コントローラ・ビュー・ビュー モデル・画面の script）だけ。B層（`OrdTfBusiness`）・SQL・D層は変えない（メッセージの重なりは P層の出し方で決まる。B層のテストは流さない） |
| 領域の形（テスト仕様 1.1） | 領域は常にある要素で、直下の子要素 1 つが 1 件のメッセージ。種類は行の class（`text-danger`・`text-warning`・`text-info`）。領域自身は class を持たない。描く部分は `Views\OrdTf\_OrdTfMessages.cshtml`（部分ビュー。領域の id を `ViewData["AreaId"]` で受ける）に共通化する。並べ替え（エラー → 警告 → 情報。同じ種類の中は入力順）と、同じ文言の重複の除去は部分ビューで行う。`_Layout.cshtml` など共通の部分は直さない |
| メッセージの持ち方 | 新しい型 `OrdTfMessageRow`（種類の class `Css`〔`text-danger`・`text-warning`・`text-info`〕と文言 `Text`、並べ替え用の順位 `Rank`〔エラー 0・警告 1・情報 2。読み取り専用〕。`Models\ViewModels\OrdTfMessageRow.cs`）。ビュー モデル（一覧・詳細・編集・出荷）の `Message`・`MessageIsError` を `Messages`（`List<OrdTfMessageRow>`）に置き換える。リダイレクトをまたぐメッセージ（`TempData`）は、画面ごとのキー（一覧・詳細・編集）に **行の一覧の JSON** を入れる（`PushMessage` で足し、`PopMessages` で読む。同じキーに複数を足せる） |
| 一覧の重なり（DEC-CMN-10・DEC-ORD-22・28・55） | `ShowList` は、0 件なら「該当するデータがありません。」の情報の行を足す（前の `Message == null` の条件を外す）。`ShowError`（関連チェック）はエラーの行を足す。検証エラーの再描画では、直前の一覧を取り直して `ShowList` するので、直前が 0 件なら両方出る（エラー → 情報）。`Back` は `TempData` の行（削除の完了・出荷の完了・ERR-NOTFOUND）を足してから再検索するので、再検索が 0 件なら両方出る |
| 詳細の重なり（DEC-ORD-35・55・73・78・81・82） | ビュー `Detail.cshtml` が、サーバの行（`TempData`・削除の失敗のエラー）に、商品マスタに無い明細があれば警告の行（`DEC-ORD-73`。前の「ほかのメッセージを優先する」を外す）を足して部分ビューへ渡す。保存の完了・出荷の完了・出荷済のエラー（編集の入口・削除）・ERR-CONFLICT が重なっても、警告は出る |
| 編集の重なり（DEC-ORD-44・73・82・84・DEC-CMN-04） | サーバの行：ERR-CONFLICT の再表示（`TempData`）と、保存の失敗（`rv.ErrorMessages` を **1 件 1 行**。前の `string.Join(" ", …)` をやめる）。画面の script：行を `data-key` で持ち、`putRow(key, text, class)`・`dropRow(key)` で**その行だけ**を足し引きする（サーバの行は消さない）。警告は在庫超過（key `stock`）と商品マスタに無い明細（key `missing`）を**独立に**判定する（前の「在庫超過を優先」をやめる）。読み込み時（初期表示・ERR-CONFLICT の再表示・保存の失敗の再描画）にも、サーバのメッセージの有無によらず判定する。足したあとは、種類の順（エラー → 警告 → 情報）に並べ直す |
| script のエラー（DEC-ORD-84） | 商品の重複のエラーは key `dup` のエラーの行にし、警告を消さない（エラー → 警告の順に並ぶ）。エラーを消す時機は定めない：次の商品の選択（重複でないとき）の始まりで消す（今までは次のメッセージの設定まで残っていたのと同じ程度） |
| 出荷ダイアログ | `Ship.cshtml` の `#shipMessage` を部分ビューで描く。重なる組は仕様から出ない（`DEC-ORD-79` は定めない＝警告は出さない）ので、ERR-CONFLICT・ERR-BIZ・在庫不足の 1 件をエラーの行にするだけ |
| 帳票 | `Report.cshtml` の `#messageArea` を部分ビュー（行 0 件）で描く。常に空 |
| トランザクション・データアクセス | 変えない |
| 認証・CSRF・設定・メッセージの文言 | 変えない（文言は仕様のまま。`DEC-CMN-01`） |

## 実装の決定（振る舞いは変えない）
- 領域の行を描く部分を `Views\OrdTf\_OrdTfMessages.cshtml` に共通化する（`Views\OrdTf\` の中。`_Layout.cshtml` は直さない）。画面の script の行の足し引きは `Edit.cshtml` の script の中だけ（共通の JS・CSS は直さない）。
- 部分ビューは、行の並べ替えを入力順を保つ安定な並べ替え（`OrderBy`）で行う。画面の script も同じ順（エラー 0・警告 1・情報 2。同じ順位は追加順）に並べ直す。
- 前の回から引き継ぐ実装の選び方（`docs/spec/test3-testfirst-OrdTfRevise-mvc-core-decisions.md` 終わり 6）の扱い：
  - **警告の優先（在庫超過 → 商品マスタに無い。DEC-ORD-82 (c) の範囲）**：この回の規約（同時に当たるメッセージをすべて出す）で置き換わる。上の「編集の重なり」と `Detail.cshtml` の「ほかのメッセージを優先する」をやめる。
  - **`FillLines` の `markDiscontinued` を商品マスタに無い行の表示名にも流用していること（名前と意味が少しずれる）**：B層の話で、この回は B層を変えないので**触れない**。
  - **`ToSlashDate`・`ParsePageNo` をコントローラの private static にしたこと**：この回は日付・ページ番号の扱いを変えないので**触れない**（ほかの画面で同じ扱いが要るときの重複は、そのときの回で扱う）。
- 環境：SQL Server はコンテナ。`sqlcmd` は SQL 認証（`appsettings.json` の接続文字列）で、始めと終わりの件数を確かめる。
- 未コミットの作業を長く残さない：段 4 の承認の後は、すぐにコミットする（司令役）。

## 対象ファイル
- 新規：`MVC_Sample_Core\MVC_Sample\Models\ViewModels\OrdTfMessageRow.cs`、`MVC_Sample_Core\MVC_Sample\Views\OrdTf\_OrdTfMessages.cshtml`（UTF-8 BOM）
- 変更：`Controllers\OrdTfController.cs`（`ShowList`・`ShowError`・`Back`・`Detail`・`Delete`・`Edit`・`Save`・`EditStart`・`ShipSave`・`ShipCancel`・`ShipDone`・`ShipNotFound`・`BackWithMessage`・`PushMessage`・`PopMessages`）、`Models\ViewModels\OrdTfViewModel.cs`・`OrdTfDetailViewModel.cs`・`OrdTfEditViewModel.cs`・`OrdTfShipViewModel.cs`（`Messages`）、`Views\OrdTf\Index.cshtml`・`Detail.cshtml`・`Edit.cshtml`（script の `putRow`・`dropRow`・`refreshWarning`）・`Ship.cshtml`・`Report.cshtml`（部分ビュー）
- 変えない：テストのファイル（`MVC_Sample_Core\MVC_Sample.E2ETests\`・`MVC_Sample.Tests\`・`Shared\WSServer_sample.Tests\`）、B層・SQL（`Shared\`）、親クラス 1・2、`_Layout.cshtml`・共通の JS・CSS、構成ファイル

## 手順
1. 部分ビューとビュー モデルを足し、コントローラ・各ビューを直してビルドする（Core の `.cshtml` は `dotnet build` でコンパイルされる）。
2. E2E（net10.0）を全件流し、すべて合格すること。始めと終わりに件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）を確かめる。
3. 段 2 の 5.1 の、最初から通った 5 件を、Green の実装に対して 1 か所ずつ壊して落ちることを確かめ直す（下の記録）。
4. B層は変えないので、B層のテストは流さない（変えたときだけ net10.0 → net48 の順に全件）。

## 段 4 の確かめの記録
- E2E（net10.0）全件：合計 216・合格 216・失敗 0（Red では 67 件が失敗していた）。始めと終わりの件数は、受注 830・明細 2155・顧客 91・商品 77・既存の商品の在庫の合計 3119・未出荷 21 で同じ。B層・SQL は変えていないので、B層のテストは流していない。テストのファイルは 47e7c12 のまま。
- 段 2 の 5.1 の、最初から通った 5 件を、Green の実装（`Views\OrdTf\Edit.cshtml` の `refreshWarning`）を 1 か所ずつ壊して確かめ直した（壊したあとは戻し、5 件が合格することを確かめた）。

| 壊した箇所 | 落ちたケース | 落ち方の例 |
| --- | --- | --- |
| `var missing = rows().some(isMissingRow);` を `var missing = true;`（商品マスタに無い明細の警告を常に出す） | `商品選択_単価と在庫と金額が反映される`・`商品選択_在庫がNULLの商品は在庫を空にする` | `種類 Warning の行がある：[(text-warning) 商品マスタに無い商品の明細があります。]` |
| 同上 | `編集_商品マスタに無い明細の行を削除して保存できる`・`編集_商品マスタに無い明細の行を存在する商品に付け替えて保存できる` | `行の数が違う（期待 0：／実際 1：[(text-warning) 商品マスタに無い商品の明細があります。]）領域の文字：商品マスタに無い商品の明細があります。` |
| `return stock !== '' && n !== null && n > Number(stock);` を `return n !== null && n > Number(stock);`（在庫が空の行を超える行に数える） | `在庫超過_在庫が空の行は超える行に数えない` | `行の数が違う（期待 0：／実際 1：[(text-warning) 在庫数を超えています。]）領域の文字：在庫数を超えています。` |
