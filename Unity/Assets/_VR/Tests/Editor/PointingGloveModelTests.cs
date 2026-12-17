using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The glove comes from Blender through FBX, where an axis or handedness slip is
/// easy to miss. These check the imported model where the ray code expects it.
/// Regenerate with Tools/Blender/pointing_glove.py.
/// </summary>
public class PointingGloveModelTests
{
    private GameObject glove;
    private Bounds bounds;
    private Vector3 tip;

    [SetUp]
    public void SetUp()
    {
        var model = Resources.Load<GameObject>(CartoonPointingGlove.ModelResource);
        Assert.IsNotNull(model, "Resources/" + CartoonPointingGlove.ModelResource + " is missing");
        glove = Object.Instantiate(model);
        bool first = true;
        tip = new Vector3(0f, 0f, float.MinValue);
        foreach (var filter in glove.GetComponentsInChildren<MeshFilter>())
        {
            foreach (Vector3 local in filter.sharedMesh.vertices)
            {
                Vector3 world = filter.transform.TransformPoint(local);
                if (first) { bounds = new Bounds(world, Vector3.zero); first = false; }
                else bounds.Encapsulate(world);
                if (world.z > tip.z) tip = world;
            }
        }
        Assert.IsFalse(first, "The glove has no mesh");
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(glove);
    }

    [Test]
    public void FingertipIsOnTheOriginWhereTheRayStarts()
    {
        Assert.That(tip.z, Is.InRange(-0.003f, 0.003f), "tip " + tip);
        Assert.That(Mathf.Abs(tip.x), Is.LessThan(0.008f), "tip " + tip);
        Assert.That(Mathf.Abs(tip.y), Is.LessThan(0.008f), "tip " + tip);
    }

    [Test]
    public void PointsForwardAndIsHandSized()
    {
        Assert.That(bounds.min.z, Is.InRange(-0.14f, -0.10f), "bounds " + bounds);
        Assert.That(bounds.size.x, Is.InRange(0.05f, 0.10f), "bounds " + bounds);
    }

    [Test]
    public void BackOfTheHandFacesUp_AndItIsARightHand()
    {
        // Curled fingers hang below the knuckles; the thumb (-x) is the short side.
        Assert.Greater(-bounds.min.y, bounds.max.y, "bounds " + bounds);
        Assert.Greater(bounds.max.x, -bounds.min.x, "bounds " + bounds);
    }

    [Test]
    public void OnTheLeftControllerItIsMirroredIntoALeftHand()
    {
        CartoonPointingGlove.SetHandedness(glove.transform, true);
        Bounds left = default; bool first = true; Vector3 leftTip = new Vector3(0f, 0f, float.MinValue);
        foreach (var filter in glove.GetComponentsInChildren<MeshFilter>())
        {
            foreach (Vector3 local in filter.sharedMesh.vertices)
            {
                Vector3 world = filter.transform.TransformPoint(local);
                if (first) { left = new Bounds(world, Vector3.zero); first = false; }
                else left.Encapsulate(world);
                if (world.z > leftTip.z) leftTip = world;
            }
        }
        // Thumb now on +x, fingertip still where the ray starts.
        Assert.Greater(-left.min.x, left.max.x, "bounds " + left);
        Assert.That(Vector3.Distance(leftTip, new Vector3(-tip.x, tip.y, tip.z)), Is.LessThan(0.002f));
        Assert.That(Mathf.Abs(leftTip.x), Is.LessThan(0.008f));

        CartoonPointingGlove.SetHandedness(glove.transform, false);
        Assert.AreEqual(Vector3.one, glove.transform.localScale);
    }

    [Test]
    public void CarriesItsBakedColours()
    {
        // The unlit shader draws vertex colours only; without them the glove is white.
        // They are stored as the sRGB values picked in the Blender script, unconverted.
        foreach (var filter in glove.GetComponentsInChildren<MeshFilter>())
        {
            Color[] colours = filter.sharedMesh.colors;
            Assert.AreEqual(filter.sharedMesh.vertexCount, colours.Length, "no vertex colours imported");
            bool yellow = false, outline = false;
            foreach (Color c in colours)
            {
                if (c.r > 0.85f && c.g > 0.7f && c.b < 0.5f) yellow = true;
                if (c.r < 0.4f && c.g < 0.3f) outline = true;
            }
            Assert.IsTrue(yellow, "no glove-yellow vertices (were the colours converted on export?)");
            Assert.IsTrue(outline, "no outline vertices");
        }
    }

    [Test]
    public void ItsUnlitShaderIsPresentAndSupported()
    {
        var shader = Resources.Load<Shader>(CartoonPointingGlove.ShaderResource);
        Assert.IsNotNull(shader);
        Assert.IsTrue(shader.isSupported);
    }
}
