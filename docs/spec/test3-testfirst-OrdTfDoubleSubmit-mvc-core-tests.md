# テスト仕様（差分）：受注管理の二重送信の防止 OrdTfDoubleSubmit（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@90a6525（ブランチ proxy/ord-management。最初に起こしたのは 2f00255 で、段 1 の承認の後に **DEC-ORD-85 が足された 90a6525 へ追随した**〔TESTING.md 4 節。2f00255 からの差分は `LLD/Decisions/Orders.md` の DEC-ORD-85 の追加と `LLD/Decisions.md` の件数だけ。差分を見て確かめた〕。本文 `HLD/Common.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。食い違うときは決定記録が正。前の回〔OrdTfSubmitGuard。3a62475〕からの差分は `LLD/Decisions/Common.md` の `DEC-CMN-11` の追加と `LLD/Decisions.md` の件数だけで、この回に関わるのは `DEC-CMN-11` だけ。**本文は二重送信そのものを決めていない**〔`二重`・`多重`・`連打` を探して、`DEC-ORD-` の「在庫を二重に引く」の 1 か所〔別の話〕しか無いことを確かめた〕。フォームの送信の二重送信の防止は規約が決め、**出荷ダイアログの Ajax の送信は DEC-ORD-85 が決める**〔送信中は 2 回目を送らない〕）
規約：スキル `opentouryo-layer-p-mvc`（「MVC に無い Web Forms 専用の P層機能」の末尾：多重クリックの抑止。機能トランザクションを起動するフォームの送信は `onsubmit = "return Fx_OnSubmit();"`〔2 回目に `false`〕、script の検証で止めるときは検証の後に呼び `false` なら `preventDefault`、止めたときは呼ばない、Ajax は対象外）と、`docs/spec/cmn-framework.md`「画面共通」の日付の入力（送信を止める検証は送信の処理より先、止めたときは呼ばない）（VerifyCaTddForOT@815a7a7）。`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfDoubleSubmit.md`、`docs/plan/cmn-testfirst.md`
前の回のテスト仕様：[一覧](./test3-testfirst-OrdTf-mvc-core-tests.md)・[編集](./test3-testfirst-OrdTfEdit-mvc-core-tests.md)・[詳細](./test3-testfirst-OrdTfDetail-mvc-core-tests.md)・[送信の止め方](./test3-testfirst-OrdTfSubmitGuard-mvc-core-tests.md) ほか（承認・実装済み。**この文書はそれらの差分**で、書いていないケースは変えない）。形の参考：[ケース 1・3 の回](./test3-testfirst-OrdTfMessagesCase13-mvc-tests.md)（**期待は規約と仕様から起こした**。補助の中身を写すときは 2 章の表と 1 件ずつ突き合わせた）。決定のレポート：[test3-testfirst-OrdTfDoubleSubmit-mvc-core-decisions.md](./test3-testfirst-OrdTfDoubleSubmit-mvc-core-decisions.md)（司令役が書く）

対象：`SC-ORD-01`（受注一覧）・`SC-ORD-02`（受注詳細の削除）・`SC-ORD-03`（登録・編集の保存）のフォームの送信（ページの移動を伴う POST）と、`SC-ORD-04`（出荷ダイアログ）の確定・取消の送信（Ajax。`DEC-ORD-85`）。**新しい画面は作らない。**
範囲外：ケース 1・3、`wwwroot\js\touryo\common.js`・`Views\Shared\_Layout.cshtml` の変更（OpenTouryo の配布物・すべての画面に効く）、B層・SQL（変えない見込み。B層のテストは流さなくてよい）。

> **この回の根拠の ID**：「スキル opentouryo-layer-p-mvc：多重クリックの抑止」（上のスキルの該当節。根拠の列にこの名前で書く。規約〔`cmn-framework.md`〕に「MVC 二重送信の防止」の節は無い）、規約「送信を止めたら送信の処理を呼ばない」「送信を止めないときは送信の処理を呼ぶ」（前の回と同じ書き方）、操作の元のイベント（`EV-ORD-102`〔検索〕・`104`〔ページ移動〕・`105`〔並べ替え〕・`203`〔削除〕・`308`〔保存〕、`DEC-CMN-08`〔ページ番号の Enter〕）、`DEC-ORD-85`（出荷ダイアログの確定・取消の Ajax。送信中は 2 回目を送らない。`EV-ORD-402`・`403`）、`DEC-CMN-11`（項目単位の違反と直前の 0 件の知らせ）・`DEC-CMN-05`・`DEC-ORD-09`・`VAL-DATE`。**規約が決めること**：2 回目の送信で `false` を返して送信を止める（`return` が無いと処理中ダイアログを出すだけで止まらない）、止めないときは送信の処理を呼ぶ、止めたときは呼ばない。

## 0. 進め方の前提と、前の回から引き継ぐこと

- 作るのは、E2E の追加だけ（`MVC_Sample_Core\MVC_Sample.E2ETests\`）。P層の直し（`Views\OrdTf\Index.cshtml`・`Detail.cshtml`・`Edit.cshtml`・`wwwroot\js\app\ordtf-ship.js`〔出荷ダイアログ。DEC-ORD-85〕）は段 4。B層・SQL は変えない。
- テストのプロジェクト・アプリの起動（`dotnet run`。`AppHost.cs`）・ログイン・ブラウザ・日付の範囲（E2E 2198 年）・並行実行は、一覧の 1 章のとおり（新しいプロジェクトは作らない）。
- **テストのデータは、テストが自分で作って消す。** 顧客 K と受注は `TestData`（既存の `NewCustomer`・`NewOrdersSequence`・`NewOrder`・`NewDetail`。**足さない**）で作り、後始末は既存の `CleanUp`（顧客ごとに受注と明細を消すので、画面から作った受注も消える）。既存の行は書き換えない。始めと終わりに 受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件が同じか確かめる手順は計画に入れる（テスト仕様の範囲外）。接続先は RowVersion 付きの `Northwind2`。
- **2 回目が送られたときに起こること**（登録の二重の受注・削除の 2 回目の `ERR-NOTFOUND`）は、**テストが作った顧客・受注の中でだけ起こる**ようにする。段 2 で今の実装（2 回目が送られる）に流すと、顧客 K の受注が 2 件できる・同じ受注の削除が 2 回送られるが、後始末で消える。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）。この回で期待にする文言は、前の回までと同じ：「受注日は yyyy/MM/dd の形式で指定してください。」（`MsgFormat`）、「該当するデータがありません。」（`MsgNone`）、「受注 ID nnn を削除しました。」「受注 ID nnn を保存しました。」。
- **前の回から引き継いだこと**（[OrdTfMessagesCase13 の決定のレポート](./test3-testfirst-OrdTfMessagesCase13-decisions.md)「終わり 5」、[OrdTfSubmitGuard の決定のレポート](./test3-testfirst-OrdTfSubmitGuard-mvc-core-decisions.md)「終わり 4」）：
  - **送信を止めている間の確かめ方**：POST を `HoldPostsAsync` で遅らせ、止めている間のダイアログは `WatchProgressDialogAsync`（`MutationObserver` ＋ `ExposeFunction`）で確かめる（ロケータは移動の完了まで待つ）。`NoWaitAfter` は Playwright 1.63.0 で非推奨（CS0612 の警告）。**`#pragma` で消さない**（消すと検出器の要確認に当たる。警告は残る）。
  - **2 回目の押し方**（2 章に契約として書いた。実測済み）：1 回目の POST が route に出る（件数 1）のを待ってから、**画面の中央へスクロールして取っておいた位置を `page.Mouse.ClickAsync` で押す**（すぐ続けて押すと、予定中の送信の置き換えになり POST は 1 件のまま、`return` が無くても通る。下端の要素に隠れると押下が届かない）。
  - **環境**：ケース 2 は `dotnet run`（net10.0）で、MSBuild のノードが残って IIS Express が起動しない問題（`-nr:false`）は当たらない。**ビューを書き換えた直後の最初の画面が、5 秒の既定の待ち（`SetDefaultTimeout(5000)`）で時間切れになることがある**（ケース 1・3 の iisexpress の起動直後の実測。`dotnet run` では未確認）。段 2・段 4 で最初の画面が時間切れで 1 件落ちたら、流し直して合格するかを確かめ、環境の一時的な揺れかを報告に書く（テストの待ちを延ばして隠さない）。
  - **受け渡し**：レビュー役にはバックグラウンドの処理（grep など）を残させない。実装役は、E2E の全件を途中で止めずに流す（約 16 分〔段 2 の実測：247 件で 15 分 44 秒〕。道具の上限（10 分）を超えるので、テストのクラスで分けて流してよい）。**この段（段 1）ではテストを流さない。**

## 1. 洗い出し（受注管理のフォームと送信。ビューと script を読んで確かめた）

「ページの移動を伴う POST」だけが規約の対象。表の「今」は、HEAD のビュー・script の読み（段 2 で流して確かめる）。ただし出荷ダイアログ（Ajax）は規約の対象外で、`DEC-ORD-85` が決める（送信中は 2 回目を送らない）。

| 画面 | フォーム／送信 | 今の `Fx_OnSubmit` | 戻り値の扱い | ケース |
| --- | --- | --- | --- | --- |
| 受注一覧（`Views\OrdTf\Index.cshtml`） | `#OrdTfForm`（POST）。送信元は検索ボタン `#btnMain1`・Enter の暗黙の送信 `#btnSearchImplicit`・ページ移動 `#btnPageFirst`/`Prev`/`Next`/`Last`・ページ番号の Enter `#btnPageGo`・並べ替え `#sort*`。すべて画面の script の 1 つの `submit` の listener を通る | あり（`onsubmit` の属性は無い。listener の中で呼ぶ。**検索の分岐**は検証の後の最後に `Fx_OnSubmit();`、**検索以外の分岐**は `Fx_OnSubmit(); return;`） | **使っていない**（`false` でも `preventDefault` しない）。**2 つの分岐の両方**を直す必要がある | I-1（5 件の `TestCase`）、N-2 |
| 受注詳細（`Detail.cshtml`） | `#OrdTfDeleteForm`（POST。削除。送信元は `#btnMain1`。`onclick` の確認ダイアログが先） | **無い** | — | D-1・D-2・D-3 |
| 受注詳細・登録/編集（`Edit.cshtml`） | `#OrdTfEditForm`（POST。保存。送信元は `#btnMain1`。日付の検証の `submit` の listener がある） | **無い**（検証の listener だけ。前の回の G-7 は、止めたときにダイアログが出ないこと） | — | E-1・E-2・E-3（G-7 は今のまま） |
| 出荷ダイアログ（`Ship.cshtml`・`wwwroot\js\app\ordtf-ship.js`） | `#shipForm`（`onsubmit="return false;"`）。確定 `#shipMain1`・取消 `#shipMain2` は `fetch` の POST（Ajax。ページの移動を伴わない）。**押した回数だけ `fetch` が出て、送信中を示す印・ボタンの無効化は無い**（コードの読み。段 2 で流して確かめる） | 無い（規約の対象外：Ajax。**`DEC-ORD-85` が、送信中は 2 回目を送らないと決めた**） | — | A-1・A-2（4.5） |
| 帳票（`Report.cshtml`） | フォーム無し（種別の選択と戻るリンクだけ） | — | — | — |
| 一覧の行の出荷更新・詳細の出荷更新・編集の顧客・商品の補完 | `fetch` の GET（読むだけ） | — | — | — |
| `Home\Login`・`Crud1`・`Crud2` | 受注管理ではない（ログイン画面・OpenTouryo のサンプル。`Crud1`・`Crud2` は `onsubmit = "Fx_OnSubmit();"` で `return` 無し＝同じ形） | — | — | 範囲外（9 章） |

## 2. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 2.1 テストの補助（E2E。既存の `SubmitGuard.cs` に足す）

ケース 1 の `SubmitGuard.cs`（`MVC_Sample\MVC_Sample.E2ETests\`）と**同じ契約**。次を足す（既存の `WaitPastProgressDelayMs`・`HoldMs`・`ExpectNoProgressDialogAsync`・`HoldPostsAsync`・`WatchProgressDialogAsync`・`ExpectProgressDialogAsync` は変えずに使う）。

| 補助 | 内容 |
| --- | --- |
| `PostCounter`（入れ子のクラス）・`HoldAndCountPostsAsync(IPage page, int ms)`（`PostCounter` を返す） | `POST` の要求だけを `ms` ミリ秒待ってから通す（`RouteAsync("**/*", …)`。`GET` はすぐ通す。待つ間にページが閉じた例外は捕まえる）うえで、**route に入った `POST` の件数**を数える（`Interlocked`／`Volatile`）。「2 回目が送られたか」は、送信の前後で画面の移動が終わらないので、`page.Request` の発火ではなく route の通過で数える。`HoldPostsAsync` は、これを呼んで件数を捨てる形にしてよい（既存の呼び出しは変えない） |
| `ClickTwiceWhileSendingAsync(IPage page, string selector, PostCounter posts)` | **2 回目の押し方（実測済み）**。(1) ボタンが活性であること（`Expect(...).ToBeEnabledAsync()`）。(2) **画面の中央へスクロール**（`EvaluateAsync("e => e.scrollIntoView({ block: 'center' })")`）し、`BoundingBoxAsync()` で位置を取る（`ScrollIntoViewIfNeeded` で下端に出すだけだと、下端の要素に隠れて押下が届かないことがある）。(3) 1 回目を `ClickAsync(..., NoWaitAfter = true)` で押す。(4) **1 回目の POST が route に出る（`posts.Count` が 1 以上になる）まで待つ**（最大 3 秒の待ち合わせ。固定の待ちではない。出なければ「1 回目の送信の POST が出ていない」で落ちる）。(5) 取っておいた位置を `page.Mouse.ClickAsync` で押す（`ClickAsync`・`EvaluateAsync` は進行中の画面の移動の完了を待つので、応答の後の新しい画面を押してしまう。マウスの押下は移動を待たない） |
| `PressTwiceWhileSendingAsync(IPage page, string selector, string key, PostCounter posts)` | キーで送る操作（入力欄の Enter）の 2 回目。(1) 入力欄が見えていること。(2) 1 回目を `PressAsync(selector, key, NoWaitAfter = true)`。(3) 1 回目の POST が route に出るまで待つ（上と同じ）。(4) **`page.Keyboard.PressAsync(key)`**（フォーカスは入力欄のまま。`Keyboard` は画面の移動を待たない）。**キーボードで 2 回目が本当に送信を試みる（`submit` の listener が 2 回呼ばれる）ことは、段 2 で HEAD に流して確かめる**（POST が 2 件になれば効いている。効かなければ申告する） |

**止めた POST の間の操作**：1 回目を `NoWaitAfter = true` で行うため、`ClickAsync`／`PressAsync` の呼び出しごとに CS0612 の警告が出る。`#pragma` で消さず、そのまま残す。
順は、`HoldAndCountPostsAsync` → （`WatchProgressDialogAsync`：ダイアログを確かめるケースだけ）→ 操作 → 結果の確かめ（応答が届くまで待つ。`ToHaveCountAsync` などに 10 秒の待ち〔`slow`〕を渡す）→ **最後に `posts.Count`**。

### 2.2 待ち時間

`SubmitGuard` の定数のまま：応答の遅れ `HoldMs` = 3500 ms（処理中ダイアログの 2000 ms ＋ 余裕。`common.js` の `Fx_SetProgressDialog`）。応答が届くと新しい画面に替わるので、**応答の後のダイアログの有無は期待にしない**（前の回と同じ）。

## 3. 前の回のケースの変更（期待値の変更）

**無い。** 前の回までのケースは期待を変えない（足すだけ）。直した実装でも、そのまま通る（止めたときに項目の直下へ出す文言・直前の一覧を残すこと・止めない送信で処理中ダイアログが出ること・登録/編集/削除の振る舞い）。**特に `保存_形式違反で止めても処理中ダイアログは出ない`（G-7。今は `Edit.cshtml` が `Fx_OnSubmit` を呼ばないので通る）は、直した後も通る**（検証の後に呼ぶ作りにするため。これが落ちたら、検証より先に呼んでいる）。

## 4. 新しいケース（E2E）

共通の前提：`[SetUp]` でログインし、テストが入れたデータを使う。**ケースごとに `HoldAndCountPostsAsync(page, SubmitGuard.HoldMs)` で POST を遅らせ、件数を数える。**

### 4.1 受注一覧：送信中の 2 回目の送信は止める（`OrdTfScreenTests`）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| I-1 `送信_送信中の2回目の送信は止める`（`TestCase` 5 件：`検索ボタン`／`検索のEnter`／`次へ`／`並べ替え`／`ページ番号のEnter`） | スキル opentouryo-layer-p-mvc：多重クリックの抑止（2 回目の送信で `false` を返し、送信を止める。検索の分岐と、検索以外の分岐の両方）, EV-ORD-102（検索ボタン・Enter）・EV-ORD-104（次へ）・EV-ORD-105（並べ替え。保持された検索条件・手順 4）・DEC-ORD-04・DEC-ORD-19・DEC-CMN-08（ページ番号の Enter） | 顧客 K。`検索ボタン`・`検索のEnter`・`並べ替え`：K の受注 2 件（`NewOrdersSequence(k, 2, Start2198)`＝`ids`）。`次へ`・`ページ番号のEnter`：K の受注 21 件（20 件／ページなので 2 ページ） | `/OrdTf` を開き K を選ぶ（`次へ`・`ページ番号のEnter` は、K で検索して 1 ページ目〔20 行・`1 / 2 ページ`〕を出してから。**`並べ替え` は、K で検索して一覧に 2 行を出し、押す前の一覧が 2 行・既定の並び〔受注日の降順＝`ids[1]`, `ids[0]`〕であることを確かめてから**。根拠：EV-ORD-105 の入力「保持された検索条件」と手順 4、DEC-ORD-04・DEC-ORD-19）。`HoldAndCountPostsAsync(3500)` の後、対象を **2 回押す**：`検索ボタン`＝`#btnMain1`、`次へ`＝`#btnPageNext`、`並べ替え`＝`#sortOrderID`（以上は `ClickTwiceWhileSendingAsync`）。`検索のEnter`＝`#OrderDateFrom` に `2000-01-01` を入れて、その欄で Enter、`ページ番号のEnter`＝`#pageNo` に `2` を入れて、その欄で Enter（以上は `PressTwiceWhileSendingAsync`）。1 回目の応答は待たない | 応答が届くと結果が出る（`検索ボタン`・`検索のEnter`：一覧が 2 行・`#totalCount` = 「全 2 件」。`次へ`・`ページ番号のEnter`：`#pageInfo` = 「2 / 2 ページ」・一覧が 1 行。`並べ替え`：一覧の受注 ID の並びが `ids[0]`, `ids[1]`〔受注 ID の昇順。EV-ORD-105。`aria-sort` は期待にしない：DEC-ORD-16 は形を実装に任せる〕）。**そのとき、route を通った POST の件数 = 1**（2 回目は送られていない。`return`／`preventDefault` が無いと 2 になる） |

- 「1 回目の結果が出る」は、`false` を返しても 1 回目の送信が止まらないこと（`false` を返すのは 2 回目だけ）の確かめでもある。
- 処理中ダイアログ・マスクが残らないことの確かめ（`ExpectNoProgressDialogAsync`）は、前の回の G-1〜G-3 がある（止める経路）。この回の経路（2 回目を止める）では、応答の後に新しい画面に替わるので確かめない。
- 検索の分岐と検索以外の分岐は、listener の別々の行を通る（1 章の表）ので、**どちらも `TestCase` に入れる**（片方だけ直しても通らないように）。

### 4.2 受注一覧：項目単位の違反と直前の 0 件の知らせ（`DEC-CMN-11`。`OrdTfScreenTests`）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| N-2 `検索_項目の違反と0件の知らせが両方出る`（`TestCase` 2 件：`#OrderDateFrom`／`#OrderDateTo`） | 規約：同時に当たるメッセージ, DEC-CMN-11, DEC-CMN-05, DEC-ORD-09, VAL-DATE, EV-ORD-101 手順 7, DEC-ORD-03 | 受注の無い顧客 K | (1) `/OrdTf` を開き、`#CustomerID` で K を選んで検索（0 件）。(2) 続けて、対象の日付欄に入力途中の値（`DateInput.TypePartialAsync`）を入れて検索ボタンを押す（POST を記録しておく）。(3) 続けて、**`DateInput.RecordPosts(page)` で POST の記録を新しく始めてから**、対象の欄を空にして検索 | (1) 領域は行が 1 件：情報 `MsgNone`（`ExpectRowsAsync`）。(2) 領域は行が 1 件：**情報 `MsgNone` だけ**（エラーの行は無い。違反は領域に出ない。`MsgNone` は 1 行）。対象の欄の直下（`#OrderDateFromError` または `#OrderDateToError`）= `MsgFormat`、もう一方の直下は空。一覧は 0 行のまま、`#totalCount` = 「全 0 件」、`#pageInfo` = 「1 / 1 ページ」、ページ移動の 4 つが非活性。`#CustomerID` は K のまま、対象の欄は入力途中のまま（`IsBadInputAsync` = true）。**POST が 0 件**（スクリプトが止める。`ExpectNoPostAsync`）。(3) 領域は情報 `MsgNone` の 1 行、`#OrderDateFromError`・`#OrderDateToError` は空（直したので項目の直下は消え、0 件の知らせは当たり続ける）。**POST が 1 件送られ**（止められていない。(2) で止めたことと区別する）、応答の後に領域が情報 `MsgNone` の 1 行 |

- 前の回までに `検索_検証エラーと0件の知らせが両方出る`（関連チェックの違反。`DEC-CMN-10`）はある。**この回は項目単位の違反（`DEC-CMN-11`）**。
- **今の実装で最初から通る見込み**（違反は画面の script が止め、画面を読み直さないので、領域は直前のまま）。6 章の壊す確かめで、何かを見ていることを確かめる。

### 4.3 受注詳細：削除（`OrdTfDetailScreenTests`）

共通の前提：顧客 K の受注 2 件（`NewOrdersSequence(k, 2, Start2198)`）。`/OrdTf` を開き K で検索 → 1 行目の受注 ID を選んで詳細へ（既存の `OpenAndSearchAsync`・`ClickOrderIdAsync`）。削除する受注を `t`、残る受注を `r` とする。確認ダイアログ（`window.confirm`）は既存の `page.Dialog` のハンドラが承認する（`acceptDialog = true`）。

| ケース | 根拠 | 操作 | 期待 |
| --- | --- | --- | --- |
| D-1 `削除_送信中の2回目の送信は止める` | スキル opentouryo-layer-p-mvc：多重クリックの抑止（2 回目の送信で `false` を返し、送信を止める）, EV-ORD-203 | `HoldAndCountPostsAsync(3500)` の後、`#btnMain1`（削除）を `ClickTwiceWhileSendingAsync` で 2 回押す（確認ダイアログは 2 回とも承認される。**ダイアログの回数は期待にしない**：確認が送信の前〔`onclick`〕にあるので 2 回出うる）。1 回目の応答は待たない | 応答が届くと一覧が出る（`#orderList` が見える）。領域は情報「受注 ID t を削除しました。」の 1 行だけ（`ExpectRowsAsync`。K に受注 `r` が残るので 0 件の知らせは重ならない）。`#totalCount` = 「全 1 件」。**route を通った POST の件数 = 1**。受注 `t` は 0 件、`r` は 1 件（`TestData.CountOrders`） |
| D-2 `削除_承認すると送信され処理中ダイアログが出る` | 規約：送信を止めないときは送信の処理を呼ぶ（二重送信の防止を外さない）, EV-ORD-203 | `HoldAndCountPostsAsync(3500)` → `WatchProgressDialogAsync` → `#btnMain1` を `NoWaitAfter = true` で 1 回押す（確認は承認される）→ `ExpectProgressDialogAsync` → 結果を待つ | 応答を待つ間に `#AjaxProgressDialog` が body に足される（4000 ms 以内）。応答が届くと一覧が出て、領域は情報「受注 ID t を削除しました。」の 1 行。受注 `t` は 0 件 |
| D-3 `削除_確認を取り消したら処理中ダイアログは出ず_その後に承認すると削除される` | 規約：送信を止めたら送信の処理を呼ばない（確認の取消は送信を止める）, EV-ORD-203, 共通仕様 4 節（削除の確認） | `DateInput.RecordPosts(page)` で POST の記録を始める → 確認を**取り消す**（`acceptDialog = false`）→ `#btnMain1` を押す → 確認ダイアログが 1 回出たこと → `ExpectNoProgressDialogAsync` → `DateInput.ExpectNoPostAsync`。**その後**、`acceptDialog = true` にして、`HoldAndCountPostsAsync(3500)` → `#btnMain1` を 1 回押す（`NoWaitAfter = true`） | 取り消した後：`#orderId` は `t` のまま（詳細に留まる）・`#AjaxProgressDialog` と `.dialog-mask` が **3000 ms 待った後も 0 件**・受注 `t` は 1 件・POST が 0 件。承認した後：応答が届くと一覧が出て、領域は情報「受注 ID t を削除しました。」の 1 行、**POST の件数 = 1**、受注 `t` は 0 件（取り消しで送信済みの印が残らず、その後の送信が止められない） |

### 4.4 受注詳細（登録・編集）：保存（`OrdTfEditScreenTests`）

共通の前提：`NewCtx()`（顧客 K・L、担当者 E、配送業者 S、商品 P1・P2）。
- **登録**：`OpenNewAsync` → `RegisterAsync` と同じ入力（K・E・S、受注日 2198-03-05、要求納期 2198-04-01、送料 10、明細 2 行〔P1 数量 2・P2〕）まで行い、保存ボタンを押す直前で止める（`RegisterAsync` の入力の部分を補助に切り出してよい。**入力の内容は変えない**）。
- **編集**：`NewEditOrder(c)` の受注 `o` に明細 2 行（`NewDetail(o, c.P1, 100.00m, 12, 0.15f)`・`NewDetail(o, c.P2, 50.00m, 2, 0.25f)`）→ `OpenEditAsync(o)` → 明細が 2 行 → `#Freight` を `9` に変えて、保存ボタンを押す直前で止める。

| ケース | 根拠 | 操作 | 期待 |
| --- | --- | --- | --- |
| E-1 `保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する`（**登録**） | 規約：送信を止めたら送信の処理を呼ばない（送信済みの印を残さない）, VAL-DATE, DEC-CMN-05, DEC-ORD-30, EV-ORD-308 | 登録の入力まで行い、`#OrderDate` に入力途中の値（`DateInput.TypePartialAsync`）を入れて `#btnMain1` を押す → `#OrderDateError` が空でない → `ExpectNoProgressDialogAsync`（G-7 と同じ）。**その後**、`#OrderDate` に `2198-03-05` を入れて `#btnMain1` を押す（POST を、直す前に新しく記録し直す） | 止めた後：G-7 と同じ（ダイアログとマスクが 0 件）。直した後：保存が送られる（POST が 1 件）。詳細（`#detailList`）が出て、`#orderId` が採番され、領域は情報「受注 ID n を保存しました。」の 1 行。K の受注が 1 件（`TestData.CountOrdersOfCustomer`）。（止めた直後の `ExpectNoProgressDialogAsync` が「その後に操作できる」ことの根拠。応答の後のダイアログの有無は期待にしない） |
| E-2 `保存_正しい入力は送信され処理中ダイアログが出る`（`TestCase` 2 件：`登録`／`編集`） | 規約：送信を止めないときは送信の処理を呼ぶ（二重送信の防止を外さない）, EV-ORD-308 | 前提の入力まで行い、`HoldAndCountPostsAsync(3500)` → `WatchProgressDialogAsync` → `#btnMain1` を `NoWaitAfter = true` で 1 回押す → `ExpectProgressDialogAsync` → 結果を待つ | 応答を待つ間に `#AjaxProgressDialog` が body に足される（4000 ms 以内）。応答が届くと詳細（`#detailList`）が出て、領域は情報「受注 ID n を保存しました。」の 1 行（`登録`：n は採番された値で、K の受注が 1 件。`編集`：n = `o`・`#freight` = 「9.00」） |
| E-3 `保存_送信中の2回目の送信は止める`（`TestCase` 2 件：`登録`／`編集`） | スキル opentouryo-layer-p-mvc：多重クリックの抑止（2 回目の送信で `false` を返し、送信を止める）, EV-ORD-308 | 前提の入力まで行い、`HoldAndCountPostsAsync(3500)` の後、`#btnMain1` を `ClickTwiceWhileSendingAsync` で 2 回押す。1 回目の応答は待たない | 応答が届くと詳細（`#detailList`）が出て、領域は情報「受注 ID n を保存しました。」の 1 行（`編集`：n = `o`）。**route を通った POST の件数 = 1**。`登録`：K の受注が 1 件（2 回目が送られると 2 件になる。**件数の確かめは補助：主は POST の件数**。2 回目の POST は応答を 3500 ms 遅らせているので、応答の直後は DB にまだ無いことがある）。`編集`：保存が反映された（`TestData.GetOrder(o).RowVersion` = 2）。2 回目の検出は POST の件数で行う（楽観排他により、2 回目が送られても `RowVersion` は 2 のまま） |

### 4.5 出荷ダイアログ：送信中の 2 回目は送らない（`DEC-ORD-85`。`OrdTfShipScreenTests`）

**`DEC-ORD-85` の決定（2026-12-01）**：「送信中は 2 回目を送らない。**期待にするのは、送信が 1 件・在庫と出荷日が 1 回分だけ変わる・1 回目の結果だけが見えることまで**。ボタンの無効化か送信中の印か、処理中の表示を出すかは実装に任せる（テストの期待にしない）」。**期待はこの範囲だけ**（ボタンが `disabled` になること・処理中ダイアログが出ること・2 回目の押下で確認が出るかは見ない）。

共通の前提：`NewEs(...)`（顧客 K・配送業者 S0/S1・商品 P1/P2・受注 `e.O`）。一覧（K を検索）から `e.O` の出荷更新を押してダイアログを開く（`OpenFromListAsync`）。ダイアログを開いた**後**に `HoldAndCountPostsAsync(page, 3500)` を呼ぶ（開くのは GET で、数えるのは POST だけ）。

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| A-1 `出荷_確定の送信中の2回目の押下は送らない` | DEC-ORD-85, EV-ORD-402, OD-T5 | `NewEs()`（未出荷。在庫 P1 = 10・P2 = 5、受注 `e.O` は P1 数量 3・P2 数量 2） | ダイアログを開き、`FillShipAsync("2198-05-01", e.S1, "20")` → `HoldAndCountPostsAsync(3500)` → `#shipMain1` を `ClickTwiceWhileSendingAsync` で 2 回押す（1 回目の応答は待たない。確定では確認ダイアログは出ない） | 応答が届くと、ダイアログが閉じ（`ExpectDialogClosedAsync`）、一覧に領域は情報「受注 ID `e.O` の出荷情報を更新しました。」の **1 行だけ**（`ExpectListMessageAsync`。`ERR-CONFLICT` の行が無い＝**1 回目の結果だけが見える**）。**route を通った POST の件数 = 1**。在庫が 1 回分だけ変わる（P1 = 7・P2 = 3）、出荷日 = 2198/05/01、`RowVersion` = 2 |
| A-2 `出荷_取消の送信中の2回目の押下は送らない` | DEC-ORD-85, EV-ORD-403, OD-T5 | `NewEs(7, 3, Shipped0405, 7.25m)`（出荷済。在庫 P1 = 7・P2 = 3） | ダイアログを開き、`HoldAndCountPostsAsync(3500)` → `#shipMain2` を `ClickTwiceWhileSendingAsync` で 2 回押す（確認ダイアログは既存の `page.Dialog` のハンドラが承認する。**確認が出る回数は期待にしない**：2 回目の押下で再び出うる） | 応答が届くと、ダイアログが閉じ、一覧に領域は情報「受注 ID `e.O` の出荷を取り消しました。」の 1 行だけ（`ERR-CONFLICT` の行が無い）。**POST の件数 = 1**。在庫が 1 回分だけ戻る（P1 = 10・P2 = 5）、出荷日 = 空、`RowVersion` = 2 |

- 2 回目が送られると `RowVersion` が合わず `ERR-CONFLICT` になり、在庫・`RowVersion` は 1 回分のままなので、**在庫と `RowVersion` の確かめだけでは 2 回目を検出できない**。2 回目の検出は POST の件数と「`ERR-CONFLICT` の行が出ていないこと」で行う。
- **段 2 で確かめる点（この段では流さない）**：HEAD で、2 回目の応答（`ERR-CONFLICT` の HTML）が 1 回目の成功の表示の後にどう出るか（ダイアログの中に差し込まれるか、一覧に出るか、1 回目の移動で捨てられるか）。出方によって「1 回目の結果だけが見える」の確かめ（領域が 1 行）が HEAD で落ちる形が変わるので、**落ち方の例を報告に書く**。落ちる所は POST の件数に揃える（応答の出方に依らず落ちるのは件数）。HEAD で 2 回目が送られない（POST が 1 件のまま通る）なら、`ClickTwiceWhileSendingAsync` の押し方が効いていない可能性があるので申告する。結果は 6.1 章（2 回目の応答は 1 回目の移動で捨てられ、HEAD の A-1・A-2 は POST の件数だけで落ちる）。
- 確定は在庫を引き落とし、取消は戻す（`OD-T5`）。**テストが作った受注・商品だけを使う**（既存の商品の在庫は変えない）。

## 5. 期待値の変更の一覧（コミットのトレーラー用）

- **無い。** 前の回までのケースは変えない。`Expectation-Change:` は付けない。
- 足す（期待値の変更ではない）：I-1（5 件の `TestCase`）・N-2（2 件）・D-1・D-2・D-3・E-1・E-2（2 件）・E-3（2 件）。A-1・A-2（出荷ダイアログ）。メソッド 10 件・テスト ケース 17 件。`SubmitGuard.cs` に補助を足す。
- 前の回の `保存_形式違反で止めても処理中ダイアログは出ない`（G-7）に、確認を足す・変える必要は無い。

## 6. 段 2 で失敗する見込み（Red の確かめ方）

落ちるか通るかは見込みで書かず、HEAD の実装で流して確かめる（落ち方の例を報告に書く）。

- **失敗する見込み**：I-1（5 件。listener が `Fx_OnSubmit()` の戻り値を使わないので、POST が 2 件になる：`Expected: 1 But was: 2` の形）、D-1・E-3（2 件。`Fx_OnSubmit` が無いので、2 回目も送られる：POST が 2 件）、D-2・E-2（`Fx_OnSubmit` が無いので、処理中ダイアログが出ない：「処理中ダイアログが出ていない」）、**A-1・A-2**（出荷ダイアログに送信中の印が無いので、2 回目も送られる：POST が 2 件。コードの読み。2 回目の応答の出方は 4.5 の「段 2 で確かめる点」）。
- **最初から通る見込み**：N-2（違反は画面の script が止め、領域は直前のまま）、D-3（今は `Fx_OnSubmit` を呼ばないので、取り消しても何も残らない）、E-1（今は `Fx_OnSubmit` を呼ばないので、止めた後も直して送れる）。**最初から通ったケースは、実装を 1 か所ずつ一時的に壊して失敗を確かめ、戻す**（`TESTING.md` 4。壊した箇所・落ちたケース・**落ち方の例（`But was:` など実際の値）**・戻した後の全件の結果を、段 2 の報告に書く。壊し方が効かず別の形で壊れても「落ちた」になるので、落ち方が意図した壊し方の値かも見る。戻したファイルの更新時刻を今にしてから流す）。

  | 壊す箇所（案） | 落ちるべきケース |
  | --- | --- |
  | `Index.cshtml` の画面の script：検証が `bad` のとき、`e.preventDefault()` の前に `document.getElementById("messageArea").innerHTML = "";` を足す（違反の後に 0 件の知らせを消す） | N-2（2 件。(2) で領域の行が 0 件：期待は 1 件の情報） |
  | `Detail.cshtml` の削除ボタンの `onclick` の先頭に `Fx_OnSubmit();` を足す（確認より先に呼ぶ形：`onclick="Fx_OnSubmit(); return window.confirm(…);"`） | D-3（取り消した後、`#AjaxProgressDialog` が 1 件）。D-1・D-2 は呼ばれるので別の形で変わる（報告に書く） |
  | `Edit.cshtml` の `<form id="OrdTfEditForm">` に `onsubmit="return Fx_OnSubmit();"` を足す（止める script より先に呼ぶ形） | E-1（止めた後に `#AjaxProgressDialog` が 1 件）。前の回の G-7 も落ちる |

- 最初から通ったのに壊しても落ちないケースが出たら、そのケースは何も確かめていない（理由を報告する）。
- **段 4 の後の確かめ**：直した実装で全件が通る。今は最初から通る 3 件（N-2・D-3・E-1）は、段 4 でも通り続けることを見る（E-1・G-7 は、検証の後に呼ぶ作りが崩れると落ちる）。

### 6.1 段 2 の実際の記録（HEAD の実装で流した。壊した 3 つのビューは 1 か所ずつ戻し、更新時刻を今にして、退避した版と一致を確かめた）

- **書いたもの**：`SubmitGuard.cs` に `PostCounter`・`HoldAndCountPostsAsync`・`ClickTwiceWhileSendingAsync`・`PressTwiceWhileSendingAsync` を足し、I-1・N-2（`OrdTfScreenTests`）、D-1〜D-3（`OrdTfDetailScreenTests`）、E-1〜E-3（`OrdTfEditScreenTests`。`RegisterAsync` の入力の部分を `FillRegisterAsync` に切り出した。入力の内容は変えていない）、A-1・A-2（`OrdTfShipScreenTests`）を足した。テスト ケース 17 件。`NoWaitAfter` の CS0612 の警告は `#pragma` で消していない。
- **Red（HEAD）**：新しい 17 件のうち 13 件が失敗・4 件（N-2 の 2 件・D-3・E-1）が合格。E2E 全件は 247 件のうち失敗 13・合格 234（前の回までの 230 件はすべて合格。15 分 44 秒）。始めと終わりの DB の件数は同じ（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。最初の画面の時間切れは起きなかった。
- **落ち方**（すべてアサーションで落ちた）：
  - I-1（5 件。`検索ボタン`・`検索のEnter`・`次へ`・`並べ替え`・`ページ番号のEnter`）・D-1・E-3（2 件）・A-1・A-2：`2 回目の送信が止められていない（POST の件数）`、`Expected: 1 But was: 2`。結果の確かめ（一覧・詳細・領域の 1 行）は HEAD でも通り、最後の POST の件数で落ちた。
  - D-2・E-2（2 件）：`処理中ダイアログが出ていない（送信の処理が呼ばれていない）`（`Expected: same as <Task<bool>> But was: <Task+DelayPromise>`）。
- **壊す確かめ**（最初から通った 4 件）：

  | 壊した箇所 | 落ちたケース | 落ち方 |
  | --- | --- | --- |
  | `Index.cshtml` の `if (bad) { … }` に `document.getElementById("messageArea").innerHTML = "";` を足す | N-2（2 件） | `行の数が違う（期待 1：Info:該当するデータがありません。／実際 0：[]）` |
  | `Detail.cshtml` の削除ボタンの `onclick` の先頭に `Fx_OnSubmit();` を足す | D-3（D-2 は呼ばれるので通った。D-1 は HEAD のまま `But was: 2`） | `ExpectNoProgressDialogAsync`：`Locator expected to have count '0' But was: '1'` |
  | `Edit.cshtml` の `<form id="OrdTfEditForm">` に `onsubmit="return Fx_OnSubmit();"` を足す | E-1・前の回の G-7 | `ExpectNoProgressDialogAsync`：`Locator expected to have count '0' But was: '1'` |

  戻した後の全件：失敗 13・合格 234（上の Red と同じ。13 件は段 4 で通す）。
- **段 2 で確かめる点の結果**：
  - **キーの 2 回目**（`Keyboard.PressAsync("Enter")`）：効く。`検索のEnter`・`ページ番号のEnter` とも POST が 2 件になった（`submit` の listener が 2 回呼ばれた）。
  - **`Mouse.ClickAsync` と確認ダイアログ**：干渉しない。D-1・A-2 で、2 回目の押下の確認ダイアログも既存の `page.Dialog` のハンドラが承認し、POST が 2 件になった（押下が届いた）。ダイアログ（`position: fixed`）の中のボタン `#shipMain1`・`#shipMain2` も、画面の中央へのスクロールと位置の取得で押せた。
  - **出荷ダイアログの 2 回目の応答の出方**（確定で、2 回押した後の状態を 9 秒待って確かめる一時のテストで見た。**このテストは確かめた後に消した**）：POST は 2 件、ダイアログは閉じ、領域は「受注 ID n の出荷情報を更新しました。」の **1 行だけ**（`ERR-CONFLICT` は画面に出ない。1 回目の応答の移動〔`/OrdTf/Back`〕で捨てられる）、DB は 1 回分（`RowVersion` = 2・出荷日 2198/05/01・在庫 P1 = 7・P2 = 3）。したがって HEAD の A-1・A-2 は、結果の確かめは通り、**POST の件数だけで落ちる**（4.5 の見立てどおり）。

## 7. 仕様の決定（人に上げる）

| # | 仕様の ID | 問い | 選択肢 | 推奨と理由 | 影響するケース |
| --- | --- | --- | --- | --- | --- |
| D-1 | `DEC-ORD-85`（`EV-ORD-402`・`EV-ORD-403`・`DEC-ORD-53`） | 出荷ダイアログの確定・取消（Ajax）の送信中に、もう一度押したとき、2 回目の送信を止めるか | 1. 止める ／ 2. 止めない（楽観排他に任せる） ／ 3. 定めない | **決まった（`DEC-ORD-85`。1：送信中は 2 回目を送らない。期待にするのは、送信が 1 件・在庫と出荷日が 1 回分だけ変わる・1 回目の結果だけが見えることまで。NorthwindDbSampleSpec@90a6525。決めた者：代行）** | A-1・A-2（4.5）を足した |

**D-1 は決まった（`DEC-ORD-85`）。ほかに人に上げる仕様の決定は無い。** 受注一覧・削除・保存の二重送信の防止は、規約（上のスキル）が決める（「機能トランザクションを起動するフォームの送信は `return Fx_OnSubmit()`」）。`DEC-CMN-11` は決まっている。

## 8. 実装の決定（人に上げない）

- 直し方は実装役が段 3 の計画で決める。例：受注一覧は listener の `Fx_OnSubmit()` の戻り値が `false` なら `e.preventDefault()`（検索の分岐と検索以外の分岐の両方）。受注詳細（削除）・登録/編集（保存）は、`onsubmit` の属性に `return Fx_OnSubmit();`（削除）／検証の `submit` の listener の最後（保存。検証で止めるなら `preventDefault` して `Fx_OnSubmit` を呼ばない）。**テストは直し方に依らない**（`#AjaxProgressDialog` の有無と、POST の件数と、結果だけを見る）。
- 直す範囲は `Views\OrdTf\Index.cshtml`・`Detail.cshtml`・`Edit.cshtml`・`wwwroot\js\app\ordtf-ship.js`（出荷ダイアログ。`DEC-ORD-85`）（`common.js`・`_Layout.cshtml` は直さない）。削除は確認（`onclick` の `confirm`）が送信の前にあり、取り消されたら送信しない（`Fx_OnSubmit` を呼ばない）作りのまま。
- 削除・保存のフォームで、2 回目の押下が確認ダイアログを再び出すかは、**実装の決定とし、定めない**（テストは回数を見ない）。理由：HLD/Common.md 4 節「削除操作は必ず確認ダイアログを挟む」は、削除を実行する操作の前に確認を挟むことを求める。送信中の 2 回目の押下は、`false` が返って送信されない（削除の操作にならない）ので、確認が再び出ても出なくても、確認なしに削除が実行されることはない。
- 出荷ダイアログ（`ordtf-ship.js` の `post()`）の 2 回目の止め方（ボタンの無効化・送信中の印・処理中の表示）は、**`DEC-ORD-85` が実装に任せた**。段 3 の計画で決める（テストは見ない）。直す範囲に `wwwroot\js\app\ordtf-ship.js` を足す。
- 待ち時間（3000 ms・3500 ms・4000 ms・最大 3 秒の待ち合わせ）は `SubmitGuard.cs` の定数・補助にする（`common.js` の 2000 ms を根拠とするコメントを付ける）。

## 9. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| サーバ側の項目単位の違反（スクリプトを使わない送信）と 0 件の知らせ | 画面の操作では起こらない（入力途中の値・形式に合わない値はスクリプトが先に止める。止めると POST は出ない）。`DEC-CMN-11` のうち、利用者が見るのはスクリプトが止める経路で、N-2 が確かめる |
| 受注一覧の `btnPageFirst`・`btnPagePrev`・`btnPageLast`・`btnPageGo` の 2 回目の送信（個別） | `次へ`・`ページ番号のEnter` と同じ listener の同じ分岐を通る。I-1 の `TestCase` で、検索の分岐（`検索ボタン`・`検索のEnter`）と検索以外の分岐（`次へ`・`並べ替え`・`ページ番号のEnter`）の両方を、送信元の種類（ボタン・Enter）を変えて通している |
| 編集・登録の保存の確認ダイアログ・キャンセル（`#btnCancel`） | 保存の POST ではない（遷移だけ。`location.href`）。フォームの送信ではない |
| `Home\Login`・`Crud1`・`Crud2`・読むだけの `fetch`（一覧・詳細の出荷更新を開く GET、編集の顧客・商品の補完） | 受注管理の範囲外・読むだけ。次の「気付いたこと」に書く |

## 10. 気付いたこと（この回の範囲外。報告に書く）

- **`Crud1`・`Crud2`（OpenTouryo のサンプル。受注管理ではない）の `onsubmit = "Fx_OnSubmit();"` は `return` が無く**、受注一覧の直す前と同じ形（処理中ダイアログを出すだけで 2 回目を止めない）。スキル `opentouryo-layer-p-mvc` も「配布サンプルは `return` が無い（実測）」と書いている。この回は受注管理だけを対象とするので触れない。
- **ケース 1・3 の受注詳細・編集・削除**（あれば）の二重送信の防止は、この回の範囲外（対象の仕様「範囲外」：ケース 1・3 を最新の仕様に合わせる直しは次の回）。ケース 1 の受注一覧は 8 回目で `return Fx_OnSubmit();` に直した。
- 段 1 の洗い出しで、`Edit.cshtml` の日付の検証の listener は `e.preventDefault()` だけで、検証の後の `Fx_OnSubmit` を足すときに、**listener の順**（`onsubmit` の属性より listener が後に動く）に注意が要る。属性に `return Fx_OnSubmit();` を付けると、検証より先に動く（G-7・E-1 が見張る）。
