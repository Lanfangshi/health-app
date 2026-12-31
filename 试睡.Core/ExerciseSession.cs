using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace 试睡.Core
{
    // 運動の区分
    // ・JSON には数字ではなく "Strength" / "Swimming" の文字で書く（ファイルを見たときに分かるように）
    [JsonConverter(typeof(JsonStringEnumConverter<ExerciseKind>))]
    public enum ExerciseKind
    {
        Strength,   // 筋トレ・ストレッチ
        Swimming    // 水泳
    }

    // =========================================================
    // ★新規（運動・段階1）：運動1回分（開始から終了まで）
    // ・種目ごとの重量や泳法ごとの距離は、段階2・3で追加する
    // ・時刻は睡眠と同じく「日付つきの時刻」で持つ（日付をまたいでも大丈夫）
    // =========================================================
    public class ExerciseSession
    {
        // 記録を見分けるための番号（自動で付く。画面には出さない）
        public Guid Id { get; set; } = Guid.NewGuid();

        public ExerciseKind Kind { get; set; }

        public DateTime Start { get; set; }

        // 終了した日時（運動中で、まだ終わっていなければ null）
        public DateTime? End { get; set; }

        public string? Memo { get; set; }

        // 削除した記録の印（服薬と同じ。他の端末に「消した」ことを伝えるため）
        public bool IsDeleted { get; set; }

        // 最後に書き換えた日時
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // 運動中か
        [JsonIgnore]
        public bool IsRunning
        {
            get { return End == null; }
        }

        // 長さ（分）。運動中は 0
        [JsonIgnore]
        public int Minutes
        {
            get { return End == null ? 0 : (int)Math.Round((End.Value - Start).TotalMinutes); }
        }

        // 指定した日（0:00～24:00）にかかる部分を返す（運動中は、まだ描かない）
        public List<(double From, double To)> GetSegmentsOn(DateTime day)
        {
            if (End == null)
            {
                return new List<(double From, double To)>();
            }

            // 日付またぎの計算は、睡眠と同じものを使う
            return new SleepRecord(Start, End.Value).GetSegmentsOn(day);
        }
    }
}
