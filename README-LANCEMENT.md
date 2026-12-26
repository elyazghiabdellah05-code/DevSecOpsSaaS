# DevSecOpsSaaS - Guide de lancement

## Prerequis
- .NET 10 SDK
- SQL Server (Express, Developer ou LocalDB)
- Node.js 22 (uniquement pour recompiler l'interface React)

## 1. Recuperer le projet
```powershell
git clone https://github.com/elyazghiabdellah05-code/DevSecOpsSaaS.git
cd DevSecOpsSaaS\DevSecOpsSaaS
```

## 2. Definir les secrets (jamais dans Git)
Les secrets se definissent avec `dotnet user-secrets`. Le fichier
`USER-SECRETS.example.json` (a la racine) liste les cles attendues.

```powershell
dotnet user-secrets set "Jwt:Key" "<chaine-aleatoire-d-au-moins-32-caracteres>"
dotnet user-secrets set "SaasOwner:MasterKey" "<cle-maitre-de-votre-choix>"
```

Le token du bot Telegram n'est pas un secret de configuration : il se saisit
dans la console SaaS Owner (/owner/console), puis il est stocke par organisation.

## 3. Creer la base de donnees
Option A (recommandee), avec Entity Framework :
```powershell
dotnet ef database update
```
Option B, avec les scripts SQL du depot :
`Database\01_CreateSchema.sql` puis `Database\02_SeedData.sql`.

La chaine de connexion par defaut vise `.\SQLEXPRESS` (base `DevSecOpsDB`).
Adaptez `ConnectionStrings:DefaultConnection` si votre instance est differente.

## 4. Lancer l'application
```powershell
dotnet run --launch-profile https
```
Ouvrez ensuite https://localhost:7263

## 5. Premiers pas
Une base neuve ne contient pas de comptes utilisateur :
1. Connectez-vous au portail Owner (`/owner/login`) avec la cle
   `SaasOwner:MasterKey` definie a l'etape 2.
2. Creez une organisation : un lien d'activation a usage unique est genere.
3. Ouvrez ce lien pour creer le compte Administrateur de l'organisation.
4. L'Administrateur cree ensuite les comptes Developpeur et Analyste SOC,
   puis une cle API CI/CD (`/admin/cles-api`).

## Interface React (facultatif)
Les fichiers compiles ne sont pas suivis dans Git. Pour les regenerer :
```powershell
.\publish-spa.ps1
```

## Tests et demonstration
```powershell
npm install
npm run test:e2e
$env:DSO_OWNER_PASS = "<votre SaasOwner:MasterKey>"
npm run demo
```
Ces scripts utilisent les comptes de la base de demonstration de l'auteur.
Adaptez-les avec les variables `DSO_ADMIN_EMAIL`, `DSO_ADMIN_PASS`, etc.