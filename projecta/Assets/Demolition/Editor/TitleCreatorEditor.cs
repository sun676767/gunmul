using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

public class TitleCreatorEditor : EditorWindow
{
    private string gameTitle = "MY AWESOME GAME";
    private string promptMessage = "PRESS ANY KEY TO START";
    private string nextSceneName = "";
    private bool pauseGameOnTitle = true;

    [MenuItem("Tools/Title Screen Generator")]
    public static void ShowWindow()
    {
        GetWindow<TitleCreatorEditor>("Title Generator");
    }

    private void OnGUI()
    {
        GUILayout.Label("타이틀 화면 UI 자동 생성기 (TMP + New Input)", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        gameTitle = EditorGUILayout.TextField("게임 타이틀 문구", gameTitle);
        promptMessage = EditorGUILayout.TextField("시작 안내 문구", promptMessage);
        nextSceneName = EditorGUILayout.TextField("이동할 씬 이름 (선택)", nextSceneName);
        pauseGameOnTitle = EditorGUILayout.Toggle("타이틀 화면에서 일시정지", pauseGameOnTitle);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "• 씬 이름을 비워두면 현재 게임 화면 위에 타이틀 오버레이를 띄우고, 키 입력 시 UI를 끄며 게임을 시작합니다.\n" +
            "• EventSystem에 New Input System용 InputSystemUIInputModule이 자동 할당됩니다.", 
            MessageType.Info);

        EditorGUILayout.Space();

        if (GUILayout.Button("현재 씬에 타이틀 UI 생성", GUILayout.Height(35)))
        {
            CreateTitleUI();
        }
    }

    private void CreateTitleUI()
    {
        // 1. EventSystem 확인 및 New Input System 모듈 적용
        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            eventSystem = esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
            Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
        }
        else
        {
            var oldInput = eventSystem.GetComponent<StandaloneInputModule>();
            if (oldInput != null) DestroyImmediate(oldInput);
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        // 2. Canvas 생성
        GameObject canvasObj = new GameObject("TitleCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObj.AddComponent<GraphicRaycaster>();
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Title Canvas");

        // 3. 배경 패널 생성
        GameObject panelObj = new GameObject("TitlePanel");
        panelObj.transform.SetParent(canvasObj.transform, false);
        Image panelImg = panelObj.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        // 4. 게임 타이틀 TMP 생성
        GameObject titleObj = new GameObject("TitleText_TMP");
        titleObj.transform.SetParent(panelObj.transform, false);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        titleTmp.text = gameTitle;
        titleTmp.fontSize = 90;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = Color.white;
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 140);
        titleRect.sizeDelta = new Vector2(1400, 200);

        // 5. Press Any Key TMP 생성
        GameObject promptObj = new GameObject("PressAnyKey_TMP");
        promptObj.transform.SetParent(panelObj.transform, false);
        TextMeshProUGUI promptTmp = promptObj.AddComponent<TextMeshProUGUI>();
        promptTmp.text = promptMessage;
        promptTmp.fontSize = 36;
        promptTmp.alignment = TextAlignmentOptions.Center;
        promptTmp.color = new Color(0.9f, 0.9f, 0.9f, 1f);
        RectTransform promptRect = promptObj.GetComponent<RectTransform>();
        promptRect.anchoredPosition = new Vector2(0, -180);
        promptRect.sizeDelta = new Vector2(1000, 100);

        // 6. 클릭용 투명/보조 시작 버튼 생성
        GameObject btnObj = new GameObject("StartButton");
        btnObj.transform.SetParent(panelObj.transform, false);
        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(1f, 1f, 1f, 0.08f);
        Button startBtn = btnObj.AddComponent<Button>();
        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchoredPosition = new Vector2(0, -180);
        btnRect.sizeDelta = new Vector2(600, 90);

        // 7. 컨트롤러 연결
        TitleScreenController controller = canvasObj.AddComponent<TitleScreenController>();
        controller.titlePanel = panelObj;
        controller.titleText = titleTmp;
        controller.pressAnyKeyText = promptTmp;
        controller.startButton = startBtn;
        controller.gameSceneName = nextSceneName;

        if (pauseGameOnTitle && string.IsNullOrEmpty(nextSceneName))
        {
            Time.timeScale = 0f;
        }

        Selection.activeGameObject = canvasObj;
        Debug.Log("TMP 및 New Input System 기반 타이틀 UI가 생성되었습니다.");
    }
}
