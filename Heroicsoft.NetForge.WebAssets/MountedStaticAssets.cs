using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace Heroicsoft.NetForge.WebAssets;

/// <summary>
/// Serves host static files under a mounted Blazor app's base path. The app sets
/// <c>&lt;base href&gt;</c> to that path, so the browser requests framework files and some
/// <c>_content</c> imports there instead of at the site root.
/// </summary>
public static class MountedStaticAssets
{
    private static readonly FileExtensionContentTypeProvider contentTypes = new();

    /// <summary>
    /// Maps <c>_framework/{**path}</c> on <paramref name="endpoints"/> to the host web root.
    /// Call it on the mount group, before the Razor components, so a missing
    /// <c>blazor.web.js</c> still answers with the problem response that names the Web SDK requirement.
    /// </summary>
    /// <param name="endpoints">The mount group, or another route builder whose prefix is the app base path.</param>
    /// <returns>The same route builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoints"/> is <see langword="null"/>.</exception>
    public static IEndpointRouteBuilder MapBlazorFrameworkFiles(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapGet("_framework/{**path}", (string? path, IWebHostEnvironment environment) =>
            ServeWebRootFile(environment, "_framework", path, missingBlazorScript: true))
            .ExcludeFromDescription();
        return endpoints;
    }

    /// <summary>
    /// Maps <c>_content/{**path}</c> on <paramref name="endpoints"/> to the host web root.
    /// Needed when a mounted document resolves a <c>./_content/...</c> import against its base href.
    /// </summary>
    /// <param name="endpoints">The mount group, or another route builder whose prefix is the app base path.</param>
    /// <returns>The same route builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoints"/> is <see langword="null"/>.</exception>
    public static IEndpointRouteBuilder MapMountedContentFiles(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapGet("_content/{**path}", (string? path, IWebHostEnvironment environment) =>
            ServeWebRootFile(environment, "_content", path, missingBlazorScript: false))
            .ExcludeFromDescription();
        return endpoints;
    }

    private static IResult ServeWebRootFile(
        IWebHostEnvironment environment,
        string folder,
        string? path,
        bool missingBlazorScript)
    {
        if (!TryNormalize(path, out string relative))
        {
            return Results.NotFound();
        }

        IFileInfo file = environment.WebRootFileProvider.GetFileInfo(folder + "/" + relative);
        if (!file.Exists)
        {
            return missingBlazorScript && string.Equals(relative, "blazor.web.js", StringComparison.OrdinalIgnoreCase)
                ? Results.Problem(
                    "blazor.web.js was not found in the web root. The host needs the ASP.NET Core Web SDK, " +
                    "and static web assets to be enabled outside Development (they are copied into wwwroot on publish).",
                    statusCode: StatusCodes.Status404NotFound)
                : Results.NotFound();
        }

        string contentType = contentTypes.TryGetContentType(relative, out string? mappedType)
            ? mappedType
            : "application/octet-stream";

        return file.PhysicalPath is { } physicalPath
            ? Results.File(physicalPath, contentType)
            : Results.Stream(file.CreateReadStream(), contentType, lastModified: file.LastModified);
    }

    private static bool TryNormalize(string? path, out string relative)
    {
        relative = (path ?? string.Empty).Replace('\\', '/').Trim('/');
        return relative.Length > 0
            && relative.IndexOf('\0') < 0
            && !relative.Contains("..", StringComparison.Ordinal)
            && !Path.IsPathRooted(relative)
            && relative.IndexOf(':') < 0;
    }
}
