# テスト仕様（差分）：受注一覧のメッセージの重なり・ケース 3 OrdTfMessagesCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@2f00255（ブランチ proxy/ord-management。本文 `HLD/Common.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。食い違うときは決定記録が正。**この回の根拠は `DEC-CMN-04`・`05`・`10`・`11`（`06` は取り消し）、`DEC-ORD-02`・`03`・`09`・`17`、`EV-ORD-101` 手順 7・`EV-ORD-102` 手順 4。前の回〔ケース3 の元のテスト仕様は 2240ab3〕以降に増えた決定のうち、この回に関わるのは `DEC-CMN-10`・`DEC-CMN-11` だけ**）
規約：`docs/spec/cmn-framework.md` の「画面共通」（共通メッセージ領域の 3 項目）と「WebForms」（二重送信の防止：構成の `FxDoubleTransmissionCheck` を on にする。基底クラスがフォームの onSubmit に `return Fx_OnSubmit();` を付ける。共通メッセージ領域の class）（VerifyCaTddForOT@8673fd6）。`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfMessagesCase13.md`、`docs/plan/cmn-testfirst.md`
前の回のテスト仕様：[受注一覧（ケース3）](./test3-testfirst-OrdTf-webforms-tests.md)（承認・実装済み。**この文書はその差分**で、書いていないケースは変えない）。同じ直しをしたケース1 の回：[OrdTfMessagesCase13（ケース1）](./test3-testfirst-OrdTfMessagesCase13-mvc-tests.md)（**形の参考だけ。期待は規約と仕様から起こした**。ケース1 は承認・実装済み）。決定のレポート：[test3-testfirst-OrdTfMessagesCase13-decisions.md](./test3-testfirst-OrdTfMessagesCase13-decisions.md)（司令役が書く）

対象：`SC-ORD-01`（受注一覧）の共通メッセージ領域 `#messageArea` と、検索・ページ移動のポストバックの送信。**新しい画面は作らない。**
範囲外：ケース1・2、ケース3 に無い画面（詳細・編集など）、メッセージの文言の変更、B層の変更（B層・SQL は変えない。B層のテストは流さなくてよい）、マスタページ（`footerScreen.master`）・共通の JS・CSS（`Scripts\touryo\common.js` は OpenTouryo の配布物）、列見出しの並べ替え（`EV-ORD-105`。ケース3 に無い）。

> **この回の根拠の ID**：規約「画面共通」（根拠の列に「規約：同時に当たるメッセージ」と書く）と「WebForms」（「規約：WebForms 二重送信の防止」）。重なる元のメッセージの ID：`EV-ORD-101` 手順 7（0 件の知らせ）、`DEC-CMN-04`（関連チェックの違反は共通メッセージ領域だけ）、`DEC-CMN-05`（項目単位の違反は項目の直下だけ）、`DEC-CMN-10`（関連チェックの違反と直前の 0 件の知らせは両方出す。エラー → 情報）、`DEC-CMN-11`（項目単位の違反と直前の 0 件の知らせも両方残す。領域は 0 件の情報 1 行、違反は項目の直下）、`DEC-ORD-03`（検証エラーでは一覧・総件数・ページ情報は直前のまま）。
> **規約が決めること**：共通メッセージ領域は 1 件 1 行、種類は行ごとの class、並びはエラー → 警告 → 情報（同じ種類の中の順は定めない）、同じ文言は重ねない。二重送信の防止は構成の `FxDoubleTransmissionCheck` を on にして、基底クラスがフォームの onSubmit に `return Fx_OnSubmit();` を付ける。

## 0. 進め方の前提

- 作るのは、**E2E の変更・追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\`）。P層の直し（`Aspx\OrdTf\OrdTf.aspx`・`OrdTf.aspx.cs`）は段 4。B層・SQL は変えない。
- テストのプロジェクト・アプリの起動（IIS Express・空きポート）・ログイン（`/Aspx/start/login.aspx`）・ブラウザ・日付の範囲（E2E 2198 年）・並行実行・待ち時間（`Expect` は 5 秒、ナビゲーションは 60 秒）は、前の回の 1 章のとおり（新しいプロジェクトは作らない）。**押す操作の部品 `ClickAsync` は、押した後に POST の応答と読み込みの完了を待つ**（今のとおり）。
- **テストのデータは、テストが自分で作って消す。** 顧客 K は `TestData.NewCustomer`、K の受注は `NewOrdersSequence`・`NewOrder`（既存。**足さない**）、後始末は既存の `CleanUp`。既存の行は書き換えない。受注の無い顧客 K の検索（0 件）は、読むだけ。始めと終わりに 受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件が同じか確かめる手順は、計画に入れる（テスト仕様の範囲外）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更**（2 章）を含む。コミットには `Expectation-Change:` を付け、突き合わせ役に通す（4 章）。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgNone` = 「該当するデータがありません。」（`EV-ORD-101` 手順 7）、`MsgRelation` = 「受注日の開始は終了以前を指定してください。」（`DEC-CMN-04`・`EV-ORD-102` 検証内容）、`MsgFormat` = 「受注日は yyyy/MM/dd の形式で指定してください。」（`DEC-ORD-09`）。
- **設定（`WebForms_Sample\WebForms_Sample\app.config` の実物を読んだ）**：`FxDoubleTransmissionCheck` = `on`（41 行）。`FxScreenTransitionMode` = `off`（51 行。画面遷移の制御はこの回に関係しない）。名前の似た設定は読まない。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 1.1 領域の形（P層。受注一覧の `#messageArea`）

| 項目 | 指定 |
| --- | --- |
| 領域の要素 | `#messageArea`。**常にある**（メッセージが無いときも）。領域の文字は、行のメッセージの文字だけ（行の外に文字を置かない）。**今の `asp:Label` 1 つ（文字と class を持つ）をやめ、行を描く形にする**（行・領域の要素の種類は実装の決定。計画に書く。`ClientIDMode="Static"` で id を `messageArea` のまま出す） |
| 行 | **領域の直下の子要素 1 つ（`:scope > *`）が 1 件のメッセージ。** 行の文字は、そのメッセージの文言だけ（前後の空白は無視）。複数のメッセージを 1 つの行にまとめない |
| 種類 | **行ごとの class**：エラー `text-danger`・警告 `text-warning`・情報 `text-info`（規約「WebForms」）。1 つの行は 3 つのうち 1 つだけを持つ。**領域自身は 3 つの class を持たない**（今は領域自身が class を持つ） |
| 並び | エラー → 警告 → 情報。同じ種類の中の順は定めない（テストは順に依らない）。同じ文言は 1 行だけ。ケース3 の受注一覧に警告は出ない（警告を出す仕様が無い） |
| 1 件のとき | 領域の文字の全体は、そのメッセージの文言（前の回の `ToHaveTextAsync("…")`・`ToHaveTextAsync(Empty)` の期待は、そのまま通る） |
| 項目の直下 | `#OrderDateFromError`・`#OrderDateToError` は前の回のまま（領域とは別。`DEC-CMN-05`） |

### 1.2 テストの補助（E2E。新しいファイル `MessageRows.cs`。`WebForms_Sample.E2ETests`。名前空間 `WebForms_Sample.E2ETests`）

ケース1 の `MessageRows.cs`（`MVC_Sample\MVC_Sample.E2ETests\`。コミット c21c074）と**同じ契約**（形を揃えるため。中身を写すときは、下の判定の表と 1 件ずつ突き合わせる）。

| 補助 | 判定（Playwright の自動待ちで、画面の更新を待つ） |
| --- | --- |
| `ExpectRowsAsync(ILocator area, params MsgRow[] expected)`（種類 = エラー・警告・情報、text は文字列。この回は正規表現を使うケースが無いので持たない） | (a) 行（`:scope > *`）の数 = expected の件数、(b) 各行が自分の種類の class を持ち、ほかの 2 種を持たない、(c) 行の種類の並びがエラー → 警告 → 情報の順（昇順）、(d) 種類ごとに、行と expected を 1 対 1 に対応付けられる（各行がちょうど 1 つの期待に合い、どの期待も別々の行に合う。割り当ての順に依らない。同じ種類の中の順は問わない）、(e) 領域自身が 3 つの class を持たない、(f) 領域の文字（空白を詰めて）が、行の文字を並べたものと一致する（行の外に文字が無い。行が 0 件なら領域の文字が空） |
| `ExpectNoRowsAsync(area)` | 行が 0 件で、領域の文字が空（(f)。行の外に文字が残っていても落とす） |

net48 では `System.Text.Json` が標準に無い。画面の中の値の取り出し方は実装の決定（計画に書く。ケース1 は文字列の配列にした）。

### 1.3 テストの補助（E2E。新しいファイル `SubmitGuard.cs`。`WebForms_Sample.E2ETests`）

ケース1 の `SubmitGuard.cs` と**同じ考え方**（`opentouryo-test-e2e-web` の `references/submit-guard.md`。ここに足すのは POST の件数を数える 1 つ）。

| 補助 | 内容 |
| --- | --- |
| `HoldPostsAsync(IPage page, int ms)` | `POST` の要求だけを `ms` ミリ秒待ってから通す（`RouteAsync("**/*", …)`。`GET` はすぐ通す。待つ間にページが閉じた例外は捕まえる） |
| `HoldAndCountPostsAsync(IPage page, int ms)`（件数を読む口を返す） | `HoldPostsAsync` と同じに待たせ、**route に入った `POST` の件数**を数える。「2 回目が送られたか」は、送信の前後で画面の移動が終わらないので、`page.Request` の発火ではなく route の通過で数える |
| `WatchProgressDialogAsync(IPage page)`（操作の前に呼ぶ。`Task<bool>`） | 画面の中の `MutationObserver` で、`#AjaxProgressDialog` が body に足された時点を捉え、`ExposeFunction` の .NET の関数を呼ぶ（POST を止めている間は画面の移動が未完了で、ロケータは移動の完了まで待ってしまうため） |
| `ExpectProgressDialogAsync(Task<bool> watch)` | 見張っていたダイアログが、**4000 ms 以内に足されたこと** |

**止めた POST の間の操作**：検索ボタン・`#btnPageNext` は、**画面の移動の完了を待つ `ClickAsync`（今の部品。POST の応答を待つ）を使わず**、`page.ClickAsync(…, NoWaitAfter = true)` で押す。`NoWaitAfter` は Playwright 1.63.0 で非推奨（CS0612 の警告）。**`#pragma` で消さず、そのまま残す**（消すと検出器の要確認に当たる）。順は、`HoldAndCountPostsAsync` → `WatchProgressDialogAsync` → 操作 → …。

**2 回目の押し方（S-1。ケース1 の段 2 の実測。ケース1 のテスト仕様 1.3）**：2 回目は、**1 回目の POST が route に出た（件数が 1 になった）のを待ってから**、押す前に取っておいたボタンの位置を `page.Mouse.ClickAsync` で押す。理由：(a) 1 回目の POST が出る前に 2 回目を押すと、ブラウザが予定中の送信を置き換えるだけで、POST は 1 件のまま（二重送信の防止が無くても通ってしまい、何も確かめない）。(b) `ClickAsync`・`EvaluateAsync` は進行中の画面の移動の完了を待つので、2 回目が応答の後の新しい画面で押される。(c) マウスの押下は移動を待たない。(d) 画面の外の位置はマウスで押せない。**ケース3 では、`ScrollIntoViewIfNeeded` で画面の下端に出しただけだと、検索ボタン（`#btnMain1`）の位置に画面の下端の段落（`P`）が重なり、マウスの押下がボタンに届かない**（段 2 の実測：`elementFromPoint` が `P`、submit イベント 1 回）ので、位置を取る前に画面の中央へスクロールする（`scrollIntoView({ block: 'center' })`）。1 回目の POST が出るまでの待ち合わせは最大 3 秒（固定の待ちではない）。**ケース3 でも同じになるかは、段 2 で実測して確かめる**（ケース1・3 はどちらも submit ボタンのフォーム送信だが、Web Forms は基底クラスが onSubmit を付ける。下の 3.3）。

処理中ダイアログの確かめは、`#AjaxProgressDialog` の有無（ダイアログは `Fx_OnSubmit` の中で 2000 ms 後に足される。`WebForms_Sample\Scripts\touryo\common.js` の `setTimeout("Fx_DisplayProgressDialog()", 2000)`。OpenTouryo の配布物で、直さない）。応答の遅れ 3500 ms はこれより十分に長い。

## 2. 前の回のケースの変更（期待値の変更。漏れなく挙げる）

前の回のテスト仕様のケース 19 件のうち、**期待が変わるのは次の 2 件だけ**（ケース1 と同じ。`OrdTfScreenTests.cs` の 323 行付近・374 行付近）。種別はどちらも**変える**（領域の種類を、領域の class と領域の文字の全体から、行ごとの確かめへ。**意味は変えない**：エラーはエラー・情報は情報のまま）。トレーラーの理由は、規約「画面共通」の「同時に当たるメッセージをすべて出す」と `DEC-CMN-10`、OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 8 回目。各ケースの `[Basis]` に `"規約：同時に当たるメッセージ"` を足す（足すだけなら期待値の変更ではない）。

| # | 元のケース（`OrdTfScreenTests`） | 元の `#messageArea` の期待 | 変わる点 |
| --- | --- | --- | --- |
| M-1 | `検索_0件の知らせ_エラーにしない` | `ToHaveTextAsync(MsgNone)`・`ToHaveClassAsync(Info)`・`Not.ToHaveClassAsync(Danger)`（3 行） | `ExpectRowsAsync(area, (情報, MsgNone))`（1 行。エラーでない）。表の空・「全 0 件」「1 / 1 ページ」・ページ移動の 4 つが非活性、は変えない |
| M-2 | `検索_開始が終了より後は共通メッセージ領域` | `ToHaveTextAsync(MsgRelation)`・`ToHaveClassAsync(Danger)`・`Not.ToHaveClassAsync(Info)`（3 行） | `ExpectRowsAsync(area, (エラー, MsgRelation))`（1 行）。前提：初期表示の一覧が 1 件以上（既存の受注 830 件。始めと終わりの件数の確かめで守る。0 件の知らせは重ならない）。項目の直下が空・入力欄が入力のまま、は変えない |

置き換える行は、`ToHaveClassAsync` 2 行・`Not.ToHaveClassAsync` 2 行・`ToHaveTextAsync`（領域の文字の全体）2 行の計 6 行。M-1・M-2 の `Expect(` の 6 行を、`ExpectRowsAsync` の 2 行（検出器の型 `\bExpect\s*\(` には当たらない）に置き換える。同じファイルに足すケースで `Expect(` が増えるので、検出器は差し引きで当てない見込みだが、今あるケースの期待を変えるのでトレーラーは付ける（`TESTING.md` 4 の 4）。使わなくなった `Danger`・`Info` の正規表現のフィールドを消すのは検証の削除ではない（計画に書く）。

**変わらないケース（確かめた。そのまま通る）**：
- `#messageArea` を `ToHaveTextAsync(Empty)` だけで確かめている 4 か所（`検索_顧客で絞った一覧の表示`・`検索_日付の形式違反は該当項目の直下だけ`・`検索_終了の形式違反と両方の違反`（2 か所））。行が 0 件で文字が空であり、今の領域でも新しい領域でも通る。
- `検索_検証エラーでは直前の一覧を残す`・`ページ切替_検証エラーの後も直前の検索条件で移る`（TestCase `relation` の `ToHaveTextAsync(MsgRelation)`）。直前の一覧は 2 件・45 件で 0 件の知らせは重ならず、領域は 1 行（`MsgRelation`）だけなので、領域の文字の全体は `MsgRelation` のまま通る（1.1「1 件のとき」）。
- 初期表示・検索の抽出・納期遅延の強調・出荷状況・ページ切替の各ケース（領域を見ない）。B層のケースは変わらない。

## 3. 洗い出した重なる組と、新しいケース

### 3.1 重なる組の洗い出し（受注一覧 `SC-ORD-01`。ケース3 にあるのは一覧だけ）

領域に出うるメッセージ：0 件の知らせ（情報。`EV-ORD-101` 手順 7・`EV-ORD-102` 手順 4）、関連チェックの違反（エラー。`DEC-CMN-04`）。項目単位の違反は項目の直下だけ（`DEC-CMN-05`）。`ERR-DB` は定めない（`DEC-CMN-07`）。警告・完了の知らせ・ERR-CONFLICT・ERR-NOTFOUND・ERR-BIZ を出す操作（削除・出荷・詳細への遷移・編集）は、ケース3 に無い。

| 組 | 出る・出ない | 扱い |
| --- | --- | --- |
| 関連チェックの違反（エラー）と、直前の 0 件の知らせ（情報） | **出る**（`DEC-CMN-10`：両方出す。エラー → 情報） | ケース N-1 |
| 項目単位の違反（項目の直下）と、直前の 0 件の知らせ（情報） | **出る**（`DEC-CMN-11`：0 件の知らせを残す。領域は情報 1 行、違反は項目の直下） | ケース N-2 |
| 項目単位の違反と関連チェックの違反 | 出ない（関連チェックは両方の日付が読めたときだけ。同時に起きない） | — |
| 関連チェックの違反（エラー）と、直前が 0 件でない一覧 | 重ならない（エラーだけの 1 行）。M-2 | M-2 |
| 検索の 0 件の知らせとページ移動 | 重ならない（0 件ではページ移動が非活性） | — |
| 関連チェックの違反（エラー）の後のページ移動 | **検証エラーの知らせを次の操作（`EV-ORD-104`）で消すかを、仕様（本文・決定記録）が決めていない。** 今の実装は消す（`OrdTf.aspx.cs` の `MovePage` の `ClearMessages`。166-168 行付近）。同じ応答の中の重なりではなく、操作をまたいだ持ち越し | この回の範囲（同じ応答の中の重なり）の外として 8 章に記録する。仕様の決定に上げるかは司令役が判断する。ケースは作らない |
| 二重送信の防止（規約「WebForms」。メッセージではないが、この回の範囲 3.） | — | ケース S-1・S-2（3.3） |

### 3.2 領域のケース（E2E。`OrdTfScreenTests`）

共通の前提：`[SetUp]` でログインし、テストが入れたデータを使う。顧客 K は `data.NewCustomer('K')`（受注 0 件）。

| ケース | 根拠 | 前提 | 操作 | 期待（`#messageArea`。`ExpectRowsAsync`） |
| --- | --- | --- | --- | --- |
| N-1 `検索_検証エラーと0件の知らせが両方出る` | 規約：同時に当たるメッセージ, DEC-CMN-10, DEC-CMN-04, EV-ORD-101 手順 7, EV-ORD-102 手順 4, DEC-ORD-03 | 受注の無い顧客 K。受注が 1 件ある顧客 L（`NewCustomer('L')`・`NewOrdersSequence(l, 1, Start2198)`） | (1) `/Aspx/OrdTf/OrdTf.aspx` を開き、`#CustomerID` で K を選んで検索（0 件）。(2) 続けて、開始 `2198/03/11`・終了 `2198/03/10`（開始 > 終了）で検索。(3) 続けて、開始・終了を空にして検索。(4) (2) の状態に戻す（K で開始 > 終了を検索してエラーと情報の 2 行にし）、開始・終了を空にしてから `#CustomerID` で L を選んで検索 | (1) 行は 1 件：情報 `MsgNone`。(2) 行は 2 件：**エラー `MsgRelation` が先**、続いて情報 `MsgNone`。一覧は 0 行のまま、`#totalCount` = 「全 0 件」、`#pageInfo` = 「1 / 1 ページ」、ページ移動の 4 つが非活性。`#OrderDateFromError`・`#OrderDateToError` は空。`#CustomerID` は K のまま、入力欄は入れた値のまま。(3) 行は 1 件：情報 `MsgNone` だけ（エラーの行は残らない。`MsgNone` は 1 行で、2 行に重ならない）。(4) 領域は行が 0 件で文字が空（`ExpectNoRowsAsync`。持ち越した 0 件の知らせとエラーが、状態が変わって 0 件でなくなったので消える）。一覧が 1 行、`#totalCount` = 「全 1 件」 |
| N-2 `検索_項目の違反と0件の知らせが両方出る` | 規約：同時に当たるメッセージ, DEC-CMN-11, DEC-CMN-05, DEC-ORD-09, EV-ORD-101 手順 7, DEC-ORD-03 | 受注の無い顧客 K | (1) `/Aspx/OrdTf/OrdTf.aspx` を開き、`#CustomerID` で K を選んで検索（0 件）。(2) 続けて、`#OrderDateFrom` に `abc`（`#OrderDateTo` は空）で検索 | (1) 行は 1 件：情報 `MsgNone`。(2) 領域は行が 1 件：**情報 `MsgNone` だけ**（エラーの行は無い。違反は領域に出ない。`MsgNone` は 1 行）。`#OrderDateFromError` = `MsgFormat`、`#OrderDateToError` は空。一覧は 0 行のまま、`#totalCount` = 「全 0 件」、`#pageInfo` = 「1 / 1 ページ」、ページ移動の 4 つが非活性。`#CustomerID` は K のまま、`#OrderDateFrom` は `abc` のまま |

### 3.3 二重送信の防止のケース（E2E。`OrdTfScreenTests`。規約「WebForms」）

**ケース3 は、規約どおりの構成で、基底クラスが付けている**（直す実装は無く、確かめるだけ）。構成の `FxDoubleTransmissionCheck` が `on`（`app.config` 41 行。上の 0 章）で、実際にフォームに `onSubmit="return Fx_OnSubmit();"` が付いていることを、ログイン画面と受注一覧のレンダリングで確かめた（`<form … id="form1" … onSubmit="return Fx_OnSubmit();">`。ログインの後の `/Aspx/OrdTf/OrdTf.aspx` も同じ。検索の `#btnMain1`・ページ移動の `#btnPageNext` はどちらも `<input type="submit">`）。

そこでケース1 の S-1・S-2 と**同じケースを置く**：基底クラスが付けた `return Fx_OnSubmit();` が、受注一覧の検索・ページ移動で実際に働いていること（2 回目の送信を止める・送信の処理が呼ばれる）を、構成（`FxDoubleTransmissionCheck`）を将来誰かが変えたときにも気付けるように守る。**どちらも、直す実装が無いので HEAD で最初から通る見込み**（5 章。壊す確かめで実装を見ていることを確かめる）。ケース3 の受注一覧には、送信を止める画面の script（日付の検証）が無い（日付はサーバが検証する）ので、送信を止める側（`submit-guard.md` の確かめること 1・2）は対象外。

共通の前提：顧客 K。S-1 の TestCase `検索ボタン` は K の受注 2 件（`NewOrdersSequence(k, 2, Start2198)`）、`次へ` は K の受注 21 件（20 件／ページなので 2 ページ）。

| ケース | 根拠 | 操作 | 期待 |
| --- | --- | --- | --- |
| S-1 `送信_送信中の2回目の送信は止める`（`TestCase` 2 件：`検索ボタン`／`次へ`） | 規約：WebForms 二重送信の防止（`FxDoubleTransmissionCheck` が on で、基底クラスがフォームの onSubmit に `return Fx_OnSubmit();` を付ける。2 回目の送信で `false` を返し、送信を止める）, EV-ORD-102（検索）・EV-ORD-104（ページ移動） | `/Aspx/OrdTf/OrdTf.aspx` を開き K を選ぶ（`次へ` は、K で検索して 1 ページ目〔20 行〕を出してから）。`HoldAndCountPostsAsync(3500)` の後、**対象のボタン（`#btnMain1`／`#btnPageNext`）を画面の中へ出して位置を取り、`NoWaitAfter = true` で押す。1 回目の POST が route に出る（件数 1）のを待ってから、取っておいた位置を `page.Mouse.ClickAsync` で押す**（1.3 の「2 回目の押し方」。1 回目の応答は待たない） | 応答が届くと結果が出る（`検索ボタン`：一覧が 2 行・`#totalCount` = 「全 2 件」。`次へ`：`#pageInfo` = 「2 / 2 ページ」・一覧が 1 行）。**そのとき、route を通った POST の件数 = 1**（2 回目は送られていない。`FxDoubleTransmissionCheck` が off なら 2 になる） |
| S-2 `検索_送信すると処理中ダイアログが出る` | 規約：WebForms 二重送信の防止（送信の処理を呼ぶ。二重送信の防止を外さない）, EV-ORD-102 | 顧客 K（受注 2 件）。`/Aspx/OrdTf/OrdTf.aspx` を開き K を選ぶ。`HoldPostsAsync(3500)` → `WatchProgressDialogAsync` → `#btnMain1` を `NoWaitAfter = true` で押す → `ExpectProgressDialogAsync` → 結果を待つ | 応答を待つ間に `#AjaxProgressDialog` が body に足される（4000 ms 以内）。応答が届くと一覧が 2 行（`全 2 件`） |

- S-1 の「1 回目の結果が出る」は、`return` が働いても 1 回目の送信が止まらないこと（`false` を返すのは 2 回目だけ）の確かめでもある。
- 処理中ダイアログ・マスクが残らないことの確かめ（`ExpectNoProgressDialogAsync`）は、止める script が無いので要らない。

## 4. 期待値の変更の一覧（コミットのトレーラー用）

- 変える：2 章の M-1・M-2（`OrdTfScreenTests` の `Expect(` 6 行を `ExpectRowsAsync` 2 行に置き換える。検出器の型 `\bExpect\s*\(` には当たらず、足すケースで `Expect(` が増えるので差し引きでは当てない見込みだが、今あるケースの期待を変えるのでトレーラーは付ける）。
- `Expectation-Change: cmn-framework.md の画面共通（共通メッセージ領域に同時に当たるメッセージをすべて出す。行ごとの class。VerifyCaTddForOT@8673fd6）、DEC-CMN-10（NorthwindDbSampleSpec@2f00255）、OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 8 回目。受注一覧（WebForms_Sample）の `検索_0件の知らせ_エラーにしない`・`検索_開始が終了より後は共通メッセージ領域` の領域の class・文字の確かめを、行ごとの確かめに変えた（意味は変えない）`
- 足す（期待値の変更ではない）：N-1・N-2・S-1（2 件）・S-2、`MessageRows.cs`、`SubmitGuard.cs`。テストの件数は 19 件 → 24 件（N-1 の (4) は同じケースの中。S-1 は TestCase 2 件）。

## 5. 段 2 で失敗する見込み（Red の確かめ方）

落ちるか通るかは見込みで書かず、HEAD の実装で流して確かめる（落ち方の例を報告に書く）。

- **M-1・M-2**：今の領域は `asp:Label`（`<span id="messageArea" class="…">文言</span>`）で、領域自身が class（`text-info`・`text-danger`）を持ち、行（`:scope > *`）が 0 件なので、`ExpectRowsAsync` の (a)・(e) で落ちる（例：`領域自身が text-info を持つ（種類は行ごとの class）`、`行が 0 件`）。
- **N-1**：(1) は M-1 と同じ理由で先に落ちる。(2) 以降は、段 4 の後に確かめる（今の実装は関連チェックのエラーがあると 0 件の知らせを消してエラーだけを出す）。
- **N-2**：今の画面は、項目単位の違反でも 0 件の知らせを残す（コードの読み）ので、**振る舞いは今の実装で既に満たす**。ただし領域の形（領域自身が `text-info` を持ち、行が 0 件）は `ExpectRowsAsync` の (a)・(e) で落ちるので、**HEAD では (1) で落ちる見込み**（落ち方の例を報告に書く）。もし最初から通ったら、何も確かめていない（理由を報告する）。
  - **HEAD の N-2 は (1) の時点で領域の形の違反で落ち、(2) まで進まない。** 今のコードは既に `DEC-CMN-11` のとおりなので、(2) の期待（情報 1 行だけ）が実装を見ていることは、Red でも Green でも落ちるところを見ないまま通る。
  - **そこで段 4 の後に、実装を 1 か所だけ一時的に壊して確かめる**（`TESTING.md` 4 の 3）：形式の違反のとき 0 件の知らせを消す（例：`OrdTf.aspx.cs` の `ShowList` の 0 件の判定に、項目の違反〔`OrderDateFromError`・`OrderDateToError` の文字〕があれば出さない条件を足す）→ N-2 が (2) で落ちることを確かめ、戻す。落ち方の例（行の数が期待 1／実際 0 など）、壊した箇所、戻した後の全件の結果を、報告に書く。戻したファイルの更新時刻を今にしてから流す。
- **S-1・S-2**：**今の実装でも最初から通る見込み**（基底クラスが `return Fx_OnSubmit();` を付けているため。3.3）。何も確かめていないことにならないよう、段 2 で実装（構成）を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す（`TESTING.md` 4 の 3）：`WebForms_Sample\WebForms_Sample\app.config` の `FxDoubleTransmissionCheck` を `off` にする（基底クラスが onSubmit を付けなくなる）→ S-1 が `Expected: 1 But was: 2`、S-2 が `処理中ダイアログが出ていない（送信の処理が呼ばれていない）` で落ちるはず。壊した箇所・落ちたケース・落ち方の例・戻した後の全件の結果を、報告に書く。**構成の変更は IIS Express の起動の前に効く**（テストは起動し直す）。戻したファイルの更新時刻を今にしてから流す。
  - **もし S-1 が HEAD で落ちたら**（2 回目の POST が出る）：基底クラスの付ける `return Fx_OnSubmit();` が受注一覧の送信で働いていない、またはケース1 と違う作りの可能性がある。実装・構成の不具合か仕様（規約）の読みの問いかを切り分け、直す実装を計画に足す（落ち方の例と、onSubmit の有無を報告に書く）。
- 段 2 で、最初から通ったケースが S-1・S-2 以外にあれば、そのケースは何も確かめていない（理由を報告する）。

## 6. 仕様の決定

**なし。** 項目単位の違反と直前の 0 件の知らせの組は、`DEC-CMN-11`（ケース1 の回で決まった。GO 1：残す）で決まっている。その他の重なる組は、`DEC-CMN-10`・`DEC-CMN-04`・`DEC-CMN-05` で決まっている。ケース3 の二重送信の防止は規約「WebForms」で決まっている。

## 7. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 受注一覧の警告の行・複数のエラーの行 | ケース3 の受注一覧に、警告・複数のエラーを同時に出す仕様が無い（関連チェックは 1 件）。領域の形（1.1）の (b)・(c) は、N-1・M-1・M-2 の行の種類・並びで確かめる |
| ケース3 の二重送信の防止で、送信を止める側（形式の違反で止めて処理中ダイアログが残らないこと・止めた後に直して送れること） | 日付の検証がサーバで、送信を止める画面の script が無い（対象の仕様「作るケース」。5 回目の作者判断で `<input type="date">` は入れていない）。`Fx_OnSubmit` を先に呼んで止める不具合は起こらない |
| 受注詳細・編集・出荷・帳票のフォームの二重送信の防止 | ケース3 に無い画面（範囲外）。ケース2 の保存・削除のフォームも別の回 |
| `ERR-DB`・システム エラー | `DEC-CMN-07`（定めない）。前の回のとおり |

## 8. 気付いたこと（この回の範囲外。報告に書く）

- **ケース3 の受注一覧に、前の回以降に決まった仕様が入っていない**：`DEC-CMN-08`（ページ番号の入力欄に番号を入れて Enter でそのページへ移る。並びは「先頭・前・［ページ番号］・次・末尾」。ケース 1・3 に必要）・`DEC-CMN-09`（「定めない」の決定。作るものは無い。`DEC-CMN-08` を入れるときに一緒に読む）、`DEC-ORD-12` 以降の並べ替え（`EV-ORD-105`・`DEC-ORD-17` ほか。ケース3 に並べ替えの画面が無いので、`EV-ORD-105` を作る回で要る）。`DEC-ORD-23`（保持したページが無くなっていたら最終ページ）は、対象が `EV-ORD-203` 手順 6・`EV-ORD-206`（詳細からの復帰・削除で一覧へ戻ったとき）で、ケース3 には一覧へ戻る画面が無いので当たらない（詳細を作る回で要る）。ケース1 と同じで、この回の範囲（メッセージの重なりと二重送信）ではないので、**この回では扱わない**。ケース 1・3 を最新の仕様に合わせる回が要るかを、司令役が判断する。
- **関連チェックの違反の後のページ移動で、検証エラーの知らせを残すか消すかを、仕様が決めていない**（3.1 の表）。`EV-ORD-104` は直前の検索条件で移ると決めるが、共通メッセージ領域のエラーを次の操作で消すかは書かれていない。今のケース3 の実装は消す（`MovePage` の `ClearMessages`）。ケース1 にも同じ穴がある（ケース1 はモデルを要求ごとに作り直すので、持ち越しは起きにくい。今の実装は消える）。Web Forms は ViewState で持ち越しが起きやすい経路だが、仕様が決めていないので、この回はケースを作らず確かめていないまま残す。仕様の決定に上げるかは司令役が判断する。
