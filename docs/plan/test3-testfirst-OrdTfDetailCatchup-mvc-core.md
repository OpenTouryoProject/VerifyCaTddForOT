# 計画：受注詳細を DEC-ORD-104・105 に合わせる・ケース 2 OrdTfDetailCatchup（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：[docs/spec/test3-testfirst-OrdTfDetailCatchup.md](../spec/test3-testfirst-OrdTfDetailCatchup.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfDetailCatchup-mvc-core-tests.md](../spec/test3-testfirst-OrdTfDetailCatchup-mvc-core-tests.md)（起こした仕様の版 NorthwindDbSampleSpec@401ef15）。ケース 1・3 の計画：[mvc](./test3-testfirst-OrdTfDetailCatchup-mvc.md)・[webforms](./test3-testfirst-OrdTfDetailCatchup-webforms.md)。

## 1. 作るもの（P層の 1 か所だけ。B層・SQL・`Shared\` は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `OrdTfController.Delete` は、削除が `ERR-CONFLICT`・出荷済の `ERR-BIZ` で止まり、最新の読み直しが `ERR-NOTFOUND` のとき、`ERR-NOTFOUND` の 1 行だけを TempData に持たせて一覧へ戻る（`BackWithMessage`） | 止まった理由が `ERR-CONFLICT`（B層のメッセージ `OrdTfBusiness.MsgConflict`）のときだけ、`ERR-NOTFOUND` に加えて `ERR-CONFLICT` の行も TempData（`PushMessage(TempMessage, …)`）に足して一覧へ戻る。`Detail` が運ばれた `ERR-CONFLICT` を一覧へ移すのと同じ運び方（DEC-ORD-93・105 (i)）。出荷済の `ERR-BIZ` は運ばない（DEC-ORD-105 (ii)） |
| 2 | 詳細の読み込み・削除の `ERR-NOTFOUND` で、保持したページが無くなっていたとき | 変えない。`Back` が B層の最終ページを通り、`ExecuteSearch` と `SaveState` が hidden の `PPageNo` と Session の一覧状態を最終ページにする（DEC-ORD-104）。CU-1・CU-2 は段 2 から通った。テストが守る |

## 2. 対象ファイル

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`（`Delete`） | 1 の分岐を足す。ファイルヘッダの更新履歴に 1 行足す（BOM・CRLF は保つ） |
| テスト・`Shared\`・ビュー・`_Layout.cshtml`・共通の JS・CSS・`appsettings.json` | 変えない（`.cshtml` を変えないので、ビューの確かめは要らない） |

- **実装の決定（作り方。人に上げない）**：止まった理由が `ERR-CONFLICT` かの判定は、B層が返すメッセージの文言（`OrdTfBusiness.MsgConflict`）で見る（`Detail` と同じ）。出荷済のエラーは受注が無いので運ばない。仕様に無い振る舞いは足さない。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（アクション・TempData による PRG）、`opentouryo-exception`、`opentouryo-comment-convention`（更新履歴）。設計事項は変えない。

## 4. 手順

1. 始めの件数・プロセスの確かめ。
2. `Delete` を直す（`dotnet run` が起動のたびに組み直す）。
3. 足した 6 ケースを流す（CU-3 が通ること）。
4. テスト仕様 8 章の段 4 の後の壊す確かめを行い、落ちた行をテスト仕様 10 章に書き、戻したことを md5 で確かめる（組み直しで古い出力が残らないことも確かめる）。
5. `MVC_Sample.E2ETests`（ケース 2）の全件（330 件）を、クラスごと・1 回 12 件ほどに分けて流す。

## 5. 仮・未決

なし。
