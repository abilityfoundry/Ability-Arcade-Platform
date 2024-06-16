using System.Collections;
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System;
using System.Text;
using UnityEngine.Assertions;
using System.Buffers.Binary;

public class ScreenStreamerUDP : MonoBehaviour
{
    public int videoPort = 8051;
    public int discoveryPort = 8888;
    private UdpClient udpVideoClient;
    private UdpClient udpDiscoveryClient;
    private IPEndPoint discoveryEndPoint;
    public string uniqueIdentifier = "OculusHeadset_1"; // Ensure this identifier is exactly 16 bytes
    private Texture2D capturedTexture;
    public Camera captureCamera; // Assign this in the Unity Editor
    public float captureInterval = 0.05f; // Capture every 0.05 seconds
    public int jpegQuality = 50; // JPEG quality (1-100)
    public float broadcastInterval = 3f;
    private const int MaxPacketSize = 1400; // Max size for each UDP packet
    private uint currentFrameId = 0 ;

    void Start()
    {
        try
        {

            uniqueIdentifier = NetworkUtils.GetLocalIPAddress(); // Get the local IP address
            udpVideoClient = new UdpClient();
            udpDiscoveryClient = new UdpClient();
            udpDiscoveryClient.EnableBroadcast = true;
            Debug.Log("UDP Clients initialized");

            discoveryEndPoint = new IPEndPoint(IPAddress.Broadcast, discoveryPort);
            InvokeRepeating("SendBroadcast", 0f, broadcastInterval); // Broadcast every broadcastInterval seconds

            // Initialize the Texture2D to a reduced size for better performance
            int width = captureCamera.pixelWidth / 2;
            int height = captureCamera.pixelHeight / 2;

            capturedTexture = new Texture2D(width, height, TextureFormat.RGB24, false);

            // Set up a RenderTexture
            RenderTexture renderTexture = new RenderTexture(width, height, 24);
            captureCamera.targetTexture = renderTexture;

            // Start the capture loop
            StartCoroutine(CaptureLoop());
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

    IEnumerator CaptureLoop()
    {
        while (true)
        {
            yield return new WaitForEndOfFrame();
            StartCoroutine(CaptureAndSendCameraView());
            yield return new WaitForSeconds(captureInterval); // Wait for the capture interval
        }
    }

    IEnumerator CaptureAndSendCameraView()
    {
        try
        {
            UInt32 frameId = currentFrameId ++;
            // Capture the RenderTexture
            RenderTexture.active = captureCamera.targetTexture;
            capturedTexture.ReadPixels(new Rect(0, 0, capturedTexture.width, capturedTexture.height), 0, 0);
            capturedTexture.Apply();

            // Restore the active RenderTexture
            RenderTexture.active = null;

            // Encode the texture into JPEG format with specified quality
            byte[] imageBytes = ImageConversion.EncodeToJPG(capturedTexture, jpegQuality);

            //Debug.Log("Sending data, length: " + imageBytes.Length);

            // Split the data into smaller packets
            int totalPackets = (imageBytes.Length + MaxPacketSize - 1) / MaxPacketSize;

            byte[] identifierBytes = Encoding.UTF8.GetBytes(uniqueIdentifier.PadRight(16));
            int identifierLength = identifierBytes.Length;
            //Assert.IsTrue(identifierLength == 16, $"Stupid Yifan not 16? {identifierLength}");

            for (int i = 0; i < totalPackets; i++)
            {
                int imageOffset = i * MaxPacketSize;
                int size = Mathf.Min(MaxPacketSize, imageBytes.Length - imageOffset);
                byte[] packet = new byte[2 + 4 + size + identifierLength];
                var packetOffset = 0;
                packet[packetOffset ++] = (byte)i; // Packet index
                packet[packetOffset ++] = (byte)totalPackets; // Total packets
                // packet[2] = frameId; // Marker to indicate start of image data
                BinaryPrimitives.WriteUInt32BigEndian(new Span<byte>(packet, packetOffset, 4), frameId);
                packetOffset += 4;

                Array.Copy(identifierBytes, 0, packet, packetOffset, identifierLength);
                packetOffset += identifierLength;

                Array.Copy(imageBytes, imageOffset, packet, packetOffset, size);

                udpVideoClient.Send(packet, packet.Length, new IPEndPoint(IPAddress.Broadcast, videoPort));

                //Debug.Log($"Sent packet {i + 1}/{totalPackets} with size {packet.Length}");
            }

           // Debug.Log("Data sent");
        }
        catch (Exception ex)
        {
            Debug.LogError("Error capturing and sending data: " + ex.Message);
        }

        yield return null;
    }

    void OnDestroy()
    {
        // Clean up
        udpVideoClient.Close();
        udpDiscoveryClient.Close();
        if (captureCamera.targetTexture != null)
        {
            captureCamera.targetTexture.Release();
        }
    }
}
