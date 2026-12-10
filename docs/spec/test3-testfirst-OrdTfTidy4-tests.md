# テスト仕様：受注管理の後の回の候補を片付ける 4（OrdTfTidy4）・B層（ケース 1・2・3 で共用）

起こした仕様の版：NorthwindDbSampleSpec@24bae8c（ブランチ proxy/ord-management。決定記録 `LLD/Decisions` を含む。B の決定 DEC-ORD-103 を含む版。前の版 dbe6e9b〔段 1 の初版〕から 24bae8c までの差分は DEC-ORD-103 の追加と `LLD/Decisions.md` の件数だけ）。規約：[cmn-framework.md](./cmn-framework.md)「データベース」。
対象の仕様：[OrdTfTidy4](./test3-testfirst-OrdTfTidy4.md)（A：編集の保存の明細の重複〔`VAL-DUP`・`OD-T1`〕で、DB に残る既存の明細も数える。B：出荷の確定の送料の上限）。
あわせて読んだもの：決定記録 `DEC-ORD-38`・`DEC-ORD-49`・`DEC-ORD-56`・`DEC-ORD-103`・`DEC-CMN-07`（`LLD/Decisions/Orders.md`・`Common.md`）、実装の記録 IMP-ORD-38・49・56（`LLD/ImplementationNotes/Orders.md`）、`EV-ORD-308` の検証内容（`VAL-DUP`＝「明細入力表に同一商品の行が 2 行以上ないこと」）、`Shared/Business/OrdTfBusiness.cs`（`ValidateSave`・`ResolveOrigins`・`LoadExistingProducts`・`UOC_OrdTfSave`・`UOC_OrdTfShipSave`）、B層のテスト（`OrdTfBusinessTests.cs` の `OrdTfSave_商品の重複`・`OrdTfSave_編集で…`・`OrdTfShipSave_送料の不正` など。ヘルパー `NewCtx`・`NewEditOrder`・`SaveEdit`・`Same`・`NewLine`・`NewShipCtx`・`NewShipOrder`・`ShipSave`・`Snap`・`AssertShipViolation`）。
写し元（形）：`OrdTfSave_編集で削除した行の商品を別の行に付け替える`（A の通る形）、`OrdTfShipSave_送料の不正`・`OrdTfShipSave_送料0は通る`・`OrdTfShipSave_出荷済の更新でも検証する`（B の形。DEC-ORD-103）。**写したものは 2.2・3 節の表で 1 件ずつ突き合わせた**。

## 0. 進め方の前提

- **作るのは B層のテスト（`Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs`）のケースの追加だけ**。段 1 はこの文書だけを書き、テストは書かない。画面（P層）・SQL・生成した Dao は変えない。E2E のケースは足さない（A・B とも画面の振る舞いは変わらない。段 4 で `OrdTfEditScreenTests`・`OrdTfShipScreenTests` を流して壊れていないことを確かめる）。
- B層は 3 つのケースで共用なので、B層のテストは net48（MVC_Sample.Tests）と net10（MVC_Sample_Core.Tests）の両方で流す。
- **件数**：テストを流す前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。**段 1 は流さない**（この文書を書いた時点の値は始めの値と同じ：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。2026-12-10 に確かめた）。流したあとに在庫の合計・未出荷の件数が始めと違えば、止まって報告する。
- テストのデータは、テストが自分で作る受注・明細・商品・顧客・配送業者だけを書き換える・消す（`TestData` が後片付けする）。接続先は RowVersion 付きの `Northwind2`。**環境の事故で残ったデータは、自分で消さずに止まって報告する**。
- **設定の実物を根拠にするケースは無い**（A・B ともアプリの設定に依らない B層の検証）。
- 今の作りの確かめ（`OrdTfBusiness.cs` の実物を読んだ。**動かしては確かめていない**＝段 2 で確かめる）：
  - A：`ValidateSave` の `seen` は、画面が送る行だけを数える。削除の印（`DeletedProductIDs`）の商品は、残す行がある（名乗りが同じ商品）ときだけ無視され、無ければ `UOC_OrdTfSave` が削除してから挿入する。**送られなかった既存の明細は DB に残る**。そのため、DB に残る既存の明細（送られた行が名乗らず、削除の印も無い）と同じ商品の行を新しい行として送ると、`VAL-DUP` を通り、`InsertDetail` が主キー（受注 ID・商品 ID）に当たって失敗する見込み。
  - B：`UOC_OrdTfShipSave` は送料を「0 以上の数値」だけで検査する（`freight < 0m`）。`ValidateSave`（登録・編集）は `freight > MaxMoney`（922337203685477）も数値の違反にする。上限を超える値は、受注の更新（`S3_Update`）で DB に当たって失敗する見込み。

## 1. 仕様の決定（B：出荷の確定の送料の上限）― 決まった（DEC-ORD-103。1b。決めた者：代行）

**DEC-ORD-103（NorthwindDbSampleSpec@24bae8c の `LLD/Decisions/Orders.md`。2026-12-10。本文を読んだ）**：出荷の確定の送料が **922337203685477 を超えたら、送料の項目単位（`Freight`）の数値の違反（`VAL-NUMERIC`）にし、受注・在庫を何も変えない。922337203685477 ちょうどは通る**。文言は定めない（`DEC-ORD-56` ②）。`DEC-ORD-56` ③のうち出荷の確定の送料の上限だけを上書きする（桁は定めないのまま）。登録・編集の上限（`DEC-ORD-38`）は定めないのまま。

- 決まらなかった選択肢（1 行）：1a（`money` の型の上限 922337203685477.5807 を超えたら違反）・2（定めない。DB の失敗で終わってよい）・3（定めないまま実装だけ揃える）。
- 期待にする値は、決定のとおり整数 922337203685477 を境にする。小数部があれば 922337203685477.0001 から違反（922337203685477.5 は違反）。
- 範囲は出荷の確定だけ。登録・編集の上限は期待にしない。

### 1.1 ケース（B）

根拠は `DEC-ORD-103`・`VAL-NUMERIC`・`EV-ORD-402`。ヘルパーは `NewShipCtx`・`NewShipOrder`・`ShipSave`・`Snap`・`AssertShipViolation`・`AssertUntouched`（既存）。**違反の文言は期待にしない**（`DEC-ORD-56` ②。`ErrorFieldMessages[0]` が空でないことだけ、`OrdTfShipSave_出荷日が空` と同じ形で見てよい）。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| B-1 `OrdTfShipSave_送料が上限ちょうどは通る` | DEC-ORD-103, VAL-NUMERIC, EV-ORD-402 | 未出荷の受注（`NewShipOrder(c, false)`。明細は P1 数量 3・P2 数量 2、在庫 P1 10・P2 7） | 有効な入力 V で `FreightText = "922337203685477"` | `ErrorFlag = false`。受注の送料 = 922337203685477、出荷日 = 入力の出荷日、配送業者 = 入力、在庫は引き落とされる（P1 7・P2 5） |
| B-2 `OrdTfShipSave_送料が上限を超えると違反`（`[TestCase("922337203685477.5", false)]`・`[TestCase("922337203685478", false)]`・`[TestCase("922337203685478", true)]`・`[TestCase("1000000000000000000", false)]`。第 2 引数＝出荷済の受注か） | DEC-ORD-103, VAL-NUMERIC, EV-ORD-402 | 未出荷または出荷済（`NewShipOrder(c, shipped)`）の受注。在庫 P1 7・P2 5（`NewShipCtx(7, 5)`）。呼ぶ前に `Snap(o, c.P1, c.P2)` | 有効な入力 V で `FreightText = <値>`。**出荷済のときは `ShipUpdateInput`（写し元 `OrdTfShipSave_出荷済の更新でも検証する` の入力。`DisplayedShipped = true`・出荷日 2199/03/12・送料 20.00）で、送料だけを値に替える** | `ErrorFlag = true`、`ErrorFields = {Freight}`（`AssertShipViolation`）。**受注（出荷日・配送業者・送料・行バージョン）・在庫・商品の行バージョンが呼ぶ前と同じ**（`AssertUntouched`）。システム エラー（DB の例外）で終わらない |
| B-3 `OrdTfShipSave_送料の上限超えと出荷日の不正はまとめて返す` | DEC-ORD-103, VAL-NUMERIC, VAL-DATE, EV-ORD-402, 共通仕様 6 節（全項目をまとめて検証） | 未出荷の受注。`Snap` | `ShippedDateText = "abc"`・`FreightText = "922337203685478"` | `ErrorFlag = true`、`ErrorFields = {ShippedDate, Freight}`。何も変わらない |

- 値の根拠：`DEC-ORD-103`（922337203685477 ちょうどは通り、超えたら違反）。922337203685477.5 は「超えた」の端（整数部が同じで小数部がある。DB の `money` は 922337203685477.5807 まで入るが、決定が違反にする）。922337203685478・1000000000000000000 は DB の範囲も超える。実装の定数は期待の根拠にしない。
- **段 2 の見込み（確かめていない。段 2 で実測し、落ち方の例をそのまま記録する）**：
  - B-1：**最初から通る見込み**（今の作りは上限を見ず、922337203685477 は DB の `money` に入る）。壊す確かめ：`UOC_OrdTfShipSave` の送料の検査に、上限の端をずらした検査（例：`freight >= 922337203685477m` を違反にする）を一時的に足すと、B-1 が落ちること（`ErrorFlag` が true）を記録する。戻した後に更新時刻を今にして流し直す。
  - B-2：922337203685478・1000000000000000000 は、今の作りでは受注の更新で DB のあふれの例外になり、`Freight` の違反でなく例外（システム エラー）で落ちる見込み。**922337203685477.5 は DB に入る（今の作りは通る）ので、例外でなく `ErrorFlag = false` で落ちる見込み**（落ち方が違うので別々に記録する。そのとき受注が更新されている。後片付けはテストの `TearDown`）。
  - B-3：922337203685478 は検証の対象外のため、出荷日の違反だけ返り `ErrorFields = {ShippedDate}` で落ちる見込み（`Freight` が足りない。検証が先なので DB の例外にはならない）。
- 実装（段 3）：`UOC_OrdTfShipSave` の送料の検査に、`freight > 922337203685477` を数値の違反として足す（登録・編集の `MaxMoney` と同じ値。定数の共有は計画で決める。文言は登録・編集の送料と揃える）。

## 2. A：編集の保存の明細の重複で、DB に残る既存の明細も数える

### 2.1 ケース

根拠は `EV-ORD-308`（検証内容の `VAL-DUP`＝「同一商品の行が 2 行以上ないこと」）、`OD-T1`、`DEC-ORD-49`（定めないのは行の扱いだけで、どの扱いでも `OD-T1` の重複の検証を、画面が送る読み込み時の商品 ID を信じて外さない）、`DEC-CMN-04`（関連チェック・個別の違反は共通メッセージ領域だけ）。メッセージは既存の `MsgDup`（「同一商品の明細が重複しています。」）。

**「重複」の意味**（これらのケースの前提）：保存のあとの明細に、同じ商品が 2 行以上できること。DB に残る既存の明細は、保存のあとも残るもの（その行を送った行が名乗る、または削除の印も名乗りも無く送られなかった）と、保存で消えるもの（削除の印が付いた商品・商品を変えた行が名乗った変更前の商品）に分かれる。**保存のあとも残る既存の明細と同じ商品の行を、新しい行として送れば重複**。保存で消える既存の明細と同じ商品の行を送るのは重複でない。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| A-1 `OrdTfSave_編集で読み込み時の行と名乗らない同じ商品の新しい行は重複の違反`（`[TestCase(1)]`・`[TestCase(2)]`・`[TestCase(3)]`。形 1：明細の全部、2：一部、3：名乗りが別の行に取られた行） | VAL-DUP, OD-T1, EV-ORD-308, DEC-ORD-49, DEC-CMN-04 | 受注 o（`NewEditOrder`）に明細 A（P1。単価 100.00・割引 0.15・数量 12）と M（P2。単価 50.00・割引 0.25・数量 2）。行バージョン 1。形 1 は A だけ（M の行は作らない） | 受注の項目は読み込んだままで、明細を次のとおりに送る（`SaveEdit`）。削除の印は無し（`DeletedProductIDs` 空）。**形 1**：`[NewLine(A の商品, "30.00", "0", "7")]`（読み込み時の行と名乗らない〔`OriginalProductID` なし〕。DB の A と同じ商品）。**形 2**：`[Same(M), NewLine(A の商品, "30.00", "0", "7")]`（M は読み込んだまま送り、A は名乗らない新しい行で送る）。**形 3**：`[Same(A), 2 行目：商品 = M、OriginalProductID = A の商品（A の名乗りを 1 行目が先に取る）]`（2 行目は名乗りが認められず新しい行になり、M は DB に残る） | `ErrorFlag = true`、`ErrorMessages` に `MsgDup` を含む（共通メッセージ領域だけ。`ErrorFields` は空）。**受注・明細を何も更新しない**：受注の `RowVersion` = 1、受注の項目（送料・出荷先など）は呼ぶ前と同じ、明細は呼ぶ前と同じ（`TestData.GetDetails(o)` の件数、各商品の単価・割引・数量・行バージョン）。システム エラー（DB の主キーの例外）で終わらない |
| A-2 `OrdTfSave_編集で削除の印を付けた商品の新しい行は通る` | EV-ORD-308, OD-T6, OD-T1, DEC-ORD-49 | 受注 o に明細 A・M（A-1 と同じ）。行バージョン 1 | `SaveLines = [Same(M), NewLine(A の商品, "30.00", "0", "7")]`・`DeletedProductIDs = [A の商品]` | `ErrorFlag = false`。受注の `RowVersion` = 2。明細は 2 行：A の行は新しい行の値（単価 30.00・割引 0・数量 7）、M は読み込んだまま（単価 50.00・割引 0.25・数量 2）。**保存のあとの重複が無く、削除の印の行は消える**（削除してから挿入）ことの確かめ |
| A-3 `OrdTfSave_編集で読み込み時の行と名乗って送る行は重複にならない`（`[TestCase(false)]`・`[TestCase(true)]`。第 1 引数＝A の数量を変えるか） | EV-ORD-308, OD-T1, DEC-ORD-49 | 受注 o に明細 A・M（A-1 と同じ）。行バージョン 1 | `SaveLines = [Same(A), Same(M)]`（読み込んだまま。true のときは 1 行目の数量を 13 にする）。削除の印は無し | `ErrorFlag = false`。受注の `RowVersion` = 2。明細は 2 行：A は（false：読み込んだまま〔数量 12〕／true：数量 13）、M は読み込んだまま |
| A-4 `OrdTfSave_編集で商品を変えた行の変更前の商品の新しい行は通る` | EV-ORD-308, OD-T6, OD-T1, DEC-ORD-49 | 受注 o に明細 A（P1）だけ（単価 100.00・割引 0.15・数量 12）。N = 別の商品（`data.NewProduct(mark: 'N')`。廃番でない）。行バージョン 1 | `SaveLines = [Same(A) の商品を N に変えた行（OriginalProductID = A の商品）, NewLine(A の商品, "30.00", "0", "7")]`（1 行目は単価・割引・数量をそのまま。削除の印は無し） | `ErrorFlag = false`。受注の `RowVersion` = 2。明細は 2 行：N（単価 100.00・割引 0.15・数量 12）、A（新しい行の値：単価 30.00・割引 0・数量 7）。**商品を変えた行が名乗った変更前の商品は保存で消えるので、同じ商品の新しい行は重複でない** |
| A-6 `OrdTfSave_編集で送られなかった既存の明細は削除の印が無ければ残る` | EV-ORD-308, OD-T6 | 受注 o に明細 A・M（A-1 と同じ）。行バージョン 1 | `SaveLines = [Same(A)]` だけ（削除の印は無し） | `ErrorFlag = false`。`RowVersion` = 2。明細は 2 行：A は読み込んだまま、**M は呼ぶ前と同じ値（単価 50.00・割引 0.25・数量 2・行バージョン）で残る**。A-1 の「残る既存の明細は重複の相手になる」前提の確かめ（根拠の `EV-ORD-308` は手順 4-3＝削除するのは印の付いた行と、商品を変えた行の変更前だけ） |
| A-5 `OrdTfSave_編集でほかの受注にしか無い商品の新しい行は重複でない` | EV-ORD-308, OD-T1 | 受注 o に明細 A。ほかの受注 o2（`NewEditOrder`）に明細 M（P2）。行バージョン 1 | o の保存：`SaveLines = [Same(A), NewLine(M の商品, "30.00", "0", "7")]` | `ErrorFlag = false`。o の `RowVersion` = 2。o の明細は 2 行：A は読み込んだまま、M は新しい行の値。**o2 の明細は呼ぶ前と同じ**（受注 ID と商品 ID の組で数える） |

### 2.2 写し元との突き合わせ

| ケース | 写し元の形 | 写し元に無く、この表で足したもの |
| --- | --- | --- |
| A-1 | `OrdTfSave_商品の重複`（登録。`ErrorMessages` に `MsgDup`・`ErrorFields` 空・何も保存しない）、`OrdTfSave_編集で読み込み時の行の商品を空や不正にしても検証は外れない`（編集で更新しない確かめ：`RowVersion`・明細の商品・数量） | 重複の相手が送られた行でなく **DB に残る既存の明細**。編集なので、`RowVersion` が 1 のまま・明細の全項目（単価・割引・数量・行バージョン）が呼ぶ前と同じこと（`TestData.GetDetails` で）を見る。**呼ぶ前の `GetDetails` を取って、呼んだあとと比べる**（写し元の「件数だけ」にしない） |
| A-2 | `OrdTfSave_編集で削除した行の商品を別の行に付け替える`（`DeletedProductIDs` を使い、保存後の明細を確かめる） | 削除の印を付けた商品の新しい行で、挿入された行の値（単価・数量）と、M の行が変わらないこと |
| A-3 | `OrdTfSave_編集で明細を行ごとに適用する`・`OrdTfSave_編集で削除の印と同じ商品の行を残しても明細は1行以上残る`（`TestCase(bool changeQuantity)`） | 重複の検証が、読み込み時の行（名乗りが同じ）を数え間違えて止めないこと（`ErrorFlag = false`・`RowVersion` = 2・明細の値） |
| A-4 | `OrdTfSave_編集で商品を変えた行は削除して挿入する`（商品を変えた行の変更前の削除） | 変更前の商品の新しい行を同時に送る形 |
| A-6 | `OrdTfSave_編集で明細を行ごとに適用する`（送った行を行ごとに適用し、変更の無い行〔A。行バージョン 2 のまま〕に触れないことの確かめ。送らない行はこのテストに無い） | 削除の印が無く送られなかった既存の明細が、値まで変わらず残ること |
| A-5 | `OrdTfSave_編集で他の受注の同じ商品の明細に触れない` | 他の受注にある商品を、新しい行として送る形（重複の数え方が受注で絞られること） |

- **どの実装でも通る期待は書いていない**：A-1 は、重複を送られた行だけで数える今の作りでは通らない（Red）。A-2〜A-6 は、直さない今の作りで通る見込みで、**直しで正しい保存を止めないこと**（対象の仕様の回し方 1）の確かめ。**今の作りで通ることは段 2 で実測し、通るケースは壊す確かめで落ちることを確かめる**。壊し方：A-2〜A-5 は `ValidateSave` で DB の既存の明細を過剰に数える・数えない。**A-6 は `ValidateSave` を壊しても落ちない**（保存の適用の確かめ）ので、`UOC_OrdTfSave`（手順 4-3）で「送られず削除の印も無い既存の明細を削除する」ように壊し、A-6 がそれで落ちること（`But was:` など）を段 2 で記録する（`TESTING.md` 4 の 3）。
- **期待にしない**（決定記録が定めない）：`DEC-ORD-49` が定めるのは「読み込み時の商品 ID を名乗るのに DB に無い行」の扱いだけ。A-1 の期待は「重複の違反」と「何も更新しない」だけ。
- **送られなかった既存の明細は保存のあとも残る**（A-1・「重複」の意味の前提）は、`DEC-ORD-49` でなく **EV-ORD-308 手順 4-3（削除するのは印の付いた行と、商品を変えた行の変更前だけ）と OD-T6（全削除・再登録をしない）で決まる読み**。A-6 で期待にする。
- 段 2 で A-1 が今の作りで落ちる様子：重複の違反（`ErrorFlag = true`・`MsgDup`）でなく、別の失敗（明細の挿入で DB の主キーの例外が出て、`ErrorFlag` の判定の前に例外になる見込み）。**落ち方の例をそのまま記録する**（`But was:` など）。

## 3. B：写し元との突き合わせ（DEC-ORD-103。1b）

ケースは 1.1。この表は、写し元のテストと 1 件ずつ見比べたもの。

| ケース | 写し元の形 | 写し元に無く、この表で足したもの |
| --- | --- | --- |
| B-1 | `OrdTfShipSave_送料0は通る`（送料 0 で通る。受注の送料・出荷日・在庫を見る） | 上限ちょうどの値（922337203685477）。配送業者・出荷日も見る |
| B-2 | `OrdTfShipSave_送料の不正`（`TestCase`・`AssertShipViolation`・`Snap`）、`OrdTfShipSave_出荷済の更新でも検証する` | 出荷済の受注の確定（情報更新）でも違反になること。**在庫の合計が変わらないこと**（`AssertUntouched` が見る）。システム エラーでなく業務エラーであること |
| B-3 | `OrdTfShipSave_違反はまとめて返す` | 上限超えが、ほかの違反と同時でも `Freight` を返すこと |

## 4. 期待値の変更

**無い**（ケースの追加だけ。既存のケース・期待・`[Basis]` は変えない）。トレーラーに `Expectation-Change:` は要らない。

## 5. 決定記録の洗い出し（A・B に関わる決定を 1 件ずつ当てた）

| 決定 | 当てた先 |
| --- | --- |
| DEC-ORD-49 | A-1〜A-4（根拠の列に DEC-ORD-49 があるケース。検証を外さない・行の扱いは期待にしない）。`IMP-ORD-49` の「削除の印は、同じ商品の既存の行が残るときは無視する」は、A-2 が当てる削除の印の扱いの根拠でなく実装の記録（**期待にしない**。A-2 の期待は、削除の印があれば保存後に重複が無く、通ること） |
| DEC-ORD-76・DEC-ORD-82（商品マスタに無い明細） | 範囲外（重複の検証に商品マスタに無い明細〔`origins` の分岐〕が絡むが、A はマスタにある商品だけ。`seen` に数える分岐は 2 か所〔マスタに有る・無い〕あり、**修正は両方に効かせる**。計画で書く。マスタに無い商品の新しい行は、残る既存の明細と同じ商品でも、DEC-ORD-76 の `VAL-EXISTS` で止まり、何も更新しない（既存の `OrdTfSave_編集で新しい行に商品マスタに無い商品を指定するとVAL_EXISTS`）。そのとき `MsgDup` も並べて出すかは期待にしない〔今の作りは出さない。既存のケースも確かめていない〕） |
| DEC-ORD-87・100 | 範囲外（競合・出荷済の順序。A-1 は未出荷の受注で、検証が先に返ることは `OrdTfSave_編集で出荷済の受注でも検証の違反が先に返る` が守る） |
| DEC-ORD-38 | 登録・編集の上限は「定めない」。B で出荷の上限を決めても、登録・編集の期待にしない |
| DEC-ORD-56 ③・DEC-ORD-103 | B-1〜B-3（出荷の確定の送料の上限だけを DEC-ORD-103 が上書きする。桁は定めないまま） |
| DEC-CMN-07 | 決まらなかった選択肢 2 の根拠。DB の失敗は期待にしない（B-2 は DB の例外で終わらないことを期待にする） |

## 6. 作らないケースと理由

| # | 内容 | 理由 |
| --- | --- | --- |
| 6-1 | 登録（`Mode = new`）の重複で DB の既存の明細を数えること | 登録に既存の明細は無い（`OrdTfSave_商品の重複` が守る） |
| 6-2 | 画面（E2E）の重複のケース | 対象の仕様の範囲外（画面は変えない。画面の重複の検証は既に E2E が守る） |
| 6-4 | 登録・編集の保存の送料の上限 | 対象の仕様の範囲外。`DEC-ORD-38` は定めない |
| 6-5 | 送料の小数の桁、決まった選択肢の端以外の小数 | 決定記録が定めない（端の扱いは 1 節の決定で決める。決まった選択肢の値だけ期待にする） |
| 6-6 | 違反の文言 | 決定記録が定めない（`DEC-ORD-56` ②。`ErrorFieldMessages[0]` が空でないことだけ） |

## 7. 仕様の決定

**B（送料の上限）は決まった**（DEC-ORD-103。1b。決めた者：代行。1 節）。新しく人に上げる決定は無い。A には、人に上げる決定は無い（期待は `EV-ORD-308`・`OD-T1`・`DEC-ORD-49` で決まる）。

## 8. 実装の決定（作り方だけが変わる。段 3 の計画 `docs/plan/test3-testfirst-OrdTfTidy4.md` に書く）

- A：残る既存の明細の数え方（`ResolveOrigins` が決めた名乗りで消えない既存の商品と、削除の印の商品を引いた集合を `seen` の初期値にするか、挿入予定の行との照合で数えるか）。`seen` に数える 2 か所の分岐の両方に効かせる。見えるふるまいは同じ。
- B：`UOC_OrdTfShipSave` の送料の検査に上限（922337203685477 を超えたら違反）を足す。上限の定数の共有〔`MaxMoney`〕は計画で決める。

## 9. 流し方（段 2・4）

- B層のテストは、net10（MVC_Sample_Core.Tests）→ net48（MVC_Sample.Tests）の順に、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（クラス単位・大きいクラスは `--filter` で 1 回 2 分ほどに分け、分けた回の件数の合計が `--list-tests` の全体と一致することを確かめる。起動の前の確かめは起動と別のコマンド。外の E2E・外のリポジトリの組み立てが動いていれば起動しない。物理メモリの空き 2 GB 以上）。
- 段 2：A-1 が落ちること（落ち方の例を記録）、A-2〜A-6 が最初から通ること（通るケースは壊す確かめで落ちることを記録）。B-1〜B-3 は 1.1 の見込みどおり（B-1 は最初から通る見込みで壊す確かめを記録、B-2・B-3 は落ち方を記録）。
- 件数は前後で `scripts/db-counts.ps1`。在庫の合計 3119・未出荷 21 が同じか。

## 10. 起こした仕様の更新への追随

この文書は新規。仕様（NorthwindDbSampleSpec）の版は @24bae8c。初版は @dbe6e9b で書き、B の決定 DEC-ORD-103（代行。1b）が @24bae8c に記録されたので追随した（`git log dbe6e9b..24bae8c` の差分は `LLD/Decisions/Orders.md` の DEC-ORD-103 と `LLD/Decisions.md` の件数だけ。本文を合わせて読んだ。本文から決定記録へ移しただけの差分ではなく、仕様の決定の追加）。影響するケースは根拠の列に DEC-ORD-103 を持つ B-1〜B-3（新規の追加。既存のケースは変えない）。A は変わらない。

## 11. 段 2（Red）の結果（2026-12-10。HEAD の実装〔`Shared/Business/OrdTfBusiness.cs` は変えていない〕で実測）

テストは `Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs` の末尾に足した（A-1〜A-6・B-1〜B-3。展開すると 15 件）。出力は、リポジトリの外の一時フォルダに保存した（コミットしない）。

### 11.1 流し方と件数

- 外の E2E（`C:\MultiPurposeAuthSite`）が 12:50〜13:05 ごろ動いていたので起動せず待ち、プロセスの確認スクリプトが 3 回続けて 0 件・メモリ 4 GB を確かめてから流した（待ち：約 15 分。決まりの 30 分より前に消えた）。起動のたびに外の E2E・テストのプロセス 0 件、メモリの空き 3.4〜4.1 GB を、起動と別のコマンドで確かめた。
- **net10（MVC_Sample_Core.Tests）で流した**。net48（MVC_Sample.Tests）は MSBuild（`-restore`）で組め、`--list-tests` は net10 と同じ 382 件。net48 で `送料が上限ちょうど|名乗らない同じ商品` の 4 件を流し、net10 と同じ結果（B-1 が通る・A-1 の 3 件が落ちる）。
- 件数（`scripts/db-counts.ps1`）：流しの前後とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値と同じ。テストのデータの残りなし）。

### 11.2 Red（HEAD で流した新しい 15 件：成功 7・失敗 8）

**最初から通った（見込みどおり）**：A-2・A-3（false・true）・A-4・A-5・A-6・B-1。
**落ちた（見込みどおり）**：A-1（形 1・2・3）・B-2（4 件）・B-3。

- A-1 形 1・2・3（3 件とも同じ形。`ErrorFlag` の判定の前に DB の例外）：
  `Microsoft.Data.SqlClient.SqlException : 制約 'PK_Order_Details' の PRIMARY KEY 違反。オブジェクト 'dbo.Order Details' には重複するキーを挿入できません。重複するキーの値は (144249, 31745) です。`（形 1。形 2 は (144250, 31747)、形 3 は (144251, 31750)。`ステートメントは終了されました。` が続く）
- B-2 `"922337203685477.5"`（未出荷。DB に入って通るので、例外でなく業務の判定で落ちる。受注が更新された）：
  `Assert.That(rv.ErrorFlag, Is.True)  Expected: True  But was:  False`（`AssertShipViolation` 3784 行）
- B-2 `"922337203685478"`（未出荷）・`"922337203685478"`（出荷済）・`"1000000000000000000"`（未出荷）（3 件とも同じ形。見込みどおり DB のあふれの例外）：
  `Microsoft.Data.SqlClient.SqlException : numeric をデータ型 money に変換中に、算術オーバーフロー エラーが発生しました。`（`ステートメントは終了されました。` が続く）
- B-3（検証は出荷日の違反だけを返し、送料の上限超えを見ない）：
  `Assert.That(rv.ErrorFields.OrderBy(x => x).ToList(), Is.EqualTo(fields.OrderBy(x => x).ToList()))`／`Expected: < "Freight", "ShippedDate" >`／`But was:  < "ShippedDate" >`／`First non-matching item at index [0]: "Freight"`

B層のテスト（net10）の全体：382 件を 12 回（`Name~<メソッド名の前半>_`）に分けて流した。`OrdTfSave_` 118（失敗 3＝A-1）・`OrdTfSearch_` 82・`OrdTfShipSave_` 48（失敗 5＝B-2 の 4・B-3 の 1）・`OrdTfDetail_` 34・`OrdTfShipInit_` 31・`OrdTfReport_` 22・`OrdTfEditInit_` 17・`OrdTfShipCancel_` 11・`OrdTfDelete_` 8・`OrdTfInit_` 4・`OrdTfCustomer_` 4・`OrdTfProduct_` 3（合計 382＝`--list-tests` と一致）。**合格 374・失敗 8（上の A-1・B-2・B-3 だけ）。既存のケースは全部通る**。

### 11.3 壊す確かめ（最初から通ったケース。一時的に壊して落ちることを確かめ、戻した）

元のファイルをリポジトリの外の一時フォルダに退避して壊し、戻すたびに退避から書き戻して更新時刻を今にし、組み直した（`TMP-BREAK` の残り 0 件、`git diff -- Shared/Business` は差分なし）。

| 壊した箇所 | 落ちたケース | 落ち方の例 | 通ったまま |
| --- | --- | --- | --- |
| `ValidateSave` の `seen` を、DB の既存の明細すべてで初期化する（過剰に数える。`TMP-BREAK-1`） | A-2・A-3（false・true）・A-4・A-5・A-6（6 件） | `エラー メッセージ: 同一商品の明細が重複しています。`／`Assert.That(rv.ErrorFlag, Is.False)  Expected: False  But was:  True` | — |
| `seen` に、名乗られていない既存の商品を、削除の印・商品を変えた行を引かずに数える ＋ `LoadExistingProducts` の受注の絞り `PK_OrderID` を外す（`TMP-BREAK-1b`・`1c`） | A-2（削除の印）・A-4（商品を変えた行）・A-5（ほかの受注） | 同上（`同一商品の明細が重複しています。`・`Expected: False  But was:  True`） | A-3（false・true）・A-6（想定どおり。名乗りが同じ行・送らない行は数え間違いに当たらない） |
| `UOC_OrdTfSave` の削除の前に、「送られず削除の印も無い既存の明細を削除する」ループを足す（`TMP-BREAK-2`） | A-6 | `Assert.That(ds.Count, Is.EqualTo(2))  Expected: 2  But was:  1` | A-2・A-3（false・true） |
| `UOC_OrdTfShipSave` の送料の検査に `freight >= 922337203685477m` を違反として足す（端のずらし。`TMP-BREAK-3`） | B-1 | `送料は 0 以上の数値で指定してください。`／`Assert.That(rv.ErrorFlag, Is.False)  Expected: False  But was:  True` | — |

- 戻した後の結果：上の 11.2 の全件（382 件）は、戻した後の版で流した値（成功 374・失敗 8）。壊した版の結果は含めない。
- 期待値の変更：無い（ケースの追加だけ）。

## 12. 段 3・4 の結果（2026-12-10。直した版 `Shared/Business/OrdTfBusiness.cs` の全件）

実装：計画 [docs/plan/test3-testfirst-OrdTfTidy4.md](../plan/test3-testfirst-OrdTfTidy4.md)。A は `ValidateSave` の `seen` の初期化に、残る既存の明細（`existing` −名乗りが認められた商品−削除の印の商品）を入れた。B は `UOC_OrdTfShipSave` の送料の検査に `freight > MaxMoney`（922337203685477）を足した（`MaxMoney` を共有）。テスト・P層・SQL・生成した Dao は変えていない。

### 12.1 B層のテスト（全件。1 回 2 分未満に 12 回に分けた。`Name~<メソッド名の前半>_`。合計は `--list-tests` の 382 と一致）

| ランタイム | 結果 |
| --- | --- |
| net10（MVC_Sample_Core.Tests） | 合格 382・失敗 0。段 2 で落ちた 8 件（A-1 の 3 件・B-2 の 4 件・B-3）が通った |
| net48（MVC_Sample.Tests。MSBuild で組んで `dotnet test --no-build`） | 合格 382・失敗 0 |

内訳（件数）：`OrdTfSave_` 118・`OrdTfSearch_` 82・`OrdTfShipSave_` 48・`OrdTfDetail_` 34・`OrdTfShipInit_` 31・`OrdTfReport_` 22・`OrdTfEditInit_` 17・`OrdTfShipCancel_` 11・`OrdTfDelete_` 8・`OrdTfInit_` 4・`OrdTfCustomer_` 4・`OrdTfProduct_` 3。

### 12.2 E2E（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`。各 Web を直した版で組み直してから）

各 Web の組み直し：MVC_Sample と WebForms_Sample は MSBuild（`-restore`）で Web と E2ETests を、MVC_Sample_Core は `dotnet build`。いずれも成功（警告は `NoWaitAfter` の古い形式のみ）。流しは `FullyQualifiedName~.<クラス>.<名前の前半>_` の前方一致で、1 回ずつ別のコマンド。起動の前に、起動と別のコマンドで、外の E2E・外のリポジトリの組み立て・テストのプロセスが 0 件（確認：`iisexpress`・`testhost`・`vstest`・`node`・`MSBuild`・`aspnet_compiler`・この回の `dotnet test`/`build`/`run`・`C:\MultiPurposeAuthSite`・`C:\OpenTouryo` 配下・`2_RunAllTests`・Playwright の headless の `msedge`。常駐の監視の cmd は数えない）で、物理メモリの空きが 2 GB 以上（4.85〜6.44 GB）であることを確かめた。

| ケース | クラス | 回（件数） | 結果 | 時間 |
| --- | --- | --- | --- | --- |
| 1（MVC_Sample） | Ship | 確定 26／表示・取消・閉じる 28／一覧・出荷・詳細 9（合計 63＝`--list-tests`） | 全部成功 | 75 s・68 s・40 s |
| 1 | Edit | 保存 1（`ERR`・`他`・`出荷`・`受注日`・`完了`・`形式`・`必須`・`検証`）16／保存 2（残り）16／編集・詳細の編集 18／キャンセル・日付入力途中 15／顧客選択・商品選択・在庫超過 21／明細の再計算・送料・警告・登録・明細行削除・明細行追加 14（合計 100） | 全部成功 | 63・65・50・57・54・40 s |
| 2（MVC_Sample_Core） | Ship | 確定 20／表示・取消・閉じる 24／一覧・出荷・詳細 9（合計 53） | 全部成功 | 67・78・49 s |
| 2 | Edit | 保存 1 14／保存 2 16／編集・詳細の編集 20／キャンセル 14／顧客選択ほか 21／明細ほか 14（合計 99） | 全部成功 | 71・88・74・59・56・50 s |
| 3（WebForms_Sample） | Ship | 確定 27／表示・取消・閉じる 29／一覧・出荷・子画面・詳細 12（合計 68） | 全部成功 | 143・117・61 s |
| 3 | Edit | 保存 1 16／保存 2 16（保存の 32 件を 16 件ずつ 2 回）／編集 17／キャンセル・日付入力途中 15／顧客選択ほか 21／明細ほか 14（合計 99） | 全部成功 | 101・101・72・82・78・59 s |

- **揺れ**：`TimeoutException` 0 件・温めのやり直し 0 件（ケース 3 の温め〔WU-1〕は 4391〜5985 ms で通った）・`Expect` 以外の例外 0 件。**1 回目で落ちて流し直したら通ったものは無い**（再開後の流しは 1 回ずつ。再開前の別の流しは次の行）。
- **DB 接続の失敗（環境の事故。流し直した）**：最初の流し（ケース 1 の `OrdTfShipScreenTests` の確定 26 件）で 4 件が `Microsoft.Data.SqlClient.SqlException : サーバーとの接続を正常に確立しましたが、ログイン前のハンドシェイク中にエラーが発生しました。 (provider: TCP プロバイダー, error: 0 - …`（EvtID 10053）で落ちた（`確定_一覧から確定すると完了と0件の知らせが両方出る`・`確定_一覧状態を保って一覧へ戻る`・`確定_競合は最新を再表示する`・`確定_検証エラーの後に直せば確定できる`）。SQL Server のコンテナが Docker の側で再起動した時刻（13:35 ごろ）と重なっていた。流す前の `db-counts` も一度読めなかったが、流した後は始めの値のとおり（テストのデータの残りなし）。実装の誤りではなく、同じ 26 件を流し直して全部成功した。
- **外の E2E との重なり**：上の流しの後に、外の E2E（`C:\MultiPurposeAuthSite` の `2_RunAllTests.ps1` と `dotnet build`）が始まっていたので、起動せず司令役へ返した。14:07 に終わってから再開した（再開後の流しの前は、毎回 0 件）。
- **流しの途中に外の E2E が始まらなかったかの確かめ**（起動の前の確かめだけでは見えない）：各流しの出力ファイルの更新時刻（＝終わり）から、流しの範囲を出した（14:08〜14:44。ケース 1：14:08〜14:18、ケース 2：14:18〜14:30、ケース 3：14:30〜14:44）。いま動いている外の E2E のプロセス（`2_RunAllTests.ps1` の powershell・`iisexpress`・`dotnet`・`testhost`・`node`。Win32_Process の CreationDate）の起動時刻は 15:20:54〜15:30:48 で、**いずれも私の流しの範囲（〜14:44:22）より後なので、いま動いているものとは重ならない**。**すでに終わった外の E2E の起動時刻は、この方法では見えない**（プロセスが残っていない）。範囲の始めの 14:07 に外の E2E が 0 件だったことは、司令役の記録に依る。**流しの途中に始まって終わった外の E2E が無かったことは、確かめていない**（各流しの前に 0 件だったことだけ。落ちた流しも無く、揺れの兆し〔`TimeoutException`・温めのやり直し〕も無かった）。
- 件数（`scripts/db-counts.ps1`）：すべての流しの前後で `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値と同じ。テストのデータの残りなし）。
- 期待値の変更：無い（ケースの追加だけ。実装を通すためにテストを変えていない）。

