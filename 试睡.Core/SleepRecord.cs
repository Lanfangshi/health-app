using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace 试睡.Core   // ★変更（段階1）：试睡2 → 试睡.Core
{
    // =========================================================
    // 睡眠1回分のデータ（日付つきの時刻で記録する）
    // ・画面に依存しない（PC版・Web版の両方で使う）
    // =========================================================
    public class SleepRecord
    {
        public DateTime Start { get; set; }   // 寝た瞬間（例：2026-11-29 21:00）
        public DateTime End { get; set; }     // 起きた瞬間（例：2026-11-30 01:30）

        public SleepRecord(DateTime start, DateTime end)
        {
            Start = start;
            End = end;
        }

        // 「日付」と「時刻2つ」から睡眠を作る
        // 起床が就寝より前の時刻なら、翌日の起床とみなす
        public static SleepRecord FromTimes(DateTime day, TimeSpan startTime, TimeSpan endTime)
        {
            DateTime start = day.Date + startTime;
            DateTime end = day.Date + endTime;

            if (end < start)
            {
                end = end.AddDays(1);   // 翌日にする
            }

            return new SleepRecord(start, end);
        }

        // 睡眠全体の長さ
        [JsonIgnore]
        public double Hours
        {
            get
            {
                return (End - Start).TotalHours;
            }
        }

        // 指定した日（0:00～24:00）にかかる部分を返す
        public List<(double From, double To)> GetSegmentsOn(DateTime day)
        {
            var segments = new List<(double From, double To)>();

            DateTime dayStart = day.Date;            // その日の 0:00
            DateTime dayEnd = dayStart.AddDays(1);   // その日の 24:00

            DateTime from = (Start > dayStart) ? Start : dayStart;   // 遅いほう
            DateTime to = (End < dayEnd) ? End : dayEnd;             // 早いほう

            if (from < to)
            {
                segments.Add((
                    (from - dayStart).TotalHours,
                    (to - dayStart).TotalHours));
            }

            return segments;
        }

        // 指定した日（0:00～24:00）に寝ていた時間（この睡眠1回分）
        public double HoursOn(DateTime day)
        {
            double total = 0;

            foreach (var seg in GetSegmentsOn(day))
            {
                total += seg.To - seg.From;
            }

            return total;
        }

        // 複数の睡眠について、指定した日（0:00～24:00）に
        // 寝ていた時間を、重なりを1回だけ数えて合計する
        public static double TotalHoursOn(IEnumerable<SleepRecord> records, DateTime day)
        {
            var segments = records
                .SelectMany(r => r.GetSegmentsOn(day))
                .OrderBy(seg => seg.From)
                .ToList();

            if (segments.Count == 0)
            {
                return 0;
            }

            double total = 0;
            double currentFrom = segments[0].From;
            double currentTo = segments[0].To;

            for (int i = 1; i < segments.Count; i++)
            {
                var seg = segments[i];

                if (seg.From <= currentTo)
                {
                    if (seg.To > currentTo)
                    {
                        currentTo = seg.To;   // つなげる（終わりは遠いほうへ）
                    }
                }
                else
                {
                    total += currentTo - currentFrom;   // 1本を確定
                    currentFrom = seg.From;
                    currentTo = seg.To;
                }
            }

            total += currentTo - currentFrom;   // 最後の1本

            return total;
        }
    }
}
