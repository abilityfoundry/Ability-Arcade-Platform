using NUnit.Framework;
using UnityEngine;

public class FlatCameraFitTests
{
    private const float Authored = 60f;

    private static float HorizontalHalfTan(float verticalFov, float aspect)
    {
        return Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad) * aspect;
    }

    [TestCase(16f / 9f)]
    [TestCase(2f)]
    [TestCase(21f / 9f)]
    public void DesignShapeOrWider_KeepsAuthoredView(float aspect)
    {
        Assert.AreEqual(Authored, FlatCameraFit.VerticalFovFor(Authored, aspect));
    }

    [TestCase(1.6f)]
    [TestCase(4f / 3f)]
    [TestCase(1f)]
    [TestCase(0.64f)]
    public void NarrowerShapes_KeepTheSameHorizontalCoverage(float aspect)
    {
        float fitted = FlatCameraFit.VerticalFovFor(Authored, aspect);

        Assert.AreEqual(
            HorizontalHalfTan(Authored, FlatCameraFit.DesignAspect),
            HorizontalHalfTan(fitted, aspect),
            0.001f);
    }

    [Test]
    public void VeryNarrowShape_StopsAtTheLimit()
    {
        Assert.AreEqual(FlatCameraFit.MaxVerticalFov, FlatCameraFit.VerticalFovFor(Authored, 0.3f));
    }
}
