using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class GameManagerExecutionOrderTests
{
    [Test]
    public void GameManager_AwakesBeforeGameplayManagersThatUseInstance()
    {
        var gm = typeof(GameManager).GetCustomAttribute<DefaultExecutionOrder>();
        Assert.IsNotNull(gm, "GameManager needs DefaultExecutionOrder so Flat Mash cannot Awake PotGameManager first.");
        Assert.Less(gm.order, 0);

        var pot = typeof(PotGameManager).GetCustomAttribute<DefaultExecutionOrder>();
        int potOrder = pot != null ? pot.order : 0;
        Assert.Less(gm.order, potOrder);

        var bootstrap = typeof(GameplayBootstrap).GetCustomAttribute<DefaultExecutionOrder>();
        Assert.IsNotNull(bootstrap);
        Assert.Less(bootstrap.order, gm.order, "GameplayBootstrap (-200) should still run before GameManager.");
    }
}
