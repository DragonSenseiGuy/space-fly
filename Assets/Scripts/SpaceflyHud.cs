using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Spacefly
{
    public struct RunSummary
    {
        public int Score;
        public int Best;
        public bool NewBest;
        public int RingsPassed;
        public int RingsSeen;
        public int Perfects;
        public int Stardust;
        public int MaxCombo;
        public int Shields;
        public bool Completed;
        public int Bonus;
    }

    public sealed class MenuButton
    {
        public string Id;
        public Transform Root;
        public Transform Core;
        public Transform Halo;
        public Transform OrbitRing;
        public Material CoreMaterial;
        public Material HaloMaterial;
        public Material OrbitMaterial;
        public Vector3 BaseLocalPosition;
        public Quaternion BaseOrbitRotation;
        public float Radius;
        public float HitRadius;
        public Color BaseColor;
        public Color HoverColor = Color.white;
        public bool Hovered;
        public float HoverBlend;
        public float PressPulse;
        public float BobPhase;

        public Vector3 Center
        {
            get { return Root.position; }
        }
    }

    /// <summary>
    /// Camera-anchored, world-space HUD and menu. It uses legacy UGUI text with
    /// Unity's built-in runtime font so no font asset or prefab is required.
    /// </summary>
    public sealed class SpaceflyHud : MonoBehaviour
    {
        private sealed class Popup
        {
            public Text Text;
            public float Life;
            public float MaxLife;
            public float StartY;
            public float Rise;
        }

        public readonly List<MenuButton> Buttons = new List<MenuButton>();
        public MenuButton LaunchButton { get; private set; }
        public MenuButton MuteButton { get; private set; }

        private Camera cam;
        private Font font;
        private Texture2D glowTexture;
        private Transform hudCanvas;
        private Transform menuCanvas;
        private Canvas hudCanvasComponent;
        private Canvas menuCanvasComponent;

        private Text scoreText;
        private Text bestText;
        private Text timeText;
        private Text sectorText;
        private Text alignHintText;
        private Text comboText;
        private Text countdownText;
        private Text bannerText;
        private Text trackingText;
        private Text boostLabelText;
        private Image boostFill;
        private Image damageFlash;
        private readonly Image[] shieldPips = new Image[SpaceflyRules.MaxShields];
        private readonly Popup[] popups = new Popup[4];

        private Text titleText;
        private Text subtitleText;
        private Text taglineText;
        private Text launchLabelText;
        private Text launchSubhintText;
        private Text bestMenuText;
        private Text muteLabelText;
        private Text summaryText;
        private Text controlLine1;
        private Text controlLine2;
        private Text controlLine3;
        private Image controlsPanel;

        private float bannerTime;
        private float bannerMaxTime = 1f;
        private MenuMode menuMode = MenuMode.Title;
        private bool muted;

        private Mesh orbSphereMesh;
        private Mesh orbQuadMesh;
        private Mesh orbTorusMesh;
        private Shader surfaceShader;
        private Shader additiveShader;

        public void Build(Camera targetCamera)
        {
            cam = targetCamera;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica", "Roboto", "Noto Sans" }, 32);
            }
            glowTexture = Resources.Load<Texture2D>("Spacefly/Textures/glow");
            if (glowTexture == null) glowTexture = Texture2D.whiteTexture;

            surfaceShader = Shader.Find("Spacefly/Surface");
            additiveShader = Shader.Find("Spacefly/Additive");
            if (surfaceShader == null) surfaceShader = Shader.Find("Sprites/Default");
            if (additiveShader == null) additiveShader = Shader.Find("Sprites/Default");

            orbSphereMesh = BuildSphereMesh(18, 12, 1f);
            orbQuadMesh = BuildQuadMesh();
            orbTorusMesh = BuildTorusMesh(1f, 0.032f, 40, 6);

            BuildHud();
            BuildMenu();
            BuildButtons();
            HideAll();
        }

        public void HideAll()
        {
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);
            if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);
            for (int i = 0; i < Buttons.Count; i++) Buttons[i].Root.gameObject.SetActive(false);
        }

        public void ShowHud()
        {
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(true);
            if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);
            for (int i = 0; i < Buttons.Count; i++) Buttons[i].Root.gameObject.SetActive(false);
            ClearPopups();
            bannerTime = 0f;
            if (bannerText != null) bannerText.text = string.Empty;
            if (countdownText != null) countdownText.text = string.Empty;
        }

        public void ShowMenu(MenuMode mode, RunSummary summary, bool isMuted, int best)
        {
            menuMode = mode;
            muted = isMuted;
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);
            if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
            for (int i = 0; i < Buttons.Count; i++)
            {
                MenuButton button = Buttons[i];
                button.Root.gameObject.SetActive(true);
                button.Hovered = false;
                button.HoverBlend = 0f;
                button.PressPulse = 0f;
            }

            if (bestMenuText != null) bestMenuText.text = "BEST  " + SpaceflyStyle.FormatScore(best);
            SetMuted(isMuted);

            if (mode == MenuMode.Results)
            {
                controlsPanel.rectTransform.sizeDelta = new Vector2(940f, 215f);
                controlsPanel.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            }
            else
            {
                controlsPanel.rectTransform.sizeDelta = new Vector2(840f, 150f);
                controlsPanel.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            }

            if (mode == MenuMode.Title)
            {
                titleText.text = "SPACEFLY";
                titleText.fontSize = 122;
                subtitleText.text = "C O M E T   R U N";
                taglineText.text = "Thread the rings. Chase the stars.";
                controlsPanel.gameObject.SetActive(true);
                SetControlText("HOLD BOTH HANDS LIKE HANDLEBARS", "Tilt to steer  •  Pinch to boost",
                    "Thread rings. Grab stardust. Dodge debris.");
                summaryText.gameObject.SetActive(false);
                launchLabelText.text = "PINCH TO LAUNCH";
                launchSubhintText.gameObject.SetActive(true);
            }
            else if (mode == MenuMode.Paused)
            {
                titleText.text = "PAUSED";
                titleText.fontSize = 90;
                subtitleText.text = "YOUR RUN IS SAFE";
                taglineText.text = "Shake out your hands, then resume.";
                controlsPanel.gameObject.SetActive(true);
                SetControlText("HANDS READY, PILOT?", "Tilt to steer  •  Pinch to boost",
                    "The run resumes when you pinch the orb.");
                summaryText.gameObject.SetActive(false);
                launchLabelText.text = "PINCH TO RESUME";
                launchSubhintText.gameObject.SetActive(true);
            }
            else
            {
                titleText.text = summary.Completed ? "RUN COMPLETE" : "SKIFF DOWN";
                titleText.fontSize = 82;
                subtitleText.text = "C O M E T   R U N";
                taglineText.text = string.Empty;
                controlsPanel.gameObject.SetActive(true);
                SetControlText("", "", "");
                summaryText.gameObject.SetActive(true);
                summaryText.text = BuildSummaryText(summary);
                launchLabelText.text = "FLY AGAIN";
                launchSubhintText.gameObject.SetActive(true);
            }
        }

        public void SetMuted(bool isMuted)
        {
            muted = isMuted;
            if (muteLabelText == null) return;
            muteLabelText.text = muted ? "SOUND OFF" : "SOUND ON";
            muteLabelText.color = muted ? SpaceflyStyle.Dim : SpaceflyStyle.Muted;
        }

        public void SetCountdown(string text, Color color)
        {
            if (countdownText == null) return;
            countdownText.text = text;
            countdownText.color = color;
        }

        public void ShowBanner(string text, Color color, float duration)
        {
            if (bannerText == null) return;
            bannerText.text = text;
            bannerText.color = color;
            bannerTime = duration;
            bannerMaxTime = Mathf.Max(0.01f, duration);
        }

        public void ShowPopup(string text, Color color, float startY)
        {
            Popup chosen = null;
            float oldest = float.MaxValue;
            for (int i = 0; i < popups.Length; i++)
            {
                Popup p = popups[i];
                if (!p.Text.gameObject.activeSelf)
                {
                    chosen = p;
                    break;
                }
                float remaining = p.Life / p.MaxLife;
                if (remaining < oldest)
                {
                    oldest = remaining;
                    chosen = p;
                }
            }
            if (chosen == null) return;
            chosen.Text.text = text;
            chosen.Text.color = color;
            chosen.Life = 1.15f;
            chosen.MaxLife = 1.15f;
            chosen.StartY = startY;
            chosen.Rise = 46f;
            chosen.Text.rectTransform.anchoredPosition = new Vector2(0f, startY);
            chosen.Text.gameObject.SetActive(true);
        }

        public void SetButtonHover(MenuButton button, bool hover, Color color)
        {
            if (button == null) return;
            button.Hovered = hover;
            if (hover) button.HoverColor = color;
        }

        public void PulseButton(MenuButton button)
        {
            if (button == null) return;
            button.PressPulse = 1f;
        }

        public void UpdateHud(float dt, float timeLeft, int score, int best, int combo, int shields, float boost,
            bool boosting, int sector, string sectorName, float alignment, bool hasTarget, bool anyHands, bool bothHands,
            bool calibrated, bool countdown, bool simulated, float hitFlash)
        {
            if (hudCanvas == null || !hudCanvas.gameObject.activeSelf) return;

            scoreText.text = SpaceflyStyle.FormatScore(score);
            bestText.text = "BEST  " + SpaceflyStyle.FormatScore(best);
            timeText.text = timeLeft.ToString("0.0");
            timeText.color = timeLeft <= 10f ? SpaceflyStyle.Coral : (timeLeft <= 25f ? SpaceflyStyle.Gold : SpaceflyStyle.White);
            sectorText.text = "SECTOR " + (sector + 1) + " / 3  •  " + sectorName;
            sectorText.color = SpaceflyStyle.Sectors[Mathf.Clamp(sector, 0, 2)].Accent;

            if (combo > 1)
            {
                comboText.text = "COMBO  ×" + combo;
                comboText.color = combo >= SpaceflyRules.MaxCombo ? SpaceflyStyle.Gold : SpaceflyStyle.Cyan;
            }
            else
            {
                comboText.text = string.Empty;
            }

            for (int i = 0; i < shieldPips.Length; i++)
            {
                shieldPips[i].color = i < shields
                    ? SpaceflyStyle.Mint
                    : new Color(0.42f, 0.52f, 0.68f, 0.28f);
            }

            float boost01 = Mathf.Clamp01(boost);
            boostFill.rectTransform.localScale = new Vector3(boost01, 1f, 1f);
            boostFill.color = boost01 <= 0.02f ? SpaceflyStyle.Dim : (boosting ? SpaceflyStyle.Coral : SpaceflyStyle.Gold);
            boostLabelText.color = boosting ? SpaceflyStyle.Gold : SpaceflyStyle.Muted;

            if (!hasTarget)
            {
                alignHintText.text = string.Empty;
            }
            else if (alignment <= SpaceflyRules.PerfectRadius)
            {
                alignHintText.text = "PERFECT LINE";
                alignHintText.color = SpaceflyStyle.Gold;
            }
            else if (alignment <= SpaceflyRules.RingRadius - SpaceflyRules.ShipClearance)
            {
                alignHintText.text = "IN THE GATE";
                alignHintText.color = SpaceflyStyle.Mint;
            }
            else
            {
                alignHintText.text = "STEER TO THE RING";
                alignHintText.color = SpaceflyStyle.White;
            }

            if (simulated)
            {
                trackingText.text = string.Empty;
            }
            else if (!anyHands)
            {
                trackingText.text = "SHOW BOTH HANDS TO STEER";
                trackingText.color = SpaceflyStyle.Gold;
            }
            else if (!bothHands)
            {
                trackingText.text = "ONE HAND LOST — KEEP STEERING";
                trackingText.color = SpaceflyStyle.Gold;
            }
            else if (countdown)
            {
                trackingText.text = "HANDS UP LIKE HANDLEBARS";
                trackingText.color = SpaceflyStyle.Cyan;
            }
            else if (!calibrated)
            {
                trackingText.text = "HOLD STEADY — CALIBRATING";
                trackingText.color = SpaceflyStyle.Cyan;
            }
            else
            {
                trackingText.text = string.Empty;
            }

            damageFlash.color = SpaceflyStyle.WithAlpha(SpaceflyStyle.Coral, Mathf.Clamp01(hitFlash) * 0.42f);

            UpdatePopups(dt);
            if (bannerTime > 0f)
            {
                bannerTime -= dt;
                float alpha = Mathf.Clamp01(bannerTime / 0.5f);
                Color c = bannerText.color;
                c.a = alpha;
                bannerText.color = c;
                if (bannerTime <= 0f) bannerText.text = string.Empty;
            }
        }

        public void UpdateMenu(float dt, float time)
        {
            if (menuCanvas == null || !menuCanvas.gameObject.activeSelf) return;

            for (int i = 0; i < Buttons.Count; i++)
            {
                MenuButton button = Buttons[i];
                if (!button.Root.gameObject.activeSelf) continue;

                button.HoverBlend = Mathf.MoveTowards(button.HoverBlend, button.Hovered ? 1f : 0f, dt * 9f);
                button.PressPulse = Mathf.Max(0f, button.PressPulse - dt * 3.8f);

                float hover = button.HoverBlend;
                float press = button.PressPulse;
                Color active = Color.Lerp(button.BaseColor, button.HoverColor, hover);
                active = Color.Lerp(active, Color.white, press * 0.55f);

                float bob = Mathf.Sin(time * 2.1f + button.BobPhase) * 0.006f;
                button.Root.localPosition = button.BaseLocalPosition + new Vector3(0f, bob, 0f);
                button.Core.localScale = Vector3.one * (button.Radius * (1f + 0.11f * hover + 0.12f * press));
                button.Halo.localScale = Vector3.one * (button.Radius * 4.7f * (1f + 0.12f * hover + 0.18f * press));
                button.OrbitRing.localScale = Vector3.one * (button.Radius * 1.72f * (1f + 0.08f * hover + 0.08f * press));
                button.OrbitRing.localRotation = button.BaseOrbitRotation * Quaternion.Euler(0f, 0f, time * (34f + 86f * hover));

                button.CoreMaterial.SetColor("_BaseColor", active * 0.38f);
                button.CoreMaterial.SetColor("_EmissionColor", active);
                button.CoreMaterial.SetFloat("_EmissionStrength", 2.0f + 2.4f * hover + 2.0f * press);
                button.CoreMaterial.SetColor("_RimColor", Color.Lerp(button.BaseColor, Color.white, 0.45f + 0.4f * hover));
                button.HaloMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(active, 0.62f + 0.32f * hover));
                button.HaloMaterial.SetFloat("_Intensity", 1.0f + 1.4f * hover + 1.0f * press);
                button.OrbitMaterial.SetColor("_EmissionColor", active);
                button.OrbitMaterial.SetFloat("_EmissionStrength", 1.5f + 1.4f * hover + 1.0f * press);
                button.OrbitMaterial.SetColor("_BaseColor", active * 0.35f);
            }

            if (LaunchButton != null)
            {
                launchLabelText.color = Color.Lerp(SpaceflyStyle.Gold, Color.white, LaunchButton.HoverBlend);
            }
            if (MuteButton != null)
            {
                muteLabelText.color = Color.Lerp(muted ? SpaceflyStyle.Dim : SpaceflyStyle.Muted, Color.white, MuteButton.HoverBlend);
            }
            if (menuMode == MenuMode.Title || menuMode == MenuMode.Paused)
            {
                float pulse = 0.85f + 0.15f * Mathf.Sin(time * 3.2f);
                launchSubhintText.color = SpaceflyStyle.WithAlpha(SpaceflyStyle.Muted, pulse);
            }
        }

        private void UpdatePopups(float dt)
        {
            for (int i = 0; i < popups.Length; i++)
            {
                Popup p = popups[i];
                if (!p.Text.gameObject.activeSelf) continue;
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Text.gameObject.SetActive(false);
                    continue;
                }
                float t = 1f - p.Life / p.MaxLife;
                float alpha = Mathf.Clamp01(p.Life / 0.38f);
                Color c = p.Text.color;
                c.a = alpha;
                p.Text.color = c;
                p.Text.rectTransform.anchoredPosition = new Vector2(0f, p.StartY + p.Rise * (1f - (1f - t) * (1f - t)));
            }
        }

        private void ClearPopups()
        {
            for (int i = 0; i < popups.Length; i++)
            {
                popups[i].Life = 0f;
                popups[i].Text.gameObject.SetActive(false);
            }
        }

        private void SetControlText(string line1, string line2, string line3)
        {
            controlLine1.text = line1;
            controlLine2.text = line2;
            controlLine3.text = line3;
        }

        private static string BuildSummaryText(RunSummary s)
        {
            string newBest = s.NewBest
                ? "<size=26><color=#FFD166><b>NEW BEST</b></color></size>"
                : "<size=24><color=#9FB6D9>BEST " + SpaceflyStyle.FormatScore(s.Best) + "</color></size>";
            string bonus = s.Bonus > 0
                ? "   •   Finish bonus +" + s.Bonus
                : string.Empty;
            return "<size=24><color=#9FB6D9>FINAL SCORE</color></size>\n"
                + "<size=68><b>" + SpaceflyStyle.FormatScore(s.Score) + "</b></size>   " + newBest + "\n"
                + "<size=24><color=#C7D8F2>Rings " + s.RingsPassed + " / " + s.RingsSeen
                + "   •   Perfect " + s.Perfects + "   •   Stardust " + s.Stardust + "</color></size>\n"
                + "<size=24><color=#C7D8F2>Top combo ×" + s.MaxCombo + "   •   Shields " + s.Shields + bonus + "</color></size>";
        }

        private void BuildHud()
        {
            hudCanvas = CreateCanvas("Spacefly HUD", 1.8f, 0.0015f, 100, out hudCanvasComponent);

            damageFlash = AddImage(hudCanvas, "Damage Flash", SpaceflyStyle.WithAlpha(SpaceflyStyle.Coral, 0f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(damageFlash.rectTransform);

            Color hudPanel = new Color(0.025f, 0.045f, 0.10f, 0.50f);
            AddImage(hudCanvas, "Score Panel", hudPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -16f), new Vector2(340f, 200f));
            AddImage(hudCanvas, "Time Panel", hudPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -16f), new Vector2(230f, 120f));
            AddImage(hudCanvas, "Status Panel", hudPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -16f), new Vector2(370f, 200f));

            AddText(hudCanvas, "Score Label", "SCORE", 22, SpaceflyStyle.Muted, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -28f), new Vector2(360f, 28f));
            scoreText = AddText(hudCanvas, "Score", "0", 68, SpaceflyStyle.White, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -54f), new Vector2(560f, 84f), FontStyle.Bold);
            bestText = AddText(hudCanvas, "Best", "BEST  0", 20, SpaceflyStyle.Muted, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -140f), new Vector2(420f, 28f));
            comboText = AddText(hudCanvas, "Combo", string.Empty, 22, SpaceflyStyle.Gold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -174f), new Vector2(360f, 30f), FontStyle.Bold);

            AddText(hudCanvas, "Time Label", "TIME", 20, SpaceflyStyle.Muted, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(220f, 26f));
            timeText = AddText(hudCanvas, "Time", "75.0", 58, SpaceflyStyle.White, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(280f, 72f), FontStyle.Bold);

            sectorText = AddText(hudCanvas, "Sector", "SECTOR 1 / 3  •  CYAN DRIFT", 22, SpaceflyStyle.Cyan, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -28f), new Vector2(560f, 30f));
            AddText(hudCanvas, "Shield Label", "SHIELD", 19, SpaceflyStyle.Muted, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -70f), new Vector2(260f, 26f));
            for (int i = 0; i < shieldPips.Length; i++)
            {
                Image pip = AddImage(hudCanvas, "Shield Pip " + i, SpaceflyStyle.Mint,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(-54f - i * 32f, -112f), new Vector2(20f, 20f));
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                shieldPips[i] = pip;
            }

            boostLabelText = AddText(hudCanvas, "Boost Label", "COMET BOOST", 19, SpaceflyStyle.Muted, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -138f), new Vector2(280f, 24f));
            AddImage(hudCanvas, "Boost Back", SpaceflyStyle.PanelLight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -166f), new Vector2(264f, 14f));
            boostFill = AddImage(hudCanvas, "Boost Fill", SpaceflyStyle.Gold,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(-44f - 264f, -159f), new Vector2(264f, 10f));
            boostFill.rectTransform.pivot = new Vector2(0f, 0.5f);

            alignHintText = AddText(hudCanvas, "Align Hint", string.Empty, 24, SpaceflyStyle.White, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 68f), new Vector2(700f, 36f), FontStyle.Bold);
            countdownText = AddText(hudCanvas, "Countdown", string.Empty, 150, SpaceflyStyle.White, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(800f, 220f), FontStyle.Bold);
            bannerText = AddText(hudCanvas, "Banner", string.Empty, 40, SpaceflyStyle.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 188f), new Vector2(1000f, 60f), FontStyle.Bold);
            trackingText = AddText(hudCanvas, "Tracking Warning", string.Empty, 24, SpaceflyStyle.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -118f), new Vector2(760f, 36f), FontStyle.Bold);
            AddText(hudCanvas, "Boost Hint", "PINCH EITHER HAND TO BOOST", 19, SpaceflyStyle.Muted, TextAnchor.LowerCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(620f, 28f));

            for (int i = 0; i < popups.Length; i++)
            {
                Text popupText = AddText(hudCanvas, "Popup " + i, string.Empty, 34, SpaceflyStyle.White, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(800f, 52f), FontStyle.Bold);
                popupText.gameObject.SetActive(false);
                popups[i] = new Popup { Text = popupText, Life = 0f, MaxLife = 1f, StartY = 110f, Rise = 46f };
            }
        }

        private void BuildMenu()
        {
            menuCanvas = CreateCanvas("Spacefly Menu", 2.3f, 0.0018f, 110, out menuCanvasComponent);

            AddImage(menuCanvas, "Menu Shade", new Color(0.015f, 0.03f, 0.08f, 0.30f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Transform shade = menuCanvas.Find("Menu Shade");
            if (shade != null) Stretch(shade.GetComponent<RectTransform>());

            titleText = AddText(menuCanvas, "Title", "SPACEFLY", 122, SpaceflyStyle.White, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 215f), new Vector2(1120f, 150f),
                FontStyle.Bold, false, true);
            subtitleText = AddText(menuCanvas, "Subtitle", "C O M E T   R U N", 40, SpaceflyStyle.Cyan, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(1040f, 56f), FontStyle.Bold);
            taglineText = AddText(menuCanvas, "Tagline", "Thread the rings. Chase the stars.", 24, SpaceflyStyle.Muted,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1040f, 38f));

            controlsPanel = AddImage(menuCanvas, "Controls Panel", SpaceflyStyle.Panel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(840f, 150f));
            Transform panel = controlsPanel.transform;
            controlLine1 = AddText(panel, "Control 1", "HOLD BOTH HANDS LIKE HANDLEBARS", 27, SpaceflyStyle.Cyan, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 38f), new Vector2(800f, 36f), FontStyle.Bold);
            controlLine2 = AddText(panel, "Control 2", "Tilt to steer  •  Pinch to boost", 25, SpaceflyStyle.White, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(800f, 34f));
            controlLine3 = AddText(panel, "Control 3", "Thread rings. Grab stardust. Dodge debris.", 22, SpaceflyStyle.Muted,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(800f, 32f));

            summaryText = AddText(menuCanvas, "Summary", string.Empty, 28, SpaceflyStyle.White, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(960f, 190f), FontStyle.Normal, true);
            summaryText.lineSpacing = 1.05f;
            summaryText.gameObject.SetActive(false);

            launchLabelText = AddText(menuCanvas, "Launch Label", "PINCH TO LAUNCH", 28, SpaceflyStyle.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -262f), new Vector2(820f, 44f), FontStyle.Bold);
            launchSubhintText = AddText(menuCanvas, "Launch Subhint", "point at the orb and pinch", 19, SpaceflyStyle.Muted,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -302f), new Vector2(820f, 28f));

            bestMenuText = AddText(menuCanvas, "Best Menu", "BEST  0", 22, SpaceflyStyle.Muted, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -30f), new Vector2(420f, 30f));
            muteLabelText = AddText(menuCanvas, "Mute Label", "SOUND ON", 22, SpaceflyStyle.Muted, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -42f), new Vector2(280f, 30f));
        }

        private void BuildButtons()
        {
            Vector3 launchWorld = menuCanvas.GetComponent<RectTransform>().TransformPoint(new Vector3(0f, -185f, 0f));
            Vector3 launchLocal = cam.transform.InverseTransformPoint(launchWorld);
            launchLocal.z -= 0.08f;
            LaunchButton = BuildOrb("Launch", "launch", launchLocal, 0.115f, SpaceflyStyle.Gold, 0.3f);

            Vector3 muteWorld = menuCanvas.GetComponent<RectTransform>().TransformPoint(new Vector3(505f, 285f, 0f));
            Vector3 muteLocal = cam.transform.InverseTransformPoint(muteWorld);
            muteLocal.z -= 0.08f;
            MuteButton = BuildOrb("Mute", "mute", muteLocal, 0.068f, SpaceflyStyle.Violet, 1.7f);

            Buttons.Add(LaunchButton);
            Buttons.Add(MuteButton);
        }

        private MenuButton BuildOrb(string name, string id, Vector3 localPosition, float radius, Color color, float bobPhase)
        {
            MenuButton button = new MenuButton();
            button.Id = id;
            button.Radius = radius;
            button.HitRadius = radius * (id == "launch" ? 2.1f : 1.9f);
            button.BaseColor = color;
            button.BaseLocalPosition = localPosition;
            button.BobPhase = bobPhase;

            GameObject rootGo = new GameObject("Menu Orb " + name);
            button.Root = rootGo.transform;
            button.Root.SetParent(cam.transform, false);
            button.Root.localPosition = localPosition;
            button.Root.localRotation = Quaternion.identity;

            button.CoreMaterial = CreateOrbSurface(name + " Core", color, 2.1f);
            button.HaloMaterial = CreateOrbAdditive(name + " Halo", color, 1.0f);
            button.OrbitMaterial = CreateOrbSurface(name + " Orbit", color, 1.5f);

            button.Core = MakeOrbMesh("Core", orbSphereMesh, button.CoreMaterial, button.Root,
                Vector3.zero, Vector3.one * radius, Quaternion.identity);
            button.Halo = MakeOrbMesh("Halo", orbQuadMesh, button.HaloMaterial, button.Root,
                Vector3.zero, Vector3.one * (radius * 4.7f), Quaternion.identity);
            button.OrbitRing = MakeOrbMesh("Orbit", orbTorusMesh, button.OrbitMaterial, button.Root,
                Vector3.zero, Vector3.one * (radius * 1.72f), Quaternion.Euler(70f, 0f, 0f));
            button.BaseOrbitRotation = Quaternion.Euler(70f, 0f, 0f);
            return button;
        }

        private Material CreateOrbSurface(string name, Color color, float emissionStrength)
        {
            Material material = new Material(surfaceShader);
            material.name = name;
            material.SetColor("_BaseColor", color * 0.38f);
            material.SetColor("_EmissionColor", color);
            material.SetFloat("_EmissionStrength", emissionStrength);
            material.SetColor("_RimColor", Color.Lerp(color, Color.white, 0.45f));
            material.SetFloat("_RimPower", 2.0f);
            material.SetVector("_LightDir", new Vector4(-0.3f, 0.5f, -0.8f, 0f));
            return material;
        }

        private Material CreateOrbAdditive(string name, Color color, float intensity)
        {
            Material material = new Material(additiveShader);
            material.name = name;
            material.SetTexture("_MainTex", glowTexture);
            material.SetColor("_Color", SpaceflyStyle.WithAlpha(color, 0.62f));
            material.SetFloat("_Intensity", intensity);
            return material;
        }

        private static Transform MakeOrbMesh(string name, Mesh mesh, Material material, Transform parent,
            Vector3 localPosition, Vector3 localScale, Quaternion localRotation)
        {
            GameObject go = new GameObject(name);
            Transform t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localRotation = localRotation;
            t.localScale = localScale;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return t;
        }

        private Transform CreateCanvas(string name, float zDistance, float worldScale, int sortingOrder, out Canvas canvas)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Transform t = go.transform;
            t.SetParent(cam.transform, false);
            t.localPosition = new Vector3(0f, 0f, zDistance);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one * worldScale;

            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            scaler.dynamicPixelsPerUnit = 2f;

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1200f, 700f);
            rect.anchoredPosition = Vector2.zero;
            return t;
        }

        private Text AddText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, FontStyle style = FontStyle.Normal,
            bool wrap = false, bool withShadow = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Transform t = go.transform;
            t.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (withShadow)
            {
                Shadow shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.02f, 0.25f, 0.45f, 0.9f);
                shadow.effectDistance = new Vector2(4f, -5f);
                shadow.useGraphicAlpha = true;
            }
            return text;
        }

        private static Image AddImage(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Transform t = go.transform;
            t.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Mesh BuildTorusMesh(float majorRadius, float minorRadius, int majorSegments, int minorSegments)
        {
            int cols = majorSegments + 1;
            int rows = minorSegments + 1;
            Vector3[] vertices = new Vector3[cols * rows];
            Vector3[] normals = new Vector3[cols * rows];
            int[] triangles = new int[majorSegments * minorSegments * 6];
            for (int i = 0; i < cols; i++)
            {
                float theta = (i / (float)majorSegments) * Mathf.PI * 2f;
                float ct = Mathf.Cos(theta);
                float st = Mathf.Sin(theta);
                for (int j = 0; j < rows; j++)
                {
                    float phi = (j / (float)minorSegments) * Mathf.PI * 2f;
                    float cp = Mathf.Cos(phi);
                    float sp = Mathf.Sin(phi);
                    int index = i * rows + j;
                    vertices[index] = new Vector3((majorRadius + minorRadius * cp) * ct,
                        (majorRadius + minorRadius * cp) * st, minorRadius * sp);
                    normals[index] = new Vector3(cp * ct, cp * st, sp);
                }
            }
            int ti = 0;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = i * rows + j;
                    int b = (i + 1) * rows + j;
                    int c = i * rows + (j + 1);
                    int d = (i + 1) * rows + (j + 1);
                    triangles[ti++] = a;
                    triangles[ti++] = b;
                    triangles[ti++] = c;
                    triangles[ti++] = b;
                    triangles[ti++] = d;
                    triangles[ti++] = c;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "Spacefly HUD Torus";
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildQuadMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "Spacefly HUD Quad";
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSphereMesh(int lonSegments, int latSegments, float radius)
        {
            int cols = lonSegments + 1;
            int rows = latSegments + 1;
            Vector3[] vertices = new Vector3[cols * rows];
            Vector3[] normals = new Vector3[cols * rows];
            int[] triangles = new int[lonSegments * latSegments * 6];
            for (int i = 0; i < cols; i++)
            {
                float theta = (i / (float)lonSegments) * Mathf.PI * 2f;
                for (int j = 0; j < rows; j++)
                {
                    float phi = ((j / (float)latSegments) - 0.5f) * Mathf.PI;
                    Vector3 n = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi),
                        Mathf.Cos(phi) * Mathf.Sin(theta));
                    int index = i * rows + j;
                    vertices[index] = n * radius;
                    normals[index] = n;
                }
            }
            int ti = 0;
            for (int i = 0; i < lonSegments; i++)
            {
                for (int j = 0; j < latSegments; j++)
                {
                    int a = i * rows + j;
                    int b = (i + 1) * rows + j;
                    int c = i * rows + (j + 1);
                    int d = (i + 1) * rows + (j + 1);
                    triangles[ti++] = a;
                    triangles[ti++] = b;
                    triangles[ti++] = c;
                    triangles[ti++] = b;
                    triangles[ti++] = d;
                    triangles[ti++] = c;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "Spacefly HUD Sphere";
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
