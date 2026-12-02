using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using 试睡.Core;   // ★追加（段階1）：SleepRecord・SleepStore を使うため

namespace 试睡2
{
    // =========================================================
    // PC のファイルへの保存・読み込み担当（Windows 版専用）
    // ・データの扱いは SleepStore（试睡.Core）に任せる
    // ・ここでは「ファイルをどう安全に読み書きするか」だけを扱う
    // =========================================================
    public class SleepRepository
    {
        // 保存先のファイル（sleep-data.json）
        private readonly string filePath;

        // 1つ前の保存内容（sleep-data.bak.json）
        private readonly string backupPath;

        // ★変更（段階1）：List<SleepRecord> → SleepStore
        private SleepStore store;

        // 元のファイルを守るため、保存を止めているか
        private bool saveBlocked = false;

        // 読み込みのときに起きたことの説明（何もなければ null）
        public string? LoadMessage { get; private set; }

        public SleepRepository(string filePath)
        {
            this.filePath = filePath;
            backupPath = Path.ChangeExtension(filePath, ".bak.json");
            store = ReadFile();
        }

        // 指定した日に「寝始めた」睡眠を取り出す
        public List<SleepRecord> GetStartedOn(DateTime day)
        {
            return store.GetStartedOn(day);   // ★変更（段階1）：SleepStore に頼む
        }

        // 指定した日に寝始めた睡眠を、まとめて入れ替えて保存
        public void Save(DateTime day, List<SleepRecord> records)
        {
            // 元のファイルを読めなかったときは、上書きしない
            if (saveBlocked)
            {
                throw new IOException(
                    "保存ファイルを読み込めなかったため、元のファイルを上書きしないように保存を止めています。");
            }

            // ★追加（段階5）：保存の直前に、ファイルを読み直す
            //   （スマホなど、他の端末で保存した日を消さないため）
            store = ReadLatestOrKeep();

            store.Replace(day, records);
            WriteFile();
        }

        // ★追加（段階5）：最新のファイルを読む。読めなければ、今覚えている内容を使う
        private SleepStore ReadLatestOrKeep()
        {
            if (!File.Exists(filePath))
            {
                return store;
            }

            try
            {
                return SleepStore.FromJson(File.ReadAllText(filePath));
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                return store;   // 読めなかった → 今覚えている内容で続ける（.bak は残る）
            }
        }

        // 安全にファイルへ書き込む
        private void WriteFile()
        {
            string json = store.ToJson();   // ★変更（段階1）：SleepStore に頼む
            string tempPath = filePath + ".tmp";

            // ① まず一時ファイルに、最後まで書き切る
            File.WriteAllText(tempPath, json);

            // ② 書き終わってから、本物と入れ替える
            if (File.Exists(filePath))
            {
                File.Replace(tempPath, filePath, backupPath);
            }
            else
            {
                File.Move(tempPath, filePath);
            }
        }

        // ファイルを読む（読めなければ復元を試みる）
        private SleepStore ReadFile()
        {
            if (!File.Exists(filePath))
            {
                return new SleepStore();   // ★変更（段階1）：空の SleepStore
            }

            try
            {
                string json = File.ReadAllText(filePath);
                SleepStore loaded = SleepStore.FromJson(json);   // ★変更（段階1）

                // 古い形式だったら、バックアップを取って新しい形式で書き直す
                if (SleepStore.IsOldFormat(json))
                {
                    File.Copy(filePath, Path.ChangeExtension(filePath, ".v1-backup.json"), true);
                    File.WriteAllText(filePath, loaded.ToJson());
                }

                return loaded;
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                return RecoverFromBrokenFile();
            }
        }

        // 壊れたファイルを残して、できる範囲で復元する
        private SleepStore RecoverFromBrokenFile()
        {
            // ① 壊れたファイルを、別の名前にして残す（消さない）
            string brokenPath = Path.ChangeExtension(
                filePath, ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");

            try
            {
                File.Move(filePath, brokenPath);
            }
            catch (Exception ex) when (IsFileProblem(ex))
            {
                saveBlocked = true;
                LoadMessage =
                    "保存ファイルを読み込めませんでした。\n" +
                    "元のファイルを守るため、このまま使っている間は保存しません。\n" +
                    filePath;
                return new SleepStore();
            }

            // ② 1つ前の保存内容（.bak.json）から復元を試みる
            if (File.Exists(backupPath))
            {
                try
                {
                    SleepStore restored = SleepStore.FromJson(File.ReadAllText(backupPath));

                    LoadMessage =
                        "保存ファイルが壊れていたため、1つ前の保存内容から復元しました。\n" +
                        "壊れたファイルは、次の名前で残しています。\n" +
                        brokenPath;
                    return restored;
                }
                catch (Exception ex) when (IsFileProblem(ex))
                {
                    // バックアップも読めなかった → ③へ進む
                }
            }

            // ③ どちらも使えない → 空の状態で始める
            LoadMessage =
                "保存ファイルが壊れていたため、空の状態で始めます。\n" +
                "壊れたファイルは、次の名前で残しています。\n" +
                brokenPath;
            return new SleepStore();
        }

        // 「ファイルの問題」として扱うエラーかどうか
        private static bool IsFileProblem(Exception ex)
        {
            return ex is JsonException                 // JSON の形が壊れている
                || ex is IOException                   // 読み書きできない（使用中など）
                || ex is UnauthorizedAccessException   // 権限がない・読み取り専用
                || ex is FormatException;              // 日付の文字が変（古い形式の変換で）
        }
    }
}