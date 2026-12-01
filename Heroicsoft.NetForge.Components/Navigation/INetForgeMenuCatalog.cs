namespace Heroicsoft.NetForge.Components.Navigation;

/// <summary>
/// The menus built for this app. Resolved from DI. The tree is created the first time a UI culture
/// asks for it, and again for the next culture, so a library can read its own <c>IOptions</c> and the
/// current language while it adds links.
/// </summary>
public interface INetForgeMenuCatalog
{
    /// <summary>Every menu name that was mentioned while building. The default menu is an empty string.</summary>
    IReadOnlyCollection<string> Names { get; }

    /// <summary>The menu for <paramref name="name"/>. An unknown name is an empty menu.</summary>
    NetForgeMenuModel Get(string? name);
}
