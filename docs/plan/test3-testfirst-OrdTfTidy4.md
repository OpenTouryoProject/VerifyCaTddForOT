# 計画：受注管理の後の回の候補を片付ける 4（OrdTfTidy4）・B層（ケース 1・2・3 で共用）

仕様：NorthwindDbSampleSpec@24bae8c（読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy4-tests.md](../spec/test3-testfirst-OrdTfTidy4-tests.md)（承認済み。段 2 はコミット ca2668f）。
**変えるのは `Shared/Business/OrdTfBusiness.cs` だけ**。P層・SQL・生成した Dao・`app.config`・`appsettings.json`・親クラス 1・2・テスト（`Shared/WSServer_sample.Tests/`・各 `*.Tests`・`*.E2ETests`）・登録・編集の上限は変えない。使うスキル：`opentouryo-layer-b`・`opentouryo-exception`（業務例外・項目単位の違反の返し方は既存のコードに合わせる）・`opentouryo-test-layer-b`（流し方）・`opentouryo-test-e2e-web`（E2E の流し方）。

## 1. 直すもの

| # | 直す所 | 内容 | テスト |
| --- | --- | --- | --- |
| A | `ValidateSave`（重複の数え方。`seen` の初期化） | DB に残る既存の明細（`existing` から、送られた行が名乗った商品〔変更前の商品を含む〕と、削除の印の商品を引いたもの）を、`seen` の初期値に入れる。残る既存の明細と同じ商品の行を送ると、`VAL-DUP`（`MsgDuplicated`）になる | A-1（3 件）が通る。A-2〜A-6 は通ったまま |
| B | `UOC_OrdTfShipSave`（送料の検査） | 送料が `MaxMoney`（922337203685477）を超えたら、`Freight` の項目単位の数値の違反にする（DEC-ORD-103）。文言は既存の送料の文言と同じ | B-2（4 件）・B-3 が通る。B-1 は通ったまま |

## 2. A の実装の決定（作り方。人に上げない。見えるふるまいは同じ）

`ResolveOrigins` が決めた名乗り（`origins`）・削除の印（`pv.DeletedProductIDs`）・`existing` から、「保存のあとも DB に残る既存の明細の商品」を次のとおり求める。

> 残る既存の商品 = `existing` − {`origins[i]`（名乗りが認められた行。商品が同じでも変えても）} − `pv.DeletedProductIDs`

| 決めたこと | 理由 |
| --- | --- |
| 名乗られた商品（`origins` に入るもの）は、残る既存の商品に**入れない** | 商品が同じ行は、その行自身が `seen.Add` で数える（二重に数えると、読み込み時の行が重複になる＝A-3）。商品を変えた行が名乗った変更前の商品は、保存で削除される（`UOC_OrdTfSave` の手順 4-3）ので、同じ商品の新しい行は重複でない（A-4） |
| 削除の印の商品も**入れない** | 削除の印の商品は保存で消える（A-2）。残す行が同じ商品を名乗る場合は、名乗りで既に引いている（削除の印は無視される。`UOC_OrdTfSave` の `kept`） |
| 残る既存の商品を、`seen` の**初期値**にする（`existing` を `seen` に入れ、`origins` の商品と `pv.DeletedProductIDs` を `Remove` で引く） | `seen.Add` は商品マスタに有る分岐・無い分岐の 2 か所だが、どちらも同じ `seen` を使うので、初期化 1 か所で両方に効く（マスタに無い商品の新しい行は、`VAL-EXISTS` の分岐に入るので `seen.Add` に届かず、`MsgDup` は出ない。DEC-ORD-76 の `VAL-EXISTS` で止まる） |
| 登録（`existing = null`）は何もしない | 登録に既存の明細は無い |
| ほかの受注の明細は数えない | `LoadExistingProducts` が受注 ID で絞る（変えない。A-5） |
| `ResolveOrigins`・削除の印の扱い・`UOC_OrdTfSave`・`LoadExistingProducts` は変えない | 対象の仕様（DEC-ORD-49・IMP-ORD-49 は変えない） |

DB に残る既存の明細と重複する行を送った場合の `rv`：`ErrorMessages` に `MsgDuplicated`、`ErrorFields` は変えない（関連チェックは共通メッセージ領域だけ。DEC-CMN-04）。`UOC_OrdTfSave` は検証の違反で業務例外を投げ、明細の挿入に届かない（受注・明細を何も更新しない）。

## 3. B の実装の決定

| 決めたこと | 理由 |
| --- | --- |
| 上限の定数は、登録・編集と同じ `MaxMoney` を**共有する**（新しい定数を作らない） | DEC-ORD-103 は登録・編集の実装（IMP-ORD-38）と同じ値（整数 922337203685477）。同じ DB の列（`Orders.Freight`）の上限なので、定数が 1 つのほうがずれない。定数の意味（DB の範囲を超えないための実装の上限）は変わらない。コメントに DEC-ORD-103 を足す |
| 条件は「`freight < 0m` か `freight > MaxMoney`」（既存の送料の検査に足す） | 922337203685477 ちょうどは通り、超えたら（小数部があれば .0001 から）違反。違反の文言は既存の「送料は 0 以上の数値で指定してください。」のまま（DEC-ORD-56 ②）。検査は受注の取得・排他・在庫の引き落としより先（手順 1）なので、違反のとき受注・在庫は何も変わらない |
| 空の送料は 0（DEC-ORD-01）のまま | 変えない |

## 4. 手順（段 3・4）

1. 上の A・B を `OrdTfBusiness.cs` に書く（UOC の範囲の中。既存のコメントの書き方に合わせる。更新履歴の表は無い〔既存のファイルに合わせる〕）。
2. B層のテストを net10・net48 の両方で組み、新しい 15 件が通ることを確かめる。
3. 全件（段 4）：
   - B層のテスト：net10（MVC_Sample_Core.Tests）と net48（MVC_Sample.Tests。MSBuild で組んで `dotnet test --no-build`）の両方で全件。`Name~<メソッド名の前半>_` で分け、合計が `--list-tests` と一致すること。
   - E2E：`OrdTfEditScreenTests`・`OrdTfShipScreenTests` を、ケース 1（MVC_Sample.E2ETests）・ケース 2（MVC_Sample_Core.E2ETests）・ケース 3（WebForms_Sample.E2ETests）で、1 クラスずつ別のコマンドで。大きいクラスは 1 回 2 分ほどに `--filter` で分け、合計が `--list-tests` と一致すること。ケース 3 の `OrdTfEditScreenTests` の保存のケース（32 件）は、16 件ずつ 2 回。B層を直したので、E2E の前に各 Web を組み直す（net48 は MSBuild）。
   - 起動の前に、外の E2E・外のリポジトリの組み立て・同じテストのプロセスが無いこと、メモリの空き 2 GB 以上を、起動と別のコマンドで確かめる。件数は前後で `scripts/db-counts.ps1`。
4. E2E の揺れ（1 回目で落ちて流し直したら通ったもの・温めのやり直し・`TimeoutException`）と、流しごとの外の E2E との重なりの確かめの結果を、段 4 の記録（テスト仕様 12 章）に書く。

## 5. 範囲外（直さずに決定のレポートに書く）

- 登録・編集の送料・単価の上限の仕様化（`DEC-ORD-38` は定めないまま）。
- マスタに無い商品の新しい行が、重複でもあるときに `MsgDup` を並べて出すか（期待にしない。今の作りは出さない）。
