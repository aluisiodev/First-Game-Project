using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// NEON DUEL: 1v1 arena duel on the game console plugged into the TV (a game made up for the prototype).
    /// WASD moves, the mouse aims, click or Space shoots. The first to 3 points wins.
    /// Each match costs 20 minutes of the day. Wins climb the ranking; at the top, team Vórtice calls (e-sports ending).
    /// Drawn pixel by pixel in a 320x180 texture, which shows up on the screen and on the bedroom TV.
    /// </summary>
    public class VideoGame : Interactable
    {
        public GameState state;
        public InteractiveTV tv;
        public Transform viewPoint;
        public int pointsToWin = 3;
        public float minutesPerMatch = 20f;
        [Tooltip("If filled in, this object (e.g. the controller left on the rug) only opens the main game console.")]
        public VideoGame redirectTo;

        const int L = 320, A = 180;
        const float Middle = 3f; // half the size of the dolls (6x6)

        enum Phase { Title, Playing, Point, End }

        struct Shot
        {
            public Vector2 p, v;
            public bool fromPlayer;
        }

        Texture2D screen;
        Color32[] px;
        FirstPersonController player;
        float openAt = -1f;
        GameObject uiRoot;
        RawImage image;
        Text scoreboard, footer, center;

        Phase phase = Phase.Title;
        Vector2 playerPos, botPos, botTarget, lastPlayerPos, playerVelocity;
        int playerPoints, botPoints;
        float playerReload, botReload, phaseUntil, changeTargetAt, lookAwayUntil;
        Vector2 offset;
        bool won;
        readonly List<Shot> shots = new List<Shot>();
        readonly Rect[] walls =
        {
            new Rect(150, 28, 20, 44), new Rect(150, 108, 20, 44),
            new Rect(64, 83, 44, 14), new Rect(212, 83, 44, 14),
            new Rect(96, 30, 14, 14), new Rect(210, 136, 14, 14),
        };

        // colors (neon on midnight blue)
        readonly Color32 backgroundColor = new Color32(10, 12, 26, 255);
        readonly Color32 gridColor = new Color32(18, 22, 44, 255);
        readonly Color32 wallColor = new Color32(58, 66, 112, 255);
        readonly Color32 borderColor = new Color32(90, 100, 170, 255);
        readonly Color32 playerColor = new Color32(80, 232, 228, 255);
        readonly Color32 botColor = new Color32(240, 80, 200, 255);
        readonly Color32 playerShotColor = new Color32(255, 244, 150, 255);
        readonly Color32 botShotColor = new Color32(255, 120, 120, 255);

        public bool Playing => uiRoot != null && uiRoot.activeSelf;
        public override string DisplayedName => "Videogame  ·  NEON DUELO";
        public override string Action => "Jogar NEON DUELO";
        public override string FocusHint => "";
        public override bool UsesKeyboard => true;

        public static string Ranking(int victories) =>
            victories >= GameState.VictoriesToGoPro ? "MESTRE · top 100"
            : victories >= 5 ? "DIAMANTE" : victories >= 3 ? "OURO" : victories >= 1 ? "PRATA" : "BRONZE";

        float Level => state != null ? Mathf.Clamp01(state.videoGameVictories / (float)GameState.VictoriesToGoPro) : 0f;

        void Start()
        {
            if (redirectTo != null) return;
            screen = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "NeonDuel" };
            px = new Color32[L * A];
            Draw();
        }

        void OnDestroy()
        {
            if (screen != null) Destroy(screen);
            if (uiRoot != null) Destroy(uiRoot);
        }

        public void NewDay(int d)
        {
            if (Playing && player != null) player.LeaveFocus();
        }

        // =====================================================================
        public override void Interact(FirstPersonController who)
        {
            if (redirectTo != null) { redirectTo.Interact(who); return; }
            player = who;
            Transform point = viewPoint != null ? viewPoint : (tv != null && tv.viewPoint != null ? tv.viewPoint : transform);
            who.Focus(this, point, true);
            openAt = Time.time + 0.35f;
        }

        public override void OnFocusLost()
        {
            openAt = -1f;
            if (phase == Phase.Playing || phase == Phase.Point)
            {
                // Left in the middle: the match does not count, but the time is gone.
                if (state != null) state.AdvanceTime(minutesPerMatch * 0.5f, true);
                if (state != null) state.Think("Larguei a partida no meio. O time adversário deve estar rindo.", 3f);
            }
            phase = Phase.Title;
            shots.Clear();
            if (uiRoot != null) uiRoot.SetActive(false);
            if (tv != null) tv.StopExternal();
        }

        void Open()
        {
            if (uiRoot == null) Build();
            uiRoot.SetActive(true);
            phase = Phase.Title;
            if (tv != null) tv.ShowExternal(screen);
            RefreshTexts();
        }

        // =====================================================================
        void Update()
        {
            if (redirectTo != null) return;
            if (openAt > 0f && Time.time >= openAt)
            {
                openAt = -1f;
                Open();
            }
            if (!Playing) return;

            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            bool shoot = (mouse != null && mouse.leftButton.isPressed) || (keyboard != null && keyboard.spaceKey.isPressed);
            bool begin = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame));
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            switch (phase)
            {
                case Phase.Title:
                    if (begin && Time.time > phaseUntil) BeginMatch();
                    break;
                case Phase.Playing:
                    Step(dt, keyboard, mouse, shoot);
                    break;
                case Phase.Point:
                    if (Time.time >= phaseUntil) { Reposition(); phase = Phase.Playing; }
                    break;
                case Phase.End:
                    if (Time.time >= phaseUntil) { phase = Phase.Title; phaseUntil = Time.time + 0.3f; }
                    break;
            }
            Draw();
            RefreshTexts();
        }

        /// <summary>For the automated test: plays a whole match at once (without a human hand).</summary>
        public void SimulateMatch(bool win)
        {
            playerPoints = win ? pointsToWin : 1;
            botPoints = win ? 1 : pointsToWin;
            FinishMatch(win);
        }

        void BeginMatch()
        {
            playerPoints = botPoints = 0;
            Reposition();
            phase = Phase.Playing;
        }

        void Reposition()
        {
            playerPos = new Vector2(28f, 90f);
            botPos = new Vector2(292f, 90f);
            lastPlayerPos = playerPos;
            botTarget = botPos;
            shots.Clear();
            playerReload = 0.2f;
            botReload = 0.9f;
            changeTargetAt = 0f;
        }

        void Step(float dt, Keyboard keyboard, Mouse mouse, bool shoot)
        {
            // ---- player
            Vector2 direction = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed) direction.y += 1f;
                if (keyboard.sKey.isPressed) direction.y -= 1f;
                if (keyboard.aKey.isPressed) direction.x -= 1f;
                if (keyboard.dKey.isPressed) direction.x += 1f;
            }
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            playerPos = Move(playerPos, direction * 82f * dt);
            playerVelocity = (playerPos - lastPlayerPos) / Mathf.Max(dt, 0.001f);
            lastPlayerPos = playerPos;

            playerReload -= dt;
            if (shoot && playerReload <= 0f && mouse != null)
            {
                Vector2 aim = MouseOnScreen(mouse);
                Vector2 d = aim - playerPos;
                if (d.sqrMagnitude > 1f)
                {
                    shots.Add(new Shot { p = playerPos, v = d.normalized * 200f, fromPlayer = true });
                    playerReload = 0.3f;
                }
            }

            // ---- bot (gets better as the ranking climbs)
            float level = Level;
            botReload -= dt;
            changeTargetAt -= dt;
            if (changeTargetAt <= 0f)
            {
                changeTargetAt = Random.Range(0.6f, 1.3f);
                for (int t = 0; t < 12; t++)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    var p = playerPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(70f, 120f);
                    if (p.x < 14 || p.x > L - 14 || p.y < 14 || p.y > A - 14 || InsideWall(p, 5f)) continue;
                    botTarget = p;
                    break;
                }
            }
            Vector2 movement = botTarget - botPos;
            if (movement.magnitude > 2f) movement = movement.normalized; else movement = Vector2.zero;

            // dodges a shot coming its way
            if (Time.time > lookAwayUntil)
            {
                foreach (var t in shots)
                {
                    if (!t.fromPlayer) continue;
                    Vector2 relative = botPos - t.p;
                    if (relative.magnitude < 40f && Vector2.Dot(relative.normalized, t.v.normalized) > 0.9f && Random.value < Mathf.Lerp(0.25f, 0.75f, level))
                    {
                        offset = new Vector2(-t.v.y, t.v.x).normalized * (Random.value < 0.5f ? 1f : -1f);
                        lookAwayUntil = Time.time + 0.25f;
                        break;
                    }
                }
            }
            if (Time.time < lookAwayUntil) movement = offset;
            botPos = Move(botPos, movement * Mathf.Lerp(52f, 80f, level) * dt);

            if (botReload <= 0f && Visible(botPos, playerPos))
            {
                float distance = Vector2.Distance(botPos, playerPos);
                float velocity = Mathf.Lerp(150f, 200f, level);
                Vector2 expectedValue = playerPos + playerVelocity * (distance / velocity) * Mathf.Lerp(0.2f, 0.9f, level);
                float error = Mathf.Lerp(16f, 4f, level) * Mathf.Deg2Rad * Random.Range(-1f, 1f);
                Vector2 d = (expectedValue - botPos).normalized;
                d = new Vector2(d.x * Mathf.Cos(error) - d.y * Mathf.Sin(error), d.x * Mathf.Sin(error) + d.y * Mathf.Cos(error));
                shots.Add(new Shot { p = botPos, v = d * velocity, fromPlayer = false });
                botReload = Mathf.Lerp(0.8f, 0.42f, level) + Random.Range(0f, 0.2f);
            }

            // ---- shots
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var t = shots[i];
                t.p += t.v * dt;
                shots[i] = t;
                if (t.p.x < 6 || t.p.x > L - 6 || t.p.y < 6 || t.p.y > A - 6 || InsideWall(t.p, 0f)) { shots.RemoveAt(i); continue; }
                Vector2 target = t.fromPlayer ? botPos : playerPos;
                if (Mathf.Abs(t.p.x - target.x) <= Middle + 1f && Mathf.Abs(t.p.y - target.y) <= Middle + 1f)
                {
                    shots.RemoveAt(i);
                    MarkPoint(t.fromPlayer);
                    return;
                }
            }
        }

        void MarkPoint(bool fromPlayer)
        {
            if (fromPlayer) playerPoints++; else botPoints++;
            shots.Clear();
            if (playerPoints >= pointsToWin || botPoints >= pointsToWin) { FinishMatch(playerPoints > botPoints); return; }
            phase = Phase.Point;
            phaseUntil = Time.time + 0.9f;
        }

        void FinishMatch(bool victory)
        {
            won = victory;
            phase = Phase.End;
            phaseUntil = Time.time + 2.2f;
            shots.Clear();
            if (state == null) return;
            state.videoGameMatches++;
            state.AdvanceTime(minutesPerMatch, true);
            if (!victory)
            {
                state.AddParanoia(1f, false);
                return;
            }
            string before = Ranking(state.videoGameVictories);
            state.videoGameVictories++;
            string after = Ranking(state.videoGameVictories);
            if (state.videoGameVictories == GameState.VictoriesToGoPro)
                state.Think("MESTRE. Top 100 do país. A equipe Vórtice mandou mensagem no site do ranking.", 6f);
            else if (before != after)
                state.Think("Subi para " + after + ". Faz anos que eu não era bom em alguma coisa que não fosse trabalho.", 5f);
            else
                state.AddParanoia(-2f, false);
        }

        // =====================================================================
        Vector2 Move(Vector2 p, Vector2 delta)
        {
            var nx = new Vector2(Mathf.Clamp(p.x + delta.x, 8 + Middle, L - 8 - Middle), p.y);
            if (!InsideWall(nx, Middle)) p = nx;
            var ny = new Vector2(p.x, Mathf.Clamp(p.y + delta.y, 8 + Middle, A - 8 - Middle));
            if (!InsideWall(ny, Middle)) p = ny;
            return p;
        }

        bool InsideWall(Vector2 p, float margin)
        {
            foreach (var r in walls)
                if (p.x > r.xMin - margin && p.x < r.xMax + margin && p.y > r.yMin - margin && p.y < r.yMax + margin) return true;
            return false;
        }

        bool Visible(Vector2 a, Vector2 b)
        {
            float d = Vector2.Distance(a, b);
            int steps = Mathf.CeilToInt(d / 4f);
            for (int i = 1; i < steps; i++)
                if (InsideWall(Vector2.Lerp(a, b, i / (float)steps), 0f)) return false;
            return true;
        }

        Vector2 MouseOnScreen(Mouse mouse)
        {
            if (image == null) return botPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform, mouse.position.ReadValue(), null, out var local);
            var r = image.rectTransform.rect;
            return new Vector2((local.x - r.xMin) / r.width * L, (local.y - r.yMin) / r.height * A);
        }

        // =====================================================================
        void Draw()
        {
            if (px == null) return;
            for (int y = 0; y < A; y++)
            for (int x = 0; x < L; x++)
                px[y * L + x] = (x % 16 == 0 || y % 16 == 0) ? gridColor : backgroundColor;

            Rectangle(0, 0, L, 6, borderColor);
            Rectangle(0, A - 6, L, 6, borderColor);
            Rectangle(0, 0, 6, A, borderColor);
            Rectangle(L - 6, 0, 6, A, borderColor);
            foreach (var r in walls) Rectangle((int)r.x, (int)r.y, (int)r.width, (int)r.height, wallColor);

            if (phase != Phase.Title)
            {
                bool playerBlink = phase == Phase.Point && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
                if (!playerBlink) Rectangle((int)(playerPos.x - Middle), (int)(playerPos.y - Middle), 6, 6, playerColor);
                Rectangle((int)(botPos.x - Middle), (int)(botPos.y - Middle), 6, 6, botColor);
                foreach (var t in shots) Rectangle((int)t.p.x - 1, (int)t.p.y - 1, 2, 2, t.fromPlayer ? playerShotColor : botShotColor);
            }
            else
            {
                // title screen: the two dolls standing still, face to face
                Rectangle(120, 87, 6, 6, playerColor);
                Rectangle(194, 87, 6, 6, botColor);
            }

            if (screen != null)
            {
                screen.SetPixels32(px);
                screen.Apply(false);
            }
        }

        void Rectangle(int x0, int y0, int w, int h, Color32 c)
        {
            int x1 = Mathf.Min(L, x0 + w), y1 = Mathf.Min(A, y0 + h);
            for (int y = Mathf.Max(0, y0); y < y1; y++)
            for (int x = Mathf.Max(0, x0); x < x1; x++)
                px[y * L + x] = c;
        }

        void RefreshTexts()
        {
            if (scoreboard == null || state == null) return;
            scoreboard.text = "<color=#50e8e4>VOCÊ " + playerPoints + "</color>   ×   <color=#f050c8>" + botPoints + " BOT-ÔMEGA</color>";
            footer.text = "Ranking: <b>" + Ranking(state.videoGameVictories) + "</b>  ·  " + state.videoGameVictories + " vitória(s) em " + state.videoGameMatches +
                          " partida(s)   ·   WASD mover · mouse mirar · clique ou Espaço atirar · Esc largar o controle";
            center.text = phase switch
            {
                Phase.Title => "<size=44><b>NEON DUELO</b></size>\n\nclique para jogar uma partida (" + (int)minutesPerMatch + " min)\nquem fizer " + pointsToWin + " pontos vence",
                Phase.Point => playerPoints + " × " + botPoints,
                Phase.End => won ? "<size=40><color=#50e8e4><b>VITÓRIA</b></color></size>" : "<size=40><color=#f050c8><b>DERROTA</b></color></size>",
                _ => "",
            };
        }

        void Build()
        {
            var font = UIKit.NormalFont();
            var r = UIKit.CreateCanvas("UI_Game_Console", 55, out uiRoot);
            UIKit.AddPanel(r, "Dim", new Color(0f, 0f, 0f, 0.82f));
            var frame = UIKit.AddPanel(r, "Frame", UIKit.Hex("161616"));
            UIKit.PlaceCenter(frame, 1004f, 614f);
            frame.anchoredPosition = new Vector2(0f, 10f);
            image = UIKit.AddPicture(frame, "Game", screen);
            UIKit.Anchor(image.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 22), new Vector2(-22, -52));
            scoreboard = UIKit.AddText(frame, font, "", 20, Color.white, TextAnchor.UpperCenter);
            UIKit.Anchor(scoreboard.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0, -46), new Vector2(0, -16));
            center = UIKit.AddText(frame, font, "", 22, UIKit.Hex("dfe6ea"), TextAnchor.MiddleCenter);
            UIKit.Anchor(center.rectTransform, Vector2.zero, Vector2.one, new Vector2(40, 40), new Vector2(-40, -40));
            footer = UIKit.AddText(r, font, "", 14, UIKit.Hex("8a96a8"), TextAnchor.MiddleCenter);
            UIKit.Anchor(footer.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0, 14), new Vector2(0, 44));
        }
    }
}
