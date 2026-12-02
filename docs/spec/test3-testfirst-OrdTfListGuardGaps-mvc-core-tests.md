# テスト仕様（差分）：受注一覧の 13 回目 OrdTfListGuardGaps・ケース 2（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@40d235c（ブランチ proxy/ord-management。`git rev-parse` で確かめた）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-104`）・`LLD/UI_ElementsAndEventList/Orders.md`・`HLD/Common.md` と、決定記録 `LLD/Decisions/Common.md`（`DEC-CMN-08`・`DEC-CMN-12`・`DEC-CMN-14`）・`Orders.md`（`DEC-ORD-03`・`DEC-ORD-04`）を合わせて読んだ。食い違うときは決定記録が正。
**前の回（40d235c。仕様は同じ版）との差分は無い**（振る舞いは変わらない）。**実装の記録 `LLD/ImplementationNotes` は、期待の根拠にしていない。**
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」、スキル `opentouryo-layer-p-mvc`（直前の条件で動く送信の送信元に `formnovalidate`）、E2E のスキルの `references/submit-guard.md`。対象の仕様：[test3-testfirst-OrdTfListGuardGaps.md](./test3-testfirst-OrdTfListGuardGaps.md)「直す範囲」2。
前の回のテスト仕様（承認・実装済み。**この文書はその差分**で、書いていないケースは変えない）：[11 回目 OrdTfListCase2Catchup](./test3-testfirst-OrdTfListCase2Catchup-mvc-core-tests.md)（P-6・N-3）。
対象のテストのクラス：`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfScreenTests.cs`（作成済みのクラスに足す。新しいファイルは足さない）。
前提・補助・データ・後始末は前の回のとおり：テストのデータはテストが自分で作って消す（`TestData.NewCustomer`・`NewOrdersSequence`、後始末 `CleanUp`）。既存の補助（`OpenAndSearchAsync`・`ClickAsync`・`SearchAsync`・`FillFiveDigitYearAsync`・`ExpectListAsync`・`Range`・`SubmitGuard.ExpectNoProgressDialogAsync`）を使う。**補助は足さない。画面の id・class も前の回のとおり（追加・変更なし）。**
始めと終わりに受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 を確かめる手順は、計画に入れる（テスト仕様の範囲外）。

## 1. 背景と範囲
12 回目に、受注一覧（`Index.cshtml`）の送信元 6 か所（`#btnPageFirst`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnPageGo`・並べ替えの見出しのボタン）に `formnovalidate` を付けた。
受注日に 5 桁の年（`12345-01-02`。`type="date"` が `value` に持つが、jQuery Validation の日付の検証には通らない）が入っていても、これらの送信は直前の検索条件で動く（`DEC-CMN-12`）。
今の E2E は、次へ・並べ替え・ページ番号の Enter（P-6・N-3 の `5桁の年`）だけを守り、**先頭・前へ・末尾は `formnovalidate` を外しても落ちるテストが無い**。足りない 3 つのボタンだけを足す（既存のケースと同じボタンを足さない）。

## 2. 前のケースの変更（期待値の変更）
**無い。** 足すだけ（新しいメソッド 1・テストケース 3）。既存のメソッドは変えない。

## 3. 新しいケース

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| G-1 `ページ移動_5桁の年が残っていても先頭と前へと末尾は直前の検索条件で移る`（TestCase：`末尾`／`前へ`／`先頭`） | DEC-CMN-08（ページ移動は検索条件・並び順を保つ。ページ番号の入力と同じ扱い）, DEC-CMN-12（前の検索のエラーは次の操作の後に残さない。入力欄は入れた値のまま）, DEC-ORD-03（検証エラーのとき、一覧・総件数・ページ情報と一覧状態の保持は更新せず、直前の表示のまま残す）, DEC-ORD-04, EV-ORD-104（保持された検索条件で当該ページを取得する）, スキル opentouryo-layer-p-mvc：直前の条件で動く送信の送信元に formnovalidate（jQuery Validation に止められ、ダイアログが残る） | 顧客 K の受注 45 件（i 番目 = `2198/01/01` + i 日。`NewOrdersSequence(k, 45, Start2198)`＝`ids`。20 件／ページで 3 ページ。一覧は既定の並び＝受注日の降順で、1 ページ目の先頭行は i = 45） | 共通：`OpenAndSearchAsync(k)`（「1 / 3 ページ」）。**`末尾`**：`FillFiveDigitYearAsync()` → `SearchAsync()` → **エラーの直後を確かめる**（`#OrderDateFromError` = `MsgFormat`・`#pageInfo` = 「1 / 3 ページ」・一覧は `Range(ids, 45, 26)`・`#totalCount` = 「全 45 件」。DEC-ORD-03：直前の表示のまま）→ `#btnPageLast` を押す。**`前へ`・`先頭`**：`#btnPageLast` を押して「3 / 3 ページ」にしておく（正しい条件。5 桁の年を入れる前に移る）→ `FillFiveDigitYearAsync()` → `SearchAsync()` → **エラーの直後を確かめる**（`#OrderDateFromError` = `MsgFormat`・`#pageInfo` = 「3 / 3 ページ」・一覧は 5 行〔`Range(ids, 5, 1)`〕・`#totalCount` = 「全 45 件」。DEC-ORD-03：検証エラーでは直前の表示〔3 ページ目〕のまま残り、1 ページ目に戻らない。実際、画面の script が送信を止める〔`Index.cshtml` の検索の送信の受け口〕ので要求は出ない）→ `#btnPagePrev`／`#btnPageFirst` を押す（`ClickAsync`。ポストバックの完了を待つ） | **押した後**（5 桁の年は `#OrderDateFrom` に残っている）：`末尾`：`#pageInfo` = 「3 / 3 ページ」・一覧は 5 行（`Range(ids, 5, 1)`＝i = 5〜1）。`前へ`：「2 / 3 ページ」・20 行（`Range(ids, 25, 6)`）。`先頭`：「1 / 3 ページ」・20 行（`Range(ids, 45, 26)`）。`#totalCount` = 「全 45 件」（直前の検索条件＝顧客 K・日付なしで動いた。入力欄の条件＝5 桁の年で検索し直していない）。**前の検索のエラーが消えている**：`#messageArea` は行が 0 件（`ExpectNoRowsAsync`）・`#OrderDateFromError` と `#OrderDateToError` は空（3 件とも押す前に `MsgFormat` が出ていたので、消えたことを確かめる）。`#OrderDateFrom` = `12345-01-02` のまま（`DEC-CMN-12`）。**処理中ダイアログが残らない**：`SubmitGuard.ExpectNoProgressDialogAsync`（3000 ms 待った後に `#AjaxProgressDialog`・`.dialog-mask` が 0 件） |

- 新しいメソッド 1、テストケース 3（`末尾`・`前へ`・`先頭`）。
- **ボタンを 3 つに分けた理由**：先頭は「1 ページ目へ」、前へは「1 つ前へ」で、2 ページ目からは結果が同じになる。そのため 3 ページ目から押し（先頭 → 1 ページ目、前へ → 2 ページ目）、結果で区別する。末尾は 1 ページ目から押す（結果が 3 ページ目）。どれも、**移っていない（押す前のページのまま）作りは落ちる**。
- **エラーが出ていても 3 ページ目に留まれる**：3 ページ目で 5 桁の年を入れて検索しても、検証エラーでは一覧・ページ情報は直前の表示のまま残る（DEC-ORD-03）。P-6・N-3 で「1 / 3 ページ」のままなのは 1 ページ目で検索したため。そのため `前へ`・`先頭`も、押す前にエラーのある状態から押せる。
- 5 桁の年の入れ方は前の回の「5 桁の年を入れる」のとおり（`FillFiveDigitYearAsync`。入れた後に `InputValueAsync` = `12345-01-02` を前提として確かめる。既存の補助が確かめている）。
- 重複の確認：P-6（`ページ番号_検証エラーの後も直前の検索条件で移る("5桁の年")`）はページ番号の Enter、N-3（`メッセージ_前の検索のエラーは次の操作の後に消える("5桁の年_*")`）は次へ・並べ替え・ページ番号。先頭・前へ・末尾は、どちらにも無い。

## 4. 見込みと壊す確かめ
- **見込み：G-1 の 3 件は最初から通る**（12 回目に `formnovalidate` を 6 か所に付けた。`Index.cshtml` の 178・179・183 行に `formnovalidate` が付いていることを読んで確かめた）。Red（失敗）にはならない。
- **壊す確かめ（段 2）**：次の 3 通りで、それぞれ対応する 1 件だけが落ちること。

| 壊す箇所（`Index.cshtml`） | 落ちる見込みのケース |
| --- | --- |
| `#btnPageLast` の `formnovalidate` を外す | G-1 `末尾`（押しても移らず、「1 / 3 ページ」のまま） |
| `#btnPagePrev` の `formnovalidate` を外す | G-1 `前へ`（「3 / 3 ページ」のまま） |
| `#btnPageFirst` の `formnovalidate` を外す | G-1 `先頭`（「3 / 3 ページ」のまま） |

  壊すのはビューだけで、戻した後に更新時刻を今にしてから流す（実行中のアプリが古いビューを使わないように起動し直す）。**ほかの 2 件は通る**こと（ほかのボタンの `formnovalidate` は外さないので）。
- 落ちる原因（既知）：`formnovalidate` が無いと jQuery Validation が 5 桁の年の日付で送信を止め、処理中ダイアログと送信済みの印だけが残る（12 回目の決定のレポート。`Fx_OnSubmit` は `true` を返した後なので、ダイアログも残る）。

### 段 2 の結果（HEAD の実装。2026-12-03）
- **最初から通った**：G-1 の 3 件（`末尾`・`前へ`・`先頭`）。合格 3・失敗 0。
- **壊す確かめ（`Index.cshtml` の 1 か所ずつ。終わったら元に戻し、更新時刻を今にした。`git diff` で `Index.cshtml` に差分が無いことを確かめた）**：

| 壊した箇所 | 落ちたケース | 落ち方（実際の値） | ほかのケース |
| --- | --- | --- | --- |
| `#btnPageLast` の `formnovalidate` を外す | G-1 `末尾` | 末尾を押した後の `#pageInfo`：`expected '3 / 3 ページ'`／`But was: '1 / 3 ページ'`（移っていない） | `前へ`・`先頭`は通った（合格 2・失敗 1） |
| `#btnPagePrev` の `formnovalidate` を外す | G-1 `前へ` | `expected '2 / 3 ページ'`／`But was: '3 / 3 ページ'` | `末尾`・`先頭`は通った（合格 2・失敗 1） |
| `#btnPageFirst` の `formnovalidate` を外す | G-1 `先頭` | `expected '1 / 3 ページ'`／`But was: '3 / 3 ページ'` | `末尾`・`前へ`は通った（合格 2・失敗 1） |

- **戻した後**：G-1 の 3 件は合格（下の全件の流しで確かめた）。

## 5. 仕様の決定
**無し。** 理由：先頭・前へ・末尾が、5 桁の年の残った入力欄でも直前の検索条件で動き、前の検索のエラーを残さないことは、`DEC-CMN-12`・`DEC-CMN-08`・`EV-ORD-104`（「保持された検索条件で取得する」）で決まっている。11 回目の P-6・N-3 と同じ根拠で、5 桁の年の扱いを例外にする記述は無い。
**5 桁の年の日付欄を、送信後にどうするか**は、`DEC-CMN-12`（入れた値のまま）と `DEC-CMN-14`（入力途中の値は定めない）の範囲。5 桁の年は `type="date"` の入力途中の値ではなく、サーバが受け取れる値（形式の違反）なので `DEC-CMN-12` が当たる（11 回目の N-3 と同じ）。

## 6. 申告
- 前の版にあった「前へ・先頭は押す前にエラーを置けない」という申告は、誤り（DEC-ORD-03。3 ページ目に留まる）だったので、取り下げた。
- G-1 の根拠は、規約（`cmn-framework.md`）に `formnovalidate` の決まりが無いので、スキル `opentouryo-layer-p-mvc`（SKILL.md の 45 行）にした。段 2 の `[Basis]` も同じ表記にする。
- **`#OrderDateFrom` = `12345-01-02` が残る**という期待は、ブラウザが 5 桁の年を `value` に持ち続けることに依る（11 回目の N-3 と同じ。N-3 の `5桁の年_*` が現に通っている）。段 2 で落ちたら、テストの誤りか仕様の決定かを判断して報告する。
- テストの件数：新しいメソッド 1・テストケース 3（既存のケースの数は、段 2 で数え直す）。
