#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Player display comes only from the device-authorized API list.</summary>
public class ClientAvatarDisplay : MonoBehaviour
{
    public static ClientAvatarDisplay instance;
    public Sprite defaultAvatar;
    public string clientId;
    public AccountSelector accountSelector;
    private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(this); return; }
        instance = this;
    }

    private void OnDestroy() { if (instance == this) instance = null; }

    public void LoadClientAvatar(string playerId, Image image)
    {
        if (image == null) return;
        image.sprite = LocalAvatar("none") ?? defaultAvatar;
        LoadClientAvatarSprite(playerId, sprite =>
        {
            if (image != null && sprite != null) image.sprite = sprite;
        });
    }

    /// <summary>Resolves a Player's avatar; a photo arrives after its download.</summary>
    public void LoadClientAvatarSprite(string playerId, Action<Sprite> done)
    {
        Sprite fallback = LocalAvatar("none") ?? defaultAvatar;
        UserAccount account = FindAccount(playerId);
        if (account?.avatar != null && account.avatar.kind == "preset" &&
            account.avatar.preset >= 1 && account.avatar.preset <= 5)
            done(LocalAvatar("preset-" + account.avatar.preset) ?? fallback);
        else if (account?.avatar != null && account.avatar.kind == "photo" && !string.IsNullOrEmpty(account.avatar.url))
            StartCoroutine(LoadPhoto(playerId, account.avatar.url, sprite => done(sprite ?? fallback)));
        else
            done(fallback);
    }

    private Sprite LocalAvatar(string name)
    {
        if (_sprites.TryGetValue(name, out Sprite sprite)) return sprite;
        Texture2D texture = Resources.Load<Texture2D>("Avatars/" + name);
        if (texture == null) return null;
        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f));
        _sprites[name] = sprite;
        return sprite;
    }

    private IEnumerator LoadPhoto(string playerId, string path, Action<Sprite> done)
    {
        if (_sprites.TryGetValue(path, out Sprite cached))
        {
            done(cached);
            yield break;
        }
        if (DeviceAuthClient.Instance == null) { done(null); yield break; }
        Texture2D texture = null;
        yield return DeviceAuthClient.Instance.LoadAvatar(playerId, path, value => texture = value);
        if (texture == null) { done(null); yield break; }
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f));
        _sprites[path] = sprite;
        done(sprite);
    }

    /// <summary>A saved Player, or one the Caretaker chooser shows before it's added.</summary>
    private static UserAccount FindAccount(string playerId)
    {
        UserAccount account = AccountManager.instance?.savedAccounts.Find(a => a.playerId == playerId);
        if (account == null && DeviceAuthClient.Instance != null)
            account = DeviceAuthClient.Instance.PendingChoicePlayers.Find(a => a.playerId == playerId);
        return account;
    }

    public void LoadClientName(string playerId, TextMeshProUGUI text)
    {
        if (text == null) return;
        UserAccount account = FindAccount(playerId);
        text.text = !string.IsNullOrEmpty(account?.displayName) ? account.displayName : XogoCopy.Get(XogoCopy.Key.User);
    }
}
#endif
