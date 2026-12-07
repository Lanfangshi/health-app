using System;
using System.Text.Json.Serialization;

namespace 试睡.Core
{
    // 記録の種類
    public enum DoseStatus
    {
        Taken,        // 飲んだ
        NotCarried    // 持っていなかった（帰宅後に補充が必要）
    }

    // =========================================================
    // ★新規（服薬・段階1）：服薬の記録1件（1タップ＝1件）
    // ・薬ごと・1回ごとに1件なので、1剤だけ遅れて飲んでも時刻が別に残る
    // =========================================================
    public class DoseLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // どの薬か（Medicine.Id）
        public Guid MedicineId { get; set; }

        // 対象日（夜勤で 26時 に飲んだ分を前日として扱うため、実際の日時とは別に持つ）
        public DateOnly TargetDate { get; set; }

        // 実際に飲んだ日時（持っていなかった記録では、記録した日時）
        public DateTime TakenAt { get; set; }

        public DoseStatus Status { get; set; } = DoseStatus.Taken;

        // ★追加（段階2）：飲んだ量（粒数で管理する薬で使う。ふつうの薬は 1 のまま）
        public int Amount { get; set; } = 1;

        // 持っていなかった記録で、補充を済ませた日時（まだなら null）
        public DateTime? RefilledAt { get; set; }

        // 取り消した記録の印（消さずに印を付ける。他の端末に「消した」ことを伝えるため）
        public bool IsDeleted { get; set; }

        public string? Note { get; set; }

        // 最後に書き換えた日時（時刻の修正・取り消しで更新する）
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // 補充が必要なまま残っているか（計算で出すので、JSON には書かない）
        [JsonIgnore]
        public bool NeedsRefill
        {
            get { return !IsDeleted && Status == DoseStatus.NotCarried && RefilledAt == null; }
        }
    }
}
