using System.Collections.Generic;
using UnityEngine;

public class FxPool : MonoBehaviour
{
    private const int SortingOrder = 8; // 유닛 몸(3~5)보다 위, 머리 위 표시(10~12)보다 아래
    private const int PrewarmCount = 8;
    private const int ProjectilePrewarmCount = 2;

    private readonly List<FxPlayer> players = new List<FxPlayer>();
    private readonly List<FxProjectile> projectiles = new List<FxProjectile>();

    private void Awake()
    {
        for (int i = 0; i < PrewarmCount; i++)
        {
            CreatePlayer();
        }

        for (int i = 0; i < ProjectilePrewarmCount; i++)
        {
            CreateProjectile();
        }
    }

    public void Play(FxSheet sheet, Vector3 position, bool faceLeft)
    {
        GetIdlePlayer().Play(sheet, position, faceLeft, SortingOrder);
    }

    public void Launch(FxSheet sheet, Vector3 from, Vector3 to, float seconds)
    {
        GetIdleProjectile().Launch(sheet, from, to, seconds, SortingOrder);
    }

    public void StopAll()
    {
        for (int i = 0; i < players.Count; i++)
        {
            players[i].gameObject.SetActive(false);
        }

        for (int i = 0; i < projectiles.Count; i++)
        {
            projectiles[i].gameObject.SetActive(false);
        }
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

    private FxProjectile GetIdleProjectile()
    {
        for (int i = 0; i < projectiles.Count; i++)
        {
            if (!projectiles[i].IsFlying)
            {
                return projectiles[i];
            }
        }

        return CreateProjectile();
    }

    private FxProjectile CreateProjectile()
    {
        var projectile = new GameObject("Projectile").AddComponent<FxProjectile>();
        projectile.transform.SetParent(transform, false);
        projectile.gameObject.SetActive(false);
        projectiles.Add(projectile);
        return projectile;
    }
}
