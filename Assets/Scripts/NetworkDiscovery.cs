using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using System.Collections.Generic;
using UnityEngine;

public class NetworkDiscovery : MonoBehaviour
{
    [Serializable]
    public struct DiscoveryData
    {
        public string ServerName;
        public ushort Port;
        public int TargetPlayers; // FİX: Hangi modda oyun kurulduğunu belirtir (2, 3, 4)
    }

    [Header("Settings")]
    public ushort DiscoveryPort = 47777;
    public float BroadcastInterval = 2f;
    
    private UdpClient _udpClient;
    private bool _isScanning;
    private bool _isBroadcasting;
    
    public event Action<DiscoveryData, IPEndPoint> OnServerFound;

    public void StartBroadcasting(string serverName, ushort port, int targetPlayers)
    {
        if (_isBroadcasting) return;
        
        _isBroadcasting = true;
        _udpClient = new UdpClient();
        _udpClient.EnableBroadcast = true;
        
        Task.Run(() => BroadcastLoop(serverName, port, targetPlayers));
        Debug.Log($"[Discovery] {targetPlayers} kişilik oyun yayını başlatıldı.");
    }

    public void StopBroadcasting()
    {
        _isBroadcasting = false;
        _udpClient?.Close();
        _udpClient = null;
    }

    private async Task BroadcastLoop(string serverName, ushort port, int targetPlayers)
    {
        var data = new DiscoveryData { ServerName = serverName, Port = port, TargetPlayers = targetPlayers };
        string json = JsonUtility.ToJson(data);
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
        IPEndPoint endPoint = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);

        while (_isBroadcasting)
        {
            try
            {
                await _udpClient.SendAsync(bytes, bytes.Length, endPoint);
            }
            catch (SocketException)
            {
                // Sessizce geç: Aktif bir ağ bağlantısı yoksa "No route to host" hatası verir, önemli değildir.
            }
            catch (Exception e)
            {
                // Sadece diğer önemli hataları logla ama uyarı olarak değil (konsolu kirletmesin)
                Debug.Log($"[Discovery] Yayın durumu: {e.Message}");
            }
            await Task.Delay((int)(BroadcastInterval * 1000));
        }
    }

    public void StartScanning()
    {
        if (_isScanning) return;
        
        // FİX: Dispatcher'ı ana iş parçacığında uyandır
        var dispatcher = UnityMainThreadDispatcher.Instance();

        _isScanning = true;
        try
        {
            _udpClient = new UdpClient();
            _udpClient.ExclusiveAddressUse = false;
            _udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
            
            Task.Run(ScanLoop);
            Debug.Log("[Discovery] Tarama başlatıldı...");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Discovery] Tarama başlatılamadı (Port meşgul olabilir): {e.Message}");
            _isScanning = false;
        }
    }

    public void StopScanning()
    {
        _isScanning = false;
        _udpClient?.Close();
        _udpClient = null;
    }

    private async Task ScanLoop()
    {
        while (_isScanning)
        {
            try
            {
                var result = await _udpClient.ReceiveAsync();
                string json = System.Text.Encoding.UTF8.GetString(result.Buffer);
                DiscoveryData data = JsonUtility.FromJson<DiscoveryData>(json);
                
                // IP adresini al
                IPEndPoint serverEp = result.RemoteEndPoint;
                
                // Ana iş parçacığında tetikle
                UnityMainThreadDispatcher.Instance().Enqueue(() => {
                    OnServerFound?.Invoke(data, serverEp);
                });
            }
            catch (ObjectDisposedException) { break; }
            catch (Exception e)
            {
                Debug.LogWarning($"[Discovery] Tarama hatası: {e.Message}");
            }
        }
    }

    private void OnDestroy()
    {
        StopBroadcasting();
        StopScanning();
    }
}

// Yardımcı Sınıf: Unity Ana İş Parçacığında Çalıştırmak İçin
public class UnityMainThreadDispatcher : MonoBehaviour
{
    private static UnityMainThreadDispatcher _instance;
    private readonly System.Collections.Generic.Queue<Action> _executionQueue = new System.Collections.Generic.Queue<Action>();

    public static UnityMainThreadDispatcher Instance()
    {
        if (_instance == null)
        {
            _instance = UnityEngine.Object.FindAnyObjectByType<UnityMainThreadDispatcher>();
            if (_instance == null)
            {
                var go = new GameObject("MainThreadDispatcher");
                _instance = go.AddComponent<UnityMainThreadDispatcher>();
                DontDestroyOnLoad(go);
            }
        }
        return _instance;
    }

    public void Enqueue(Action action)
    {
        lock (_executionQueue)
        {
            _executionQueue.Enqueue(action);
        }
    }

    private void Update()
    {
        lock (_executionQueue)
        {
            while (_executionQueue.Count > 0)
            {
                _executionQueue.Dequeue().Invoke();
            }
        }
    }
}
