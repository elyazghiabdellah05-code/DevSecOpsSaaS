namespace DevSecOpsSaaS.Services;

/// <summary>
/// Freine les essais de mot de passe et de cle maitre. Chaque essai est compte avant
/// la verification du secret, pour que des requetes simultanees ne depassent pas la limite.
/// Les compteurs sont en memoire : ils repartent de zero au redemarrage du serveur.
/// </summary>
public class LimiteurConnexion
{
    public const int MaxParCompte = 5;
    public const int MaxParAdresse = 20;
    public static readonly TimeSpan Fenetre = TimeSpan.FromMinutes(15);

    private const int TailleAvantNettoyage = 10_000;

    private readonly TimeProvider _horloge;
    private readonly object _verrou = new();
    private readonly Dictionary<string, Compteur> _compteurs = new();

    public LimiteurConnexion(TimeProvider horloge)
    {
        _horloge = horloge;
    }

    /// <summary>
    /// Compte un essai. Renvoie false si la limite est atteinte ; <paramref name="attente"/>
    /// donne alors le temps restant avant le prochain essai.
    /// </summary>
    public bool TenterEssai(string compte, string adresse, out TimeSpan attente)
    {
        lock (_verrou)
        {
            DateTimeOffset maintenant = _horloge.GetUtcNow();
            Nettoyer(maintenant);

            Compteur parCompte = Lire(CleCompte(compte, adresse), maintenant);
            Compteur parAdresse = Lire(CleAdresse(adresse), maintenant);

            attente = TimeSpan.Zero;
            if (parCompte.Essais >= MaxParCompte)
                attente = parCompte.Fin - maintenant;
            if (parAdresse.Essais >= MaxParAdresse && parAdresse.Fin - maintenant > attente)
                attente = parAdresse.Fin - maintenant;
            if (attente > TimeSpan.Zero)
                return false;

            parCompte.Essais++;
            parAdresse.Essais++;
            return true;
        }
    }

    /// <summary>Une connexion reussie ne compte pas comme un essai rate.</summary>
    public void SignalerReussite(string compte, string adresse)
    {
        lock (_verrou)
        {
            _compteurs.Remove(CleCompte(compte, adresse));
            if (_compteurs.TryGetValue(CleAdresse(adresse), out Compteur? parAdresse) && parAdresse.Essais > 0)
                parAdresse.Essais--;
        }
    }

    private Compteur Lire(string cle, DateTimeOffset maintenant)
    {
        if (!_compteurs.TryGetValue(cle, out Compteur? compteur) || compteur.Fin <= maintenant)
        {
            compteur = new Compteur { Fin = maintenant + Fenetre };
            _compteurs[cle] = compteur;
        }
        return compteur;
    }

    private void Nettoyer(DateTimeOffset maintenant)
    {
        if (_compteurs.Count < TailleAvantNettoyage)
            return;

        foreach (string cle in _compteurs.Where(c => c.Value.Fin <= maintenant).Select(c => c.Key).ToList())
            _compteurs.Remove(cle);
    }

    private static string CleCompte(string compte, string adresse) => $"compte|{adresse}|{compte}";

    private static string CleAdresse(string adresse) => $"adresse|{adresse}";

    private sealed class Compteur
    {
        public int Essais { get; set; }
        public DateTimeOffset Fin { get; init; }
    }
}
