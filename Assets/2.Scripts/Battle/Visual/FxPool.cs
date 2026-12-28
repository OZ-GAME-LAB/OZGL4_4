using System.Collections.Generic;
using UnityEngine;

public class FxPool : MonoBehaviour
{
    private const int SortingOrder = 8; // 유닛 몸(3~5)보다 위, 머리 위 표시(10~12)보다 아래
    private const int PrewarmCount = 8;

    private readonly List<FxPlayer> players = new List<FxPlayer>();

    private void Awake()
    {
        for (int i = 0; i < PrewarmCount; i++)
        {
            CreatePlayer();
        }
    }

    public void Play(FxSheet sheet, Vector3 position, bool faceLeft)
    {
        GetIdlePlayer().Play(sheet, position, faceLeft, SortingOrder);
    }

    private FxPlayer GetIdlePlayer()
    {
        for (int i = 0; i < players.Count; i++)
        {
            if (!players[i].IsPlaying)
            {
                return players[i];
            }
        }

        return CreatePlayer();
    }

    private FxPlayer CreatePlayer()
    {
        var player = new GameObject("Fx").AddComponent<FxPlayer>();
        player.transform.SetParent(transform, false);
        player.gameObject.SetActive(false);
        players.Add(player);
        return player;
    }
}
