using System.Security.Cryptography;
using System.Text;

namespace DevSecOpsSaaS.Services;

/// <summary>
/// Sessions du proprietaire : un jeton aleatoire par connexion, valable 4 heures et
/// annule a la deconnexion. Seule l'empreinte SHA-256 du jeton est gardee, en memoire :
/// un redemarrage du serveur deconnecte donc le proprietaire.
/// </summary>
public class SessionOwnerService
{
    public const string NomCookie = "saas_owner_session";
    public static readonly TimeSpan Duree = TimeSpan.FromHours(4);

    private readonly TimeProvider _horloge;
    private readonly object _verrou = new();
    private readonly Dictionary<string, DateTimeOffset> _expirations = new();

    public SessionOwnerService(TimeProvider horloge)
    {
        _horloge = horloge;
    }

    public (string Jeton, DateTimeOffset Expiration) Creer()
    {
        string jeton = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        DateTimeOffset maintenant = _horloge.GetUtcNow();
        DateTimeOffset expiration = maintenant + Duree;

        lock (_verrou)
        {
            foreach (string cle in _expirations.Where(s => s.Value <= maintenant).Select(s => s.Key).ToList())
                _expirations.Remove(cle);
            _expirations[Empreinte(jeton)] = expiration;
        }

        return (jeton, expiration);
    }

    public bool EstValide(string? jeton)
    {
        if (string.IsNullOrWhiteSpace(jeton))
            return false;

        lock (_verrou)
        {
            return _expirations.TryGetValue(Empreinte(jeton), out DateTimeOffset expiration)
                && expiration > _horloge.GetUtcNow();
        }
    }

    public void Revoquer(string? jeton)
    {
        if (string.IsNullOrWhiteSpace(jeton))
            return;

        lock (_verrou)
        {
            _expirations.Remove(Empreinte(jeton));
        }
    }

    private static string Empreinte(string jeton) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(jeton)));
}
