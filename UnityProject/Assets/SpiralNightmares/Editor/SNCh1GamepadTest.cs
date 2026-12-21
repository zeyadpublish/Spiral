// Gamepad input verification using virtual (simulated) gamepads from the Input System. No physical controller needed.
using System.Collections;
using System.Linq;
using System.Text;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class SNCh1GamepadBatch
{
    public const string Flag = "/workspace/spiral-nightmares/_ch1/run_gamepad.flag";
    public static void Run()
    {
        System.IO.File.WriteAllText(Flag, "1");
        EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
        EditorApplication.EnterPlaymode();
    }
}

[InitializeOnLoad]
public static class SNCh1GamepadHook
{
    static SNCh1GamepadHook() { EditorApplication.playModeStateChanged += OnPlay; }
    static void OnPlay(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode || !System.IO.File.Exists(SNCh1GamepadBatch.Flag)) return;
        System.IO.File.Delete(SNCh1GamepadBatch.Flag);
        new GameObject("SNCh1GamepadTest").AddComponent<SNCh1GamepadTest>();
    }
}

public class SNCh1GamepadTest : MonoBehaviour
{
    const string Report = "/workspace/spiral-nightmares/Logs/GamepadTest_Ch1_Act1.txt";
    StringBuilder log = new StringBuilder();
    int pass, fail;
    void Check(string n, bool ok, string d) { if (ok) pass++; else fail++; log.AppendLine((ok ? "PASS " : "FAIL ") + n + " | " + d); }

    IEnumerator Start()
    {
        log.AppendLine("Gamepad verification (virtual gamepads added with InputSystem.AddDevice<Gamepad>, states queued with QueueStateEvent), started " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (UTC+4)");
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        yield return new WaitForSeconds(1.5f);
        var archer = GameObject.Find("Timmy_Archer");
        var tink = GameObject.Find("Kaya_Tinkerer");
        var p0 = archer.GetComponent<SNPlayerMotor>();
        var p1 = tink.GetComponent<SNPlayerMotor>();
        var ai = tink.GetComponent<SNCompanionAI>();
        if (ai) ai.enabled = false;
        p0.localPlayerIndex = 0; p0.useExternalInput = false; p0.inputEnabled = true;
        p1.localPlayerIndex = 1; p1.useExternalInput = false; p1.inputEnabled = true;
        log.AppendLine("physical/real gamepads present before test: " + Gamepad.all.Count);

        var padA = InputSystem.AddDevice<Gamepad>();
        yield return null; yield return null;
        log.AppendLine("gamepads after adding virtual pad A: " + Gamepad.all.Count + " first=" + Gamepad.all[0].name);

        // one pad: controls player 0 only
        InputSystem.QueueStateEvent(padA, new GamepadState { leftStick = new Vector2(0.5f, 0f) });
        yield return null; yield return null; yield return null;
        Check("single pad: player 0 reads left stick", p0.AssignedGamepad == padA && p0.LastMoveInput.x > 0.3f, $"assigned={((p0.AssignedGamepad != null) ? p0.AssignedGamepad.name : "none")} move={p0.LastMoveInput}");
        Check("single pad: player 1 gets no pad (keyboard stays available)", p1.AssignedGamepad == null && p1.LastMoveInput.magnitude < 0.01f, $"assigned={((p1.AssignedGamepad != null) ? p1.AssignedGamepad.name : "none")} move={p1.LastMoveInput}");

        var kb = InputSystem.AddDevice<Keyboard>();
        yield return null; yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.RightArrow));
        yield return null; yield return null; yield return null;
        Check("single pad: player 1 still moves with keyboard arrows", p1.LastMoveInput.x > 0.5f, "move=" + p1.LastMoveInput);
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return null; yield return null;

        // partial stick = walk, full stick = run
        InputSystem.QueueStateEvent(padA, new GamepadState { leftStick = new Vector2(0f, 0.55f) });
        yield return null; yield return null; yield return null;
        Check("partial stick tilt gives partial (walk) input, no run", p0.LastMoveInput.magnitude > 0.3f && p0.LastMoveInput.magnitude < 0.8f && !p0.runInput, $"move={p0.LastMoveInput} run={p0.runInput}");
        InputSystem.QueueStateEvent(padA, new GamepadState { leftStick = new Vector2(0f, 1f) });
        yield return null; yield return null; yield return null;
        Check("full stick push runs (stick-far run)", p0.runInput, $"move={p0.LastMoveInput} run={p0.runInput}");
        InputSystem.QueueStateEvent(padA, new GamepadState { leftStick = new Vector2(0f, 0.5f) }.WithButton(GamepadButton.LeftShoulder));
        yield return null; yield return null; yield return null;
        Check("left shoulder runs", p0.runInput, "run=" + p0.runInput);
        InputSystem.QueueStateEvent(padA, new GamepadState(GamepadButton.DpadRight));
        yield return null; yield return null; yield return null;
        Check("d-pad moves", p0.LastMoveInput.x > 0.5f, "move=" + p0.LastMoveInput);

        // buttons
        InputSystem.QueueStateEvent(padA, new GamepadState(GamepadButton.South));
        yield return null; yield return null;
        bool jumpSeen = false, glideSeen = false;
        for (int i = 0; i < 4; i++) { jumpSeen |= p0.jumpPressed; glideSeen |= p0.glideHeld; yield return null; }
        Check("south (A/Cross) jump press and hold-to-glide flag", jumpSeen && glideSeen, $"jumpPressedSeen={jumpSeen} glideHeld={glideSeen}");
        InputSystem.QueueStateEvent(padA, new GamepadState(GamepadButton.West));
        yield return null; yield return null; yield return null;
        Check("west (X/Square) hold interact/push/pull", p0.interactHeld, "interactHeld=" + p0.interactHeld);
        InputSystem.QueueStateEvent(padA, new GamepadState(GamepadButton.East));
        yield return null; yield return null; yield return null;
        Check("east (B/Circle) crouch", p0.crouchInput && p0.IsCrouching, $"crouchInput={p0.crouchInput} crouching={p0.IsCrouching}");
        var rt = new GamepadState(); rt.rightTrigger = 1f;
        InputSystem.QueueStateEvent(padA, rt);
        yield return null; yield return null; yield return null;
        Check("right trigger aim", p0.aimHeld, "aimHeld=" + p0.aimHeld);
        InputSystem.QueueStateEvent(padA, new GamepadState(GamepadButton.RightShoulder));
        yield return null; yield return null;
        bool act = false; for (int i = 0; i < 4; i++) { act |= p0.actionPressed; yield return null; }
        Check("right shoulder bow/tool action", act, "actionPressedSeen=" + act);
        InputSystem.QueueStateEvent(padA, new GamepadState(GamepadButton.North));
        yield return null; yield return null;
        bool thr = false; for (int i = 0; i < 4; i++) { thr |= p0.throwPressed; yield return null; }
        Check("north (Y/Triangle) throw", thr, "throwPressedSeen=" + thr);

        // facing movement direction: push stick right (screen), character should turn toward that world direction
        InputSystem.QueueStateEvent(padA, new GamepadState { leftStick = new Vector2(1f, 0f) });
        Vector3 startPos = archer.transform.position;
        float t = 0; while (t < 1.2f) { t += Time.deltaTime; yield return null; }
        var cam = Camera.main.transform; var right = cam.right; right.y = 0; right.Normalize();
        float ang = Vector3.Angle(archer.transform.forward, right);
        Check("character faces movement direction (stick right)", ang < 25f, $"angleToMoveDir={ang:F1} moved={(archer.transform.position - startPos).magnitude:F2}m");

        // two pads
        InputSystem.QueueStateEvent(padA, new GamepadState());
        var padB = InputSystem.AddDevice<Gamepad>();
        yield return null; yield return null;
        InputSystem.QueueStateEvent(padA, new GamepadState { leftStick = new Vector2(-0.6f, 0f) });
        InputSystem.QueueStateEvent(padB, new GamepadState { leftStick = new Vector2(0f, -0.6f) }.WithButton(GamepadButton.West));
        yield return null; yield return null; yield return null;
        Check("two pads: pad 0 -> player 0", p0.AssignedGamepad == Gamepad.all[0] && p0.LastMoveInput.x < -0.3f, $"move={p0.LastMoveInput}");
        Check("two pads: pad 1 -> player 1", p1.AssignedGamepad == Gamepad.all[1] && p1.AssignedGamepad != p0.AssignedGamepad && p1.LastMoveInput.magnitude > 0.3f && p1.interactHeld, $"move={p1.LastMoveInput} interact={p1.interactHeld} p0interact={p0.interactHeld}");
        Check("two pads: player 0 does not receive pad 1 buttons", !p0.interactHeld, "p0 interactHeld=" + p0.interactHeld);

        // keyboard still works on player 0 with pads connected
        InputSystem.QueueStateEvent(padA, new GamepadState());
        InputSystem.QueueStateEvent(padB, new GamepadState());
        yield return null; yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
        yield return null; yield return null; yield return null;
        Check("keyboard still works for player 0 (D)", p0.LastMoveInput.x > 0.5f, "move=" + p0.LastMoveInput);

        InputSystem.RemoveDevice(padA); InputSystem.RemoveDevice(padB); InputSystem.RemoveDevice(kb);
        log.AppendLine($"SUMMARY pass={pass} fail={fail}");
        System.IO.File.WriteAllText(Report, log.ToString());
        EditorApplication.Exit(fail == 0 ? 0 : 1);
    }
}
