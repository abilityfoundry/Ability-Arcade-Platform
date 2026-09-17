#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using Firebase.Auth;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;

public class ClientAvatarDisplay : MonoBehaviour
{
    public static ClientAvatarDisplay instance;
   
    public Sprite defaultAvatar; // Assign a default avatar image in the Editor
    public string clientId; // Set this to the client's ID whose avatar you want to display
    public AccountSelector accountSelector;
    private FirestoreService firestoreService;
    private FirebaseAuth auth;

    private void Awake()
    {
        firestoreService = FindObjectOfType<FirestoreService>();
        auth = FirebaseAuth.DefaultInstance;
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(this.gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    
    
    private string GetClientId()
    {
        // For example, use the current user's ID
        FirebaseUser user = auth.CurrentUser;
        if (user != null)
        {
            return user.UserId;
        }
        else
        {
            Debug.LogError("No user is currently signed in.");
            return null;
        }
    }

    public async void LoadClientAvatar(string clientId, Image avatar)
    {
        Dictionary<string, object> clientData = await firestoreService.GetClientData(clientId);

        if (clientData != null)
        {
            if (clientData.TryGetValue("avatar_url", out object avatarUrlObj))
            {
                string avatarUrl = avatarUrlObj as string;

                if (!string.IsNullOrEmpty(avatarUrl))
                {
                    Debug.Log("avatarUrl is:" + avatarUrl);
                    await DownloadAndSetAvatar(avatarUrl, avatar);
                }
                else
                {
                    Debug.Log("Avatar URL is empty. Using default avatar.");
                    SetDefaultAvatar(avatar);
                }
            }
            else
            {
                Debug.Log("Avatar URL not found in client data. Using default avatar.");
                SetDefaultAvatar(avatar);
            }
        }
        else
        {
            Debug.LogError("Failed to get client data.");
            SetDefaultAvatar(avatar);
        }
    }
    public async void LoadClientName(string clientId, TextMeshProUGUI text)
    {
        Dictionary<string, object> clientData = await firestoreService.GetClientData(clientId);

        if (clientData != null)
        {
            if (clientData.TryGetValue("nickname", out object nicknameObj))
            {
                string nickname = nicknameObj as string;

                if (!string.IsNullOrEmpty(nickname))
                {
                    Debug.Log("nickname is:" + nickname);
                    text.text = nickname;
                }
                else
                {
                    Debug.Log("nickname is empty. Using default nickname.");
                    text.text = XogoCopy.Get(XogoCopy.Key.User);
                }
            }
            else
            {
                Debug.Log("nickname not found in client data. Using default nickname.");
                text.text = XogoCopy.Get(XogoCopy.Key.User);
            }
        }
        else
        {
            Debug.LogError("Failed to get client data.");
            text.text = XogoCopy.Get(XogoCopy.Key.User);
        }
    }


    private async Task DownloadAndSetAvatar(string url, Image avatar)
    {
        Debug.Log("ENTER ASYNC AVATAR DOWNLAOD");
        UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);

        var operation = request.SendWebRequest();

        while (!operation.isDone)
        {
            Debug.Log("Downloading...");
            await Task.Yield(); // Await until the web request is done
        }

        if (request.result != UnityWebRequest.Result.Success)
        {
            long statusCode = request.responseCode;
            Debug.LogWarning(
                $"Avatar download failed ({statusCode}): {request.error}. URL: {url}");

            if (statusCode == 402 &&
                (url.Contains("firebasestorage.googleapis.com") || url.Contains("firebasestorage.app")))
            {
                Debug.LogWarning(
                    "Firebase Storage returned 402 Payment Required. " +
                    "The Firebase project likely needs the Blaze (pay-as-you-go) plan to access Storage buckets. " +
                    "See: https://firebase.google.com/docs/storage/faqs-storage-changes-announced-sept-2024");
            }

            SetDefaultAvatar(avatar);
        }
        else
        {
            Debug.Log("Avatar Download success");
            Texture2D texture = DownloadHandlerTexture.GetContent(request);
            avatar.sprite = SpriteFromTexture(texture);
            avatar.preserveAspect = true;
         
        }
    }

    private void SetDefaultAvatar(Image avatar)
    {
        avatar.sprite = defaultAvatar;
        avatar.preserveAspect = true;
       // avatar.rectTransform.localEulerAngles = new Vector3(0, 0, -90); 

    }

    private Sprite SpriteFromTexture(Texture2D texture)
    {
      
        if (texture == null) return null;

    
        float textureAspect = (float)texture.width / texture.height;

      
        int size = Mathf.Min(texture.width, texture.height); // 取较小的尺寸

      
        Rect rect;
        if (texture.width > texture.height)
        {
         
            int xOffset = (texture.width - texture.height) / 2;
            rect = new Rect(xOffset, 0, size, size);
        }
        else if (texture.height > texture.width)
        {
            
            int yOffset = (texture.height - texture.width) / 2;
            rect = new Rect(0, yOffset, size, size);
        }
        else
        {
           
            rect = new Rect(0, 0, texture.width, texture.height);
        }

      
        Sprite newSprite = Sprite.Create(
            texture,
            rect,
            new Vector2(0.5f, 0.5f) 
        );

        return newSprite;
    }

}
#endif
