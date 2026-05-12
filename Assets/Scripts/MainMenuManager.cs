using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport.Relay;
using RelayServerData = Unity.Networking.Transport.Relay.RelayServerData;
using System.Net;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;

public class MainMenuManager : MonoBehaviour
{
    private GameObject menuCanvasObj;
    private Canvas menuCanvas;
    
    private List<RectTransform> animLetters = new List<RectTransform>();
    private List<Vector2> originalPositions = new List<Vector2>();
    private float timeElapsed = 0f;

    private GameObject rulesPopup;
    private GameObject lobbyPopup;
    private InputField ipInput;
    private NetworkDiscovery discovery;
    private bool isMatchmaking = false;
    private int targetMatchmakingPlayers = 2; // FİX: Aranan oyuncu sayısı kontrolü

    public void Initialize()
    {
        discovery = gameObject.GetComponent<NetworkDiscovery>();
        if (discovery == null) discovery = gameObject.AddComponent<NetworkDiscovery>();
        discovery.OnServerFound += OnLANServerFound;

        BuildMenuCanvas();
        ShowMenu(); 
    }

    public void ShowMenu()
    {
        if (menuCanvasObj != null)
            menuCanvasObj.SetActive(true);
        else
            BuildMenuCanvas();

        AudioManager.Instance?.Play(AudioManager.SoundType.MenuAmbiance);
    }

    private void BuildMenuCanvas()
    {
        menuCanvasObj = new GameObject("MainMenuCanvas");
        menuCanvas = menuCanvasObj.AddComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        menuCanvas.sortingOrder = 50;

        CanvasScaler scaler = menuCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920); 
        scaler.matchWidthOrHeight = 0.5f;
        menuCanvasObj.AddComponent<GraphicRaycaster>();

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        // Modern Arka Plan
        GameObject bgObj = new GameObject("MenuOverlay");
        bgObj.transform.SetParent(menuCanvasObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.02f, 0.02f, 0.05f, 0.95f); // Koyu Lacivert/Siyah
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero; bgRect.offsetMax = Vector2.zero;

        CreateAnimatedTitle("MAGNETIC", new Vector2(0, 450));
        
        GameObject subTitleObj = CreateTextObj("MAYHEM", 55, FontStyle.Bold, new Color(1f, 0.8f, 0.1f));
        SetAnchorsAndOffset(subTitleObj, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 320));
        
        GameObject lineInfo = new GameObject("SubLine");
        lineInfo.transform.SetParent(menuCanvasObj.transform, false);
        Image lineImg = lineInfo.AddComponent<Image>();
        lineImg.color = new Color(0.2f, 0.8f, 1f, 0.8f); // Neon Mavi Çizgi
        SetAnchorsAndOffset(lineInfo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 280), new Vector2(400, 4));

        GameObject playBtnObj = CreateButton("PlayButton", "OYUNA BAŞLA", 45, new Color(0.1f, 0.6f, 1f, 0.8f), Color.white);
        SetAnchorsAndOffset(playBtnObj, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(600, 120));
        AddButtonHoverEffect(playBtnObj);
        playBtnObj.GetComponent<Button>().onClick.AddListener(OnPlayClicked);

        GameObject rulesBtnObj = CreateButton("RulesButton", "KURALLAR", 35, new Color(0.1f, 0.1f, 0.2f, 0.8f), new Color(0.8f, 0.8f, 0.8f));
        SetAnchorsAndOffset(rulesBtnObj, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -280), new Vector2(400, 90));
        AddButtonHoverEffect(rulesBtnObj);
        rulesBtnObj.GetComponent<Button>().onClick.AddListener(OnRulesClicked);

        CreateRulesPopup();
        CreateLobbyPopup();
    }

    private void AddButtonHoverEffect(GameObject btnObj)
    {
        Outline outline = btnObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.2f, 0.8f, 1f, 0.5f);
        outline.effectDistance = new Vector2(4, -4);
        
        // Basit bir scale animasyonu için EventTrigger eklenebilir, şimdilik statik premium glow ekledik
    }

    private void CreateAnimatedTitle(string word, Vector2 centerOffset)
    {
        float letterSpacing = 95f;
        float totalWidth = (word.Length - 1) * letterSpacing;
        float startX = -totalWidth / 2f;

        animLetters.Clear();
        originalPositions.Clear();

        for (int i = 0; i < word.Length; i++)
        {
            float posX = startX + i * letterSpacing;
            string letter = word[i].ToString();

            GameObject letterObj = CreateTextObj(letter, 120, FontStyle.Bold, Color.white);
            RectTransform rect = letterObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            
            Vector2 finalPos = new Vector2(posX, centerOffset.y);
            rect.anchoredPosition = finalPos;
            rect.sizeDelta = new Vector2(100, 150);

            float t = (float)i / (word.Length - 1);
            Color col = Color.Lerp(new Color(0.2f, 0.8f, 1f), new Color(0.8f, 0.2f, 1f), t); // Mavi-Mor Gradient
            
            letterObj.GetComponent<Text>().color = col;
            Shadow shadow = letterObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.8f);
            shadow.effectDistance = new Vector2(4, -4);

            Outline ol = letterObj.AddComponent<Outline>();
            ol.effectColor = col * 0.5f;
            ol.effectDistance = new Vector2(2, -2);

            animLetters.Add(rect);
            originalPositions.Add(finalPos);
        }
    }

    private void Update()
    {
        if (animLetters.Count == 0 || menuCanvasObj == null || !menuCanvasObj.activeSelf) return;

        timeElapsed += Time.deltaTime * 2.5f;

        for (int i = 0; i < animLetters.Count; i++)
        {
            float wave = Mathf.Sin(timeElapsed + (i * 0.5f)) * 20f;
            animLetters[i].anchoredPosition = originalPositions[i] + new Vector2(0, wave);
        }
    }

    private Font GetMenuFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    private GameObject CreateTextObj(string content, int fontSize, FontStyle style, Color color)
    {
        GameObject txtObj = new GameObject("TextObj");
        txtObj.transform.SetParent(menuCanvasObj.transform, false);
        Text txt = txtObj.AddComponent<Text>();
        txt.font = GetMenuFont();
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false; // Metinler tıklamayı engellemesin
        return txtObj;
    }

    private void SetAnchorsAndOffset(GameObject obj, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size = default)
    {
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        if (size != default)
        {
            rect.sizeDelta = size;
        }
        else
        {
            // Eğer stretch (0 to 1) ise sizeDelta (0,0) olmalı, aksi takdirde taşma yapar
            if (anchorMin == Vector2.zero && anchorMax == Vector2.one)
                rect.sizeDelta = Vector2.zero;
            else
                rect.sizeDelta = new Vector2(800, 200);
        }
    }

    private GameObject CreateButton(string objName, string textContent, int fontSize, Color bgColor, Color textColor)
    {
        GameObject btnObj = new GameObject(objName);
        btnObj.transform.SetParent(menuCanvasObj.transform, false);
        
        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = btnObj.AddComponent<Button>();
        
        GameObject txtObj = CreateTextObj(textContent, fontSize, FontStyle.Bold, textColor);
        txtObj.transform.SetParent(btnObj.transform, false);
        SetAnchorsAndOffset(txtObj, Vector2.zero, Vector2.one, Vector2.zero); 

        return btnObj;
    }

    private void ApplyGlassmorphism(GameObject panel)
    {
        Image img = panel.GetComponent<Image>();
        if (img == null) img = panel.AddComponent<Image>();
        img.color = new Color(0.05f, 0.05f, 0.08f, 0.85f); // Koyu saydam

        Outline ol = panel.AddComponent<Outline>();
        ol.effectColor = new Color(0.3f, 0.5f, 1f, 0.4f);
        ol.effectDistance = new Vector2(3, -3);
    }

    private void CreateRulesPopup()
    {
        rulesPopup = new GameObject("RulesPopup");
        rulesPopup.transform.SetParent(menuCanvasObj.transform, false);
        ApplyGlassmorphism(rulesPopup);
        SetAnchorsAndOffset(rulesPopup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(850, 1100));

        GameObject title = CreateTextObj("KURALLAR", 55, FontStyle.Bold, new Color(0.2f, 0.8f, 1f));
        title.transform.SetParent(rulesPopup.transform, false);
        SetAnchorsAndOffset(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(600, 100));

        string rulesBody = 
        "1. Her oyuncunun kendine ait taşları vardır.\n\n" +
        "2. Sırası gelen oyuncu, kendi rezervinden bir taşı ortadaki masaya bırakır.\n\n" +
        "3. Süre sınırı vardır, süre dolarsa sıranı kaybedersin.\n\n" +
        "4. Mıknatısları birbirine değdirmeden yerleştir! Eğer taşları yapıştırırsan, hepsi geri döner ve eksi puan yersin.\n\n" +
        "5. Elindeki taşları ilk bitiren kazanır!";

        GameObject body = CreateTextObj(rulesBody, 36, FontStyle.Normal, new Color(0.9f, 0.9f, 0.95f));
        body.transform.SetParent(rulesPopup.transform, false);
        Text bodyTxt = body.GetComponent<Text>();
        bodyTxt.alignment = TextAnchor.UpperLeft;
        SetAnchorsAndOffset(body, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0, -60), new Vector2(0, 0)); 
        RectTransform rect = body.GetComponent<RectTransform>();
        rect.offsetMin = new Vector2(60, 150); 
        rect.offsetMax = new Vector2(-60, -200); 

        GameObject closeBtn = CreateButton("CloseRules", "KAPAT", 40, new Color(0.8f, 0.2f, 0.3f, 0.9f), Color.white);
        closeBtn.transform.SetParent(rulesPopup.transform, false);
        SetAnchorsAndOffset(closeBtn, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(350, 90));
        AddButtonHoverEffect(closeBtn);
        closeBtn.GetComponent<Button>().onClick.AddListener(() => { rulesPopup.SetActive(false); });

        rulesPopup.SetActive(false); 
    }

    private Text joinCodeDisplay;
    private InputField joinCodeInput;
    private GameObject statusText;

    private void CreateLobbyPopup()
    {
        lobbyPopup = new GameObject("LobbyPopup");
        lobbyPopup.transform.SetParent(menuCanvasObj.transform, false);
        ApplyGlassmorphism(lobbyPopup);
        SetAnchorsAndOffset(lobbyPopup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(850, 1300));

        GameObject title = CreateTextObj("LOBİ BAĞLANTISI", 55, FontStyle.Bold, new Color(1f, 0.8f, 0.1f));
        title.transform.SetParent(lobbyPopup.transform, false);
        SetAnchorsAndOffset(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(600, 100));

        // --- Host Alanı ---
        GameObject hostTitle = CreateTextObj("OYUN KUR (HOST)", 40, FontStyle.Bold, new Color(0.3f, 0.8f, 1f));
        hostTitle.transform.SetParent(lobbyPopup.transform, false);
        SetAnchorsAndOffset(hostTitle, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(600, 80));

        GameObject h2 = CreateButton("H2", "2 Oyuncu", 35, new Color(0.2f, 0.6f, 1f, 0.8f), Color.white);
        h2.transform.SetParent(lobbyPopup.transform, false);
        SetAnchorsAndOffset(h2, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -280), new Vector2(400, 80));
        AddButtonHoverEffect(h2);
        h2.GetComponent<Button>().onClick.AddListener(() => StartMatchmaking(2));

        GameObject h3 = CreateButton("H3", "3 Oyuncu", 35, new Color(0.2f, 0.8f, 0.2f, 0.8f), Color.white);
        h3.transform.SetParent(lobbyPopup.transform, false);
        SetAnchorsAndOffset(h3, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -370), new Vector2(400, 80));
        AddButtonHoverEffect(h3);
        h3.GetComponent<Button>().onClick.AddListener(() => StartMatchmaking(3));

        GameObject h4 = CreateButton("H4", "4 Oyuncu", 35, new Color(1f, 0.6f, 0.1f, 0.8f), Color.white);
        h4.transform.SetParent(lobbyPopup.transform, false);
        SetAnchorsAndOffset(h4, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -460), new Vector2(400, 80));
        AddButtonHoverEffect(h4);
        h4.GetComponent<Button>().onClick.AddListener(() => StartMatchmaking(4));

        // --- DURUM MESAJI (Status Text) ---
        statusText = CreateTextObj("Lobiye Hazır", 32, FontStyle.Italic, new Color(0.2f, 0.8f, 1f));
        statusText.transform.SetParent(lobbyPopup.transform, false);
        SetAnchorsAndOffset(statusText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 180), new Vector2(700, 100));
        statusText.GetComponent<Text>().alignment = TextAnchor.MiddleCenter;

        // ODA KODU VE DİĞER GEREKSİZLERİ SİLDİK
        lobbyPopup.SetActive(false);
    }

    private void StartLANDiscovery()
    {
        SetStatus("Yerel ağ taranıyor...");
        discovery.StopScanning();
        discovery.StartScanning();
    }

    private void OnLANServerFound(NetworkDiscovery.DiscoveryData data, System.Net.IPEndPoint endPoint)
    {
        if (isMatchmaking)
        {
            // FİX: Sadece bizim aradığımız oyuncu sayısına uygun odalara gir
            if (data.TargetPlayers != targetMatchmakingPlayers) return;

            SetStatus($"{data.TargetPlayers} Kişilik Rakip bulundu! Bağlanılıyor...");
            isMatchmaking = false;
            discovery.StopScanning();
            JoinLANServer(endPoint.Address.ToString(), data.Port);
            return;
        }

        SetStatus($"Oyun bulundu: {data.ServerName} ({endPoint.Address})");
        discovery.StopScanning();
        
        // Otomatik Bağlan
        JoinLANServer(endPoint.Address.ToString(), data.Port);
    }

    private void JoinLANServer(string ip, ushort port)
    {
        SetStatus($"Bağlanılıyor: {ip}:{port}");
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.ConnectionData.Address = ip;
        transport.ConnectionData.Port = port;
        
        ConfigureNetworkManager();
        NetworkManager.Singleton.StartClient();
        
        menuCanvasObj.SetActive(false);
        AudioManager.Instance?.StopAmbiance();
    }

    private void OnPlayClicked()
    {
        AudioManager.Instance?.Play(AudioManager.SoundType.ButtonClick);
        lobbyPopup.SetActive(true);
        StartCoroutine(SlidePopup(lobbyPopup, true));
    }

    private void StartMatchmaking(int playerCount)
    {
        targetMatchmakingPlayers = playerCount;
        StartCoroutine(AutoLobbyMatchmaking(playerCount));
    }

    private IEnumerator AutoLobbyMatchmaking(int maxPlayers)
    {
        isMatchmaking = true;
        SetStatus($"{maxPlayers} Kişilik Oda Aranıyor...");

        // ÖNCELİKLE Unity Services'i başlat (Lobby API için ZORUNLU)
        var initTask = InitializeUnityServicesAsync();
        yield return new WaitUntil(() => initTask.IsCompleted);

        int retryCount = 2;
        bool joined = false;

        while (retryCount > 0 && !joined)
        {
            yield return new WaitForSeconds(2.5f);

            System.Threading.Tasks.Task<QueryResponse> queryTask = null;
            try { queryTask = LobbyService.Instance.QueryLobbiesAsync(); }
            catch (System.Exception e) { Debug.LogWarning("Lobi sorgulama hatası: " + e.Message); }

            if (queryTask != null)
            {
                yield return new WaitUntil(() => queryTask.IsCompleted);
                if (queryTask.IsCompletedSuccessfully)
                {
                    var lobbies = queryTask.Result.Results;
                    foreach (var lobby in lobbies)
                    {
                        if (lobby.MaxPlayers == maxPlayers && lobby.AvailableSlots > 0)
                        {
                            SetStatus("Uygun oda bulundu! Giriş yapılıyor...");
                            JoinWithRelay(lobby.Data["JoinCode"].Value);
                            joined = true;
                            break;
                        }
                    }
                }
            }
            retryCount--;
            if (!joined && retryCount > 0)
            {
                SetStatus($"Oda aranıyor (Tekrar: {retryCount})...");
            }
        }

        if (!joined)
        {
            SetStatus("Uygun oda yok, yeni oda kuruluyor...");
            isMatchmaking = false;
            StartCoroutine(CreateLobbyAndHost(maxPlayers));
        }
    }

    private async System.Threading.Tasks.Task InitializeUnityServicesAsync()
    {
        await InitializeUnityServices();
    }

    private int _pendingMaxPlayers;

    private IEnumerator CreateLobbyAndHost(int maxPlayers)
    {
        _pendingMaxPlayers = maxPlayers;

        // 1. Relay allocation oluştur
        var relayTask = RelayService.Instance.CreateAllocationAsync(maxPlayers - 1);
        yield return new WaitUntil(() => relayTask.IsCompleted);
        if (relayTask.IsFaulted) { SetStatus("Relay hatası!"); yield break; }
        var allocation = relayTask.Result;

        var codeTask = RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        yield return new WaitUntil(() => codeTask.IsCompleted);
        if (codeTask.IsFaulted) { SetStatus("Kod alma hatası!"); yield break; }
        string relayCode = codeTask.Result;

        // 2. Global Lobby oluştur
        var lobbyOptions = new CreateLobbyOptions {
            IsPrivate = false,
            Data = new Dictionary<string, DataObject> {
                { "JoinCode", new DataObject(DataObject.VisibilityOptions.Public, relayCode) }
            }
        };

        var lobbyTask = LobbyService.Instance.CreateLobbyAsync("MagneticRoom", maxPlayers, lobbyOptions);
        yield return new WaitUntil(() => lobbyTask.IsCompleted);
        if (lobbyTask.IsFaulted) { SetStatus("Lobi oluşturma hatası!"); yield break; }

        // 3. Transport ayarla ve Host başlat
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));

        ConfigureNetworkManager();

        // ÖNEMLİ: Callback'i HOST BAŞLAMADAN ÖNCE kaydet (çalışan projedeki gibi)
        NetworkManager.Singleton.OnClientConnectedCallback += OnMatchmakingClientConnected;
        NetworkManager.Singleton.StartHost();

        SetStatus($"{maxPlayers} Kişilik Lobi Kuruldu! Rakip Bekleniyor...");
    }

    private void OnMatchmakingClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        int count = NetworkManager.Singleton.ConnectedClientsList.Count;
        SetStatus($"Oyuncu Bekleniyor: {count}/{_pendingMaxPlayers}");
        Debug.Log($"[Matchmaking] Oyuncu bağlandı! Toplam: {count}/{_pendingMaxPlayers}");

        if (count >= _pendingMaxPlayers)
        {
            // Callback'i kaldır, bir daha tetiklenmesin
            NetworkManager.Singleton.OnClientConnectedCallback -= OnMatchmakingClientConnected;
            
            // Kısa gecikme ile oyunu başlat (network senkronizasyonu için)
            StartCoroutine(StartGameAfterDelay(0.8f));
        }
    }

    private IEnumerator StartGameAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        // GameManager henüz yoksa, prefab'dan oluştur ve network'e spawn et
        if (GameManager.Instance == null)
        {
            GameObject gmPrefab = Resources.Load<GameObject>("GameManagerPrefab");
            if (gmPrefab != null)
            {
                GameObject gmObj = Instantiate(gmPrefab);
                gmObj.GetComponent<NetworkObject>().Spawn();
                Debug.Log("[Matchmaking] GameManagerPrefab spawn edildi.");
                
                // Spawn olduktan sonra 1 frame bekle (Awake/OnNetworkSpawn çalışsın)
                yield return new WaitForSeconds(0.5f);
            }
            else
            {
                Debug.LogError("[Matchmaking] GameManagerPrefab Resources'da bulunamadı!");
                yield break;
            }
        }

        // Şimdi GameManager kesinlikle var
        if (GameManager.Instance != null)
        {
            GameManager.Instance.totalPlayers.Value = _pendingMaxPlayers;
            GameManager.Instance.StartGameFromMenu(_pendingMaxPlayers);
            Debug.Log($"[Matchmaking] Oyun başlatıldı! {_pendingMaxPlayers} oyuncu.");
        }
        else
        {
            Debug.LogError("[Matchmaking] GameManager hala bulunamadı!");
        }

        // Menüyü gizle
        if (menuCanvasObj != null) menuCanvasObj.SetActive(false);
        AudioManager.Instance?.StopAmbiance();
    }

    private void OnRulesClicked()
    {
        AudioManager.Instance?.Play(AudioManager.SoundType.ButtonClick);
        rulesPopup.SetActive(true);
        StartCoroutine(SlidePopup(rulesPopup, true));
    }

    private IEnumerator SlidePopup(GameObject popup, bool show)
    {
        RectTransform rt = popup.GetComponent<RectTransform>();
        Vector2 hiddenPos = new Vector2(0, -2000);
        Vector2 visiblePos = Vector2.zero;

        if (show)
        {
            rt.anchoredPosition = hiddenPos;
            popup.SetActive(true);
            float t = 0;
            while (t < 1f)
            {
                t += Time.deltaTime * 3f;
                rt.anchoredPosition = Vector2.Lerp(hiddenPos, visiblePos, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
        }
        else
        {
            float t = 0;
            while (t < 1f)
            {
                t += Time.deltaTime * 3f;
                rt.anchoredPosition = Vector2.Lerp(visiblePos, hiddenPos, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            popup.SetActive(false);
        }
    }
    private ushort FindAvailablePort(ushort startPort = 7777)
    {
        for (ushort port = startPort; port < startPort + 100; port++)
        {
            try
            {
                using (var socket = new System.Net.Sockets.Socket(
                    System.Net.Sockets.AddressFamily.InterNetwork,
                    System.Net.Sockets.SocketType.Dgram,
                    System.Net.Sockets.ProtocolType.Udp))
                {
                    socket.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, port));
                    return port;
                }
            }
            catch { }
        }
        return startPort;
    }

    private void SetStatus(string msg)
    {
        if (statusText != null)
            statusText.GetComponent<Text>().text = msg;
        Debug.Log($"[Relay] {msg}");
    }

    private async Task InitializeUnityServices()
    {
        try 
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // ParrelSync veya çift ekran için profil ayarı
                InitializationOptions options = new InitializationOptions();
                
                // Klasör yoluna bakarak klon olup olmadığını anla (%100 garanti yöntem)
                string currentPath = System.IO.Directory.GetCurrentDirectory();
                if (currentPath.ToLower().Contains("clone")) {
                    options.SetProfile("ClonePlayer_" + Random.Range(1, 999));
                } else {
                    options.SetProfile("MainPlayer");
                }

                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            Debug.Log($"[Matchmaking] Unity Services Hazır. Profil: {AuthenticationService.Instance.Profile}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Matchmaking] Servis başlatma hatası: {e.Message}");
        }
    }

    private void ConfigureNetworkManager()
    {
        NetworkManager.Singleton.NetworkConfig.ForceSamePrefabs = false;
        NetworkManager.Singleton.NetworkConfig.EnableSceneManagement = false;
        
        GameObject magnetPrefab = Resources.Load<GameObject>("MagnetPiecePrefab");
        GameObject netGmPrefab = Resources.Load<GameObject>("GameManagerPrefab");
        
        if (magnetPrefab != null && !NetworkManager.Singleton.NetworkConfig.Prefabs.Contains(magnetPrefab))
            NetworkManager.Singleton.AddNetworkPrefab(magnetPrefab);
        if (netGmPrefab != null && !NetworkManager.Singleton.NetworkConfig.Prefabs.Contains(netGmPrefab))
            NetworkManager.Singleton.AddNetworkPrefab(netGmPrefab);
    }

    private async void JoinWithRelay(string joinCode)
    {
        SetStatus("Odaya Katılınıyor...");
        
        try
        {
            await InitializeUnityServices();
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(new RelayServerData(joinAllocation, "dtls"));

            ConfigureNetworkManager();
            NetworkManager.Singleton.StartClient();

            SetStatus("Bağlandı! Oyun yükleniyor...");

            menuCanvasObj.SetActive(false);
            AudioManager.Instance?.StopAmbiance();
        }
        catch (System.Exception e)
        {
            SetStatus($"Bağlantı Hatası: {e.Message}");
        }
    }
}
