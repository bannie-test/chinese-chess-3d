using DanGian.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<DanGian.Web.Components.App>("#app");
var host = builder.Build();
Platform.Init(host.Services);
await host.RunAsync();
