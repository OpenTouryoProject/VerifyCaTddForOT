# 計画：受注詳細を DEC-ORD-104・105 に合わせる・ケース 1 OrdTfDetailCatchup（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

仕様：[docs/spec/test3-testfirst-OrdTfDetailCatchup.md](../spec/test3-testfirst-OrdTfDetailCatchup.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfDetailCatchup-mvc-tests.md](../spec/test3-testfirst-OrdTfDetailCatchup-mvc-tests.md)（起こした仕様の版 NorthwindDbSampleSpec@401ef15）。

## 1. 作るもの（P層の 1 か所だけ。B層・SQL・`Shared\` は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `OrdTfController.Delete` は、削除が `ERR-CONFLICT`・出荷済の `ERR-BIZ` で止まり、最新の読み直しが `ERR-NOTFOUND` のとき、`ERR-NOTFOUND` の 1 行だけを持って一覧へ戻る（`BackWithMessage`） | 止まった理由が `ERR-CONFLICT`（B層のメッセージ `OrdTfBusiness.MsgConflict`）のときだけ、`ERR-NOTFOUND` に加えて `ERR-CONFLICT` も運ぶ（`BackWithErrors`。`Detail` の編集の保存の戻りと同じ運び方。DEC-ORD-93・105 (i)）。出荷済の `ERR-BIZ` は運ばない（DEC-ORD-105 (ii)） |
| 2 | 詳細の読み込み・削除の `ERR-NOTFOUND` で、保持したページが無くなっていたとき | 変えない。`Back` が B層の `Math.Min`（取り直した総ページ数の最終ページ）を通り、`SaveState`（Session）と hidden の `PPageNo` も最終ページになる（DEC-ORD-104）。CU-1・CU-2 は最初から通った（テスト仕様 9.2）。テストが守る |

## 2. 対象ファイル

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs`（`Delete`） | 1 の分岐を足す。ファイルヘッダの更新履歴に 1 行足す（BOM・CRLF は保つ） |
| テスト（`MVC_Sample.E2ETests\`）・`Shared\`・`_Layout.cshtml`・共通の JS・CSS・ビュー | 変えない（`.cshtml` を変えないので `aspnet_compiler` は要らない） |

- **実装の決定（作り方。人に上げない）**：止まった理由が `ERR-CONFLICT` かの判定は、B層が返すメッセージの文言（`OrdTfBusiness.MsgConflict`）で見る（`Detail` が運んだ `ERR-CONFLICT` を見分けるのと同じ。メッセージ ID は B層の非公開の定数）。出荷済のエラーは、受注が無いので運ばない（DEC-ORD-94 (ii)・95・102・105 (ii) の理由）。
- 仕様に無い振る舞いは足さない。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（アクションの戻り・TempData による PRG）、`opentouryo-exception`（`ErrorFlag` と業務エラーの扱い）、`opentouryo-comment-convention`（更新履歴）。設計事項は変えない（レイヤ分割・トランザクション・分離レベル・セッション・設定・親クラス）。

## 4. 手順

1. 始めの件数・プロセスの確かめ（`scripts/db-counts.ps1`）。
2. `Delete` を直す。MSBuild（`-nr:false`）で `MVC_Sample.csproj` を組む。
3. 足した 6 ケースを流す（CU-3 が通ること。ほかは通り続けること）。
4. テスト仕様 8 章の段 4 の後の壊す確かめ（CU-3 の「続けて」を落とす 2 つの壊し方・出荷済も運ぶ壊し方）を行い、落ちた行をテスト仕様 10 章に書き、戻したことを md5 で確かめる。
5. `MVC_Sample.E2ETests` の全件（334 件）を、クラスごと・1 回 12 件ほどに分けて流す。

## 5. 仮・未決

なし。
