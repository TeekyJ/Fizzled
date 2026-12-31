using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the in-game HUD in code (no canvas prefabs needed):
/// centre crosshair (expands while aiming/moving), ammo counter with a
/// reload prompt, target score, a controls panel and a "click to play"
/// overlay that shows whenever the mouse is not captured.
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class GameHud : MonoBehaviour
{
    public Pistol pistol;
    public ThirdPersonPlayer player;

    private Text _ammoText;
    private Text _scoreText;
    private Text _reloadText;
    private Text _centreMsg;
    private GameObject _crosshair;
    private Image[] _crosshairParts;
    private GameObject _startOverlay;
    private GameObject _helpPanel;
    private float _helpFadeTime = 14f;
    private float _messageTimer;
    private int _lastAmmo = -1;
    private int _lastScore = -1;
    private bool _lastReloading;

    private static Font _cachedFont;

    private static Font UiFont
    {
        get
        {
            if (_cachedFont != null) return _cachedFont;
            try
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_cachedFont != null) return _cachedFont;
            }
            catch { /* fall through */ }
            _cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica", "DejaVu Sans" }, 16);
            return _cachedFont;
        }
    }

    public void BuildHud()
    {
        if (transform.Find("Canvas") != null) return;

        var canvasGo = new GameObject("Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        // ---- crosshair -----------------------------------------------------
        _crosshair = new GameObject("Crosshair");
        _crosshair.transform.SetParent(canvasGo.transform, false);
        var chRect = _crosshair.AddComponent<RectTransform>();
        chRect.anchorMin = chRect.anchorMax = new Vector2(0.5f, 0.5f);
        chRect.anchoredPosition = Vector2.zero;
        chRect.sizeDelta = Vector2.zero;

        _crosshairParts = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var partGo = new GameObject("Cross" + i);
            partGo.transform.SetParent(_crosshair.transform, false);
            var img = partGo.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.9f);
            _crosshairParts[i] = img;
        }
        // Centre dot.
        var dotGo = new GameObject("Dot");
        dotGo.transform.SetParent(_crosshair.transform, false);
        var dotRect = dotGo.AddComponent<RectTransform>();
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0.5f, 0.5f);
        dotRect.sizeDelta = new Vector2(3f, 3f);
        dotGo.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.9f);

        // ---- ammo (bottom right) -------------------------------------------
        _ammoText = MakeText(canvasGo.transform, "AmmoText", 44,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 34f), TextAnchor.LowerRight);
        _ammoText.fontSize = 40;

        _reloadText = MakeText(canvasGo.transform, "ReloadText", 22,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 92f), TextAnchor.LowerRight);
        _reloadText.color = new Color(1f, 0.75f, 0.35f);

        // ---- score (top right) ---------------------------------------------
        _scoreText = MakeText(canvasGo.transform, "ScoreText", 24,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -30f), TextAnchor.UpperRight);

        // ---- controls help (top left, fades after a while) ------------------
        _helpPanel = new GameObject("HelpPanel");
        _helpPanel.transform.SetParent(canvasGo.transform, false);
        var helpRect = _helpPanel.AddComponent<RectTransform>();
        helpRect.anchorMin = helpRect.anchorMax = new Vector2(0f, 1f);
        helpRect.anchoredPosition = new Vector2(24f, -24f);
        helpRect.sizeDelta = new Vector2(340f, 210f);
        var helpImg = _helpPanel.AddComponent<Image>();
        helpImg.color = new Color(0f, 0f, 0f, 0.42f);

        Text help = MakeText(_helpPanel.transform, "HelpText", 19,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -12f), TextAnchor.UpperLeft);
        help.alignment = TextAnchor.UpperLeft;
        help.text =
            "FIZZLED VILLAGE\n" +
            "WASD          Move\n" +
            "Mouse         Look around\n" +
            "Right mouse   Aim pistol\n" +
            "Left mouse    Shoot\n" +
            "Shift         Sprint\n" +
            "Space         Jump\n" +
            "Ctrl / C      Crouch\n" +
            "R             Reload\n" +
            "Wheel         Zoom camera\n" +
            "T             Reset targets\n" +
            "Esc           Release mouse";

        // ---- centre message --------------------------------------------------
        _centreMsg = MakeText(canvasGo.transform, "CentreMsg", 26,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), TextAnchor.MiddleCenter);
        _centreMsg.alignment = TextAnchor.MiddleCenter;

        // ---- start overlay ---------------------------------------------------
        _startOverlay = new GameObject("StartOverlay");
        _startOverlay.transform.SetParent(canvasGo.transform, false);
        var ovRect = _startOverlay.AddComponent<RectTransform>();
        ovRect.anchorMin = Vector2.zero;
        ovRect.anchorMax = Vector2.one;
        ovRect.offsetMin = Vector2.zero;
        ovRect.offsetMax = Vector2.zero;
        var ovImg = _startOverlay.AddComponent<Image>();
        ovImg.color = new Color(0.03f, 0.05f, 0.07f, 0.62f);

        Text title = MakeText(_startOverlay.transform, "Title", 54,
            new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, TextAnchor.MiddleCenter);
        title.alignment = TextAnchor.MiddleCenter;
        title.text = "FIZZLED VILLAGE";

        Text sub = MakeText(_startOverlay.transform, "Subtitle", 24,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, TextAnchor.MiddleCenter);
        sub.alignment = TextAnchor.MiddleCenter;
        sub.color = new Color(0.85f, 0.90f, 0.95f);
        sub.text = "Explore with WASD — right mouse to aim, left mouse to shoot.\n" +
                   "Pop the balloons and bottles on the range in the south-east corner.\n\n" +
                   "Click to play";

        RefreshStatic();
    }

    private static Text MakeText(Transform parent, string name, int fontSize,
                                 Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, TextAnchor alignment)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPos;
        // Size depends on anchor type: give generous boxes for corner texts.
        if (anchorMin == anchorMax)
            rect.sizeDelta = new Vector2(520f, 120f);
        else
            rect.sizeDelta = Vector2.zero;
        if (anchorMin == Vector2.zero && anchorMax == Vector2.one || (anchorMin == new Vector2(0f, 1f) && anchorMax == new Vector2(1f, 1f)))
            rect.offsetMin = new Vector2(rect.offsetMin.x, rect.offsetMin.y);
        // Pivot so single-point-anchored boxes extend inward from the corner
        // they are anchored to (e.g. ammo text grows leftwards, not off-screen).
        switch (alignment)
        {
            case TextAnchor.LowerRight: rect.pivot = new Vector2(1f, 0f); break;
            case TextAnchor.UpperRight: rect.pivot = new Vector2(1f, 1f); break;
            case TextAnchor.LowerLeft: rect.pivot = new Vector2(0f, 0f); break;
            case TextAnchor.UpperLeft: rect.pivot = new Vector2(0f, 1f); break;
            default: rect.pivot = new Vector2(0.5f, 0.5f); break;
        }
        var text = go.AddComponent<Text>();
        text.font = UiFont;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private void RefreshStatic()
    {
        _scoreText.text = "Targets 0 / " + ShootableTarget.TotalTargets;
    }

    private void Update()
    {
        if (_ammoText == null) return;

        bool locked = Cursor.lockState == CursorLockMode.Locked;

        // Start overlay follows mouse capture.
        if (_startOverlay != null && _startOverlay.activeSelf == locked)
            _startOverlay.SetActive(!locked);
        if (_crosshair != null)
            _crosshair.SetActive(locked);

        // Help panel fades out after showing for a while once locked.
        if (_helpPanel != null)
        {
            if (locked && _helpFadeTime > 0f)
            {
                _helpFadeTime -= Time.deltaTime;
                if (_helpFadeTime <= 0f) _helpPanel.SetActive(false);
            }
        }

        // Ammo + reload prompt.
        if (pistol != null)
        {
            if (pistol.AmmoInMag != _lastAmmo || pistol.IsReloading != _lastReloading)
            {
                _lastAmmo = pistol.AmmoInMag;
                _lastReloading = pistol.IsReloading;
                _ammoText.text = pistol.IsReloading
                    ? "Reloading…"
                    : pistol.AmmoInMag + " / ∞";
                _ammoText.color = pistol.AmmoInMag == 0
                    ? new Color(1f, 0.45f, 0.35f)
                    : Color.white;
            }
            if (_reloadText != null)
            {
                bool showReload = !pistol.IsReloading && pistol.AmmoInMag <= 3 && pistol.AmmoInMag > 0;
                bool showEmpty = !pistol.IsReloading && pistol.AmmoInMag == 0;
                string want = showEmpty ? "Press R to reload" : showReload ? "Press R to reload" : "";
                if (_reloadText.text != want) _reloadText.text = want;
            }
        }

        // Score.
        int score = ShootableTarget.Score;
        if (score != _lastScore)
        {
            bool wasReset = score < _lastScore;
            _lastScore = score;
            _scoreText.text = "Targets " + score + " / " + ShootableTarget.TotalTargets;
            if (!wasReset && score > 0)
            {
                ShowCentreMessage(score >= ShootableTarget.TotalTargets && ShootableTarget.TotalTargets > 0
                    ? "All targets hit! Press T to reset the range"
                    : "Nice shot!  " + score + " / " + ShootableTarget.TotalTargets);
            }
        }

        // Centre message fade.
        if (_centreMsg != null)
        {
            if (_messageTimer > 0f)
            {
                _messageTimer -= Time.deltaTime;
                float a = Mathf.Clamp01(_messageTimer / 0.6f);
                _centreMsg.color = new Color(1f, 1f, 1f, a);
                if (_messageTimer <= 0f) _centreMsg.text = "";
            }
            else if (_centreMsg.color.a > 0f)
            {
                _centreMsg.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        // Crosshair spread grows when fired recently / moving / aiming steadies it.
        if (_crosshairParts != null && pistol != null && player != null)
        {
            float gap = 7f + pistol.Recoil01 * 10f;
            if (player.IsAiming) gap *= 0.55f;
            gap += player.CurrentSpeed * 0.7f * (player.IsAiming ? 0.3f : 1f);
            float len = 9f;
            SetCrosshairPart(0, new Vector2(0f, gap + len * 0.5f), new Vector2(2f, len));   // top
            SetCrosshairPart(1, new Vector2(0f, -gap - len * 0.5f), new Vector2(2f, len));  // bottom
            SetCrosshairPart(2, new Vector2(gap + len * 0.5f, 0f), new Vector2(len, 2f));   // right
            SetCrosshairPart(3, new Vector2(-gap - len * 0.5f, 0f), new Vector2(len, 2f));  // left
            foreach (Image img in _crosshairParts)
                img.color = new Color(1f, 1f, 1f, player.IsAiming ? 0.95f : 0.75f);
        }
    }

    private void SetCrosshairPart(int index, Vector2 anchoredPos, Vector2 size)
    {
        if (_crosshairParts == null || index >= _crosshairParts.Length) return;
        RectTransform rt = _crosshairParts[index].rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
    }

    private void ShowCentreMessage(string msg)
    {
        if (_centreMsg == null) return;
        _centreMsg.text = msg;
        _centreMsg.color = Color.white;
        _messageTimer = 2.2f;
    }
}
