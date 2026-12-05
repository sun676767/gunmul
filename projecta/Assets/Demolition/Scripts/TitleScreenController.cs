using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System;

public class TitleScreenController : MonoBehaviour
{
    [Header("UI References")]
    public GameObject titlePanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI pressAnyKeyText;
    public Button startButton;

    [Header("Settings")]
    [Tooltip("비워두면 현재 씬에서 타이틀 UI만 비활성화하고 게임을 바로 시작합니다.")]
    public string gameSceneName = "";
    public float blinkSpeed = 2.0f;

    private IDisposable anyKeyListener;
    private bool isStarted = false;

    private void OnEnable()
    {
        // New Input System: 키보드, 마우스, 게임패드 등 어떤 버튼이든 눌리면 실행
        anyKeyListener = InputSystem.onAnyButtonPress.Call(ctrl => StartGame());
    }

    private void OnDisable()
    {
        anyKeyListener?.Dispose();
    }

    private void Start()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartGame);
        }
    }

    private void Update()
    {
        // 안내 문구 깜빡임 효과
        if (pressAnyKeyText != null && !isStarted)
        {
            float alpha = (Mathf.Sin(Time.unscaledTime * blinkSpeed) + 1f) * 0.5f;
            Color c = pressAnyKeyText.color;
            c.a = Mathf.Lerp(0.2f, 1f, alpha);
            pressAnyKeyText.color = c;
        }
    }

    public void StartGame()
    {
        if (isStarted) return;
        isStarted = true;

        if (!string.IsNullOrEmpty(gameSceneName))
        {
            SceneManager.LoadScene(gameSceneName);
        }
        else
        {
            // 같은 씬 내 오버레이 방식일 경우 타이틀 UI 숨김
            if (titlePanel != null) titlePanel.SetActive(false);
            Time.timeScale = 1f;
            Debug.Log("게임 화면에 진입했습니다.");
        }
    }
}
