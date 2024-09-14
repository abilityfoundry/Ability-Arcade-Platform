using System.Collections;
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System;
using System.Text;
using System.Buffers.Binary;

public class ScreenStreamerUDP : MonoBehaviour
{
    public static ScreenStreamerUDP Instance;
    public int discoveryPort = 8888;
    private UdpClient udpDiscoveryClient;
    private IPEndPoint discoveryEndPoint;
    public string uniqueIdentifier = "OculusHeadset_1"; // Ensure this identifier is exactly 16 bytes

    public float broadcastInterval = 3f;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        try
        {
            uniqueIdentifier = NetworkUtils.GetLocalIPAddress(); // Get the local IP address
            udpDiscoveryClient = new UdpClient();
            udpDiscoveryClient.EnableBroadcast = true;
            Debug.Log("UDP Clients initialized");
            discoveryEndPoint = new IPEndPoint(IPAddress.Broadcast, discoveryPort);
            InvokeRepeating("SendBroadcast", 0f, broadcastInterval); // Broadcast every broadcastInterval seconds
        }
        catch (Exception ex)
        {
            Debug.LogError("Error initializing UDP Clients: " + ex.Message);
        }
    }

    void SendBroadcast()
    {
        byte[] data = Encoding.UTF8.GetBytes(uniqueIdentifier.PadRight(16));
        udpDiscoveryClient.Send(data, data.Length, discoveryEndPoint);
        Debug.Log("Broadcast sent: " + uniqueIdentifier.PadRight(16));
    }



    void OnDestroy()
    {

        udpDiscoveryClient.Close();

    }
}