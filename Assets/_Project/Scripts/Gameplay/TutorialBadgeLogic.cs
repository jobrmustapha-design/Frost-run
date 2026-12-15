using System;

namespace PereNoelDash
{
    /// <summary>
    /// LOGIQUE PURE du tutoriel de début de course FROST RUN (aucun
    /// UnityEngine : testable hors éditeur dans tools/logic-tests,
    /// comme CollisionLogic / TrackPlanner).
    ///
    /// Directive Mustapha (4.0.1) : les textes d'action sur les
    /// obstacles (SAUTE / GLISSE / ESQUIVE, badges trains inclus) ne
    /// s'affichent qu'au tout début de la course, sur les 3 premiers
    /// obstacles d'enseignement — un par geste : glisser gauche/droite
    /// (Dodge), glisser bas (Slide), sauter (Jump) — puis disparaissent
    /// définitivement pendant la course. Hors début, aucun texte sur
    /// les obstacles.
    ///
    /// Règle exacte : un badge est autorisé si et seulement si
    ///  1. l'obstacle appartient à l'une des 3 premières rangées
    ///     spawnées de la course (les rangées tutoriel du
    ///     TrackPlanner : barrière SAUTE, arche GLISSE, bonhomme
    ///     ESQUIVE, tous au centre) ;
    ///  2. son action est un geste enseignable (Jump / Slide / Dodge,
    ///     jamais Ramp) ;
    ///  3. ce geste n'a pas encore été enseigné dans cette course
    ///     (masque des gestes déjà montrés).
    /// Conséquences : au maximum 3 badges par course, un par geste,
    /// jamais après la 3e rangée, jamais deux fois le même geste
    /// (les obstacles latéraux des rangées tutoriel, ex. caisses
    /// SAUTE à côté de l'arche GLISSE, n'ont pas de badge), et aucun
    /// badge train/wagon (ils arrivent à partir de la 4e rangée).
    /// Le masque est remis à zéro à chaque nouvelle course
    /// (TrackManager.ClearRun) ; une reprise/continue en pleine
    /// course ne le réarme pas.
    /// </summary>
    public static class TutorialBadgeLogic
    {
        /// <summary>Nombre de rangées de début de course éligibles
        /// (rangées tutoriel 0, 1, 2 du TrackPlanner).</summary>
        public const int TutorialBeatCount = 3;

        /// <summary>Masque des 3 gestes enseignés (Jump|Slide|Dodge).</summary>
        public const int AllActionsMask =
            (1 << (int)ObstacleAction.Jump) |
            (1 << (int)ObstacleAction.Slide) |
            (1 << (int)ObstacleAction.Dodge);

        /// <summary>Bit du geste dans le masque, 0 si non enseignable
        /// (Ramp : la rampe n'a jamais de badge tutoriel).</summary>
        public static int BitFor(ObstacleAction action)
        {
            switch (action)
            {
                case ObstacleAction.Jump:
                case ObstacleAction.Slide:
                case ObstacleAction.Dodge:
                    return 1 << (int)action;
                default:
                    return 0;
            }
        }

        /// <summary>Rangée de début de course éligible au tutoriel ?
        /// beatSpawnIndex : rangée spawnée n°0, 1, 2... de la course
        /// (-1 = spawn hors course, ex. debug/QA : jamais éligible).</summary>
        public static bool IsTutorialBeat(int beatSpawnIndex)
        {
            return beatSpawnIndex >= 0 && beatSpawnIndex < TutorialBeatCount;
        }

        /// <summary>Décision badge pour un obstacle qui vient de
        /// spawner. taughtMask : gestes déjà enseignés cette course.</summary>
        public static bool ShouldShowBadge(ObstacleAction action,
            int beatSpawnIndex, int taughtMask)
        {
            int bit = BitFor(action);
            return bit != 0
                && IsTutorialBeat(beatSpawnIndex)
                && (taughtMask & bit) == 0;
        }

        /// <summary>Marque le geste comme enseigné (à appeler dès que
        /// ShouldShowBadge a répondu vrai, même si l'affichage global
        /// des badges est coupé : le tutoriel ne doit jamais
        /// réapparaître plus tard dans la course).</summary>
        public static int MarkTaught(int taughtMask, ObstacleAction action)
        {
            return taughtMask | BitFor(action);
        }

        /// <summary>Les 3 gestes ont-ils tous été enseignés ?</summary>
        public static bool IsComplete(int taughtMask)
        {
            return (taughtMask & AllActionsMask) == AllActionsMask;
        }
    }
}
