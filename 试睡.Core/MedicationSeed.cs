using System;
using System.Collections.Generic;
using System.Linq;

namespace 试睡.Core
{
    // =========================================================
    // ★新規（服薬・段階2）：最初に登録しておく薬（2026年12月時点）と、その修正
    // ・薬が1つもないとき → 全部を登録する
    // ・すでに登録済みのとき → まだ当てていない修正だけを1回当てる（SeedVersion で管理）
    // ・追加・中断・変更は、後の段階で作る「薬の管理画面」から行う
    // =========================================================
    public static class MedicationSeed
    {
        // 今の登録内容の番号（修正を足したら 1 つ増やす）
        //   1：最初の8剤
        //   2：カルボシステインを1日3回に修正、VitaminC（不定期）を追加
        public const int CurrentVersion = 2;

        private const string Rhinitis = "アレルギー性鼻炎関連薬";
        private const string Nutrition = "栄養関連薬";

        // -----------------------------------------------------
        // 登録・修正を当てる（何か変えたら true → 呼び出した側で保存する）
        // -----------------------------------------------------
        public static bool Apply(MedicationStore store, DateOnly startDate)
        {
            if (store.HasNoMedicines)
            {
                // 初めて使う → 最新の内容を全部登録
                foreach (Medicine medicine in CreateInitial(startDate))
                {
                    store.SaveMedicine(medicine);
                }

                store.SeedVersion = CurrentVersion;
                return true;
            }

            if (store.SeedVersion >= CurrentVersion)
            {
                return false;   // 修正は当て済み
            }

            // ----- 修正 2：すでに最初の8剤を登録していた場合 -----
            if (store.SeedVersion < 2)
            {
                Medicine? carbocisteine = store.GetAllMedicines()
                    .FirstOrDefault(m => m.Name == "カルボシステイン");

                if (carbocisteine != null)
                {
                    carbocisteine.TimesPerDay = 3;
                    carbocisteine.Groups = new List<string>
                    {
                        MedicationSets.Morning, MedicationSets.Noon, MedicationSets.Night
                    };
                    store.SaveMedicine(carbocisteine);
                }

                if (!store.GetAllMedicines().Any(m => m.Name == "VitaminC"))
                {
                    store.SaveMedicine(CreateVitaminC(startDate));
                }
            }

            store.SeedVersion = CurrentVersion;
            return true;
        }

        // -----------------------------------------------------
        // 最新の登録内容
        // -----------------------------------------------------
        public static List<Medicine> CreateInitial(DateOnly startDate)
        {
            string morning = MedicationSets.Morning;
            string noon = MedicationSets.Noon;
            string night = MedicationSets.Night;
            string anytime = MedicationSets.Anytime;

            return new List<Medicine>
            {
                // ----- 朝セットだけ -----
                Create("デザレックス", Rhinitis, 1, startDate, morning),
                Create("モンテルカスト", Rhinitis, 1, startDate, morning),
                Create("Regain", Nutrition, 1, startDate, morning),

                // ----- 朝・昼・夜 -----
                Create("カルボシステイン", Rhinitis, 3, startDate, morning, noon, night),
                Create("VitaminB12", Nutrition, 3, startDate, morning, noon, night),
                Create("補中益気湯", Nutrition, 3, startDate, morning, noon, night),

                // ----- 空いてるとき -----
                new Medicine
                {
                    Name = "モメタゾン",
                    Category = Rhinitis,
                    TimesPerDay = 1,
                    DoseText = "2噴霧",
                    StartDate = startDate,
                    Groups = new List<string> { anytime }
                },
                new Medicine
                {
                    Name = "シトルリン・アルギニン",
                    Category = Nutrition,
                    MaxAmountPerDay = 7,
                    AmountUnit = "粒",
                    StartDate = startDate,
                    Groups = new List<string> { anytime }
                },
                CreateVitaminC(startDate)
            };
        }

        // VitaminC：在庫が残っている間、不定期に飲む
        private static Medicine CreateVitaminC(DateOnly startDate)
        {
            return new Medicine
            {
                Name = "VitaminC",
                Category = Nutrition,
                IsAsNeeded = true,
                AmountUnit = "回",
                StartDate = startDate,
                Groups = new List<string> { MedicationSets.Anytime }
            };
        }

        // ふつうの薬を作る（groups にセットの名前を並べる）
        private static Medicine Create(
            string name, string category, int timesPerDay, DateOnly startDate, params string[] groups)
        {
            return new Medicine
            {
                Name = name,
                Category = category,
                TimesPerDay = timesPerDay,
                StartDate = startDate,
                Groups = new List<string>(groups)
            };
        }
    }
}
