using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 场景切换管理器 —— 单例，负责黑屏淡入淡出、场景加载、恢复出生点和存档位置
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    public bool Busy { get; private set; }
    private Image fadeImage;
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("Input",typeof(EventSystem),typeof(StandaloneInputModule));
            es.transform.SetParent(transform, false);
        }
        var veil = new GameObject("Curtain", typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        veil.transform.SetParent(transform, false);
        var canvas = veil.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;
        fadeImage = veil.GetComponent<Image>();
        fadeImage.color = Color.clear;
        veil.SetActive(false);
    }

    public void Travel(string scene, string spawn, Vector2? saved, System.Action ready)
    {
        if (!Busy) StartCoroutine(Load(scene, spawn, saved, ready));
    }

    IEnumerator Load(string scene, string spawn, Vector2? saved, System.Action ready)
    {
        Busy = true;
        fadeImage.gameObject.SetActive(true);
        yield return Fade(0, 1, .22f);
        yield return SceneManager.LoadSceneAsync(scene);
        var hero = FindObjectOfType<PlayerMovement>();
        hero.enabled = false;
        yield return null;
        foreach (var point in FindObjectsOfType<SceneSpawnPoint>())
            if (point.spawnPointId == spawn) hero.transform.position = point.transform.position;
        if (saved.HasValue) hero.transform.position = saved.Value;
        Physics2D.SyncTransforms();
        ready();
        yield return Fade(1, 0, .28f);
        fadeImage.gameObject.SetActive(false);
        Busy = false;
    }

    private IEnumerator Fade(float fromAlpha, float toAlpha, float duration)
    {
        float elapsed = 0f;
        Color c = fadeImage.color;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(fromAlpha, toAlpha, elapsed / duration);
            fadeImage.color = c;
            yield return null;
        }
        c.a = toAlpha;
        fadeImage.color = c;
    }
}
