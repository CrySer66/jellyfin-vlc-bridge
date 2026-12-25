namespace JellyfinVlcBridge.Core;

public static class ServerAddress
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(UiLanguage.Text(
                "A Jellyfin address is required.", "L'adresse Jellyfin est obligatoire.",
                "Introduce la dirección de Jellyfin."), nameof(value));

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
            (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) ||
            string.IsNullOrWhiteSpace(uri.Host))
            throw new ArgumentException(UiLanguage.Text(
                "Enter a complete HTTP or HTTPS address for Jellyfin.", "L'adresse Jellyfin doit être une adresse HTTP ou HTTPS complète.",
                "Introduce una dirección HTTP o HTTPS completa para Jellyfin."), nameof(value));

        if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new ArgumentException(UiLanguage.Text(
                "Remove credentials, query parameters and fragments from the Jellyfin address.", "L'adresse Jellyfin ne doit pas contenir d'identifiants, de paramètres ni de fragment.",
                "Elimina las credenciales, los parámetros y el fragmento de la dirección de Jellyfin."), nameof(value));

        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }
}
