using Heroicsoft.NetForge.Abstractions.Navigation;

namespace Heroicsoft.NetForge.Components.Layout;

/// <summary>
/// Supplies sidebar sections that change after startup. Register it scoped when counts and
/// lists are loaded from the database, and call <see cref="SidebarRefresh.NotifyChanged"/>
/// after a write so the shell layout loads <see cref="GetSectionsAsync"/> again.
/// </summary>
public interface IShellNavigation
{
    /// <summary>The shell awaits this on startup and after every sidebar refresh.</summary>
    /// <param name="cancellationToken">Cancels the load. The shell passes the layout lifetime token.</param>
    Task<IReadOnlyList<ForgeNavSection>> GetSectionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Same shape as <see cref="ForgeShellOptions.SearchUrlFormat"/>. Null keeps the options value.</summary>
    string? SearchUrlFormat => null;

    /// <summary>
    /// Placeholder shown in the shell search box. Null or blank keeps <see cref="ForgeShellOptions.SearchPlaceholder"/>.
    /// The shell displays this text as given. A host that localizes returns the phrase for the current language.
    /// </summary>
    string? SearchPlaceholder => null;

    /// <summary>
    /// Links at the top of the user menu. Null keeps <see cref="ForgeShellOptions.UserMenuItems"/>.
    /// The shell displays each title as given. A host that localizes returns titles for the current language.
    /// </summary>
    IReadOnlyList<ForgeNavItem>? UserMenuItems => null;

    /// <summary>
    /// Where a search goes. A null <paramref name="term"/> means the box was cleared.
    /// Return null to use <see cref="SearchUrlFormat"/> instead.
    /// </summary>
    string? FormatSearchUrl(string? term, Uri currentUri) => null;
}