namespace BrasfootCareer
{
    /// <summary>
    /// Modo carreira atual: disputar o Brasileirão Série A (dados vêm do banco global).
    /// </summary>
    public static class Brasileirao
    {
        public const string LeagueId = "bra-serie-a";

        /// <summary>Monta a competição a partir de leagues/teams/players (filtra por este id).</summary>
        public static League Load() => DataFactory.LoadLeagueForPlay(LeagueId);
    }
}
