using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace 试睡.Core
{
    // =========================================================
    // 全部の睡眠を持ち、日付ごとの出し入れと JSON への変換を行う
    // ・ファイルにもネットにも触らない（どこに保存するかは知らない）
    // ・PC版でも Web版でも、そのまま使う
    // =========================================================
    public class SleepStore
    {
        // 全部の睡眠（寝た時刻の順）
        private List<SleepRecord> sleeps;

        // JSON を人が読みやすいように、改行・字下げ付きで書き出す設定
        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions { WriteIndented = true };

        // 空の状態で作る
        public SleepStore()
        {
            sleeps = new List<SleepRecord>();
        }

        // 睡眠のリストから作る（FromJson の中だけで使う）
        private SleepStore(List<SleepRecord> list)
        {
            sleeps = list.OrderBy(r => r.Start).ToList();
        }

        // -----------------------------------------------------
        // 指定した日に「寝始めた」睡眠を取り出す
        // （SleepRepository.GetStartedOn から引っ越し）
        // -----------------------------------------------------
        public List<SleepRecord> GetStartedOn(DateTime day)
        {
            return sleeps
                .Where(r => r.Start.Date == day.Date)
                .OrderBy(r => r.Start)
                .ToList();
        }

        // -----------------------------------------------------
        // 指定した日に寝始めた睡眠を、まとめて入れ替える
        // （SleepRepository.Save の前半から引っ越し。ファイルには書かない）
        // -----------------------------------------------------
        public void Replace(DateTime day, List<SleepRecord> records)
        {
            sleeps.RemoveAll(r => r.Start.Date == day.Date);
            sleeps.AddRange(records);
            sleeps = sleeps.OrderBy(r => r.Start).ToList();
        }

        // -----------------------------------------------------
        // 全部の睡眠 → JSON の文字
        // -----------------------------------------------------
        public string ToJson()
        {
            return JsonSerializer.Serialize(sleeps, JsonOptions);
        }

        // -----------------------------------------------------
        // JSON の文字 → SleepStore（古い形式にも対応）
        // 壊れていれば JsonException などのエラーを投げる
        // （受け止めるのは、呼び出した側の仕事）
        // -----------------------------------------------------
        public static SleepStore FromJson(string json)
        {
            json = json.Trim();

            if (IsOldFormat(json))
            {
                return new SleepStore(ConvertOldFormat(json));
            }

            List<SleepRecord> list =
                JsonSerializer.Deserialize<List<SleepRecord>>(json)
                ?? new List<SleepRecord>();

            return new SleepStore(list);
        }

        // 古い形式（{ で始まる）かどうか
        public static bool IsOldFormat(string json)
        {
            return json.TrimStart().StartsWith("{");
        }

        // 古い形式 → 新しい形式に変換
        private static List<SleepRecord> ConvertOldFormat(string json)
        {
            var oldData =
                JsonSerializer.Deserialize<Dictionary<string, List<OldSleepRecord>>>(json)
                ?? new Dictionary<string, List<OldSleepRecord>>();

            var result = new List<SleepRecord>();

            foreach (var pair in oldData)
            {
                DateTime day = DateTime.ParseExact(
                    pair.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture);

                foreach (OldSleepRecord old in pair.Value)
                {
                    result.Add(SleepRecord.FromTimes(day, old.Start, old.End));
                }
            }

            return result;
        }

        // 古い形式を読むためだけの入れ物
        private class OldSleepRecord
        {
            public TimeSpan Start { get; set; }
            public TimeSpan End { get; set; }
        }
    }
}