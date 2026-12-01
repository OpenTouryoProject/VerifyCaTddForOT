# 計画：受注管理の二重送信の防止 OrdTfDoubleSubmit（ケース2：MVC_Sample_Core）

仕様：[docs/spec/test3-testfirst-OrdTfDoubleSubmit.md](../spec/test3-testfirst-OrdTfDoubleSubmit.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md](../spec/test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md)（NorthwindDbSampleSpec@90a6525。段 2 承認済み・コミット eabd70f）。規約：スキル `opentouryo-layer-p-mvc`（多重クリックの抑止）、`docs/spec/cmn-framework.md`「画面共通」の日付の入力。

## 1. 原因（段 2 の Red の読み）

| 画面 | 原因 |
| --- | --- |
| 受注一覧 `Index.cshtml` | `submit` の listener が `Fx_OnSubmit()` の戻り値を使わない（検索の分岐・検索以外の分岐の両方）。2 回目は `false` なのに送信が止まらない |
| 受注詳細 `Detail.cshtml`（削除） | フォームに `Fx_OnSubmit` が無い |
| 登録・編集 `Edit.cshtml`（保存） | 検証の listener だけで `Fx_OnSubmit` が無い |
| 出荷ダイアログ `ordtf-ship.js` | `post()`（`fetch` の POST）に送信中の印が無く、押した回数だけ送る（DEC-ORD-85 が「送信中は 2 回目を送らない」と決めた） |

## 2. 対象ファイルと直し方（実装の決定）

| 対象 | 直し方 |
| --- | --- |
| `MVC_Sample_Core\MVC_Sample\Views\OrdTf\Index.cshtml`（更新履歴の行も足す） | listener の `Fx_OnSubmit()` を `if (!Fx_OnSubmit()) { e.preventDefault(); }` にする。検索以外の分岐（`Fx_OnSubmit(); return;`）と、検索の分岐（検証の後の最後）の両方。`return Fx_OnSubmit()` と同じ意味（属性ではなく `addEventListener` なので `return false` では止まらない） |
| `Views\OrdTf\Detail.cshtml`（同上） | `#OrdTfDeleteForm` に `onsubmit="return Fx_OnSubmit();"`。確認ダイアログは削除ボタンの `onclick`（送信の前）なので、取り消すと送信されず `Fx_OnSubmit` も呼ばれない（D-3） |
| `Views\OrdTf\Edit.cshtml`（同上） | 検証の listener を、`if (bad) { e.preventDefault(); return; }`（止めたときは呼ばない）→ 止めないときは最後に `if (!Fx_OnSubmit()) { e.preventDefault(); }` にする。`onsubmit` の属性は付けない（属性は listener より先に動き、検証で止めた後にダイアログが残る：G-7・E-1） |
| `wwwroot\js\app\ordtf-ship.js`（更新履歴の行も足す） | **DEC-ORD-85 の止め方（実装の決定）**：モジュールの変数 `sending` を持つ。`post()`（確定・取消）で `true` にし、応答を処理して**移動しなかったとき**（HTML の差し替え＝エラー、通信の失敗）に `false` に戻す（移動するときは立てたまま）。ボタンの click の処理で、`sending` が `true` の間の `#shipMain1`・`#shipMain2` は何もしない（**確認ダイアログも出さない**）。ボタンの無効化・処理中の表示は付けない（DEC-ORD-85 は実装に任せ、テストは見ない。最小の変更）。`handle()` は移動したかを返す |

直さない範囲：`wwwroot\js\touryo\common.js`・`Views\Shared\_Layout.cshtml`（配布物。すべての画面に効く）、B層・SQL（変えない。B層のテストは流さない）、テストのファイル、`Home\Login`・`Crud1`・`Crud2`。

## 3. 使用スキル

`opentouryo-layer-p-mvc`（多重クリックの抑止）、`opentouryo-comment-convention`（更新履歴の行）、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層の script・属性だけ。出荷ダイアログも P層の script） |
| 例外・メッセージ | 変えない（文言・表示先は同じ。出荷のエラー応答はこれまでどおりダイアログに差し込む） |
| 画面設計（入力検証・二重送信の防止） | 検証を `Fx_OnSubmit` より先にし、止めたときは呼ばない（規約）。2 回目は `false` で止める。Ajax は DEC-ORD-85 で送信中の印 |
| セッション・セキュリティ | 変えない（`AntiForgeryToken` のフォーム・fetch の `FormData` のまま。CSRF 対策は外さない） |
| 設定 | 変えない（`appsettings.json` は触らない。`FxDoubleTransmissionCheck` は Web Forms 専用） |
| 親クラス 1・2 | 触らない |

## 4. 前の回から引き継いだこと（OrdTfMessagesCase13 の「終わり 5」・OrdTfSubmitGuard の「終わり 4」）の扱い

| 事項 | この回の扱い |
| --- | --- |
| 環境：MSBuild のノードが残って IIS Express が起動しない（`-nr:false`） | ケース 2 は `dotnet run`（net10.0）。当たらない |
| 環境：iisexpress の起動直後・ビューを書き換えた直後の最初の画面が 5 秒の時間切れ | 段 2・段 4 とも、最初の画面の時間切れは起きなかった。起きたら流し直して合格かを見て報告する（待ちを延ばして隠さない） |
| 受け渡し：レビュー役のバックグラウンドの処理 | 実装役の側は、バックグラウンドの処理を残さない（流したテストは終了を確かめる） |
| 送信を止めている間の確かめ方（`MutationObserver`・`NoWaitAfter`・2 回目の押し方） | 段 2 のテスト（`SubmitGuard.cs`）で実装済み。段 4 は触れない。`NoWaitAfter` の CS0612 は `#pragma` で消さない |

## 5. 手順

1. 始めに、Northwind2 の件数を確かめる：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（`sqlcmd`。接続文字列は `appsettings.json`）。
2. 2 章のとおり直す（BOM・改行を保つ：ビューは BOM 付き LF、`ordtf-ship.js` は BOM 付き CRLF）。
3. 新しい 17 件と前の回の G-7 などを流して通ることを確かめる。
4. E2E の全件を流す（約 16 分。クラスで分けてよい）。前の回までの期待は変えていないので、全件が合格すること。
5. 終わりに、Northwind2 の件数を同じ値で確かめる。
6. テストのファイルは変えない。直す必要があれば理由を書いて止まる。

## 6. 仮・未決

なし（仕様の決定は DEC-ORD-85 で決まった）。
