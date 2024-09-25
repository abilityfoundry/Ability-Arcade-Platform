using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System;

public class ScreenStreamerUDP : MonoBehaviour
{
    public int discoveryPort = 8888;
    private UdpClient udpDiscoveryClient;
    private IPEndPoint discoveryEndPoint;
    public string deviceName = "OculusHeadset_1";
    public float broadcastInterval = 3f;

    void Start()
    {
        try
        {
            deviceName = SystemInfo.deviceName;
            udpDiscoveryClient = new UdpClient();
            udpDiscoveryClient.EnableBroadcast = true;
            discoveryEndPoint = new IPEndPoint(IPAddress.Broadcast, discoveryPort);
            InvokeRepeating("SendBroadcast", 0f, broadcastInterval);
        }
        catch (Exception ex)
        {
            Debug.LogError("Error initializing UDP Clients: " + ex.Message);
        }
    }

    void SendBroadcast()
    {
        string message = deviceName;
        byte[] data = Encoding.UTF8.GetBytes(message);
        udpDiscoveryClient.Send(data, data.Length, discoveryEndPoint);
    }

    void OnDestroy()
    {
        udpDiscoveryClient.Close();
    }
}
