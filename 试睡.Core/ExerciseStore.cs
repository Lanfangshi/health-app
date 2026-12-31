using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace 试睡.Core
{
    // =========================================================
    // ★新規（運動・段階1）：全部の運動を持ち、出し入れと JSON への変換を行う
    // ・SleepStore / MedicationStore と同じく、ファイルにもネットにも触らない
    // =========================================================
    public class ExerciseStore
    {
        private List<ExerciseSession> sessions = new List<ExerciseSession>();

        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions { WriteIndented = true };

        // 指定した日に始めた運動（開始の順）
        public List<ExerciseSession> GetStartedOn(DateTime day)
        {
            return sessions
                .Where(s => !s.IsDeleted && s.Start.Date == day.Date)
                .OrderBy(s => s.Start)
                .ToList();
        }

        // 指定した日（0:00～24:00）に少しでもかかる運動（タイムライン用）
        public List<ExerciseSession> GetOverlapping(DateTime day)
        {
            return sessions
                .Where(s => !s.IsDeleted && s.GetSegmentsOn(day).Count > 0)
                .OrderBy(s => s.Start)
                .ToList();
        }

        // 運動中の記録（なければ null）
        public ExerciseSession? GetRunning()
        {
            return sessions
                .Where(s => !s.IsDeleted && s.IsRunning)
                .OrderByDescending(s => s.Start)
                .FirstOrDefault();
        }

        // 追加（同じ Id があれば入れ替え）
        public void Save(ExerciseSession session)
        {
            session.UpdatedAt = DateTime.Now;
            sessions.RemoveAll(s => s.Id == session.Id);
            sessions.Add(session);
        }

        // 削除（印を付けるだけ）
        public void Delete(ExerciseSession session)
        {
            session.IsDeleted = true;
            Save(session);
        }

        // 2つの内容を合わせる（同じ Id は UpdatedAt が新しいほうを残す。服薬と同じ）
        public void MergeFrom(ExerciseStore other)
        {
            sessions = sessions.Concat(other.sessions)
                .GroupBy(s => s.Id)
                .Select(g => g.OrderByDescending(s => s.UpdatedAt).First())
                .OrderBy(s => s.Start)
                .ToList();
        }

        public string ToJson()
        {
            return JsonSerializer.Serialize(new ExerciseData { Sessions = sessions }, JsonOptions);
        }

        // 壊れていれば JsonException を投げる（受け止めるのは、呼び出した側の仕事）
        public static ExerciseStore FromJson(string json)
        {
            ExerciseData data =
                JsonSerializer.Deserialize<ExerciseData>(json, JsonOptions)
                ?? new ExerciseData();

            return new ExerciseStore { sessions = data.Sessions };
        }

        // ファイルに書く形
        private class ExerciseData
        {
            public int Version { get; set; } = 1;
            public List<ExerciseSession> Sessions { get; set; } = new List<ExerciseSession>();
        }
    }
}
