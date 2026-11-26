using NUnit.Framework;
using UnityEngine;

public class StandUpAnimationTests
{
    /// <summary>
    /// Level changes reset every registered animatable, including flowers whose level
    /// is now inactive. Starting a coroutine on one logs an error, which fails this test.
    /// </summary>
    [Test]
    public void ResetAndStandUp_LeavesInactiveObjectAlone()
    {
        var flower = new GameObject("FlowerParent");
        try
        {
            flower.SetActive(false);
            var standUp = flower.AddComponent<StandUpAnimation>();
            Quaternion rotation = Quaternion.Euler(90f, 0f, 0f);
            flower.transform.rotation = rotation;

            standUp.ResetAndStandUp();

            // Transforms store rotation with tiny float error, so compare by angle.
            Assert.Less(Quaternion.Angle(rotation, flower.transform.rotation), 0.01f);
        }
        finally
        {
            Object.DestroyImmediate(flower);
        }
    }
}
