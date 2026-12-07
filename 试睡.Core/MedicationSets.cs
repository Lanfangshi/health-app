using System;
using System.Collections.Generic;
using System.Linq;

namespace 试睡.Core
{
    // =========================================================
    // ★新規（服薬・段階2）：セットの名前と並び順
    // ・1日に何回も飲む薬は、セットの並び順で「何回目の分か」を決める
    //   例：VitaminB12（朝・昼・夜）→ 朝セット＝1回目、昼セット＝2回目、夜セット＝3回目
    // =========================================================
    public static class MedicationSets
    {
        public const string Morning = "朝セット";
        public const string Noon = "昼セット";
        public const string Night = "夜セット";
        public const string Anytime = "空いてるとき";

        // 画面に並べる順
        public static readonly string[] Order = { Morning, Noon, Night, Anytime };

        // 並び順の番号（Order にないセットは後ろに回す）
        public static int SortKey(string setName)
        {
            int index = Array.IndexOf(Order, setName);

            if (index < 0)
            {
                return Order.Length;
            }

            return index;
        }

        // 薬の一覧から、使われているセットの名前を並び順で取り出す
        public static List<string> GetSetNames(IEnumerable<Medicine> medicines)
        {
            return medicines
                .SelectMany(m => m.Groups)
                .Distinct()
                .OrderBy(name => SortKey(name))
                .ThenBy(name => name)
                .ToList();
        }
    }
}
