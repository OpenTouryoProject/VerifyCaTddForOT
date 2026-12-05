# テスト仕様：受注詳細（登録・編集）の 17 回目の申し送りの片付け・ケース 3（WebForms_Sample・net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@80dbe49（ブランチ proxy/ord-management。決定記録 `LLD/Decisions` を含む）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「WebForms」。
対象の仕様：[OrdTfEditFollowup](./test3-testfirst-OrdTfEditFollowup.md) の **2（顧客住所の期待。ケース 3 の E2E）と 4（Web Forms の E2E の流しの始めの温め）**。1（キャンセルで入力途中の日付）はケース 1 だけ（ケース 3 は OrdTfEditCase13 の C-79〜C-83 で作成済み）、3 はケース 2 の回。
決定のレポート：[decisions](./test3-testfirst-OrdTfEditFollowup-decisions.md)の**決定 1**（顧客住所・宛先の「詰め」の確かめ方。(a) に決まった。代行。依頼 052）をここにも当てる。
同じ回のケース 1：[テスト仕様](./test3-testfirst-OrdTfEditFollowup-mvc-tests.md)（5.2 に確かめ方の定義。**この文書は同じ考え方を使う**。コミット 49ad56e で承認済み）。

## 0. 進め方の前提

- **作るのは E2E の変更だけ**：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs`（WF-1）、`AddressGap.cs`（新規。WF-1 の部品）、`AppHost.cs`（WU-1。流しの始めの温め）。**B層・SQL・`Shared\`・実装（`Aspx\`・`app.config`・`Web.config`）は変えない**（B層の顧客住所のテストはケース 1 の回で直した。ケース 3 の回は B層のテストを変えないので、B層は流さない）。
- 共通の前提（OrdTfEditCase13 ケース 3 と同じ）：`[SetUp]` でログイン（`/Aspx/start/login.aspx`）、E2E の日付は 2198 年、操作の前に `Expect` で要素を待つ。
- **件数**：テストを流す前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と違えば止まって報告（受注 ID の最大 11077 は比べない）。**段 1 は流さない**（この文書を書いた時点の値は始めの値と同じ：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`）。
- 接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- **設定（`WebForms_Sample\WebForms_Sample\app.config`・`Web.config` の実物）**：このケースの回は、設定を根拠にするケースを足さない（顧客住所は連結の期待、温めはテストの準備）。温めは `FxScreenTransitionMode` などに依らない（画面を開くだけ）。

## 1. 顧客住所の期待を決定記録より強くしない（対象の仕様の 2。決定 1）

### 1.1 決定記録と確かめ方

- DEC-ORD-18・45：住所の区切りは**定めない**。「テストは、各要素が順に含まれることと、空の要素が詰められることを確かめる」。区切りの同一・先頭と末尾に何も無いことは、決定記録が定めない（期待にすると強い）。
- **確かめ方（決定 1 の (a)。ケース 1 のテスト仕様 5.2 と同じ）**：**同じテストの中で、空の要素だけが違う組**の、全要素がある住所の文字列 F と、空の要素がある住所の文字列 S を取る（S は F から空にした要素を除いたもの。ほかの要素の文字は同じ）。要素を順に探し、要素と要素の間の文字列（区切り）の長さの最大を求め、**S の最大が F の最大以下**であること。順に含まれなければ失敗。区切りが空（区切りなし）でも通る。前後の文字列・区切りの文字は見ない。
  - 部品：`AddressGap.MaxGap(string text, params string[] elems)`（新規 `AddressGap.cs`。`namespace WebForms_Sample.E2ETests`）。ケース 1 の `AddressGap.cs` と同じ考え方（ケースごとの写し）。
  - **限界**（決定 1。ケースは足さない）：区切りが位置ごとに長さが違う作りで、残る区切りの長さが、ほかの位置の区切りの長さの最大以下のときは、詰めていなくても通る。区切りを 1 種類とする作り（`string.Join`）が普通で、そのときは確実に落ちる。
  - E2E で文字列を取るときは `TextContentAsync`（DOM の文字そのまま）で読み、先に `Expect(...).ToContainTextAsync("Jp")` で待つ。**`InnerTextAsync`・`ToHaveTextAsync` は使わない**（空白が畳まれ、空白の区切りの残りが見えなくなる）。

### 1.2 各か所の判断（ケース 3 の E2E。`grep` で `[\s\S]*` を含む行を洗い出した）

| # | 場所 | ケース | 今 | 決定記録より強いか | この回の期待 |
| --- | --- | --- | --- | --- | --- |
| WF-1 | `OrdTfDetailScreenTests.cs` 320 行 | `詳細_顧客住所は空の要素を詰めて連結する`（SC-ORD-02-I05, DEC-ORD-18） | `^A1([\s\S]*)C1\1Jp$` | **強い**（区切りの同一・前後の無し） | 顧客 K（Address `A1`・City `C1`・Region NULL・PostalCode 空文字・Country `Jp`）に加え、**全要素がある顧客 K2（`A1`・`C1`・`R1`・`P1`・`Jp`。K と A1・C1・Jp の文字が同じで、空の要素だけが違う）の受注を足し**、K の詳細で A1・C1・Jp が順に含まれ、K2 の詳細で 5 要素が順に含まれる。**詰め：`MaxGap`（K）≤ `MaxGap`（K2）**。詳細を K・K2 の順に 1 回ずつ開く |
| WF-2 | `OrdTfEditScreenTests.cs` 399・480 行（C-3・C-7。顧客選択の既定値） | `顧客選択_…` | `A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp`（17 回目に緩め済み） | 強くない（順に含まれることだけ。全要素ありで、詰めは対象外） | **変えない** |
| WF-3 | `OrdTfEditScreenTests.cs` 2108・2109・2118・2119 行（C-72） | エンコードの確かめ | `ToContainTextAsync`・件数 | 住所の連結の期待でない | 変えない |
| 範囲外 | B層 `OrdTfBusinessTests.cs`（顧客住所・宛先の 6 メソッド）／ケース 1 の E2E／ケース 2 の E2E | — | — | — | ケース 1 の回で B層・ケース 1 は直した。ケース 2 の E2E（`OrdTfDetailScreenTests.cs` 228 行・`OrdTfEditScreenTests.cs` 282 行・`OrdTfReportScreenTests.cs` 31 行）はケース 2 の回 |

- **旧文書**（`test3-testfirst-OrdTfDetailCase13-webforms-tests.md` 196 行など）は書き換えない（承認済みの記録。この文書が後の版として優先する）。

### 1.3 WF-1 の段 2 の見込み

- **最初から通る**（HEAD の `JoinAddress` は空の要素を詰めており、区切りは 1 種類）。緩める側（`^`・`$`・後方参照を外す）も、詰めを強める側も通る。
- **壊す確かめ**（TESTING.md 4）：`Shared\Business\OrdTfBusiness.cs` の `JoinAddress` の、空の要素を除く条件（`if (!string.IsNullOrWhiteSpace(s)) list.Add(s);`）を一時的に外し、`MaxGap` の比較が `But was:`（区切りの長さの超過）で落ちることを確かめる（ケース 3 のサイトを組み直して）。落ち方の例を書く。戻したファイルは更新時刻を今にしてから組み直す。

## 2. Web Forms の E2E の流しの始めの温め（対象の仕様の 4）

### 2.1 背景（決定のレポート・対象の仕様の 4）

15〜17 回目に、起動したてのサイトの最初のログインの後の遷移・`NetworkIdle`・最初の画面の待ちが時間切れで揺れた（単独で流し直すと合格。17 回目は 8 件）。`Web Forms は初回のアクセスで .aspx・マスタページを動的にコンパイルする`ため、最初に開く画面のコンパイルの時間が、各テストの `Expect` の既定（5 秒）に載る。作者の判断：テストの準備で温める。

### 2.2 準備（WU-1。テストのケースでなく、`AppHost.cs` の `[OneTimeSetUp]` の準備）

| # | 準備 | 内容 | 失敗のとき |
| --- | --- | --- | --- |
| WU-1 | 流しの始めの温め | ログイン画面が 200 を返した後（今の待ちの後）、**ブラウザを起動してから**、使い捨てのブラウザ コンテキストで、各テストのクラスが最初に開く画面を 1 回ずつ開く。順：① ログイン（`/Aspx/start/login.aspx` で利用者名を入れて送信し、`/Aspx/start/menu.aspx` へ移るのを待つ。各テストの `[SetUp]` と同じ操作）→ ② 受注一覧 `/Aspx/OrdTf/OrdTf.aspx`（`#btnNew` が見えるまで）→ ③ 受注詳細 `/Aspx/OrdTf/OrdTfDetail.aspx?id=0`（存在しない受注 ID。受注一覧へ戻る〔ERR-NOTFOUND〕ので、`#btnNew` が見えるまで）→ ④ 登録 `/Aspx/OrdTf/OrdTfEdit.aspx?mode=new`（`#orderId` が見えるまで）→ ⑤ 編集 `/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=0`（受注一覧へ戻る。`#btnNew` が見えるまで）。画面ごとの待ちの上限は 3 分（コンパイルを待つ。ナビゲーションの既定も 3 分）。コンテキストは閉じる | **どの画面で落ちたかが分かる失敗**：例外のメッセージに画面の名前（ログイン／受注一覧／受注詳細／登録／編集）と URL を入れた `InvalidOperationException`（元の例外を内側に持つ）を投げ、起動した IIS Express とブラウザを片付けてから投げ直す |

- **データを書き換えない**（受注 ID `0` は存在しないので、読むだけ。登録は開くだけで保存しない）。`scripts/db-counts.ps1` の値は変わらない。
- **期待・各テストの待ちの値は変えない**（`page.SetDefaultTimeout(5000)` などはそのまま）。**テストのケースは足さない**（準備なので、`[Test]` ではない）。**期待値の変更ではない**（検証の削除でない）。
- ブラウザ コンテキストは使い捨て（各テストのコンテキストと分ける。Cookie・セッションを共有しない）。
- 温めで、ビューの状態やデータには依らない。**限界**：存在する受注の詳細・編集（データを描く経路）は温めない（ページのコンパイル・マスタページ・B層の最初の呼び出し・接続は温まる）。存在する受注の表示で最初の 1 回が遅いなら、流しの記録で見て、次の回の候補にする。

### 2.3 段 2 の確かめ方（予定）

- **温めが落ちたときに、どの画面かが分かること**：`AppHost.cs` の温めの URL の 1 つ（例：受注詳細）を一時的に存在しない画面名にして流し、`[OneTimeSetUp]` の失敗のメッセージに「受注詳細」と URL が入ることを確かめる（落ち方の例を書く）。**失敗の表示に画面名と URL が最後まで残ること**（`[OneTimeTearDown]` の例外などで隠れないこと）も見る。戻したファイルは更新時刻を今にしてから流す。
- **温めが通ること**：全件の流し（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`）で、`[OneTimeSetUp]` が通り、温めの時間（始め〜終わり）を記録する。
- **流しの始めの揺れの記録**（17 回目と比べる）：全件の流しごとに、**最初の数件**（各クラスの先頭）で `TimeoutException`・`Expect` 以外の例外が出たかを記録する。17 回目は、クラスの先頭で 8 件が時間切れ（流し直すと合格）。この回で出なければ「温めの後は出なかった」と、出れば何件・どの画面かを書く。ケース 1・2 は、同じ形の揺れが出ていなければ足さない（対象の仕様）。
- 全件の流しでは、時間・結果・ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet`）との重なりを 0 件でも報告する。

## 3. 期待値の変更

**ある**（WF-1 の 1 件。`OrdTfDetailScreenTests.cs`）：`^A1([\s\S]*)C1\1Jp$`（区切りの同一・前後の無し）を、顧客 K2 を足して `MaxGap` の比較に変える。区切りを定める部分を緩め、詰めの確かめを強める。トレーラーに `Expectation-Change:`（根拠 DEC-ORD-18・45。決定 1。仕様 NorthwindDbSampleSpec@80dbe49）。WU-1 は準備の変更（期待値の変更でない）。

## 4. 決定記録の洗い出し

| 決定 | 内容 | この回のケース |
| --- | --- | --- |
| DEC-ORD-18・45 | 住所の区切りは定めない・空の要素を詰める | WF-1（決定 1 の確かめ方） |
| 当たらないもの | DEC-ORD-65（帳票の宛先。ケース 3 の E2E は帳票を持たない）・DEC-ORD-37・87〜90・規約の入力途中の日付（ケース 3 は C-79〜C-83 で作成済み。この回で変えない）| — |

## 5. 作らないケースと理由

| # | 内容 | 理由 |
| --- | --- | --- |
| 5-1 | ケース 3 にキャンセルで入力途中の日付の追加のケース | ケース 3 の C-79〜C-83 で作成済み（対象の仕様の 1 はケース 1 だけ） |
| 5-2 | 温めそのもののケース（`[Test]`） | 準備であり、期待を持たない。失敗の出方は 2.3 の壊す確かめで確かめる |

## 6. 仕様の決定

**この文書で新しく人に上げる仕様の決定は無い**（決定 1 は代行が答え済みで、ここにも当てた）。根拠の ID を付けられないケースも無い（WF-1 は DEC-ORD-18・45）。

## 7. 実装の決定（作り方だけが変わる。テストは見えるふるまいだけを見る）

- 温めの画面の選び方（受注 ID `0` を使い、読むだけにする）と、待つ要素（一覧は `#btnNew`、登録は `#orderId`）。ログインの要素 id は `[SetUp]` と同じ（`[id$='txtUserID']`・`[id$='btnButton1']`）。
- 失敗の包み方（画面名・URL を入れた `InvalidOperationException`。IIS Express とブラウザを片付けて投げ直す）。**温めで片付けたときは `Browser`・`playwright`（と `app`）を null にし、`[OneTimeTearDown]` で二重に片付けない**（NUnit は `[OneTimeSetUp]` が例外を投げても `[OneTimeTearDown]`〔`AppHost.cs` の `StopAsync`〕を呼ぶ可能性がある。二重の片付けの例外で、画面名の入った失敗のメッセージを隠さない）。
- `AddressGap.cs` の置き場所（`WebForms_Sample.E2ETests`。ケース 1 の写し）。
- 計画：`docs/plan/test3-testfirst-OrdTfEditFollowup-webforms.md`（段 3）。

## 8. 起こした仕様の更新への追随

この文書は新規（OrdTfEditCase13 ケース 3 の期待を、WF-1 以外は変えない）。仕様（NorthwindDbSampleSpec）の版は @80dbe49。

## 9. 段 2（Red）の結果（2026-12-05。HEAD の実装で実測）

### 9.1 流しの記録（件数は `scripts/db-counts.ps1`：どの流しの前後も `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。テストのデータの残りなし）

| 流し | 開始〜終了 | 結果 | 温め（WU-1。`[OneTimeSetUp]` の中） |
| --- | --- | --- | --- |
| WF-1 だけ（`詳細_顧客住所は空の要素`） | 19:35:37〜19:36:25 | 合格 1 | 6434 ms（Web を組み直した直後） |
| `OrdTfDetailScreenTests` 全件 | 19:37:11〜19:39:32 | 合格 35・失敗 0 | 5175 ms |
| `OrdTfEditScreenTests` 全件 | 19:39:33〜19:45:05 | 合格 90・失敗 0 | 4591 ms |
| `OrdTfScreenTests` 全件 | 19:45:06〜19:50:56 | 合格 85・失敗 0 | 4764 ms |

- trx：`C:\Users\nishi\AppData\Local\Temp\res\w_*.trx`。B層は流していない（0 章）。
- **流しの始めの揺れ：無し**。3 つの全件の流しとも、`TimeoutException`・`Expect` 以外の例外は 0 件（各クラスの先頭のテストも含めて合格）。**17 回目は流しの始めで 8 件が時間切れ**（流し直すと合格）だったので、温めの後は出なかった。ただし、各クラス 1 回ずつの流しなので、揺れが無くなったと言い切れる回数ではない（この回の全体の流しで引き続き記録する）。
- 重なり：各流しの前後で `iisexpress`・`testhost`・`vstest` は 0 件。このリポジトリの外のテストのプロセスも見えなかった（流しの始め 19:35 の確認でも 0 件）。

### 9.2 WF-1：最初から通ったケースと壊す確かめ

- **最初から通る**（HEAD の `JoinAddress` は空の要素を詰め、区切りは 1 種類）。
- 壊す確かめ：`Shared\Business\OrdTfBusiness.cs` の `JoinAddress` の、空の要素を除く条件 `if (!string.IsNullOrWhiteSpace(s)) list.Add(s);` を `list.Add(s);` にして Web を組み直し（19:51）、WF-1 を流した。
  - **落ちた**：`空の要素の分の区切りが残っている：K=[A1 C1   Jp] K2=[A1 C1 R1 P1 Jp]`／`Expected: less than or equal to 1`／`But was: 3`。
  - 戻した後：元の内容に戻し、更新時刻を今にして Web を組み直した（`git status` に `Shared\Business` の差分なし）。WF-1 を流し直して合格（19:51:58〜19:52:27）。全件の流しは、戻す前（19:37〜19:50）に合格済みで、コードは元と同一。

### 9.3 WU-1：温め

- 温めは `[Test]` でなく準備なので、Red は無い（HEAD でも通る）。温めの時間は上の表。
- **温めが落ちたときの確かめ**（2.3）：`AppHost.cs` の受注詳細の URL を一時的に `OrdTfDetailX.aspx?id=0`（存在しない画面）にし、温めの待ちを 5 秒にして流した（19:36:38〜19:36:59）。**`[OneTimeSetUp]` が落ち、失敗の表示に画面名と URL が最後まで残った**：`SetUp : System.InvalidOperationException : 準備（温め）が落ちた：画面「受注詳細」（/Aspx/OrdTf/OrdTfDetailX.aspx?id=0）：Timeout 5000ms exceeded.`。テスト側の失敗にも `OneTimeSetUp: SetUp : System.InvalidOperationException : 準備（温め）が落ちた：画面「受注詳細」（…）` が出た。二重の片付けの例外で隠れていない。流しの後に `iisexpress`・`testhost`・`vstest` は 0 件（片付けられた）。戻した後：元の内容に戻し、更新時刻を今にして組み直した（`AppHost.cs` の差分は温めの追加だけ）。

### 9.4 期待値の変更に当たる差分（トレーラー `Expectation-Change:`。根拠 DEC-ORD-18・45。決定 1。仕様 NorthwindDbSampleSpec@80dbe49）

| ファイル | テスト | 変えた期待 |
| --- | --- | --- |
| `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs` | `詳細_顧客住所は空の要素を詰めて連結する`（WF-1） | `^A1([\s\S]*)C1\1Jp$`（区切りの同一・前後の無し）を、全要素ありの顧客 K2 の受注を足して `TextContentAsync` と `AddressGap.MaxGap` の比較（K の最大 ≤ K2 の最大）に変えた |

足しただけ（期待値の変更でない）：`AddressGap.cs`（新規）、`AppHost.cs` の温め（準備）。
