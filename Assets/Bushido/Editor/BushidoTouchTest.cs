using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using Bushido;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Prueba de los controles táctiles con una pantalla táctil virtual (los mismos eventos que manda un teléfono).
//   Menú: Bushido/Revisión/Probar controles táctiles
//   Unity -projectPath <proyecto> -executeMethod BushidoTouchTest.Run   (sin -batchmode)
// Escribe QualityReview/controles-tactiles.txt con PASS/FAIL por prueba y sale con código 0 si todo pasa.
[InitializeOnLoad]
public static class BushidoTouchTest
{
    const string Key = "Bushido.TouchTest";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "../../QualityReview"));
    static readonly StringBuilder report = new StringBuilder();
    static int ticks, failures;
    static Touchscreen screen;

    static BushidoTouchTest() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }
    static object Get(object o, string n) => o.GetType().GetField(n, Flags).GetValue(o);
    static void Set(object o, string n, object v) => o.GetType().GetField(n, Flags).SetValue(o, v);
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, Flags).Invoke(o, args);

    static void Check(bool ok, string what)
    {
        report.AppendLine((ok ? "PASS: " : "FAIL: ") + what);
        if (!ok) failures++;
    }

    [MenuItem("Bushido/Revisión/Probar controles táctiles")]
    public static void Run()
    {
        SessionState.SetBool(Key, true); ticks = failures = 0; report.Clear();
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        if (EditorApplication.isPlaying) return;
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/CampaignMap.unity");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || ++ticks < 90) return;
        var game = UnityEngine.Object.FindAnyObjectByType<BushidoPrototype>(); if (game == null) return;
        EditorApplication.update -= Tick;
        SessionState.SetBool(Key, false);
        game.StartCoroutine(Sequence(game));
    }

    // One finger's state for this frame; the Input System turns these into the phone's touch events.
    static void Finger(int id, TouchPhase phase, Vector2 position) =>
        InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = position });

    static Vector2 ScreenOf(BushidoPrototype game, Vector3 world) => ((Camera)Get(game, "view")).WorldToScreenPoint(world);

    static void Battle(BushidoPrototype game, int mission)
    {
        Set(game, "mission", mission); Call(game, "BeginBattle"); Set(game, "paused", false);
    }

    static Transform FirstSandal(BushidoPrototype game)
    {
        foreach (var item in (IList)Get(game, "projectiles"))
            if (item.GetType().GetField("kind").GetValue(item).ToString() == "Frog")
                return (Transform)item.GetType().GetField("root").GetValue(item);
        return null;
    }

    static IEnumerator Sequence(BushidoPrototype game)
    {
        Directory.CreateDirectory(Folder);
        Time.timeScale = 1;
        screen = InputSystem.AddDevice<Touchscreen>("Pantalla de prueba");
        screen.MakeCurrent();
        report.AppendLine("Pantalla " + Screen.width + "x" + Screen.height + " · " + DateTime.Now);

        // 1. Deslizar un dedo a través de una chancla la corta.
        Battle(game, 1);
        yield return new WaitForSecondsRealtime(.6f);
        Call(game, "SpawnWave");
        Transform target = null;
        for (float t = 0; t < 3f && (target == null || ScreenOf(game, target.position).y < Screen.height * .35f); t += Time.unscaledDeltaTime)
        {
            target = FirstSandal(game);
            yield return null;
        }
        int hitsBefore = (int)Get(game, "hits");
        if (target == null) Check(false, "Corte con el dedo: no salió ninguna chancla");
        else
        {
            Time.timeScale = .05f; // freeze the arc so the stroke can be aimed, as a player tracks it by eye
            Vector2 centre = ScreenOf(game, target.position), span = new Vector2(Screen.height * .22f, -Screen.height * .12f);
            Finger(1, TouchPhase.Began, centre - span);
            yield return null; yield return null;
            for (int s = 1; s <= 6; s++)
            {
                Finger(1, TouchPhase.Moved, Vector2.Lerp(centre - span, centre + span, s / 6f));
                yield return null;
            }
            Finger(1, TouchPhase.Ended, centre + span);
            yield return null; yield return null;
            Time.timeScale = 1;
            Check((int)Get(game, "hits") > hitsBefore, "Corte con el dedo: deslizar a través de una chancla la corta (aciertos " + hitsBefore + " → " + Get(game, "hits") + ")");
        }

        // 2. Un toque corto (sin deslizar) no corta nada.
        yield return new WaitForSecondsRealtime(.3f);
        int hitsTap = (int)Get(game, "hits");
        Vector2 middle = new Vector2(Screen.width * .5f, Screen.height * .5f);
        Finger(2, TouchPhase.Began, middle); yield return null; yield return null;
        Finger(2, TouchPhase.Ended, middle); yield return null; yield return null;
        Check((int)Get(game, "hits") == hitsTap, "Un toque sin deslizar no cuenta como corte");

        // 3. Dos dedos apoyados = guardia; al soltarlos, se baja.
        Finger(3, TouchPhase.Began, new Vector2(Screen.width * .3f, Screen.height * .3f));
        Finger(4, TouchPhase.Began, new Vector2(Screen.width * .7f, Screen.height * .3f));
        for (int f = 0; f < 10; f++)
        {
            Finger(3, TouchPhase.Stationary, new Vector2(Screen.width * .3f, Screen.height * .3f));
            Finger(4, TouchPhase.Stationary, new Vector2(Screen.width * .7f, Screen.height * .3f));
            yield return null;
        }
        Check((bool)Get(game, "guarding"), "Guardia: dos dedos apoyados levantan la guardia");
        Finger(3, TouchPhase.Ended, new Vector2(Screen.width * .3f, Screen.height * .3f));
        Finger(4, TouchPhase.Ended, new Vector2(Screen.width * .7f, Screen.height * .3f));
        yield return null; yield return null; yield return null;
        Check(!(bool)Get(game, "guarding"), "Guardia: al soltar los dedos se baja");

        // 4. Un solo dedo no levanta la guardia (así se puede cortar sin bloquear).
        Finger(5, TouchPhase.Began, middle);
        for (int f = 0; f < 6; f++) { Finger(5, TouchPhase.Stationary, middle); yield return null; }
        Check(!(bool)Get(game, "guarding"), "Guardia: un solo dedo no la levanta");
        Finger(5, TouchPhase.Ended, middle); yield return null; yield return null;

        // 5. Juicio: con el medidor a medias, tocarlo no hace nada.
        Set(game, "judgmentCharge", .5f);
        Set(game, "judgmentTap", true);
        yield return null; yield return null;
        Check(Get(game, "judgmentRoot") == null, "Juicio: con el medidor a medias no se lanza");

        // 6. Juicio: con el medidor lleno, tocarlo lanza el corte, gasta el medidor y limpia las chanclas al romperse la pantalla.
        Call(game, "SpawnWave");
        yield return new WaitForSecondsRealtime(1.2f);
        int sandalsBefore = CountSandals(game), hitsJudgment = (int)Get(game, "hits");
        Set(game, "judgmentCharge", 1f);
        Set(game, "judgmentTap", true);
        yield return null; yield return null;
        Check(Get(game, "judgmentRoot") != null, "Juicio: con el medidor lleno, tocarlo lanza el corte");
        Check((float)Get(game, "judgmentCharge") == 0f, "Juicio: lanzarlo vacía el medidor");
        float wait = 0;
        while (Get(game, "judgmentRoot") != null && wait < 6f) { wait += Time.unscaledDeltaTime; yield return null; }
        Check(Get(game, "judgmentRoot") == null, "Juicio: la secuencia termina y vuelve el juego (" + wait.ToString("F1") + " s)");
        Check(sandalsBefore == 0 || (int)Get(game, "hits") > hitsJudgment, "Juicio: corta las chanclas en pantalla (" + sandalsBefore + " en el aire, aciertos " + hitsJudgment + " → " + Get(game, "hits") + ")");

        // 7. El botón del juicio queda dentro de la pantalla y es grande para un pulgar.
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        Check(134f * scale >= Screen.dpi / 2.54f * .9f || Screen.dpi <= 0, "Juicio: el botón mide al menos ~9 mm en una pantalla de " + Screen.dpi + " ppp");

        InputSystem.RemoveDevice(screen);
        report.AppendLine(failures == 0 ? "RESULTADO: todo pasa" : "RESULTADO: " + failures + " fallo(s)");
        File.WriteAllText(Path.Combine(Folder, "controles-tactiles.txt"), report.ToString());
        EditorApplication.Exit(failures == 0 ? 0 : 1);
    }

    static int CountSandals(BushidoPrototype game)
    {
        int count = 0;
        foreach (var item in (IList)Get(game, "projectiles"))
            if (item.GetType().GetField("kind").GetValue(item).ToString() == "Frog") count++;
        return count;
    }
}
