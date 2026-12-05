using Heroicsoft.NetForge.Abstractions.Navigation;
using Heroicsoft.NetForge.Components.Navigation;
using Heroicsoft.NetForge.Components.Theming;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Heroicsoft.NetForge.Components.Layout;

/// <summary>
/// The app's layout. Renders <see cref="AppShell"/> from <see cref="ForgeShellOptions"/>, reloads sections when the sidebar is refreshed, and navigates when the shell search is submitted.
/// </summary>
public partial class ShellLayout : IDisposable
{
    /// <summary>
    /// Set when another layout hosts the shell and supplies the page body. A route that uses
    /// <see cref="ShellLayout"/> directly leaves this empty and <see cref="LayoutComponentBase.Body"/> is shown.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Inject]
    private IOptions<ForgeShellOptions> ShellOptions { get; set; } = default!;

    [Inject]
    private IOptions<ForgeUiOptions> UiOptions { get; set; } = default!;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    [Inject]
    private SidebarRefresh SidebarRefresh { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private readonly CancellationTokenSource lifetime = new();
    private ForgeShellOptions options = new();
    private NetForgeMenuPlacement activeSharedMenuPlacement = NetForgeMenuPlacement.Topbar;
    private IShellNavigation? navigation;
    private NetForgeMenuModel? sharedMenu;
    private IReadOnlyList<ForgeNavSection> sections = [];
    private string searchText = string.Empty;
    private int loadVersion;

    private bool ShowSearch => !string.IsNullOrWhiteSpace(SearchFormat);

    private string? SearchFormat => navigation?.SearchUrlFormat ?? options.SearchUrlFormat;

    private string SearchPlaceholder
    {
        get
        {
            string? fromNavigation = navigation?.SearchPlaceholder;
            return string.IsNullOrWhiteSpace(fromNavigation) ? options.SearchPlaceholder : fromNavigation;
        }
    }

    private IReadOnlyList<ForgeNavItem> UserMenuItems => navigation?.UserMenuItems ?? options.UserMenuItems;

    private ForgeNavigationPlacement Placement =>
        NetForgeMenuShell.Placement(sharedMenu, options.NavigationPlacement, activeSharedMenuPlacement);

    private RenderFragment? SharedMenu => sharedMenu is null ? null : builder =>
    {
        var slot = Placement == ForgeNavigationPlacement.Topbar
            ? NetForgeMenuPlacement.Topbar
            : NetForgeMenuPlacement.Sidebar;
        builder.OpenComponent<NetForgeMenu>(0);
        builder.AddAttribute(1, nameof(NetForgeMenu.Name), sharedMenu.Name);
        builder.AddAttribute(2, nameof(NetForgeMenu.Placement), slot);
        builder.AddAttribute(3, nameof(NetForgeMenu.Landmark), slot != NetForgeMenuPlacement.Sidebar);
        builder.CloseComponent();
    };

    private RenderFragment? TopMenu =>
        sharedMenu is null || Placement == ForgeNavigationPlacement.Topbar
            ? null
            : builder =>
            {
                builder.OpenComponent<NetForgeMenu>(0);
                builder.AddAttribute(1, nameof(NetForgeMenu.Name), sharedMenu.Name);
                builder.AddAttribute(2, nameof(NetForgeMenu.Placement), NetForgeMenuPlacement.Topbar);
                builder.AddAttribute(3, nameof(NetForgeMenu.Landmark), true);
                builder.CloseComponent();
            };

    private RenderFragment? EndContent => Slot(options.TopbarEndComponent);

    private RenderFragment? FooterContent => Slot(options.SidebarFooterComponent);

    private static RenderFragment? Slot(Type? type) => type is null ? null : builder =>
    {
        builder.OpenComponent<DynamicComponent>(0);
        builder.AddComponentParameter(1, nameof(DynamicComponent.Type), type);
        builder.CloseComponent();
    };

    /// <summary>Reads the shell options, finds the shared menu, and subscribes to sidebar refresh and navigation.</summary>
    protected override void OnInitialized()
    {
        options = ShellOptions.Value;
        activeSharedMenuPlacement = UiOptions.Value.ActiveSharedMenuPlacement;
        navigation = Services.GetService<IShellNavigation>();
        sharedMenu = NetForgeMenuShell.Find(Services, options);
        sections = navigation is null ? options.Sections : [];
        searchText = CurrentTerm();
        SidebarRefresh.Changed += OnSidebarChanged;
        Navigation.LocationChanged += OnLocationChanged;
    }

    /// <summary>Loads sections from <see cref="IShellNavigation"/> when that service is registered. Does nothing when it is not.</summary>
    protected override Task OnInitializedAsync() => LoadSectionsAsync();

    private void OnSidebarChanged() => _ = InvokeAsync(LoadSectionsAsync);

    private void OnLocationChanged(object? sender, LocationChangedEventArgs args) =>
        InvokeAsync(() =>
        {
            searchText = CurrentTerm();
            StateHasChanged();
        });

    private async Task LoadSectionsAsync()
    {
        if (navigation is null)
        {
            return;
        }

        int version = ++loadVersion;

        try
        {
            var next = await navigation.GetSectionsAsync(lifetime.Token);

            if (version == loadVersion)
            {
                sections = next;
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
        {
            return;
        }
    }

    private Task SearchAsync(string term)
    {
        string? trimmed = string.IsNullOrWhiteSpace(term) ? null : term.Trim();
        var current = Navigation.ToAbsoluteUri(Navigation.Uri);
        string? url = navigation?.FormatSearchUrl(trimmed, current) ?? ForgeSearchUrl.Build(SearchFormat, trimmed);

        if (!string.IsNullOrWhiteSpace(url))
        {
            Navigation.NavigateTo(url);
        }

        return Task.CompletedTask;
    }

    private string CurrentTerm() =>
        ForgeSearchUrl.ReadTerm(SearchFormat, Navigation.ToAbsoluteUri(Navigation.Uri));

    /// <summary>Stops reloading sections and the search term, and cancels a section load that is still running.</summary>
    public void Dispose()
    {
        SidebarRefresh.Changed -= OnSidebarChanged;
        Navigation.LocationChanged -= OnLocationChanged;
        lifetime.Cancel();
        lifetime.Dispose();
    }
}