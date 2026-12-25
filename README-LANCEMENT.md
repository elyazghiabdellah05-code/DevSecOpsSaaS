# DevSecOpsSaaS - Lancement en 1 commande

## Prerequis
- .NET 10 SDK
- SQL Server (Express, Developer ou LocalDB, meme version ou plus recente)

## Demarrage (1 seule commande)
1. Extrais tout le ZIP dans un dossier (ex: C:\DevSecOpsSaaS).
2. Ouvre PowerShell dans ce dossier et lance :

   powershell -ExecutionPolicy Bypass -File .\setup-friend.ps1

Le script detecte automatiquement SQL Server, restaure la base complete (avec tous les comptes et donnees), met a jour appsettings.json, approuve le certificat HTTPS et lance https://localhost:7263.

## Comptes de demo
- Owner (/owner/login) : owner_master_devsecops_2026_secret!
- Admin (/login)       : admin@nexus-sec.ma / Admin@Nexus2026!
- Developpeur (/login) : dev@nexus-sec.ma / Dev@Nexus2026!
- Analyste SOC (/login): soc@nexus-sec.ma / Soc@Nexus2026!

## Depuis GitHub
Le fichier `DevSecOpsSaaS.bak` et les secrets ne sont pas dans le depot. Sans le `.bak`, creez la base avec `dotnet ef database update` (dans `DevSecOpsSaaS\DevSecOpsSaaS`) ou avec `DevSecOpsSaaS\Database\01_CreateSchema.sql` puis `02_SeedData.sql`.
