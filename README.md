<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="DevSecOpsSaaS/ClientApp/public/logo-horizontal-light.png">
    <img src="DevSecOpsSaaS/ClientApp/public/logo-horizontal-dark.png" alt="DevSecOpsSaaS" width="420">
  </picture>
</p>

<h2 align="center">DevSecOpsSaaS</h2>

<p align="center"><b>Une plateforme SaaS qui reçoit les scans de sécurité de vos pipelines CI/CD, les priorise selon le contexte du projet, alerte l'équipe SOC et trace chaque action.</b></p>

<p align="center">
  <a href="README.en.md">English version</a> ·
  <img alt="build" src="https://github.com/elyazghiabdellah05-code/DevSecOpsSaaS/actions/workflows/build.yml/badge.svg">
</p>

Projet de fin d'année · 4IIR · Module Développement .NET · EMSI

Un scanner comme Trivy peut remonter des centaines de constats par build, tous au même niveau d'importance. DevSecOpsSaaS les reçoit, calcule un **score pondéré** (gravité × exposition du projet), retire les doublons, repère ce qui a été corrigé ou qui est revenu, et ne dérange le SOC que pour ce qui compte.

```
Le pipeline envoie son rapport avec une clé d'API.
La plateforme score, déduplique et crée une alerte si le seuil est atteint.
Telegram prévient le SOC, et la réponse « bloquant » peut faire échouer le build.
L'analyste prend l'alerte en charge ; tout est tracé dans le journal d'audit.
```

## Quatre rôles, un espace chacun

| Rôle | Ce qu'il fait |
|---|---|
| **Owner** (propriétaire de la plateforme) | Crée les organisations clientes et leur premier Admin, configure Telegram, voit l'historique global. Connexion par clé maître, hors base de données |
| **Admin** | Gère projets, utilisateurs (par invitation), clés d'API, paramètres de scoring, journal d'audit |
| **Développeur** | Voit les vulnérabilités de ses projets et signale « correction en cours » |
| **Analyste SOC** | Filtre, prend en charge et clôture les alertes, une par une ou en lot |

## Architecture

```mermaid
flowchart LR
  CI["Pipeline CI/CD<br/>(GitHub Actions + Trivy)"] -->|"POST /api/Rapports<br/>clé dso_live_*"| API
  SPA["Application React<br/>(par rôle)"] -->|"cookie JWT HttpOnly"| API
  subgraph Serveur["ASP.NET Core (net10.0)"]
    API["API REST + sécurité<br/>(JWT, clé d'API, RBAC)"] --> SVC["Services métier<br/>scoring · alertes · audit"]
    SVC --> EF["EF Core<br/>filtres par organisation"]
  end
  EF --> DB[("SQL Server<br/>DevSecOpsDB")]
  SVC -->|"alerte"| TG["Telegram Bot API"]
```

Le navigateur ne parle qu'au serveur, qui sert aussi l'interface compilée (`wwwroot`). Chaque requête sur les données est filtrée automatiquement par l'organisation de l'utilisateur.

## Comment une vulnérabilité est notée

```
score réel = score brut (CVSS) × facteur de gravité × facteur d'exposition
```

| Gravité | Facteur | Exposition | Facteur |
|---|---|---|---|
| Faible | 1,0 | Interne | 1,0 |
| Moyenne | 1,5 | Internet | 1,5 |
| Haute | 2,0 | | |
| Critique | 2,5 | **Seuil d'alerte** | **8** |

Exemple sur un projet exposé à Internet : CVSS 9,4, gravité critique → 9,4 × 2,5 × 1,5 = **35,25**, alerte créée. Les facteurs et le seuil sont réglables par organisation.

## Ce que fait l'ingestion

`POST /api/Rapports` enchaîne :

| Étape | Résultat |
|---|---|
| Clé d'API absente, invalide ou révoquée | `401` |
| Rapport invalide (outil manquant, score hors 0–10…) | `400` |
| Doublons dans le rapport | On garde le score le plus élevé |
| Nouveau constat | Enregistré, score calculé |
| Constat déjà corrigé qui revient | Rouvert (`VULN_REGRESSION`) |
| Constat absent du build (même outil) | Passé à « corrigée » (`VULN_CORRIGEE_AUTO`) |
| Score ≥ seuil | Alerte créée et message Telegram |
| Réponse `201` | Contient `bloquant: true` si un constat atteint le seuil |

## Sécurité

| Mesure | Détail |
|---|---|
| **Authentification** | JWT dans un cookie `HttpOnly`, `SameSite=Strict`, `Secure` en HTTPS. Clé maître distincte pour l'Owner |
| **Clés de pipeline** | `dso_live_<projet>_<secret>`, stockées en SHA-256, affichées une seule fois, révocables |
| **Mots de passe** | Hachés avec BCrypt ; 10 caractères minimum à l'activation d'une invitation |
| **Essais de connexion** | 5 essais par compte et par adresse IP, 20 par adresse IP, puis blocage jusqu'à 15 min (`429`). Valable aussi pour la clé maître |
| **Session Owner** | Jeton aléatoire, expire côté serveur après 4 h, annulé à la déconnexion |
| **Isolation** | Filtres globaux EF Core : une organisation ne voit jamais les données d'une autre |
| **Contrôle d'accès** | Rôles vérifiés côté serveur, réponses JSON `401` et `403` |
| **En-têtes HTTP** | CSP, HSTS, `X-Frame-Options: DENY`, `nosniff`, `Referrer-Policy`, `Permissions-Policy` |
| **Traçabilité** | 28 codes d'audit (connexions, clés, alertes, scans…), exportables en CSV |
| **Telegram** | Jeton par organisation, chiffré par Data Protection avant stockage |
| **Aucun secret dans le dépôt** | Clés et jeton passent par les *user secrets* .NET |

## Tests

- **103 scénarios manuels** (11 familles), tous réussis.
- **67 contrôles automatiques** (`npm run test:e2e`, Playwright) : pages publiques sur 5 largeurs d'écran, protection des routes, parcours des 4 rôles, menu mobile, palette de commandes, `403` entre rôles. Tous réussis.
- **Tests .NET** (`dotnet test`, xUnit) : limite des essais, session Owner, calcul du score, isolation entre organisations et routes de connexion.
- **CI GitHub** : compilation du backend et du frontend, et tests .NET, à chaque push (`build.yml`) ; scan Trivy du dépôt (`devsecops-scan.yml`).

## Démarrer

### Prérequis

| Outil | Version |
|---|---|
| .NET SDK | 10.x (`dotnet --version`) |
| SQL Server | Express, Developer ou LocalDB |
| Node.js | 20+ (seulement pour modifier l'interface ou lancer les tests) |
| VS Code + C# Dev Kit | Recommandé |

### Première installation depuis ce dépôt

```powershell
git clone https://github.com/elyazghiabdellah05-code/DevSecOpsSaaS.git
cd DevSecOpsSaaS\DevSecOpsSaaS

# 1. Secrets (jamais dans un fichier du dépôt)
dotnet user-secrets set "Jwt:Key" "une-chaine-aleatoire-d-au-moins-32-caracteres"
dotnet user-secrets set "SaasOwner:MasterKey" "votre-cle-maitre"
# optionnel : dotnet user-secrets set "Telegram:BotToken" "<jeton BotFather>"

# 2. Base de données (adaptez la chaîne dans appsettings.json si besoin)
dotnet ef database update

# 3. Lancer
dotnet run --launch-profile https
```

Ouvrez `https://localhost:7263/owner/login`, entrez la clé maître, puis créez une organisation dans la console : elle crée son premier Admin. Connectez-vous ensuite sur `/login`.

Si `dotnet ef` est absent : `dotnet tool install --global dotnet-ef`. Si le certificat HTTPS est refusé : `dotnet dev-certs https --trust`.

Dans VS Code, `F5` lance l'API ; *Terminal > Exécuter la tâche* propose Vite, la publication de l'interface et les tests.

### Interface (React + Vite)

```powershell
cd DevSecOpsSaaS\ClientApp
npm install
npm run dev        # serveur de développement
npm run build      # puis copier dist\ dans wwwroot (ou lancer publish-spa.ps1)
```

## La démo

1. **Créer une clé d'API** : en Admin, `/admin/cles-api`, puis copier la clé tout de suite.
2. **Jouer le pipeline** :
   ```powershell
   $env:DSO_API_KEY = "dso_live_..."
   .\DevSecOpsSaaS\Scripts\Demo-CiCd-Trivy.ps1
   ```
   Attendu : `401`, puis `400`, puis `201` avec `bloquant : True`.
3. **Traiter l'alerte** : en SOC, prendre en charge puis clôturer ; le message arrive sur Telegram si le robot est configuré.
4. **Vérifier la trace** : en Admin, `/admin/historique`.

## Organisation du dépôt

```
DevSecOpsSaaS/
├── DevSecOpsSaaS/          Serveur ASP.NET Core (Controllers, Services, Models, Data, Migrations)
│   ├── ClientApp/          Interface React (Vite)
│   ├── wwwroot/            Interface compilée, servie par Kestrel
│   ├── Database/           Scripts SQL (schéma et données d'exemple)
│   └── Scripts/            Simulateur de pipeline (Demo-CiCd-Trivy.ps1)
├── SecurityAuditTest/      Sonde d'audit de sécurité
├── .github/workflows/      build.yml (CI) et devsecops-scan.yml (Trivy + envoi à l'API)
├── .vscode/                Tâches et débogage
├── docs/                   Documents de contexte
└── e2e-suite.mjs, viewport-audit.mjs, demo-day.mjs, telegram-remote.mjs ...
```

## Limites

- Testé en local ; un déploiement public demande un hébergement, un certificat et une gestion des secrets.
- Le jeton Telegram stocké en base est chiffré avec la machine d'origine : il faut le ressaisir sur un autre poste.
- Un même jeton de robot ne peut être interrogé que par un poste à la fois (sinon erreur `409` de Telegram).
- Pas de limitation de débit sur la connexion ni d'authentification à deux facteurs pour l'instant.
- Le workflow `devsecops-scan.yml` n'envoie le rapport que si les secrets `DEVSECOPS_API_URL` et `DEVSECOPS_API_KEY` sont définis, et l'API doit être joignable depuis Internet.

## Auteurs

| | GitHub |
|---|---|
| **Abdellah El Yazghi** | [@elyazghiabdellah05-code](https://github.com/elyazghiabdellah05-code) |
| **Achraf Nasser-Eddine** | [@achrafnassereddine](https://github.com/achrafnassereddine) |

Module encadré par M. Nabil El Ouardi.

Projet pédagogique. Les identifiants et données d'exemple sont fictifs.
