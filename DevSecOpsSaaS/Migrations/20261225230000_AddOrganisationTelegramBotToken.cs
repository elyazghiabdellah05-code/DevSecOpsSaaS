using DevSecOpsSaaS.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevSecOpsSaaS.Migrations
{
    /// <summary>
    /// Rattrape deux ecarts entre le modele et les migrations precedentes :
    /// 1) la colonne Organisation.TelegramBotToken (presente dans le modele, absente du schema genere) ;
    /// 2) les donnees de reference (roles, niveaux, statuts) necessaires au fonctionnement de l'application.
    /// Les instructions sont idempotentes : sans effet sur une base qui les contient deja
    /// (par exemple restauree depuis DevSecOpsSaaS.bak).
    /// </summary>
    [DbContext(typeof(DevSecOpsContext))]
    [Migration("20261225230000_AddOrganisationTelegramBotToken")]
    public partial class AddOrganisationTelegramBotToken : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Organisation', 'TelegramBotToken') IS NULL
    ALTER TABLE [dbo].[Organisation] ADD [TelegramBotToken] nvarchar(max) NULL;");

            migrationBuilder.Sql(@"
INSERT INTO [dbo].[RoleUtilisateur] ([Code], [Libelle])
SELECT v.[Code], v.[Libelle] FROM (VALUES
    (N'Admin', N'Administrateur Organisation'),
    (N'Developpeur', N'Developpeur'),
    (N'AnalysteSOC', N'Analyste SOC')) AS v([Code], [Libelle])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[RoleUtilisateur] r WHERE r.[Code] = v.[Code]);

INSERT INTO [dbo].[NiveauCriticite] ([Code], [Libelle])
SELECT v.[Code], v.[Libelle] FROM (VALUES
    (N'Faible', N'Criticite Faible'), (N'Moyenne', N'Criticite Moyenne'),
    (N'Haute', N'Criticite Haute'), (N'Critique', N'Criticite Critique')) AS v([Code], [Libelle])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[NiveauCriticite] r WHERE r.[Code] = v.[Code]);

INSERT INTO [dbo].[NiveauGravite] ([Code], [Libelle])
SELECT v.[Code], v.[Libelle] FROM (VALUES
    (N'Faible', N'Gravite Faible'), (N'Moyenne', N'Gravite Moyenne'),
    (N'Haute', N'Gravite Haute'), (N'Critique', N'Gravite Critique')) AS v([Code], [Libelle])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[NiveauGravite] r WHERE r.[Code] = v.[Code]);

INSERT INTO [dbo].[StatutVulnerabilite] ([Code], [Libelle])
SELECT v.[Code], v.[Libelle] FROM (VALUES
    (N'Ouverte', N'Ouverte'), (N'EnCoursCorrection', N'En cours de correction'),
    (N'Corrigee', N'Corrigee')) AS v([Code], [Libelle])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[StatutVulnerabilite] r WHERE r.[Code] = v.[Code]);

INSERT INTO [dbo].[StatutAlerte] ([Code], [Libelle])
SELECT v.[Code], v.[Libelle] FROM (VALUES
    (N'Nouvelle', N'Nouvelle'), (N'EnCours', N'En cours'),
    (N'Resolue', N'Resolue'), (N'FauxPositif', N'Faux positif')) AS v([Code], [Libelle])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[StatutAlerte] r WHERE r.[Code] = v.[Code]);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Organisation', 'TelegramBotToken') IS NOT NULL
    ALTER TABLE [dbo].[Organisation] DROP COLUMN [TelegramBotToken];");
        }
    }
}
