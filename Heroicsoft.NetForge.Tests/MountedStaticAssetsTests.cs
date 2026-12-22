using System.Net;
using Heroicsoft.NetForge.WebAssets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Heroicsoft.NetForge.Tests;

public sealed class MountedStaticAssetsTests
{
    [Fact]
    public async Task Framework_files_are_served_under_the_mount_path()
    {
        string webRoot = Path.Combine(Path.GetTempPath(), "nf-mounted-" + Guid.NewGuid().ToString("N"));
        string framework = Path.Combine(webRoot, "_framework");
        Directory.CreateDirectory(framework);
        await File.WriteAllTextAsync(Path.Combine(framework, "blazor.web.js"), "console.log('boot');");
        await File.WriteAllTextAsync(Path.Combine(framework, "hot.reload.lib.module.js"), "export {};");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        var app = builder.Build();
        app.MapGroup("/identity").MapBlazorFrameworkFiles();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        try
        {
            var script = await client.GetAsync("/identity/_framework/blazor.web.js");
            Assert.Equal(HttpStatusCode.OK, script.StatusCode);
            Assert.Equal("text/javascript", script.Content.Headers.ContentType?.MediaType);
            Assert.Equal("console.log('boot');", await script.Content.ReadAsStringAsync());

            var initializer = await client.GetAsync("/identity/_framework/hot.reload.lib.module.js");
            Assert.Equal(HttpStatusCode.OK, initializer.StatusCode);
            Assert.Equal("text/javascript", initializer.Content.Headers.ContentType?.MediaType);

            var escaped = await client.GetAsync("/identity/_framework/../secret.js");
            Assert.Equal(HttpStatusCode.NotFound, escaped.StatusCode);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Missing_blazor_script_explains_the_web_sdk_requirement()
    {
        string webRoot = Path.Combine(Path.GetTempPath(), "nf-mounted-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(webRoot);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        var app = builder.Build();
        app.MapGroup("/logvue").MapBlazorFrameworkFiles();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        try
        {
            var missing = await client.GetAsync("/logvue/_framework/blazor.web.js");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            string body = await missing.Content.ReadAsStringAsync();
            Assert.Contains("ASP.NET Core Web SDK", body, StringComparison.Ordinal);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Content_files_are_served_under_the_mount_path()
    {
        string webRoot = Path.Combine(Path.GetTempPath(), "nf-mounted-" + Guid.NewGuid().ToString("N"));
        string content = Path.Combine(webRoot, "_content", "Forumz");
        Directory.CreateDirectory(content);
        await File.WriteAllTextAsync(Path.Combine(content, "forumz.js"), "export {};");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        var app = builder.Build();
        app.MapGroup("/forums").MapMountedContentFiles();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        try
        {
            var script = await client.GetAsync("/forums/_content/Forumz/forumz.js");
            Assert.Equal(HttpStatusCode.OK, script.StatusCode);
            Assert.Equal("text/javascript", script.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
            Directory.Delete(webRoot, recursive: true);
        }
    }
}
