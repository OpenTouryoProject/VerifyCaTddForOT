# 計画：受注詳細（登録・編集）の 17 回目の申し送りの片付け・ケース 2 OrdTfEditFollowup（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

仕様：[docs/spec/test3-testfirst-OrdTfEditFollowup.md](../spec/test3-testfirst-OrdTfEditFollowup.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfEditFollowup-mvc-core-tests.md](../spec/test3-testfirst-OrdTfEditFollowup-mvc-core-tests.md)（NorthwindDbSampleSpec@80dbe49。段 2 承認済み・コミット 139e48a）、決定のレポート：[decisions](../spec/test3-testfirst-OrdTfEditFollowup-decisions.md)（決定 1・2）。
**ケース 1 の作り**（`MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` の `Edit`〔391〜406 行〕・`ReadEditForm`、`Views\OrdTf\Edit.cshtml`、`Models\ViewModels\OrdTfEditViewModel.cs`。49ad56e・b2fca31）と**見比べて**決めた（コピーでなく、ケース 2 の作りの違い〔Core の `TempData` は JSON・`async`・`PopMessages`〕に合わせた）。

## 1. 作るもの（P層のコントローラ・ビュー・ビュー モデルだけ。B層・SQL・`Shared\` は変えない）

| # | 今（HEAD） | 作る | ケース |
| --- | --- | --- | --- |
| 1 | `Edit.cshtml` の明細の列見出しは「単価」「割引率」（＊なし。227・228 行） | 「単価＊」「割引率＊」（DEC-ORD-88） | MC-1 |
| 2 | `Save` の `ERR-CONFLICT` は `TempEditMessage` に積んで編集へ戻すだけ。`Edit` は出荷済なら `TempEditMessage` を**取り出す前に**詳細へ戻り、出荷済の 1 行だけを引き渡す（`ERR-CONFLICT` が出ない。取り出されない行が残り、次に開いた画面に出うる） | `Edit` で、**先に** `TempEditMessage` を取り出す（`carried`）。出荷済なら、`carried` の各行と出荷済の行を `TempDetailMessage` に積んで詳細へ戻す（2 行。DEC-ORD-87）。出荷済でなければ `carried` を編集の画面へ引き継ぐ（今の出方のまま）。**取り出した後なので、古い `ERR-CONFLICT` は次の画面に残らない** | MC-2・MC-3 |
| 3 | 検証エラーの描き直しの商品の選択肢は初期化の選択肢（廃番を含まない）。廃番にされた商品の選択が消える | 保存の送信時に、選択中の商品の文言を `line_selName`（hidden）に入れて送り（`submit` の script）、`ReadEditForm` が `OrdTfEditRow.SelName` に読み、ビューの `ProductOptionsFor` が、その行の選択（`ProductID`）が選択肢に無いとき、その行の選択肢にだけ `SelName` の文言で足す（DEC-ORD-89）。`snapshot()` の比較から `line_selName` を除く | MC-4・MC-5・MC-6 |
| 4 | `btnCancel` の変更の判定は `snapshot() !== initial` だけ。入力途中の日付だけでは確認なしで捨てる | ケース 1（49ad56e）と同じ形：`badDateFields()`（`validity.badInput` が true の `OrderDate`・`RequiredDate` の id の配列）を足し、判定を `(snapshot() !== initial \|\| bad.length > 0) && !window.confirm(MSG_CANCEL)` にする。取り消したら `bad` の各欄の `#<欄>Error` に `MSG_DATE`（保存を止めたときと同じ文言）を入れて戻る（決定 2） | MF-1〜MF-4 |
| 5 | 明細 0 件の編集：`BuildEditModel` が空行を 1 行足す（763 行） | **変えない**（段 2 で最初から通った。DEC-ORD-90 に合っている） | MC-7 |

## 2. 対象ファイル

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Views\OrdTf\Edit.cshtml` | 列見出し 2 つの＊（1）。`ProductOptionsFor` に選択中の商品の足し（3）。明細の行の雛形と各行に `<input type="hidden" name="line_selName" value="" />`（3）。`snapshot()` から `line_selName` を除く（3）。`submit` のハンドラの先頭で `line_selName` に選択中の商品の文言を入れる（3）。`btnCancel`（4）。ファイルヘッダの更新履歴に 1 行。**UTF-8 BOM 付きのまま** |
| `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs` | `Edit`：`TempEditMessage` を先に取り出し、出荷済なら詳細へ 2 行を積む（2）。`ReadEditForm`：`r.SelName = at("line_selName", i)`（3）。ファイルヘッダの更新履歴に 1 行。UTF-8 BOM 付きのまま |
| `MVC_Sample_Core\MVC_Sample\Models\ViewModels\OrdTfEditViewModel.cs` | `OrdTfEditRow` に `SelName` を足す（3）。UTF-8 BOM 付きのまま |
| テスト（`MVC_Sample.E2ETests\`）・B層・SQL・`Shared\`・`_Layout.cshtml`・共通の JS・CSS・設定（`appsettings.json`）・親クラス 1・2 | **変えない** |

## 3. 実装の決定（作り方。人に上げない）

- **ケース 1 との違い**：Core の保存は PRG で、`ERR-CONFLICT` は `TempEditMessage` に積んで `Edit` へ戻す（`Save` の 604 行）。ケース 1 の `Edit` は先に `PopRows` で取り出してから分岐するので、Core も同じ順にする（テスト仕様 2.2 の「ケース 1 の作りとの違い」）。Core の `PopMessages` は `TempData[key]` を読んで JSON を戻す（`TempData` は読むと消える）。出荷済でない場合は、`carried` を編集の画面の `model.Messages` へ引き継ぐ（今の `model.Messages.AddRange(PopMessages(TempEditMessage))` と同じ結果）。
- **`ERR-CONFLICT` と出荷済の行は、同じ `TempDetailMessage` に積み、詳細が 1 回取り出す**（`Detail` の `PopMessages(TempDetailMessage)`）。順は問わない（テストは並びを問わない）。`carried` の次に出荷済の行を積む。
- **商品の選択を残す仕組み（3）は、ケース 1 と同じ**（`line_selName` の hidden・`SelName`・選択肢の足し）。廃番にされた商品の文言は、送信時に画面が持っている選択肢の文言を使う（B層に問い合わせない）。ビューの `ProductOptionsFor` は、ケース 1 の `ProductOptionsFor`（ビュー モデル側のメソッド）と同じ条件で、Core ではビューの局所関数のまま直す。
- **入力途中の判定は `validity.badInput`**（ケース 1 と同じ。キャンセルでは 5 桁の年は値が空でないので、値の比較で変更ありになる）。確認は `window.confirm` のまま・文言は `MSG_CANCEL`。**送信しない**ので `Fx_OnSubmit` は呼ばない。
- `Edit.cshtml` は UTF-8 BOM 付きのまま（書き直すたびに確認）。

## 4. 確かめ

- `MVC_Sample_Core\MVC_Sample` を `dotnet build` する（Core のビューはビルドでコンパイルされる）。
- E2E は全件をテストのクラスで分けて流す（`OrdTfEditScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`・`OrdTfScreenTests`・`OrdTfShipScreenTests`）。trx を付ける。流しの前後に `scripts/db-counts.ps1`。B層・`Shared\` は変えないので、B層は流さない（変えたら net10.0 → net48 の順に全件）。
- **段 4 の後に、テスト仕様 11.5 の MC-2 の最後の確かめ**（次に開いた登録画面の `#messageArea` が空）が効くことを確かめる：`Save` が `TempEditMessage` にも積んだままにする（`Edit` の出荷済の分岐で `carried` を取り出さず、`TempEditMessage` を残す）壊し方で、MC-2 の最後の確かめで落ちることを見る。戻した後は更新時刻を今にして流し直す。
