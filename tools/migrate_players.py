import json
import random
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PLAYERS_PATH = ROOT / "players.json"
TEAMS_PATH = ROOT / "teams.json"
LEAGUES_PATH = ROOT / "leagues.json"


def clamp(x: int) -> int:
    return max(1, min(99, int(x)))


def main() -> None:
    leagues = json.loads(LEAGUES_PATH.read_text(encoding="utf-8"))
    serie_a = next(l for l in leagues["Leagues"] if l["Id"] == "bra-serie-a")
    serie_a_team_ids = set(serie_a["TeamIds"])

    teams_doc = json.loads(TEAMS_PATH.read_text(encoding="utf-8"))
    serie_a_teams = [
        t["Id"]
        for t in teams_doc["Teams"]
        if t.get("LeagueId") == "bra-serie-a" and t["Id"] in serie_a_team_ids
    ]
    serie_a_teams.sort()

    pdoc = json.loads(PLAYERS_PATH.read_text(encoding="utf-8"))
    players = pdoc["Players"]

    # 1) rewrite ids to stable sequential ids (independent of TeamId)
    players_sorted = sorted(
        players,
        key=lambda p: (p.get("LeagueId", ""), p.get("TeamId", ""), p.get("Name", "")),
    )
    for i, p in enumerate(players_sorted, start=1):
        p["Id"] = f"p-{i:06d}"

    # 2) add 60 random players to Serie A clubs
    first = [
        "João",
        "Pedro",
        "Lucas",
        "Mateus",
        "Gabriel",
        "Rafael",
        "Bruno",
        "Guilherme",
        "Felipe",
        "Thiago",
        "Matheus",
        "Diego",
        "Caio",
        "Arthur",
        "Enzo",
        "Vitor",
        "Igor",
        "Renan",
        "Henrique",
        "André",
        "Eduardo",
    ]
    last = [
        "Silva",
        "Santos",
        "Oliveira",
        "Souza",
        "Lima",
        "Pereira",
        "Ferreira",
        "Almeida",
        "Costa",
        "Gomes",
        "Ribeiro",
        "Carvalho",
        "Rocha",
        "Barbosa",
        "Martins",
        "Araújo",
        "Teixeira",
        "Correia",
        "Dias",
        "Moreira",
    ]
    positions = ["GK", "RB", "CB", "LB", "DM", "CM", "CAM", "RW", "LW", "ST"]

    rnd = random.Random(42)
    existing_names = {(p.get("TeamId"), p.get("Name")) for p in players}

    start_index = len(players_sorted) + 1
    added = 0
    for k in range(60):
        team_id = serie_a_teams[k % len(serie_a_teams)]
        pos = rnd.choice(positions)
        base = rnd.randint(45, 82)

        if pos == "GK":
            sp, sh, pa, dr, de, st = base - 10, base - 25, base - 5, base - 20, base + 10, base
        elif pos in ("CB", "RB", "LB"):
            sp, sh, pa, dr, de, st = base, base - 15, base - 2, base - 8, base + 8, base + 3
        elif pos in ("DM",):
            sp, sh, pa, dr, de, st = base, base - 8, base + 6, base, base + 4, base + 6
        elif pos in ("CM", "CAM"):
            sp, sh, pa, dr, de, st = base + 2, base + 2, base + 8, base + 6, base - 6, base + 4
        else:
            sp, sh, pa, dr, de, st = base + 8, base + 10, base, base + 8, base - 12, base + 2

        name = f"{rnd.choice(first)} {rnd.choice(last)}"
        tries = 0
        while (team_id, name) in existing_names and tries < 10:
            name = f"{rnd.choice(first)} {rnd.choice(last)}"
            tries += 1
        existing_names.add((team_id, name))

        players.append(
            {
                "Id": f"p-{start_index + k:06d}",
                "Name": name,
                "Position": pos,
                "Speed": clamp(sp),
                "Shooting": clamp(sh),
                "Passing": clamp(pa),
                "Dribbling": clamp(dr),
                "Defense": clamp(de),
                "Stamina": clamp(st),
                "TeamId": team_id,
                "LeagueId": "bra-serie-a",
            }
        )
        added += 1

    PLAYERS_PATH.write_text(
        json.dumps({"Players": players}, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(f"players_total={len(players)} added={added}")


if __name__ == "__main__":
    main()

