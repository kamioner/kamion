using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Total = Game.Gameplay.ClientDrivingEarnings.Total;

public sealed class B1115Tests
{
    // WORKING_VALUE. Total has an internal constructor in the gameplay assembly.
    static Total Row(decimal net, long seconds) =>
        (Total)Activator.CreateInstance(typeof(Total), BindingFlags.Instance | BindingFlags.NonPublic,
            null, new object[] { net, seconds }, null);

    [Test]
    public void NegativeTieExcludesMissingRateAndOrdersIdsOrdinally()
    {
        var result = new ClientRateLeaders(new Dictionary<string, Total>
        {
            ["b"] = Row(-5m, 3600), ["a"] = Row(100m, 0),
            ["Z"] = Row(-10m, 7200), ["c"] = Row(-6m, 3600)
        });
        Assert.AreEqual(-5m, result.HighestPlnPerHour);
        CollectionAssert.AreEqual(new[] { "Z", "b" }, result.LeaderIds);
        CollectionAssert.AreEqual(new[] { "a" }, result.WithoutDrivingTimeIds);
    }

    [Test]
    public void OnlyMissingRatesHaveNoLeader()
    {
        var result = new ClientRateLeaders(new Dictionary<string, Total>
        {
            ["a"] = Row(10m, 0), ["Z"] = Row(-1m, 0)
        });
        Assert.IsNull(result.HighestPlnPerHour);
        Assert.IsEmpty(result.LeaderIds);
        CollectionAssert.AreEqual(new[] { "Z", "a" }, result.WithoutDrivingTimeIds);
    }

    [Test]
    public void HigherRateReplacesLeaderEvenWhenDisplayAmountsMatch()
    {
        var result = new ClientRateLeaders(new Dictionary<string, Total>
        {
            ["a"] = Row(1.001m, 3600), ["b"] = Row(1.002m, 3600)
        });
        Assert.AreEqual(1.002m, result.HighestPlnPerHour);
        CollectionAssert.AreEqual(new[] { "b" }, result.LeaderIds);
        Assert.IsEmpty(result.WithoutDrivingTimeIds);
    }

    [Test]
    public void EmptyMapHasNoRateOrIds()
    {
        var result = new ClientRateLeaders(new Dictionary<string, Total>());
        Assert.IsNull(result.HighestPlnPerHour);
        Assert.IsEmpty(result.LeaderIds);
        Assert.IsEmpty(result.WithoutDrivingTimeIds);
    }
}
