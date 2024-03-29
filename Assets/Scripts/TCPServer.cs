
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public class TCPServer
{
    private TcpListener tcpListener;
    private Thread tcpListenerThread;
    private TcpClient connectedTcpClient;
    public event Action<string> OnMessageReceived;
    public bool IsClientConnected { get; private set; }
    public void StartServer(int port)
    {
        tcpListenerThread = new Thread(() => ListenForIncomingRequests(port));
        tcpListenerThread.IsBackground = true;
        tcpListenerThread.Start();
        Debug.Log("Server started on port " + port);
    }

    private void ListenForIncomingRequests(int port)
    {
        try
        {
            tcpListener = new TcpListener(IPAddress.Any, port);
            tcpListener.Start();
            Debug.Log("Server is listening on port " + port);

            Byte[] bytes = new Byte[1024];
            while (true)
            {
                using (connectedTcpClient = tcpListener.AcceptTcpClient())
                {
                    IsClientConnected = true; // 客户端连接时更新标志
                    Debug.Log("Client connected");
                    using (NetworkStream stream = connectedTcpClient.GetStream())
                    {
                        StringBuilder completeMessage = new StringBuilder();
                        int length;
                        while ((length = stream.Read(bytes, 0, bytes.Length)) != 0)
                        {
                            var incomingData = new byte[length];
                            Array.Copy(bytes, 0, incomingData, 0, length);
                            string clientMessage = Encoding.ASCII.GetString(incomingData);
                            completeMessage.Append(clientMessage);

                            // 检查是否包含换行符，表示消息结束
                            if (clientMessage.Contains("\n"))
                            {
                                // 处理每条独立的消息
                                string[] messages = completeMessage.ToString().Split(new[] { "\n" }, StringSplitOptions.RemoveEmptyEntries);
                                foreach (var msg in messages)
                                {
                                    Debug.Log("Message from client: " + msg);
                                    HandleReceivedMessage(msg);
                                }
                                completeMessage.Clear(); // 清空StringBuilder以接收新的消息
                            }
                        }
                    }
                }
                IsClientConnected = false; // 更新标志
            }
        }
        catch (SocketException socketException)
        {
            Debug.Log("SocketException " + socketException.ToString());
        }
    }


    private void HandleReceivedMessage(string message)
    {
        UnityMainThreadDispatcher.ExecuteOnMainThread(() => {
            OnMessageReceived?.Invoke(message);
            Debug.Log("已经Invoke");
        }); // 在这里添加你的消息处理逻辑

    }

    public void SendMessage(string message)
    {
        if (connectedTcpClient == null)
        {
            return;
        }

        try
        {
            NetworkStream stream = connectedTcpClient.GetStream();
            if (stream.CanWrite)
            {
                byte[] serverMessageAsByteArray = Encoding.ASCII.GetBytes(message);
                stream.Write(serverMessageAsByteArray, 0, serverMessageAsByteArray.Length);
                Debug.Log("Server sent his message - should be received by client");
            }
        }
        catch (SocketException socketException)
        {
            Debug.Log("Socket exception: " + socketException);
        }
    }

    
    public void StopServer()
    {
        if (tcpListener != null)
        {
            tcpListener.Stop();
        }
        if (tcpListenerThread != null)
        {
            tcpListenerThread.Abort();
        }
        if (connectedTcpClient != null)
        {
            connectedTcpClient.Close();
        }
    }
}