using BlazorFrontend.Services;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor(options =>
{
    options.DetailedErrors = true;
    options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(5);
    options.JSInteropDefaultCallTimeout = TimeSpan.FromMinutes(1);
    options.MaxBufferedUnacknowledgedRenderBatches = 10;
});

builder.Services.AddHttpClient("ChatAPI", client =>
{
    client.BaseAddress = new Uri("http://localhost:5000/");
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "BlazorFrontend");
});

builder.Services.AddScoped<HttpClient>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return factory.CreateClient("ChatAPI");
});

builder.Services.AddScoped(sp =>
{
    var baseUri = new Uri("http://localhost:5000/");

    return new HubConnectionBuilder()
        .WithUrl(new Uri(baseUri, "chatHub"), options =>
        {
            options.AccessTokenProvider = async () =>
            {
                try
                {
                    var jsRuntime = sp.GetRequiredService<IJSRuntime>();
                    return await jsRuntime.InvokeAsync<string>("localStorageInterop.getItem", "authToken") ?? string.Empty;
                }
                catch
                {
                    return string.Empty;
                }
            };

            options.HttpMessageHandlerFactory = handler =>
            {
                if (handler is HttpClientHandler clientHandler)
                {
                    clientHandler.ServerCertificateCustomValidationCallback =
                        (message, cert, chain, errors) => true;
                }
                return handler;
            };
        })
        .WithAutomaticReconnect(new[] {
            TimeSpan.Zero,
            TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(10)
        })
        .Build();
});

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IContactService, ContactService>();

builder.Services.AddScoped<IUserProfileService, UserProfileService>();

builder.Services.AddScoped<SignalRChatService>();

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseStaticFiles();
app.UseRouting();

app.MapBlazorHub(options =>
{
    options.WebSockets.CloseTimeout = TimeSpan.FromSeconds(10);
    options.LongPolling.PollTimeout = TimeSpan.FromSeconds(30);
});

app.MapFallbackToPage("/_Host");

app.Run();