using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace BrasfootCareer
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }

    public class Player
    {
        /// <summary>Identificador estável (transferências, save).</summary>
        public string Id { get; set; }
        /// <summary>Liga em que o atleta está vinculado (ex.: bra-serie-a; muda em transferência internacional).</summary>
        public string LeagueId { get; set; }
        public string Name { get; set; }
        public string Position { get; set; }
        public int Speed { get; set; }
        public int Shooting { get; set; }
        public int Passing { get; set; }
        public int Dribbling { get; set; }
        public int Defense { get; set; }
        public int Stamina { get; set; }
        public string Status { get; set; } = "Não Convocado"; // Titular, Reserva, Não Convocado

        public int Overall => (Speed + Shooting + Passing + Dribbling + Defense + Stamina) / 6;
    }

    public class Team
    {
        /// <summary>Identificador estável (liga, elenco).</summary>
        public string Id { get; set; }
        /// <summary>Liga principal do clube (ex.: bra-serie-a, arg-liga-profesional).</summary>
        public string LeagueId { get; set; }
        public string Name { get; set; }
        public string Country { get; set; }
        public string State { get; set; }
        public string Shield { get; set; }
        public List<Player> Squad { get; set; } = new List<Player>();
        public int Morale { get; set; } = 50;

        public int TeamStrength
        {
            get
            {
                if (Squad.Count == 0)
                    return 50 + (Morale - 50) / 5;
                var baseStrength = (int)Squad.Average(p => p.Overall);
                return baseStrength + (Morale - 50) / 5;
            }
        }

        /// <summary>Força para um jogo usando só os titulares; lista vazia ou nula usa o elenco completo.</summary>
        public int GetMatchStrength(IReadOnlyList<Player> lineup)
        {
            if (lineup == null || lineup.Count == 0)
                return TeamStrength;

            var use = new List<Player>();
            foreach (var p in lineup)
            {
                if (p != null && Squad.Contains(p))
                    use.Add(p);
            }

            if (use.Count == 0)
                return TeamStrength;

            var baseStrength = (int)use.Average(p => p.Overall);
            return baseStrength + (Morale - 50) / 5;
        }
    }

    public class League
    {
        /// <summary>Ex.: bra-serie-a</summary>
        public string Id { get; set; }
        public string Name { get; set; }
        public List<Team> Teams { get; set; } = new List<Team>();
    }

    public class Round
    {
        public int Number { get; set; }
        public List<Game> Games { get; set; } = new List<Game>();
        public Round(int number) { Number = number; }
    }

    public class Game
    {
        public Team HomeTeam { get; set; }
        public Team AwayTeam { get; set; }
        public DateTime Date { get; set; }
        public string CompetitionName { get; set; }
        public string Stadium { get; set; }
        public Game(Team home, Team away) { HomeTeam = home; AwayTeam = away; }
    }

    public class Season
    {
        public League League { get; }
        public Team PlayerTeam { get; }
        private List<Round> rounds = new List<Round>();
        private readonly Dictionary<Team, Standings> table = new Dictionary<Team, Standings>();
        private readonly DateTime seasonStartDate;

        public Season(League league, Team playerTeam)
        {
            League = league;
            PlayerTeam = playerTeam;
            foreach (var team in league.Teams)
                table[team] = new Standings { Team = team };

            seasonStartDate = new DateTime(DateTime.Now.Year, 4, 1);
            rounds = GenerateSchedule(league.Teams);
            rounds.AddRange(GenerateReturno(rounds));
            PopulateMatchMeta();
        }

        public int TotalRounds => rounds.Count;

        public Round GetRound(int roundNumber)
        {
            if (roundNumber < 1 || roundNumber > rounds.Count) return null;
            return rounds[roundNumber - 1];
        }

        public Game GetPlayerGame(int roundNumber)
        {
            var r = GetRound(roundNumber);
            if (r == null) return null;
            return r.Games.FirstOrDefault(g => g.HomeTeam == PlayerTeam || g.AwayTeam == PlayerTeam);
        }

        public bool PlayRound(int roundNumber, IReadOnlyList<Player> playerLineup, Action<int, Game, int, int> onMatchPlayed = null)
        {
            var round = GetRound(roundNumber);
            if (round == null) return false;

            foreach (var game in round.Games)
            {
                IReadOnlyList<Player> homeLineup = game.HomeTeam == PlayerTeam ? playerLineup : null;
                IReadOnlyList<Player> awayLineup = game.AwayTeam == PlayerTeam ? playerLineup : null;
                var result = MatchSimulator.Simulate(game.HomeTeam, game.AwayTeam, homeLineup, awayLineup);
                UpdateTable(game.HomeTeam, game.AwayTeam, result.homeGoals, result.awayGoals);
                onMatchPlayed?.Invoke(round.Number, game, result.homeGoals, result.awayGoals);
            }

            return true;
        }

        private void PopulateMatchMeta()
        {
            foreach (var round in rounds)
            {
                var date = seasonStartDate.AddDays((round.Number - 1) * 7);
                foreach (var g in round.Games)
                {
                    g.Date = date;
                    g.CompetitionName = League?.Name ?? "Campeonato";
                    g.Stadium = $"{g.HomeTeam?.Name} Arena";
                }
            }
        }

        public List<Round> GenerateSchedule(List<Team> allTeams)
        {
            int numTeams = allTeams.Count;
            int numRounds = numTeams - 1;
            List<Round> schedule = new List<Round>();

            // Criamos uma lista de trabalho para não alterar a original
            List<Team> teams = new List<Team>(allTeams);

            for (int r = 0; r < numRounds; r++)
            {
                Round round = new Round(r + 1);

                for (int i = 0; i < numTeams / 2; i++)
                {
                    Team home = teams[i];
                    Team away = teams[numTeams - 1 - i];

                    // Simple alternation per round
                    bool shouldSwap = r % 2 != 0;

                    if (shouldSwap)
                    {
                        var temp = home;
                        home = away;
                        away = temp;
                    }

                    round.Games.Add(new Game(home, away));
                }

                schedule.Add(round);

                // Rotação Circular: Mantém o [0], gira o restante
                Team last = teams[numTeams - 1];
                teams.RemoveAt(numTeams - 1);
                teams.Insert(1, last);
            }

            return schedule;
        }

        private List<Round> GenerateReturno(List<Round> turno)
        {
            List<Round> returno = new List<Round>();
            foreach (var r in turno)
            {
                Round newRound = new Round(r.Number + (turno.Count));
                foreach (var g in r.Games)
                {
                    // Inverte Mandante e Visitante
                    newRound.Games.Add(new Game(g.AwayTeam, g.HomeTeam));
                }
                returno.Add(newRound);
            }
            return returno;
        }

        // PlayFullSeason removido: agora o fluxo é rodada-a-rodada na interface.

        private void UpdateTable(Team home, Team away, int hg, int ag)
        {
            var homeRow = table[home];
            var awayRow = table[away];

            homeRow.Played++;
            awayRow.Played++;
            homeRow.GoalsFor += hg;
            homeRow.GoalsAgainst += ag;
            awayRow.GoalsFor += ag;
            awayRow.GoalsAgainst += hg;

            if (hg > ag)
            {
                homeRow.Wins++;
                awayRow.Losses++;
                homeRow.Points += 3;
            }
            else if (hg < ag)
            {
                awayRow.Wins++;
                homeRow.Losses++;
                awayRow.Points += 3;
            }
            else
            {
                homeRow.Draws++;
                awayRow.Draws++;
                homeRow.Points++;
                awayRow.Points++;
            }
        }

        public void RecordMatchResult(Team home, Team away, int hg, int ag)
        {
            UpdateTable(home, away, hg, ag);
        }

        public List<Standings> GetTable()
        {
            return table.Values.OrderByDescending(r => r.Points)
             .ThenByDescending(r => r.Wins) // Padrão CBF: vitórias como primeiro desempate
             .ThenByDescending(r => (r.GoalsFor - r.GoalsAgainst))
             .ThenByDescending(r => r.GoalsFor)
             .ToList();
        }

        public void PrintTable()
        {
            Console.WriteLine("\nPos  Clube                      P  V  E  D  GP  GC  SG  Pts");
            var tbl = GetTable();
            for (int i = 0; i < tbl.Count; i++)
            {
                var r = tbl[i];
                Console.WriteLine($"{i + 1,2}   {r.Team.Name,-25} {r.Played,2} {r.Wins,2} {r.Draws,2} {r.Losses,2} {r.GoalsFor,3} {r.GoalsAgainst,3} {r.GoalDiff,3} {r.Points,3}");
            }
        }
    }

    public class Match
    {
        public Team HomeTeam { get; }
        public Team AwayTeam { get; }
        public bool IsHome { get; }

        public Match(Team home, Team away, bool isHome)
        {
            HomeTeam = home;
            AwayTeam = away;
            IsHome = isHome;
        }
    }

    public class Standings
    {
        public Team Team { get; set; }
        public int Played { get; set; }
        public int Wins { get; set; }
        public int Draws { get; set; }
        public int Losses { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgainst { get; set; }
        public int Points { get; set; }
        public int GoalDiff => GoalsFor - GoalsAgainst;
    }

    public static class MatchSimulator
    {
        private static readonly Random rnd = new Random();

        public static (int homeGoals, int awayGoals) Simulate(Team home, Team away, IReadOnlyList<Player> homeLineup = null, IReadOnlyList<Player> awayLineup = null)
        {
            var homePower = home.GetMatchStrength(homeLineup) + rnd.Next(0, 15);
            var awayPower = away.GetMatchStrength(awayLineup) + rnd.Next(0, 15);
            var homeChance = homePower / (double)(homePower + awayPower);
            var awayChance = 1.0 - homeChance;

            int homeGoals = Poisson(homeChance * 1.6 + 0.2);
            int awayGoals = Poisson(awayChance * 1.2 + 0.1);
            return (homeGoals, awayGoals);
        }

        private static int Poisson(double mean)
        {
            double L = Math.Exp(-mean);
            int k = 0;
            double p = 1.0;
            do
            {
                k++;
                p *= rnd.NextDouble();
            } while (p > L);
            return k - 1;
        }
    }

    public static class DataFactory
    {
        /// <summary>Compatível com saves antigos que chamavam só o Brasileirão.</summary>
        public static League CreateBrasileirao2026() => LoadLeagueForPlay(Brasileirao.LeagueId);

        /// <summary>Carrega uma competição a partir do banco global ou de layout legado (brasileirao.*).</summary>
        public static League LoadLeagueForPlay(string leagueId)
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                if (string.IsNullOrWhiteSpace(leagueId))
                {
                    Console.WriteLine("LeagueId vazio.");
                    throw new InvalidOperationException("Falha ao carregar liga: LeagueId vazio.");
                }
                leagueId = leagueId.Trim();

                var leaguesPath = Path.Combine(baseDir, GameData.LeaguesFileName);
                var teamsPath = Path.Combine(baseDir, GameData.TeamsFileName);
                var playersPath = Path.Combine(baseDir, GameData.PlayersFileName);
                if (File.Exists(leaguesPath) && File.Exists(teamsPath) && File.Exists(playersPath))
                {
                    var bundle = JsonConvert.DeserializeObject<LeaguesBundleDto>(File.ReadAllText(leaguesPath));
                    var def = bundle?.Leagues?.FirstOrDefault(l =>
                        l != null && string.Equals(l.Id?.Trim(), leagueId, StringComparison.OrdinalIgnoreCase));
                    if (def != null && def.TeamIds != null && def.TeamIds.Count > 0)
                        return BuildLeagueFromWorld(def, teamsPath, playersPath);
                }

                var legacyLeaguePath = Path.Combine(baseDir, "brasileirao.json");
                var legacyTeamsPath = Path.Combine(baseDir, "brasileirao-teams.json");
                var legacyPlayersPath = Path.Combine(baseDir, "brasileirao-players.json");
                if (File.Exists(legacyLeaguePath) && File.Exists(legacyTeamsPath) && File.Exists(legacyPlayersPath))
                {
                    var data = JsonConvert.DeserializeObject<LeagueFileDto>(File.ReadAllText(legacyLeaguePath));
                    if (data?.TeamIds != null && data.TeamIds.Count > 0)
                    {
                        var lid = string.IsNullOrWhiteSpace(data.Id) ? Brasileirao.LeagueId : data.Id.Trim();
                        return LoadBrasileiraoFromSplitFiles(data, legacyTeamsPath, legacyPlayersPath, lid);
                    }
                }

                if (File.Exists(legacyLeaguePath))
                {
                    var data = JsonConvert.DeserializeObject<LeagueFileDto>(File.ReadAllText(legacyLeaguePath));
                    if (data?.Teams != null && data.Teams.Count > 0)
                        return LoadBrasileiraoLegacyEmbedded(data);
                }

                Console.WriteLine($"Não foi possível carregar a liga '{leagueId}'.");
                throw new InvalidOperationException($"Falha ao carregar liga '{leagueId}': arquivos JSON ausentes ou inválidos.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao carregar liga '{leagueId}': {ex.Message}");
                throw new InvalidOperationException($"Falha ao carregar liga '{leagueId}': {ex.Message}");
            }
        }

        private static League BuildLeagueFromWorld(LeagueDefinitionDto def, string teamsPath, string playersPath)
        {
            var teamsRoot = JsonConvert.DeserializeObject<TeamsBundleDto>(File.ReadAllText(teamsPath));
            var playersRoot = JsonConvert.DeserializeObject<PlayersBundleDto>(File.ReadAllText(playersPath));
            if (teamsRoot?.Teams == null || teamsRoot.Teams.Count == 0 || playersRoot?.Players == null)
            {
                Console.WriteLine("teams.json ou players.json vazios.");
                throw new InvalidOperationException("Falha ao carregar liga: arquivos JSON vazios.");
            }

            var leagueId = def.Id.Trim();
            var leagueName = string.IsNullOrWhiteSpace(def.Name) ? leagueId : def.Name.Trim();

            var protoTeams = new List<Team>();
            foreach (var t in teamsRoot.Teams)
            {
                if (t == null || string.IsNullOrWhiteSpace(t.Name))
                    continue;
                var rowLeague = string.IsNullOrWhiteSpace(t.LeagueId) ? null : t.LeagueId.Trim();
                protoTeams.Add(new Team
                {
                    Id = string.IsNullOrWhiteSpace(t.Id) ? null : t.Id.Trim(),
                    Name = t.Name.Trim(),
                    LeagueId = rowLeague ?? "",
                    Country = t.Country?.Trim() ?? "",
                    State = t.State?.Trim() ?? "",
                    Shield = string.IsNullOrWhiteSpace(t.Shield)
                        ? (t.State?.Trim() ?? "")
                        : t.Shield.Trim(),
                    Morale = t.Morale.HasValue ? Math.Clamp(t.Morale.Value, 0, 100) : 50
                });
            }

            EnsureBrasileiraoIds(new League { Id = leagueId, Name = leagueName, Teams = protoTeams });
            var byTeamId = protoTeams.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

            var squadByTeam = new Dictionary<string, List<Player>>(StringComparer.OrdinalIgnoreCase);
            foreach (var pj in playersRoot.Players)
            {
                if (pj == null || string.IsNullOrWhiteSpace(pj.Name))
                    continue;
                var tid = pj.TeamId?.Trim();
                if (string.IsNullOrEmpty(tid) || !byTeamId.TryGetValue(tid, out var teamRow))
                    continue;

                var effLeague = string.IsNullOrWhiteSpace(pj.LeagueId)
                    ? (string.IsNullOrWhiteSpace(teamRow.LeagueId) ? leagueId : teamRow.LeagueId)
                    : pj.LeagueId.Trim();

                if (!string.Equals(effLeague, leagueId, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!squadByTeam.TryGetValue(tid, out var list))
                {
                    list = new List<Player>();
                    squadByTeam[tid] = list;
                }

                list.Add(new Player
                {
                    Id = string.IsNullOrWhiteSpace(pj.Id) ? null : pj.Id.Trim(),
                    LeagueId = effLeague,
                    Name = pj.Name.Trim(),
                    Position = (pj.Position ?? "").Trim(),
                    Speed = Math.Clamp(pj.Speed, 0, 100),
                    Shooting = Math.Clamp(pj.Shooting, 0, 100),
                    Passing = Math.Clamp(pj.Passing, 0, 100),
                    Dribbling = Math.Clamp(pj.Dribbling, 0, 100),
                    Defense = Math.Clamp(pj.Defense, 0, 100),
                    Stamina = Math.Clamp(pj.Stamina, 0, 100)
                });
            }

            var league = new League { Id = leagueId, Name = leagueName };
            foreach (var rawId in def.TeamIds)
            {
                if (string.IsNullOrWhiteSpace(rawId))
                    continue;
                var tid = rawId.Trim();
                if (!byTeamId.TryGetValue(tid, out var src))
                    continue;
                squadByTeam.TryGetValue(tid, out var squad);
                league.Teams.Add(new Team
                {
                    Id = src.Id,
                    LeagueId = src.LeagueId,
                    Name = src.Name,
                    Country = src.Country,
                    State = src.State,
                    Shield = src.Shield,
                    Morale = src.Morale,
                    Squad = squad ?? new List<Player>()
                });
            }

            if (league.Teams.Count == 0)
            {
                Console.WriteLine("Nenhum time da competição encontrado em teams.json.");
                throw new InvalidOperationException("Falha ao carregar liga: nenhum time encontrado nos arquivos JSON.");
            }

            EnsureBrasileiraoIds(league);
            return league;
        }

        private static League LoadBrasileiraoFromSplitFiles(LeagueFileDto data, string teamsPath, string playersPath, string competitionLeagueId)
        {
            var teamsRoot = JsonConvert.DeserializeObject<TeamsBundleDto>(File.ReadAllText(teamsPath));
            var playersRoot = JsonConvert.DeserializeObject<PlayersBundleDto>(File.ReadAllText(playersPath));
            if (teamsRoot?.Teams == null || teamsRoot.Teams.Count == 0 || playersRoot?.Players == null)
            {
                Console.WriteLine("Arquivos de clubes ou atletas vazios.");
                throw new InvalidOperationException("Falha ao carregar liga: arquivos JSON vazios.");
            }

            var leagueMetaId = string.IsNullOrWhiteSpace(data.Id) ? competitionLeagueId : data.Id.Trim();
            var leagueMetaName = string.IsNullOrWhiteSpace(data.Name) ? leagueMetaId : data.Name.Trim();
            var fallbackLeague = competitionLeagueId ?? leagueMetaId;

            var protoTeams = new List<Team>();
            foreach (var t in teamsRoot.Teams)
            {
                if (t == null || string.IsNullOrWhiteSpace(t.Name))
                    continue;
                var tl = string.IsNullOrWhiteSpace(t.LeagueId) ? fallbackLeague : t.LeagueId.Trim();
                protoTeams.Add(new Team
                {
                    Id = string.IsNullOrWhiteSpace(t.Id) ? null : t.Id.Trim(),
                    Name = t.Name.Trim(),
                    LeagueId = tl ?? "",
                    Country = t.Country?.Trim() ?? "",
                    State = t.State?.Trim() ?? "",
                    Shield = string.IsNullOrWhiteSpace(t.Shield)
                        ? (t.State?.Trim() ?? "")
                        : t.Shield.Trim(),
                    Morale = t.Morale.HasValue ? Math.Clamp(t.Morale.Value, 0, 100) : 50
                });
            }

            EnsureBrasileiraoIds(new League { Id = leagueMetaId, Name = leagueMetaName, Teams = protoTeams });
            var byTeamId = protoTeams.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

            var squadByTeam = new Dictionary<string, List<Player>>(StringComparer.OrdinalIgnoreCase);
            foreach (var pj in playersRoot.Players)
            {
                if (pj == null || string.IsNullOrWhiteSpace(pj.Name))
                    continue;
                var tid = pj.TeamId?.Trim();
                if (string.IsNullOrEmpty(tid))
                    continue;
                if (!squadByTeam.TryGetValue(tid, out var list))
                {
                    list = new List<Player>();
                    squadByTeam[tid] = list;
                }

                var plLeague = string.IsNullOrWhiteSpace(pj.LeagueId)
                    ? (byTeamId.TryGetValue(tid, out var tr) ? tr.LeagueId : fallbackLeague)
                    : pj.LeagueId.Trim();

                list.Add(new Player
                {
                    Id = string.IsNullOrWhiteSpace(pj.Id) ? null : pj.Id.Trim(),
                    LeagueId = plLeague ?? fallbackLeague ?? "",
                    Name = pj.Name.Trim(),
                    Position = (pj.Position ?? "").Trim(),
                    Speed = Math.Clamp(pj.Speed, 0, 100),
                    Shooting = Math.Clamp(pj.Shooting, 0, 100),
                    Passing = Math.Clamp(pj.Passing, 0, 100),
                    Dribbling = Math.Clamp(pj.Dribbling, 0, 100),
                    Defense = Math.Clamp(pj.Defense, 0, 100),
                    Stamina = Math.Clamp(pj.Stamina, 0, 100)
                });
            }

            var league = new League { Id = leagueMetaId, Name = leagueMetaName };
            foreach (var rawId in data.TeamIds)
            {
                if (string.IsNullOrWhiteSpace(rawId))
                    continue;
                var tid = rawId.Trim();
                if (!byTeamId.TryGetValue(tid, out var src))
                    continue;
                squadByTeam.TryGetValue(tid, out var squad);
                league.Teams.Add(new Team
                {
                    Id = src.Id,
                    LeagueId = src.LeagueId,
                    Name = src.Name,
                    Country = src.Country,
                    State = src.State,
                    Shield = src.Shield,
                    Morale = src.Morale,
                    Squad = squad ?? new List<Player>()
                });
            }

            if (league.Teams.Count == 0)
            {
                Console.WriteLine("Nenhum time da lista TeamIds encontrado.");
                throw new InvalidOperationException("Falha ao carregar liga: nenhum time encontrado nos arquivos JSON.");
            }

            EnsureBrasileiraoIds(league);
            return league;
        }

        private static void ApplyLeagueIdToRoster(League league, string leagueId)
        {
            if (league == null || string.IsNullOrWhiteSpace(leagueId))
                return;
            foreach (var team in league.Teams)
            {
                team.LeagueId = leagueId;
                foreach (var p in team.Squad)
                    p.LeagueId = leagueId;
            }
        }

        private static League LoadBrasileiraoLegacyEmbedded(LeagueFileDto data)
        {
            var league = new League
            {
                Id = string.IsNullOrWhiteSpace(data.Id) ? Brasileirao.LeagueId : data.Id.Trim(),
                Name = string.IsNullOrWhiteSpace(data.Name) ? "Brasileirão Série A" : data.Name.Trim()
            };
            var lid = league.Id;

            foreach (var t in data.Teams)
            {
                if (t == null || string.IsNullOrWhiteSpace(t.Name))
                    continue;

                var team = new Team
                {
                    Id = string.IsNullOrWhiteSpace(t.Id) ? null : t.Id.Trim(),
                    LeagueId = lid,
                    Name = t.Name.Trim(),
                    Country = t.Country?.Trim() ?? "",
                    State = t.State?.Trim() ?? "",
                    Shield = string.IsNullOrWhiteSpace(t.Shield)
                        ? (t.State?.Trim() ?? "")
                        : t.Shield.Trim(),
                    Morale = t.Morale.HasValue ? Math.Clamp(t.Morale.Value, 0, 100) : 50
                };

                if (t.Squad != null)
                {
                    foreach (var pj in t.Squad)
                    {
                        if (pj == null || string.IsNullOrWhiteSpace(pj.Name))
                            continue;
                        team.Squad.Add(new Player
                        {
                            Id = string.IsNullOrWhiteSpace(pj.Id) ? null : pj.Id.Trim(),
                            LeagueId = lid,
                            Name = pj.Name.Trim(),
                            Position = (pj.Position ?? "").Trim(),
                            Speed = Math.Clamp(pj.Speed, 0, 100),
                            Shooting = Math.Clamp(pj.Shooting, 0, 100),
                            Passing = Math.Clamp(pj.Passing, 0, 100),
                            Dribbling = Math.Clamp(pj.Dribbling, 0, 100),
                            Defense = Math.Clamp(pj.Defense, 0, 100),
                            Stamina = Math.Clamp(pj.Stamina, 0, 100)
                        });
                    }
                }

                league.Teams.Add(team);
            }

            if (league.Teams.Count == 0)
            {
                Console.WriteLine("Nenhum time válido no JSON.");
                throw new InvalidOperationException("Falha ao carregar liga: nenhum time válido no arquivo JSON.");
            }

            EnsureBrasileiraoIds(league);
            return league;
        }

        /// <summary>Garante Id da liga, slugs únicos por time e {teamId}-p-{índice} nos jogadores sem Id.</summary>
        internal static void EnsureBrasileiraoIds(League league)
        {
            if (league == null) return;
            if (string.IsNullOrWhiteSpace(league.Id))
                league.Id = Brasileirao.LeagueId;

            var usedTeamIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var team in league.Teams)
            {
                if (string.IsNullOrWhiteSpace(team.Id))
                {
                    var baseSlug = Slugify(team.Name);
                    var id = baseSlug;
                    for (var n = 1; usedTeamIds.Contains(id); n++)
                        id = baseSlug + "-" + n;
                    team.Id = id;
                }
                usedTeamIds.Add(team.Id);

                for (var i = 0; i < team.Squad.Count; i++)
                {
                    var p = team.Squad[i];
                    if (string.IsNullOrWhiteSpace(p.Id))
                        p.Id = team.Id + "-p-" + i;
                }
            }
        }

        private static string Slugify(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "time";
            var t = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            char last = '-';
            foreach (var ch in t)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark)
                    continue;
                if (char.IsAsciiLetterOrDigit(ch))
                {
                    sb.Append(ch);
                    last = ch;
                }
                else if (char.IsWhiteSpace(ch) || ch == '-' || ch == '.' || ch == '_' || ch == '/')
                {
                    if (last != '-')
                    {
                        sb.Append('-');
                        last = '-';
                    }
                }
            }
            var s = sb.ToString().Trim('-');
            while (s.Contains("--", StringComparison.Ordinal))
                s = s.Replace("--", "-", StringComparison.Ordinal);
            return string.IsNullOrEmpty(s) ? "time" : s;
        }

        private sealed class LeaguesBundleDto
        {
            public List<LeagueDefinitionDto> Leagues { get; set; }
        }

        private sealed class LeagueDefinitionDto
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public List<string> TeamIds { get; set; }
        }

        private sealed class LeagueFileDto
        {
            public string Id { get; set; }
            public string Name { get; set; }
            /// <summary>Ordem dos participantes no campeonato (ids dos clubes).</summary>
            public List<string> TeamIds { get; set; }
            /// <summary>Formato antigo: clubes com elenco no mesmo arquivo.</summary>
            public List<TeamFileDto> Teams { get; set; }
        }

        private sealed class TeamsBundleDto
        {
            public List<TeamFileDto> Teams { get; set; }
        }

        private sealed class PlayersBundleDto
        {
            public List<PlayerRosterDto> Players { get; set; }
        }

        private sealed class PlayerRosterDto
        {
            public string Id { get; set; }
            public string TeamId { get; set; }
            /// <summary>Liga atual do atleta (alinhada ao time após transferência).</summary>
            public string LeagueId { get; set; }
            public string Name { get; set; }
            public string Position { get; set; }
            public int Speed { get; set; }
            public int Shooting { get; set; }
            public int Passing { get; set; }
            public int Dribbling { get; set; }
            public int Defense { get; set; }
            public int Stamina { get; set; }
        }

        private sealed class TeamFileDto
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public string LeagueId { get; set; }
            public string Country { get; set; }
            public string State { get; set; }
            public string Shield { get; set; }
            public int? Morale { get; set; }
            public List<PlayerFileDto> Squad { get; set; }
        }

        private sealed class PlayerFileDto
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public string Position { get; set; }
            public int Speed { get; set; }
            public int Shooting { get; set; }
            public int Passing { get; set; }
            public int Dribbling { get; set; }
            public int Defense { get; set; }
            public int Stamina { get; set; }
        }

    }
}
