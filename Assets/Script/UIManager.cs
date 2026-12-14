using System.Collections;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public DungeonGenerator dungeonGenerator;
    public CanvasGroup tutorial;

    public float fadeTime = 0.4f;
    public float showTime = 5f;

    bool shown;

    void Start()
    {
        tutorial.gameObject.SetActive(false);

        dungeonGenerator.RoomEntered += OnRoomEntered;
        dungeonGenerator.RoomExited += OnRoomExited;
        OnRoomEntered(dungeonGenerator.CurrentRoom);
    }

    void OnDestroy()
    {
        if (dungeonGenerator == null) return;
        dungeonGenerator.RoomEntered -= OnRoomEntered;
        dungeonGenerator.RoomExited -= OnRoomExited;
    }

    void OnRoomEntered(DungeonRoom room)
    {
        if (shown || room == null) return;

        shown = true;
        StartCoroutine(TutorialRoutine());
    }

    void OnRoomExited(DungeonRoom room)
    {

        StopAllCoroutines();
        tutorial.alpha = 0f;
        tutorial.gameObject.SetActive(false);
    }

    IEnumerator TutorialRoutine()
    {
        tutorial.gameObject.SetActive(true);
        yield return Fade(0f, 1f);
        yield return new WaitForSecondsRealtime(showTime);
        yield return Fade(1f, 0f);
        tutorial.gameObject.SetActive(false);
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            tutorial.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        tutorial.alpha = to;
    }
}