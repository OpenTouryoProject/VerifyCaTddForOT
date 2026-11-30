# テスト仕様（差分）：受注一覧の送信の止め方の直し OrdTfSubmitGuard（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@3a62475（ブランチ proxy/ord-management。本文 `HLD/Common.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。前の回〔OrdTfMessages。3c81084〕からの差分は `LLD/Decisions/Orders.md` の DEC-ORD-84 の出どころの追記だけで、この回の根拠〔`VAL-DATE`・`ERR-VALIDATION`・`DEC-CMN-05`・`DEC-ORD-09`〕は変わらない）
規約：`docs/spec/cmn-framework.md` の「画面共通」の日付の入力（「送信を止める画面のscriptの検証は、フレームワークの送信の処理 … より先に行い、止めたときはそれを呼ばない」。VerifyCaTddForOT@0ed3d3f）。`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfSubmitGuard.md`、`docs/plan/cmn-testfirst.md`
前の回のテスト仕様：[一覧](./test3-testfirst-OrdTf-mvc-core-tests.md)・[直し](./test3-testfirst-OrdTfRevise-mvc-core-tests.md)・[メッセージの重なり](./test3-testfirst-OrdTfMessages-mvc-core-tests.md) ほか（承認・実装済み。**この文書はそれらの差分**で、書いていないケースは変えない。**前の回のケースの期待は変えない＝期待値の変更は無い**）。決定のレポート：[test3-testfirst-OrdTfSubmitGuard-mvc-core-decisions.md](./test3-testfirst-OrdTfSubmitGuard-mvc-core-decisions.md)（司令役が書く）

対象：`SC-ORD-01`（受注一覧）の検索の送信。**新しい画面は作らない。**
範囲外：ケース1・3（受注一覧に日付の入力が無い）、`wwwroot\js\touryo\common.js`・`Views\Shared\_Layout.cshtml` の変更（OpenTouryo の配布物・すべての画面に効く）、二重送信の防止そのものの見直し、B層（変えない。B層のテストは流さなくてよい）。

> **この回の根拠の ID**：規約「画面共通」の日付の入力（根拠の列に「規約：送信を止めたら送信の処理を呼ばない」と書く）と、`VAL-DATE`・`ERR-VALIDATION`・`DEC-CMN-05`（項目単位の検証は項目の直下だけ）・`DEC-ORD-09`（受注日の形式の違反）。**規約が決めること**：送信を止めたときに処理中ダイアログ・送信済みの印を残さないこと、止めないときは送信の処理を呼ぶこと（二重送信の防止を外さない）。

## 0. 進め方の前提

- 作るのは、E2E の追加だけ（`MVC_Sample_Core\MVC_Sample.E2ETests\`）。P層の直し（`Views\OrdTf\Index.cshtml`）は段 4。B層・SQL は変えない。
- テストのプロジェクト・アプリの起動・ログイン・ブラウザ・日付の範囲（E2E 2198 年）・並行実行は一覧の 1 章のとおり（新しいプロジェクトは作らない）。
- **テストのデータは、テストが自分で作って消す。** 顧客 K と受注は `TestData`（既存の `NewCustomer`・`NewOrdersSequence`。**足さない**）で作り、後始末は既存の `CleanUp`。既存の行は書き換えない。始めと終わりに 受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件が同じか確かめる手順は計画に入れる（テスト仕様の範囲外）。接続先は RowVersion 付きの `Northwind2`。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）。この回で期待にする文言は、前の回までと同じ「受注日は yyyy/MM/dd の形式で指定してください。」（`MsgFormat`）だけ。
- **洗い出し**（`test3-testfirst-OrdTfSubmitGuard.md` の見立てを、ビューと script を読んで確かめた）：

| 画面 | `Fx_OnSubmit` を呼ぶフォーム | 送信を止める画面の script | 同じ不具合 | ケース |
| --- | --- | --- | --- | --- |
| 受注一覧（`Views\OrdTf\Index.cshtml`） | あり（`#OrdTfForm` の `onsubmit="Fx_OnSubmit();"`） | あり（検索の日付の検証。`submit` の `addEventListener`） | **あり**（`onsubmit` の属性が `addEventListener` より先に動く） | G-1〜G-6 |
| 受注詳細・照会（`Detail.cshtml`） | なし（`#OrdTfDeleteForm`） | なし | 無い（二重送信の防止〔`Fx_OnSubmit`〕も無い。この回の範囲外：二重送信の防止そのものの見直し） | — |
| 受注詳細・登録/編集（`Edit.cshtml`） | **なし**（`#OrdTfEditForm`。`onsubmit` が無い） | あり（受注日・要求納期の検証） | 無い（送信の処理を呼ばないので、ダイアログも印も出ない。二重送信の防止〔`Fx_OnSubmit`〕も無いが、この回の範囲外：二重送信の防止そのものの見直し）。**今は通る。将来、同じフォームに `Fx_OnSubmit` を足すと起きる**ので、見張りを 1 件足す | G-7 |
| 出荷ダイアログ（`Ship.cshtml`） | なし（`#shipForm` の `onsubmit="return false;"`。script が fetch で送る） | — | 無い | — |
| 帳票（`Report.cshtml`） | なし（フォーム無し） | — | 無い | — |
| `Crud1`・`Crud2`（OpenTouryo のサンプル。受注管理ではない） | あり | 日付の入力が無い | 範囲外 | — |

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 1.1 観測の対象（E2E）

| 項目 | 指定 |
| --- | --- |
| 処理中ダイアログ | フレームワークの `Fx_InitProgressDialog` が作る `<div id="AjaxProgressDialog" class="progress-dialog">`（「処理中です。しばらくお待ち下さい・・・」）。`Fx_OnSubmit` の中の `Fx_SetProgressDialog` が 2 秒後（`setTimeout(…, 2000)`。OpenTouryo の配布物の `common.js`）に `document.body` へ足す。**テストは、ダイアログの有無を `#AjaxProgressDialog` の有無で確かめる**（`common.js` の内部の変数は見ない：ブラウザの種類で見る変数が分かれるため） |
| 待つ時間 | 「止めたとき、ダイアログが出ない」は、出るはずの時間を過ぎてから確かめる。**固定で 3000 ms 待つ**（ダイアログの 2000 ms ＋ 余裕 1000 ms。**待つことが確かめの本質**で、自動待ちでは足りない：ダイアログが無いことは、待ちの終わりを持たない）。待った後に `#AjaxProgressDialog` と `.dialog-mask`（`common.js` の `Fx_DisplayProgressDialog` が body に足すマスク。画面を覆って以後の操作を効かなくする原因）がどちらも 0 件であることを確かめる（ダイアログだけを見ると、マスクを残す直し方が通る） |
| 止めない送信の確かめ | 送信を止めない操作で、フレームワークの送信の処理が呼ばれたことは、**応答を 3500 ms 遅らせ、操作を `NoWaitAfter = true` で行い**（`page.RouteAsync` で、`POST` の要求だけを 3500 ms 待ってから通す）、**待つ間に `#AjaxProgressDialog` が body に足されること**で確かめる（足されれば `Fx_OnSubmit` → `Fx_SetProgressDialog` が呼ばれている）。**足されたことは、操作の前に仕掛けた見張り（1.2 の `WatchProgressDialogAsync`）で確かめる**：POST を止めている間は画面の移動が未完了で、Playwright のロケータ（`ToBeVisibleAsync` など）は移動の完了まで待ってしまい、止めている間にダイアログを確かめられないため（段 2 で、ロケータで書いて HEAD で流すと `element(s) not found`・`waiting for navigation to finish` で落ちると分かった）。応答が届いた後は、通常の画面（結果の一覧）が出る。ダイアログの 2000 ms と応答の 3500 ms は離してあり、時間の揺れで入れ替わらない |

### 1.2 テストの補助（E2E。新しいファイル `SubmitGuard.cs`。`MVC_Sample.E2ETests`）

| 補助 | 内容 |
| --- | --- |
| `ExpectNoProgressDialogAsync(IPage page)` | 3000 ms 待ってから、`#AjaxProgressDialog` と `.dialog-mask` がどちらも 0 件であること（1.1） |
| `HoldPostsAsync(IPage page, int ms)` | `POST` の要求だけを `ms` ミリ秒待ってから通す（`RouteAsync("**/*", …)`。`GET` はすぐ通す） |
| `WatchProgressDialogAsync(IPage page)`（操作の前に呼ぶ。`Task<bool>` を返す） | 画面の中の `MutationObserver` で、`#AjaxProgressDialog` が body に足された時点を捉え、`ExposeFunction` の .NET の関数を呼ぶ（`ExposeFunction` は画面の移動の間も呼べる） |
| `ExpectProgressDialogAsync(Task<bool> watch)` | 見張っていたダイアログが、**4000 ms 以内に足されたこと**（足されなければ「処理中ダイアログが出ていない」で落ちる）。「見える」ではなく「足された」を確かめる（足された後の表示の状態は見ない） |

**止めた POST の間の操作（G-4〜G-6）**：検索ボタン・Enter・`#btnPageNext`・`#sortOrderID` は、画面の移動を待たない形で行う（`ClickAsync`／`PressAsync` に `NoWaitAfter = true`。Playwright の操作は既定で画面の移動の確定を待ち、POST を止めている間は戻らず、ダイアログを確かめられない）。順は、`HoldPostsAsync` → `WatchProgressDialogAsync` → 操作 → `ExpectProgressDialogAsync` → その後に一覧などの結果を待つ。**`NoWaitAfter` は Playwright 1.63.0 で非推奨（古い形式）のため、`ClickAsync`／`PressAsync` の呼び出しごとに CS0612 の警告が出る（G-4 のボタンと Enter、G-5、G-6 の 4 件）。`#pragma` で消さず、そのまま残す**（警告を消すと検出器の要確認に当たる）。

既存の `DateInput`（`TypePartialAsync`・`RecordPosts`・`ExpectNoPostAsync`・`IsBadInputAsync`）は変えずに使う。

## 2. 前の回のケースの変更（期待値の変更）

**無い。** 前の回までのケース（検索の形式違反は項目の直下だけ・検証エラーでは直前の一覧を残す・5 桁の年・並べ替え・ページ移動など）は、期待を変えない（足すだけ）。直した実装でも、そのまま通る（止めたときに項目の直下へ出す文言・直前の一覧を残すことは変わらない）。

## 3. 新しいケース（E2E。`OrdTfScreenTests` に G-1〜G-6、`OrdTfEditScreenTests` に G-7）

共通の前提：`[SetUp]` でログインし、テストが入れたデータを使う。顧客 K は `data.NewCustomer('K')`、K の受注は `data.NewOrdersSequence(k, n, Start2198)`（受注日は 2198-01-02 以降）。日付の入力途中の値は `DateInput.TypePartialAsync` で入れる。

### 3.1 形式の違反で止めたとき、処理中ダイアログが出ない（確かめること 1）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| G-1 `検索_形式違反で止めたら処理中ダイアログは出ない`（`TestCase` 4 件：`#OrderDateFrom`・`#OrderDateTo` × 検索ボタン〔`#btnMain1`〕・Enter〔その入力欄で Enter〕） | 規約：送信を止めたら送信の処理を呼ばない, VAL-DATE, ERR-VALIDATION, DEC-CMN-05, DEC-ORD-09 | 顧客 K（受注 2 件） | `/OrdTf` を開き `#CustomerID` で K を選ぶ。対象の日付欄に入力途中の値を入れ、検索ボタンを押す／その欄で Enter を押す（POST を記録しておく）。項目の直下の文言が出た後、`ExpectNoProgressDialogAsync` | 対象の欄の直下（`#OrderDateFromError` または `#OrderDateToError`）が `MsgFormat`、もう一方の直下は空、`#messageArea` は空。**3000 ms 待った後も `#AjaxProgressDialog` が 0 件**。POST が 0 件（`ExpectNoPostAsync`）。`.dialog-mask` も 0 件。対象の欄は入力途中のまま（`IsBadInputAsync` = true） |
| G-2 `検索_5桁の年の形式違反で止めたら処理中ダイアログは出ない` | 規約：送信を止めたら送信の処理を呼ばない, VAL-DATE, DEC-ORD-09 | 顧客 K（受注 2 件） | `/OrdTf` を開き K を選ぶ。`#OrderDateFrom` に `12345-01-02`（既存の `検索_5桁の年の日付は形式の違反として扱う` と同じ入れ方）を入れて検索ボタンを押す（POST を記録）。`ExpectNoProgressDialogAsync` | `#OrderDateFromError` が `MsgFormat`。**3000 ms 待った後も `#AjaxProgressDialog` と `.dialog-mask` が 0 件**。**POST の件数は期待にしない**（7 章） |

### 3.2 止めた後に日付を直して（または空にして）検索すると、送信され結果が出る（確かめること 2）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| G-3 `検索_形式違反で止めた後に直して検索すると送信され結果が出る`（`TestCase` 4 件：直し方〔開始に `2000-01-01` を入れる／開始を空にする〕× 検索の方法〔検索ボタン／`#OrderDateFrom` で Enter〕） | 規約：送信を止めたら送信の処理を呼ばない（二重送信の印を残さない）, VAL-DATE, ERR-VALIDATION, EV-ORD-102, DEC-CMN-05 | 顧客 K（受注 2 件） | `/OrdTf` を開き K を選ぶ。`#OrderDateFrom` に入力途中の値を入れて検索 → 項目の直下の文言を待つ → `ExpectNoProgressDialogAsync`（G-1 と同じ）。**その後**、直し方のとおり `#OrderDateFrom` を直し（またはクリアし）、検索の方法のとおり検索する（POST を、直す前に新しく記録し直す） | 検索が送られる（POST が 1 件）。**一覧が 2 行**（K の受注 2 件。`ExpectListAsync`）で、`#totalCount` = 「全 2 件」、`#OrderDateFromError`・`#OrderDateToError` は空、`#messageArea` は空。（確かめ：止めた直後の `ExpectNoProgressDialogAsync`〔ダイアログとマスクが 0 件〕が、「その後に操作できる」ことの根拠。応答の後は新しい文書に替わるので、応答の後のダイアログの有無は期待にしない） |

### 3.3 止めない操作は今までどおり送信され、送信の処理が呼ばれる（確かめること 3）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| G-4 `検索_正しい入力は送信され処理中ダイアログが出る`（`TestCase` 2 件：検索ボタン／`#OrderDateFrom` で Enter） | 規約：送信を止めないときは送信の処理を呼ぶ（二重送信の防止を外さない）, EV-ORD-102 | 顧客 K（受注 2 件） | `/OrdTf` を開き K を選び、`#OrderDateFrom` に `2000-01-01` を入れる。`HoldPostsAsync(3500)` → `WatchProgressDialogAsync` の後、検索（検索ボタン／Enter）を **`NoWaitAfter = true`** で行う → `ExpectProgressDialogAsync` → 一覧を待つ | **応答を待つ間に `#AjaxProgressDialog` が body に足される**（4000 ms 以内）。応答が届くと一覧が 2 行（`全 2 件`）になる（`ExpectProgressDialogAsync` の後に待つ）。`#OrderDateFromError` は空 |
| G-5 `ページ移動_正しい操作は送信され処理中ダイアログが出る` | 規約：送信を止めないときは送信の処理を呼ぶ, EV-ORD-104 | 顧客 K（受注 21 件。20 件／ページなので 2 ページ） | `/OrdTf` を開き K で検索（1 ページ目・20 行）→ `HoldPostsAsync(3500)` → `WatchProgressDialogAsync` → `#btnPageNext` を **`NoWaitAfter = true`** で押す → `ExpectProgressDialogAsync` → 結果を待つ | 応答を待つ間に `#AjaxProgressDialog` が body に足される（4000 ms 以内）。応答が届くと `#pageInfo` が「2 / 2 ページ」・一覧が 1 行 |
| G-6 `並べ替え_正しい操作は送信され処理中ダイアログが出る` | 規約：送信を止めないときは送信の処理を呼ぶ, EV-ORD-105 | 顧客 K（受注 2 件） | `/OrdTf` を開き K で検索 → `HoldPostsAsync(3500)` → `WatchProgressDialogAsync` → `#sortOrderID`（受注 ID の見出し）を **`NoWaitAfter = true`** で押す → `ExpectProgressDialogAsync` → 結果を待つ | 応答を待つ間に `#AjaxProgressDialog` が body に足される（4000 ms 以内）。応答が届くと受注 ID の昇順（`aria-sort` が `ascending`）で 2 行 |

### 3.4 洗い出しの見張り（登録・編集。`OrdTfEditScreenTests`）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| G-7 `保存_形式違反で止めても処理中ダイアログは出ない` | 規約：送信を止めたら送信の処理を呼ばない, VAL-DATE, DEC-CMN-05, DEC-ORD-30 | 既存の `保存_受注日の入力途中は形式の違反として扱い保存しない` と同じ前提（`NewCtx`・登録を開く・顧客・担当者・商品 1 行） | 受注日に入力途中の値を入れて `#btnMain1`（保存）を押す（POST を記録）。項目の直下の文言を待ち、`ExpectNoProgressDialogAsync` | `#OrderDateError` が空でない。**3000 ms 待った後も `#AjaxProgressDialog` と `.dialog-mask` が 0 件**。POST が 0 件。受注が作られない（その顧客の受注が 0 件）。**編集のフォームは `Fx_OnSubmit` を呼ばない作りなので、今の実装で最初から通る**（見張り：将来、送信の処理を足したときに、止めた後にダイアログが残る形で壊れるのを拾う） |

## 4. 期待値の変更の一覧（コミットのトレーラー用）

- **無い。** 前の回までのケースは変えない。`Expectation-Change:` は付けない。
- 足す（期待値の変更ではない）：G-1〜G-7（G-1 は 4 件・G-3 は 4 件・G-4 は 2 件の `TestCase`。メソッド 7 件・テスト ケース 14 件）、`SubmitGuard.cs`。

## 5. 段 2 で失敗する見込み（Red の確かめ方）

- **G-1・G-2・G-3 は失敗する見込み。** 今の実装は、`onsubmit="Fx_OnSubmit();"` の属性が先に動き、`Fx_SetProgressDialog` が 2 秒後のタイマを仕掛けるので、止めた後に `#AjaxProgressDialog` が出る（G-1・G-2 は `#AjaxProgressDialog` が 0 件でない）。G-3 は、G-1 と同じ確かめを途中で通るので同じ所で落ちる（ダイアログのマスクが画面を覆うので、その後の操作も効かない）。落ちる所はすべて `Expect` の失敗にする（`#AjaxProgressDialog` の確かめを、直し・検索の操作の前に置く）。
- **最初から通る見込み：G-4・G-5・G-6（今の実装が止めない操作で `Fx_OnSubmit` を呼ぶ）と G-7（編集のフォームは `Fx_OnSubmit` を呼ばない）。** 通る見込みは、**HEAD の実装で流して確かめる**（見込みで書かない）。通ったケースは、実装を 1 か所ずつ一時的に壊して失敗を確かめ、戻す（`TESTING.md` 4。壊した箇所・落ちたケース・落ち方の例〔実際の値〕・戻した後の全件の結果を、段 2 の報告に書く。落ち方が意図した壊し方の値かも見る）。

  | 壊す箇所（案） | 落ちるべきケース |
  | --- | --- |
  | `Views\OrdTf\Index.cshtml` のフォームから `onsubmit = "Fx_OnSubmit();"` を外す（送信の処理を呼ばない） | G-4（2 件）・G-5・G-6（`#AjaxProgressDialog` が body に足されない） |
  | `Views\OrdTf\Edit.cshtml` のフォームに `onsubmit="Fx_OnSubmit();"` を足す（止める script より先に呼ぶ形） | G-7（止めた後に `#AjaxProgressDialog` が出る） |

### 5.1 段 2 の実際の記録（HEAD の実装で流した。壊した箇所は 1 か所ずつ戻し、更新時刻を今にして、退避した版と一致を確かめた）

- **Red（HEAD）**：新しい 14 件のうち 13 件が失敗・1 件（G-7）が合格。E2E 全件は 230 件のうち失敗 9・合格 221（前の回までの 216 件はすべて合格）。落ちた 9 件は G-1（4 件）・G-2・G-3（4 件）で、すべて `ExpectNoProgressDialogAsync` の `#AjaxProgressDialog` の `ToHaveCountAsync(0)`（`But was: '1'`）。G-4（2 件）・G-5・G-6・G-7 は最初から通った。
- **壊し方 1**（`Index.cshtml` の `onsubmit` を外す）：G-4（2 件）・G-5・G-6 が、`ExpectProgressDialogAsync` の「処理中ダイアログが出ていない」（4000 ms の内に足されない）で落ちた。
- **壊し方 2**（`Edit.cshtml` のフォームに `onsubmit="Fx_OnSubmit();"` を足す）：G-7 が、`ExpectNoProgressDialogAsync` の `#AjaxProgressDialog` の `ToHaveCountAsync(0)`（`But was: '1'`）で落ちた。
- G-6 は、`aria-sort` を受注 ID の見出しに絞った後（`th:has(#sortOrderID)` の `aria-sort` = `ascending`）も、HEAD で通り、壊し方 1 で上のとおり落ちた。
- 戻した後の全件：230 件のうち失敗 9・合格 221（G-1・G-2・G-3 の 9 件が Red。段 4 で通す）。

- 段 2 で、最初から通ったのに壊しても落ちないケースが出たら、そのケースは何も確かめていない（理由を報告する）。

## 6. 仕様の決定（人に上げる）

**なし。** ケースの期待は、規約（止めたら送信の処理を呼ばない・止めないときは呼ぶ）と、前の回までに決まった文言（`MsgFormat`）・振る舞い（直前の一覧を残す）だけで書けた。

## 7. 実装の決定（人に上げない）

- 直し方は実装役が段 3 の計画で決める（例：`onsubmit` の属性をやめ、画面の script の検証を通った後に `Fx_OnSubmit()` を呼ぶ。`submit` の `addEventListener` を、`onsubmit` の属性より先に動かす書き方にする）。テストは直し方に依らない（`#AjaxProgressDialog` の有無と、POST と一覧だけを見る）。
- 直す範囲は `Views\OrdTf\Index.cshtml` だけ（`common.js`・`_Layout.cshtml` は直さない）。Enter（暗黙の送信の `#btnSearchImplicit`）・検索ボタン（`#btnMain1`）・ページ移動（`#btnPageFirst` ほか）・並べ替え（`sort*`）・ページ番号の Enter（`#btnPageGo`）は、止める条件に当たるものだけを止め、当たらないものは送信の処理を呼ぶ。
- 5 桁の年（G-2）を画面の script で止めるか B層で返すか（POST が出るか）は実装の決定で、期待にしない（OrdTfRevise の 1.1。規約が画面の script で止めるのは入力途中の値＝badInput だけ。前の回の `検索_5桁の年の日付は形式の違反として扱う` は送る形）。
- 待ち時間（3000 ms・3500 ms）は `SubmitGuard.cs` の定数にする（`common.js` の 2000 ms を根拠とするコメントを付ける）。
