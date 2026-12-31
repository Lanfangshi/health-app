using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using 试睡.Core;

namespace HealthWeb
{
    // =========================================================
    // ★新規（運動・段階1）：運動データの OneDrive 保存・読み込み担当（Web版専用）
    // ・OneDriveMedicationRepository と同じ作り
    // ・睡眠・服薬とは別のファイルなので、既存の記録には触らない
    // =========================================================
    public class OneDriveExerciseRepository
    {
        // 権限とフォルダは睡眠と同じ（ログインのときにもらった権限をそのまま使う）
        private const string Scope = OneDriveSleepRepository.Scope;
        private const string AppFolderUrl = "https://graph.microsoft.com/v1.0/me/drive/special/approot";

        // 保存するファイルの名前
        private const string FileName = "exercise-data.json";

        private readonly IAccessTokenProvider tokenProvider;
        private readonly NavigationManager navigation;
        private readonly HttpClient http = new HttpClient();

        // 保存を1つずつ順番に行うための「整理券」
        // （続けてタップしても、前の保存が終わってから次の保存を始める）
        private readonly SemaphoreSlim saveLock = new SemaphoreSlim(1, 1);

        // 全部の運動（読み込むまでは null）
        private ExerciseStore? store;

        public OneDriveExerciseRepository(IAccessTokenProvider tokenProvider, NavigationManager navigation)
        {
            this.tokenProvider = tokenProvider;
            this.navigation = navigation;
        }

        // 読み込みが済んでいるか
        public bool IsLoaded
        {
            get { return store != null; }
        }

        // 画面から運動を扱うための入り口（読み込む前に使うとエラー）
        public ExerciseStore Store
        {
            get { return store ?? throw new InvalidOperationException("まだ読み込んでいません。"); }
        }

        // -----------------------------------------------------
        // OneDrive から読み込む
        // （この端末に、まだ保存できていない記録があれば、消さずに合わせる）
        // -----------------------------------------------------
        public async Task LoadAsync()
        {
            ExerciseStore latest = await DownloadStoreAsync();

            if (store != null)
            {
                latest.MergeFrom(store);
            }

            store = latest;
        }

        // -----------------------------------------------------
        // 保存する（OneDrive の最新の内容と合わせてから書き込む）
        // -----------------------------------------------------
        public async Task SaveAsync()
        {
            // 整理券を取る（前の保存が終わるまで、ここで待つ）
            await saveLock.WaitAsync();

            try
            {
                // ① OneDrive の最新の内容を読む（PCなど、他の端末で記録した分）
                ExerciseStore latest = await DownloadStoreAsync();

                // ② この端末の内容と合わせる（同じ記録は、新しく書き換えたほうを残す）
                Store.MergeFrom(latest);

                // ③ 合わせた内容を書き込む
                string url = AppFolderUrl + ":/" + FileName + ":/content";

                using (HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Put, url))
                {
                    request.Content = new StringContent(Store.ToJson(), Encoding.UTF8, "application/json");

                    using (HttpResponseMessage response = await http.SendAsync(request))
                    {
                        response.EnsureSuccessStatusCode();
                    }
                }
            }
            finally
            {
                // 整理券を返す（エラーのときも必ず返す）
                saveLock.Release();
            }
        }

        // -----------------------------------------------------
        // exercise-data.json をダウンロードして、ExerciseStore にする
        // （OneDriveSleepRepository.DownloadStoreAsync と同じ流れ）
        // -----------------------------------------------------
        private async Task<ExerciseStore> DownloadStoreAsync()
        {
            string downloadUrl;

            using (HttpRequestMessage request =
                   await CreateRequestAsync(HttpMethod.Get, AppFolderUrl + ":/" + FileName))
            using (HttpResponseMessage response = await http.SendAsync(request))
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return new ExerciseStore();   // ファイルがまだない → 空
                }

                response.EnsureSuccessStatusCode();

                string text = await response.Content.ReadAsStringAsync();

                using (JsonDocument item = JsonDocument.Parse(text))
                {
                    downloadUrl =
                        item.RootElement.GetProperty("@microsoft.graph.downloadUrl").GetString()
                        ?? throw new InvalidOperationException("ダウンロード用のアドレスを取得できませんでした。");
                }
            }

            string json = await http.GetStringAsync(downloadUrl);

            return ExerciseStore.FromJson(json);
        }

        // 通行証（アクセストークン）を付けた「頼みごと」を作る（睡眠と同じ）
        private async Task<HttpRequestMessage> CreateRequestAsync(HttpMethod method, string url)
        {
            AccessTokenResult result = await tokenProvider.RequestAccessToken(
                new AccessTokenRequestOptions { Scopes = new[] { Scope } });

            if (!result.TryGetToken(out AccessToken? token))
            {
                throw new AccessTokenNotAvailableException(navigation, result, new[] { Scope });
            }

            var request = new HttpRequestMessage(method, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
            return request;
        }
    }
}
