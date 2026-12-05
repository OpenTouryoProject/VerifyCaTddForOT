using System;
using NUnit.Framework;

namespace WebForms_Sample.E2ETests
{
    /// <summary>
    /// 住所の文字列の「空の要素が詰められていること」を、区切りの文字を定めずに確かめる部品
    /// （docs/spec/test3-testfirst-OrdTfEditFollowup-mvc-tests.md の 5.2。DEC-ORD-18・45・65。B層のテストの MaxGap と同じ考え方）。
    /// </summary>
    internal static class AddressGap
    {
        /// <summary>
        /// 要素が text に順に含まれることを確かめ（含まれなければテストを失敗にする）、隣り合う要素の間の文字列（区切り）の長さの最大を返す。
        /// 区切りなしの作りでは 0 を返す。
        /// </summary>
        public static int MaxGap(string text, params string[] elems)
        {
            Assert.That(text, Is.Not.Null, "住所の文字列が取れる");
            int pos = 0;
            int max = 0;
            for (int i = 0; i < elems.Length; i++)
            {
                int at = text.IndexOf(elems[i], pos, StringComparison.Ordinal);
                if (at < 0) Assert.Fail("要素「" + elems[i] + "」が順に含まれない：[" + text + "]");
                if (i > 0) max = Math.Max(max, at - pos);
                pos = at + elems[i].Length;
            }
            return max;
        }
    }
}
