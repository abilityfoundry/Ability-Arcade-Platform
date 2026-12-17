using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

public class LocalPairingsTests
{
    private string _dir;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "xogo-pairings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    [Test]
    public void Proof_MatchesTheApp()
    {
        // Same vector as the companion app's local_link_store_test.dart.
        Assert.AreEqual("f3aa74c9eab9f929771faefebd6f0ae61e732740851dca85f042cbfa82d80c11",
            LocalPairings.Proof("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=", "nonce-123"));
    }

    [Test]
    public void AnAppAnsweringItsNonce_IsLetIn_ForItsPlayerOnly()
    {
        var pairings = new LocalPairings(_dir);
        (string id, string key) = pairings.Issue("p1", "app-1");
        string nonce = LocalPairings.NewNonce();
        string proof = LocalPairings.Proof(key, nonce);

        Assert.IsTrue(pairings.Verify(id, nonce, proof, "p1"));
        Assert.IsTrue(new LocalPairings(_dir).Verify(id, nonce, proof, "p1"), "kept across restarts");
        Assert.IsFalse(pairings.Verify(id, nonce, proof, "p2"), "another Player");
        Assert.IsFalse(pairings.Verify(id, LocalPairings.NewNonce(), proof, "p1"), "an old answer to another nonce");
        Assert.IsFalse(pairings.Verify(id, nonce, LocalPairings.Proof(Convert.ToBase64String(new byte[32]), nonce), "p1"));
        Assert.IsFalse(pairings.Verify("unknown", nonce, proof, "p1"));
        Assert.IsFalse(pairings.Verify(id, nonce, "", "p1"));
    }

    [Test]
    public void ANewPairingForTheSameAppAndPlayer_ReplacesTheOldOne()
    {
        var pairings = new LocalPairings(_dir);
        (string oldId, string oldKey) = pairings.Issue("p1", "app-1");
        (string otherId, string otherKey) = pairings.Issue("p1", "app-2");
        (string newId, string newKey) = pairings.Issue("p1", "app-1");
        string nonce = LocalPairings.NewNonce();

        Assert.IsFalse(pairings.Verify(oldId, nonce, LocalPairings.Proof(oldKey, nonce), "p1"));
        Assert.IsTrue(pairings.Verify(newId, nonce, LocalPairings.Proof(newKey, nonce), "p1"));
        Assert.IsTrue(pairings.Verify(otherId, nonce, LocalPairings.Proof(otherKey, nonce), "p1"));
    }

    [Test]
    public void PairingsGo_WhenTheHeadsetMayNoLongerPlayAsTheirPlayer()
    {
        var pairings = new LocalPairings(_dir);
        (string id1, string key1) = pairings.Issue("p1", "app-1");
        (string id2, string key2) = pairings.Issue("p2", "app-1");
        pairings.KeepOnly(new HashSet<string> { "p2" });
        string nonce = LocalPairings.NewNonce();

        Assert.IsFalse(pairings.Verify(id1, nonce, LocalPairings.Proof(key1, nonce), "p1"));
        Assert.IsTrue(pairings.Verify(id2, nonce, LocalPairings.Proof(key2, nonce), "p2"));
    }
}
