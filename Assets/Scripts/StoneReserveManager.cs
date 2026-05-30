using UnityEngine;
using System.Collections.Generic;


public class StoneReserveManager : MonoBehaviour
{
    public static StoneReserveManager Instance { get; private set; }

    private List<GameObject> p1Stones;
    private List<GameObject> p2Stones;
    private List<GameObject> p3Stones;
    private List<GameObject> p4Stones;

    private const float P1_Z = -5.2f; // Alt
    private const float P2_Z =  5.2f; // Üst
    private const float P3_X = -3.6f; // Sol (Yeşil P2)
    private const float P4_X =  3.6f; // Sağ (Turuncu P4)
    private const float STONE_Y = 0.15f;

    private const int COLS_HORIZONTAL = 6;
    private const int COLS_VERTICAL = 1;
    private const float COL_SPACING = 0.65f; 
    private const float ROW_SPACING = 0.72f; 

    private void Awake()
    {
        Instance = this;
    }

    public void Initialize(int stonesPerPlayer, int playerCount)
    {
        // Deterministik seed
        Random.InitState(42);

        // 3 kişilikte sağa kayar, 2 ve 4 kişilikte ortada kalır
        float ox = (playerCount == 3) ? 1.5f : 0f;
        
        int hCols = (stonesPerPlayer >= 12) ? 6 : ((stonesPerPlayer >= 10) ? 5 : ((stonesPerPlayer >= 7) ? 4 : 3));
        float bgWidth = hCols * 0.8f;

        // Oyuncu 1: Mavi (Alt)
        p1Stones = new List<GameObject>(new GameObject[stonesPerPlayer]);
        CreateSideBackground(1, new Vector3(ox, -0.05f, P1_Z), new Vector3(bgWidth, 0.05f, 2.6f), new Color(0.1f, 0.85f, 1f));
        CreateReserveStones(1, stonesPerPlayer, new Vector3(ox, 0, P1_Z), p1Stones, true, hCols);

        // Oyuncu 3: Kırmızı (Üst) - 2, 3 ve 4 kişilikte her zaman var
        p3Stones = new List<GameObject>(new GameObject[stonesPerPlayer]);
        CreateSideBackground(3, new Vector3(ox, -0.05f, P2_Z), new Vector3(bgWidth, 0.05f, 2.6f), new Color(1f, 0.1f, 0.1f));
        CreateReserveStones(3, stonesPerPlayer, new Vector3(ox, 0, P2_Z), p3Stones, true, hCols);

        if (playerCount == 2) p2Stones = null; // 2 kişilikte yeşil yok

        if (playerCount >= 3)
        {
            // Oyuncu 2 = Yeşil (Sol)
            int p2Cols = (playerCount == 3) ? 2 : 1;
            float p2ScaleX = (playerCount == 3) ? 1.6f : 1.0f;
            float p2PosX = (playerCount == 3) ? P3_X - 0.3f : P3_X; // 3 kişilikte biraz daha sola çek ki genişlesin

            p2Stones = new List<GameObject>(new GameObject[stonesPerPlayer]);
            CreateSideBackground(2, new Vector3(p2PosX + ox, -0.05f, 0f), new Vector3(p2ScaleX, 0.05f, 4.2f), new Color(0.2f, 1f, 0.2f));
            CreateReserveStones(2, stonesPerPlayer, new Vector3(p2PosX + ox, 0, 0), p2Stones, false, p2Cols);
        }

        if (playerCount >= 4)
        {
            // Oyuncu 4 = Sarı (Sağ)
            p4Stones = new List<GameObject>(new GameObject[stonesPerPlayer]);
            CreateSideBackground(4, new Vector3(P4_X + ox, -0.05f, 0f), new Vector3(1.0f, 0.05f, 4.2f), new Color(1f, 0.8f, 0.1f));
            CreateReserveStones(4, stonesPerPlayer, new Vector3(P4_X + ox, 0, 0), p4Stones, false, 1);
        }
    }

    private void CreateSideBackground(int player, Vector3 pos, Vector3 scale, Color outlineColor)
    {
        GameObject bgLayer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bgLayer.name = $"SidePanelBG_P{player}";
        bgLayer.transform.position = pos;
        bgLayer.transform.localScale = scale;
        Destroy(bgLayer.GetComponent<Collider>());

        MeshRenderer r = bgLayer.GetComponent<MeshRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material m = new Material(s);
        m.SetColor("_BaseColor", outlineColor * 0.4f); // İç kısmı daha belirgin yap (siyah mıknatısla karışmasın)
        m.SetFloat("_Smoothness", 0.1f);
        r.material = m;

        GameObject glowLayer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        glowLayer.name = $"SidePanelGlow_P{player}";
        glowLayer.transform.position = pos - new Vector3(0, 0.01f, 0);
        glowLayer.transform.localScale = scale + new Vector3(0.4f, 0f, 0.4f);
        Destroy(glowLayer.GetComponent<Collider>());
        
        Material glowMat = new Material(s);
        glowMat.SetColor("_BaseColor", outlineColor);
        glowMat.SetColor("_EmissionColor", outlineColor * 2.5f);
        glowMat.EnableKeyword("_EMISSION");
        glowLayer.GetComponent<MeshRenderer>().material = glowMat;
    }

    private void CreateReserveStones(int player, int count, Vector3 basePos, System.Collections.Generic.List<GameObject> stoneArray, bool isHorizontal, int cols)
    {
        Color tintColor = GameManager.Instance.GetPlayerColor(player);
        for (int i = 0; i < count; i++)
        {
            Vector3 slotPos = GetSlotPosition(i, count, basePos, isHorizontal, cols);
            slotPos.x += Random.Range(-0.05f, 0.05f);
            slotPos.z += Random.Range(-0.05f, 0.05f);

            GameObject stone = Create3DPebble(slotPos, tintColor);
            stone.name = $"ReserveStone_P{player}_S{i}";
            stoneArray[i] = stone;
        }
    }

    private Vector3 GetSlotPosition(int slotIdx, int totalSlots, Vector3 basePos, bool isHorizontal, int cols)
    {
        int totalRows = Mathf.CeilToInt(totalSlots / (float)cols);
        float totalWidth = (cols - 1) * COL_SPACING;
        float totalHeight = (totalRows - 1) * ROW_SPACING;

        int row = slotIdx / cols;
        int col = slotIdx % cols;

        float offsetX = isHorizontal ? ((row % 2 == 0) ? 0f : (COL_SPACING * 0.45f)) : 0f;

        if (isHorizontal)
        {
            float x = basePos.x - totalWidth / 2f + col * COL_SPACING + offsetX;
            float z = basePos.z + totalHeight / 2f - row * ROW_SPACING;
            return new Vector3(x, STONE_Y, z);
        }
        else
        {
            // Dikey dizilim: X ekseninde dar (cols), Z ekseninde uzun (rows)
            float z = basePos.z + totalHeight / 2f - row * ROW_SPACING;
            float x = basePos.x - totalWidth / 2f + col * COL_SPACING + offsetX;
            return new Vector3(x, STONE_Y, z);
        }
    }

    private GameObject Create3DPebble(Vector3 pos, Color glowColor)
    {
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.transform.position = pos;
        float sx = Random.Range(0.38f, 0.46f);
        float sy = Random.Range(0.16f, 0.22f);
        float sz = Random.Range(0.34f, 0.42f);
        sphere.transform.localScale = new Vector3(sx, sy, sz);
        sphere.transform.rotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));

        SphereCollider sc = sphere.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.85f; 

        MeshRenderer r = sphere.GetComponent<MeshRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(s);
        mat.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.14f));
        mat.SetFloat("_Metallic", 0.2f);
        mat.SetFloat("_Smoothness", 0.85f);
        r.material = mat;

        return sphere;
    }

    private System.Collections.Generic.List<GameObject> GetArrayForPlayer(int player)
    {
        if (player == 1) return p1Stones;
        if (player == 2) return p2Stones;
        if (player == 3) return p3Stones;
        if (player == 4) return p4Stones;
        return null;
    }

    public bool TryConsumeSpecificStone(int player, GameObject stoneObj)
    {
        var array = GetArrayForPlayer(player);
        if (array == null) return false;
        
        for (int i = 0; i < array.Count; i++)
        {
            if (array[i] == stoneObj)
            {
                array[i] = null;
                if (stoneObj != null) Destroy(stoneObj);
                return true;
            }
        }
        return false;
    }

    public bool TryConsumeStone(int player)
    {
        var array = GetArrayForPlayer(player);
        if (array == null) return false;

        for (int i = array.Count - 1; i >= 0; i--)
        {
            if (array[i] != null)
            {
                GameObject top = array[i];
                array[i] = null;
                Destroy(top);
                return true;
            }
        }
        return false;
    }

    public int GetStoneIndex(int player, GameObject stoneObj)
    {
        var array = GetArrayForPlayer(player);
        if (array == null) return -1;
        for (int i = 0; i < array.Count; i++)
        {
            if (array[i] == stoneObj) return i;
        }
        return -1;
    }

    public int GetTopStoneIndex(int player)
    {
        var array = GetArrayForPlayer(player);
        if (array == null) return -1;
        for (int i = array.Count - 1; i >= 0; i--)
        {
            if (array[i] != null) return i;
        }
        return -1;
    }

    public bool TryConsumeStoneAt(int player, int slotIndex)
    {
        var array = GetArrayForPlayer(player);
        if (array == null || slotIndex < 0 || slotIndex >= array.Count) return false;
        
        if (array[slotIndex] != null)
        {
            GameObject top = array[slotIndex];
            array[slotIndex] = null;
            Destroy(top);
            return true;
        }
        return false;
    }

    public void OrganizeStones(int player)
    {
        var array = GetArrayForPlayer(player);
        if (array == null) return;

        // Null olan boşlukları silip listeyi sıkıştırıyoruz (Böylece boşluk kalmıyor)
        array.RemoveAll(s => s == null);

        bool isHorizontal = (player == 1 || player == 3);
        int hCols = (array.Count >= 12) ? 6 : ((array.Count >= 10) ? 5 : ((array.Count >= 7) ? 4 : 3));
        int cols = isHorizontal ? hCols : (GameManager.Instance.totalPlayers.Value == 3 && player == 2 ? 2 : 1);
        
        float ox = BoardSetup.boardOffset.x;
        Vector3 basePos = Vector3.zero;
        if (player == 1) basePos = new Vector3(ox, 0, P1_Z);       // Mavi
        else if (player == 2) basePos = new Vector3(P3_X + (GameManager.Instance.totalPlayers.Value == 3 ? -0.3f : 0f) + ox, 0, 0); // Yeşil
        else if (player == 3) basePos = new Vector3(ox, 0, P2_Z);  // Kırmızı
        else if (player == 4) basePos = new Vector3(P4_X + ox, 0, 0); // Sarı

        // Tüm taşların pozisyonlarını yeni ızgaraya göre güncelle
        for (int i = 0; i < array.Count; i++)
        {
            Vector3 slotPos = GetSlotPosition(i, array.Count, basePos, isHorizontal, cols);
            // Doğal görünüm için çok hafif rastgelelik (titreşim)
            slotPos.x += UnityEngine.Random.Range(-0.015f, 0.015f);
            slotPos.z += UnityEngine.Random.Range(-0.015f, 0.015f);
            
            if (array[i] != null) array[i].transform.position = slotPos;
        }
    }

    public void ReturnStone(int player)
    {
        var array = GetArrayForPlayer(player);
        if (array == null) return;

        Color tint = GameManager.Instance.GetPlayerColor(player);
        GameObject stone = Create3DPebble(Vector3.zero, tint); // Pozisyon OrganizeStones'da ayarlanacak
        stone.name = $"ReserveStone_P{player}_Returned";
        array.Add(stone);

        OrganizeStones(player);
    }

    public bool HasStones(int player)
    {
        var array = GetArrayForPlayer(player);
        if (array == null) return false;
        foreach (var s in array) if (s != null) return true;
        return false;
    }

    public void ClearAll()
    {
        if (p1Stones != null) foreach (var s in p1Stones) if (s) Destroy(s);
        if (p2Stones != null) foreach (var s in p2Stones) if (s) Destroy(s);
        if (p3Stones != null) foreach (var s in p3Stones) if (s) Destroy(s);
        if (p4Stones != null) foreach (var s in p4Stones) if (s) Destroy(s);
        
        p1Stones = null; p2Stones = null; p3Stones = null; p4Stones = null;

        // Arka plan silindirlerini de temizle
        for (int i = 1; i <= 4; i++)
        {
            GameObject bg = GameObject.Find($"SidePanelBG_P{i}");
            if (bg != null) Destroy(bg);

            GameObject glow = GameObject.Find($"SidePanelGlow_P{i}");
            if (glow != null) Destroy(glow);
        }
    }
}
