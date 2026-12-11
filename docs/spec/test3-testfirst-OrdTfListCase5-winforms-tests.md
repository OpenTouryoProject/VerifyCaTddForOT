# テスト仕様：受注一覧（ケース 5：WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）OrdTfListCase5

起こした仕様の版：NorthwindDbSampleSpec@5a118fa（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた）。本文 `HLD/Common.md`・`LLD/EventSpec/Orders.md`（`EV-ORD-101`〜`105`）・`LLD/UI_ElementsAndEventList/Orders.md`（`SC-ORD-01`）・`LLD/TableSchema/Orders.md` と、決定記録 `LLD/Decisions/Common.md`（`DEC-CMN-01`〜`17`）・`Orders.md`（`DEC-ORD-01`〜`103`）を合わせて読んだ。食い違うときは決定記録が正。**実装の記録 `LLD/ImplementationNotes` はテストの根拠にしていない（読んでいない）**。
規約：`docs/spec/cmn-framework.md` の「画面共通」「WindowsForms」「データベース」（VerifyCaTddForOT@e2e3050）。スキル `opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`・`opentouryo-transmission`・`opentouryo-p-call-business`・`opentouryo-richclient-async`。`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfListCase5.md`、`docs/plan/cmn-testfirst.md`。
参考にしたテスト仕様（**形の参考だけ。期待は仕様と規約から起こした。写したところは、このケースの表と 1 件ずつ突き合わせた**）：ケース 1 の [受注一覧](./test3-testfirst-OrdTf-mvc-tests.md)・[最新の仕様への追随（並べ替え・ページ番号）](./test3-testfirst-OrdTfListCase13-mvc-tests.md)・[メッセージの重なり](./test3-testfirst-OrdTfMessagesCase13-mvc-tests.md)・[条件クリア](./test3-testfirst-OrdTfComplete-mvc-tests.md)。決定のレポート：[test3-testfirst-OrdTfListCase5-decisions.md](./test3-testfirst-OrdTfListCase5-decisions.md)（司令役が書く）。**規約の決定 1〜4（このレポートの「決定 1」〜「決定 4」。代行が GO を選んだ。`cmn-framework.md` は変えない）をこの仕様に反映した**：根拠は「決定 1」〜「決定 4」と書く（決定 1＝共通メッセージ領域、2＝多重クリックの抑止、3＝日付の入力、4＝納期遅延の強調）

対象：`SC-ORD-01`（受注一覧。`I01`〜`I08`・`B01`・`B02`・`B05`）、`EV-ORD-101`〜`105`、画面共通（フッタのメインボタン・共通メッセージ領域）、規約「WindowsForms」（初期画面の振り分け・画面端のサービス論理名のドロップダウン）。**Windows Forms の画面の E2E の書き方（1 章）を、この回で決める。**
範囲外：ケース 1〜3、受注一覧に無い画面（詳細・編集・出荷・帳票）とそこへの遷移（`SC-ORD-01-B03`・`B04`・「操作」列・受注 ID の選択・`EV-ORD-106`〜`108`）、一覧状態の復元（`EV-ORD-101` 手順 3 の保持された状態・`DEC-ORD-19`・`23`・`28`・`51`・`DEC-CMN-17`）、B層・SQL の変更、WCF（`protocol="4"`）、Web の E2E。

> **この回の根拠の ID**：`EV-ORD-101`〜`105`、`SC-ORD-01-I01`〜`I08`・`B01`・`B02`・`B05`・`I06` の列の表、共通仕様 3 節（金額）・4 節（日付・空値・ページング・メッセージ表示・項目単位のエラー）、`DEC-CMN-04`・`05`・`08`・`10`〜`13`・`15`・`16`、`DEC-ORD-02`・`03`・`04`・`06`・`17`、規約「画面共通」（フッタのメインボタン 5 つ・同時に当たるメッセージをすべて出す）・「WindowsForms」（`MyBaseControllerWin` の BaseForm のフッタ・初期画面の選択ダイアログ・画面端の論理名のドロップダウン）。B層で確かめる決定（`DEC-CMN-02`・`03`、`DEC-ORD-07`・`08`・`15`・`27` など）は、B層のテスト（`Shared\WSServer_sample.Tests\`）が守っている。
> **決まっていること（テストの前提）**：`EV-ORD-105` 手順 1（選んだ列が現在の列と同じなら方向を反転、異なれば当該列の昇順）・2（合計金額・状況・操作は対象外。選んでも処理しない）・3（ページを 1 に戻す）・4（保持された検索条件と新しい並べ替えで検索し直す）。**手順 3・4 は、並べ替えをサーバの検索で行うことを決めている**（ページを 1 に戻して、保持された条件で 20 件を取り直す。`DataGridView` の既定の並べ替え〔画面に出ている 20 行だけを並べ替える〕では、手順 3・4 を満たせない。3.1）。`DEC-CMN-08`：並びは「先頭・前・［ページ番号］・次・末尾」、入力欄には今のページ番号、番号を入れて Enter でそのページへ（検索条件・並び順を保つ）、整数で総ページ数より大きければ最終ページ・1 未満なら 1 ページ目、空・整数でない値は移らず入力欄を今のページ番号に戻す（メッセージは出さない）。`DEC-CMN-09`（整数の範囲：全角・空白・`+`・先頭の 0）は定めない（期待にしない）。`DEC-CMN-12`：前の検索のエラーは、次の操作（ページ移動・ページ番号の入力・並べ替え）の応答で出さない。`DEC-CMN-13`：ページが 1 つ以下でも入力欄は活性、0 件で Enter したら 0 件の知らせ・「全 0 件」・「1 / 1 ページ」・入力欄 1。`DEC-CMN-15`：0 件で空・整数でない値を Enter しても同じ。`DEC-CMN-16`：条件クリアの応答に前の検索のエラーを出さない。

## 0. 進め方の前提

- 作るのは、**E2E だけ**（`WS_sample\WSClient_sample\WSClientWin_sample.E2ETests\`。新しいプロジェクト）。P層（`WSClientWin_sample` の受注一覧の Form・BaseForm・選択ダイアログ・`Program.cs`）と、ホスト側の名前解決の足し込み（2.4）は段 4。**B層・SQL・`Shared\` は変えない**（B層のテストは流さなくてよい。変えたら、B層のテストを net10.0 → net48 の順に全件流す）。
- 画面の E2E は、画面の振る舞い（表示・活性・条件を保つ・ページ・メッセージ・クリア）だけを確かめる。B層で確かめることは繰り返さない（抽出条件・並び・金額の計算・状況の判定・日付の検証の細目〔`DEC-ORD-09`〕は B層のテスト）。
- **テストのデータは、テストが自分で作って消す**。`TestData`（`MVC_Sample.E2ETests\TestData.cs` と同じ契約：`NewCustomer`・`NewEmployee`・`NewShipper`・`NewOrder`・`NewOrdersSequence`・`CleanUp`）を、接続文字列の読み先だけ**ホスト（`ASPNETWebService`）の `Web.config` の `connectionStrings`**にして置く。既存の行は書き換えない。始めと終わりに 受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21・受注 ID の最大 11077 が同じか、`scripts/db-counts.ps1` で確かめる（計画の手順。接続先は RowVersion 付きの `Northwind2`。ホストの `Web.config` で確かめる）。
- **日付の範囲は、このケースの E2E だけ 2197 年**（B層のテストは 2199 年、Web の E2E は 2198 年。既定の並びは受注日の降順なので、2199・2198 年の行は 2197 年の行より上に来る。年を分けても、条件なしの先頭ページは押し出し合う）。**I-2・CL-* は条件なしの一覧を読むので、受注を足すほかのテスト（B層・Web の E2E・ほかの E2E クラス）と並行して流さない**（流し方の決まりの「1 回だけ流す」で守る。顧客を絞るケースは、年を分ければ並行しても影響されない）。`Start2197` = `2197/01/01`。
- **期待値の変更は無い**（新しいケースだけ。5 章）。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgNone` = 「該当するデータがありません。」（`EV-ORD-101` 手順 7）、`MsgFormat` = 「受注日は yyyy/MM/dd の形式で指定してください。」、`MsgRelation` = 「受注日の開始は終了以前を指定してください。」。
- **一覧の並びは、行の受注 ID の並び**で見る（`OrderIds()`）。
- **押す前の表示と期待が同じになる確かめは作らない**（1.5。古い画面を見て通らないよう、押す前に別の状態にしておく）。

## 1. Windows Forms の画面の E2E の書き方（FlaUI・UIA3。後でスキルにできる形）

実際に起動した exe を、UI オートメーション（UIA）で外から操作する。Web の E2E（`opentouryo-test-e2e-web`）の Windows Forms 版である。**FlaUI の API の細部は、段 2 で実測して確かめ、書き換える**（1.8。見込みの所は「見込み」と書いた）。

### 1.1 構成（固定）

| 項目 | 決まり |
| --- | --- |
| テストのプロジェクト | **`WSClientWin_sample.E2ETests`**（`WS_sample\WSClient_sample\` の下。net48・SDK 形式 csproj。**sln には加えない**。Web の E2E と同じ） |
| パッケージ | `NUnit` 4.6.1・`NUnit3TestAdapter` 6.3.0・`Microsoft.NET.Test.Sdk` 18.10.1（Web の E2E と同じ版）。**`FlaUI.Core` 5.0.0・`FlaUI.UIA3` 5.0.0**（nuget.org の最新。2026-12-10 に確かめた。段 2 で restore して合うか確かめ、合わなければ 4.0.0）。データの準備に `Microsoft.Data.SqlClient` 7.0.0・`System.Security.Cryptography.Pkcs` 10.0.13（Web の E2E と同じ版） |
| 参照 | **クライアントのプロジェクトも OpenTouryo の DLL も参照しない**（外から操作するだけ） |
| 根拠 | `[Basis("<仕様の ID>")]`。属性は `QualityAttributes.cs`（B層のテストと同じ形。名前空間だけ変える） |
| 組み立て | テストは**クライアントもホストも組まない**。先に msbuild で組む：`WSClientWin_sample.csproj`・`ASPNETWebService.csproj`（`-restore -nr:false`。ノードを残さない）。テストのプロジェクトも msbuild で組み、`dotnet test <csproj> --no-build` |
| クラスの分け方 | 全件の時間を見て分ける。**案：`OrdTfScreenTests`（E・I・Q・G）・`OrdTfPagingTests`（P）・`OrdTfSortTests`（W）・`OrdTfClearMessageTests`（CL・N）**。1 回 2 分ほどに `--filter` で分けられる大きさにする（流し方は決まり文句のとおり） |

### 1.2 アプリの起動と停止（テストが起動し、テストが起動したプロセスだけを止める）

3 つのプロセスを扱う。**止めるのは、テスト自身が起動した `Process`（PID を覚えたもの）だけ。名前（`iisexpress`・`WSClientWin_sample`）で探して止めない**（ほかの IIS Express・ほかのセッションの exe を止めない）。

| プロセス | 起動 | 待ち合わせ | 停止 |
| --- | --- | --- | --- |
| **ホスト**（`ASPNETWebService`。IIS Express） | `[SetUpFixture]` の `[OneTimeSetUp]` で 1 回。`iisexpress.exe /path:"<ASPNETWebService のフォルダ>" /port:8095 /clr:v4.0`（`UseShellExecute = false`。**`OT_RESOURCE_ROOT` を `ProcessStartInfo.EnvironmentVariables` に明示で入れる**）。起動の前に、**8095 が使われていないことを確かめ、使われていたら失敗**させる（古いホストが 200 を返して古いビルドに通るのを防ぐ） | `GET http://localhost:8095/test`（`FxController` の疎通テスト用）が 200 を返すまで（上限 3 分） | `[OneTimeTearDown]` で `Kill()` の後に `WaitForExit` |
| **中継**（テストが持つ。`HttpListener` で `http://localhost:8096/` を待ち受け、ホストの `8095` へ転送） | 同じ `[OneTimeSetUp]`。**クライアントの接続先は中継**（2.4 の論理名の URL = 中継）で、**すべてのケースの通信が中継を通る**。要求の件数（`Received`＝受信、`Completed`＝応答を返し終えた）を数える。**要求を一定時間止めておく（`Hold(ms)`）・止めない**を切り替えられる（止めるのは X-* だけ） | 8096 が使われていないことを確かめる | `[OneTimeTearDown]` で止める。件数は、画面が更新された印の待ち（1.5）と、「何も送られない」の確かめ（W-3）に使う |
| **クライアント**（`WSClientWin_sample.exe`） | **各テストの `[SetUp]` で起動**（窓・入力・画面の状態を持ち越さない）。`Process.Start(psi)` で起動し、PID を覚える（`WorkingDirectory` = exe のフォルダ。`OT_RESOURCE_ROOT` と `OrdTfDefaultTransmission` を環境変数に入れる。FlaUI の `Application` は使わない：後始末を自分の PID だけにするため） | 1.3・1.5 | `[TearDown]`：まずメイン窓を閉じる（`Close()`）→ 数秒（条件の待ち）で終わらなければ、**その `Application` の PID だけ `Kill`**。`Application.Dispose()`。残った窓（例：開いたままの選択ダイアログ）も同じ PID の中で閉じる |

- **クライアントの起動の順**：スプラッシュ → ログイン（`Login`。`textBox1` に利用者名、`btnButton1` 「ログイン」）→ **初期画面の選択ダイアログ**（規約「WindowsForms」。2.1）→ 選んだ画面。**テストは、窓を出現順の「最初の窓」で取らず、AutomationId（`Login`・`SelectScreenDialog`・`OrdTfList`・`Form1`）の窓を、条件で待って取る**（スプラッシュ・ログイン・選択ダイアログが順に出る）。
- **ポート**：ホスト 8095・中継 8096（Web の E2E の 8090・8091 と分ける。使用中なら失敗）。
- **ホストが先、クライアントが後**。**受注一覧の初期表示は、E2E 用の論理名（`ordTfWebApi`。2.4）で走る**（2.5 の実装の決定：起動の構成で既定の論理名を指定する）。`OpenOrdTfAsync()` は、選択ダイアログで受注一覧を開き、**起動から初期表示までに中継の完了件数が 1 以上増えたこと**を確かめて返す（InProcess〔`ordTfInProcess`〕で初期表示が出る作りを落とす。クライアントは `WSServer_sample` を参照し接続文字列も持つので、中継を通らなくても一覧は出てしまう）。

### 1.3 要素の探し方

- **AutomationId = コントロールの `Name`**（実測で確かめた：1.8 の 1）。**要素は名前で探す。表示の文字・位置・順序では探さない**（キャプションを直すだけで壊れるため）。`window.FindFirstDescendant(cf => cf.ByAutomationId("btnMain1"))`。
- 窓：`automation.GetDesktop().FindFirstChild(cf => cf.ByProcessId(pid).And(cf.ByAutomationId("OrdTfList")))` を **`Retry.WhileNull`（条件の待ち。上限つき）**で取る。
- 見つからない要素は、**Red の理由が「要素が無い」と分かる形で失敗**させる（`Assert.Fail("要素が無い：btnMain1")`。例外の `NullReferenceException` で落とさない。Red は `Expect` 相当の失敗で見る）。**「要素が無い」の確かめは、操作の前に 1 回、`Is.Not.Null` で行う**（Web の「操作の前に `Expect` で在ることを確かめる」と同じ）。
- 列見出し・行・セルは、`DataGridView` の UIA（Grid・Table パターン）で読む（1.4）。

### 1.4 操作と読み取り（UIA のパターンを使う）

| することと | 使うもの | 注意 |
| --- | --- | --- |
| 文字の入力（`txt*`） | **`ValuePattern.SetValue`**（FlaUI の `TextBox.Text = …`）。入れた後、値が入ったことを読んで確かめる | キーの模擬で 1 文字ずつ打たない |
| ボタンを押す | **`InvokePattern.Invoke()`**（通常の操作）。送信中の 2 回目の操作（X-*）だけ、**`PostMessage`（`WM_LBUTTONDOWN`・`WM_LBUTTONUP`）でコントロールの画面上の点を押す** | **実測（1.8 の 2・9）**：同期呼び出しのクライアントでは、`Invoke` は呼び出しの間ブロックする（戻ったときには呼び出しが終わっている）。ブロック中は UIA の読み取り（`IsEnabled` など）も塞がる。ブロック中の `Invoke` は別スレッドから出せるが、ほかのスレッドの 2 回目も続けて実行される。`Mouse.Click` は直ちに戻るが、ほかの窓に隠れると届かない。**メッセージの送付は、UI が塞がっていてもキューに積まれ、非活性のコントロールには反応しない**（押せないものは押せない）ので、X-* の 2 回目は `PostMessage` にする |
| ドロップダウン（`ddl*`）の選択 | **ExpandCollapse で開く → 子の `ListItem`（表示の文字が一致するもの）へ `SelectionItem.Select()` → 閉じる**。選んだ後に選択の文字（要素の `Name`）を読んで確かめる | **実測（1.8 の 4）**：`AsComboBox().Select`・`Items`・`Value.SetValue`・矢印キーは選択を起こさない。上の手順は `SelectedIndexChanged` を起こす。`DropDownList`（文字を打ち込めない）の作りに限る（2.1） |
| 値を読む | ラベル・テキストボックス：`Name`／`Value`。ドロップダウン：選択の文字・選択肢の一覧 | 一覧の文字は表示のままの文字列（`yyyy/MM/dd`・`#,##0.00`） |
| 一覧（`dgvOrderList`）を読む | **列見出し**：Table パターンの `ColumnHeaders`（Header 要素の `Name`）。**行・セル**：`dgvOrderList` の子（`ROLE_SYSTEM_ROW`）の **LegacyIAccessible の `Value`**（`;` 区切りの全セルの文字。NULL は `(Null)`）。セルの読み取り専用は、セル（`ROLE_SYSTEM_CELL`）の legacy の状態 `STATE_SYSTEM_READONLY`。選択は `STATE_SYSTEM_SELECTED` | **実測（1.8 の 3）**：`AsDataGridView()` は NullReference、Grid の `GetItem(r, c)` は ElementNotAvailable で使えない（`RowCount`・`ColumnCount` は使える）。子孫の一部は `PropertyNotSupported` を投げるので、読みは try で囲む。20 行の読みは 約 30 ms。**画面の外の行（スクロールの先）**は、段 4 の実画面で確かめる（実画面は 20 行が一度に見える高さにする：2.5） |
| 列見出しを選ぶ | 見出しの要素（見出しの `Name` の表示名で見つける。列の `Name` は UIA に出ない見込み。出れば AutomationId `col<列>` を優先）の**画面上の中心へ `PostMessage` でクリック**（`dgvOrderList` のウィンドウへ、クライアント座標に直して `WM_LBUTTONDOWN`・`UP`） | **実測（1.8 の 3）**：見出しの `Invoke` は `ColumnHeaderMouseClick` を起こさない。`Mouse.Click`（実マウス）は起こすが、ほかの窓に隠れると届かない。`PostMessage` は届き、`ColumnHeaderMouseClick` を起こす。**仕様のトリガーが「列見出しの選択」**（`EV-ORD-105`） |
| ページ番号の Enter | **`PostMessage` で `txtPageNo` へ `WM_KEYDOWN`・`WM_KEYUP`（`VK_RETURN`）**。メッセージ ループを通るので、**既定ボタンの処理も起こる**（検索ボタンに取られれば P-2・P-5 が落ちる） | **仕様が Enter を決めている**（`DEC-CMN-08`）。**実測（1.8 の 5）**：`Focus()` ＋ `Keyboard.Type(ENTER)` は `KeyDown` が届いたが、フォーカス・前面に頼る。`PostMessage` は同じ `KeyDown` を起こし、前面・フォーカスに頼らず、UI が塞がっていても積まれる |
| 活性 | `IsEnabled` | |
| 左右の並び | `BoundingRectangle` の Left の大小・上下がほぼ同じ | |
| 描画の色（決定 4・Q-10） | **`PrintWindow`（`PW_CLIENTONLY`＋`PW_RENDERFULLCONTENT`）で `dgvOrderList` 自身に描かせて写し取る**。範囲内の**最頻の色**を比べる | **実測（1.8 の 7）**：隠れていても自分の描画だけが写る（画面の写し取りと違う）。それでも、**窓を最前面にし（`SetWindowPos` TOPMOST ＋ `SetForegroundWindow`）、選択行が無いこと・状況のセルの中心の点の窓（Win32 の `WindowFromPoint`。呼ぶ間だけスレッドの DPI の扱いを per-monitor にする。UIA の `FromPoint` は使わない：1.8 の 10）が、クライアントのプロセスの `dgvOrderList`（かその子）であること（隠れていない）を Assert で確かめてから写し取る**（2.5・Q-10。仕様の条件）。比べるのは相対（色は決め打ちしない）。実測（プローブ画面）：背景色を付けた行は他の行と違う最頻の色（淡いピンク／白）、選択行は灰色になる |

- **マウス・キーボードの模擬は、仕様がキー操作・見出しの選択を決めているときだけ**（Enter・列見出し）。ほかは UIA のパターン。
- **窓の前面・フォーカスに頼らない操作を第一にする**（人がデスクトップを触ると、模擬の操作が揺れる。1.7）。

### 1.5 待ち（固定の時間を待たない）

- **`Thread.Sleep` を使わない。** 待ちは条件（`FlaUI.Core.Tools.Retry.WhileNull`・`WhileFalse`・`WhileTrue`。上限つき）か、NUnit の `Assert.That(() => …, Is.EqualTo(…).After(10000, 100))`（遅延評価の条件の待ち。見込み。段 2 で確かめる）。
- **サーバの呼び出しの後は、画面が変わった印を待つ。** 順は（**サーバを呼ぶ操作に限る**。下の「呼ばない操作」を除く）：(1) 操作の前に**中継の完了件数 `n` を読む** → (2) 操作 → (3) **中継の完了件数が `n + 1` になるのを待つ** → (4) **期待する最終の状態**（一覧・ラベル・メッセージ）を条件で待つ。
- **中継の完了の待ちを当てる操作・当てない操作**（仕様が「サーバを呼ぶ」と決めた操作だけに当てる。P層で済ませてサーバを呼ばない作りも仕様に合う）：
  - **当てる**（`n + 1` を待つ）：検索が通るとき（検証エラーでないもの）、条件クリア、ページ移動のボタン、整数のページ番号の Enter でページが変わるとき（P-2・P-3・P-5・P-7・N-3 の `ページ番号`）、並べ替え（見出し）。
  - **当てない**（完了件数を待たない・件数の増減を期待にしない）：検証エラーになる検索（`MsgRelation`。EV-ORD-102 手順 1）、整数でない値・空のページ番号の Enter（P-4・P-11）、1 ページで範囲外の Enter（P-10）、0 件での Enter（P-9）、不可の列の見出し（W-3。送られないことが期待）。これらは、**押す前と違う最終の状態を条件で待つ**（メッセージの行が出る・`txtPageNo` が入れた値から戻る・1 ページ目の値に詰まる）。
  - 表の「操作」で、検証エラーの検索（Q-5・Q-6・G-4・P-6・W-8・N-1(2)・N-3・N-4・CL-1(3)・CL-4 `関連チェック`）の段は「当てない」側。待つ印はメッセージの行（種類・文言）。
- **送信中の 2 回目の操作（X-*。決定 2）**：中継で 1 回目の応答を `HoldMs`（3500 ms）止める → 1 回目を**メッセージで押す**（`PostMessage`。押す位置・ウィンドウ ハンドルは、止める前に読んでおく）→ 中継の受信件数が `n + 1` になるのを待つ（Assert の `After`）→ **同じメッセージでもう 1 回押す**（**押す前の `IsEnabled` の確認はしない**：**1.8 の 9 の実測で、UI スレッドが同期呼び出しで塞がっている間は UIA の読み取りも塞がり、「押す直前に読む」ことができない。メッセージは、UI が塞がっている間キューに積まれ、呼び出しが終わってハンドラが戻った後に処理される。処理の時点で非活性なら反応しない**。防ぎ方は、**呼び出しの間に積まれた操作が、呼び出しの後に送られない作りでなければならない**（「非活性にする → 呼ぶ → 活性に戻す」だけでは、積まれた 2 回目が活性に戻った後に処理されて送られ、テストが落とす：決定 2。手段は実装に任せる）。期待は「送信が 1 件」だけ。ページ番号は `txtPageNo` へ Enter のメッセージ）→ 完了件数が `n + 1` になるのを待つ → 止めを外す → 最終の状態を待つ → **固定で 1 回だけ 2 秒待つ**（積まれた 2 回目が呼び出しの後に処理されて送られるのを見落とさない）→ 受信件数・完了件数が `n + 1` のまま（**送信は 1 件**）。
- **押す前の表示と期待が同じになる確かめは作らない。** 画面の更新が遅れても、古い画面が期待と同じなら、更新されなかった実装が通る（Web の E2E で実測した「古い画面を見て通る」）。**表の「前提・操作」で、押す前を別の状態にしてある**（例：検索の前に次ページへ移っておく）。やむを得ず同じになるときは、押す前に入力欄へ別の値を入れておくなどして、期待に押す前と違う所を 1 つ入れる。
- **「何も起きない」の確かめ**（W-3・P-4。終わりの印が無い）は、固定の時間を **1 回だけ**待つ（2 秒。Web の `ExpectNoProgressDialogAsync` と同じ。待ちの前後で、中継の受信件数と画面が変わらないこと）。待ちの回数を増やして揺れを隠さない。
- 待ちの上限：操作の後 10 秒、窓の出現 30 秒（スプラッシュ・ログインを含む）、ホストの起動 3 分。**時間切れで 1 件だけ落ちたら、流し直して確かめてから判断する**（すぐ不具合としない）。

### 1.6 予期しないダイアログ・後始末・データ

- **予期しないダイアログの検知**：操作の後、クライアントのプロセスに**モーダルのダイアログ（`MessageBox`。クラス `#32770`）が出ていないか**を毎回確かめ、出ていたら**本文を読んで失敗**させる（`ERR-DB` などで基盤のエラー画面〔`ShowErrorMessageWin`〕が出ると、後続の操作が全部「要素が無い」で落ち、原因が見えない）。`[TearDown]` でも、出ているダイアログを閉じてから窓を閉じる。**この回の画面は、確認・知らせのダイアログを出さない**（3 章の仕分け）ので、ダイアログが出たら不具合である。
- **データの準備と後始末**：Web の E2E と同じ（`opentouryo-test-e2e-web`「データの準備と後始末」）。**`[TearDown]` で、クライアントを終えてからデータを消す**（親子は子から）。`[SetUp]` が例外だと `[TearDown]` は呼ばれないので、データを入れた後の起動・ログインで落ちたら `[SetUp]` の中で後始末して投げ直す。NUnit のインスタンスは使い回されるので、後始末でフィールドを戻す。
- **環境の事故（DB のコンテナの再起動など）で後片付けが流れて、テストのデータが残ったら、自分で消さずに止まって報告する**（残った行と、消す SQL の案を書く）。

### 1.7 揺れの要因（決定のレポートの「E2E の揺れ」に書く）

- **テストはデスクトップに窓を開く。流している間に人が操作すると揺れる**（窓の前面・フォーカス・マウスの位置。キー・マウスの模擬が奪われる）。揺れたときは、デスクトップの操作との重なりも疑う。
- **このリポジトリの外の E2E**（`C:\OpenTouryo\*`・`C:\MultiPurposeAuthSite\*` など）が動いている間は流さない（流し方の決まり）。IIS Express・ポートの奪い合い、CPU の負荷による時間切れにもなる。
- 画面の拡大率（DPI）・テーマ・ほかの窓による隠れ・選択色による描画の違い（決定 4 の画素の比べ。Q-10）。窓が最小化・ロック画面のときは、キャプチャも UIA も読めない（人の席が離れていてよいが、画面をロックしない）。

### 1.8 段 2 で実測して書き換えること（「見込み」の確かめ。**段 2 で実測した結果**）

プローブ用の Windows Forms 画面（`DataGridView`・`ComboBox`・`TextBox`・`Panel` の `Label`・同期呼び出しを模すボタン）と、起動した実クライアントで測った（FlaUI 5.0.0・UIA3・net48 で restore・ビルドできた＝4.0.0 に下げない）。**実画面の受注一覧は段 4 まで存在しない**ので、実画面での確かめが要るものは「段 4 で確かめる」と書いた。

1. **AutomationId = `Name`**：Form・`ComboBox`・`DataGridView`（ControlType は Table）・`TextBox`（Edit）・`Label`（Text）・`Panel`（Pane）・`Button` のすべてで一致した。**ログイン画面（`Login`）・選択ダイアログ・`Form1`・`OrdTfList` の窓も `Name` と一致**（`Login` の `Name` プロパティ〔表示名〕は「（login）」、`Form1` は「（Form1）」）。
2. **`Invoke`**：同期呼び出しだと、呼び出しの間ブロックする（UI スレッドが固まり、戻ったときには呼び出しが終わっている）。**固まっている間は UIA の読み取り（`IsEnabled` など）も固まる**。固まっている間に別スレッドから 2 回目の `Invoke` を出すと、固まりが解けた後に 2 回目が普通に実行される。非活性のボタンへの `Invoke` は `ElementNotEnabledException`。`Click()`（FlaUI）は非活性だと何も起こさない。
3. **`DataGridView`**：`AsDataGridView()` は NullReference、Grid の `GetItem` は ElementNotAvailable で**使えない**。Table の `ColumnHeaders` と Grid の `RowCount`・`ColumnCount` は使える。**行・セルは、子の行（`ROLE_SYSTEM_ROW`、名前「行 N」）の LegacyIAccessible の `Value`（`;` 区切りの全セル。NULL は `(Null)`）で読める**（20 行 約 34 ms。セルの子は `ROLE_SYSTEM_CELL` で、`STATE_SYSTEM_READONLY`・`SELECTED` が読める）。**見出しの `Invoke` は並べ替え（`ColumnHeaderMouseClick`）を起こさない**。実マウスのクリックと `PostMessage` の左ボタンは起こす（1.4 の「列見出しを選ぶ」）。画面の外の行は未測（段 4）。
4. **`ValuePattern.SetValue`** は `TextChanged` を起こす（`Validating` は未測。画面で使わない）。**`ComboBox`（`DropDownList`）の選択**：`AsComboBox().Select`・`Items`・`Value.SetValue`・矢印キーは選択を起こさない。**ExpandCollapse で開き、子の `ListItem` へ `SelectionItem.Select()`（`SelectedIndexChanged` が起きる）、閉じる**で選べる。選択の文字は要素の `Name`。
5. **Enter**：`Focus()` ＋ `Keyboard.Type(ENTER)` で `KeyDown`（Enter）が届く。**`PostMessage`（`WM_KEYDOWN`・`WM_KEYUP`）でも同じ `KeyDown` が起きる**（採用）。既定ボタン（`AcceptButton`）に Enter が行かないことは、実画面の段 4 で P-2・P-5 が確かめる。
6. **中継**：`HttpListener` が `http://localhost:8096/` を管理者権限なしで受けられた。ホスト（IIS Express・8095）への転送で、`GET /test` は直接・中継とも 200、`POST /WebAPIControllerForFx` は直接・中継とも 500（同じ。本文なしの要求）、`ContentType` も保たれた。受信・完了の件数は要求ごとに 1 ずつ増える。応答の止め（`HoldMs` = 1500）は 1524 ms の遅れになった。
7. **画素の比べ**：`PrintWindow`（`PW_CLIENTONLY`＋`PW_RENDERFULLCONTENT`）で、`DataGridView` 自身に描かせると写る（ほかの窓に隠れていても）。**背景色を付けた行の最頻の色は、付けていない行と違い、付けていない行どうしは同じ**（プローブ：淡いピンク `255,182,193`／白 `255,255,255`）、選択行は灰色（`240,240,240`）になる。**「隠れていない」の確かめは、プローブ画面が別のコンソールに隠れていたとき、正しく「隠れている」と判定した（これは UIA の `FromPoint` での観測。段 4 で `FromPoint` が使えないと分かり、10 で `WindowFromPoint` に替えた）**（段 4 の Q-10 は、デスクトップに別の窓があると前提の失敗になりうる：人がデスクトップを使っている間は流さない。1.7）。拡大率の違う 2 画面での座標のずれは 10 で測った。拡大率による描画の違いは未測。**揺れて外す判断は、段 4 の実画面で Q-10 を流してから**（段 2 は、実画面が無いので、プローブの安定で見込みを立てたところまで）。
8. **全件の流しの時間**：Red（要素なし）の 1 件は、起動・ログイン・選択ダイアログまで 約 8 秒＋初期表示の中継の完了件数の待ち（上限 30 秒）＝落ちるまで 約 38〜43 秒。Green の 1 件は、起動〜初期表示まで 約 10 秒の見込み（段 4 で測る）。クラスの分け方は 1.1 の案のまま（`OrdTfScreenTests` 24・`OrdTfPagingTests` 24・`OrdTfSortTests` 20・`OrdTfClearMessageTests` 21 ケース＝89）。
9. **送信中の 2 回目の操作（X-*）**：非活性のボタンへの `Invoke` は `ElementNotEnabledException`。**同期呼び出しで UI が塞がっている間は、`IsEnabled` の読みも塞がる**ので、押す直前に読めない。**`Mouse.Click` は塞がっていても直ちに戻り（約 10 ms）、クリックはキューに積まれる**（ほかの窓に隠れると届かない）。**`PostMessage` の左ボタン・Enter は、UI が塞がっていてもキューに積まれ（0 ms で戻る）、非活性のボタンへは反応しない**（実測：非活性ボタンへの `PostMessage` で何も起きなかった）。→ 1.4・1.5・4.9 は、2 回目を `PostMessage` で押す形に改めた（押す前の `IsEnabled` の読みと、非活性の例外の受け方は廃止）。
10. **点にある窓の確かめ（Q-10。段 4 の実測）**：このマシン（2 画面。主 1366×768、副 (-1920,-89) 1920×1080。クライアントの窓は副画面の X=-1468,Y=51,1016×799）では、**UIA の `FromPoint` は、窓の上・グリッドの中央・見出し・行の中・左上のどの点でも、自分のプロセスの要素でなく別プロセス（PID 1088＝csrss）の Pane を返した**（前面化・DPI 対応の有無・窓を主画面へ動かしても同じ。画面の選択ダイアログのボタンでも同じ）。Win32 の `WindowFromPoint` は、**スレッドの DPI の扱いを有効にしたときだけ自分の窓（`受注一覧`）を返し、有効にしないと別プロセス（Windows Terminal）の窓を返した**（拡大率の違う 2 画面で、DPI 非対応のスレッドの座標がずれる）。このため `IsOwnGrid` は `WindowFromPoint`（呼ぶ間だけ `SetThreadDpiAwarenessContext(PER_MONITOR_AWARE_V2)`）に替え、返った窓が `dgvOrderList` の窓かその子で、プロセス ID がクライアントのものであることを確かめる（Assert の行・期待は変えない。決定 4 の「選択肢 1 に戻す」はしない）。**否定側の実測（段 4）**：プローブ（テストのファイルの外）でクライアントを起動して前面にし、状況のセルの中心の点を `Ui.IsOwnControlAt` と同じ手順（per-monitor の `WindowFromPoint`・プロセス ID・グリッドの窓かその子）で測ると、何も重ねないときは true、**別のプロセス（プローブ自身が出した最前面の枠なしの窓。セルの上に 400×300 で重ねた）を重ねると false**（返った窓は重ねた窓・クライアントと別のプロセス ID）だった。重ねた窓は測定の後に閉じた。同じ状態で Q-10 を流して「（前提）状況のセルがほかの窓に隠れている」で落ちることまでは確かめていない（手順は同じ判定の関数）。
11. **別の VM での測り直し（7・10 の追記。2026-12-11。前の VM の値は上のまま残す）**：Windows Server 2025・画面 1 枚（1920×1080、`DISPLAY1`）・拡大率 100%（AppliedDPI 96、窓の DPI 96）・リモート デスクトップのセッション（rdp-tcp#0。console のセッションも接続中）。クライアントの窓は (452,116) 1016×799 で画面に収まる。テストのファイルの外の探り（scratchpad の Probe。`Ui.cs`・`ClientApp.cs`・`E2EFixture.cs` の写しを使い、ホストなし・InProcess で受注一覧を開く）で測った。
    - **7（色）**：納期遅延の行 `255,182,193`、出荷済の行 `255,255,255`（前の VM のプローブ画面と同じ値）。選択の灰色は測っていない。Q-10 本体は 1 回合格。なお探りでは、初期表示のまま（検索の前）に UIA の `AnySelected` が true を返した（色は強調のまま `255,182,193`。Q-10 は検索の後で、前提の Assert〔選択行が無い〕に合格している）。
    - **10（`WindowFromPoint`）**：スレッドの DPI の扱いを替えない `WindowFromPoint` でも、状況のセルの中心（納期遅延 (1362,373)・出荷済 (1362,549)）で、クライアントの `dgvOrderList` の窓（クラス `WindowsForms10.Window.8.app.0.13965fa_r6_ad1`、クライアントのプロセス ID）を返した。`Ui.IsOwnControlAt`（per-monitor に切り替える版）も、どちらの点でも true。**否定側**：セルの上に探り自身（別のプロセス）が出した最前面の枠なしの窓（400×300）を重ねると、`WindowFromPoint` は重ねた窓（探りのプロセス ID・別の窓のクラス）を返し、`IsOwnControlAt` は false。閉じた後は true に戻った。前の VM の「Q-10 本体を隠れた状態で流して落とす」確かめは、ここでもしていない。
- **後でスキルにするときの見出し案**：構成／アプリとホストの起動・停止／要素の探し方／操作と読み取り／待ち／予期しないダイアログ・後始末・データ／揺れの要因。

## 2. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

### 2.1 画面・起動の名前（AutomationId ＝ `Name`）

**`btn`・`cbb`・`lbx`・`rbn`・`pbx`・`cbx` で始まる名前は、基盤が自動でイベントを結線する**（`app.config` の `FxPrefixOf*`。`opentouryo-layer-p-winforms-event`）。**ドロップダウンは `ddl`（既存の `ddlTransmission` と同じ）、テキストボックスは `txt`、ラベルは `lbl`、グリッドは `dgv`、パネルは `pnl`**とし、**結線させたいボタンだけ `btn`**にする。

| 対象 | `Name`（AutomationId） | 備考 |
| --- | --- | --- |
| 選択ダイアログ | `SelectScreenDialog`（`Program.cs` が、ログインの後に表示する） | ボタン `btnSelectOrdTf`（キャプション「受注一覧」）・`btnSelectForm1`（「サンプル画面」）。押すと、その画面が開く。**既存のサンプルの画面（`Form1`）とログインは消さない** |
| 受注一覧の Form | `OrdTfList`（`Text` は「受注一覧」） | `MyBaseControllerWin` を継承した BaseForm（`OrdTfBaseForm`。フッタ・画面端のドロップダウンを持つ）を継承 |
| サービス論理名（規約「WindowsForms」） | `ddlTransmission`（`ComboBox` の `DropDownList`。画面の端） | 選択肢は `ComboBoxItem`（表示の文字・値＝論理名）。E2E 用の項目は **表示「ASP.NET WebAPI呼出（E2E 中継）」・値 `ordTfWebApi`**（2.4）。**項目は、表示「InProcess呼出（受注一覧）」・値 `ordTfInProcess`（既定の選択。2.5 の `OrdTfDefaultTransmission`）と、表示「ASP.NET WebAPI呼出（E2E 中継）」・値 `ordTfWebApi`**（2.4）。既存の `testInProcess` の項目は変えない。選択の確かめは**選択項目の表示の文字**で読む（値は UIA で読めない）。選んだ論理名で B層を呼ぶ（`CallController.Invoke(論理名, pv)`）。**初期表示も、この選択の論理名で走る**（2.5） |
| 検索条件領域 | `pnlSearch` | 次の 8 つを含む |
| 顧客（I01）・担当者（I02） | `ddlCustomer`・`ddlEmployee`（`DropDownList`） | 先頭の選択肢が空白（すべて）。表示は顧客 = 会社名、担当者 = 「姓 名」 |
| 受注日（I03）・（I04） | `txtOrderDateFrom`・`txtOrderDateTo` | **文字の入力（`TextBox`。`yyyy/MM/dd`。決定 3）**。入力途中の値の状態は無い（`DEC-CMN-14` は当たらない）。直下の項目単位のエラー：`lblOrderDateFromError`・`lblOrderDateToError`（違反が無いときは文字が空） |
| 出荷状況（I05） | `ddlShippedStatus`（`DropDownList`） | 選択肢は「すべて」「未出荷」「出荷済」「納期遅延」の順。既定は「すべて」 |
| 条件クリア（B02） | `btnClear`（キャプション「条件クリア」） | **`pnlSearch` の中**（入力支援のボタン。メインボタンに含まれない。規約「画面共通」） |
| 受注一覧（I06） | `dgvOrderList`（`DataGridView`） | 列は左から 受注 ID・顧客名・担当者名・受注日・要求納期・出荷日・配送業者・合計金額・状況（**9 列**。「操作」列は置かない：2.3）。`DataSource` にバインド。**表示のみ**（`ReadOnly`・`AllowUserToAddRows = false`・`AllowUserToDeleteRows = false`）。**列の並べ替えは基盤の既定を使わず**（`SortMode = Programmatic`）、見出しの選択でサーバの検索を呼ぶ（3.1） |
| 総件数（I07）・ページ情報（I08） | `lblTotalCount`（「全 nnn 件」）・`lblPageInfo`（「n / m ページ」） | |
| ページ移動（B05） | `btnPageFirst`・`btnPagePrev`・`txtPageNo`・`btnPageNext`・`btnPageLast` | `pnlPager`（一覧の下部）の中で、**左から この順**（`DEC-CMN-08`）。`txtPageNo` は文字の入力（`NumericUpDown` にしない。整数でない値を入れられることが、仕様〔`DEC-CMN-08`〕の前提）。値は今のページ番号 |
| 共通メッセージ領域 | `pnlMessageArea`（画面の上部） | **決定 1**：`Panel` に 1 行 1 つの子の `Label`。種類は `Label` の `Name` の接頭辞（色も付けるが、色は期待にしない）：**行は子の `Label` で、`Name` が `msgError<n>`・`msgWarning<n>`・`msgInfo<n>`（n は 1 から）。文言は `Label` の文字**。領域は BaseForm に 1 か所作る（2.5） |
| フッタ | `pnlFooter`（BaseForm のフッタ） | `btnMain1`〜`btnMain5`（5 つ）。`btnMain1` は「検索」で活性、`btnMain2`〜`btnMain5` は非活性（この画面に機能トランザクションは検索だけ。規約「画面共通」） |

### 2.2 一覧の表示の決まり（仕様）

日付は `yyyy/MM/dd`（時刻は出ない）、NULL は空（共通仕様 4 節）、合計金額は通貨記号なしの千区切り＋小数 2 桁（`1,234.50`。共通仕様 3 節）、状況は「未出荷」「出荷済」「納期遅延」、担当者名は「姓 名」。1 ページ 20 件。

### 2.3 この回に置かないもの（実装の決定。範囲の決め）

`SC-ORD-01-B03`（新規登録）・`B04`（出荷更新。「操作」列）・受注 ID の選択（`EV-ORD-106`）は、**この回では置かない**（9 列）。理由：仕様は活性を「常時」とし、置くなら動かなければならない。動かない（押せない）ボタンを置くと仕様と食い違う。遷移先の画面の回（受注詳細・編集・出荷ダイアログ）で足す（ケース 1 の最初の回と同じ。`docs/spec/test3-testfirst-OrdTf-mvc-tests.md` 4.1）。**後の回で、「操作」列の `DataGridView` 見出し（並べ替え不可）の確かめを足す**（3.1・8 章）。

### 2.4 サービス論理名と接続（実装の決定）

- E2E 用の論理名 **`ordTfWebApi`**（`protocol="5"`・ASP.NET WebAPI）を足す：クライアントの `TMProtocolDefinition2.xml`（`url="http://localhost:8096/WebAPIControllerForFx"`＝中継。**E2E のときだけ中継を通す**。通常の論理名の URL は変えない）。
- **InProcess 用の論理名 `ordTfInProcess`**（`protocol="1"`）を、**クライアントの `TMInProcessDefinition.xml`** に足す：`assemblyName="WSServer_sample" className="WSServer_sample.Business.OrdTfBusiness"`（既存の `testInProcess` は `WSServer_sample.Business.LayerB` に解決され、受注一覧のメソッドを持たないので、既定値にできない）。`ddlTransmission` に項目（表示「InProcess呼出（受注一覧）」・値 `ordTfInProcess`）を足す。クライアント側の InProcess の定義は、これだけを足す。
- ホスト側の名前解決：`resource\Xml\TMInProcessDefinition.xml`（`%OT_RESOURCE_ROOT%\Xml\`。ホストの `app.config` の `FxXMLTMInProcessDefinition`）に `ordTfWebApi` → `assemblyName="WSServer_sample" className="WSServer_sample.Business.OrdTfBusiness"` を足す（**共有の `resource\` の設定の変更**。`QUALITY.md` 1 節の「共通の部分」。段 4 の報告の冒頭に書く）。クライアント側の `TMInProcessDefinition.xml` は、インプロセス（`protocol="1"`）用なので足さない。
- 呼び出し：P層は `new CallController(MyBaseControllerWin.UserInfo).Invoke(<`ddlTransmission` で選んだ論理名>, pv)`（`opentouryo-transmission`）。**3 層 C/S なので分離レベルはサーバ側で決まる**（`DoBusinessLogic` の `iso` を渡せない）。業務エラーは戻り値の `ErrorFlag`（例外ではない）。

### 2.5 実装の決定（段 4 の実装が従う。振る舞いは変えない）

- 起動の順：`Program.cs` で、ログインの後に `SelectScreenDialog` を表示し、押されたボタンで `OrdTfList` か `Form1` を `Application.Run` する（閉じて何も選ばなかったときは終了）。
- **フッタ・画面端のドロップダウンは、`MyBaseControllerWin` を継承した BaseForm に置く**（規約「WindowsForms」）。各ボタンのハンドラは、結線の決まりのとおり `UOC_btnMain1_Click(RcFxEventArgs)` を `OrdTfList` に書く（`protected void`）。`DataGridView`・`TextBox` のイベントは標準の .NET イベント（`ColumnHeaderMouseClick`・`KeyDown`）で受け、B層を呼ぶ処理は隠しボタン（`DoClick`）か共通メソッドに載せる（`opentouryo-layer-p-winforms-event`）。
- **ページ番号の Enter が、`AcceptButton`（検索）に取られない**ようにする。
- 一覧は、`DataGridView` が 20 行を一度に見せる高さにする（UIA の読み取りを確実にするため。1.4）。
- **受注一覧の初期表示は `ordTfWebApi` で走る**（実装の決定。案 (a)）：`OrdTfList` は、起動時の構成 `OrdTfDefaultTransmission`（環境変数があればそれ、無ければ `app.config` の appSettings。既定値は `ordTfInProcess`。`testInProcess` は LayerB に解決され受注一覧が呼べない）の論理名を `ddlTransmission` の既定の選択にし、**その選択で初期表示を呼ぶ**。E2E は起動時に環境変数 `OrdTfDefaultTransmission=ordTfWebApi` を渡す。案 (b)（論理名を選んでから初期表示する）は、人が使うときの初期表示が遅れるので採らない。論理名を後から替えたときは、再検索（`btnMain1`）で新しい論理名が使われる（E2E は替えない）。
- **規約の決定 1〜4 の作り**（7 章）：
  - 共通メッセージ領域（`pnlMessageArea`）は **BaseForm に 1 か所作る**（決定 1）。
  - 多重クリックは、サーバの呼び出しの間の 2 回目を送らない（決定 2。防ぎ方は任意：非活性・再入の旗など。**旗は呼び出しの後で必ず戻す**＝X-2）。
  - 日付は `TextBox`（決定 3）。
  - 納期遅延の行は**行の背景色**（`DefaultCellStyle.BackColor`）を付ける（決定 4）。**`DataGridView` は、表示の後に `ClearSelection()` し、現在のセルを持たない（`CurrentCell = null`）**。選択色が強調の比べに混ざらないようにするため（Q-10 は選択行が無いことを Assert で確かめる）。

## 3. 決定記録・仕様の洗い出し（1 件ずつ）

`LLD/Decisions/Common.md`（`DEC-CMN-01`〜`17`）・`Orders.md`（`DEC-ORD-01`〜`103`）を、1 件ずつ見て仕分けた（本文：`SC-ORD-01`・`EV-ORD-101`〜`105`・共通仕様 3・4・6・7 節）。分類：**ケース**＝この回の E2E に当たる／**B層**＝B層のテストが確かめる（E2E では繰り返さない）／**当たらない**（理由）／**観測不能・定めない**（決定記録が「定めない」）／**決定に上げる**。

### 3.1 受注一覧に当たるもの

| 決定・本文 | 分類 | 扱い |
| --- | --- | --- |
| `EV-ORD-101`（手順 1〜7） | ケース | I-1・I-2・I-3、Q-4（0 件の知らせ） |
| `EV-ORD-102`（手順 1〜5） | ケース | Q-1〜Q-7、G-2・G-3 |
| `EV-ORD-103`（条件クリア）、`SC-ORD-01-B02` | ケース | CL-1〜CL-4 |
| `EV-ORD-104`（ページ切替） | ケース | G-1〜G-5、P-* |
| `EV-ORD-105`（並べ替え）。**サーバの並べ替えにするか** | ケース（**決まる**） | W-1〜W-8。**手順 3（ページを 1 に戻す）・手順 4（保持された検索条件と新しい並べ替えで検索し直す）が、サーバの検索を決めている**。`DataGridView` の既定の並べ替えは、画面の 20 行だけを並べ替え、ページ・保持された条件に触れないので、手順 3・4 を満たせない。W-1（45 件のうち、ほかのページの行が出ること。W-4）が、既定の並べ替えを落とす |
| `SC-ORD-01-I01`〜`I08`・`B01`・`B05`・`I06` の列の表 | ケース | I-1・I-2・I-3・Q-1。**列 8（合計金額）・9（状況）は並べ替え不可**＝W-3。列 10（操作）は置かない（2.3） |
| `SC-ORD-01-B03`・`B04`・受注 ID の選択（`EV-ORD-106`〜`108`） | 当たらない | 範囲外（2.3） |
| `DEC-CMN-01`（文言で定める） | ケース | 全ケースが文言で確かめる |
| `DEC-CMN-02`・`03`（小計・送料の NULL） | B層 | 合計金額の計算。Q-1 は、明細無し（`0.00`）の行の表示だけ |
| `DEC-CMN-04`（関連チェックの違反の表示先＝共通メッセージ領域だけ） | ケース | Q-5・Q-6・N-1。**種類（エラー）は決定 1** |
| `DEC-CMN-05`（項目単位の違反の表示先＝該当入力項目の直下だけ） | ケース | Q-6・Q-8・Q-9・N-2・N-3（`項目の違反_*`）・CL-4。入力は文字の入力（決定 3） |
| `DEC-CMN-06`（取り消し） | 当たらない | `DEC-CMN-10` に決め直された |
| `DEC-CMN-07`（`ERR-DB`。画面での振る舞いは定めない） | 観測不能・定めない | ケースを作らない（8 章）。1.6 の予期しないダイアログの検知は、不具合を見つけるための仕掛けで期待ではない |
| `DEC-CMN-08`（ページ番号の入力） | ケース | P-1〜P-7・P-10。Enter は仕様が決めている（1.4）。入力欄は文字の入力（2.1） |
| `DEC-CMN-09`（整数の範囲を定めない） | 観測不能・定めない | 全角・空白・`+`・先頭の 0 は期待にしない（`-5`・桁数の多い整数は P-3） |
| `DEC-CMN-10`（関連チェックの違反と 0 件の知らせ＝両方出す） | ケース | N-1 |
| `DEC-CMN-11`（項目単位の違反と 0 件の知らせ） | ケース | N-2 |
| `DEC-CMN-12`（前の検索のエラーは次の操作の後に消す） | ケース | N-3（関連チェック・項目の違反）・N-4 |
| `DEC-CMN-13`（ページが 1 つ以下でも入力欄は活性。0 件で Enter したら 0 件の知らせ） | ケース | P-8・P-9・P-10 |
| `DEC-CMN-14`（日付の入力途中の値） | 当たらない（決定 3） | 日付の入力は文字の入力（`TextBox`）で、入力途中の値の状態が無い |
| `DEC-CMN-15`（0 件で空・整数でない値を Enter） | ケース | P-11 |
| `DEC-CMN-16`（前の検索のエラーを条件クリアの後に残さない） | ケース | CL-4（`関連チェック`・`項目の違反`） |
| `DEC-CMN-17`（一覧へ戻ったときの知らせ） | 当たらない | 範囲外（ほかの画面から戻る） |
| `DEC-ORD-02`（0 件のページ情報「1 / 1 ページ」） | ケース | Q-4・P-9・P-11・N-4 |
| `DEC-ORD-03`（検証エラーで一覧を残す） | ケース | Q-6・G-4・P-6・W-8（関連チェックと形式の違反） |
| `DEC-ORD-04`（保持する検索条件＝最後に実行した検索の条件） | ケース | G-3・P-5・W-5 |
| `DEC-ORD-05`（ページ番号を直接選ぶ操作を作らない） | 当たらない | `DEC-CMN-08` に決め直された。4 つのボタンの活性は G-1 が確かめる |
| `DEC-ORD-06`（移動先のページが無くなっていたら最終ページ） | ケース | G-5・P-3・P-7 |
| `DEC-ORD-07`（受注日の範囲・並びは日付の単位） | B層 | |
| `DEC-ORD-08`（受注日 NULL は末尾） | B層 | |
| `DEC-ORD-09`（受注日の検索条件の形式・文言） | B層＋ケース | 形式の細目（`2198/1/5`・`2198-01-05`・`2199/02/30`・空白だけ）は B層。画面は、違反が項目の直下に出ること（Q-8・Q-9 ほか） |
| `DEC-ORD-10`・`11`（定めない） | 観測不能・定めない | ケースを作らない |
| `DEC-ORD-12`・`13`・`14`（同値・NULL・日付の単位の並び） | 観測不能・定めない | ケースを作らない（W-1 は、同値・NULL を含まないデータで確かめる） |
| `DEC-ORD-15`（担当者名の順） | B層 | W-1 は、見出し ↔ 列の結線のために担当者名の列を 1 回ずつ流すだけ |
| `DEC-ORD-16`（現在の並べ替え列・方向を示す。形は実装に任せる） | 観測不能・定めない（形）。**示すかどうかは、段 4 のレビューで実装を読んで確かめ、目で見る確認の頼みに入れる** | 期待にしない（`DataGridView` の `SortGlyphDirection` が自然な形） |
| `DEC-ORD-17`（0 件の一覧で並べ替えても 0 件の知らせを出す） | ケース | N-4 |
| `DEC-ORD-20`（直接開いたときは既定の一覧） | ケース（既定の一覧は I-1・I-2・I-3）。復元は範囲外 | |
| `DEC-ORD-27`（状況の判定は日付の単位） | B層 | 一覧の状況の列と「納期遅延」の抽出は B層。Q-7 は、状況の文言の表示だけ |
| `DEC-ORD-50`（出荷変更の表示） | 当たらない | 範囲外（「操作」列。2.3） |
| `DEC-ORD-01`・`18`・`19`・`21`・`22`・`23`・`24`〜`26`・`28`〜`49`・`51`〜`103` | 当たらない | 詳細・編集・出荷・帳票・削除・商品マスタに無い明細・出荷ダイアログ・復元（一覧へ戻る）・遷移。受注一覧の画面の振る舞いに当たらない（一覧に関わる `DEC-ORD-19`・`23`・`28`・`51`・`70`・`86`・`91`〜`96` は、ほかの画面から一覧へ戻る・一覧から遷移するときの決定で、範囲外） |

### 3.2 Windows Forms で仕様・規約の読みが分かれる所（対象の仕様「作る範囲」4 と、見つけた同種のもの）

| 所 | 仕様・規約から決まるか | 扱い |
| --- | --- | --- |
| 共通メッセージ領域の作りと種類の区別 | **決まらない**（共通仕様 4 節は「区別して表示」、規約は「行ごとに区別。Web は行ごとの class」。Windows Forms の作りは無い） | **決まった（決定 1）**：`Panel` に 1 行 1 `Label`、種類は名前の接頭辞 |
| 多重クリックの抑止 | **決まらない**（規約は Web の二重送信の防止〔`FxDoubleTransmissionCheck`・`Fx_OnSubmit`〕だけ） | **決まった（決定 2）**：防ぐ。期待は送信 1 件 |
| 日付の入力のコントロールと、入力途中・形式の違反の扱い | **決まらない**（規約「画面共通」の `type="date"` は Web。`DEC-CMN-14` は `type="date"` の入力途中の値の決定。`DEC-ORD-09` は文字の形式の違反を決めている） | **決まった（決定 3）**：`TextBox`（`yyyy/MM/dd`）。形式の違反は項目の直下 |
| `DataGridView` の列見出しでの並べ替え | **決まる**（`EV-ORD-105` 手順 3・4。3.1） | ケース W-* |
| 確認・知らせのダイアログ（規約は `MessageBox`） | **当たらない**：`EV-ORD-101`〜`105` に確認・知らせのダイアログを出す処理が無い（確認は削除・未保存の離脱〔共通仕様 4 節〕で、この画面に無い）。メッセージは共通メッセージ領域に出す。`ERR-DB` の画面の振る舞いは定めない（`DEC-CMN-07`） | ケースを作らない。**予期しないダイアログは不具合として検知する**（1.6） |
| **ほかに見つけた：納期遅延の行の「強調表示」**（`EV-ORD-101` 手順 5・`SC-ORD-01-I06` 列 9） | **決まらない**（強調の作りが仕様に無い。Web はクラスで区別できたが、Windows Forms の行の色は UIA で読めない） | **決まった（決定 4）**：背景色＋画素の相対比べ（条件付き） |
| **ほかに見つけた：ページ番号の Enter が検索の既定ボタンに取られる** | **決まる**（`DEC-CMN-08` は「番号を入れて Enter でそのページへ」。検索ではない） | P-2・P-5 が確かめる。2.5 に実装の決定（`AcceptButton` に取られない） |
| **ほかに見つけた：ページ番号の入力のコントロール**（文字か `NumericUpDown` か） | **決まる**（`DEC-CMN-08` は空・整数でない値〔数値でない・小数〕を入れられることを前提にしている） | 文字の入力（2.1）。ケース P-4 |
| **ほかに見つけた：検索条件の Enter（検索になるか）** | 仕様に無い（`EV-ORD-102` のトリガーは検索ボタンの選択だけ） | 期待にしない。ケースを作らない（8 章） |
| **ほかに見つけた：未処理の例外の `MessageBox`（基盤のエラー画面）** | 定めない（`DEC-CMN-07`） | 検知だけ（1.6） |
| **ほかに見つけた：受注一覧に置かない遷移のボタン・列（`B03`・`B04`・操作）** | 範囲の決め（対象の仕様が「段 1 で決める」とした） | **置かない**（2.3。実装の決定。申告に書く） |

## 4. ケース（E2E）

共通の前提：`[SetUp]` でホストは起動済み（`OneTimeSetUp`）。クライアントを起動し、ログイン → 選択ダイアログで「受注一覧」（環境変数 `OrdTfDefaultTransmission=ordTfWebApi` で起動。初期表示が `ordTfWebApi` で走る）。`OpenOrdTfAsync()` は、**起動から初期表示までに中継の完了件数が 1 以上増えた**ことと、初期表示の一覧が出たこと（`lblTotalCount` が `^全 \d+ 件$`・`lblPageInfo` が `^\d+ / \d+ ページ$` になること。待つだけで期待は足さない）を確かめて返す（CL-* の基準 b もこの読み）。**選択ダイアログ・受注一覧の窓が出た後、子の要素（`btnSelectOrdTf`・`btnSelectForm1` など）は上限つき（10 秒）で探し直す**（窓が出てから子が UIA に出るまでに遅れがある。待つだけで期待は変えない）。**受注一覧の窓の子を探す共通の補助 `C(id)` は、全体が上限つき（10 秒・100 ms 間隔。見つかれば直ちに返り、無ければ `要素が無い：<名前>` で落ちる）**（`ddlEmployee` など、初めに探さない子でも同じ揺れが出た・実測）。**ドロップダウンを開く `Expand` は間欠的に無視される**（呼んでも `ExpandCollapseState` が Collapsed のまま・ListItem 0 件。アプリは idle で、コンボは `IsEnabled` のまま。**2 回目の `Expand` で直ちに開く**。開いた後の `Expand` は効く。実測は 6.2 の末尾）ので、`Ui.ComboSelect`・`Ui.ComboItems` は、`Expand` を呼んだら最大 1.5 秒（100 ms 間隔）で Expanded か ListItem 1 件以上になるのを確かめ、ならなければ `Expand` を呼び直す（`ExpandRetry` は 10 秒を過ぎたら呼び直さない。選択肢を待つ時間は別に 10 秒。開いているときの `Expand` は何もしない）。失敗の文に `Expand` を呼んだ回数と最後の状態を足した（期待・Assert の行・メッセージの先頭は変えない）。**完了件数の確かめは `Assert.That(() => proxy.Completed, Is.GreaterThan(n).After(<上限ミリ秒>, 100))` のように Assert で書く**（`Retry.WhileFalse` の時間切れの例外にしない。落ち方が期待の失敗になり、Red の落ち方が読める）。操作の前に、これから使う要素が在ることを確かめる（1.3）。テストが入れたデータだけが出る条件（顧客 K を選ぶ）で操作する。`Start2197` = 2197/01/01。顧客 K は `data.NewCustomer('K')`、顧客 L は `data.NewCustomer('L')`、担当者 E は `data.NewEmployee(NewLastName('E'), NewFirstName('E'))`。初期表示の終わりの待ち（`OpenOrdTf`）で `Ui.Text` が null を返したときは、空文字として読み、待ちを続ける（`Does.Match` が null で例外を投げて待ちを抜けないように。上限 30 秒・期待は同じ）。ドロップダウンを開いて閉じる道具（`Ui.ComboItems`）は、開く前の選択と閉じた後の選択が同じことを確かめる（違えば「ドロップダウンを開閉したら選択が変わった（前 …・後 …）」で落とす。最大 2 秒待つ。開く前の選択の読みが null のときは、最大 2 秒で読み直し、それでも読めなければ「開く前の選択が読めない：<AutomationId>」で落とす〔「選択が変わった」と区別する〕）。I-1 は、3 つの `ComboSelected` の読みを、`ComboItems` で開く前に行う。

**読み取りの補助（テストのコード。仕様ではない）**：`Rows()`（`dgvOrderList` の行ごとの 9 つのセルの文字）、`OrderIds()`（先頭列の並び）、`Messages()`（`pnlMessageArea` の行の (種類, 文言) の並び。**種類は決定 1：子の `Label` の `Name` の接頭辞（`msgError`・`msgWarning`・`msgInfo`）から読む**。色は読まない）、`FieldError(from|to)`（`lblOrderDateFromError`・`lblOrderDateToError` の文字）、`CellBackColor(row, 状況)`（写し取ったセルの最頻の色。Q-10）、`Pager()`（4 つのボタンの活性）、`PageNo()`。

### 4.1 E：起動（規約「WindowsForms」）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| E-1 `起動_選択ダイアログで選んだ画面が開く`（TestCase：`受注一覧`／`サンプル画面`） | 規約：WindowsForms（初期画面は、Program.cs から起動した選択ダイアログの結果で振り分ける。既存のサンプルの画面は消さない） | なし | クライアントを起動し、`Login` で利用者名を入れてログイン → `SelectScreenDialog` が出る → `btnSelectOrdTf`／`btnSelectForm1` を押す | `SelectScreenDialog` に `btnSelectOrdTf`・`btnSelectForm1` の 2 つがある。`受注一覧`：窓 `OrdTfList`（タイトル「受注一覧」）が開き、`Form1` は開かない。`サンプル画面`：窓 `Form1` が開き、`OrdTfList` は開かない |

### 4.2 I：初期表示（`EV-ORD-101`）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| I-1 `初期表示_選択肢と既定の条件` | EV-ORD-101 手順 1〜3, SC-ORD-01-I01〜I05 | テスト用の顧客 K・担当者 E | 受注一覧を開く（`OpenOrdTfAsync`。中継の完了件数が 1 以上増えることを含む） | `ddlCustomer` の先頭の選択肢が空文字（すべて）で、K の会社名を含む。`ddlEmployee` の先頭が空文字で、E の「姓 名」を含む。`txtOrderDateFrom`・`txtOrderDateTo` が空。`lblOrderDateFromError`・`lblOrderDateToError` が空。`ddlShippedStatus` の選択肢が「すべて」「未出荷」「出荷済」「納期遅延」の順で、選択は「すべて」。`ddlCustomer`・`ddlEmployee` の選択は空（すべて） |
| I-2 `初期表示_一覧とページ情報` | EV-ORD-101 手順 4〜6, SC-ORD-01-I06〜I08（入出力「出」）, 共通仕様 4 節（1 ページ 20 件）, DEC-CMN-08（入力欄には今のページ番号）, DEC-ORD-20（直接開いたときは既定の一覧） | **テストが受注を 21 件入れる**（2197 年。既存データの件数には頼らない） | 受注一覧を開く（中継の完了件数が 1 以上増える） | `dgvOrderList` の行が 20 行（21 件以上あるので。**新しい行の入力用の行が無い**）。**先頭から 9 列の見出しが**、表示名が「受注 ID」「顧客名」「担当者名」「受注日」「要求納期」「出荷日」「配送業者」「合計金額」「状況」の順に並ぶ（**列の総数は期待にしない**：仕様 `SC-ORD-01-I06` は 10 列で、10 列目〔操作〕は 2.3 の範囲の決めで後の回に足す）。`lblTotalCount` が `全 \d+ 件`（21 以上）、`lblPageInfo` が `1 / \d+ ページ`。`txtPageNo` の値 = 1。**セルは編集できない**（先頭行のセルが読み取り専用）。**既定の並び**：20 行の受注日が降順（同じ日の行は受注 ID の降順）に並ぶ（受注日が NULL の行は末尾。`DEC-ORD-08`。20 行にあれば、そこから末尾までが NULL） |
| I-3 `初期表示_ボタン` | 規約：画面共通（メインボタンはフッタ部に 5 つ。不要なボタンは disable）, SC-ORD-01-B01, B05, DEC-CMN-13 | **テストが受注を 21 件入れる**（2197 年。次ページが存在する） | 受注一覧を開く（中継の完了件数が 1 以上増える） | `pnlFooter` の中に `btnMain1`〜`btnMain5` が 5 つ。`btnMain1` は活性でキャプション「検索」、`btnMain2`〜`btnMain5` は非活性。1 ページ目なので `btnPageFirst`・`btnPagePrev` は非活性、`btnPageNext`・`btnPageLast` は活性。`txtPageNo` は活性 |
| I-4 `初期表示_サービス論理名のドロップダウン` | 規約：WindowsForms（画面端に、通信制御機能のサービス論理名を選ぶドロップダウンを置く）, 規約：WindowsForms（`MyBaseControllerWin` を継承した BaseForm） | なし | 受注一覧を開く（`OrdTfDefaultTransmission=ordTfWebApi` で起動） | `ddlTransmission` が在り、活性で、**選択項目の表示の文字が「ASP.NET WebAPI呼出（E2E 中継）」**。選択肢に同じ表示の項目を含む。**一覧が `ordTfWebApi` の呼び出しで出ている**：20 行が読めることに加え、**起動から初期表示までに中継の完了件数が 1 以上増えた**（InProcess で出る作りを落とす）。BaseForm の継承（フッタ・ドロップダウンを持つ）は、構造の確かめにしない（`ddlTransmission` が `pnlFooter` の外にあること＝画面端のドロップダウンはフッタに含まれない、までを確かめる） |

### 4.3 Q：検索（`EV-ORD-102`・`DEC-CMN-04`・`05`・`10`）

B層で確かめることは繰り返さない（抽出条件・並び・金額・状況の判定は B層のテスト）。

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| Q-1 `検索_顧客で絞った一覧の表示` | EV-ORD-102 手順 4, SC-ORD-01-I06〜I08, 共通仕様 3・4 節（日付・空値・金額の表示） | 顧客 K の受注 2 件：新しい方 = 受注日 `2197/03/05 15:30`・要求納期 `2197/04/01`・出荷日 NULL・担当者 E・配送業者 S・明細（単価 100.00・数量 12・割引 0）・送料 34.50、古い方 = 受注日 `2197/03/01`・要求納期 NULL・出荷日 NULL・担当者・配送業者 NULL・明細なし・送料 0 | `ddlCustomer` で K を選び、`btnMain1` を押す | `dgvOrderList` が 2 行で、新しい方が先頭。先頭行：受注 ID = 登録した ID、顧客名 = K の会社名、担当者名 = 「姓 名」、受注日 = `2197/03/05`（時刻は出ない）、要求納期 = `2197/04/01`、出荷日 = 空、配送業者 = S の会社名、合計金額 = `1,234.50`、状況 = 「未出荷」。2 行目：担当者名・配送業者・要求納期・出荷日 = 空、合計金額 = `0.00`。`lblTotalCount` = 「全 2 件」、`lblPageInfo` = 「1 / 1 ページ」。`ddlCustomer` は K の選択のまま。`Messages()` は空。ページ移動の 4 つのボタンが非活性（ページが 1 つ）。`txtPageNo` = 1 |
| Q-2 `検索_すべての条件の指定` | EV-ORD-102 手順 2, SC-ORD-01-I01〜I05 | 顧客 K の受注：(E1, `2197/05/10`, 未出荷)・(E1, `2197/05/20`, 未出荷)・(E1, `2197/05/20`, 出荷済 = 出荷日あり)・(E2, `2197/05/20`, 未出荷)・(E1, `2197/06/01`, 未出荷) | K・E1・開始 `2197/05/15`・終了 `2197/05/20`・「未出荷」を選び（`txtOrderDateFrom`・`txtOrderDateTo` に文字を入れ）、`btnMain1` を押す | 一覧が 1 行（(E1, `2197/05/20`, 未出荷)）。`lblTotalCount` = 「全 1 件」。5 つの入力が操作後も入力のまま |
| Q-3 `検索_出荷状況の選択が一覧に効く` | EV-ORD-102, SC-ORD-01-I05 | 顧客 K の受注 2 件：納期遅延（出荷日 NULL・要求納期 `2000/01/01`）・出荷済（要求納期 `2199/12/31`・出荷日 `2001/01/01`） | K と「納期遅延」を選び、`btnMain1` を押す | 一覧が 1 行（状況 = 「納期遅延」）。`lblTotalCount` = 「全 1 件」 |
| Q-4 `検索_0件の知らせ（エラーにしない）` | EV-ORD-101 手順 7・EV-ORD-102 手順 4, DEC-ORD-02, DEC-CMN-10, 共通仕様 4 節（メッセージの区別）, 決定 1 | 受注が 1 件も無い顧客 K。**押す前を別の状態にする**：先に受注のある顧客 L で検索して 1 行を出しておく | L で検索（1 行）→ `ddlCustomer` を K に変えて `btnMain1` | `dgvOrderList` が 0 行。`Messages()` は 1 行：(情報, `MsgNone`)（エラーにしない）。`lblTotalCount` = 「全 0 件」、`lblPageInfo` = 「1 / 1 ページ」。ページ移動の 4 つのボタンがすべて非活性。`txtPageNo` = 1（`DEC-CMN-13`：入力欄は活性） |
| Q-5 `検索_開始が終了より後は共通メッセージ領域` | VAL-DATE, EV-ORD-102 検証内容, DEC-CMN-04, 共通仕様 4 節（メッセージの区別）, 決定 1 | なし | 開始 `2197/03/11`・終了 `2197/03/10` で検索 | `Messages()` は 1 行：(エラー, `MsgRelation`)。`lblOrderDateFromError`・`lblOrderDateToError` は空。入力欄は入力のまま |
| Q-6 `検索_検証エラーでは直前の一覧を残す`（TestCase：`前後関係の違反`／`形式の違反`） | DEC-ORD-03, ERR-VALIDATION, EV-ORD-102 手順 1, DEC-CMN-05, DEC-ORD-09, 決定 1, 決定 3 | 顧客 K の受注 2 件 | K で検索（2 行）→ 違反を入れて検索。違反 = TestCase：`前後関係の違反`＝開始 `2197/03/11`・終了 `2197/03/10`／`形式の違反`＝`txtOrderDateFrom` に `abc`（`txtOrderDateTo` は空） | 一覧が 2 行のまま（同じ受注 ID・同じ順）、`lblTotalCount` = 「全 2 件」、`lblPageInfo` = 「1 / 1 ページ」のまま。`ddlCustomer` は K、入力欄は入れた値のまま。`前後関係の違反`：`Messages()` は (エラー, `MsgRelation`) の 1 行、`lblOrderDateFromError`・`lblOrderDateToError` は空。`形式の違反`：`Messages()` は空、`lblOrderDateFromError` = `MsgFormat`、`lblOrderDateToError` は空 |
| Q-7 `検索_状況の文言` | EV-ORD-101 手順 5・SC-ORD-01-I06（列 9）, 共通仕様の状況の判定 | 顧客 K の受注 2 件：納期遅延（出荷日 NULL・要求納期 `2000/01/01`）・出荷済（要求納期 `2199/12/31`・出荷日 `2001/01/01`） | K で検索 | 2 行。状況の列：一方が 「納期遅延」、他方が 「出荷済」。強調表示は Q-10 |
| Q-8 `検索_日付の形式違反は該当項目の直下だけ`（TestCase：`開始`／`終了`） | VAL-DATE, ERR-VALIDATION, DEC-ORD-09, DEC-CMN-05, 決定 3 | なし | `開始`：`txtOrderDateFrom` に `abc`（`txtOrderDateTo` は空）で検索／`終了`：`txtOrderDateTo` に `2197-01-05`（`txtOrderDateFrom` は空）で検索 | 違反を入れた側の `lbl…Error` = `MsgFormat`、他方の `lbl…Error` は空。`Messages()` は空（領域に出さない）。入力欄は入れた値のまま。待ち：検証エラーなので、`lbl…Error` が `MsgFormat` になるのを条件で待つ（1.5） |
| Q-9 `検索_開始も終了も形式違反` | DEC-CMN-05, DEC-ORD-09, 決定 3 | なし | (1) `txtOrderDateTo` に `2197-01-05`（`txtOrderDateFrom` は空）で検索。(2) 続けて `txtOrderDateFrom` に `2197/1/5` を入れて検索 | (1) `lblOrderDateToError` = `MsgFormat`、`lblOrderDateFromError` は空、`Messages()` は空。(2) 両方の `lbl…Error` = `MsgFormat`、`Messages()` は空 |
| Q-10 `検索_納期遅延の行だけ強調される` | EV-ORD-101 手順 5, SC-ORD-01-I06（列 9：他と区別して強調表示する）, 決定 4 | 顧客 K の受注 3 件：納期遅延（出荷日 NULL・要求納期 `2000/01/01`）・未出荷（出荷日 NULL・要求納期 `2199/12/31`）・出荷済（要求納期 `2199/12/31`・出荷日 `2001/01/01`） | K で検索 → 3 行が出るのを待つ → **写し取る前に**：クライアントの窓を前面にする（`SetForeground`）→ **Assert**：3 行とも選択されていない（`IsSelected` = false）／3 行の状況のセルの中心の点の窓（`WindowFromPoint`。DPI は per-monitor）が、同じプロセスの `dgvOrderList`（かその子）（ほかの窓に隠れていない）→ 3 行の状況のセルを写し取る | 状況の文言で行を特定する（「納期遅延」「未出荷」「出荷済」）。**納期遅延の行のセルの背景色（最頻の色）が、未出荷の行・出荷済の行の色とそれぞれ違い、かつ未出荷の行と出荷済の行の色は同じ（遅延でない行は強調しない）**（色そのものは決め打ちしない）。前提の Assert（選択・隠れ）が落ちたときは、強調の失敗でなく前提の失敗として落とす（メッセージで区別）。**段 2 の実測で揺れるなら、決定 4 の選択肢 1 に戻して Q-10 を外す** |

### 4.4 G：ページ移動のボタン（`EV-ORD-104`・`SC-ORD-01-B05`）

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| G-1 `ページ切替_先頭・前・次・末尾` | EV-ORD-104, SC-ORD-01-B05（該当方向にページが存在するとき活性）, 共通仕様 4 節 | 顧客 K の受注 45 件（i 番目 = `2197/01/01` + i 日。`NewOrdersSequence(k, 45, Start2197)`） | K で検索 → 次へ → 次へ → 前へ → 末尾へ → 先頭へ（各操作の後に確かめる） | 検索後：`lblPageInfo` = 「1 / 3 ページ」、`txtPageNo` = 1、20 行（先頭行 = i = 45）、前・先頭は非活性、次・末尾は活性。次へ：「2 / 3 ページ」、`txtPageNo` = 2、20 行（先頭行 = i = 25）、4 つとも活性。さらに次へ：「3 / 3 ページ」、`txtPageNo` = 3、5 行（先頭行 = i = 5）、次・末尾は非活性、先頭・前は活性。前へ：「2 / 3 ページ」・`txtPageNo` = 2・4 つとも活性。末尾へ：「3 / 3 ページ」・`txtPageNo` = 3・次・末尾は非活性、先頭・前は活性。先頭へ：「1 / 3 ページ」・`txtPageNo` = 1・前・先頭は非活性、次・末尾は活性。どの移動でも `lblTotalCount` = 「全 45 件」のまま |
| G-2 `ページ切替_検索するとページは1に戻る` | EV-ORD-102 手順 3 | 同上 | K で検索 → 次へ（「2 / 3 ページ」）→ `btnMain1` | `lblPageInfo` = 「1 / 3 ページ」、`txtPageNo` = 1、前・先頭は非活性、次・末尾は活性、先頭行 = i = 45（押す前は 2 ページ目なので、画面が更新されたことが分かる） |
| G-3 `ページ切替_入力欄だけ変えても最後に検索した条件で移る` | DEC-ORD-04, EV-ORD-104 | 顧客 K の受注 45 件、別の顧客 L の受注 1 件 | K で検索 → `ddlCustomer` を L に変えるだけ（検索しない）→ 次へ | `lblPageInfo` = 「2 / 3 ページ」、一覧 20 行がすべて K の会社名（L の行を含まない）。`lblTotalCount` = 「全 45 件」。`ddlCustomer` は L のまま |
| G-4 `ページ切替_検証エラーの後も直前の検索条件で移る`（TestCase：`前後関係の違反`／`形式の違反`） | DEC-ORD-03, EV-ORD-104, EV-ORD-102 手順 1, DEC-CMN-05, 決定 3 | 顧客 K の受注 45 件 | K で検索 → 違反を入れて検索（エラー。`前後関係の違反`＝開始 `2197/03/11`・終了 `2197/03/10`／`形式の違反`＝`txtOrderDateFrom` に `abc`）→ 次へ | どちらも：エラーの直後は一覧（20 行・先頭行 = i = 45）・`lblPageInfo` = 「1 / 3 ページ」・`lblTotalCount` = 「全 45 件」のまま。次へ後：「2 / 3 ページ」、20 行（先頭行 = i = 25）、`lblTotalCount` = 「全 45 件」。（次へ後にエラーが消えることは N-3 が確かめる） |
| G-5 `ページ切替_移動先が無くなっていたら最終ページ` | DEC-ORD-06, EV-ORD-104 手順 1・3・4, DEC-ORD-02 | 顧客 K の受注 45 件（`ids`） | K で検索 → 次へ（「2 / 3 ページ」）→ **テストが DB から K の受注を 30 件消す**（`ids.GetRange(0, 30)`＝i = 1〜30。15 件残す）→ 次へ（画面では活性） | `lblPageInfo` = 「1 / 1 ページ」、一覧 15 行（i = 45 から 31 の新しい順）、`lblTotalCount` = 「全 15 件」、4 つのページ移動ボタンがすべて非活性、`txtPageNo` = 1 |

### 4.5 P：ページ番号の入力（`DEC-CMN-08`・`13`・`15`）

共通の前提：入力は `txtPageNo` に値を入れ、**フォーカスを置いて Enter を押す**（1.4）。

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| P-1 `ページ番号_今のページ番号を出し先頭_前_番号_次_末尾の順に並ぶ` | DEC-CMN-08（並びと今のページ番号） | 顧客 K の受注 45 件 | K で検索 → 次へ（「2 / 3 ページ」） | `txtPageNo` の値 = 2。**左から** `btnPageFirst`・`btnPagePrev`・`txtPageNo`・`btnPageNext`・`btnPageLast`（5 つの Left が昇順で、上下の位置がほぼ同じ）。4 つのボタンの活性（4 つとも活性）と `lblPageInfo`（「2 / 3 ページ」）は変わらない。最初の表示（検索の前）の `txtPageNo` = 1 |
| P-2 `ページ番号_入力してEnterでそのページへ移る`（TestCase：`3`／`2`） | DEC-CMN-08（番号を入れて Enter でそのページへ。検索条件・並び順を保つ）, EV-ORD-104 | 同上 | K で検索 → `txtPageNo` に各値を入れて Enter | `3`：「3 / 3 ページ」・5 行（先頭行 = i = 5）・`txtPageNo` = 3・`lblTotalCount` = 「全 45 件」。`2`：「2 / 3 ページ」・20 行（先頭行 = i = 25）・`txtPageNo` = 2。`Messages()` は空。**検索（既定ボタン）に行かない**（検索なら 1 ページ目に戻る） |
| P-3 `ページ番号_範囲外は先頭か最終ページに詰める`（TestCase：`99`／`0`／`-5`／`99999999999`／`-99999999999`／`99999999999999999999`／`-99999999999999999999`） | DEC-CMN-08（総ページ数より大きければ最終、1 未満なら 1）, DEC-ORD-06 | 同上 | K で検索 → 次へ（「2 / 3 ページ」）→ `txtPageNo` に各値を入れて Enter | `99`・`99999999999`・`99999999999999999999`（整数なので最終ページ）：「3 / 3 ページ」・5 行・`txtPageNo` = 3。`0`・`-5`・`-99999999999`・`-99999999999999999999`（整数なので 1 ページ目）：「1 / 3 ページ」・先頭行 = i = 45・`txtPageNo` = 1。`Messages()` は空・`lblTotalCount` = 「全 45 件」。（`DEC-CMN-08` は整数の大きさを限らない。桁数の多い整数を「整数でない」として移らない実装が落ちる） |
| P-4 `ページ番号_整数でない値は移らず今のページ番号に戻る`（TestCase：`abc`／`1.5`／空） | DEC-CMN-08（空・整数でない値は移らず、入力欄を今のページ番号に戻す。メッセージは出さない）, EV-ORD-104 手順 1（移らないときは処理を行わない） | 同上 | K で検索 → 次へ（「2 / 3 ページ」）→ `txtPageNo` に各値を入れて Enter | 「2 / 3 ページ」のまま・20 行（先頭行 = i = 25）・`txtPageNo` = 2（今のページ番号に戻る。入れた値から変わる）。`Messages()` は空・`lblTotalCount` = 「全 45 件」。**Enter の前の中継の受信件数・完了件数のまま**（入力が移らない値なので、サーバを呼ばない。DEC-CMN-08。固定で 1 回だけ 2 秒待った後に確かめる。W-3 と同じ形：1.5） |
| P-5 `ページ番号_入力欄だけ変えても最後に検索した条件と並びで移る` | DEC-CMN-08, DEC-ORD-04, EV-ORD-105 手順 5 | 「要求納期データ」（顧客 K の 45 件。4.6）、別の顧客 L の受注 1 件 | K で検索 → `見出し(RequiredDate)` を 2 回（降順 D）→ `ddlCustomer` を L に変えるだけ → `txtPageNo` に 2 を入れて Enter | 「2 / 3 ページ」・20 行が D[20..39]（昇順 A・既定の並びの 2 ページ目とは違う）・すべて K の会社名（L の行を含まない）・`lblTotalCount` = 「全 45 件」。`ddlCustomer` は L のまま |
| P-6 `ページ番号_検証エラーの後も直前の検索条件で移る`（TestCase：`前後関係の違反`／`形式の違反`） | DEC-CMN-08, DEC-ORD-03, EV-ORD-104, EV-ORD-102 手順 1, DEC-CMN-05, 決定 3 | 顧客 K の受注 45 件 | K で検索 → 違反を入れて検索（エラー。`前後関係の違反`＝開始 `2197/03/11`・終了 `2197/03/10`／`形式の違反`＝`txtOrderDateFrom` に `abc`）→ `txtPageNo` に 2 を入れて Enter | どちらも：エラーの直後は一覧（20 行・先頭行 = i = 45）・`lblPageInfo`（「1 / 3 ページ」）・`lblTotalCount`（「全 45 件」）のまま。Enter 後：「2 / 3 ページ」、20 行（先頭行 = i = 25）、`lblTotalCount` = 「全 45 件」。（Enter 後にエラーが消えることは N-3） |
| P-7 `ページ番号_移動先が無くなっていたら最終ページ` | DEC-ORD-06, DEC-CMN-08, EV-ORD-104 手順 1・3・4, DEC-ORD-02 | 顧客 K の受注 45 件（`ids`） | K で検索 → 次へ（「2 / 3 ページ」）→ テストが DB から K の受注を 30 件消す（15 件残す）→ `txtPageNo` に 3 を入れて Enter | `lblPageInfo` = 「1 / 1 ページ」、一覧 15 行（i = 45 から 31）、`lblTotalCount` = 「全 15 件」、`txtPageNo` = 1、4 つのページ移動ボタンがすべて非活性 |
| P-8 `ページ番号_ページが1つ以下でも入力欄は活性`（TestCase：`0件`／`1ページ`） | DEC-CMN-13, SC-ORD-01-B05 | `0件`：受注の無い顧客 K／`1ページ`：K の受注 2 件 | K で検索 | `txtPageNo` が活性・値 = 1。4 つのページ移動ボタンは非活性（ボタンの活性は変わらない） |
| P-9 `ページ番号_0件でEnterしても該当なしの知らせを出す` | DEC-CMN-13, DEC-CMN-08, DEC-ORD-02, DEC-ORD-17, 決定 1 | 受注の無い顧客 K | K で検索（0 件）→ `txtPageNo` に範囲外の整数 `5` を入れて Enter | `Messages()` は 1 行：(情報, `MsgNone`)。`lblTotalCount` = 「全 0 件」・`lblPageInfo` = 「1 / 1 ページ」・一覧は 0 行・**`txtPageNo` = 1**（入れた `5` から 1 ページ目に詰める。何もしない作りだと `5` が残って落ちる） |
| P-10 `ページ番号_1ページで範囲外を入れても1ページ目のまま`（TestCase：`99`／`0`） | DEC-CMN-13（1 ページで Enter したときは DEC-CMN-08 の範囲外の扱い。1 ページ目のまま）, DEC-CMN-08 | 顧客 K の受注 2 件（1 ページ） | K で検索 → `txtPageNo` に各値を入れて Enter | 「1 / 1 ページ」のまま・2 行（同じ受注 ID・同じ順）・`txtPageNo` = 1（入れた値から変わる）・`lblTotalCount` = 「全 2 件」・`Messages()` は空 |
| P-11 `ページ番号_0件で空と整数でない値を入れてもEnter後に該当なしの知らせが残る`（TestCase：`abc`／空） | DEC-CMN-15, DEC-CMN-08, DEC-CMN-13, DEC-ORD-17, DEC-ORD-02, 決定 1 | 受注の無い顧客 K | K で検索（0 件。`txtPageNo` = 1）→ `txtPageNo` に各値を入れて Enter | `Messages()` は 1 行：(情報, `MsgNone`)（消えない）。`lblTotalCount` = 「全 0 件」・`lblPageInfo` = 「1 / 1 ページ」・`txtPageNo` = 1（`abc` や空から戻る） |

### 4.6 W：並べ替え（`EV-ORD-105`。見出しの選択はサーバの検索）

B層で確かめることは繰り返さない（列ごとの並び・同値・NULL・担当者名の順は B層）。画面の振る舞い（見出し ↔ 列の結線・方向の反転・ページを 1 に戻す・保持する条件・並べ替えの維持・不可の列）だけを確かめる。**見出しの操作の名前**：`dgvOrderList` の列見出しの要素（列の `Name`：`colOrderID`・`colCustomerName`・`colEmployeeName`・`colOrderDate`・`colRequiredDate`・`colShippedDate`・`colShipperName`。表では `見出し(<列>)` と書く）。

**「列ごとのデータ」**：顧客 K・担当者 E に、受注 3 件を o1・o2・o3 の順に登録し、並べ替える列の値を 中・高・低にする。ほかの列は同じ値（受注日 `2197/03/01`）。

| 列（TestCase のキー） | 列ごとの値（o1・o2・o3） | 検索の絞り込み |
| --- | --- | --- |
| `OrderID`（受注 ID） | 登録順（o1 < o2 < o3） | K |
| `CustomerName`（顧客名） | 3 つの顧客（目印 `M`・`X`・`C`）に 1 件ずつ。担当者は E | `ddlEmployee` = E（顧客は選ばない） |
| `EmployeeName`（担当者名） | 3 人の担当者（姓の目印 `M`・`X`・`C`、名は同じ目印）に 1 件ずつ | K |
| `OrderDate`（受注日） | `2197/03/10`・`2197/03/20`・`2197/03/05`（この列だけ変える） | K |
| `RequiredDate`（要求納期） | `2197/03/10`・`2197/03/20`・`2197/03/05` | K |
| `ShippedDate`（出荷日） | `2197/03/10`・`2197/03/20`・`2197/03/05` | K |
| `ShipperName`（配送業者） | 3 つの配送業者（目印 `M`・`X`・`C`） | K |

期待の並び：**`OrderID` 以外は、昇順 = (o3, o1, o2)、降順 = (o2, o1, o3)。`OrderID` だけ、昇順 = (o1, o2, o3)、降順 = (o3, o2, o1)。**
**押す前の並びとの違い**：1 回目（昇順）の押す前は既定の並び（受注日の降順・同日は受注 ID の降順。`OrderDate` 以外の列は同じ受注日なので受注 ID の降順 = (o3, o2, o1)）。`OrderID` 昇順 (o1, o2, o3)・`CustomerName` 昇順 (o3, o1, o2)・`EmployeeName` 昇順 (o3, o1, o2)・`RequiredDate`・`ShippedDate`・`ShipperName` 昇順 (o3, o1, o2) は、押す前 (o3, o2, o1) と違う。**`OrderDate` 昇順 (o3, o1, o2) は、押す前の既定（受注日の降順）= (o2, o1, o3) と違う**。2 回目・3 回目は、直前の並びと逆になる。

**「要求納期データ」（45 件。W-3・W-6・W-7・W-8・P-5 が、受注日以外の列の降順を保つことを確かめる）**：顧客 K に受注 45 件を `NewOrder(customerId: k, orderDate: …, requiredDate: …)` で i = 1〜45 の順に入れる。i 番目の受注日 = `2197/01/01` + i 日、**要求納期 = `2197/03/01` + ((7 × i + 3) mod 45) 日**（0〜44 の並べ替えなので、45 件とも別の日）。検算：要求納期の昇順の先頭は i = 6、降順の先頭は i = 38、既定の並びの先頭は i = 45 で、3 つとも違う。**期待の並びは、テストがデータから計算する**：D = 受注 ID を要求納期の降順に並べた列（A = その逆の昇順）。ページ p の行 = D[(p − 1) × 20 .. ]（3 ページ目は 5 行）。`見出し(RequiredDate)` を 1 回押すと昇順 A、2 回押すと降順 D。

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| W-1 `並べ替え_見出しを選ぶと昇順_もう一度で降順_もう一度で昇順`（TestCase：`OrderID`／`CustomerName`／`EmployeeName`／`OrderDate`／`RequiredDate`／`ShippedDate`／`ShipperName` の 7 つ） | EV-ORD-105 手順 1・4, SC-ORD-01-I06（並べ替え可の 7 列）, DEC-ORD-15 | 上の「列ごとのデータ」（列ごとに該当列の値を変える） | 受注一覧を開き、その列の絞り込みで検索 → `見出し(<列>)` を押す → もう一度押す → もう一度押す。各操作の後に確かめる | 1 回目：昇順の並び。2 回目：降順の並び。3 回目：昇順の並び。どの操作でも 3 行・`lblTotalCount` = 「全 3 件」・`lblPageInfo` = 「1 / 1 ページ」・`Messages()` は空 |
| W-2 `並べ替え_別の列を選ぶと昇順から始まる`（TestCase：`受注日を1回`／`受注日を2回`） | EV-ORD-105 手順 1 | K の受注 3 件：受注日 = o1：`2197/03/10`、o2：`2197/03/20`、o3：`2197/03/05`。要求納期 = o1：`2197/04/05`、o2：`2197/04/10`、o3：`2197/04/20` | K で検索（**検索の後、既定の並び (o2, o1, o3) になるのを待つ**。終わりの印）→ `見出し(OrderDate)` を 1 回／2 回押す → `見出し(RequiredDate)` を 1 回押す | `見出し(OrderDate)` の後：1 回なら昇順 (o3, o1, o2)、2 回なら降順 (o2, o1, o3)。`見出し(RequiredDate)` の後：どちらも**昇順** (o1, o2, o3)（列が変わっても毎回反転する実装だと (o3, o2, o1)、前の降順の方向を引き継ぐ実装でも 2 回のあとは (o3, o2, o1) になる。どちらも誤り） |
| W-3 `並べ替え_不可の列の見出しは処理しない`（TestCase：`合計金額`／`状況`） | EV-ORD-105 手順 2, SC-ORD-01-I06（列 8・9 は並べ替え不可） | 「要求納期データ」（顧客 K の 45 件） | K で検索 → 次へ（「2 / 3 ページ」。**中継の受信件数が 1 増えたことを確かめる**。数える仕掛けが働いている証拠）→ **中継の受信件数を読む** → 合計金額（または状況）の見出しを選ぶ → **固定で 1 回だけ 2 秒待つ**（「何も起きない」は終わりの印を持たない。1.5） | 2 秒の後も `lblPageInfo` = 「2 / 3 ページ」（処理されると 1 ページ目に戻る）、20 行で先頭行が押す前と同じ、`lblTotalCount` = 「全 45 件」。**中継の受信件数が押す前と同じ**（何も送られない。画面が変わらないことだけでは、遅れて届く応答を見落とす） |
| W-4 `並べ替え_ページは1に戻る` | EV-ORD-105 手順 3 | 顧客 K の受注 45 件（i 番目 = 受注日 `2197/01/01` + i 日） | K で検索 → 次へ（「2 / 3 ページ」）→ `見出し(OrderDate)` | `lblPageInfo` = 「1 / 3 ページ」、`txtPageNo` = 1、前・先頭は非活性、次・末尾は活性、20 行で先頭行 = i = 1（受注日の昇順）、20 行目 = i = 20。`lblTotalCount` = 「全 45 件」。**画面に出ていなかったページの行が出る**（i = 1。`DataGridView` の既定の並べ替えは、画面の 20 行〔i = 25〜6〕を並べ替えるだけなので、先頭行が i = 6 になる） |
| W-5 `並べ替え_入力欄だけ変えても最後に検索した条件で並べ替える` | EV-ORD-105 手順 4（保持された検索条件）, DEC-ORD-04 | K の受注 3 件（受注日 = o1：`2197/03/10`、o2：`2197/03/20`、o3：`2197/03/05`）、別の顧客 L の受注 1 件 | K で検索 → `ddlCustomer` を L に変えるだけ（検索しない）→ `見出し(OrderDate)` | 一覧が K の 3 行で (o3, o1, o2)（L の行を含まない）。`lblTotalCount` = 「全 3 件」。`ddlCustomer` は L のまま |
| W-6 `並べ替え_検索しても並べ替えは維持される`（TestCase：`受注日の昇順`／`要求納期の降順`） | EV-ORD-102 手順 3, EV-ORD-105 手順 5 | `受注日の昇順`：顧客 K の受注 45 件（i 番目 = 受注日 `2197/01/01` + i 日）。`要求納期の降順`：「要求納期データ」 | `受注日の昇順`：K で検索 → `見出し(OrderDate)`（昇順）→ 次へ（「2 / 3 ページ」）→ `btnMain1`。`要求納期の降順`：K で検索 → `見出し(RequiredDate)` を 2 回（降順 D）→ 次へ → `btnMain1` | `受注日の昇順`：検索後「1 / 3 ページ」・`txtPageNo` = 1・前・先頭は非活性、次・末尾は活性・先頭行 = i = 1（既定の並び〔先頭 i = 45〕に戻らない）。`要求納期の降順`：検索後「1 / 3 ページ」・`txtPageNo` = 1・前・先頭は非活性、次・末尾は活性・20 行が D[0..19]（先頭行 = i = 38。**昇順 A〔先頭 i = 6〕にも既定の並び〔先頭 i = 45〕にも戻らない**）。`lblTotalCount` = 「全 45 件」。（押す前は 2 ページ目なので、画面が更新されたことが分かる） |
| W-7 `並べ替え_ページ切替でも維持される`（TestCase：`受注日の昇順`／`要求納期の降順`） | EV-ORD-104 入力・手順 2, EV-ORD-105 手順 5 | 顧客 K の受注 45 件。`受注日の昇順`：i 番目 = 受注日 `2197/01/01` + i 日。`要求納期の降順`：「要求納期データ」 | `受注日の昇順`：K で検索 → `見出し(OrderDate)`（昇順）→ 次へ → 末尾へ → 先頭へ（各操作の後に確かめる）。`要求納期の降順`：K で検索 → `見出し(RequiredDate)` を 2 回（降順 D）→ 次へ → 末尾へ → 先頭へ（各操作の後に確かめる） | `受注日の昇順`：昇順の直後「1 / 3 ページ」・先頭行 = i = 1。次へ：「2 / 3 ページ」、20 行、先頭行 = i = 21。末尾へ：「3 / 3 ページ」、5 行、先頭行 = i = 41。先頭へ：「1 / 3 ページ」、先頭行 = i = 1。`要求納期の降順`：降順の直後「1 / 3 ページ」・20 行が D[0..19]（先頭行 = i = 38）。次へ：「2 / 3 ページ」・D[20..39]。末尾へ：「3 / 3 ページ」・5 行が D[40..44]。先頭へ：「1 / 3 ページ」・D[0..19]。どの移動でも `lblTotalCount` = 「全 45 件」 |
| W-8 `並べ替え_検証エラーの後も並べ替えを維持する`（TestCase：`受注日の昇順`／`要求納期の降順`／`要求納期の降順_形式の違反`） | EV-ORD-102 手順 1・3, EV-ORD-104, EV-ORD-105 手順 5, DEC-ORD-03, DEC-CMN-05, 決定 1, 決定 3 | 顧客 K の受注 45 件（W-7 と同じ 2 つのデータ） | K で検索 → 並べ替え（`受注日の昇順`：`見出し(OrderDate)` を 1 回／`要求納期の降順`・`要求納期の降順_形式の違反`：`見出し(RequiredDate)` を 2 回）→ 違反を入れて検索（エラー。`受注日の昇順`・`要求納期の降順`＝開始 `2197/03/11`・終了 `2197/03/10`／`要求納期の降順_形式の違反`＝`txtOrderDateFrom` に `abc`）→ 次へ | エラーの直後：一覧・`lblPageInfo`（「1 / 3 ページ」）・先頭行がそのまま（`受注日の昇順`：i = 1／`要求納期の降順`・`要求納期の降順_形式の違反`：i = 38）、`Messages()` は (エラー, `MsgRelation`)（`形式の違反`は `Messages()` が空・`lblOrderDateFromError` = `MsgFormat`）。次へ後：「2 / 3 ページ」、先頭行 = `受注日の昇順`：i = 21／`要求納期の降順`・`要求納期の降順_形式の違反`：D[20]（並べ替えのまま）、`lblTotalCount` = 「全 45 件」。（次へ後にエラーが消えることは N-3） |

- **0 件の一覧で並べ替えても 0 件の知らせを出す**（`DEC-ORD-17`）は、押す前に 0 件の知らせが出ていて押す前後が同じになるので、N-4 に入れた（1.5）。
- 現在の並べ替え列・方向を示すこと（`DEC-ORD-16`）の形は期待にしない（8 章）。

### 4.7 CL：条件クリア（`EV-ORD-103`・`SC-ORD-01-B02`・`DEC-CMN-16`）

**「条件なしの検索と同じ結果」の確かめ方**：件数そのものを決め打ちにしない。**テストの始め（条件を入れる前）に、受注一覧を開いた初期表示の 20 行・総件数・ページ情報を基準 b として読み**、クリアの後が b と同じになることで確かめる（E2E は逐次で、b を読んだ後に受注を足す所は無い）。補助 `ExpectBaselineAsync(b)`：`lblTotalCount`・`lblPageInfo` が b と同じ、一覧が b の並び、`txtPageNo` = 1。`ExpectInitialInputsAsync()`：5 つの入力が初期（`ddlCustomer`・`ddlEmployee` の選択が空、`txtOrderDateFrom`・`txtOrderDateTo` が空、`ddlShippedStatus` が「すべて」）。

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| CL-1 `クリア_ボタンの配置と表示名と活性` | SC-ORD-01-B02, EV-ORD-103, 規約：画面共通（入力支援のボタンはメインボタンに含まれず、画面定義書の配置に従う）、DEC-CMN-10・決定 1（待ちに使うメッセージの根拠） | 顧客 K（受注 0 件） | (1) 受注一覧を開く。(2) K で検索（0 件）。(3) 開始 `2197/03/11`・終了 `2197/03/10` で検索（関連チェックの違反）。各状態で確かめる。**(2)・(3) の終わりの印として、知らせ・エラーの行が出るのを待つ**（(2)＝(情報, `MsgNone`) の 1 行、(3)＝(エラー, `MsgRelation`)・(情報, `MsgNone`) の 2 行。待ちだけで、期待にはしない） | 各状態（初期・0 件・検証エラーの後）で：`btnClear` が 1 つあり、キャプション「条件クリア」、活性（`SC-ORD-01-B02` 活性「常時」）。**配置**（初期の状態で）：`pnlSearch` の中に `btnClear`・`ddlCustomer`・`ddlEmployee`・`txtOrderDateFrom`・`txtOrderDateTo`・`ddlShippedStatus` がある（各 1）、`pnlSearch` の中に `dgvOrderList`・`lblPageInfo` は無い。`pnlFooter` の中に `btnClear` は無く、`btnMain` で始まるボタンが 5 つ（メインボタンに含まれない） |
| CL-2 `クリア_入力欄が初期の状態に戻り一覧は条件なしの検索と同じになる` | EV-ORD-103（手順 1・3）, SC-ORD-01-I01〜I05, EV-ORD-102（手順 2 以降）, SC-ORD-01-I06〜I08, EV-ORD-102（手順 5：条件を保持）, EV-ORD-104（入力：保持された検索条件）, DEC-ORD-04 | 顧客 K・担当者 E。K・E の受注 45 件（`NewOrdersSequence(k, 45, Start2197, employeeId: e)`。未出荷） | (1) 受注一覧を開き、基準 b を読む。(2) 5 つの条件を入れる：K・E・開始 `2197/01/01`・終了 `2197/12/31`・「未出荷」。(3) 検索 → 「全 45 件」・「1 / 3 ページ」を確かめる。(4) `btnClear` → 下の期待を確かめる。(5) 次へ | (4) の後：5 つの入力がすべて初期（`ExpectInitialInputsAsync`）。**一覧が b と同じ**（`ExpectBaselineAsync(b)`）。`Messages()` は空。`lblOrderDateFromError`・`lblOrderDateToError` が空。待ち方：総件数が「全 45 件」でなくなるのを待つ。**(5) の後**：`lblPageInfo` が「2 / M ページ」（M は b から読む）、`lblTotalCount` が b の総件数と同じ（「全 45 件」でない。保持される条件は「条件なし」で、次のページ移動はその条件で動く。`DEC-ORD-04`） |
| CL-3 `クリア_並べ替えとページが既定に戻りその後の検索も既定の並び` | EV-ORD-103（手順 2・3）, EV-ORD-102（手順 3：並べ替えは現在の指定を維持する）, SC-ORD-01-I06 | 顧客 K の受注 21 件（2197 年。ページが 2 つ以上あることの保証） | (1) 受注一覧を開き、基準 b を読む。**（段 2 で足した準備：b の 2 ページ目の並びを画面から読むために、次へ → 一覧が b と違うのを待って読む → 先頭へ → b と同じに戻るのを待つ。期待の追加ではなく、(5) の「b の 2 ページ目の並び」を比べるための読み取り）** (2) `見出し(OrderID)` を押す（昇順）→ 1 行目の受注 ID が b の 1 行目と異なることを待つ。(3) 次へ → 「2 / M ページ」。(4) `btnClear`。(5) **次へ → 「2 / M ページ」**。(6) `btnMain1`（条件は無いまま） | (4) の後：`ExpectBaselineAsync(b)`（受注日の降順・同日は受注 ID の降順＝基準 b の並びに戻り、「1 / M ページ」・`txtPageNo` = 1）。(5) の後：「2 / M ページ」（b の 2 ページ目の並び）。**(6) の後：「1 / M ページ」・`txtPageNo` = 1・b の 1 ページ目の並び**（検索はページを 1 に戻す〔`EV-ORD-102` 手順 3〕ので、押す前の 2 ページ目と違う。並べ替えは現在の指定のまま維持されるので、クリアが並べ替えの状態を既定に戻していなければ、受注 ID の昇順に戻る） |
| CL-4 `クリア_0件の知らせや前の検索のエラーの後でも条件なしの一覧に戻る`（TestCase：`0件`／`関連チェック`／`項目の違反`） | EV-ORD-103（手順 1・3）, SC-ORD-01-B02（活性「常時」）, EV-ORD-101（手順 7：0 件の知らせは 0 件のときだけ）, DEC-CMN-12, DEC-CMN-16（前の検索のエラーを、条件クリアの後に残さない）, DEC-CMN-04, DEC-CMN-05, DEC-ORD-09, DEC-ORD-03, 決定 1, 決定 3 | 顧客 K（受注 0 件）、別の顧客 L の受注 1 件（2197 年）。基準 b は、その受注を含む初期表示で読む（b が 0 件でないことを、テストが自分で入れた行で保証する） | `0件`：K で検索 → (情報, `MsgNone`) の 1 行・「全 0 件」を確かめ、`btnClear`。`関連チェック`：開始 `2197/03/11`・終了 `2197/03/10` で検索 → (エラー, `MsgRelation`) の 1 行を確かめ、`btnClear`。`項目の違反`：`txtOrderDateFrom` に `abc`・`txtOrderDateTo` に `2197-01-05` で検索 → `lblOrderDateFromError`・`lblOrderDateToError` の**両方** = `MsgFormat`（`Messages()` は空）を確かめ、`btnClear` | 3 ケースとも：5 つの入力が初期、一覧が b と同じ、**`Messages()` が空**（0 件の知らせも前のエラーも残らない。クリアの結果は 0 件でない）、`lblOrderDateFromError`・`lblOrderDateToError` が空。**待ち方**：`0件` は、総件数が「全 0 件」でなくなる（一覧が b と同じになる）のを待ってから確かめる。`関連チェック`・`項目の違反` は、検証エラーの後も一覧が b のまま残る（`DEC-ORD-03`）ので、**先に `ExpectInitialInputsAsync()` で、入れた値が消えて入力が初期になるのを待つ → 一覧が b と同じ → `Messages()` が空**の順で確かめる |

- `CL-5`（詳細から戻っても一覧はクリアした状態のまま）は範囲外（詳細が無い）。**多重クリックのケースは 4.9（X-1・X-2。決定 2）**。

### 4.8 N：メッセージの重なりと、前の検索のエラーの持ち越し（`DEC-CMN-10`・`12`・`17`、規約「同時に当たるメッセージをすべて出す」）

領域に出うるメッセージ：0 件の知らせ（情報。`EV-ORD-101` 手順 7）、関連チェックの違反（エラー。`DEC-CMN-04`）。項目単位の違反は項目の直下だけ（`DEC-CMN-05`。決定 3）。警告・完了の知らせ・`ERR-CONFLICT`・`ERR-NOTFOUND`・`ERR-BIZ` を出す操作は、この画面に無い。1 件を 1 行にし、エラー → 警告 → 情報の順に並べる（規約「画面共通」）。

| ケース | 根拠 | 前提 | 操作 | 期待（`Messages()`） |
| --- | --- | --- | --- | --- |
| N-1 `検索_検証エラーと0件の知らせが両方出る` | 規約：同時に当たるメッセージ, DEC-CMN-10, DEC-CMN-04, EV-ORD-101 手順 7, EV-ORD-102 手順 4, DEC-ORD-03, 決定 1 | 受注の無い顧客 K。受注が 1 件ある顧客 L | (1) K で検索（0 件）。(2) 続けて、開始 `2197/03/11`・終了 `2197/03/10` で検索。(3) 続けて、開始・終了を空にして検索。(4) (2) の状態に戻し、開始・終了を空にしてから `ddlCustomer` で L を選んで検索 | (1) 1 行：(情報, `MsgNone`)。(2) 2 行：**(エラー, `MsgRelation`) が先**、続いて (情報, `MsgNone`)。一覧は 0 行のまま、`lblTotalCount` = 「全 0 件」、`lblPageInfo` = 「1 / 1 ページ」、ページ移動の 4 つが非活性。`lblOrderDateFromError`・`lblOrderDateToError` は空。`ddlCustomer` は K のまま、入力欄は入れた値のまま。(3) 1 行：(情報, `MsgNone`) だけ（エラーの行は残らない。`MsgNone` は 1 行で、2 行に重ならない）。(4) 行が 0 件。一覧が 1 行、`lblTotalCount` = 「全 1 件」 |
| N-2 `検索_項目の違反と0件の知らせが両方出る` | 規約：同時に当たるメッセージ, DEC-CMN-11, DEC-CMN-05, DEC-ORD-09, EV-ORD-101 手順 7, DEC-ORD-03, 決定 1, 決定 3 | 受注の無い顧客 K | (1) K で検索（0 件）。(2) 続けて、`txtOrderDateFrom` に `abc`（`txtOrderDateTo` は空）で検索 | (1) `Messages()` は 1 行：(情報, `MsgNone`)。(2) `Messages()` は 1 行：**(情報, `MsgNone`) だけ**（エラーの行は無い。違反は領域に出ない）。`lblOrderDateFromError` = `MsgFormat`、`lblOrderDateToError` は空。一覧は 0 行のまま、`lblTotalCount` = 「全 0 件」、`lblPageInfo` = 「1 / 1 ページ」、ページ移動の 4 つが非活性。`ddlCustomer` は K のまま、`txtOrderDateFrom` は `abc` のまま。待ち：(2) は `lblOrderDateFromError` が `MsgFormat` になるのを条件で待つ（押す前は空） |
| N-3 `メッセージ_前の検索のエラーは次の操作の後に消える`（TestCase：`関連チェック_次へ`／`関連チェック_並べ替え`／`関連チェック_ページ番号`／`項目の違反_次へ`／`項目の違反_並べ替え`／`項目の違反_ページ番号`） | DEC-CMN-12, DEC-CMN-04, DEC-CMN-05, EV-ORD-104・105, DEC-CMN-08, 決定 1, 決定 3 | 顧客 K の受注 45 件（i 番目 = `2197/01/01` + i 日） | K で検索 → 違反を入れて検索（`関連チェック_*`＝開始 `2197/03/11`・終了 `2197/03/10`／`項目の違反_*`＝`txtOrderDateFrom` に `abc`・`txtOrderDateTo` に `2197-01-05` の両方）→ エラーが出ていることを確かめる（`関連チェック_*`＝`Messages()` が (エラー, `MsgRelation`) の 1 行／`項目の違反_*`＝**`lblOrderDateFromError`・`lblOrderDateToError` の両方 = `MsgFormat`**・`Messages()` は空）→ `次へ`：`btnPageNext`／`並べ替え`：`見出し(OrderDate)`／`ページ番号`：`txtPageNo` に 2 を入れて Enter | 操作の後：`Messages()` は空・`lblOrderDateFromError` と `lblOrderDateToError` は空（入力欄は入れた値のまま：`関連チェック_*` は `2197/03/11`・`2197/03/10`、`項目の違反_*` は `abc`・`2197-01-05`）。一覧は直前の検索条件で動く（`次へ`：「2 / 3 ページ」・`txtPageNo` = 2・4 つとも活性・先頭行 = i = 25／`並べ替え`：「1 / 3 ページ」・`txtPageNo` = 1・前・先頭は非活性、次・末尾は活性・先頭行 = i = 1／`ページ番号`：「2 / 3 ページ」・`txtPageNo` = 2・4 つとも活性・先頭行 = i = 25）。`lblTotalCount` = 「全 45 件」 |
| N-4 `メッセージ_0件の知らせは並べ替えの後も出し続け_前の検索のエラーは消える` | DEC-CMN-12, DEC-ORD-17, DEC-CMN-10, EV-ORD-105, 決定 1 | 受注の無い顧客 K | K で検索（0 件）→ 開始 `2197/03/11`・終了 `2197/03/10` で検索（2 行：(エラー, `MsgRelation`)・(情報, `MsgNone`)）→ `見出し(OrderDate)` | 操作の後：`Messages()` は 1 行：(情報, `MsgNone`) だけ（エラーの行は消え、0 件の知らせは残る。押す前の 2 行と違う）。`lblTotalCount` = 「全 0 件」・`lblPageInfo` = 「1 / 1 ページ」 |

### 4.9 X：送信中の 2 回目の操作（決定 2。`DEC-ORD-85` と同じ形）

サーバの呼び出しの間の 2 回目の操作を、**送らない**（防ぎ方は実装に任せる：非活性・再入の旗など）。期待は**サーバへの要求が 1 件だけ**。待ち方は 1.5「送信中の 2 回目の操作」。1 回目の前に中継の受信件数 `n` を読み、**最後に受信件数・完了件数が `n + 1`（1 件）**で、画面は 1 回目の結果だけを表す。

| ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- |
| X-1 `送信_送信中の2回目の操作は止める`（TestCase：`検索`／`次へ`／`見出し`／`条件クリア`／`ページ番号`） | 決定 2, DEC-ORD-85, EV-ORD-102（検索）・EV-ORD-104（ページ移動）・EV-ORD-105（並べ替え）・EV-ORD-103（条件クリア）, DEC-CMN-08 | 顧客 K の受注 45 件（`NewOrdersSequence(k, 45, Start2197)`）。`条件クリア`は、受注一覧を開いた初期表示を基準 b として読む。準備（中継を止めない）：`検索`＝K で検索 → 次へ（「2 / 3 ページ」）／`次へ`・`見出し`・`ページ番号`＝K で検索（「1 / 3 ページ」）／`条件クリア`＝K で検索 | 中継の応答を 3500 ms 止める。1 回目を押す → 受信件数 `n + 1` を待つ → 同じ操作をもう 1 回押す（1.5。**押すのはメッセージ（`PostMessage`）。押す前の `IsEnabled` の確認はしない**：非活性のコントロールには届かず、UI が塞がっていてもキューに積まれる。段 2 の実測で改めた）。`検索`＝`btnMain1`／`次へ`＝`btnPageNext`／`見出し`＝`見出し(OrderDate)`／`条件クリア`＝`btnClear`／`ページ番号`＝`txtPageNo` に 2 を入れて Enter | 応答が届いた後：`検索`＝「1 / 3 ページ」・先頭行 = i = 45／`次へ`＝「2 / 3 ページ」（3 / 3 でない）・先頭行 = i = 25／`見出し`＝受注日の昇順（先頭行 = i = 1。もう 1 回通ると降順に戻る）／`条件クリア`＝基準 b と同じ（`ExpectBaselineAsync(b)`）／`ページ番号`＝「2 / 3 ページ」・先頭行 = i = 25。**どれも、受信件数・完了件数 = `n + 1`（1 件）**（2 回目が送られていない。固定 2 秒の待ちの後に確かめる） |
| X-2 `送信_止めた後の次の操作は送られる` | 決定 2（防ぎ方が呼び出しの後に戻ること）, EV-ORD-104 | 顧客 K の受注 45 件 | X-1 の `検索` と同じ（検索を 2 回押し、1 件だけ送られた後）→ 続けて 次へ（中継は止めない） | 「2 / 3 ページ」・先頭行 = i = 25。**受信件数が X-1 の後より 1 増える**（抑止の旗・非活性が呼び出しの後に戻っていない実装を落とす） |

## 5. 期待値の変更の一覧（コミットのトレーラー用）

- 変える：**無い**（新しいプロジェクト・新しいケースだけ）。
- 足す（期待値の変更ではない）：E-1、I-1〜I-4、Q-1〜Q-10、G-1〜G-5、P-1〜P-11、W-1〜W-8、CL-1〜CL-4、N-1〜N-4（N-2 を含む）、X-1・X-2（メソッド 49・テストケース 89）。内訳：E 2（E-1 が 2）＋ I 4 ＋ Q 12（Q-6・Q-8 が 2 ずつ、Q-9・Q-10 が 1 ずつ）＋ G 6（G-4 が 2）＋ P 24（P-1 が 1、P-2 が 2、P-3 が 7、P-4 が 3、P-5 が 1、P-6 が 2、P-7 が 1、P-8 が 2、P-9 が 1、P-10 が 2、P-11 が 2）＋ W 20（W-1 が 7、W-2・W-3・W-6・W-7 が 2 ずつ、W-8 が 3、W-4・W-5 が 1 ずつ）＋ CL 6（CL-4 が 3）＋ N 9（N-1・N-2・N-4 が 1 ずつ、N-3 が 6）＋ X 6（X-1 が 5、X-2 が 1）＝ 89。前の版（70）からの増分 19：形式の違反の変種 5（Q-6・G-4・P-6・W-8・CL-4 が各 +1）＋ N-3 の `項目の違反_*` 3 ＋ Q-8（2）・Q-9（1）・N-2（1）の 4 ＋ 強調 Q-10 の 1 ＋ 多重クリック X-1（5）・X-2（1）の 6。

## 6. 段 2 で失敗する見込み（Red の確かめ方）

落ちるか通るかは見込みで書かず、HEAD の実装で流して確かめる（落ち方の例を報告に書く）。

- **Red の土台（段 2 で置く。要素なし）**：`Program.cs` の選択ダイアログ（`SelectScreenDialog`・`btnSelectOrdTf`・`btnSelectForm1`）と、**`OrdTfList` の窓（要素なし）**を、ビルドが通り窓を開ける最小の土台として置く（`TESTING.md` 段 2）。**土台が無いと、E2E は選択ダイアログの待ちで落ち、Red（アサーションの失敗）にならない**。ホストの名前解決（2.4）は段 4（Red の段では、ホストの `ordTfWebApi` は不要）。
- **E-1 の `受注一覧` も、土台の窓の題名が「受注一覧」・窓の名前が `OrdTfList` なら最初から通りうる**（振り分けだけを確かめるため）。土台の窓の `Text` は「受注一覧」にしてよいが、通ったときは「最初から通ったケース」に挙げ、`btnSelectOrdTf` の振り分けを壊して（`OrdTfList` を開かない）落ちることを段 2 で確かめて戻す。
- **見込み**：土台の窓に `ddlTransmission`・`dgvOrderList` などの要素が無いので、E-1 の `サンプル画面`（既存の `Form1` を開く＝土台で通る）と、土台で通りうる E-1 の `受注一覧` を除く 86〜87 件が落ちる（89 件中）。**落ちる順**：土台の窓はサーバを呼ばないので、`OpenOrdTfAsync` を通るケースは、まず「起動から初期表示までに完了件数が 1 以上増えた」の Assert で落ちる（要素の確かめ〔1.3〕より先。この Assert は時間切れの例外ではなく `Expected: greater than n ／ But was: n` の形（n は起動の前に読んだ完了件数。中継の件数は `[OneTimeSetUp]` から積み上がるので、最初のケースでは 0、2 件目以降は前のケースまでの積み上がり。段 2 の報告には実際の値を書く））。要素の確かめで落ちるのは、`OpenOrdTfAsync` を使わないケースだけ。アプリの起動・ログインで落ちるのは Red ではない。**段 2 では画面に要素を足さない。**
- **最初から通る見込み（1〜2 件）**：E-1 の `サンプル画面`（既存の画面を選んで開く振り分けだけ）と、土台次第で `受注一覧`。何も確かめていないことにならないよう、**段 2 で `btnSelectForm1`（と `btnSelectOrdTf`）の振り分けを壊して（`Form1`／`OrdTfList` を開かない）落ちることを確かめ、戻す**（壊した箇所・落ち方の例〔`But was:` など実際の値〕・戻した後の全件の結果を、段 2 の報告に書く。戻したファイルの更新時刻を今にしてから流す）。
- **段 4 の後（Green）の壊す確かめ**（`TESTING.md` 4 の 3。実装を 1 か所ずつ一時的に壊し、落ちたケース・落ち方の例・戻した後の全件の結果を、テスト仕様に書く）：

| 壊し方 | 落ちるはずのケース |
| --- | --- |
| 見出しの列の対応を 1 列ずつ別の列に取り違える（7 通り） | W-1（該当列） |
| 見出しの並べ替えを `DataGridView` の既定（画面の 20 行だけを並べ替える。サーバの検索を呼ばない）にする | W-4（先頭行が i = 25〜6 のうちの i = 6）・W-6・W-7 |
| 毎回反転する（列が変わっても方向を引き継ぐ／昇順から始めない） | W-1・W-2 |
| 並べ替えでページを 1 に戻さない | W-4 |
| 並べ替えで、保持した検索条件でなく入力欄の値で検索する | W-5 |
| 検索で並べ替えを忘れる（既定に戻す） | W-6 |
| ページ移動・ページ番号の入力で並べ替えを忘れる | W-7・P-5 |
| 検証エラーのとき並べ替えを捨てる | W-8 |
| **並べ替えの方向だけを忘れる**（検索・ページ移動・検証エラーの後に、列は保ち、方向を昇順に戻す） | W-6・W-7・W-8（`要求納期の降順`）、P-5 |
| **並べ替えの列だけを忘れる**（同じ場面で、列を既定の列に戻し、方向は保つ） | W-6・W-7・W-8（`要求納期の降順`）、P-5 |
| 不可の列（合計金額・状況）の見出しに処理を付ける | W-3（ページが 1 に戻る・中継の件数が増える） |
| 前の検索のエラーを、次の操作の応答でも出す（ページ移動・ページ番号の入力・並べ替えのどれか、または項目の直下／共通メッセージ領域のどちらかで持ち越す） | N-3（該当の TestCase）・N-4（エラーの行が残る） |
| 0 件のとき並べ替えで知らせを消す／0 件の Enter で知らせを消す | N-4・P-9・P-11 |
| `txtPageNo` を、ページが 1 つ以下（0 件を含む）のとき非活性にする | P-8 |
| **空・整数でない値の Enter でもサーバを呼ぶ（今のページを検索し直す）** | P-4（受信件数が `n + 1`。段 4 の今の実装で、`abc`〔期待 4・実際 5〕・`1.5`〔期待 9・実際 10〕・空が落ちることを確かめた） |
| 1 ページで範囲外（`99`・`0`）を入れたとき、1 ページ目のままにしない | P-10 |
| `txtPageNo` で Enter を押すと検索の既定ボタンが動く（ページが 1 に戻り、入力欄の条件で検索） | P-2・P-5 |
| ページ番号の範囲外を詰めない／整数でない値で移る／20 桁の整数を整数として受けない | P-3・P-4 |
| ページ番号の検証エラーの後に、直前の条件でなく入力欄の条件を使う | P-6 |
| P層が、B層の戻り値のページ番号・総ページ数でなく、入力を詰めた値（P-7：保持した総ページ数 3 の範囲内の 3）で、ページ情報・`txtPageNo`・保持するページを出す | P-7（`lblPageInfo` が「3 / 1 ページ」・`txtPageNo` = 3） |
| `txtPageNo` に今のページ番号を出さない／並びを変える | P-1 |
| 「条件クリア」を `pnlFooter` に置く（メインボタンに数える）／クリアが入力欄・並べ替え・ページ・保持する条件のどれかを戻さない | CL-1・CL-2・CL-3 |
| クリアの応答で前の検索のエラー（0 件の知らせ含む）を残す | CL-4 |
| 起動の振り分けを壊す（`Form1` を開かない／`OrdTfList` を開かない） | E-1 |
| 一覧を編集できる・新しい行の入力用の行を出す（`ReadOnly`・`AllowUserToAddRows`） | I-2 |
| **フッタを壊す**（`btnMain2` を活性にする／メインボタンを 1 つ消す／`btnMain1` のキャプションを変える） | I-3（落ちる行は活性・数・キャプションの期待。「要素が無い」ではない） |
| **メッセージの種類の印を入れ替える**（0 件の知らせをエラーの印〔`msgError`〕で出す／関連チェックの違反を情報の印で出す） | Q-4・Q-5・N-1（落ちる行は (種類, 文言) の種類の期待。文言は同じ） |
| **並べ替え・検索でページを 1 に戻しても `txtPageNo`・4 つのボタンの活性を更新しない** | G-1・G-2・W-4・W-6・N-3（`並べ替え`）・CL-3 |
| **形式の違反を共通メッセージ領域に出す（項目の直下に出さない）／直下の文言を残す** | Q-6（`形式の違反`）・Q-8・Q-9・N-2・N-3（`項目の違反_*`）・CL-4（`項目の違反`） |
| **形式の違反のときに 0 件の知らせを消す** | N-2 |
| **納期遅延の行の強調を外す／未出荷または出荷済の行にも付ける（同じ色でも別の色でも。遅延でない行どうしの色が違うことで落ちる）／選択が残って色が混ざる** | Q-10（外す・付ける＝色の相対の期待。選択＝前提の Assert） |
| **送信中の 2 回目を止めない（再入の旗が無い・非活性にしない）** | X-1（5 つとも。受信件数が `n + 2`） |
| **抑止の旗を呼び出しの後に戻さない（次の操作が送られない）** | X-2 |
| **初期表示を InProcess の論理名（`ordTfInProcess`）で出す**（環境変数を渡しても既定値で呼ぶ） | I-1〜I-4・CL-* の「中継の完了件数が 1 以上増えた」の期待の行（一覧は出るのでダイアログは出ない。ダイアログの検知で落ちない） |

### 6.1 段 4 の壊す確かめの結果（Green の途中。1 か所ずつ壊し、該当ケースを流し、戻した）

実装（`OrdTfList.cs`・`OrdTfBaseForm.cs`）を 1 か所だけ一時的に壊して、表のケースを流した結果。戻した後は、戻したファイルの更新時刻を今にして組み直し、Q-4・Q-8・Q-10・W-4・I-3 を流して 6 件合格を確かめた（全件の結果は、全件の流しの後に書き足す）。

| 壊し方（実際に入れた変更） | 流したケース | 落ちたケース（落ち方の例。実際の値） |
| --- | --- | --- |
| 見出しの列の対応を取り違える（`CustomerName` を `EmployeeName` で並べる） | W-1（`CustomerName`） | 落ちた。一覧の受注 ID の並び：期待 `160055, 160053, 160054`・実際 `160055, 160054, 160053` |
| 並べ替えでページを 1 に戻さない（`DoSearchRetained(this.pPageNo)`） | W-4 | 落ちた。`lblPageInfo` 期待 `1 / 3 ページ`・実際 `2 / 3 ページ` |
| 検索で並べ替えを忘れる（検索の呼び出しに列なし・昇順を渡す） | W-6 | 2 件とも落ちた（`受注日の昇順`・`要求納期の降順`。一覧の先頭の受注 ID が違う） |
| ページ移動・ページ番号の入力で並べ替えを忘れる（保持した検索の呼び出しに列なし・昇順を渡す） | W-7・P-5 | 3 件とも落ちた（P-5：先頭行 期待 `20\|160196`・実際 `20\|160235`。W-7 の 2 件） |
| 並べ替えの方向だけを忘れる（保持した検索の呼び出しで、列は保ち昇順にする） | W-7・P-5・W-8 | 落ちた：P-5・W-7（`要求納期の降順`）・W-8（`要求納期の降順`・`要求納期の降順_形式の違反`）。昇順の `受注日の昇順` は通った（想定どおり） |
| 不可の列（状況）の見出しに処理を付ける | W-3 | `Status` が落ちた（`lblPageInfo` 期待 `2 / 3 ページ`・実際 `1 / 3 ページ`＝ページが 1 に戻った）。`TotalAmount` は通った（状況だけ壊したため） |
| `txtPageNo` を、ページが 1 つ以下のとき非活性にする | P-8 | 2 件とも落ちた（`0件`・`1ページ`。`txtPageNo` の活性 期待 True・実際 False） |
| `btnMain2` を活性にする | I-3 | 落ちた（`btnMain2` の活性 期待 False・実際 True。「要素が無い」ではない） |
| 納期遅延の強調を全行に付ける | Q-10 | 落ちた（`納期遅延の行の色が未出荷の行と同じ`。色は `255,182,193` 同士） |
| 納期遅延の強調を外す | Q-10 | 落ちた（同じ Assert。色は `255,255,255` 同士） |
| 選択を残す（`ClearSelection` の代わりに 1 行目を選択） | Q-10 | 落ちた（前提の Assert：`（前提）選択行がある（行 0）`。強調の失敗と区別できている） |
| 送信中の 2 回目を止めない（`busy` の判定を外す） | X-1（5 件とも） | 5 件とも落ちた（受信件数 期待 `n + 1`・実際 `n + 2`。例：期待 5・実際 6／期待 10・実際 11） |
| クリアで並べ替えを戻さない（`pSortColumn = null` を外す） | CL-3 | 落ちた（一覧（基準 b）の受注 ID の並びが違う） |
| 0 件の知らせをエラーの印（`msgError`）で出す | Q-4 | 落ちた（`Messages()` 期待 `情報：該当するデータがありません。`・実際は先頭が `エラー：`＝種類が違う。文言は同じ） |
| ページ番号の範囲外の詰めを壊す（上限を詰めずに別の値にする） | P-3 | 3 件が落ちた（`99`・`99999999999`・`99999999999999999999`。`lblPageInfo` 期待 `3 / 3 ページ`・実際 `2 / 3 ページ`）。**最初に入れた壊し方（`DoMove` の範囲外の確かめを外すだけ）は、`ParsePageNo` が先に詰めるので 10 件とも通った**（二重の守りの一方なので落ちない。壊し方として弱かったので、`ParsePageNo` 側の壊し方に替えた） |
| 次ページ・末尾のボタンを常に活性にする | G-1 | 落ちた（4 つのボタンの活性 期待 `1100`） |
| 項目の違反を項目の直下に出さない（共通メッセージ領域へ出す） | Q-8 | 2 件とも落ちた（`lblOrderDateFromError` 期待 `受注日は yyyy/MM/dd の形式で指定してください。`・実際は空） |

### 6.2 残りの壊す確かめの一覧（段 4 の続き。流すのは後。壊す箇所＝`OrdTfList.cs`・`OrdTfBaseForm.cs`）

| # | 壊す箇所（1 か所） | 流すケース | 期待する落ち方（落ちるべき期待の行） |
| --- | --- | --- | --- |
| R1〜R6 | 見出しの列の取り違え（`DoSort` で列 `OrderID`／`EmployeeName`／`OrderDate`／`RequiredDate`／`ShippedDate`／`ShipperName` を、それぞれ別の列に替える。6.1 で済んだ `CustomerName` 以外の 6 通り） | W-1（該当の TestCase） | 一覧の受注 ID の並びが期待と違う |
| R7 | 並べ替えを `DataGridView` の既定（画面の 20 行だけ。サーバを呼ばない）にする（見出しの処理で `DoSort` を呼ばず、`dgvOrderList.Sort` を呼ぶ） | W-4・W-6・W-7 | W-4：先頭行が全体の並びと違う／中継の完了件数が増えない（`Act` の完了件数の Assert） |
| R8 | 並べ替えで、保持した検索条件でなく入力欄の値で検索する（`DoSort` が `DoSearch` を呼ぶ） | W-5 | 一覧の受注 ID の並び（入力欄の顧客の行になる） |
| R9 | 検証エラーのとき並べ替えを捨てる（`DoSearch` のエラーの道で `pSortColumn = null`） | W-8 | 一覧の並び・ページ情報の期待 |
| R10 | 毎回反転する（別の列でも方向を引き継ぐ／昇順から始めない：`DoSort` の else で `pSortDescending` を触らない） | W-1・W-2 | W-2：別の列の 1 回目が降順になり、一覧の並びが違う |
| R11 | 前の検索のエラーを次の操作の応答でも出す（`SetMessages` を呼ばない／共通メッセージ領域を作り直さない、または `SetFieldError` を呼ばない） | N-3（各 TestCase）・N-4 | `Messages()`（エラーの行が残る）・`lblOrderDateFromError`／`To`（文言が残る） |
| R12 | 0 件のとき並べ替えで知らせを消す／0 件の Enter で知らせを消す（`ShowList` の 0 件の知らせを外す） | N-4・P-9・P-11 | `Messages()`（0 件の知らせが無い） |
| R13 | `txtPageNo` で Enter を押すと検索の既定ボタンが動く（`AcceptButton = btnMains[0]`） | P-2・P-5 | P-2：ページが 1 に戻る／P-5：入力欄の条件で検索される |
| R14 | 20 桁の整数を整数として受けない（`ParsePageNo` を `int.TryParse` に替える） | P-3（`99999999999999999999`） | 最終ページへ移らない（`lblPageInfo`） |
| R15 | P層が B層の戻り値のページ番号・総ページ数でなく、入力を詰めた値でページ情報・`txtPageNo`・保持するページを出す（`ShowList` で `rv.PageNo` の代わりに `ParsePageNo` の値） | P-7 | `lblPageInfo`（「3 / 1 ページ」）・`txtPageNo` = 3 |
| R16 | `txtPageNo` に今のページ番号を出さない／並びを変える（`pnlPager` の並びを替える） | P-1 | 並びの期待（先頭・前・番号・次・末尾の順） |
| R17 | 空・整数でない値でもサーバを呼ぶ（`txtPageNo_KeyDown` の `target == null` の道で `RunGuarded(DoMove(pPageNo))`） | P-4・P-11（P-11 は画面の値だけで通りうる） | P-4：受信件数が `n + 1`（実際の値を書く） |
| R18 | クリアが入力欄・並べ替え・ページ・保持する条件のどれかを戻さない（`DoClear` の 1 行ずつを外す。5 通り） | CL-2・CL-3 | 入力欄の初期値／並び／ページ情報／保持条件（その後の検索）の期待 |
| R19 | 「条件クリア」を `pnlFooter` に置く（メインボタンに数える） | CL-1・I-3 | フッタのボタンの数 |
| R20 | クリアの応答で前の検索のエラー（0 件の知らせ含む）を残す（`DoClear` が `SetMessages` を呼ばない） | CL-4 | `Messages()` |
| R21 | 起動の振り分けを壊す（`Program.cs` の `btnSelectOrdTf` で `OrdTfList` を開かない／`btnSelectForm1` で `Form1` を開かない） | E-1 | 窓が出ない／窓の名前の期待 |
| R22 | 一覧を編集できる・新しい行の入力用の行を出す（`ReadOnly = false`／`AllowUserToAddRows = true`） | I-2 | 編集可・追加行の期待 |
| R23 | メッセージの種類の印を入れ替える（関連チェックの違反を情報の印 `msgInfo` で出す） | Q-5・N-1 | `Messages()` の (種類, 文言) の種類 |
| R24 | 形式の違反のときに 0 件の知らせを消す（`DoSearch` のエラーの道の 0 件の知らせを外す） | N-2 | `Messages()` |
| R25 | 並べ替え・検索でページを 1 に戻しても `txtPageNo`・4 つのボタンの活性を更新しない（`ShowList` の該当行を外す） | G-1・G-2・W-4・W-6・N-3（`並べ替え`）・CL-3 | `txtPageNo`・ボタンの活性の期待 |
| R26 | 形式の違反のとき直下の文言を残す（`SetFieldError(…, "")` を外す） | Q-8・Q-9・N-2・N-3・CL-4 | `lblOrderDateFromError`／`To` |
| R27 | 抑止の旗を呼び出しの後に戻さない（`busy = false` を外す） | X-2 | 止めた後の次の操作が送られない（受信件数 `n + 1` で止まる） |
| R28 | ページ番号の検証エラーの後に、直前の条件でなく入力欄の条件を使う（`DoSearchRetained` が入力欄の値を使う） | P-6・W-8 | 一覧の並び・ページ情報 |
| R29 | `ParsePageNo` の範囲外の詰めを、先頭・最終でなく「移らない」にする | P-3・P-10 | `lblPageInfo`（詰めたページ） |

- 各行は、流す前に壊す箇所をその場で決める（上は方針）。落ちた行が「意図した期待の行」かは、流した結果の欄に「落ちた Assert の行（メッセージ）」で書く。落ちるはずが通った壊し方は、壊し方の弱さ（二重の守りなど）か、テストの穴かを書く。
- 戻した後は、戻したファイルの更新時刻を今にして組み直し、該当のケースを流して通ることを確かめる。

- **未実施の壊し方**：残りは上の一覧（R1〜R29）で行う。

**6.2 の結果（段 4 の続き。2026-12-11 05:26〜06:47。クライアントを 1 か所ずつ壊して組み直し、該当ケースを流し、戻して更新時刻を今にして組み直した）**。落ちた行は `OrdTf*Tests.cs:行`（根拠の期待の行）。`選択肢が無い` は UIA の揺れ（下の注）で、**意図した期待の行ではない落ち方**。

| # | 壊した箇所（実際） | 流したケース（落ち／通り） | 落ちた Assert の行と実際の値 | 意図した期待の行か |
| --- | --- | --- | --- | --- |
| R1 | `DoSort`：`OrderID` を `OrderDate` に替える | W-1 `OrderID`（1／0） | OrdTfSortTests.cs:83 一覧の受注 ID の並び：期待 168135,168136,168137・実際 168137,168136,168135 | はい |
| R2 | 同：`EmployeeName` → `CustomerName` | W-1 `EmployeeName`（1／0） | :83 並び：期待 168140,168138,168139・実際 168140,168139,168138 | はい |
| R3 | 同：`OrderDate` → `OrderID` | W-1 `OrderDate`（1／0） | :83 並びが期待と違う | はい |
| R4 | 同：`RequiredDate` → `ShippedDate` | W-1 `RequiredDate`（1／0） | :83 並びが期待と違う | はい |
| R5 | 同：`ShippedDate` → `RequiredDate` | W-1 `ShippedDate`（1／0） | :83 並びが期待と違う | はい |
| R6 | 同：`ShipperName` → `CustomerName` | W-1 `ShipperName`（1／0） | :83 並びが期待と違う | はい |
| R7 | 見出しの処理で `DoSort` でなく `dgvOrderList.Sort` | W-4・W-6×2・W-7×2（5／0） | :168・:212/239・:221/239・:212/260・:221/260（`Act` の完了件数 OrdTfTestBase.cs:173）期待 ≥ n+1（5・8・11・14・17）・実際 n（4・7・10・13・16） | はい（中継の完了件数が増えない） |
| R8 | `DoSort` が `DoSearchRetained` でなく `DoSearch`（入力欄の条件） | W-5（1／0） | :193 受注 ID の並び：期待 3 行（172147,172145,172146）・実際 1 行 | はい（1 回目は `要素が無い：dgvOrderList` で落ちた。再実行で並びの Assert） |
| R9 | `DoSearch` のエラーの道で `pSortColumn = null` | W-8（3／0） | :304 一覧：期待 `20\|168721`・実際 `20\|168725`（`168748`→`168770`・`168793`→`168815`） | はい |
| R10 | `DoSort` の別の列の分岐で `pSortDescending` を戻さない | W-1・W-2（1／8） | W-2 `受注日 2 回目`：:123 受注 ID の並び：期待 168860,168861,168862 | はい（W-1 は同じ列の反転なので通る） |
| R11a | `DoSearchRetained` が `SetMessages` を呼ばない | N-3（関連チェック_検索・並べ替え・ページ番号）・N-4（4／3） | N-3：OrdTfClearMessageTests.cs:262 `Messages()`：期待 0 件・実際 1 件／N-4：:284 期待 1 件・実際 2 件 | はい（項目の違反の 3 件は直下の文言なので通る） |
| R11b≡R26 | `ClearFieldErrors` が直下の文言を消さない | N-3（項目の違反×3）・CL-4（項目の違反）・Q-8・Q-9・N-2（4／9） | N-3 :263・CL-4 :158：`lblOrderDateFromError` 期待 空・実際 29 文字 | はい |
| R12 | `ShowList` の 0 件の知らせを外す | N-4・P-9・P-11×2（4／0） | N-4 :276・P-9（OrdTfPagingTests.cs:213）・P-11（:254）`Messages()`：期待 1 件・実際 0 件 | はい |
| R13 | `AcceptButton = btnMains[0]` | P-2×2・P-5（3／0） | P-2：:60 `lblPageInfo` 期待 `3 / 3 ページ`・実際 `1 / 3 ページ`、:65 期待 `2 / 3`・実際 `1 / 3`／**P-5：1 回目は :144 の `SelectCustomer` で `選択肢が無い`（ListItem 0 件・12.1 s。ExpandRetry の前の道具の揺れで、意図した行に届かなかった）。ExpandRetry を入れた後の再実行（Expand 1 回ずつ）：:148 `ExpectView` の `lblPageInfo` 期待 `2 / 3 ページ`・実際 `1 / 1 ページ`**（Enter で検索が動き、入力欄のページ 2 に移らない） | P-2：はい／**P-5：1 回目はいいえ（ExpandRetry の前の道具の揺れ）→ 再実行ではい（:148。意図した行）** |
| R14 | `ParsePageNo` を `int.TryParse` に | P-3 7 件（4／3） | :87 完了件数が増えない：`99999999999`（期待 ≥20・実際 19）・`-99999999999`・20 桁の正・負。`99`・`0`・`-5` は通る（int で読める） | はい |
| R15 | `ShowList` が戻りの代わりに要求したページを出す | P-7（1／0） | :184 `lblPageInfo`：期待 `1 / 1 ページ`・実際 `3 / 1 ページ` | はい |
| R16a≡R25 の一部 | `ShowList` が `txtPageNo` を更新しない | P-1・G-1・G-2・W-4・W-6×2・N-3×6・CL-3（13／0） | P-1 :31・G-1 :414・G-2 :437・W-4 :166・W-6 :241・N-3 :244・CL-3 :99：`txtPageNo` 期待 `1`／`2`・実際 空（N-3 の 3 件は 1 回目に `選択肢が無い`〔ListItem 0 件・12.1 s〕で落ちた。N-3 だけ再実行：6 件とも :244 で落ちた。ExpandRetry を入れた後の再実行でも 6 件とも :244 で落ちた〔`txtPageNo` 期待 `1`・実際 空。Expand は各 1 回〕。1 回目の `選択肢が無い` 3 件は、ExpandRetry の前の道具の揺れ） | はい |
| R16b | 前のページのボタンを入力欄の右へ置く | P-1（1／0） | :40 `btnPageNext` が `txtPageNo` の右にある（Left 期待 > -1280・実際 -1350） | はい |
| R17 | 空・整数でない値でも `DoMove` を呼ぶ | P-4×3・P-11×2（3／2） | :123 受信件数：`abc` 期待 12・実際 13／`1.5` 17・18／空 22・23。P-11 は通る（画面の値だけで通りうる。スペック通り） | はい |
| R18a | `DoClear` が日付の入力欄を戻さない | CL-2・CL-3（1／1） | CL-2：:74 `ExpectInitialInputs`：期待 空・実際 10 文字。CL-3 は通る（日付を入れない） | はい（CL-3 は日付の入力を持たない） |
| R18b | `DoClear` が `pSortColumn` を戻さない | CL-2・CL-3（1／1。CL-2 は再実行で通る） | CL-3：:107 一覧（20 行）の並び（1 回目の CL-2 は `選択肢が無い`〔ListItem 0 件〕で落ちた＝ExpandRetry の前の道具の揺れ。ExpandRetry を入れた後の再実行は CL-2 が通った） | CL-3：はい／CL-2 は並べ替えをしないので差が出ない |
| R18c | `DoClear` が `pSortDescending` を戻さない | CL-2・CL-3（0／2） | **通った**。`pSortColumn = null` の後の最初の並べ替えは別の列の分岐で `pSortDescending = false` にするため、観測できない | **等価な壊し方**（二重の守り。仕様どおり期待は変わらない。テストの穴ではない） |
| R18d | `DoClear` がページ 1 でなく今のページで検索 | CL-2・CL-3（1／1） | CL-3：:107 `lblPageInfo` 期待 `1 / 45 ページ`・実際 `2 / 45 ページ`。CL-2 は 1 ページ目のままなので通る | はい |
| R18e | `DoClear` が保持する顧客を戻さない | CL-2・CL-3（1／1） | CL-2（再実行）：:72 `lblTotalCount` 期待 `全 45 件` でない・実際 `全 45 件`（1 回目は `選択肢が無い`＝ExpandRetry の前の道具の揺れ。ExpandRetry を入れた後の再実行でも同じ :72 で落ちた。Expand は 1〜2 回）。CL-3 は顧客を指定しないので通る | はい |
| R19 | 「条件クリア」を `pnlFooter` に置く | CL-1・I-3（1／1） | CL-1：:32 検索領域の `btnClear` の数：期待 1・実際 0。**I-3 は通る**（`pnlFooter` の `btnMain` の接頭辞だけ数えるため、名前が `btnClear` のボタンは数えない。仕様の期待を持つのは CL-1） | CL-1：はい／I-3：落ちる見込みは誤り（見込みの直し：CL-1 だけ） |
| R20 | クリアの応答で `SetMessages` を呼ばない | CL-4（2／1） | :157 `Messages()`：期待 0 件・実際 1 件（`0件`・`関連チェック`）。`項目の違反` は通る（直下の文言） | はい |
| R21a | 起動で `btnSelectOrdTf` が `Form1` を開く | E-1（1／1） | OrdTfScreenTests.cs:31 `窓が出ない：OrdTfList`（出ている窓：SelectScreenDialog） | はい |
| R21b | 起動で `btnSelectForm1` が `OrdTfList` を開く | E-1（1／1） | :37 `窓が出ない：Form1`（出ている窓：SelectScreenDialog） | はい |
| R22a | `dgvOrderList.ReadOnly = false` | I-2（0／1） | **通った**。列の `ReadOnly = true` が残るので編集できない（等価な壊し方。二重の守り） | **等価な壊し方** |
| R22b | `AllowUserToAddRows = true` | I-2（1／0） | :79 `columnCount > 0 && v.Split(';').Length == columnCount`：期待 True・実際 False（追加用の行が増える） | **補助の守り（`GridRowElements` の列数の Assert）で落ちた。I-2 の期待の行には届いていない。追加用の行が出る作りは確実に落ちる** |
| R23 | 関連チェックの違反を `msgInfo` で出す | Q-5・N-1（2／0） | N-1 :179・Q-5 :254 `Messages()`：種類 `msgError` → `msgInfo`（期待 25 文字・実際 24 文字の文言ずれ＝種類の接頭辞） | はい |
| R24 | 形式の違反のとき 0 件の知らせを外す | N-2（1／0） | :219 `Messages()`：期待 1 件・実際 0 件 | はい |
| R25 | `ShowList` が 4 つのボタンの活性を更新しない | G-1・G-2・W-4・W-6×2・N-3×2 など（7／5） | N-3 :254・G-1 :414・G-2 :441・W-4 :170・W-6 :245：`Pager()` 期待 `0011`・実際 `1111` | はい |
| R27 | `RunGuarded` が `busy` を戻さない | X-2（1／0） | OrdTfClearMessageTests.cs:368（`Act` OrdTfTestBase.cs:180・183）完了件数 期待 ≥ 3・実際 2（止めた後の次の操作が送られない） | はい |
| R28 | `DoSearchRetained` が入力欄の条件を使う | P-6×2・W-8×3（5／0） | P-6 :168・W-8 :303 `lblPageInfo` 期待 `2 / 3 ページ`・実際 `1 / 3 ページ` | はい |
| R29 | `ParsePageNo` の範囲外を「移らない」（null）に | P-3 7 件・P-10×2（7／2） | P-3 :87 完了件数が増えない（`99`・`0`・`-5`・11 桁・20 桁の正負。期待 ≥n+1・実際 n）。**P-10 は通る**（1 ページで範囲外を入れても、詰めても移らなくても結果が同じ `1 / 1 ページ`・`txtPageNo` = 1） | P-3：はい／P-10：**等価な見え方**（P-3 が捉える。P-10 の目的は 1 ページのときの入力欄の活性と値） |

- **等価な壊し方（落ちなくてよい）**：R18c・R22a（ほかの守りが同じ結果を保証する）。R18a の CL-3・R18b の CL-2・R18d の CL-2・R18e の CL-3・R29 の P-10 は、その壊し方がそのケースの経路に無いため通った（ほかのケースが落とす）。
- **見込みの誤り**：R19 の I-3（接頭辞 `btnMain` だけ数える。CL-1 が落とす）。直しは不要（CL-1 が期待を持つ）。**テストの穴と判断したもの：なし**。
- **意図した行に届かなかった落ち方**：R13 の P-5 の 1 回目（ExpandRetry の前の道具の揺れ〔全件の流しの P-5 と同じ形〕で、意図した行に届かなかった。壊し方の副作用ではない。ExpandRetry の後の再実行は :148 の意図した行で落ちた）。
- **注：`選択肢が無い` の記録**：壊す確かめの全 40 回前後の流しで **5 回**（R13 の P-5、R16a の N-3×3、R18b の CL-2、R18e の CL-2。すべて ExpandRetry の前の道具の揺れ。ExpandRetry を入れた後の再実行では、R13 の P-5・R16a の N-3・R18e の CL-2 が意図した行で落ち、R18b の CL-2 は通った）。どれも `待った時間 約 12.1 s・見えた ListItem 0 件`（`ddlCustomer`・`ddlShippedStatus`）。壊す前の 23 件（E-1・I-1・I-4・P-4・W-4・P-6・N-3・W-1。05:18〜05:24）では 0 件。`要素が無い`：R8 の 1 回目の `dgvOrderList` の 1 件（再実行で出ず）。`窓が出ない：Login`：0 件。

**全件の流し（段 4。2026-12-11 06:51〜07:36、89 件、`Ui.ComboSelect` の直しの前）の揺れ**：81 合格・8 失敗。8 件とも仕様の期待ではなくドロップダウンの選択肢が出ない形（1 回目）：I-1（`ドロップダウンの選択肢が出ない（ddlEmployee）`、OrdTfScreenTests.cs:57）・P-4 `1.5`／空（`選択肢が無い：…（ddlCustomer）`・約 12.1 s・ListItem 0 件。Prepare45）・P-5（:144。**再実行 3 回とも同じ所で落ちた**）・P-8 `0件`（:197）・W-3 `Status`（OrdTfSortTests.cs:135）・N-3 `項目の違反_次へ`（OrdTfClearMessageTests.cs:242）。再実行（07:37〜07:48）は I-1・P-4・P-8・W-3・N-3 が合格、P-5 だけ 3 回とも落ちた。`要素が無い`・`窓が出ない：Login` は 0 件。

**切り分け（探り。scratchpad の P4〔InProcess〕と、P-5 の手順を写した診断テスト 3 本。07:50〜08:20）**：原因は `Ui` の道具で、アプリではない。`Expand()` が間欠的に無視される（呼んでも `ExpandCollapseState` が Collapsed のまま・ListItem 0 件。10 秒待っても同じ。アプリは idle・コンボは `IsEnabled`・btnMain1 は Enabled）。**2 回目の `Expand` で直ちに開く**（items=92／94）。開いた後の `Expand` は 10 回中 10 回効いた。見出しのクリックとは無関係に起きる（見出しを押さない探り〔binOld・`none`〕と、診断の `no_headers` の最初の `SelectCustomer(k)` でも起きた）。ハーネスの診断では、見出し 2 回の後の `Expand` が 5 回中 3 回、見出しなし（最初の選択）が 6 回中 1 回無視された（母数が小さい傾向。P-5 が 4／4 で落ちるのは、見出しの後の無視率が高いことと整合する）。B と、見出しを `ColumnHeaderMouseClick`＋`BeginInvoke` に戻した版（binOld）の差は有意でない。直し：`Ui.ExpandRetry`（Expand → 最大 1.5 秒・100 ms 間隔で Expanded か ListItem 1 件以上を待つ → ならなければ Expand を呼び直す。上限 10 秒）。

**全件の流し（段 4。2026-12-11 09:03〜09:42、89 件、`ExpandRetry` を `Retry.WhileFalse` にした後）**：87 合格・2 失敗（1 回目の結果。再実行で 2 件とも通った）。DB の件数は各スライスの前後で基準のまま（Orders=830・OrderDetails=2155・Customers=91）。選択肢の読み込みの失敗（`選択肢が無い`・`要素が無い`・`窓が出ない`）は 0 件。Expand の呼び出し回数：合格した 89 件の全体で 1 回が 87、2 回が 2（N-3 `関連チェック_ページ番号` の ddlCustomer・CL-2 の ddlEmployee）。2 件の失敗は、どちらも今までに無い形で、`ExpandRetry` とは関係しない：

- P-3 `0`（toLast=False）：`txtPageNo` の期待 `1`・実際 `u1`（入力欄に余分な文字が 1 つ入った。原因は未確定：入力の道具の揺れか、流しの間に人が打鍵した可能性。1 回きりで、直していない。再実行 7 件とも合格）。
- P-4 空（`""`）：`OpenOrdTf`（OrdTfTestBase.cs:76）の `Does.Match` に、`Ui.Text` が null を返して `ArgumentException`（`Expected: String But was: null`。`After` の待ちの中で投げられるので繰り返されない。再実行 3 件とも合格）。**`Ui.Text` が null を返すときも待ち直すよう、段 2 に戻す直しの候補**（段 4 ではテストを編集しない）。**→ 直した（段 2 に戻す直し B に含める）**：`OpenOrdTf` の 2 つの待ちを `Ui.Text(...) ?? ""` にした（OrdTfTestBase.cs:76・77。上限 30 秒・期待は同じ）。ほかに Text の null を `Does.Match` に渡して待つ箇所は無い（OrdTfScreenTests.cs:87 は待たない 1 回の読みで、`OpenOrdTf` の後なので直していない）。直した後の流し（E-1×2・P-4×3・P-3×7・W-1×7 合格。I-1 は 1 回目に ddlCustomer の選択が `Alfreds Futterkiste`〔期待は空〕で落ち、再実行 3 回は合格。原因は未確定で記録のみ）。

- **I-1 の 1 回の失敗の見立てと直し（10:1x）**：ddlCustomer の選択が `Alfreds Futterkiste`（先頭の空の次の項目）だった。**見立て：`ComboItems` で開いて閉じたとき、マウスの下で強調された項目が選択として確定した**（`ComboSelected` の読みが、開閉の後だった）。再現の確かめ（直す前の道具・一時の環境変数でマウスを ddlCustomer の下〔1 回目は 30 px、2 回目は 22 px＝2 行目あたり〕に置いて I-1 を 3 回ずつ）：6 回とも合格＝**再現しなかった**（原因は未確認）。直し：(1) I-1 の読みの順を、開く前に移した（Assert の行・期待・メッセージは同じ）。(2) `ComboItems` に、開閉の前後で選択が変わらないことの守りを足した。直した版：I-1 通常 3 回・マウスを下に置いて 1 回・窓の外に置いて 1 回・I-4 5 回、すべて合格（Expand は 1 回ずつ）。一時のマウスの置き方は削除した。
- **P-3 の `u1`**：人の操作との重なり（流しの間の打鍵）の疑い。記録のみ。

**全件の流し（段 4。2026-12-11 10:14〜10:41、89 件、直し B〔`ComboItems` の守り・I-1 の読みの順〕の後。3 回目）と再実行（10:42〜10:46）**（前の実装役が書けなかった分。決定のレポート「E2E の揺れ」の表の行から写した追加。数値はその行のとおりで、この VM で測り直したものではない）：1 回目は 89 件中 85 合格・4 失敗。DB の件数は前後とも始めの値。
- G-4（形式の違反）：`選択肢が無い：…（ddlCustomer）。待った時間 21250 ms・Expand を 7 回呼んだ・最後の状態 Collapsed`。呼び直しても 7 回続けて開かなかった初めての例。21 秒は、`ExpandRetry`（10 秒を過ぎたら呼び直さない。1.5 秒の待ちを 7 回で およそ 10.5 秒）と、続く選択肢を待つ時間（別に 10 秒）の和で、作りどおり（待ちの上限が延びたのではない）。未確定なのは、7 回続けて開かなかった理由。
- I-3：`要素が無い：btnPageFirst`。
- X-1（検索）：`要素が無い：btnSelectOrdTf`（起動の選択ダイアログ）。
- 再実行：G-4・I-3 は合格。X-1 は 5 件中 1 件が落ちた（`txtPageNo` 期待「2」・実際「i」＝余分な文字。P-3 の `u1` と同じ形で、流しの間の人の打鍵との重なりの疑い。未確定）。再々実行で X-1（次へ）が 5 件中 1 件落ちた（完了件数 期待 ≥ 9・実際 8。未調査）。
- `ExpandRetry` の Expand の呼び出し回数（全件の流しの全体。数えた単位は、出力 `Expand N 回` の行＝コンボを開いた回数で、テストの件数ではない）：1 回が 85・2 回が 3・7 回が 1（上の G-4）。決定のレポートの行の数をそのまま写した。合計が 89 でテストの件数と同じになっているが、1 件で複数のコンボを開くので単位が合わない可能性があり、元の数え方は未確認。
- 仕様の期待の行で落ちたのは、X-1（次へ）の 1 件。完了件数の Assert（X-1 の期待の流れの中の行。`OrdTfTestBase.cs` の `Act` の完了件数か、`OrdTfClearMessageTests.cs` の「応答が返らない」のどちらか。**落ちた行は記録なし**）で落ち、原因は未調査（揺れか不具合か未分類）。ほかの失敗は、選択肢・要素の探し・入力欄の余分な文字の形で、仕様の期待の行ではない。**ここで人の指示（別の VM へ移す）で止めた**（全件が 1 回で全部通るところまでは来ていない）。

**別の VM での流し（2026-12-11 12:00〜12:17。Windows Server 2025・画面 1 枚 1920×1080・拡大率 100%・リモート デスクトップ〔rdp-tcp#0〕。実装・テストは変えていない。各流しの前に外の作業が無いことを別のコマンドで確かめ、前後の DB の件数は始めの値のまま）**：
1. 組み立て（`WSClientWin_sample`・`ASPNETWebService`・E2ETests を `-restore -nr:false -t:Rebuild`。終了コード 0）と `--list-tests` 89 件。
2. E-1（2 件）：2／2 合格（12:00:20〜12:01:01）。I-1〜I-4：4／4 合格（12:01:35〜12:02:23。各 6〜12 秒）。Q-10：1／1 合格（12:02:34〜12:02:52）。
3. 探り（1.8 の 11）：色・`WindowFromPoint`・否定側。
4. 前の VM で揺れたケース：G-4（2 件）×3＝6／6、I-3×3＝3／3、X-1（5 件）×2＝10／10、P-3（7 件。「0」を含む）×3＝21／21、I-1×3（上の 4 件の流しのほか）＝3／3、P-5×2＝2／2。**失敗 0 件。揺れ（要素が無い・選択肢が無い・窓が出ない）0 件**。
5. `ExpandRetry` の Expand の呼び出し回数（出力 `Expand N 回`）：合計 55 回の出力のすべてが 1 回（2 回以上は 0）。
6. 流し終わりに、残った iisexpress・クライアント・探りのプロセスは 0。人の操作との重なりは、記録なし（人に知らせて流した）。全件は流していない（直し B の再レビューの後）。

**直し B の再レビュー 3 回目の差し戻しへの直しと、その確かめ（別の VM。2026-12-11 12:3x〜12:50。Windows Server 2025・画面 1 枚・100%・RDP）**：`Ui.ComboItems` の開く前の選択の読み（`Text(e)`）が null のときは、最大 2 秒で読み直し、それでも読めなければ「開く前の選択が読めない：<AutomationId>」で落とす（「選択が変わった」と区別。期待・既存の Assert の行は変えない）。組み直し 0 エラー・`--list-tests` 89 件。
- X-1（次へ）を **10 回**流した（各回の前に外の作業の確かめを別のコマンドで行い、前後の DB の件数は毎回始めの値）：**10／10 合格**。完了件数の Assert（`Act` の完了件数・`OrdTfClearMessageTests.cs` の「応答が返らない」）は 0 回落ちた。**この VM で 10 回流して再現せず。原因は未調査のまま、未分類**（前の VM の 1 件〔完了件数 期待 ≥ 9・実際 8〕は揺れか不具合か不明）。
- I-1×3・I-4×3：6／6 合格（`Expand` は各 1 回）。null のときの読み直しの道は、null が出なかったので通っていない（コードの追加だけの確かめ）。
- 窓を開く流しはここまで。残った iisexpress・クライアントは 0。人の操作との重なりは、記録なし。

**この VM の全件の流し（1 回目。2026-12-11 12:52〜13:33。7fd7a2e〔直し B 承認〕の後。Windows Server 2025・画面 1 枚・100%・RDP。実装・テストは変えていない）**：**89 件中 89 合格・失敗 0**。揺れ（要素が無い・選択肢が無い・窓が出ない・余分な文字・完了件数の Assert）は 0 件で、再実行は要らなかった。
- スライス（11 本。各回の前に外の作業が無いことを別のコマンドで確かめ、前後の DB の件数は毎回始めの値）：A（E-1・I-1〜I-4・Q-1〜Q-4）10 件・3.97 分、B（Q-5〜Q-10）8 件・3.35 分、C（G-1〜G-5）6 件・3.49 分〔A〜C ＝ `OrdTfScreenTests` 24〕、D（P-1〜P-3）10 件・5.16 分、E（P-4〜P-8）9 件・4.84 分、F（P-9〜P-11・W-2・W-3）9 件・4.14 分〔D〜F の P 24＋W-2・W-3 の 4〕、G（W-1・W-4・W-5）9 件・4.19 分、H（W-6〜W-8）7 件・4.14 分〔W 合計 20〕、I（CL-1〜CL-4・N-1・N-2）8 件・1.79 分、J（N-3・N-4）7 件・1.58 分、K（X-1・X-2）6 件・1.69 分〔CL・N・X 合計 21〕。合計 10＋8＋6＋10＋9＋9＋9＋7＋8＋7＋6 ＝ **89**（`--list-tests` の 89 と一致）。時間の合計は約 38.3 分。
- `Expand` の呼び出し回数（出力 `Expand N 回` の行＝コンボを開いた回数）：**90 回のすべてが 1 回**（2 回以上は 0）。
- 1 件あたりの時間：A〜H（12:52〜13:27）は 20〜40 秒台、I〜K（13:27 以降）は 9〜18 秒で、同じ形のテストでも差があった（例：X-1 の各件は 12:07 の流しで 14 秒前後、13:31 で 14〜15 秒）。A〜H の間に何があったかは記録なし（人の操作との重なりも記録なし）。合否には影響していない。
- 流し終わりに、残った iisexpress・クライアント・testhost・探りのプロセスは 0。作業ツリーの変更なし。

**段 3・4 の再レビューの差し戻し（この VM で 1 回目）への直しと、その確かめ（2026-12-11 13:3x〜14:07。実装〔`OrdTfList.cs`〕と計画だけを直し、テストは変えていない）**：
- 直し 1：初期表示・条件クリアの後（`pSortColumn` が null）は、`colOrderDate` に降順の印（`SortGlyphDirection`）を付ける（`DEC-ORD-16`・`EV-ORD-101` 手順 3。表示だけ。`pSortColumn`・`pSortDescending`・`DoSort` の判定は変えない）。印は UIA に出ないので、E2E では確かめられない（人の目で見る確認）。
- 直し 2：列の幅の境界の探り（scratchpad の探り。実クライアント・**実マウス**・ホストなし〔InProcess〕。顧客名の列〔並べ替え可〕の右端の境界で、先頭 3 行の受注 ID の変化〔並べ替えが走ると変わる〕と幅を比べた。直す前の版）：境界の上は `SizeWE` のカーソルが UIA の右端の 5 px 手前〜5 px 先で出る（1 px ずつ測った。−6 以前は出ない）。**ドラッグしない 1 回のクリック**：並べ替えが走った（`11077|11076|11075` → `11011|10952|10835`、幅 170 のまま）。**ダブルクリック**：並べ替えが走り、幅も 170 → 176。ドラッグ（40 px）：並べ替えは走らず、幅 170 → 210。見出しの中央のクリック：並べ替えが走る（対照）。→ 直した：`MouseDown` の x が、いずれかの列の右端の前後 6 px の中なら見出しの選択にしない（`IsOnColumnDivider`）。**直した後の探り**：境界の 1 回クリック＝並べ替えず・幅変わらず、ダブルクリック＝並べ替えず（幅は自動調整で 170 → 145）、ドラッグ＝並べ替えず（170 → 210）、見出しの中央のクリック＝並べ替わる（`11011|10952|10835`）。
- 直し 3：計画の「並べ替え」の項の見出しの選択の書き方を `MouseDown`・`MouseUp` の対に直し、既定の状態の印と境界の押下の実装の決定を足した。
- 組み直し：`WSClientWin_sample`・E2ETests とも 0 エラー、`--list-tests` 89 件。
- 流し（各回の前に外の作業が無いことを別のコマンドで確かめ、前後の DB の件数は毎回始めの値）：I-1〜I-4・CL-1〜CL-4 の 10 件（13:46〜13:48）、W-1〜W-8 の 20 件（13:48〜13:52。2 本）：**すべて合格**。全件 89 件（スライス：E-1・I・Q-1〜Q-4 の 10〔13:52〕、Q-5〜Q-10・G の 14〔13:54〕、P-1〜P-8 の 19〔13:57〕、P-9〜P-11・N の 14〔14:02〕、X の 6〔14:05〕、W の 20〔上の 2 本〕、CL の 6〔上の 1 本〕。10＋14＋19＋14＋6＋20＋6 ＝ 89）：**89 件中 89 合格・失敗 0**。揺れ 0 件。`Expand` はすべて 1 回（コンボを開いた回数）。流し終わりに残ったプロセス 0・件数は始めの値。

## 7. 規約の決定（決定 1〜4。決まったこと）と、仕様の決定

**仕様の決定：なし**（本文・決定記録で、この画面の期待が決まる）。**規約の決定 4 件は、決定のレポートに上げ、代行が GO を選んだ**（2026-12-10。推奨どおり。ただし決定 4 は条件付き）。`cmn-framework.md` は変えない。根拠はテスト仕様の「決定 1」〜「決定 4」と書く。上げたときの選択肢・各案の結果は決定のレポートにある。

### 決定 1（旧 R-1）共通メッセージ領域の作りと種類の区別：GO（1）

- 決まったこと：`Panel`（`pnlMessageArea`）に 1 行 1 つの `Label`。種類は `Label` の `Name` の接頭辞 `msgError`・`msgWarning`・`msgInfo`（+ 連番）で区別し、色も付ける。**領域は BaseForm に 1 か所作る**。**色は期待にしない**（目で見る確認）。
- 反映：2.1（`pnlMessageArea`）、2.5、4 章の読み取り補助 `Messages()`（種類は接頭辞から読む）、根拠「決定 1」を Q-4・Q-5・Q-6・P-9・P-11・W-8・N-1・N-2・N-3・N-4・CL-4 に付けた。6 章の壊し方に、種類の印の入れ替えがある。
- 目で見る確認に回すもの：色（エラー・警告・情報で違うこと）。

### 決定 2（旧 R-2）多重クリックの抑止：GO（1）

- 決まったこと：サーバの呼び出しの間の 2 回目の操作を防ぐ。**期待はサーバへの要求が 1 回だけ**（防ぎ方は実装に任せる）。`DEC-ORD-85`・Web の二重送信の防止と揃う。
- 反映：4.9（X-1：検索・次へ・見出し・条件クリア・ページ番号の 5 つ、X-2：止めた後の次の操作が送られる）、1.5（待ち方）、1.8（実測 9）、2.5（旗は呼び出しの後に戻す）。

### 決定 3（旧 R-3）日付の入力：GO（1）

- 決まったこと：`TextBox`（`yyyy/MM/dd`）。形式の違反は項目の直下（`DEC-ORD-09`・`DEC-CMN-05`）。`DEC-CMN-14`（入力途中の値）は当たらない。
- 反映：2.1（`txtOrderDateFrom`・`txtOrderDateTo`）、4 章：Q-6（`形式の違反`）・Q-8・Q-9・G-4・P-6・W-8（`要求納期の降順_形式の違反`）・CL-4（`項目の違反`）・N-2・N-3（`項目の違反_*` の 3 つ）。入力は `abc`（開始）・`2197-01-05`（終了）・`2197/1/5`（開始）。形式の細目（`2199/02/30`・空白だけ）は B層。

### 決定 4（旧 R-4）納期遅延の行の強調：GO（2。条件付き）

- 決まったこと：**行の背景色**を付け、E2E は写し取った画素で、納期遅延の行の色がほかの行と違うこと（相対）を確かめる（色そのものは決め打ちしない）。
- 条件：**写し取る前に窓を前面にし、ほかの窓に隠れていないことを確かめる。比べる行は選択していない状態にする**。段 2 の実測で、隠れ・拡大率・選択色で揺れるなら、選択肢 1（状況の文言だけを期待にし、強調は目で見る確認）に戻す（戻すなら報告に書き、Q-10 を外す）。
- 反映：Q-10（前提の Assert〔選択行なし・隠れなし〕と、色の相対比べ。前提が落ちたときは強調の失敗と区別する）、1.4（描画の色）、1.8（実測 7）、2.5（`ClearSelection()`・`CurrentCell = null`）、6 章の壊し方。

## 8. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 列ごとの並びの網羅（同値・NULL・日付の単位・担当者名の順）を E2E で繰り返す | B層〔`Shared\`〕で確かめる。同値・NULL・日付の単位は定めない（`DEC-ORD-12`・`13`・`14`）。E2E は見出し ↔ 列の結線のために 7 列を 1 回ずつだけ流す（W-1） |
| 現在の並べ替え列・方向の表示（`DEC-ORD-16`） | 示すと決まったが、形は実装に任せる。**示すかどうかは段 4 のレビューで実装を読んで確かめ、終わりの目で見る確認の頼みに入れる** |
| Enter 以外（フォーカスを外す）でのページ移動 | 仕様に無い（`DEC-CMN-08` は「番号を入れて Enter」だけ） |
| `DEC-CMN-09` の範囲（全角の数字・前後の空白・`+`・先頭の 0） | 定めない。桁数は含まない（P-3） |
| 検索条件の入力欄での Enter が検索になるか | 仕様のトリガー（`EV-ORD-102`）は検索ボタンの選択だけ。`txtPageNo` の Enter が検索に行かないことだけを P-2・P-5 が確かめる |
| `ERR-DB`・システム エラー（接続・実行の失敗） | `DEC-CMN-07`（定めない）。テストから DB・ホストを落とせない（落とすと共用の設定を汚す）。ダイアログが出たら不具合として検知する（1.6） |
| 確認・知らせのダイアログ（`MessageBox`） | この画面に出す処理が無い（3.2） |
| 受注 ID の選択（`EV-ORD-106`）・新規登録（`EV-ORD-107`）・出荷更新（`EV-ORD-108`）・「操作」列（並べ替え不可）・一覧状態の復元（`EV-ORD-101` 手順 3・`DEC-ORD-19`・`20` の復元・`23`・`28`・`51`・`DEC-CMN-17`）・条件クリアの詳細から戻る確かめ（Web の CL-5） | 範囲外（2.3。後の回で足す） |
| 日付の入力途中の値（`DEC-CMN-14`） | 決定 3 で文字の入力（`TextBox`）になったので当たらない（入力途中の値の状態が無い） |
| 状況の判定・納期遅延の抽出・合計金額の計算・日付の形式の細目・列ごとの並び | B層のテスト（`Shared\WSServer_sample.Tests\`）が守る |
| 初期表示の 0 件の知らせ（`EV-ORD-101` 手順 7） | 既存の受注が 830 件あり、条件なしの初期表示は 0 件にならない。同じ表示を Q-4 で確かめる |
| WCF（`protocol="4"`）での確かめ | 範囲外 |

## 9. 気付いたこと（この回の範囲外・申告。報告に書く）

- **`TESTING.md`**：2 の表に Windows Forms の画面の E2E の行を足した。**`TESTING.md` は `install.ps1` が再実行で上書きする生成物**（先頭の注記）なので、行が消える。原本（OpenTouryoCodingAgentAssets の `src/instructions/TESTING.md`）に足す提案を人にする。
- **ホスト側の名前解決**（`resource\Xml\TMInProcessDefinition.xml`）への `ordTfWebApi` の追加は、共有の設定の変更になる（2.4）。段 4 の報告の冒頭に書く。
- **クライアントの `TMProtocolDefinition2.xml` の既定の URL は `https://localhost:44349/…`**（IIS Express の SSL ポート。証明書の信頼が要る）。E2E は `http` の中継（`8096`）を通す専用の論理名を足して避ける（2.4）。
- 規約「画面共通」の `<input type="date">` の項は Web 用で、Windows Forms の日付の入力の決まりが無い。規約「WindowsForms」には、メッセージ領域・強調・多重クリック・日付の作りが無い。**決定 1〜4 で決まったが、`cmn-framework.md` の「WindowsForms」には書いていない**（この回では変えない）ので、纏め者・次の回への引き継ぎとして、決定のレポートの決定 1〜4 を原本に書き写す提案を人にする。
