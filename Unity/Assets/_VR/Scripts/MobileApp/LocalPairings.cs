using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Companion apps this headset has let in with a server-checked ticket. Each
/// gets a pairing key, so it can reconnect on the local network when the
/// server can't be reached: the headset sends a fresh nonce and the app
/// answers with HMAC-SHA256(key, nonce). A pairing holds for one Player, and
/// goes when the server no longer lets this headset play as that Player.
/// </summary>
public sealed class LocalPairings
{
    [Serializable]
    private sealed class Pairing
    {
        public string pairingId = "";
        public string key = "";
        public string playerId = "";
        public string appId = "";
    }

    [Serializable]
    private sealed class Store
    {
        public List<Pairing> pairings = new List<Pairing>();
    }

    private readonly string _path;
    private readonly object _lock = new object();

    public LocalPairings(string directory)
    {
        _path = Path.Combine(directory, "local-pairings.json");
    }

    /// <summary>
    /// A new pairing for this app install and Player, replacing the one it had;
    /// returns its id and key.
    /// </summary>
    public (string pairingId, string key) Issue(string playerId, string appId)
    {
        var pairing = new Pairing
        {
            pairingId = Guid.NewGuid().ToString("D"),
            key = Convert.ToBase64String(RandomBytes(32)),
            playerId = playerId,
            appId = appId ?? ""
        };
        lock (_lock)
        {
            Store store = Load();
            store.pairings.RemoveAll(p => p.playerId == playerId && p.appId == pairing.appId);
            store.pairings.Add(pairing);
            Save(store);
        }
        return (pairing.pairingId, pairing.key);
    }

    /// <summary>True when <paramref name="proof"/> answers <paramref name="nonce"/> for a pairing of <paramref name="playerId"/>.</summary>
    public bool Verify(string pairingId, string nonce, string proof, string playerId)
    {
        if (string.IsNullOrEmpty(pairingId) || string.IsNullOrEmpty(nonce) ||
            string.IsNullOrEmpty(proof) || string.IsNullOrEmpty(playerId))
        {
            return false;
        }

        Pairing pairing;
        lock (_lock)
        {
            pairing = Load().pairings.Find(p => p.pairingId == pairingId);
        }
        if (pairing == null || pairing.playerId != playerId)
        {
            return false;
        }

        byte[] expected = Encoding.ASCII.GetBytes(Proof(pairing.key, nonce));
        byte[] given = Encoding.ASCII.GetBytes(proof.ToLowerInvariant());
        return FixedTimeEquals(expected, given);
    }

    /// <summary>Forgets pairings for Players this headset may no longer play as.</summary>
    public void KeepOnly(ICollection<string> playerIds)
    {
        lock (_lock)
        {
            Store store = Load();
            int removed = store.pairings.RemoveAll(p => !playerIds.Contains(p.playerId));
            if (removed > 0)
            {
                Save(store);
            }
        }
    }

    public static string NewNonce()
    {
        return Convert.ToBase64String(RandomBytes(24));
    }

    /// <summary>Lower-case hex HMAC-SHA256 of the nonce, keyed by the base64 pairing key.</summary>
    public static string Proof(string base64Key, string nonce)
    {
        using (var hmac = new HMACSHA256(Convert.FromBase64String(base64Key)))
        {
            byte[] mac = hmac.ComputeHash(Encoding.UTF8.GetBytes(nonce));
            var sb = new StringBuilder(mac.Length * 2);
            foreach (byte b in mac)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }
    }

    private Store Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                return JsonUtility.FromJson<Store>(File.ReadAllText(_path)) ?? new Store();
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[LocalPairings] Could not read pairings: " + e.Message);
        }
        return new Store();
    }

    private void Save(Store store)
    {
        string tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonUtility.ToJson(store));
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
        File.Move(tmp, _path);
    }

    private static byte[] RandomBytes(int count)
    {
        var bytes = new byte[count];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }
        return bytes;
    }

    private static bool FixedTimeEquals(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
        {
            return false;
        }
        int diff = 0;
        for (int i = 0; i < a.Length; i++)
        {
            diff |= a[i] ^ b[i];
        }
        return diff == 0;
    }
}
