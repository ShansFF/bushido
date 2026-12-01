using UnityEngine;

namespace Bushido
{
    public sealed partial class BushidoPrototype
    {
        enum DojoMode { None, Tempest, Garden }
        enum TitlePage { Home, Dojo, Credits }
        DojoMode dojo;
        TitlePage titlePage;
        float dojoClock, gongPulse;
        int previousRecord;
        Transform gong;
        AudioClip gongTone;
        bool IsDojo => dojo != DojoMode.None;
        float DojoLength => dojo == DojoMode.Garden ? 90f : 60f;
        bool DojoAcceptsWaves => dojo == DojoMode.Garden || dojoClock < DojoLength - 8f;
        string DojoName => dojo == DojoMode.Tempest ? "Tempestad" : "Jardín de bambú";

        void EnterDojo(DojoMode choice)
        {
            dojo = choice;
            mission = 0;
            previousRecord = choice == DojoMode.Tempest ? progress.bestTempest : progress.bestGarden;
            BeginBattle();
        }

        void ReturnToTitle(TitlePage page)
        {
            paused = false;
            dojo = DojoMode.None;
            mission = 0;
            bossFinalStage = 0;
            mapPaperExit = -1f;
            Shader.SetGlobalFloat("_BossFinalInk", 0);
            titlePage = page;
            ShowTitleForest();
        }

        void RecordDojo()
        {
            if (dojo == DojoMode.Tempest) progress.bestTempest = Mathf.Max(arcade.Points, progress.bestTempest);
            else progress.bestGarden = Mathf.Max(arcade.Points, progress.bestGarden);
        }

        bool AdvanceDojoClock(float elapsed)
        {
            dojoClock += elapsed;
            arcade.Tick(elapsed);
            if (dojoClock >= DojoLength)
            {
                dojoClock = DojoLength;
                Finish(true);
                return false;
            }
            if (dojo == DojoMode.Tempest && dojoClock >= DojoLength - 6f && gong == null) OpenGong();
            return true;
        }

        void OpenGong()
        {
            pendingFrogs.Clear();
            pendingBombDelay = -1f;
            ClearProjectiles();
            CancelActiveGesture();
            gong = new GameObject("Gong del trueno").transform;
            gong.SetParent(world, false);
            gong.localPosition = new Vector3(0, 4, -.7f);
            art.Shape(gong, "Borde lacado", PrimitiveType.Sphere, Vector3.zero, new Vector3(2.7f, 2.7f, .22f), PrototypeArt.Ink);
            art.Shape(gong, "Bronce", PrimitiveType.Sphere, Vector3.back * .12f, new Vector3(2.54f, 2.54f, .17f), PrototypeArt.Gold);
            art.Shape(gong, "Centro", PrimitiveType.Sphere, Vector3.back * .22f, new Vector3(.74f, .74f, .16f), PrototypeArt.Red);
            for (int side = -1; side <= 1; side += 2)
            {
                art.Line(gong, new[] {new Vector3(side * .78f, 1.04f, 0), new Vector3(side * 1.25f, 2.03f, .02f)}, PrototypeArt.Ink, .05f);
            }
            art.Line(gong, new[] {new Vector3(-1.6f, 2.05f, 0), new Vector3(1.6f, 2.05f, 0)}, PrototypeArt.Red, .13f);
            RingGong(.68f);
            Tell("¡Gong final! Cruza el centro y levanta el dedo entre tajos.", 3f);
        }

        void UpdateGong(float delta)
        {
            gongPulse = Mathf.Max(0f, gongPulse - delta * 3f);
            gong.localRotation = Quaternion.Euler(0, Mathf.Sin(dojoClock * 29f) * gongPulse * 15f, Mathf.Sin(dojoClock * 4f) * 2f);
            gong.localScale = Vector3.one * (1f + gongPulse * .12f);
        }

        void CutGong(Vector3 a, Vector3 b)
        {
            if (SegmentDistance(gong.position, a, b) > .58f || !arcade.StrikeGong(strokeSerial)) return;
            gongPulse = 1f;
            bool accent = arcade.GongHits % 3 == 0;
            strokeHasSwing = true;
            FighterCut(b - a, accent);
            ShockRingBurst(gong.position + Vector3.back * .5f, Quaternion.identity, accent ? 2.3f : 1.3f, PrototypeArt.Gold);
            RingGong(accent ? 1.22f : 1f);
        }

        void RingGong(float pitch)
        {
            SetupCutAudio();
            if (gongTone == null)
            {
                const int rate = 22050;
                var samples = new float[rate];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = i / (float)rate, phase = 2f * Mathf.PI * 186f * t;
                    samples[i] = (.48f * Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2.72f) * Mathf.Exp(-t * 5))
                        * Mathf.Min(1, t * 220) * Mathf.Exp(-t * 6);
                }
                gongTone = AudioClip.Create("Gong de bronce", rate, 1, rate, false);
                gongTone.SetData(samples, 0);
            }
            if (gongAudio == null) { gongAudio = gameObject.AddComponent<AudioSource>(); gongAudio.playOnAwake = false; }
            gongAudio.pitch = pitch;
            gongAudio.PlayOneShot(gongTone, .85f);
        }
        AudioSource gongAudio;

        void DrawDojoHud()
        {
            var card = new Rect(428, 12, 424, 100);
            HangingTag(card);
            Caption(new Rect(450, 23, 162, 24), DojoName, PrototypeArt.Ink);
            Caption(new Rect(610, 23, 220, 24), $"{arcade.Points} pts     {Mathf.CeilToInt(DojoLength - dojoClock)} s", PrototypeArt.Ink, TextAnchor.MiddleRight);
            Bar(BarTime, new Rect(450, 52, 380, 11), 1f - dojoClock / DojoLength, dojoClock >= DojoLength - 10 ? PrototypeArt.Red : PrototypeArt.Jade);
            string rhythm = gong != null ? $"Gong   {arcade.GongHits}   ·   Cada tercer golpe vale 30" :
                arcade.RushLeft > 0 ? $"Frenesí ×2   ·   {Mathf.CeilToInt(arcade.RushLeft)} s" :
                $"Pétalos   {arcade.Petals} / 3";
            if (gong == null && dojo == DojoMode.Tempest && arcade.Chain > 0)
                rhythm += $"      Cadena ×{arcade.Chain}   ·   {Mathf.CeilToInt(arcade.ChainLeft)} s";
            Caption(new Rect(445, 69, 390, 27), rhythm, PrototypeArt.Ink, TextAnchor.MiddleCenter);
        }

        void DrawDojoMenu()
        {
            PaperCard(new Rect(190, 155, 900, 434));
            GUI.Label(new Rect(230, 173, 820, 62), "Dojo de los tajos", inkTitleStyle);
            Stroke(new Vector2(640, 260), new Vector2(640, 476), 3, Ink(.45f));
            DrawDojoChoice(224, DojoMode.Tempest, "Tempestad", "60 segundos. Encadena tajos triples, esquiva las bombas y haz sonar el gong final.", progress.bestTempest);
            DrawDojoChoice(665, DojoMode.Garden, "Jardín de bambú", "90 segundos de práctica sin bombas. Espera el anillo dorado y corta varias chanclas en un solo trazo.", progress.bestGarden);
            if (Button(new Rect(505, 513, 270, 48), "Volver al inicio")) titlePage = TitlePage.Home;
        }

        void DrawDojoChoice(float x, DojoMode choice, string name, string rules, int record)
        {
            GUI.Label(new Rect(x + 18, 250, 368, 42), name, inkTitleStyle);
            GUI.Label(new Rect(x + 22, 310, 345, 88), rules, paperTextStyle);
            GUI.Label(new Rect(x + 22, 401, 350, 34), $"Récord personal   {record} pts", paperTextStyle);
            if (Button(new Rect(x + 20, 450, 350, 50), "Jugar", true, choice == DojoMode.Tempest)) EnterDojo(choice);
        }

        void DrawCredits()
        {
            PaperCard(new Rect(245, 110, 790, 500));
            GUI.Label(new Rect(270, 136, 740, 56), "Créditos", inkTitleStyle);
            GUI.Label(new Rect(302, 215, 685, 300),
                "Bushido · Equipo de desarrollo\n\nIconos del mapa de Delapouite y Lorc (game-icons.net), adaptados en color y tamaño. CC BY 3.0.\n\nEscenario y efectos con recursos de Poly Haven, Grab3D, Quaternius, Kenney, para, Pavel Kutejnikov y Mert Ozan Katipoglu.\n\nTipografías Cinzel Decorative y Naganoshi. Las atribuciones y licencias completas acompañan al juego.", paperTextStyle);
            if (Button(new Rect(495, 535, 290, 48), "Volver al inicio")) titlePage = TitlePage.Home;
        }
    }
}
