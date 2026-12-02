using System;
using System.Drawing;
using System.Windows.Forms;
using 试睡.Core;   // ★追加（段階1）：SleepRecord を使うため

namespace 试睡2
{
    // =========================================================
    // 入力画面の「1行分」の部品
    // 睡眠①  就寝 [23:30] ～ 起床 [06:30]  7.00時間  [削除]
    // =========================================================
    public class SleepRow
    {
        // この行の部品をまとめて入れる、横長の入れ物
        // （Form1 には、この Panel を置く）
        public FlowLayoutPanel Panel { get; } = new FlowLayoutPanel();

        // 1行の中の部品
        private readonly Label nameLabel = new Label();          // 「睡眠①」
        private readonly DateTimePicker startPicker;             // 就寝時刻
        private readonly DateTimePicker endPicker;               // 起床時刻
        private readonly Label hoursLabel = new Label();         // 「7.00時間」
        private readonly Button deleteButton = new Button();     // 削除ボタン

        // コンストラクタ（new SleepRow(...) したときに動く）
        //   start     … 最初に表示する就寝時刻
        //   end       … 最初に表示する起床時刻
        //   onChanged … 時刻が変わったときに呼んでほしい処理
        //   onDelete  … 削除ボタンが押されたときに呼んでほしい処理
        public SleepRow(
            TimeSpan start,
            TimeSpan end,
            Action onChanged,
            Action<SleepRow> onDelete)
        {
            // 行全体の入れ物の設定
            Panel.AutoSize = true;           // 中身に合わせて大きさを自動調整
            Panel.WrapContents = false;      // 折り返さず横一列に並べる
            Panel.Margin = new Padding(0, 0, 0, 4);

            // 「睡眠①」ラベル
            nameLabel.AutoSize = false;
            nameLabel.Width = 70;
            nameLabel.Height = 23;
            nameLabel.TextAlign = ContentAlignment.MiddleLeft;
            nameLabel.Font = new Font(nameLabel.Font, FontStyle.Bold);

            // 時刻の入力欄を2つ作る
            startPicker = CreateTimePicker(start);
            endPicker = CreateTimePicker(end);

            // 「7.00時間」ラベル
            hoursLabel.AutoSize = false;
            hoursLabel.Width = 90;
            hoursLabel.Height = 23;
            hoursLabel.TextAlign = ContentAlignment.MiddleRight;

            // 削除ボタン
            deleteButton.Text = "削除";
            deleteButton.Width = 60;

            // イベント登録
            // 時刻が変わったら → onChanged を呼ぶ
            startPicker.ValueChanged += (s, e) => onChanged();
            endPicker.ValueChanged += (s, e) => onChanged();
            // 削除ボタンが押されたら → onDelete に「自分（this）」を渡して呼ぶ
            deleteButton.Click += (s, e) => onDelete(this);

            // 左から順に並べる
            Panel.Controls.Add(nameLabel);
            Panel.Controls.Add(CreateTextLabel("就寝"));
            Panel.Controls.Add(startPicker);
            Panel.Controls.Add(CreateTextLabel("～  起床"));
            Panel.Controls.Add(endPicker);
            Panel.Controls.Add(hoursLabel);
            Panel.Controls.Add(deleteButton);
        }
        // ★変更（C）：入力内容を「データ（SleepRecord）」に変換する
        //   day … この行が属する日（その日に寝始めた睡眠として扱う）
        public SleepRecord ToRecord(DateTime day)
        {
            DateTime s = startPicker.Value;
            DateTime e = endPicker.Value;

            return SleepRecord.FromTimes(
                day,
                new TimeSpan(s.Hour, s.Minute, 0),
                new TimeSpan(e.Hour, e.Minute, 0));
        }
        // 番号・色・睡眠時間の表示を更新する
        public void UpdateDisplay(string number, Color color, double hours)
        {
            nameLabel.Text = "睡眠" + number;
            nameLabel.ForeColor = color;
            hoursLabel.Text = hours.ToString("0.00") + "時間";
        }

        // 時刻入力欄（HH:mm、▲▼で操作）を1つ作る
        private static DateTimePicker CreateTimePicker(TimeSpan time)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                Width = 80,
                Value = DateTime.Today.Add(time)
            };
        }

        // 「就寝」などの文字ラベルを1つ作る
        private static Label CreateTextLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(6, 6, 3, 0)
            };
        }
    }
}