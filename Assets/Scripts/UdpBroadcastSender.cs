using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class UdpBroadcastSender
{
    private const int BroadcastPort = 8051;
    private UdpClient udpClient;
    private IPEndPoint broadcastEndPoint;

    public UdpBroadcastSender()
    {
        udpClient = new UdpClient();
        broadcastEndPoint = new IPEndPoint(IPAddress.Broadcast, BroadcastPort);
    }

    public void SendBroadcast(string message)
    {
        try
        {
            byte[] sendBytes = Encoding.ASCII.GetBytes(message);
            udpClient.Send(sendBytes, sendBytes.Length, broadcastEndPoint);
        }
        catch (Exception e)
        {
            Debug.LogError("Exception: " + e.Message);
        }
    }
}