using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using HealthWeb;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Microsoft アカウントでのログイン
builder.Services.AddMsalAuthentication(options =>
{
    // appsettings.json の "AzureAd" の設定（ClientId、Authority）を読み込む
    builder.Configuration.Bind("AzureAd", options.ProviderOptions.Authentication);

    // ★追加（段階4）：ログインのときに、OneDrive のアプリ専用フォルダの権限ももらう
    options.ProviderOptions.DefaultAccessTokenScopes.Add(OneDriveSleepRepository.Scope);

    // ★追加（段階4）：ログイン画面を「別ウィンドウ」ではなく「同じ画面の移動」で開く
    //   （iPhone の Safari では、別ウィンドウがブロックされやすいため）
    options.ProviderOptions.LoginMode = "redirect";
});

// ★追加（段階4）：OneDrive の保存担当を、各ページで使えるように登録する
builder.Services.AddScoped<OneDriveSleepRepository>();

// ★追加（服薬・段階2）：服薬データの保存担当も登録する
builder.Services.AddScoped<OneDriveMedicationRepository>();

// ★追加（運動・段階1）：運動データの保存担当も登録する
builder.Services.AddScoped<OneDriveExerciseRepository>();

await builder.Build().RunAsync();