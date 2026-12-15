// Gate OWNER/TEST par environnement (audit agent 1/6, 2026-12-15) :
// en PRODUCTION, aucun accès joueur au dashboard OWNER, aucun grant
// TEST, aucun directeur QA sur mobile. Défaut fermé : un build release
// sans symbole explicite est PRODUCTION.
using System;
using PereNoelDash;

public static class OwnerGateTests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("-- Gate OWNER / environnements --");

        // Résolution : défaut fermé.
        check("release sans symbole = PRODUCTION",
            EnvironmentConfig.Resolve(false, false, false, false, false)
                == FrostEnvironment.Production);
        check("éditeur sans symbole = DEV",
            EnvironmentConfig.Resolve(false, false, false, true, false)
                == FrostEnvironment.Dev);
        check("build de développement = DEV",
            EnvironmentConfig.Resolve(false, false, false, false, true)
                == FrostEnvironment.Dev);
        check("symbole FROST_DEV = DEV même en release",
            EnvironmentConfig.Resolve(false, false, true, false, false)
                == FrostEnvironment.Dev);
        check("symbole FROST_STAGING = STAGING même en release",
            EnvironmentConfig.Resolve(false, true, false, false, false)
                == FrostEnvironment.Staging);
        check("symbole FROST_PRODUCTION = PRODUCTION même en éditeur",
            EnvironmentConfig.Resolve(true, false, false, true, true)
                == FrostEnvironment.Production);
        // Erreur d'intégration : le plus restrictif gagne.
        check("PRODUCTION + DEV simultanés = PRODUCTION (fermé)",
            EnvironmentConfig.Resolve(true, false, true, false, false)
                == FrostEnvironment.Production);
        check("PRODUCTION + STAGING simultanés = PRODUCTION (fermé)",
            EnvironmentConfig.Resolve(true, true, false, false, false)
                == FrostEnvironment.Production);
        check("STAGING + DEV simultanés = STAGING",
            EnvironmentConfig.Resolve(false, true, true, false, false)
                == FrostEnvironment.Staging);

        // Outils OWNER : DEV/STAGING uniquement, jamais PRODUCTION.
        check("OWNER autorisé en DEV",
            EnvironmentConfig.OwnerToolsAllowedFor(FrostEnvironment.Dev));
        check("OWNER autorisé en STAGING",
            EnvironmentConfig.OwnerToolsAllowedFor(FrostEnvironment.Staging));
        check("OWNER INTERDIT en PRODUCTION",
            !EnvironmentConfig.OwnerToolsAllowedFor(FrostEnvironment.Production));

        // Grants TEST gratuits : DEV uniquement (STAGING = sandbox store).
        check("grants TEST autorisés en DEV",
            EnvironmentConfig.TestGrantsAllowedFor(FrostEnvironment.Dev));
        check("grants TEST interdits en STAGING",
            !EnvironmentConfig.TestGrantsAllowedFor(FrostEnvironment.Staging));
        check("grants TEST interdits en PRODUCTION",
            !EnvironmentConfig.TestGrantsAllowedFor(FrostEnvironment.Production));

        // Directeurs QA par arguments : fermés en PRODUCTION mobile
        // (arguments injectables via l'intent Android), ouverts en
        // DEV/STAGING mobile et sur le player QA desktop.
        check("QA fermé en PRODUCTION Android/iOS",
            !EnvironmentConfig.QaAutomationAllowedFor(
                FrostEnvironment.Production, isMobileStorePlatform: true));
        check("QA ouvert en DEV Android/iOS",
            EnvironmentConfig.QaAutomationAllowedFor(
                FrostEnvironment.Dev, isMobileStorePlatform: true));
        check("QA ouvert en STAGING Android/iOS",
            EnvironmentConfig.QaAutomationAllowedFor(
                FrostEnvironment.Staging, isMobileStorePlatform: true));
        check("QA ouvert sur player desktop (captures locales)",
            EnvironmentConfig.QaAutomationAllowedFor(
                FrostEnvironment.Production, isMobileStorePlatform: false));

        // Cohérence de l'environnement courant du harnais de test :
        // UNITY_ANDROID défini, stub Debug.isDebugBuild = true,
        // Application.isEditor = false, aucun symbole FROST_* =>
        // DEV, donc OWNER et TEST ouverts ici (et seulement ici).
        check("harnais de test = DEV (build de développement simulé)",
            EnvironmentConfig.Current == FrostEnvironment.Dev);
        check("harnais : OwnerToolsAllowed cohérent avec Current",
            EnvironmentConfig.OwnerToolsAllowed
                == EnvironmentConfig.OwnerToolsAllowedFor(EnvironmentConfig.Current));
        check("harnais : DevTools.Enabled en DEV",
            DevTools.Enabled);
        check("harnais : QaAutomationAllowed en DEV mobile",
            EnvironmentConfig.QaAutomationAllowed);
    }
}
