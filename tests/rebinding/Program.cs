using System;
using System.Collections.Generic;
using Game.Controls;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

const string Backspace = "<Keyboard>/backspace";
const string FirstButton = "<Gamepad>/buttonNorth";
const string SecondButton = "<Gamepad>/buttonWest";

var scenarios = new (string Name, Action Run)[]
{
    ("Odłączenie ostatniego pada i ponowny nasłuch", DisconnectAndRestart),
    ("Backspace na karcie Pad", CancelWithKeyboard),
    ("Pełny stan z Backspace zwalnia K", CancelWithKeyboardAndReleaseOtherKey),
    ("Drugi pad pozostaje dostępny", KeepListeningWithAnotherPad),
    ("Odłączenie pada z kandydatem przy drugim padzie", DisconnectCandidateDevice),
    ("Dotychczasowe przyciski anulowania", BuiltInCancelControls),
    ("Mapa wyłączona przed nasłuchem", InitiallyDisabled),
    ("Zniszczenie akcji podczas nasłuchu", DisposeWhileListening),
    ("Błędny indeks przy starcie", FailedStart)
};
int passed = 0;
foreach (var (name, run) in scenarios)
{
    InputSystem.Reset();
    try { run(); passed++; Console.WriteLine($"PASS  {name}"); }
    catch (Exception e) { Console.WriteLine($"FAIL  {name} | {e.Message}"); }
}
Console.WriteLine($"Wynik {passed}/{scenarios.Length}");
return passed == scenarios.Length ? 0 : 1;

void DisconnectAndRestart()
{
    var pad = InputSystem.Connect();
    using var fixture = new Fixture();
    var op = fixture.Start();
    InputSystem.Send(pad, FirstButton);
    InputSystem.Disconnect(pad);
    Console.WriteLine($"  Odłączenie  {fixture.Snapshot()}");
    op.Complete(); // Spóźniona próba zakończenia po otwarciu okna na kolejny sygnał.
    fixture.AssertCancelled(op, true);

    pad = InputSystem.Connect();
    var retry = fixture.Start();
    InputSystem.Send(pad, SecondButton);
    retry.Complete();
    retry.Cancel();
    Console.WriteLine($"  Ponowienie  {fixture.Snapshot()}");
    Check(fixture.Results.Count == 2 && fixture.Results[1] && fixture.Saves == 1, "ponowienie musi zapisać raz");
    Check(fixture.Path == SecondButton && fixture.Action.actionMap.enabled, "nowe przypisanie lub stan mapy");
    fixture.AssertClean(retry);
}

void CancelWithKeyboard()
{
    var pad = InputSystem.Connect();
    using var fixture = new Fixture();
    var op = fixture.Start();
    var keyboard = new Keyboard();
    InputSystem.Send(keyboard, "<Keyboard>/k");
    InputSystem.Send(keyboard, Backspace, 0f);
    InputSystem.Send(keyboard, Backspace, eventType: typeof(DeviceConfigurationEvent));
    Check(op.Started && op.selectedControl == null, "karta Pad przyjęła obcy klawisz lub puszczenie Backspace");
    InputSystem.Send(pad, FirstButton);
    var input = InputSystem.Send(keyboard, Backspace, eventType: typeof(DeltaStateEvent));
    Console.WriteLine($"  Backspace   {fixture.Snapshot()}");
    fixture.AssertCancelled(op, true);
    Check(!input.handled && keyboard.IsPressed(Backspace), "delta Backspace nie dotarła do klawiatury");
}

void CancelWithKeyboardAndReleaseOtherKey()
{
    const string otherKey = "<Keyboard>/k";
    InputSystem.Connect();
    using var fixture = new Fixture();
    var keyboard = new Keyboard();
    InputSystem.Send(keyboard, otherKey);
    Check(keyboard.IsPressed(otherKey), "stan początkowy nie zawiera wciśniętego K");
    var op = fixture.Start();

    // A full state with only Backspace also releases K.
    var input = InputSystem.Send(keyboard, Backspace);
    Console.WriteLine($"  Pełny stan  obsłużone={input.handled}, K={keyboard.IsPressed(otherKey)}, {fixture.Snapshot()}");
    fixture.AssertCancelled(op, true);
    Check(!keyboard.IsPressed(otherKey), "K pozostał wciśnięty po anulowaniu nasłuchu");

    InputSystem.Send(keyboard, Backspace);
    fixture.AssertCancelled(op, true);
}

void KeepListeningWithAnotherPad()
{
    var first = InputSystem.Connect();
    var second = InputSystem.Connect();
    using var fixture = new Fixture();
    var op = fixture.Start();
    InputSystem.Disconnect(first);
    Check(op.Started && fixture.Results.Count == 0, "drugi pad powinien móc dokończyć nasłuch");
    InputSystem.Send(second, SecondButton);
    op.Complete();
    Check(fixture.Results.Count == 1 && fixture.Results[0] && fixture.Saves == 1, "drugi pad nie zapisał raz");
    fixture.AssertClean(op);
}

void DisconnectCandidateDevice()
{
    var first = InputSystem.Connect();
    InputSystem.Connect();
    using var fixture = new Fixture();
    var op = fixture.Start();
    InputSystem.Send(first, FirstButton);
    InputSystem.Disconnect(first);
    fixture.AssertCancelled(op, true);
}

void BuiltInCancelControls()
{
    using (var fixture = new Fixture())
    {
        var op = fixture.Start();
        InputSystem.Send(InputSystem.Connect(), "<Gamepad>/start");
        fixture.AssertCancelled(op, true);
    }
    using (var fixture = new Fixture(gamepad: false))
    {
        var op = fixture.Start();
        var keyboard = new Keyboard();
        InputSystem.Send(keyboard, "<Keyboard>/escape");
        Check(op.Started && op.selectedControl == null, "Escape wszedł do przypisania");
        InputSystem.Send(keyboard, Backspace);
        fixture.AssertCancelled(op, true);
    }
}

void InitiallyDisabled()
{
    using var fixture = new Fixture(enabled: false);
    var op = fixture.Start();
    op.Cancel();
    fixture.AssertCancelled(op, false);
}

void DisposeWhileListening()
{
    using var fixture = new Fixture();
    var op = fixture.Start();
    fixture.Dispose();
    fixture.AssertCancelled(op, false);
}

void FailedStart()
{
    using var fixture = new Fixture();
    try { fixture.Start(index: fixture.Action.bindings.Count); }
    catch (ArgumentOutOfRangeException)
    {
        Check(fixture.Action.actionMap.enabled, "mimo błędu startu mapa pozostała wyłączona");
        Check(fixture.Results.Count == 0 && InputSystem.EventListeners == 0 && InputSystem.DeviceListeners == 0,
            "nieudany start pozostawił subskrypcje lub powiadomił o wyniku");
        return;
    }
    throw new InvalidOperationException("atrapa zaakceptowała błędny indeks");
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class Fixture : IDisposable
{
    const string ExistingOverride = "<Test>/existing";
    readonly DrivingActions actions = new();
    readonly bool gamepad;
    public InputAction Action { get; }
    public readonly List<bool> Results = new();
    public int Saves { get; private set; }
    public string Path => Action.bindings[0].effectivePath;

    public Fixture(bool gamepad = true, bool enabled = true)
    {
        this.gamepad = gamepad;
        Action = (gamepad ? actions.Gamepad : actions.Keyboard).Horn;
        Action.ApplyBindingOverride(0, ExistingOverride);
        if (enabled) actions.Enable();
    }

    public InputActionRebindingExtensions.RebindingOperation Start(int index = 0)
    {
        // The panel saves only when the production callback reports a successful completion.
        var op = actions.StartRebind(Action, index, gamepad, changed =>
        {
            Results.Add(changed);
            if (changed) Saves++;
        });
        if (Action.actionMap.enabled) throw new InvalidOperationException("mapa włączona podczas nasłuchu");
        return op;
    }

    public string Snapshot() =>
        $"mapa={(Action.actionMap.enabled ? "wł." : "wył.")}, wywołania={Results.Count}, zapisy={Saves}, ścieżka={Path}";

    public void AssertCancelled(InputActionRebindingExtensions.RebindingOperation op, bool expectedEnabled)
    {
        if (Results.Count != 1 || Results[0] || Saves != 0 || Path != ExistingOverride || Action.actionMap.enabled != expectedEnabled)
            throw new InvalidOperationException(Snapshot());
        AssertClean(op);
    }

    public void AssertClean(InputActionRebindingExtensions.RebindingOperation op)
    {
        if (op.Started || op.Disposals != 1 || InputSystem.EventListeners != 0 || InputSystem.DeviceListeners != 0)
            throw new InvalidOperationException("operacja lub subskrypcje pozostały aktywne");
    }

    public void Dispose() => actions.Dispose();
}
