using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using 试睡.Core;   // ★追加（段階1）：SleepRecord を使うため

namespace 试睡2
{
    public partial class Form1 : Form
    {
        // ★追加（ステップ6）：睡眠の最大数
        private const int MaxSleepCount = 4;

        // ★追加（ステップ6）：「＋ 睡眠を追加」ボタン
        private readonly Button addButton = new Button();

        // 行の番号に使う文字
        private static readonly string[] CircleNumbers = { "①", "②", "③", "④" };

        // ★追加：入力行（SleepRow）を入れる List
        private readonly List<SleepRow> sleepRows = new List<SleepRow>();

        // ★追加：入力行を縦に並べる入れ物
        private readonly FlowLayoutPanel rowsPanel = new FlowLayoutPanel();

        // タイムラインを描く Panel
        private readonly TimelinePanel timelinePanel = new TimelinePanel();

        // ★追加④：合計睡眠時間を表示する Label
        private readonly Label totalLabel = new Label();

        // ★追加（保存）：保存・読み込みの担当
        private readonly SleepRepository repository =
            new SleepRepository(GetDataFilePath());

        // 保存ボタン
        private readonly Button saveButton = new Button();

        // ★追加（S4）：日付を選ぶ欄
        private readonly DateTimePicker datePicker = new DateTimePicker();

        // ★追加（S4）：今、画面に表示している日
        private DateTime currentDate = DateTime.Today;
        public Form1()
        {
            InitializeComponent();

            Text = "睡眠時間";
            Width = 900;
            Height = 340;

            BuildLayout();

            // ★変更（B）：閉じるときの処理を、専用のメソッドにした
            FormClosing += Form1_FormClosing;

            // ★追加（B）：画面が表示された直後に、読み込みのお知らせがあれば出す
            Shown += (s, e) =>
            {
                if (repository.LoadMessage != null)
                {
                    MessageBox.Show(repository.LoadMessage, "保存ファイルについて",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            // 表示している日（最初は今日）のデータを読み込む
            LoadDay(currentDate);
        }

        // ★追加⑤：画面の部品を作って並べる（コンストラクタから引っ越し）
        private void BuildLayout()
        {
            // ★追加（S4）：日付を選ぶ欄
            datePicker.Format = DateTimePickerFormat.Long;     // 「2026年11月30日」の形
            datePicker.Width = 150;
            datePicker.Location = new Point(12, 13);
            datePicker.Value = currentDate;                    // 最初は今日
            datePicker.ValueChanged += DatePicker_ValueChanged;
            Controls.Add(datePicker);

            // 「＋ 睡眠を追加」ボタン
            addButton.Text = "＋ 睡眠を追加";
            addButton.AutoSize = true;
            addButton.Location = new Point(175, 12);           // ★変更（S4）12 → 175（日付の右へ）
            addButton.Click += (s, e) =>
            {
                // ★変更（保存）：1行目は夜の睡眠、2行目からは昼寝の時刻で作る
                if (sleepRows.Count == 0)
                {
                    AddSleepRow(new TimeSpan(23, 30, 0), new TimeSpan(6, 30, 0));
                }
                else
                {
                    AddSleepRow(new TimeSpan(13, 0, 0), new TimeSpan(14, 0, 0));
                }
            };
            Controls.Add(addButton);

            // ★追加（保存）：保存ボタン
            saveButton.Text = "保存";
            saveButton.AutoSize = true;
            saveButton.Location = new Point(295, 12);          // ★変更（S4）130 → 295
            saveButton.Click += (s, e) => SaveDay();
            Controls.Add(saveButton);

            // 入力行を縦に並べる入れ物
            rowsPanel.Location = new Point(12, 45);
            rowsPanel.Size = new Size(860, 125);
            rowsPanel.FlowDirection = FlowDirection.TopDown;
            rowsPanel.WrapContents = false;
            Controls.Add(rowsPanel);

            // タイムライン
            timelinePanel.Location = new Point(12, 180);
            timelinePanel.Size = new Size(860, 75);        // ★変更④ 100 → 75（合計を外に出したため）
            timelinePanel.BackColor = Color.White;
            timelinePanel.Paint += TimelinePanel_Paint;
            Controls.Add(timelinePanel);

            // ★追加④：合計睡眠時間の Label（太字・少し大きめ）
            totalLabel.Location = new Point(12, 265);
            totalLabel.AutoSize = true;
            totalLabel.Font = new Font(Font.FontFamily, 11, FontStyle.Bold);
            Controls.Add(totalLabel);
        }
        // 入力行を1つ追加する
        private void AddSleepRow(TimeSpan start, TimeSpan end)
        {
            // ★追加（ステップ6）：最大数に達していたら追加しない
            if (sleepRows.Count >= MaxSleepCount)
            {
                MessageBox.Show("睡眠は最大" + MaxSleepCount + "回までです。");
                return;   // ここでメソッドを終了（下の処理は行わない）
            }

            SleepRow row = new SleepRow(start, end, RefreshAll,        // 時刻が変わったら RefreshAll を呼んでもらう
                RemoveSleepRow);   // ★変更（ステップ6）：削除ボタンが押されたら RemoveSleepRow を呼んでもらう

            sleepRows.Add(row);                  // List に追加
            rowsPanel.Controls.Add(row.Panel);   // 画面に追加

            RefreshAll();
        }
        // ★追加（ステップ6）：入力行を1つ削除する
        private void RemoveSleepRow(SleepRow row)
        {
            sleepRows.Remove(row);                  // List から外す
            rowsPanel.Controls.Remove(row.Panel);   // 画面から外す
            row.Panel.Dispose();                    // 使わなくなった部品を片付ける

            RefreshAll();                           // 番号の振り直し・再描画
        }

        // ★追加：入力行の List → 睡眠データの List に変換する
        private List<SleepRecord> GetRecords()
        {
            return sleepRows
                .Select(row => row.ToRecord(currentDate))   // ★変更（C）：表示している日を渡す
                .ToList();
        }
        // ★追加（C）：前の日に寝始めた睡眠（この日の朝まで続いている分を表示するため）
        private List<SleepRecord> GetPreviousDayRecords()
        {
            return repository.GetStartedOn(currentDate.AddDays(-1));
        }
        // ★追加（保存）：指定した日のデータを読み込んで、行を作り直す
        private void LoadDay(DateTime date)
        {
            ClearRows();                                   // 今の行を全部消す
            // ★変更（C）：その日に寝始めた睡眠を読み込む
            List<SleepRecord> records = repository.GetStartedOn(date);

            foreach (SleepRecord r in records)
            {
                // ★変更（C）：日付つきの時刻から、時刻部分だけを入力欄に入れる
                AddSleepRow(r.Start.TimeOfDay, r.End.TimeOfDay);
            }
            RefreshAll();                                  // データが0件のときも表示を更新する
        }

        // ★変更（S4）：表示している日のデータを保存する
        // 表示している日のデータを保存する（保存ボタン）
        private void SaveDay()
        {
            if (TrySave())   // ★変更（B）：成功したときだけ「保存しました」
            {
                MessageBox.Show(currentDate.ToString("M月d日") + "の分を保存しました。");
            }
        }

        // ★追加（B）：保存を試みる。成功なら true、失敗ならメッセージを出して false
        private bool TrySave()
        {
            try
            {
                repository.Save(currentDate, GetRecords());
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("保存できませんでした。\n\n" + ex.Message, "保存エラー",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }
        // ★追加（S4）：日付の欄が変わったとき
        private void DatePicker_ValueChanged(object? sender, EventArgs e)
        {
            DateTime newDate = datePicker.Value.Date;   // .Date で時刻部分を 0:00 にそろえる

            if (newDate == currentDate)
            {
                return;                                 // 同じ日なら何もしない
            }
            // ★変更（B）：① 今の日を自動保存。失敗したら、切り替えを取りやめる
            if (!TrySave())
            {
                datePicker.Value = currentDate;   // 日付の欄を元に戻す（入力を失わないため）
                return;
            }
            currentDate = newDate;                      // ② 表示する日を変える
            LoadDay(currentDate);                       // ③ 新しい日を読み込む
        }
        // ★追加（B）：アプリを閉じるとき
        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (TrySave())
            {
                return;   // 保存できた → そのまま閉じる
            }

            // 保存できなかった → 閉じてよいか確認する
            DialogResult answer = MessageBox.Show(
                "保存できませんでした。保存せずに閉じますか？",
                "確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer == DialogResult.No)
            {
                e.Cancel = true;   // 閉じるのを取りやめる
            }
        }
        // ★追加（保存）：行を全部消す
        private void ClearRows()
        {
            // ToList() でコピーを作ってから回す
            foreach (SleepRow row in sleepRows.ToList())
            {
                RemoveSleepRow(row);
            }
        }

        // ★追加（段階2）：OneDrive の「アプリ」フォルダの中に作る、このアプリのフォルダ名
        //   段階3で登録するアプリ名と合わせる。段階4で実際の名前を確認し、違っていたらここを直す
        private const string AppFolderName = "健康管理";

        // ★変更（段階2）：保存ファイルの場所
        //   OneDrive があれば   … OneDrive\アプリ\健康管理\sleep-data.json
        //   OneDrive がなければ … ドキュメント\健康管理\sleep-data.json（今までどおり）
        private static string GetDataFilePath()
        {
            string folder = GetDataFolder();
            Directory.CreateDirectory(folder);   // フォルダがなければ作る（あれば何もしない）

            string newPath = Path.Combine(folder, "sleep-data.json");

            // 前の保存場所（ドキュメント\健康管理）
            string oldPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "健康管理",
                "sleep-data.json");

            // 新しい場所にまだファイルがなく、前の場所にあれば、コピーする（1回だけ）
            // 前の場所のファイルは、安全のため消さずに残す
            if (!File.Exists(newPath) && File.Exists(oldPath) && oldPath != newPath)
            {
                try
                {
                    File.Copy(oldPath, newPath);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // コピーできなくても、アプリは止めない
                    // （前の場所のファイルはそのまま残っているので、データは失われない）
                }
            }

            return newPath;
        }

        // ★追加（段階2）：保存するフォルダを決める
        private static string GetDataFolder()
        {
            // OneDrive のフォルダの場所を、Windows の「環境変数」から調べる
            //   OneDriveConsumer … 個人用の Microsoft アカウントの OneDrive
            //   OneDrive         … 上が見つからないときの予備
            string? oneDrive =
                Environment.GetEnvironmentVariable("OneDriveConsumer")
                ?? Environment.GetEnvironmentVariable("OneDrive");

            // OneDrive が見つからない → 今までどおり「ドキュメント\健康管理」
            if (string.IsNullOrEmpty(oneDrive) || !Directory.Exists(oneDrive))
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "健康管理");
            }

            // アプリ専用フォルダが入る親フォルダ
            //   すでに「Apps」があればそれを使い、なければ「アプリ」を使う
            string appsFolder = Path.Combine(oneDrive, "Apps");

            if (!Directory.Exists(appsFolder))
            {
                appsFolder = Path.Combine(oneDrive, "アプリ");
            }

            return Path.Combine(appsFolder, AppFolderName);
        }
        // ★追加：番号・各行の時間・タイムラインをまとめて更新する
        private void RefreshAll()
        {
            List<SleepRecord> records = GetRecords();

            for (int i = 0; i < sleepRows.Count; i++)
            {
                sleepRows[i].UpdateDisplay(
                    CircleNumbers[i],    // ①、②…
                    Color.Blue,          // 文字の色
                    records[i].Hours);   // その行の睡眠時間
            }
            // ★変更（A）：この日の睡眠と、前の日の夜からの続きを、1つのリストにまとめる
            List<SleepRecord> allRecords = records
                .Concat(GetPreviousDayRecords())
                .ToList();

            // 単純な足し算（重なりを二重に数える）
            double simpleSum = allRecords.Sum(r => r.HoursOn(currentDate));

            // ★変更（A）：重なりを1回だけ数えた合計
            double total = SleepRecord.TotalHoursOn(allRecords, currentDate);

            // 2つの差が、重なっていた時間
            double overlap = simpleSum - total;

            totalLabel.Text =
                "この日（0時～24時）の睡眠：" + total.ToString("0.00") + "時間" +
                "（" + FormatHoursMinutes(total) + "）";

            // ★追加（A）：重なりがあれば、文字を赤くして知らせる
            if (overlap > 0.001)
            {
                totalLabel.Text += "　※重なり " + FormatHoursMinutes(overlap) + " は1回だけ数えています";
                totalLabel.ForeColor = Color.Red;
            }
            else
            {
                totalLabel.ForeColor = Color.Black;
            }
            // 4行あれば追加ボタンを押せなくする
            addButton.Enabled = sleepRows.Count < MaxSleepCount;

            timelinePanel.Invalidate();   // タイムラインを描き直す
        }
        // 画面を描画する
        private void TimelinePanel_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int startX = 20;                             // ★変更 50 → 20
            int width = timelinePanel.Width - 40;        // ★変更 720 → Panel の幅から計算

            g.DrawLine(Pens.Black, startX, 40, startX + width, 40);   // ★変更 100 → 40

            // ★変更③：1時間ごとに目盛り（6時間ごとは長い線と数字）
            for (int hour = 0; hour <= 24; hour++)          // += 6 → ++（1時間ずつ）
            {
                int x = startX + width * hour / 24;

                if (hour % 6 == 0)
                {
                    // 0・6・12・18・24時：今までどおり長い線と数字
                    g.DrawLine(Pens.Gray, x, 30, x, 60);
                    g.DrawString(hour.ToString(), Font, Brushes.Black, x - 5, 10);
                }
                else
                {
                    // それ以外：横線の上に、短い薄い線
                    g.DrawLine(Pens.LightGray, x, 34, x, 40);
                }
            }

            // ★追加（C）：前の日の夜からの続きを、薄い色で描く
            foreach (SleepRecord r in GetPreviousDayRecords())
            {
                DrawRecord(g, startX, width, r, Brushes.LightSteelBlue);
            }

            // この日に寝始めた睡眠を、青で描く
            foreach (SleepRecord r in GetRecords())
            {
                DrawRecord(g, startX, width, r, Brushes.Blue);   // ★変更（C）：色を渡す
            }
        }   // Form1_Paint の終わり

        // 睡眠時間を青く描画する
        // ★変更（C）：色を受け取る。この日にかかる部分だけを描く
        private void DrawRecord(Graphics g, int startX, int width, SleepRecord record, Brush brush)
        {
            foreach (var seg in record.GetSegmentsOn(currentDate))
            {
                float x = startX + width * (float)seg.From / 24f;
                float w = width * (float)(seg.To - seg.From) / 24f;

                g.FillRectangle(brush, x, 40, w, 25);
            }
        }
        // ★追加④：9.25時間 → "9時間15分"
        private static string FormatHoursMinutes(double hours)
        {
            int totalMinutes = (int)Math.Round(hours * 60);   // 時間 → 分（四捨五入）
            return (totalMinutes / 60) + "時間" + (totalMinutes % 60) + "分";
        }
    }
}
