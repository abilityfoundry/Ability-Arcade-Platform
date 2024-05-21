using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;


public class TCPServerController : MonoBehaviour
{

    private static TCPServerController instance;
    private TCPServer tcpServer;
    private UdpBroadcastSender udpBroadcastSender;
    public int port = 8053; // 你可以在Unity编辑器中设置这个端口

    void Start()
    {
      
        StartCoroutine(BroadcastServerPresence()); // 每5秒发送一次广播
    }
    private IEnumerator BroadcastServerPresence()
    {
        while (true)
        {
            if (!tcpServer.IsClientConnected)
            {
                udpBroadcastSender.SendBroadcast("Server Here");
            }
            yield return new WaitForSeconds(5f); // 每5秒检查一次
        }
    }
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(this.gameObject);

            // 初始化 TCPServer
            tcpServer = new TCPServer();
            tcpServer.StartServer(port);
            tcpServer.OnMessageReceived += HandleMessageReceived; // 订阅事件

            udpBroadcastSender = new UdpBroadcastSender();
        }
        else if (instance != this)
        {
            Destroy(this.gameObject);
        }
    }
    private void HandleMessageReceived(string message)
    {
        Debug.Log("Handling message: " + message);
        switch (message)
        {
            case "Next":
                DynamicInputManager.instance.MoveNext();
                break;
            case "Previous":
                // 执行“上一个”的逻辑
                DynamicInputManager.instance.MoveLast();
                break;
            case "Confirm":
                DynamicInputManager.instance.SelectButton();
                // 执行“确认”的逻辑
                break;
            // 可以添加更多的case
            case "Recenter":
                if (DynamicInputManager.instance.currentSettingState != DynamicInputManager.SettingState.Finished)
                { return; }
                GameObject.Find("Recenter").GetComponent<UIButton>().Recenter(); // 执行“确认”的逻辑
                break;
            case "MainMenu":
                if (DynamicInputManager.instance.currentSettingState != DynamicInputManager.SettingState.Finished)
                { return; }
                GameObject.Find("Transation Manager").GetComponent<SceneTransationManager>().GoToSceneName("Main Menu");
                DynamicInputManager.isGameMode = false;// 执行“确认”的逻辑
                break;
            case "Game1":
                if (DynamicInputManager.instance.currentSettingState != DynamicInputManager.SettingState.Finished)
                { return; }
                GameObject.Find("Transation Manager").GetComponent<SceneTransationManager>().GoToSceneName("Game1"); // 执行“确认”的逻辑
                DynamicInputManager.isGameMode = true;
                break;
            case "Calibration":
                GameObject.Find("Transation Manager").GetComponent<SceneTransationManager>().GoToSceneName("NewCalibrationScene"); // 执行“确认”的逻辑
                DynamicInputManager.isGameMode = false;
                break;
            default:
                // 如果没有匹配的case，执行默认逻辑
                break;
        }
        // 例如，你可以根据消息的内容来调用不同的方法
        // if (message == "someCommand") { DoSomething(); } // 在这里处理接收到的消息
    }
    private void OnDestroy()
    {
        // 当对象被销毁时，确保关闭服务器
        if (tcpServer != null)
        {
           
                tcpServer.OnMessageReceived -= HandleMessageReceived;
            
                tcpServer.StopServer();

        }
    }
}