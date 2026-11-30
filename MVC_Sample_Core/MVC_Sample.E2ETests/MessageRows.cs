using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace MVC_Sample.E2ETests
{
    /// <summary>メッセージの種類（並びはエラー → 警告 → 情報）</summary>
    internal enum MsgKind { Error = 0, Warning = 1, Info = 2 }

    /// <summary>期待する 1 行（種類と文言。文言は文字列か正規表現）</summary>
    internal sealed class MsgRow
    {
        public MsgKind Kind;
        public string Text;
        public Regex Pattern;

        public bool Matches(string actual)
        {
            return Pattern != null ? Pattern.IsMatch(actual) : actual == Text;
        }

        public override string ToString()
        {
            return Kind + ":" + (Pattern != null ? "/" + Pattern + "/" : Text);
        }
    }

    /// <summary>
    /// 共通メッセージ領域（#messageArea・#shipMessage）の行の確かめ（docs/spec/test3-testfirst-OrdTfMessages-mvc-core-tests.md の 1.1・1.2）。
    /// 行 = 領域の直下の子要素（:scope &gt; *）。種類は行ごとの class（text-danger・text-warning・text-info）。画面の更新は自動で待つ。
    /// </summary>
    internal static class MessageRows
    {
        public static MsgRow ErrorRow(string text) { return new MsgRow { Kind = MsgKind.Error, Text = text }; }
        public static MsgRow ErrorRow(Regex pattern) { return new MsgRow { Kind = MsgKind.Error, Pattern = pattern }; }
        public static MsgRow WarningRow(string text) { return new MsgRow { Kind = MsgKind.Warning, Text = text }; }
        public static MsgRow InfoRow(string text) { return new MsgRow { Kind = MsgKind.Info, Text = text }; }

        /// <summary>種類を class の正規表現（各テスト クラスの Danger・Warning・Info）から決める</summary>
        public static MsgRow KindRow(Regex kindClass, string text)
        {
            string s = kindClass.ToString();
            MsgKind k = s.Contains("danger") ? MsgKind.Error : s.Contains("warning") ? MsgKind.Warning : MsgKind.Info;
            return new MsgRow { Kind = k, Text = text };
        }

        /// <summary>空でない文言</summary>
        public static readonly Regex NonEmptyText = new Regex(@"\S");

        private static readonly string[] Classes = { "text-danger", "text-warning", "text-info" };

        private const string Script = @"e => ({
            cls: e.className || '',
            text: (e.textContent || '').trim(),
            rows: Array.from(e.children).map(c => ({ cls: c.className || '', text: (c.textContent || '').trim() }))
        })";

        private static bool HasClass(string cls, string name)
        {
            return cls.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Contains(name);
        }

        /// <summary>(a)〜(e)：行の数・各行の種類・種類の並び・種類ごとの 1 対 1 の対応・領域自身が種類の class を持たない</summary>
        public static async Task ExpectRowsAsync(ILocator area, params MsgRow[] expected)
        {
            string problem = await PollAsync(area, snap => Check(snap, expected));
            if (problem != null) Assert.Fail(problem);
        }

        /// <summary>行が 0 件で、領域の文字が空（行の外の文字を含む）</summary>
        public static async Task ExpectNoRowsAsync(ILocator area)
        {
            await ExpectRowsAsync(area);
        }

        /// <summary>その種類の行が無い（ほかの種類の行は問わない）</summary>
        public static async Task ExpectNoRowOfKindAsync(ILocator area, MsgKind kind)
        {
            string problem = await PollAsync(area, snap =>
            {
                List<RowSnap> rows = Rows(snap);
                if (HasClass(snap.GetProperty("cls").GetString(), Classes[(int)kind])) return "領域自身が " + Classes[(int)kind] + " を持つ（種類は行ごとの class）：" + Describe(rows) + " 領域の文字：" + snap.GetProperty("text").GetString();
                if (rows.Any(r => HasClass(r.Cls, Classes[(int)kind]))) return "種類 " + kind + " の行がある：" + Describe(rows);
                return null;
            });
            if (problem != null) Assert.Fail(problem);
        }

        private sealed class RowSnap { public string Cls; public string Text; }

        private static List<RowSnap> Rows(JsonElement snap)
        {
            List<RowSnap> rows = new List<RowSnap>();
            foreach (JsonElement r in snap.GetProperty("rows").EnumerateArray())
            {
                rows.Add(new RowSnap { Cls = r.GetProperty("cls").GetString(), Text = r.GetProperty("text").GetString() });
            }
            return rows;
        }

        private static string Describe(List<RowSnap> rows)
        {
            return "[" + string.Join(" | ", rows.Select(r => "(" + r.Cls + ") " + r.Text)) + "]";
        }

        /// <summary>期待に合うまで待つ。合わなければ、最後の不一致の説明を返す（合えば null）</summary>
        private static async Task<string> PollAsync(ILocator area, Func<JsonElement, string> check)
        {
            await Expect(area).ToHaveCountAsync(1);
            DateTime deadline = DateTime.Now.AddMilliseconds(5000);
            while (true)
            {
                string problem;
                try
                {
                    JsonElement snap = await area.EvaluateAsync<JsonElement>(Script);
                    problem = check(snap);
                }
                catch (PlaywrightException ex)
                {   // 画面の遷移の途中（実行コンテキストが壊れた・要素が消えた）は、期限まで再確認する
                    problem = "領域を読めなかった（画面の遷移の途中）：" + ex.Message;
                }
                if (problem == null) return null;
                if (DateTime.Now > deadline) return problem;
                await Task.Delay(100);   // 画面の更新を待つ再確認の間隔（固定の待ちではない）
            }
        }

        private static string Check(JsonElement snap, MsgRow[] expected)
        {
            string areaCls = snap.GetProperty("cls").GetString();
            List<RowSnap> rows = Rows(snap);
            string actual = Describe(rows);
            foreach (string c in Classes)
            {
                if (HasClass(areaCls, c)) return "領域自身が " + c + " を持つ（種類は行ごとの class）：" + actual + " 領域の文字：" + snap.GetProperty("text").GetString();
            }
            // (f) 領域の文字は、行の文字だけ（行の外に文字が無い。空白は詰めて比べる）
            string areaText = snap.GetProperty("text").GetString();
            if (rows.Count == 0 && areaText != "") return "行が 0 件なのに領域に文字がある：" + areaText;
            if (Strip(areaText) != Strip(string.Concat(rows.Select(x => x.Text))))
                return "領域の文字が行の文字だけでない（行の外に文字がある）：" + actual + " 領域の文字：" + areaText;
            if (rows.Count != expected.Length)
                return "行の数が違う（期待 " + expected.Length + "：" + string.Join(", ", expected.Select(e => e.ToString())) + "／実際 " + rows.Count + "：" + actual + "）領域の文字：" + snap.GetProperty("text").GetString();

            // (b) 各行はちょうど 1 つの種類の class
            List<int> kinds = new List<int>();
            foreach (RowSnap r in rows)
            {
                List<int> has = new List<int>();
                for (int k = 0; k < 3; k++) if (HasClass(r.Cls, Classes[k])) has.Add(k);
                if (has.Count != 1) return "行の種類の class が 1 つでない（" + r.Cls + "）：" + actual;
                kinds.Add(has[0]);
            }
            // (c) エラー → 警告 → 情報の順
            for (int i = 1; i < kinds.Count; i++)
                if (kinds[i] < kinds[i - 1]) return "種類の並びがエラー → 警告 → 情報でない：" + actual;
            // (d) 種類ごとに 1 対 1 の対応
            for (int k = 0; k < 3; k++)
            {
                List<string> texts = new List<string>();
                for (int i = 0; i < rows.Count; i++) if (kinds[i] == k) texts.Add(rows[i].Text);
                List<MsgRow> exps = expected.Where(e => (int)e.Kind == k).ToList();
                if (texts.Count != exps.Count) return "種類 " + (MsgKind)k + " の行の数が違う（期待 " + exps.Count + "／実際 " + texts.Count + "）：" + actual;
                if (!Assign(texts, exps, 0, new bool[exps.Count]))
                    return "種類 " + (MsgKind)k + " の文言が期待と 1 対 1 に対応しない（期待：" + string.Join(", ", exps.Select(e => e.ToString())) + "）：" + actual;
            }
            return null;
        }

        private static string Strip(string s)
        {
            return Regex.Replace(s ?? "", @"\s+", "");
        }

        private static bool Assign(List<string> texts, List<MsgRow> exps, int i, bool[] used)
        {
            if (i == texts.Count) return true;
            for (int j = 0; j < exps.Count; j++)
            {
                if (used[j] || !exps[j].Matches(texts[i])) continue;
                used[j] = true;
                if (Assign(texts, exps, i + 1, used)) return true;
                used[j] = false;
            }
            return false;
        }
    }
}
