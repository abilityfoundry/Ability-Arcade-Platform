using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ServerStarter : MonoBehaviour
{
    private TCPServer tcpServer;

    void Start()
    {
        tcpServer = new TCPServer();
        tcpServer.StartServer(8052); // 选择一个端口
    }
}
