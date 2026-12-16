// Tests P1 icônes héros (agent 3/6) : mapping id <-> héros qui pilote
// HeroPortraitProvider (rendu Unity, non testable ici). Valident la
// source de vérité CharacterCatalog : chaque héros a SON id stable,
// l'aller-retour est exact, un id inconnu/invalide ne retombe jamais
// sur un autre héros (avant : IdString(invalide) = "niko"), et les
// couleurs primaires d'icône de repli sont distinctes pour les 7.
// dotnet run --project tools/logic-tests
using System;
using System.Collections.Generic;
using PereNoelDash;

public static class HeroIconMappingTests
{
    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("== P1 icônes héros : mapping 7 héros ==");

        var expected = new Dictionary<CharacterId, string>
        {
            { CharacterId.Niko, "niko" },
            { CharacterId.Zia, "zia" },
            { CharacterId.Kai, "kai" },
            { CharacterId.Amira, "amira" },
            { CharacterId.Santa, "santa" },
            { CharacterId.Elaphe, "elaphe" },
            { CharacterId.Arsalan, "arsalan" },
        };

        bool idsExact = CharacterCatalog.Count == 7;
        bool roundTrip = true;
        bool defIdentity = true;
        var primaries = new HashSet<string>();
        foreach (KeyValuePair<CharacterId, string> pair in expected)
        {
            if (CharacterCatalog.IdString(pair.Key) != pair.Value)
                idsExact = false;
            CharacterId parsed;
            if (!CharacterCatalog.TryParseId(pair.Value, out parsed)
                || parsed != pair.Key)
                roundTrip = false;
            // Casse/espaces tolérés sans changer de héros.
            CharacterId parsedLoose;
            if (!CharacterCatalog.TryParseId(
                    " " + pair.Value.ToUpperInvariant() + " ",
                    out parsedLoose)
                || parsedLoose != pair.Key)
                roundTrip = false;
            CharacterDefinition def = CharacterCatalog.Get(pair.Key);
            if (def == null || def.Id != pair.Key
                || string.IsNullOrEmpty(def.DisplayName))
                defIdentity = false;
            else
                primaries.Add(def.PrimaryColor.r + "/"
                    + def.PrimaryColor.g + "/" + def.PrimaryColor.b);
        }
        check("icônes : 7 ids stables exacts (niko..arsalan)", idsExact);
        check("icônes : aller-retour id<->héros exact, casse tolérée",
            roundTrip);
        check("icônes : définition de chaque héros = lui-même",
            defIdentity);
        check("icônes : 7 couleurs primaires distinctes (repli propre)",
            primaries.Count == 7);

        // Jamais le portrait d'un autre héros : inconnu/invalide refusé.
        CharacterId ignored;
        check("icônes : ids inconnus refusés (null/vide/givre/niko2)",
            !CharacterCatalog.TryParseId(null, out ignored)
            && !CharacterCatalog.TryParseId("", out ignored)
            && !CharacterCatalog.TryParseId("givre", out ignored)
            && !CharacterCatalog.TryParseId("niko2", out ignored));
        check("icônes : IdString invalide = vide, jamais \"niko\"",
            CharacterCatalog.IdString((CharacterId)7) == string.Empty
            && CharacterCatalog.IdString((CharacterId)(-1)) == string.Empty
            && !CharacterCatalog.IsValid((CharacterId)7)
            && !CharacterCatalog.IsValid((CharacterId)(-1)));

        // Ordre d'affichage sélection : vedettes d'abord, 7 distincts.
        CharacterId[] order = CharacterCatalog.DisplayOrder;
        var seen = new HashSet<CharacterId>(order);
        check("icônes : DisplayOrder = Elaphe, Arsalan, Niko, Santa, "
                + "Zia, Kai, Amira",
            order.Length == 7 && seen.Count == 7
            && order[0] == CharacterId.Elaphe
            && order[1] == CharacterId.Arsalan
            && order[2] == CharacterId.Niko
            && order[3] == CharacterId.Santa
            && order[4] == CharacterId.Zia
            && order[5] == CharacterId.Kai
            && order[6] == CharacterId.Amira);
    }
}
