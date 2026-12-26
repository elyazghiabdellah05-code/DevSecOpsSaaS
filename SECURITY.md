# Politique de securite / Security policy

## Signaler une vulnerabilite / Reporting a vulnerability

Merci de ne pas ouvrir d'issue publique pour une faille de securite.
Please do not open a public issue for a security vulnerability.

Utilisez l'onglet **Security** du depot, puis **Report a vulnerability**
(signalement prive).
Use the repository **Security** tab, then **Report a vulnerability**
(private report).

## Versions prises en charge / Supported versions

Seule la branche main est maintenue (projet academique, EMSI 4IIR).
Only the main branch is maintained (academic project, EMSI 4IIR).

## Gestion des secrets / Secrets handling

Aucun secret (cle API, token, mot de passe) ne doit etre commite.
Les secrets sont fournis via dotnet user-secrets (en local) ou
GitHub Actions Secrets (en CI).
No secret (API key, token, password) must be committed. Secrets are provided
through dotnet user-secrets (locally) or GitHub Actions Secrets (CI).
