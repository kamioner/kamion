using System;
using Game.World.Streaming;
using UnityEngine.SceneManagement;

static class Program
{
    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void Main()
    {
        ExitDuringLoad(false);
        ExitDuringLoad(true);
        IgnoreLateCallbackInNextSession();
        AlreadyRemovedBySingleTransition();
        LoadCompletesWithoutScene();
        EngineRejectsLoad();
        Console.WriteLine("B-175: 6/6 PASS");
    }

    static void ExitDuringLoad(bool activationAlreadyAllowed)
    {
        const string tile = "exit";
        int adopted = 0, released = 0, unloadsBefore = SceneManager.Unloads;
        var lifetime = TileSceneOperation.Start(tile, _ => adopted++, () => released++, out var load);
        Check(!load.allowSceneActivation, "The streamer must initially hold activation.");
        if (activationAlreadyAllowed) load.allowSceneActivation = true;
        lifetime.Retire();
        lifetime.Retire();
        Check(load.allowSceneActivation && load.ActivationGrants == 1, "Activation must be granted exactly once.");
        Check(released == 0 && !lifetime.IsFinished, "Keep the lease while the load is pending.");

        var scene = new Scene { name = tile };
        SceneManager.Deliver(scene, LoadSceneMode.Additive);
        Check(adopted == 0 && SceneManager.Unloads == unloadsBefore, "Wait for load completion without adopting.");
        load.Complete();
        load.Complete();
        Check(SceneManager.Unloads == unloadsBefore + 1 && SceneManager.UnloadedScene == scene,
            "Unload the exact orphan scene once.");
        lifetime.Retire();
        Check(released == 0 && TileSceneOperation.IsReserved(tile), "Keep the lease and name through unload.");
        SceneManager.LastUnload.Complete();
        SceneManager.LastUnload.Complete();
        Check(!TileSceneOperation.IsReserved(tile) && lifetime.IsFinished && released == 1,
            "Release once after unload and allow the next load.");
        Console.WriteLine($"PASS exit-{(activationAlreadyAllowed ? "after" : "before")}-grant: grants={load.ActivationGrants}, "
            + $"unloads={SceneManager.Unloads - unloadsBefore}, releases={released}, adoptions={adopted}");
    }

    static void IgnoreLateCallbackInNextSession()
    {
        const string tile = "shared";
        int oldAdoptions = 0, newAdoptions = 0, oldReleases = 0, newReleases = 0;
        var old = TileSceneOperation.Start(tile, _ => oldAdoptions++, () => oldReleases++, out var oldLoad);
        var delayedCallback = SceneManager.CaptureLoadedCallbacks();
        old.Retire();

        var other = TileSceneOperation.Start("other", _ => newAdoptions++, null, out var otherLoad);
        Check(TileSceneOperation.IsReserved(tile), "The new session must wait to request the same tile.");
        var oldScene = new Scene { name = tile };
        SceneManager.Deliver(oldScene, LoadSceneMode.Additive);
        oldLoad.Complete();
        Check(oldAdoptions == 0 && newAdoptions == 0, "Neither session may adopt the old scene.");
        SceneManager.LastUnload.Complete();

        var next = TileSceneOperation.Start(tile, _ => newAdoptions++, () => newReleases++, out var nextLoad);
        delayedCallback(oldScene, LoadSceneMode.Additive);
        Check(oldAdoptions == 0 && newAdoptions == 0 && oldReleases == 1 && newReleases == 0,
            "A callback retained by the old operation must leave the new one alone.");
        var newScene = new Scene { name = tile };
        nextLoad.allowSceneActivation = true;
        SceneManager.Deliver(newScene, LoadSceneMode.Additive);
        nextLoad.Complete();
        Check(newAdoptions == 1, "The new session should adopt its own scene.");
        next.Retire();
        Check(SceneManager.UnloadedScene == newScene, "The new session must unload its own handle.");
        SceneManager.LastUnload.Complete();
        Check(newReleases == 1, "The next lease belongs to its own scene.");
        other.Retire();
        otherLoad.Complete();
        Console.WriteLine($"PASS late-callback: old-adoptions={oldAdoptions}, new-adoptions={newAdoptions}, "
            + $"old-releases={oldReleases}, new-releases={newReleases}");
    }

    static void AlreadyRemovedBySingleTransition()
    {
        const string tile = "single";
        int released = 0, adopted = 0, unloadsBefore = SceneManager.Unloads;
        var lifetime = TileSceneOperation.Start(tile, _ => adopted++, () => released++, out var load);
        SceneManager.Deliver(new Scene { name = tile }, LoadSceneMode.Single);
        Check(adopted == 0, "Single scene events do not belong to an additive load.");
        load.allowSceneActivation = true;
        var scene = new Scene { name = tile };
        SceneManager.Deliver(scene, LoadSceneMode.Additive);
        Check(adopted == 1, "The active session should adopt a normal additive load.");
        load.Complete();
        scene.isLoaded = false;
        lifetime.Retire();
        Check(released == 1 && lifetime.IsFinished && SceneManager.Unloads == unloadsBefore,
            "A scene already removed by Single needs no second unload.");
        Console.WriteLine("PASS single-removed-scene: unloads=0, releases=1");
    }

    static void LoadCompletesWithoutScene()
    {
        const string tile = "no-scene";
        int released = 0, adopted = 0;
        var lifetime = TileSceneOperation.Start(tile, _ => adopted++, () => released++, out var load);
        lifetime.Retire();
        load.Complete();
        SceneManager.Deliver(new Scene { name = tile }, LoadSceneMode.Additive);
        Check(released == 1 && adopted == 0 && lifetime.IsFinished && !TileSceneOperation.IsReserved(tile),
            "Completion without a scene must release the lease and remove the callback.");
        Console.WriteLine("PASS finished-without-scene: releases=1, adoptions=0");
    }

    static void EngineRejectsLoad()
    {
        const string tile = "rejected";
        SceneManager.FailNextLoad = true;
        var lifetime = TileSceneOperation.Start(tile, _ => { }, null, out var load);
        Check(lifetime == null && load == null && !TileSceneOperation.IsReserved(tile),
            "No scene or reservation on a rejected load. The caller still owns its lease.");
        Console.WriteLine("PASS rejected-load: reservations=0");
    }
}
