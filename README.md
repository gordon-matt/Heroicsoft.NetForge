<img src="https://github.com/gordon-matt/Heroicsoft.NetForge/raw/master/_Misc/Logo-Wide.jpg" alt="Logo" width="100%" />

Shared building blocks for the self-hosted MVC and Blazor apps. Authentication, result helpers, and the Hangfire dashboard filter are used by both. The two Blazor component packages share the same component names and services: use `Heroicsoft.NetForge.Components.Bootstrap` for apps built on Bootstrap and Bootswatch, and `Heroicsoft.NetForge.Components` for apps that use the NetForge `nf-` style (light and dark, no Bootstrap).

## Packages

| Package | What it replaces |
| --- | --- |
| `Heroicsoft.NetForge.Abstractions` | `AuthProvider`, `IUserContextService`, `BootswatchThemes`, `AppVersion`, `DatabaseProviders`, setup status, nav models |
| `Heroicsoft.NetForge.Data.MySql` | `MySqlServerVersions` for `Database:ServerVersion`. Blank uses the latest supported MySQL version; `mariadb` uses the latest supported MariaDB version |
| `Heroicsoft.NetForge.Results` | `ResultExtensions` (`To<T>`, `GetDisplayMessage`) |
| `Heroicsoft.NetForge.Authentication` | Identity / Keycloak / None registration, Keycloak back-channel and role mapping, `/auth/login`, setup redirect |
| `Heroicsoft.NetForge.Components` | Shared services (toasts, dialogs, sidebar refresh, paging maths, shell options) plus the `nf-` styled shell, dialogs, toasts, pager, empty states, router, and light/dark toggle. No Bootstrap. |
| `Heroicsoft.NetForge.Components.Bootstrap` | The same set on Bootstrap/Bootswatch, with the Bootswatch theme picker. References Heroicsoft.NetForge.Components. |
| `Heroicsoft.NetForge.Hangfire` | Administrator-only Hangfire dashboard filter |
| `Heroicsoft.NetForge.Drawing` | Resize, crop, rotate, transcode, and difference-hash for thumbnails and other rasters. SkiaSharp, not ImageSharp |
| `Heroicsoft.NetForge.Video` | FFmpeg bootstrap, frame capture, max-size shrink, height downscale, integrity check, and PCM-to-AAC. Xabe.FFmpeg |
| `Heroicsoft.NetForge.WebAssets` | Embeds a library's `wwwroot` and serves it at `/_content/{AssemblyName}/` when the host did not reference that library at compile time. `MapBlazorFrameworkFiles` serves the host `_framework` files under a mounted Blazor app's base path |

## New app

```xml
<!-- Pick one: -->
<PackageReference Include="Heroicsoft.NetForge.Components.Bootstrap" Version="1.0.0" />
<!-- <PackageReference Include="Heroicsoft.NetForge.Components" Version="1.0.0" /> -->
<PackageReference Include="Heroicsoft.NetForge.Authentication" Version="1.0.0" />
<PackageReference Include="Microsoft.AspNetCore.Identity.UI" Version="10.0.12" />
```

**Bootstrap apps:** restore Bootswatch, Bootstrap, and Bootstrap Icons into `wwwroot/lib` (see `templates/libman.json`). The theme picker swaps those stylesheets at runtime; the library does not embed them. Import `Heroicsoft.NetForge.Components.Bootstrap` in `_Imports.razor` and call `AddNetForgeBootstrapComponents(ui => ui.ThemeStorageKey = "myapp.theme")`.

**nf apps:** no `libman` needed. Import `Heroicsoft.NetForge.Components` and call `AddNetForgeComponents(ui => { ui.ThemeStorageKey = "myapp.theme"; ui.AccentColor = "#4f46e5"; ui.AccentColorDark = "#818cf8"; })`. Never import both component namespaces in one app: the shared component names would be ambiguous.

`ThemeStorageKey` is the key for the default area (the public site, an empty name). A named area gets that key plus a lower-case suffix, so `myapp.theme` and `myapp.theme.admin` are remembered separately and every library on the same area follows the same choice. List the areas that should differ. Anything not listed, including the Identity UI, keeps the default area's theme. `ForgeHostPage` reads the route or the first path segment (`/Admin/...`). Set `Area="Admin"` when a screen lives at some other path but should still use that area, which is how LogVue or IdentityNexus can share the back-office theme from `/logs` or `/identity`. The value is a Bootswatch name, or for an nf app `light`, `dark`, or `system`. Null uses the app default.

```csharp
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddNetForgeBootstrapComponents(ui =>
{
    ui.ThemeStorageKey = "myapp.theme";
    ui.Areas["Admin"] = "darkly";
});
builder.Services.Configure<ForgeShellOptions>(shell =>
{
    shell.Brand = "My App";
    shell.SearchUrlFormat = "/?q={0}";
    shell.Sections.Add(new ForgeNavSection
    {
        Items =
        [
            new ForgeNavItem { Title = "Home", Href = "/", Icon = "bi-house", MatchAll = true },
        ],
    });
});

var auth = builder.Services.AddNetForgeAuthentication<ApplicationUser, ApplicationRole, ApplicationDbContext>(
    builder.Configuration);

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.UseNetForgeSetupGate(); // after registering ISetupStatus, if the app has a wizard
app.MapControllers();
if (auth == AuthProvider.Identity)
{
    app.MapRazorPages();
}
```

`Components/App.razor`:

```razor
<ForgeHostPage Title="My App" IconHref="img/Icon.png" AppStylesheet="@Assets["css/site.css"]">
    <ForgeRouter AppAssembly="typeof(Program).Assembly" NotFoundPage="typeof(Pages.NotFound)" />
</ForgeHostPage>
```

`Authentication:Provider` is `Identity`, `Keycloak`, or `None`, with the same `Authentication:Keycloak` keys the other apps already use. `None` signs every request in as a single administrator and must not be exposed beyond the machine running it.

Pages inject `ToastService`, `DialogService`, and `SidebarRefresh` instead of copying those types. `ShellLayout` is the default layout: set `ForgeShellOptions.Sections` for a static menu, or register `IShellNavigation` when the sidebar is loaded from data. `GetSectionsAsync` is awaited on startup and again after `SidebarRefresh.NotifyChanged()`. A search format of `/?q={0}` fills the box from that query parameter and clears it when the box is submitted empty. `AddNetForgeToolbarItem<T>()` draws a component after the theme toggle and before the user menu, in both shells, including a layout that uses `AppShell` directly. Call it again for another icon; a lower `order` sits closer to the toggle. A second call for the same component is ignored. `TopbarEndComponent`, when set, is drawn after those icons. `SidebarFooterComponent` pins a footer without replacing the layout. A nav item highlights a query with `ActiveQuery` (a null value means the parameter is absent) and can set `Tooltip`, `Count`, and `TagIcon`. Set `NavigationPlacement` to `Topbar` when those links belong in the header and the app should not render a sidebar.

## Admin screens (nf set)

The nf set has a few pieces for list-and-edit screens that the Bootstrap set does not, like `Wizard` and `Chart`: `TabSet` and `Tab` (`Heroicsoft.NetForge.Components.Tabs`), `Switch` (Forms), `SortHeader`, `TableSort`, `TreeTable<TItem>` and `TreeToggle` (Tables), and `ActionMenu`, `ActionMenuItem` and `ActionMenuDivider` (`Heroicsoft.NetForge.Components.Menus`).

```razor
<div class="nf-toolbar">
    <SearchField Value="@search" ValueChanged="SearchChangedAsync" Placeholder="Search…" />
</div>

<TreeTable Items="roots" ChildrenOf="page => page.Children" KeyOf="page => page.Id">
    <Header>
        <tr>
            <SortHeader Field="Name" @bind-Sort="sort">Name</SortHeader>
            <th class="nf-cell-actions"><span class="nf-sr-only">Actions</span></th>
        </tr>
    </Header>
    <RowTemplate>
        <tr @key="context.Item.Id">
            <td><TreeToggle Row="context">@context.Item.Name</TreeToggle></td>
            <td class="nf-cell-actions">
                <ActionMenu Label="Page actions">
                    <ActionMenuItem Icon="edit" Text="Edit" OnClick="() => Edit(context.Item)" />
                    <ActionMenuDivider />
                    <ActionMenuItem Icon="trash" Text="Delete" Danger="true" OnClick="() => DeleteAsync(context.Item)" />
                </ActionMenu>
            </td>
        </tr>
    </RowTemplate>
</TreeTable>

<Drawer Open="editing is not null" Scrim="true" Title="Edit" OnClose="Close">
    <TabSet KeepPanelsMounted="true">
        <Tab Title="Details"><Switch @bind-Value="model.Enabled" Label="Enabled" /></Tab>
        <Tab Title="Advanced">…</Tab>
    </TabSet>
</Drawer>
```

`ActionMenu` positions its list against the viewport through `netForge.placeMenu` in `nf.js`, so it is not clipped by the table's scroll wrapper. `TabSet.KeepPanelsMounted` keeps closed panels in the DOM, which matters when a panel holds a component whose state would otherwise be lost. `Switch` notifies a surrounding `EditForm` when it has a `ValueExpression`, which `@bind-Value` supplies.

## Shared menu

A host owns the menu. Each Razor Class Library registers a contributor and, if it wants a fluent name, an extension method on `INetForgeMenuGroupBuilder`. The tree is built the first time each UI culture asks for it and then stored, so a title read from the current language changes when the visitor switches language. A contributor can read its own `IOptions` (singletons only; a scoped service would be captured). Calling `BuildMenu` again for the same name appends sections. The same section title in that menu appends links.

```csharp
builder.Services.AddNetForgeComponents()
    .BuildMenu(menu =>
    {
        menu.AddMenu("Maintenance")
            .AddCustom(item =>
            {
                item.Title = "Some host page";
                item.Icon = "heart"; // or "fa fa-heart" for a font icon
                item.Url = "/some-host-page";
            });
    })
    .BuildMenu("Admin", menu =>
    {
        menu.AsTopbar();
        menu.AddMenu("Maintenance", group => group.Roles = "Administrator")
            .AddContributor("LogVue");
        menu.AddMenu("Membership")
            .AddContributor("IdentityNexus", item =>
            {
                item.Title = "Membership"; // omitted properties keep the library default
                item.Icon = "user";
            });
        menu.AddMenu("CMS")
            .AddSubmenu("Content", content =>
            {
                content.AddCustom(item =>
                {
                    item.Title = "Pages";
                    item.Icon = "book";
                    item.Url = "/pages";
                });
            });
        menu.IncludeRegistered(); // contributors not placed above, in their own default section
    });

builder.Services.Configure<ForgeShellOptions>(shell =>
{
    shell.UseSharedMenu = true;
    shell.SharedMenuName = "Admin";
});
```

`BuildMenu("Admin")` and `SharedMenuName` select which menu to draw. They do not filter by URL, so `UseSharedMenu` shows that menu on every page whose layout is the shell. A public site and an admin site are two layouts: put the shell, or `<NetForgeMenu Name="Admin" />`, only in the admin layout. The public layout omits it. A group with no `AsTopbar` still lands in the top bar on every page that is not one of that group's own URLs, which is why Logs stays in Shelfwarden's top bar until you open LogVue.

A link that is not a NetForge library is `AddCustom`. Hangfire is the usual one:

```csharp
menu.AddItems(group => group.Roles = "Administrator")
    .AsTopbar()
    .AddLogVue(item => item.External = true)
    .AddCustom(item =>
    {
        item.Title = "Jobs";
        item.Icon = "bi-speedometer2";
        item.Url = "/hangfire";
        item.External = true;
    });
```

`AsTopbar` / `AsSidebar` is the placement used by the shell, `<NetForgeMenu />`, and `@Html.NetForgeMenu()` when the caller does not pass one. `UseSharedMenu` draws that menu beside `IShellNavigation` when the service is registered, and beside `Sections` when it is not. It does not merge into a host dropdown. Admin in Kinnect comes from `IShellNavigation`, so Logs is one of that section's links; `AddMenu("Admin")` would draw a second menu of the same name. The shell keeps `Sections` if that menu was never built. The component and the HTML helper render nothing for an unknown name, so a library can always include them. Menu links do a full page load, because a library such as LogVue is its own Blazor document.

Two placement settings are easy to mix up:

| Option | Where | What it moves |
| --- | --- | --- |
| `ForgeShellOptions.NavigationPlacement` | Shell | The host's own links: `Sections` or `IShellNavigation`. `Topbar` puts Library, Upload, and the rest in the header and hides the sidebar. |
| `ForgeUiOptions.ActiveSharedMenuPlacement` | UI | The shared `BuildMenu` tree when `UseSharedMenu` is on. `Sidebar` draws the group that contains the current page in the shared-menu sidebar slot; other groups (LogVue, Queryz, and so on) go in the top bar, often as a single link. `Topbar` (the default) keeps shared groups in the top bar, which suits a library document that owns its own sidebar. |

`SharedMenuAfterSections` on the shell is separate again: when the host and the shared menu share one bar, it draws LogVue and similar links after the host's own items.

On a host that uses both host navigation and `UseSharedMenu`, set `ActiveSharedMenuPlacement` to `Sidebar` in `AddNetForgeComponents` so the active app's shared group can sit beside the host sidebar while inactive apps stay in the top bar:

```csharp
builder.Services.AddNetForgeComponents(ui =>
{
    ui.ActiveSharedMenuPlacement = NetForgeMenuPlacement.Sidebar;
});
```

`demos/` contains two Razor Class Libraries plus a Blazor host and an MVC host. Both hosts reference the libraries and build an Admin menu for them.

Blazor, including a library page that should show the host menu. Links are root-relative, so they still match when the page has its own `<base href>`:

```html
<NetForgeMenu />
<NetForgeMenu Name="Admin" />
<NetForgeMenu Name="Admin" Placement="NetForgeMenuPlacement.Sidebar" />
```

MVC. Import `Heroicsoft.NetForge.Components`, or `Heroicsoft.NetForge.Components.Bootstrap` for Bootstrap markup. Do not import both.

```html
@Html.NetForgeMenu()
@Html.NetForgeMenu("Admin")
```

A library contributes its links and a one-line extension. `AddLogVue()` on the menu is not part of NetForge; it lives next to the library, which is what makes the method appear only when that package is referenced.

```csharp
public sealed class LogVueMenuContributor(IOptions<LogVueOptions> options) : INetForgeMenuContributor
{
    public string Name => "LogVue";

    public string DefaultMenu => "Maintenance";

    public void Contribute(INetForgeMenuGroupBuilder group, Action<NetForgeMenuItemOptions>? configure)
    {
        group.AddCustom(item =>
        {
            item.Title = "Logs";
            item.Icon = "logs";
            item.Url = options.Value.BasePath;
            configure?.Invoke(item);
        });
    }
}

// inside AddLogVue
services.AddNetForgeMenuContributor<LogVueMenuContributor>();

public static INetForgeMenuGroupBuilder AddLogVue(
    this INetForgeMenuGroupBuilder menu,
    Action<NetForgeMenuItemOptions>? configure = null) =>
    menu.AddContributor("LogVue", configure);
```

A contributor that owns several pages adds them as children, and applies `configure` to the parent so the host can retitle that parent without listing the children again. `AddSubmenu` is the same shape for a host-defined group. Set `MatchAll` on a link to `/`, or it is treated as a prefix of every page.

Hangfire hosts add `Heroicsoft.NetForge.Hangfire` and pass `new AdministratorDashboardAuthorizationFilter()` in the dashboard options.

Image hosts add `Heroicsoft.NetForge.Drawing` and call `AddNetForgeDrawing()`. Downscales use the Mitchell cubic resampler. `ImageScaleMode.Max` keeps the aspect ratio and can enlarge a small source, matching the previous ImageSharp behaviour. Encodes are sRGB and drop EXIF, so read GPS or orientation before processing. Animated GIF and WebP keep only the first frame once they are resized. Difference hashes of real photos will not match hashes computed by ImageSharp, so recompute any stored perceptual hashes after switching. The package references `SkiaSharp.NativeAssets.Linux.NoDependencies`, so a Linux container does not need fontconfig or FreeType. Colour-managed print work is outside this library.

Video hosts add `Heroicsoft.NetForge.Video` and call `AddNetForgeVideo()`. Call `FfmpegBootstrap.EnsureAsync` at startup with the app's download directory and whether ffprobe is required. Xabe needs both `ffmpeg` and `ffprobe` in one directory when ffprobe is required. The native binaries are resolved on Windows and Linux the same way: a configured path, well-known locations, then an official download. A named size such as `Hd720` is a maximum box: a video already inside it is left as-is, unless it is stored sideways, in which case the pixels are turned upright with the bitrate capped at the source and the result kept only when it is at most 15% larger. A larger video is scaled down to fit, and a re-encode that is not smaller than the original is discarded. The height downscale does the same with the file size.

A new Blazor app can start from the template in `templates/NetForge.Blazor`:

```bash
dotnet new install templates/NetForge.Blazor
dotnet new netforge-blazor -n MyApp
```

Visual Studio lists it as **NetForge Blazor App** after that install (Visual Studio 2022 17.4 or later). The generated solution has the host, Core, Data, one project per database provider with an `InitialCreate` migration, Services, and Tests. It uses `Heroicsoft.NetForge.Components` (the `nf-` shell), the Extenso repository, and `Ardalis.Result`. A sample `Note` entity shows the service, controller, page, and test. Lowercase file names, the theme key, the SQLite file, and the seed email follow the project name.

MVC hosts keep their own `/auth` controller and `IUserContextService`. Pass `IncludeAuthController = false`, `RegisterUserContext = false`, and `Identity.UseRelaxedPasswordPolicy = false`. Keycloak behind a reverse proxy also sets `RequireHttpsMetadata = false`, correlation cookies to `SameSite=None` / `Secure=Always`, and `RedirectBrowserToPublicAuthority = true`. Set `AccessDeniedPath` to `/Home/AccessDenied` and `RemoteFailurePath` to `/Home/Error`. When `Authentication:Keycloak:PublicOrigin` is set, post-logout redirects to `{PublicOrigin}/signout-callback-oidc`.

Blazor hosts leave those flags at their defaults and pass the app's existing theme storage key (`linkstash.theme`, and the same pattern in the other apps) so a stored theme survives the switch.

## Left in the app

Domain pages, EF contexts, and user-directory services stay in the app. `IUserInfoService` and the Keycloak admin client differ once they start returning each app's own user model, so they were not pulled into the library.

## Support

If you find this project useful, consider supporting its development.

<p align="center">
  <a href="https://buymeacoffee.com/vnmatt">
    <img src="https://github.com/gordon-matt/MyResume/blob/gh-pages/assets/images/BuyMeACoffee_Logo.png"
         alt="Buy Me a Coffee"
         height="40">
  </a>&nbsp;&nbsp;&nbsp;
  <a href="https://www.paypal.com/cgi-bin/webscr?cmd=_donations&business=gordon_matt%40live%2ecom&lc=AU&currency_code=AUD&bn=PP%2dDonationsBF%3abtn_donateCC_LG%2egif%3aNonHosted">
    <img src="https://github.com/gordon-matt/MyResume/blob/gh-pages/assets/images/PayPal_Logo.png"
         alt="Donate with PayPal"
         height="40">
  </a>
</p>

<p align="center">
  Prefer using your phone? Scan the QR code:
</p>

<p align="center">
  <a href="https://buymeacoffee.com/vnmatt">
    <img src="https://github.com/gordon-matt/MyResume/blob/gh-pages/assets/images/BuyMeACoffee_QR.png"
         alt="Buy Me a Coffee QR Code"
         width="180">
  </a>
</p>

<img src="https://komarev.com/ghpvc/?username=gordon-matt&label=GitHub%20Hits%20Since%202025-06-01%3A%20&color=ff0000&style=flat" alt="gordon-matt" />