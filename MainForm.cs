using System;
using System.Collections;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BrasfootCareer
{
    public class MainForm : Form
    {
        private ComboBox cboTeams;
        private Button btnStart;
        private Button btnStartLiveMatch;
        private ComboBox cboLiveSpeed;
        private ComboBox cboFormation;
        private Button btnPausar;
        private TextBox txtLog;
        private ListBox lstLiveEventLog;
        private ListView lvTable;
        private Label lblStatus;
        private League league;
        private Season season;
        private Team playerTeam;
        private int currentRound;

        private Label lblNextHeader;
        private Label lblNextMeta;
        private DataGridView dgvRoster;
        private Label lblRosterHint;
        private GroupBox panelSubstituicoes;

        private Label lblLiveMinute;
        private Label lblLivePossession;
        private Label lblLiveShots;
        private Label lblLiveCorners;
        private Label lblLiveFouls;
        private Label lblLiveCards;

        private Label lblSubs;
        private ComboBox cboSubOut;
        private ComboBox cboSubIn;
        private Button btnConfirmSub;
        private Label lblSubsLeft;

        private System.Windows.Forms.Timer liveMatchTimer;
        private LiveMatchState liveMatchState;
        private bool isPaused = false;
        private int substitutionsLeft = 5;

        public enum Formation
        {
            FourFourTwo,
            FourThreeThree,
            ThreeFiveTwo,
            ThreeFourThree,
            FourFiveOne,
            FiveThreeTwo,
            FiveFourOne
        }

        public MainForm()
        {
            Text = "Brasfoot Career";
            Size = new Size(1300, 900);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            InitializeComponents();
            LoadLeague();
        }

        private void InitializeComponents()
        {
            var lblTitle = new Label
            {
                Text = "Brasileirão — modo carreira (v1)",
                Location = new Point(20, 10),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold)
            };

            var lblTeam = new Label
            {
                Text = "Escolha seu time:",
                Location = new Point(20, 50),
                AutoSize = true
            };

            cboTeams = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(20, 75),
                Size = new Size(360, 26)
            };
            cboTeams.DisplayMember = "Name";

            btnStart = new Button
            {
                Text = "Iniciar Temporada",
                Location = new Point(400, 74),
                Size = new Size(150, 28)
            };
            btnStart.Click += BtnStart_Click;

            btnStartLiveMatch = new Button
            {
                Text = "Partida ao vivo",
                Location = new Point(560, 74),
                Size = new Size(120, 28),
                Enabled = false
            };
            btnStartLiveMatch.Click += BtnStartLiveMatch_Click;

            cboLiveSpeed = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(690, 74),
                Size = new Size(140, 26)
            };
            cboLiveSpeed.Items.AddRange(new object[]
            {
                "Lenta (90s)",
                "Normal (45s)",
                "Rápida (20s)",
                "Super rápida (9s)"
            });
            cboLiveSpeed.SelectedIndex = 1;
            cboLiveSpeed.SelectedIndexChanged += CboLiveSpeed_SelectedIndexChanged;

            cboFormation = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(840, 74),
                Size = new Size(120, 26)
            };
            cboFormation.Items.AddRange(new object[]
            {
                "4-4-2",
                "4-3-3",
                "3-5-2",
                "3-4-3",
                "4-5-1",
                "5-3-2",
                "5-4-1"
            });
            cboFormation.SelectedIndex = 0;
            cboFormation.SelectedIndexChanged += CboFormation_SelectedIndexChanged;

            btnPausar = new Button
            {
                Text = "Pausar Partida",
                Location = new Point(970, 74),
                Size = new Size(120, 28),
                Enabled = false
            };
            btnPausar.Click += BtnPausar_Click;

            lblStatus = new Label
            {
                Text = "Selecione um time e inicie a temporada.",
                Location = new Point(20, 110),
                AutoSize = true
            };

            lblLiveMinute = new Label
            {
                Text = "Minuto: 0'",
                Location = new Point(650, 120),
                Size = new Size(630, 20),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            lblLivePossession = new Label
            {
                Text = "Posse: 50% x 50%",
                Location = new Point(650, 145),
                Size = new Size(630, 20)
            };

            lblLiveShots = new Label
            {
                Text = "Chutes: 0 x 0",
                Location = new Point(650, 170),
                Size = new Size(630, 20)
            };

            lblLiveCorners = new Label
            {
                Text = "Escanteios: 0 x 0",
                Location = new Point(650, 195),
                Size = new Size(630, 20)
            };

            lblLiveFouls = new Label
            {
                Text = "Faltas: 0 x 0",
                Location = new Point(650, 220),
                Size = new Size(630, 20)
            };

            lblLiveCards = new Label
            {
                Text = "Cartões: 0/0 x 0/0",
                Location = new Point(650, 245),
                Size = new Size(630, 20)
            };

            panelSubstituicoes = new GroupBox
            {
                Location = new Point(20, 780),
                Size = new Size(610, 110),
                Text = "Substituições",
                Visible = false
            };

            lblSubs = new Label
            {
                Text = "Saindo:",
                Location = new Point(10, 25),
                AutoSize = true,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold)
            };

            cboSubOut = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(10, 45),
                Size = new Size(160, 26),
                Enabled = false
            };
            cboSubOut.DisplayMember = "Name";

            var lblArrow = new Label
            {
                Text = "→",
                Location = new Point(180, 48),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold)
            };

            var lblSubIn = new Label
            {
                Text = "Entrando:",
                Location = new Point(210, 25),
                AutoSize = true,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold)
            };

            cboSubIn = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(210, 45),
                Size = new Size(140, 26),
                Enabled = false
            };
            cboSubIn.DisplayMember = "Name";

            btnConfirmSub = new Button
            {
                Text = "Confirmar",
                Location = new Point(10, 75),
                Size = new Size(100, 28),
                Enabled = false
            };
            btnConfirmSub.Click += BtnConfirmSub_Click;

            lblSubsLeft = new Label
            {
                Text = "Restam: 5",
                Location = new Point(120, 75),
                AutoSize = true,
                Font = new Font("Segoe UI", 8F)
            };

            panelSubstituicoes.Controls.Add(lblSubs);
            panelSubstituicoes.Controls.Add(cboSubOut);
            panelSubstituicoes.Controls.Add(lblArrow);
            panelSubstituicoes.Controls.Add(lblSubIn);
            panelSubstituicoes.Controls.Add(cboSubIn);
            panelSubstituicoes.Controls.Add(btnConfirmSub);
            panelSubstituicoes.Controls.Add(lblSubsLeft);

            var pnlLeft = new Panel
            {
                Location = new Point(20, 120),
                Size = new Size(610, 650),
                BorderStyle = BorderStyle.FixedSingle
            };

            lblNextHeader = new Label
            {
                Location = new Point(10, 10),
                Size = new Size(588, 30),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Text = "Próxima partida"
            };

            lblNextMeta = new Label
            {
                Location = new Point(10, 45),
                Size = new Size(588, 65),
                Font = new Font("Segoe UI", 9F),
                Text = "Data:\nCompetição:\nEstádio:"
            };

            lblRosterHint = new Label
            {
                Location = new Point(10, 115),
                Size = new Size(588, 28),
                ForeColor = Color.DimGray,
                Text = "Escalação: marque 11 titulares antes de jogar a rodada."
            };

            dgvRoster = new DataGridView
            {
                Location = new Point(10, 148),
                Size = new Size(588, 488),
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToResizeColumns = true,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                ReadOnly = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Enabled = false
            };
            dgvRoster.RowTemplate.Height = 22;

            var colPos = new DataGridViewTextBoxColumn { Name = "Pos", HeaderText = "Pos", Width = 40, ReadOnly = true };
            var colNome = new DataGridViewTextBoxColumn { Name = "Nome", HeaderText = "Nome", Width = 145, ReadOnly = true };
            var colOvr = new DataGridViewTextBoxColumn { Name = "OVR", HeaderText = "OVR", Width = 42, ReadOnly = true };
            var colSpd = new DataGridViewTextBoxColumn { Name = "SPD", HeaderText = "SPD", Width = 42, ReadOnly = true };
            var colSht = new DataGridViewTextBoxColumn { Name = "SHT", HeaderText = "SHT", Width = 42, ReadOnly = true };
            var colPas = new DataGridViewTextBoxColumn { Name = "PAS", HeaderText = "PAS", Width = 42, ReadOnly = true };
            var colDri = new DataGridViewTextBoxColumn { Name = "DRI", HeaderText = "DRI", Width = 42, ReadOnly = true };
            var colDef = new DataGridViewTextBoxColumn { Name = "DEF", HeaderText = "DEF", Width = 42, ReadOnly = true };
            var colSta = new DataGridViewTextBoxColumn { Name = "STA", HeaderText = "STA", Width = 42, ReadOnly = true };
            var colStatus = new DataGridViewComboBoxColumn
            {
                Name = "Status",
                HeaderText = "Status",
                Width = 100,
                Items = { "Titular", "Reserva", "Não Convocado" },
                FlatStyle = FlatStyle.Flat
            };

            dgvRoster.Columns.AddRange(new DataGridViewColumn[] { colPos, colNome, colOvr, colSpd, colSht, colPas, colDri, colDef, colSta, colStatus });
            dgvRoster.CellValueChanged += DgvRoster_CellValueChanged;

            pnlLeft.Controls.Add(lblNextHeader);
            pnlLeft.Controls.Add(lblNextMeta);
            pnlLeft.Controls.Add(lblRosterHint);
            pnlLeft.Controls.Add(dgvRoster);

            txtLog = new TextBox
            {
                Location = new Point(650, 275),
                Size = new Size(630, 160),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9F)
            };

            lstLiveEventLog = new ListBox
            {
                Location = new Point(650, 275),
                Size = new Size(630, 160),
                Visible = false
            };

            lvTable = new ListView
            {
                Location = new Point(650, 445),
                Size = new Size(630, 435),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable
            };
            lvTable.Columns.Add("Pos", 35, HorizontalAlignment.Center);
            lvTable.Columns.Add("Clube", 210, HorizontalAlignment.Left);
            lvTable.Columns.Add("P", 25, HorizontalAlignment.Center);
            lvTable.Columns.Add("V", 25, HorizontalAlignment.Center);
            lvTable.Columns.Add("E", 25, HorizontalAlignment.Center);
            lvTable.Columns.Add("D", 25, HorizontalAlignment.Center);
            lvTable.Columns.Add("GP", 35, HorizontalAlignment.Center);
            lvTable.Columns.Add("GC", 35, HorizontalAlignment.Center);
            lvTable.Columns.Add("SG", 35, HorizontalAlignment.Center);
            lvTable.Columns.Add("Pts", 40, HorizontalAlignment.Center);
            
            // Ajustar colunas para preencher todo o espaço disponível
            lvTable.Columns[lvTable.Columns.Count - 1].Width = -2;

            Controls.Add(lblTitle);
            Controls.Add(lblTeam);
            Controls.Add(cboTeams);
            Controls.Add(btnStart);
            Controls.Add(btnStartLiveMatch);
            Controls.Add(cboLiveSpeed);
            Controls.Add(cboFormation);
            Controls.Add(btnPausar);
            Controls.Add(lblStatus);
            Controls.Add(lblLiveMinute);
            Controls.Add(lblLivePossession);
            Controls.Add(lblLiveShots);
            Controls.Add(lblLiveCorners);
            Controls.Add(lblLiveFouls);
            Controls.Add(lblLiveCards);
            Controls.Add(pnlLeft);
            Controls.Add(panelSubstituicoes);
            Controls.Add(txtLog);
            Controls.Add(lstLiveEventLog);
            Controls.Add(lvTable);

            liveMatchTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            liveMatchTimer.Tick += LiveMatchTimer_Tick;
        }

        private void LoadLeague()
        {
            league = Brasileirao.Load();
            league.Teams = league.Teams.OrderBy(t => t.Name).ToList();

            cboTeams.Items.Clear();
            foreach (var team in league.Teams)
                cboTeams.Items.Add(team);

            if (cboTeams.Items.Count > 0)
                cboTeams.SelectedIndex = 0;
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            if (cboTeams.SelectedItem is not Team selected)
                return;

            playerTeam = selected;
            season = new Season(league, playerTeam);
            currentRound = 1;

            txtLog.Clear();
            lvTable.Items.Clear();
            UpdateTable(season.GetTable());

            cboTeams.Enabled = false;
            btnStart.Enabled = false;
            btnStartLiveMatch.Enabled = true;
            cboLiveSpeed.Enabled = true;
            dgvRoster.Enabled = true;

            lstLiveEventLog.Items.Clear();
            lblLiveMinute.Text = "Minuto: 0'";
            lblLivePossession.Text = "Posse: 50% x 50%";
            lblLiveShots.Text = "Chutes: 0 x 0";
            lblLiveCorners.Text = "Escanteios: 0 x 0";
            lblLiveFouls.Text = "Faltas: 0 x 0";
            lblLiveCards.Text = "Cartões: 0/0 x 0/0";

            LoadRosterForSelection();
            UpdateNextMatchPanel();
            lblStatus.Text = $"Temporada iniciada: {playerTeam.Name}.";
        }

        private void LoadRosterForSelection()
        {
            dgvRoster.Rows.Clear();
            if (playerTeam?.Squad == null)
                return;

            // ordem padrão: por posição (GK -> DEF -> MID -> ATK), depois OVR desc, depois Nome
            var ordered = playerTeam.Squad
                .OrderBy(p => GetPositionRank(p.Position))
                .ThenByDescending(p => p.Overall)
                .ThenBy(p => p.Name)
                .ToList();

            foreach (var p in ordered)
            {
                var rowIndex = dgvRoster.Rows.Add(
                    (p.Position ?? "").Trim(),
                    p.Name ?? "",
                    p.Overall.ToString(),
                    p.Speed.ToString(),
                    p.Shooting.ToString(),
                    p.Passing.ToString(),
                    p.Dribbling.ToString(),
                    p.Defense.ToString(),
                    p.Stamina.ToString(),
                    p.Status
                );
                dgvRoster.Rows[rowIndex].Tag = p;
            }

            lblRosterHint.Text = ordered.Count == 0
                ? "Elenco vazio."
                : ordered.Count < 11
                    ? $"Seu elenco tem {ordered.Count}. Marque todos."
                    : "Escalação: defina status dos jogadores (11 titulares, até 11 reservas).";

            // pré-define os 11 melhores como Titular
            var preselect = ordered
                .OrderByDescending(p => p.Overall)
                .ThenBy(p => p.Name)
                .Take(Math.Min(11, ordered.Count))
                .ToHashSet();

            foreach (DataGridViewRow row in dgvRoster.Rows)
            {
                if (row.Tag is Player p && preselect.Contains(p))
                    row.Cells["Status"].Value = "Titular";
            }

            UpdateRosterDisplay();
        }

        private void UpdateRosterDisplay()
        {
            foreach (DataGridViewRow row in dgvRoster.Rows)
            {
                var status = row.Cells["Status"].Value?.ToString();
                if (status == "Titular")
                {
                    row.DefaultCellStyle.BackColor = Color.LightGreen;
                }
                else
                {
                    row.DefaultCellStyle.BackColor = Color.White;
                }
            }
        }

        private void DgvRoster_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == dgvRoster.Columns["Status"].Index && e.RowIndex >= 0)
            {
                var row = dgvRoster.Rows[e.RowIndex];
                var player = row.Tag as Player;
                if (player != null)
                {
                    player.Status = row.Cells["Status"].Value?.ToString() ?? "Não Convocado";
                }
                UpdateRosterDisplay();
                UpdateTeamStrength();
            }
        }

        private void UpdateTeamStrength()
        {
            if (playerTeam == null) return;
            var titulares = playerTeam.Squad.Where(p => p.Status == "Titular").ToList();
            if (titulares.Count == 11)
            {
                playerTeam.Morale = 50; // ou manter
                // A força é calculada dinamicamente em GetMatchStrength
            }
        }


        private void BtnStartLiveMatch_Click(object sender, EventArgs e)
        {
            if (season == null || playerTeam == null)
                return;

            if (liveMatchTimer.Enabled)
                return;

            if (!TryGetSelectedLineup(out var lineup, out var err))
            {
                MessageBox.Show(this, err, "Escalação inválida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var round = season.GetRound(currentRound);
            if (round == null)
                return;

            var playerGame = round.Games.FirstOrDefault(g => g.HomeTeam == playerTeam || g.AwayTeam == playerTeam);
            if (playerGame == null)
            {
                MessageBox.Show(this, "Não há partida do seu time nesta rodada.", "Partida ao vivo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SimulateOtherRoundGames(round);

            isPaused = false;
            substitutionsLeft = 5;
            lblSubsLeft.Text = $"Substituições restantes: {substitutionsLeft}";
            btnPausar.Text = "Pausar Partida";
            btnPausar.Enabled = true;

            var homeLineup = playerGame.HomeTeam == playerTeam ? lineup : null;
            var awayLineup = playerGame.AwayTeam == playerTeam ? lineup : null;
            liveMatchState = new LiveMatchState(playerGame, homeLineup, awayLineup);
            liveMatchState.CurrentFormation = GetSelectedFormation();

            lstLiveEventLog.Items.Clear();
            lblLiveMinute.Text = "Minuto: 0'";
            lblLivePossession.Text = "Posse: 50% x 50%";
            lblLiveShots.Text = "Chutes: 0 x 0";
            lblLiveCorners.Text = "Escanteios: 0 x 0";
            lblLiveFouls.Text = "Faltas: 0 x 0";
            lblLiveCards.Text = "Cartões: 0/0 x 0/0";

            btnStartLiveMatch.Enabled = false;
            dgvRoster.Enabled = false;

            txtLog.Visible = false;
            lstLiveEventLog.Visible = true;

            lblStatus.Text = "Partida ao vivo iniciada...";
            liveMatchTimer.Interval = GetSelectedLiveSpeedInterval();
            liveMatchTimer.Start();
        }

        private void LiveMatchTimer_Tick(object sender, EventArgs e)
        {
            if (liveMatchState == null || isPaused)
                return;

            liveMatchState.Minute++;
            SimulateLiveMatchMinute(liveMatchState);
            UpdateLiveMatchDisplay(liveMatchState);

            if (liveMatchState.Minute == 45)
            {
                isPaused = true;
                liveMatchTimer.Stop();
                lblStatus.Text = "Intervalo. Faça substituições se necessário.";
                EnableSubstitutionControls(true);
                btnPausar.Text = "Retomar Partida";
                lstLiveEventLog.Items.Add($"[{liveMatchState.Minute}'] Intervalo");
            }
            else if (liveMatchState.Minute >= 90)
            {
                liveMatchTimer.Stop();
                lstLiveEventLog.Items.Add($"[{liveMatchState.Minute}'] Fim de jogo: {liveMatchState.Game.HomeTeam.Name} {liveMatchState.HomeGoals} x {liveMatchState.AwayGoals} {liveMatchState.Game.AwayTeam.Name}");
                season.RecordMatchResult(liveMatchState.Game.HomeTeam, liveMatchState.Game.AwayTeam, liveMatchState.HomeGoals, liveMatchState.AwayGoals);
                UpdateTable(season.GetTable());
                AppendLog($"\n=== Partida finalizada: {liveMatchState.Game.HomeTeam.Name} {liveMatchState.HomeGoals} x {liveMatchState.AwayGoals} {liveMatchState.Game.AwayTeam.Name} ===");

                var roundNo = currentRound;
                currentRound++;
                if (currentRound > season.TotalRounds)
                {
                    var standings = season.GetTable();
                var position = standings.FindIndex(r => r.Team == playerTeam) + 1;
                    lblStatus.Text = $"Temporada concluída: {playerTeam.Name} terminou em {position}º.";
                    btnStartLiveMatch.Enabled = false;
                    dgvRoster.Enabled = false;
                    btnPausar.Enabled = false;
                    EnableSubstitutionControls(false);
                    btnStart.Enabled = true;
                    cboTeams.Enabled = true;
                    return;
                }

                lstLiveEventLog.Visible = false;
                txtLog.Visible = true;

                UpdateNextMatchPanel();
                lblStatus.Text = $"Rodada {roundNo} concluída. Prepare a próxima.";
                btnStartLiveMatch.Enabled = true;
                dgvRoster.Enabled = true;
                btnPausar.Enabled = false;
                EnableSubstitutionControls(false);
                cboLiveSpeed.Enabled = true;
                liveMatchState = null;
            }
        }

        private void SimulateOtherRoundGames(Round round)
        {
            foreach (var game in round.Games)
            {
                if (game.HomeTeam == playerTeam || game.AwayTeam == playerTeam)
                    continue;

                var result = MatchSimulator.Simulate(game.HomeTeam, game.AwayTeam);
                season.RecordMatchResult(game.HomeTeam, game.AwayTeam, result.homeGoals, result.awayGoals);
                AppendLog($"{game.HomeTeam.Name} {result.homeGoals} x {result.awayGoals} {game.AwayTeam.Name}");
            }

            UpdateTable(season.GetTable());
        }

        private void SimulateLiveMatchMinute(LiveMatchState state)
        {
            var homeAttack = GetLiveAttackStrength(state.Game.HomeTeam, state.HomeLineup);
            var awayAttack = GetLiveAttackStrength(state.Game.AwayTeam, state.AwayLineup);
            var homeDefense = GetLiveDefenseStrength(state.Game.HomeTeam, state.HomeLineup);
            var awayDefense = GetLiveDefenseStrength(state.Game.AwayTeam, state.AwayLineup);

            var (attackMod, midfieldMod, defenseMod) = GetFormationBonuses(state.CurrentFormation);

            // Aplicar bônus ao time do jogador (assumindo que é o home se for o playerTeam)
            if (state.Game.HomeTeam == playerTeam)
            {
                homeAttack += attackMod * 10; // ajustar escala
                homeDefense += defenseMod * 10;
            }
            else if (state.Game.AwayTeam == playerTeam)
            {
                awayAttack += attackMod * 10;
                awayDefense += defenseMod * 10;
            }

            var possessionDelta = Math.Clamp((homeAttack - awayAttack) * 1.2 + midfieldMod * 20, -30, 30);
            state.HomePossession = (int)Math.Round(50 + possessionDelta);
            state.AwayPossession = 100 - state.HomePossession;

            var homeShotChance = 0.20 + Math.Clamp((homeAttack - awayDefense) / 50.0, -0.10, 0.20);
            var awayShotChance = 0.20 + Math.Clamp((awayAttack - homeDefense) / 50.0, -0.10, 0.20);

            if (state.Random.NextDouble() < homeShotChance * state.HomePossession / 100.0)
                ProcessShot(state, true, homeAttack, awayDefense);

            if (state.Random.NextDouble() < awayShotChance * state.AwayPossession / 100.0)
                ProcessShot(state, false, awayAttack, homeDefense);

            if (state.Random.NextDouble() < 0.10)
                state.HomeCorners++;
            if (state.Random.NextDouble() < 0.10)
                state.AwayCorners++;

            if (state.Random.NextDouble() < 0.12)
                ProcessFoul(state, true);
            if (state.Random.NextDouble() < 0.12)
                ProcessFoul(state, false);
        }

        private void ProcessShot(LiveMatchState state, bool home, double attackStrength, double defenseStrength)
        {
            if (home)
            {
                state.HomeShots++;
                var goalChance = 0.08 + Math.Clamp((attackStrength - defenseStrength) / 120.0, -0.04, 0.09);
                if (state.Random.NextDouble() < goalChance)
                {
                    state.HomeGoals++;
                    lstLiveEventLog.Items.Add($"[{state.Minute}'] GOL {state.Game.HomeTeam.Name}! {state.HomeGoals} x {state.AwayGoals}");
                    lstLiveEventLog.TopIndex = lstLiveEventLog.Items.Count - 1;
                }
            }
            else
            {
                state.AwayShots++;
                var goalChance = 0.08 + Math.Clamp((attackStrength - defenseStrength) / 120.0, -0.04, 0.09);
                if (state.Random.NextDouble() < goalChance)
                {
                    state.AwayGoals++;
                    lstLiveEventLog.Items.Add($"[{state.Minute}'] GOL {state.Game.AwayTeam.Name}! {state.Game.HomeTeam.Name} {state.HomeGoals} x {state.AwayGoals} {state.Game.AwayTeam.Name}");
                    lstLiveEventLog.TopIndex = lstLiveEventLog.Items.Count - 1;
                }
            }
        }

        private void ProcessFoul(LiveMatchState state, bool home)
        {
            if (home)
            {
                state.HomeFouls++;
                if (state.Random.NextDouble() < 0.14)
                    AssignCard(state, true);
            }
            else
            {
                state.AwayFouls++;
                if (state.Random.NextDouble() < 0.14)
                    AssignCard(state, false);
            }
        }

        private void AssignCard(LiveMatchState state, bool home)
        {
            var cardRoll = state.Random.NextDouble();
            if (cardRoll < 0.06)
            {
                if (home)
                {
                    state.HomeRed++;
                    lstLiveEventLog.Items.Add($"[{state.Minute}'] Cartão vermelho para {state.Game.HomeTeam.Name}!");
                }
                else
                {
                    state.AwayRed++;
                    lstLiveEventLog.Items.Add($"[{state.Minute}'] Cartão vermelho para {state.Game.AwayTeam.Name}!");
                }
            }
            else if (cardRoll < 0.25)
            {
                if (home)
                {
                    state.HomeYellow++;
                    lstLiveEventLog.Items.Add($"[{state.Minute}'] Cartão amarelo para {state.Game.HomeTeam.Name}.");
                }
                else
                {
                    state.AwayYellow++;
                    lstLiveEventLog.Items.Add($"[{state.Minute}'] Cartão amarelo para {state.Game.AwayTeam.Name}.");
                }
            }

            lstLiveEventLog.TopIndex = lstLiveEventLog.Items.Count - 1;
        }

        private void UpdateLiveMatchDisplay(LiveMatchState state)
        {
            lblLiveMinute.Text = $"Minuto: {state.Minute}'";
            lblLivePossession.Text = $"Posse: {state.HomePossession}% x {state.AwayPossession}%";
            lblLiveShots.Text = $"Chutes: {state.HomeShots} x {state.AwayShots}";
            lblLiveCorners.Text = $"Escanteios: {state.HomeCorners} x {state.AwayCorners}";
            lblLiveFouls.Text = $"Faltas: {state.HomeFouls} x {state.AwayFouls}";
            lblLiveCards.Text = $"Cartões: {state.HomeYellow}/{state.HomeRed} x {state.AwayYellow}/{state.AwayRed}";
        }

        private int GetSelectedLiveSpeedInterval()
        {
            return (cboLiveSpeed.SelectedItem as string) switch
            {
                "Lenta (90s)" => 1000,
                "Normal (45s)" => 500,
                "Rápida (20s)" => 222,
                "Super rápida (9s)" => 100,
                _ => 500
            };
        }

        private Formation GetSelectedFormation()
        {
            return (cboFormation.SelectedItem as string) switch
            {
                "4-4-2" => Formation.FourFourTwo,
                "4-3-3" => Formation.FourThreeThree,
                "3-5-2" => Formation.ThreeFiveTwo,
                "3-4-3" => Formation.ThreeFourThree,
                "4-5-1" => Formation.FourFiveOne,
                "5-3-2" => Formation.FiveThreeTwo,
                "5-4-1" => Formation.FiveFourOne,
                _ => Formation.FourFourTwo
            };
        }

        private static (double attackMod, double midfieldMod, double defenseMod) GetFormationBonuses(Formation formation)
        {
            return formation switch
            {
                Formation.FourFourTwo => (0.0, 0.0, 0.0), // baseline
                Formation.FourThreeThree => (0.2, 0.0, -0.1),
                Formation.ThreeFiveTwo => (0.0, 0.3, 0.0),
                Formation.ThreeFourThree => (0.1, 0.1, 0.0),
                Formation.FourFiveOne => (0.0, 0.2, -0.1),
                Formation.FiveThreeTwo => (-0.1, 0.0, 0.2),
                Formation.FiveFourOne => (-0.2, 0.0, 0.3),
                _ => (0.0, 0.0, 0.0)
            };
        }

        private static double GetLiveAttackStrength(Team team, IReadOnlyList<Player> lineup)
        {
            var players = GetLineupPlayers(team, lineup);
            var attackers = players.Where(p => p != null && IsAttackingPosition(p.Position)).ToList();
            if (attackers.Count == 0)
                attackers = players.Where(p => p != null).ToList();
            return attackers.Count == 0 ? 50.0 : attackers.Average(p => p.Overall);
        }

        private static double GetLiveDefenseStrength(Team team, IReadOnlyList<Player> lineup)
        {
            var players = GetLineupPlayers(team, lineup);
            var defenders = players.Where(p => p != null && IsDefensivePosition(p.Position)).ToList();
            if (defenders.Count == 0)
                defenders = players.Where(p => p != null).ToList();
            return defenders.Count == 0 ? 50.0 : defenders.Average(p => p.Overall);
        }

        private static IReadOnlyList<Player> GetLineupPlayers(Team team, IReadOnlyList<Player> lineup)
        {
            return lineup != null && lineup.Count > 0 ? lineup : team.Squad;
        }

        private static bool IsAttackingPosition(string pos)
        {
            pos = (pos ?? "").Trim().ToUpperInvariant();
            return pos switch
            {
                "ST" or "CF" or "RW" or "LW" or "CAM" or "AM" or "RF" or "LF" or "CM" => true,
                _ => false
            };
        }

        private static bool IsDefensivePosition(string pos)
        {
            pos = (pos ?? "").Trim().ToUpperInvariant();
            return pos switch
            {
                "GK" or "CB" or "LB" or "RB" or "LWB" or "RWB" or "DM" or "CDM" => true,
                _ => false
            };
        }

        private bool TryGetSelectedLineup(out System.Collections.Generic.List<Player> lineup, out string error)
        {
            lineup = new System.Collections.Generic.List<Player>();
            error = null;

            if (playerTeam?.Squad == null || playerTeam.Squad.Count == 0)
                return true;

            var titulares = playerTeam.Squad.Where(p => p.Status == "Titular").ToList();
            var reservas = playerTeam.Squad.Where(p => p.Status == "Reserva").ToList();

            if (titulares.Count != 11)
            {
                error = $"Você precisa ter exatamente 11 titulares. Agora: {titulares.Count}.";
                return false;
            }

            if (reservas.Count > 11)
            {
                error = $"Você pode ter no máximo 11 reservas. Agora: {reservas.Count}.";
                return false;
            }

            if (!titulares.Any(p => p.Position == "GK"))
            {
                error = "Você precisa ter pelo menos um Goleiro (GK) entre os titulares.";
                return false;
            }

            lineup = titulares;
            return true;
        }

        private static int GetPositionRank(string pos)
        {
            pos = (pos ?? "").Trim().ToUpperInvariant();
            return pos switch
            {
                "GK" => 0,
                "RB" => 10,
                "CB" => 11,
                "LB" => 12,
                "DF" => 13,
                "DM" => 20,
                "CM" => 21,
                "MC" => 21,
                "CAM" => 22,
                "AM" => 22,
                "RW" => 30,
                "LW" => 31,
                "ST" => 32,
                "FW" => 33,
                _ => 99
            };
        }

        private sealed class LiveMatchState
        {
            public Game Game { get; }
            public IReadOnlyList<Player> HomeLineup { get; }
            public IReadOnlyList<Player> AwayLineup { get; }
            public Formation CurrentFormation { get; set; }
            public int Minute { get; set; }
            public int HomeGoals { get; set; }
            public int AwayGoals { get; set; }
            public int HomeShots { get; set; }
            public int AwayShots { get; set; }
            public int HomeCorners { get; set; }
            public int AwayCorners { get; set; }
            public int HomeFouls { get; set; }
            public int AwayFouls { get; set; }
            public int HomeYellow { get; set; }
            public int AwayYellow { get; set; }
            public int HomeRed { get; set; }
            public int AwayRed { get; set; }
            public int HomePossession { get; set; }
            public int AwayPossession { get; set; }
            public int SubstitutionsUsed { get; set; } = 0;
            public Random Random { get; } = new Random();

            public LiveMatchState(Game game, IReadOnlyList<Player> homeLineup, IReadOnlyList<Player> awayLineup)
            {
                Game = game;
                HomeLineup = homeLineup;
                AwayLineup = awayLineup;
                Minute = 0;
            }
        }

        private void UpdateNextMatchPanel()
        {
            var g = season?.GetPlayerGame(currentRound);
            if (g == null)
            {
                lblNextHeader.Text = "Próxima partida";
                lblNextMeta.Text = "Data:\nCompetição:\nEstádio:";
                return;
            }

            lblNextHeader.Text = $"{g.HomeTeam.Name} x {g.AwayTeam.Name}";
            lblNextMeta.Text =
                $"Data: {g.Date:dd/MM/yyyy}\n" +
                $"Competição: {g.CompetitionName}\n" +
                $"Estádio: {g.Stadium}";
        }

        private void AppendLog(string text)
        {
            txtLog.AppendText(text + Environment.NewLine);
        }

        private void UpdateTable(System.Collections.Generic.List<Standings> standings)
        {
            lvTable.Items.Clear();
            for (int i = 0; i < standings.Count; i++)
            {
                var row = standings[i];
                var item = new ListViewItem((i + 1).ToString());
                item.SubItems.Add(row.Team.Name);
                item.SubItems.Add(row.Played.ToString());
                item.SubItems.Add(row.Wins.ToString());
                item.SubItems.Add(row.Draws.ToString());
                item.SubItems.Add(row.Losses.ToString());
                item.SubItems.Add(row.GoalsFor.ToString());
                item.SubItems.Add(row.GoalsAgainst.ToString());
                item.SubItems.Add(row.GoalDiff.ToString());
                item.SubItems.Add(row.Points.ToString());
                
                // Cores alternadas para melhor leitura
                if (i % 2 == 0)
                    item.BackColor = Color.White;
                else
                    item.BackColor = Color.WhiteSmoke;
                
                lvTable.Items.Add(item);
            }
        }

        private void CboLiveSpeed_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (liveMatchTimer != null && liveMatchTimer.Enabled)
            {
                liveMatchTimer.Interval = GetSelectedLiveSpeedInterval();
            }
        }

        private void CboFormation_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (liveMatchState != null)
            {
                liveMatchState.CurrentFormation = GetSelectedFormation();
            }
        }

        private void BtnPausar_Click(object sender, EventArgs e)
        {
            if (liveMatchState == null) return;

            isPaused = !isPaused;
            btnPausar.Text = isPaused ? "Retomar Partida" : "Pausar Partida";

            if (isPaused)
            {
                liveMatchTimer.Stop();
                lblStatus.Text = "Partida pausada. Faça substituições se necessário.";
                EnableSubstitutionControls(true);
            }
            else
            {
                liveMatchTimer.Start();
                lblStatus.Text = "Partida em andamento...";
                EnableSubstitutionControls(false);
            }
        }

        private void EnableSubstitutionControls(bool enable)
        {
            panelSubstituicoes.Visible = enable;
            cboSubOut.Enabled = enable;
            cboSubIn.Enabled = enable;
            btnConfirmSub.Enabled = enable && substitutionsLeft > 0;
            if (enable) PopulateSubstitutionCombos();
        }

        private void PopulateSubstitutionCombos()
        {
            if (liveMatchState == null || playerTeam == null) return;

            var lineup = playerTeam == liveMatchState.Game.HomeTeam ? liveMatchState.HomeLineup : liveMatchState.AwayLineup;
            var reserves = playerTeam.Squad.Where(p => p.Status == "Reserva").ToList();

            cboSubOut.Items.Clear();
            cboSubIn.Items.Clear();

            foreach (var p in lineup)
            {
                cboSubOut.Items.Add(p);
            }
            foreach (var p in reserves)
            {
                cboSubIn.Items.Add(p);
            }
        }

        private void BtnConfirmSub_Click(object sender, EventArgs e)
        {
            if (cboSubOut.SelectedItem is not Player outPlayer || cboSubIn.SelectedItem is not Player inPlayer) return;

            // Trocar status
            outPlayer.Status = "Reserva";
            inPlayer.Status = "Titular";

            // Atualizar lineup
            var lineup = (playerTeam == liveMatchState.Game.HomeTeam ? liveMatchState.HomeLineup : liveMatchState.AwayLineup) as List<Player>;
            var index = lineup.IndexOf(outPlayer);
            if (index >= 0)
            {
                lineup[index] = inPlayer;
            }

            liveMatchState.SubstitutionsUsed++;
            substitutionsLeft--;

            lblSubsLeft.Text = $"Substituições restantes: {substitutionsLeft}";
            btnConfirmSub.Enabled = substitutionsLeft > 0;

            // Recalcular força
            UpdateTeamStrength();

            // Atualizar roster display
            LoadRosterForSelection();

            // Log da substituição
            lstLiveEventLog.Items.Add($"{liveMatchState.Minute}': Substituição - {outPlayer.Name} sai, {inPlayer.Name} entra.");

            // Limpar seleções
            cboSubOut.SelectedIndex = -1;
            cboSubIn.SelectedIndex = -1;
        }
    }
}
