using System.Collections;
using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System;

public class ScreenStreamerUDP : MonoBehaviour
{
    public int port = 8051;
    private UdpClient udpClient;
    private Texture2D capturedTexture;
    public Camera captureCamera; // Assign this in the Unity Editor
    public float captureInterval = 0.05f; // Capture every 0.05 seconds
    public int jpegQuality = 10; // JPEG quality (1-100)
    private const int MaxPacketSize = 1400; // Max size for each UDP packet

    void Start()
    {
        try
        {
            udpClient = new UdpClient();
            udpClient.EnableBroadcast = true;
            Debug.Log("UDP Client initialized");

            // Initialize the Texture2D to a reduced size for better performance
            int width = captureCamera.pixelWidth / 5;
            int height = captureCamera.pixelHeight / 5;

            capturedTexture = new Texture2D(width, height, TextureFormat.RGB24, false);

            // Set up a RenderTexture
            RenderTexture renderTexture = new RenderTexture(width, height, 24);
            captureCamera.targetTexture = renderTexture;

            // Start the capture loop
            StartCoroutine(CaptureLoop());
        }
        catch (Exception ex)
        {
            Debug.LogError("Error initializing UDP Client: " + ex.Message);
        }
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
            // Capture the RenderTexture
            RenderTexture.active = captureCamera.targetTexture;
            capturedTexture.ReadPixels(new Rect(0, 0, capturedTexture.width, capturedTexture.height), 0, 0);
            capturedTexture.Apply();

            // Restore the active RenderTexture
            RenderTexture.active = null;

            // Encode the texture into JPEG format with specified quality
            byte[] bytes = ImageConversion.EncodeToJPG(capturedTexture, jpegQuality);

            Debug.Log("Sending data, length: " + bytes.Length);

            // Split the data into smaller packets
            int totalPackets = (bytes.Length + MaxPacketSize - 1) / MaxPacketSize;

            for (int i = 0; i < totalPackets; i++)
            {
                int offset = i * MaxPacketSize;
                int size = Mathf.Min(MaxPacketSize, bytes.Length - offset);
                byte[] packet = new byte[size + 3];
                packet[0] = (byte)i; // Packet index
                packet[1] = (byte)totalPackets; // Total packets
                packet[2] = (byte)1; // Marker to indicate start of image data

                Array.Copy(bytes, offset, packet, 3, size);

                udpClient.Send(packet, packet.Length, "255.255.255.255", port);

                Debug.Log($"Sent packet {i + 1}/{totalPackets} with size {packet.Length}");
            }

            Debug.Log("Data sent");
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
        udpClient.Close();
        if (captureCamera.targetTexture != null)
        {
            captureCamera.targetTexture.Release();
        }
    }
}