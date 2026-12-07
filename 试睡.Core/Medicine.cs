using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace 试睡.Core
{
    // =========================================================
    // ★新規（服薬・段階1）：薬1種類分の情報（薬マスタ）
    // ・追加・中断・変更は、ここだけを書き換える
    // ・削除はしない（終了日を入れる）→ 過去の週の表示が崩れない
    // =========================================================
    public class Medicine
    {
        // 薬ごとの番号（世界で重ならない番号。スマホとPCで別々に作っても重ならない）
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Name { get; set; } = "";       // 例：カルボシステイン
        public string Category { get; set; } = "";   // 例：アレルギー性鼻炎関連薬
        public int TimesPerDay { get; set; } = 1;    // 1日何回

        // ★変更（段階2）：セットの名前を「1つ」から「複数」にした
        //   例：VitaminB12 → 朝セット・昼セット・夜セット の3つに入る
        //   並び順は MedicationSets.Order の順（朝 → 昼 → 夜）で数える
        public List<string> Groups { get; set; } = new List<string>();

        // ★追加（段階2）：1回の量の表示（例：モメタゾン → "2噴霧"）。なければ null
        public string? DoseText { get; set; }

        // ★追加（段階2）：粒数で管理する薬の、1日の上限（例：シトルリン・アルギニン → 7）
        //   null なら、ふつうの「回数」で管理する薬
        public int? MaxAmountPerDay { get; set; }

        // ★追加（段階2）：粒数の単位（例："粒"、不定期の薬は "回"）
        public string AmountUnit { get; set; } = "";

        // ★追加（段階2）：不定期に飲む薬か（例：在庫がある間の VitaminC）
        //   1日の回数の目標を持たず、飲んだときに「＋1回」で記録するだけ
        public bool IsAsNeeded { get; set; }

        // 使っている期間（終了日が null なら、今も使っている）
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }

        // ★追加（段階4）：中断していた期間（再開すると To が入る。中断中なら To は null）
        //   同じ薬（同じ Id）のまま止めたり再開したりできるので、記録が1列にまとまる
        public List<DatePeriod> Pauses { get; set; } = new List<DatePeriod>();

        // 「変更」で新しく作ったとき、元の薬の番号（履歴をたどるため）
        public Guid? PreviousId { get; set; }

        // 写真の場所（OneDrive のファイル名など。後の段階で使う）
        public string? PhotoPath { get; set; }

        public string? Note { get; set; }

        // 最後に書き換えた日時（スマホとPCの内容を合わせるときに、新しいほうを選ぶ）
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // ★追加（段階2）：粒数で管理する薬か（計算で出すので、JSON には書かない）
        [JsonIgnore]
        public bool IsAmountBased
        {
            get { return MaxAmountPerDay != null; }
        }

        // ★追加（段階2）：チェック欄ではなく「＋1」ボタンで記録する薬か
        //   （粒数の薬と、不定期の薬）
        [JsonIgnore]
        public bool IsCountUp
        {
            get { return IsAmountBased || IsAsNeeded; }
        }

        // 指定した日に使っている薬か
        public bool IsActiveOn(DateOnly day)
        {
            if (day < StartDate)
            {
                return false;
            }

            if (EndDate != null && day > EndDate.Value)
            {
                return false;
            }

            // ★追加（段階4）：中断していた日は使っていない扱い
            if (IsPausedOn(day))
            {
                return false;
            }

            return true;
        }

        // ★追加（段階4）：指定した日に中断していたか
        public bool IsPausedOn(DateOnly day)
        {
            return Pauses.Any(p => p.Contains(day));
        }

        // ★追加（段階4）：今、中断中か（再開日がまだ入っていない中断がある）
        [JsonIgnore]
        public bool IsPaused
        {
            get { return Pauses.Any(p => p.To == null); }
        }
    }

    // =========================================================
    // ★新規（服薬・段階4）：日付の期間（From～To。To が null なら、まだ続いている）
    // =========================================================
    public class DatePeriod
    {
        public DateOnly From { get; set; }
        public DateOnly? To { get; set; }

        public bool Contains(DateOnly day)
        {
            return day >= From && (To == null || day <= To.Value);
        }
    }
}
