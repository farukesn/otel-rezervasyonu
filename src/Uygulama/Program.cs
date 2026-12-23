using Altyapi;
using Cekirdek;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Uygulama;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
{
    ValidateScopes = true,
    ValidateOnBuild = true,
}));

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(o => o.SingleLine = true);

builder.Services.Configure<DepoAyarlari>(builder.Configuration.GetSection("Depo"));
builder.Services.Configure<OtelAyarlari>(builder.Configuration.GetSection("Otel"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(typeof(IDepo<>), typeof(JsonDepo<>));
builder.Services.AddSingleton<TarihDenetleyicisi>();
builder.Services.AddSingleton<OdaServisi>();
builder.Services.AddSingleton<MisafirServisi>();
builder.Services.AddSingleton<RezervasyonServisi>();
builder.Services.AddSingleton<OrnekVeriYukleyici>();
builder.Services.AddSingleton<Menu>();

using var host = builder.Build();

using var iptal = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    iptal.Cancel();
};

await host.Services.GetRequiredService<OrnekVeriYukleyici>().BosIseYukleAsync(iptal.Token);
await host.Services.GetRequiredService<Menu>().CalistirAsync(iptal.Token);
