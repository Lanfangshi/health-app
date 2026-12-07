using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace 试睡.Core
{
    // =========================================================
    // ★新規（服薬・段階1）：全部の薬と服薬記録を持つ
    // ・SleepStore と同じく、ファイルにもネットにも触らない
    // ・違い：保存の前に「日ごとに入れ替える」のではなく、
    //   記録1件ずつ「新しいほうを残して合わせる（Merge）」
    // =========================================================
    public class MedicationStore
    {
        private List<Medicine> medicines = new List<Medicine>();
        private List<DoseLog> logs = new List<DoseLog>();

        // JSON の設定（字下げ付き。enum は数字ではなく "Taken" などの文字で書く）
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        // -----------------------------------------------------
        // 薬
        // -----------------------------------------------------

        // 指定した日に使っている薬（名前の順）
        // ★変更（段階2）：セットが複数になったので、並べ替えは名前だけにした
        public List<Medicine> GetActiveMedicines(DateOnly day)
        {
            return medicines
                .Where(m => m.IsActiveOn(day))
                .OrderBy(m => m.Name)
                .ToList();
        }

        // ★追加（段階2）：指定した日に使っている薬のうち、そのセットに入っている薬
        //   （登録した順。朝セットなら デザレックス → カルボシステイン → …）
        public List<Medicine> GetMedicinesInSet(DateOnly day, string setName)
        {
            return medicines
                .Where(m => m.IsActiveOn(day) && m.Groups.Contains(setName))
                .ToList();
        }

        // ★追加（段階2）：そのセットの分が「1日の何回目」か
        //   例：VitaminB12 の Groups が 朝・昼・夜 → 昼セットなら 2
        public static int GetDoseNumber(Medicine medicine, string setName)
        {
            List<string> ordered = medicine.Groups
                .OrderBy(name => MedicationSets.SortKey(name))
                .ToList();

            return ordered.IndexOf(setName) + 1;
        }

        // ★追加（段階2）：その回の「飲んだ」記録（まだなら null）
        //   その日の記録を時刻の順に並べて、doseNumber 番目を返す
        //   例：昼セット（2回目）→ 2件目の記録
        public DoseLog? GetLogForDose(Guid medicineId, DateOnly day, int doseNumber)
        {
            List<DoseLog> taken = GetTakenLogs(medicineId, day);

            if (doseNumber < 1 || doseNumber > taken.Count)
            {
                return null;
            }

            return taken[doseNumber - 1];
        }

        // ★追加（段階2）：その回の分を飲み終えているか
        public bool IsDoseDone(Medicine medicine, DateOnly day, string setName)
        {
            if (medicine.IsCountUp)
            {
                return false;   // 粒数・不定期の薬は「済み」にしない（何回でも記録できる）
            }

            return CountTaken(medicine.Id, day) >= GetDoseNumber(medicine, setName);
        }

        // ★追加（段階2）：その日に飲んだ量の合計（粒数の薬で使う）
        public int SumAmount(Guid medicineId, DateOnly day)
        {
            return GetTakenLogs(medicineId, day).Sum(l => l.Amount);
        }

        // ★追加（段階2）：その日・その薬で、補充が必要なまま残っている記録があるか
        public bool HasPendingRefill(Guid medicineId, DateOnly day)
        {
            return logs.Any(l => l.NeedsRefill && l.MedicineId == medicineId && l.TargetDate == day);
        }

        // ★追加（段階2）：最初の薬の登録・修正をどこまで当てたか（MedicationSeed で使う）
        public int SeedVersion { get; set; }

        // ★追加（段階2）：薬が1つも登録されていないか（初めて使うときの判定）
        public bool HasNoMedicines
        {
            get { return medicines.Count == 0; }
        }

        public List<Medicine> GetAllMedicines()
        {
            return medicines.OrderBy(m => m.Name).ToList();
        }

        public Medicine? FindMedicine(Guid id)
        {
            return medicines.FirstOrDefault(m => m.Id == id);
        }

        // 追加・書き換え（同じ Id があれば入れ替える）
        public void SaveMedicine(Medicine medicine)
        {
            medicine.UpdatedAt = DateTime.Now;
            medicines.RemoveAll(m => m.Id == medicine.Id);
            medicines.Add(medicine);
        }

        // -----------------------------------------------------
        // 服薬記録
        // -----------------------------------------------------

        // 指定した日・薬の「飲んだ」記録（時刻の順）
        public List<DoseLog> GetTakenLogs(Guid medicineId, DateOnly day)
        {
            return logs
                .Where(l => !l.IsDeleted
                         && l.Status == DoseStatus.Taken
                         && l.MedicineId == medicineId
                         && l.TargetDate == day)
                .OrderBy(l => l.TakenAt)
                .ToList();
        }

        // 何回目まで飲んだか
        public int CountTaken(Guid medicineId, DateOnly day)
        {
            return GetTakenLogs(medicineId, day).Count;
        }

        // あと何回か（マイナスにはしない）
        public int CountRemaining(Medicine medicine, DateOnly day)
        {
            return Math.Max(0, medicine.TimesPerDay - CountTaken(medicine.Id, day));
        }

        // 記録を追加する
        // ★変更（段階2）：飲んだ量（amount）を渡せるようにした（省略すれば 1）
        public DoseLog AddLog(Guid medicineId, DateOnly targetDate, DateTime takenAt, DoseStatus status, int amount = 1)
        {
            var log = new DoseLog
            {
                MedicineId = medicineId,
                TargetDate = targetDate,
                TakenAt = takenAt,
                Status = status,
                Amount = amount
            };

            logs.Add(log);
            return log;
        }

        // 時刻を直す
        public void ChangeTime(Guid logId, DateTime takenAt)
        {
            DoseLog? log = logs.FirstOrDefault(l => l.Id == logId);

            if (log != null)
            {
                log.TakenAt = takenAt;
                log.UpdatedAt = DateTime.Now;
            }
        }

        // 取り消す（消さずに印を付ける）
        public void DeleteLog(Guid logId)
        {
            DoseLog? log = logs.FirstOrDefault(l => l.Id == logId);

            if (log != null)
            {
                log.IsDeleted = true;
                log.UpdatedAt = DateTime.Now;
            }
        }

        // 補充が必要なまま残っている記録
        public List<DoseLog> GetPendingRefills()
        {
            return logs.Where(l => l.NeedsRefill).OrderBy(l => l.TakenAt).ToList();
        }

        // 補充した
        public void MarkRefilled(Guid logId)
        {
            DoseLog? log = logs.FirstOrDefault(l => l.Id == logId);

            if (log != null)
            {
                log.RefilledAt = DateTime.Now;
                log.UpdatedAt = DateTime.Now;
            }
        }

        // -----------------------------------------------------
        // 対象日を決める（日の区切りより前の時刻は前日扱い）
        // 例：区切り 4:00 → 12/7 02:30 に飲んだ分は 12/6 の分
        // -----------------------------------------------------
        public static DateOnly GetTargetDate(DateTime takenAt, TimeSpan dayBoundary)
        {
            return DateOnly.FromDateTime(takenAt - dayBoundary);
        }

        // ★追加（段階2）：対象日と時刻から、実際の日時を作る（GetTargetDate の逆）
        // 例：区切り 4:00、対象日 12/6 → 21:05 は 12/6 21:05、02:30 は 12/7 02:30
        public static DateTime ToTakenAt(DateOnly targetDate, TimeOnly time, TimeSpan dayBoundary)
        {
            DateTime takenAt = targetDate.ToDateTime(time);

            if (time.ToTimeSpan() < dayBoundary)
            {
                takenAt = takenAt.AddDays(1);   // 区切りより前の時刻 → 翌日の夜中
            }

            return takenAt;
        }

        // =====================================================
        // ★追加（服薬・段階4）：中断・再開・終了・変更
        // ・どれも薬を消さない（過去の記録と表示を残すため）
        // =====================================================

        // 中断する（from の日から飲まない）
        public void PauseMedicine(Guid medicineId, DateOnly from)
        {
            Medicine? medicine = FindMedicine(medicineId);

            if (medicine == null || medicine.IsPaused)
            {
                return;
            }

            medicine.Pauses.Add(new DatePeriod { From = from });
            SaveMedicine(medicine);
        }

        // 再開する（resumeDate の日から、また飲む）
        public void ResumeMedicine(Guid medicineId, DateOnly resumeDate)
        {
            Medicine? medicine = FindMedicine(medicineId);
            DatePeriod? pause = medicine?.Pauses.FirstOrDefault(p => p.To == null);

            if (medicine == null || pause == null)
            {
                return;
            }

            if (resumeDate <= pause.From)
            {
                medicine.Pauses.Remove(pause);        // 中断した日のうちに再開 → 中断はなかったことにする
            }
            else
            {
                pause.To = resumeDate.AddDays(-1);    // 中断は再開日の前の日まで
            }

            SaveMedicine(medicine);
        }

        // 終了する（lastDay の日まで飲んで、それ以降は飲まない）
        public void EndMedicine(Guid medicineId, DateOnly lastDay)
        {
            Medicine? medicine = FindMedicine(medicineId);

            if (medicine == null)
            {
                return;
            }

            medicine.EndDate = lastDay;
            SaveMedicine(medicine);
        }

        // 終了を取り消す（間違えて終了したとき）
        public void CancelEnd(Guid medicineId)
        {
            Medicine? medicine = FindMedicine(medicineId);

            if (medicine == null)
            {
                return;
            }

            medicine.EndDate = null;
            SaveMedicine(medicine);
        }

        // 用法を変更する（changeDate の日から新しい内容に切り替える）
        // ・元の薬は前の日で終了し、新しい薬に「元の薬の番号」を入れてつなぐ
        // ・過去の日は元の内容（回数など）のまま表示される
        public void ChangeMedicine(Guid oldMedicineId, Medicine newMedicine, DateOnly changeDate)
        {
            Medicine? old = FindMedicine(oldMedicineId);

            if (old == null)
            {
                return;
            }

            old.EndDate = changeDate.AddDays(-1);
            SaveMedicine(old);

            newMedicine.Id = Guid.NewGuid();
            newMedicine.PreviousId = old.Id;
            newMedicine.StartDate = changeDate;
            newMedicine.EndDate = null;
            newMedicine.Pauses = new List<DatePeriod>();
            SaveMedicine(newMedicine);
        }

        // 変更の履歴（古い順。指定した薬の前の版をたどる）
        public List<Medicine> GetHistory(Medicine medicine)
        {
            var history = new List<Medicine> { medicine };
            Medicine? current = medicine;

            // PreviousId をたどって、さかのぼる（念のため 50 回で打ち切る）
            for (int i = 0; i < 50 && current?.PreviousId != null; i++)
            {
                current = FindMedicine(current.PreviousId.Value);

                if (current != null)
                {
                    history.Insert(0, current);
                }
            }

            // この薬を元にした、新しい版もたどる
            Medicine? next = medicines.FirstOrDefault(m => m.PreviousId == medicine.Id);

            for (int i = 0; i < 50 && next != null; i++)
            {
                history.Add(next);
                Guid nextId = next.Id;
                next = medicines.FirstOrDefault(m => m.PreviousId == nextId);
            }

            return history;
        }

        // 服薬率（from～to のうち、使っていた日について「飲んだ回数 / 飲む予定の回数」）
        // ・回数で管理する薬だけ（粒数・不定期の薬は計算しない → expected が 0）
        // ・1日の回数より多く飲んだ日も、その日の回数までで数える
        public (int Taken, int Expected) CalcAdherence(Medicine medicine, DateOnly from, DateOnly to)
        {
            int taken = 0;
            int expected = 0;

            if (medicine.IsCountUp)
            {
                return (0, 0);
            }

            for (DateOnly d = from; d <= to; d = d.AddDays(1))
            {
                if (!medicine.IsActiveOn(d))
                {
                    continue;
                }

                expected += medicine.TimesPerDay;
                taken += Math.Min(CountTaken(medicine.Id, d), medicine.TimesPerDay);
            }

            return (taken, expected);
        }

        // =====================================================
        // ★追加（服薬・段階3）：週ごとの表示で使う
        // =====================================================

        // 指定した日を含む週の月曜日（Excel と同じく 月～日 で1週間）
        public static DateOnly GetWeekStart(DateOnly day)
        {
            int daysFromMonday = ((int)day.DayOfWeek + 6) % 7;   // 月=0, 火=1, … 日=6
            return day.AddDays(-daysFromMonday);
        }

        // 期間（from～to）の中で1日でも使っていた薬（セットの順 → 名前の順）
        public List<Medicine> GetMedicinesActiveInRange(DateOnly from, DateOnly to)
        {
            var result = new List<Medicine>();

            for (DateOnly d = from; d <= to; d = d.AddDays(1))
            {
                foreach (Medicine medicine in medicines.Where(m => m.IsActiveOn(d)))
                {
                    if (!result.Contains(medicine))
                    {
                        result.Add(medicine);
                    }
                }
            }

            return result
                .OrderBy(m => m.Groups.Count == 0 ? 99 : m.Groups.Min(g => MedicationSets.SortKey(g)))
                .ThenBy(m => m.Name)
                .ToList();
        }

        // その日・その薬の記録（飲んだ・持っていなかった の両方。時刻の順）
        public List<DoseLog> GetLogsOn(Guid medicineId, DateOnly day)
        {
            return logs
                .Where(l => !l.IsDeleted && l.MedicineId == medicineId && l.TargetDate == day)
                .OrderBy(l => l.TakenAt)
                .ToList();
        }

        // 指定した日時より前で、いちばん新しい「飲んだ」記録（間隔の計算用。なければ null）
        public DoseLog? GetPreviousTakenLog(Guid medicineId, DateTime before)
        {
            return logs
                .Where(l => !l.IsDeleted
                         && l.Status == DoseStatus.Taken
                         && l.MedicineId == medicineId
                         && l.TakenAt < before)
                .OrderByDescending(l => l.TakenAt)
                .FirstOrDefault();
        }

        // -----------------------------------------------------
        // 2つの内容を合わせる（同じ Id は UpdatedAt が新しいほうを残す）
        // スマホとPCで別々に記録しても、どちらの記録も消えない
        // -----------------------------------------------------
        public void MergeFrom(MedicationStore other)
        {
            medicines = MergeList(medicines, other.medicines, m => m.Id, m => m.UpdatedAt);
            logs = MergeList(logs, other.logs, l => l.Id, l => l.UpdatedAt);
            SeedVersion = Math.Max(SeedVersion, other.SeedVersion);   // ★追加（段階2）
        }

        private static List<T> MergeList<T>(
            List<T> mine, List<T> theirs, Func<T, Guid> getId, Func<T, DateTime> getUpdatedAt)
        {
            return mine.Concat(theirs)
                .GroupBy(getId)                                          // Id ごとにまとめる
                .Select(g => g.OrderByDescending(getUpdatedAt).First())  // 新しいほう
                .ToList();
        }

        // -----------------------------------------------------
        // JSON との変換
        // -----------------------------------------------------
        public string ToJson()
        {
            var data = new MedicationData { Medicines = medicines, Logs = logs, SeedVersion = SeedVersion };
            return JsonSerializer.Serialize(data, JsonOptions);
        }

        public static MedicationStore FromJson(string json)
        {
            MedicationData data =
                JsonSerializer.Deserialize<MedicationData>(json, JsonOptions)
                ?? new MedicationData();

            var store = new MedicationStore();
            store.medicines = data.Medicines;
            store.logs = data.Logs;
            store.SeedVersion = data.SeedVersion;   // ★追加（段階2）
            return store;
        }

        // ファイルに書く形（薬と記録を1つのファイルにまとめる）
        private class MedicationData
        {
            public int Version { get; set; } = 1;
            public List<Medicine> Medicines { get; set; } = new List<Medicine>();
            public List<DoseLog> Logs { get; set; } = new List<DoseLog>();
            public int SeedVersion { get; set; }   // ★追加（段階2）
        }
    }
}
