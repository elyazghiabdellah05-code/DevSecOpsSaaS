namespace DevSecOpsSaaS.Tests;

/// <summary>Horloge que le test avance lui-meme, pour ne pas attendre 15 minutes.</summary>
public class HorlogeDeTest : TimeProvider
{
    private DateTimeOffset _maintenant = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _maintenant;

    public void Avancer(TimeSpan duree) => _maintenant += duree;
}
