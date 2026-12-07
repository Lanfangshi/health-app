using System;
using System.Globalization;
using System.Linq;
using 试睡.Core;

namespace HealthWeb
{
    // =========================================================
    // ★新規（服薬・段階4）：薬の情報を画面に出すための文字を作る
    // ・一覧・詳細・編集の3つの画面で同じ書き方をするため、ここにまとめる
    // =========================================================
    public static class MedicineText
    {
        private static readonly string[] WeekdayNames = { "日", "月", "火", "水", "木", "金", "土" };

        // "1日3回・2噴霧" / "1日7粒まで" / "不定期"
        public static string GetUsageText(Medicine medicine)
        {
            if (medicine.IsAmountBased)
            {
                return "1日" + medicine.MaxAmountPerDay + medicine.AmountUnit + "まで";
            }

            if (medicine.IsAsNeeded)
            {
                return "不定期";
            }

            string text = "1日" + medicine.TimesPerDay + "回";

            if (!string.IsNullOrEmpty(medicine.DoseText))
            {
                text += "・" + medicine.DoseText;
            }

            return text;
        }

        // "朝セット・昼セット・夜セット"
        public static string GetSetsText(Medicine medicine)
        {
            if (medicine.Groups.Count == 0)
            {
                return "（セットなし）";
            }

            return string.Join("・", medicine.Groups.OrderBy(g => MedicationSets.SortKey(g)));
        }

        // "2026/12/1 ～"、"2026/12/1 ～ 2026/12/20"、中断中なら "（12/10 から中断中）" を付ける
        public static string GetPeriodText(Medicine medicine)
        {
            string text = FormatDate(medicine.StartDate) + " ～";

            if (medicine.EndDate != null)
            {
                text += " " + FormatDate(medicine.EndDate.Value);
            }

            DatePeriod? pause = medicine.Pauses.FirstOrDefault(p => p.To == null);

            if (pause != null)
            {
                text += "（" + pause.From.ToString("M/d", CultureInfo.InvariantCulture) + " から中断中）";
            }

            return text;
        }

        // "2026/12/6"
        public static string FormatDate(DateOnly d)
        {
            return d.ToString("yyyy/M/d", CultureInfo.InvariantCulture);
        }

        // "12月6日（日）"
        public static string FormatDay(DateOnly d)
        {
            return d.ToString("M月d日", CultureInfo.InvariantCulture) + "（" + WeekdayNames[(int)d.DayOfWeek] + "）";
        }

        // 入力欄（type="date"）用の文字 "2026-12-06"
        public static string ToInputText(DateOnly d)
        {
            return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        // 入力欄（type="date"）の文字 → 日付（読めなければ null）
        public static DateOnly? ParseInputDate(string? text)
        {
            if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateOnly result))
            {
                return result;
            }

            return null;
        }
    }
}
