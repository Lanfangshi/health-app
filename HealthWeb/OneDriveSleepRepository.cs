using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using 试睡.Core;

namespace HealthWeb
{
    // =========================================================
    // OneDrive への保存・読み込み担当（Web版専用）
    // ・データの扱いは SleepStore（试睡.Core）に任せる ← PC版と同じ
    // ・ここでは「OneDrive とどうやり取りするか」だけを扱う
    // =========================================================
    public class OneDriveSleepRepository
    {
        // OneDrive のアプリ専用フォルダを読み書きする権限
        public const string Scope = "https://graph.microsoft.com/Files.ReadWrite.AppFolder";

        // アプリ専用フォルダの場所（Microsoft Graph のアドレス）
        private const string AppFolderUrl = "https://graph.microsoft.com/v1.0/me/drive/special/approot";

        // 保存するファイルの名前（PC版と同じ）
        private const string FileName = "sleep-data.json";

        private readonly IAccessTokenProvider tokenProvider;
        private readonly NavigationManager navigation;
        private readonly HttpClient http = new HttpClient();

        // 全部の睡眠（読み込むまでは null）
        private SleepStore? store;

        // アプリ専用フォルダの名前と、OneDrive で開くためのアドレス（確認用）
        public string FolderName { get; private set; } = "";
        public string FolderUrl { get; private set; } = "";

        // 読み込みが済んでいるか
        public bool IsLoaded
        {
            get { return store != null; }
        }

        public OneDriveSleepRepository(IAccessTokenProvider tokenProvider, NavigationManager navigation)
        {
            this.tokenProvider = tokenProvider;
            this.navigation = navigation;
        }

        // -----------------------------------------------------
        // OneDrive から読み込む
        // -----------------------------------------------------
        public async Task LoadAsync()
        {
            // ① アプリ専用フォルダの情報を聞く（まだなければ OneDrive が作る）
            using (HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Get, AppFolderUrl))
            using (HttpResponseMessage response = await http.SendAsync(request))
            {
                response.EnsureSuccessStatusCode();

                string text = await response.Content.ReadAsStringAsync();

                using (JsonDocument folder = JsonDocument.Parse(text))
                {
                    FolderName = folder.RootElement.GetProperty("name").GetString() ?? "";
                    FolderUrl = folder.RootElement.GetProperty("webUrl").GetString() ?? "";
                }
            }

            // ② ファイルの中身を読む
            store = await DownloadStoreAsync();   // ★変更（段階5）：メソッドに分けた
        }

        // -----------------------------------------------------
        // ★追加（段階5）：sleep-data.json をダウンロードして、SleepStore にする
        //   （LoadAsync の後半から引っ越し。SaveAsync でも使う）
        // -----------------------------------------------------
        private async Task<SleepStore> DownloadStoreAsync()
        {
            string downloadUrl;

            // ファイルの情報を聞く（ダウンロード用のアドレスが入っている）
            using (HttpRequestMessage request =
                   await CreateRequestAsync(HttpMethod.Get, AppFolderUrl + ":/" + FileName))
            using (HttpResponseMessage response = await http.SendAsync(request))
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return new SleepStore();   // ファイルがまだない → 空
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

            // ダウンロード用のアドレスから中身を読む（通行証は付けない）
            string json = await http.GetStringAsync(downloadUrl);

            return SleepStore.FromJson(json);
        }

        // 指定した日に寝始めた睡眠を取り出す
        public List<SleepRecord> GetStartedOn(DateTime day)
        {
            if (store == null)
            {
                return new List<SleepRecord>();
            }

            return store.GetStartedOn(day);
        }

        // -----------------------------------------------------
        // 指定した日に寝始めた睡眠を入れ替えて、OneDrive に保存する
        // -----------------------------------------------------
        public async Task SaveAsync(DateTime day, List<SleepRecord> records)
        {
            // ★変更（段階5）：保存の直前に、OneDrive から最新の内容を読み直す
            //   （PC版など、他の端末で保存した日を消さないため）
            store = await DownloadStoreAsync();

            store.Replace(day, records);   // 表示している日の分だけ入れ替える

            string url = AppFolderUrl + ":/" + FileName + ":/content";

            using (HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Put, url))
            {
                request.Content = new StringContent(store.ToJson(), Encoding.UTF8, "application/json");

                using (HttpResponseMessage response = await http.SendAsync(request))
                {
                    response.EnsureSuccessStatusCode();
                }
            }
        }

        // 通行証（アクセストークン）を付けた「頼みごと」を作る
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