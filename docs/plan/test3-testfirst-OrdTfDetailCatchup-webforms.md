# 計画：受注詳細を DEC-ORD-104・105 に合わせる・ケース 3 OrdTfDetailCatchup（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfDetailCatchup.md](../spec/test3-testfirst-OrdTfDetailCatchup.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfDetailCatchup-webforms-tests.md](../spec/test3-testfirst-OrdTfDetailCatchup-webforms-tests.md)（起こした仕様の版 NorthwindDbSampleSpec@401ef15）。ケース 1 の計画：[test3-testfirst-OrdTfDetailCatchup-mvc.md](./test3-testfirst-OrdTfDetailCatchup-mvc.md)。

## 1. 作るもの（P層の 1 か所だけ。B層・SQL・`Shared\` は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `OrdTfDetail.aspx.cs` の `UOC_YesNoDialog_Yes_Click` は、削除が `ERR-CONFLICT`・出荷済の `ERR-BIZ` で止まり、最新の読み直しが `ERR-NOTFOUND` のとき、`ERR-NOTFOUND` の 1 行だけを Session に持たせて一覧へ戻る（`PutMessage`） | 止まった理由が `ERR-CONFLICT`（B層のメッセージ `OrdTfBusiness.MsgConflict`）のときだけ、`ERR-NOTFOUND` に加えて `ERR-CONFLICT` も運ぶ（`OrdTfListState.PutMessages`。詳細の読み込み〔`UOC_FormInit`〕が編集の保存の戻りで運ぶのと同じ形。DEC-ORD-93・105 (i)）。出荷済の `ERR-BIZ` は運ばない（DEC-ORD-105 (ii)） |
| 2 | 詳細の読み込み・削除の `ERR-NOTFOUND` で、保持したページが無くなっていたとき | 変えない。一覧の復帰（`UOC_FormInit` の `?back=1`）が B層の最終ページを通り、`ExecuteSearch` → `RetainPage` が ViewState の `PPageNo` と Session の一覧状態を最終ページにする（DEC-ORD-104）。CU-1・CU-2 は段 2 から通った。テストが守る |

## 2. 対象ファイル

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfDetail.aspx.cs`（`UOC_YesNoDialog_Yes_Click`） | 1 の分岐を足す。ファイルヘッダの更新履歴に 1 行足す（BOM・CRLF は保つ） |
| テスト・`Shared\`・`.aspx`・マスタ ページ・共通の JS・CSS・Web.config | 変えない（`.aspx` を変えないので `aspnet_compiler` は要らない） |

- **実装の決定（作り方。人に上げない）**：止まった理由が `ERR-CONFLICT` かの判定は、B層が返すメッセージの文言（`OrdTfBusiness.MsgConflict`）で見る（詳細の読み込みが、運ばれた `ERR-CONFLICT` を見分けるのと同じ）。出荷済のエラーは受注が無いので運ばない。仕様に無い振る舞いは足さない。

## 3. 使用スキル

`opentouryo-layer-p-webforms-event`（確認ダイアログの「はい」の後処理）、`opentouryo-webforms-dialog`、`opentouryo-exception`、`opentouryo-comment-convention`（更新履歴）。設計事項は変えない。

## 4. 手順

1. 始めの件数・プロセスの確かめ。
2. `UOC_YesNoDialog_Yes_Click` を直す。MSBuild（`-nr:false`）で `WebForms_Sample.csproj` を組む。
3. 足した 6 ケースを流す（CU-3 が通ること）。
4. テスト仕様 8 章の段 4 の後の壊す確かめを行い、落ちた行をテスト仕様 10 章に書き、戻したことを md5 で確かめる。
5. `WebForms_Sample.E2ETests` の全件（338 件）を、クラスごと・1 回 12 件ほどに分けて流す。

## 5. 仮・未決

なし。
