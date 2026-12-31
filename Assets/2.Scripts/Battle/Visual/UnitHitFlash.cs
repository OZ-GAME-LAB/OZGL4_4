using System.Collections.Generic;
using UnityEngine;

public class UnitHitFlash : MonoBehaviour
{
    private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
    private readonly List<Material> originalMaterials = new List<Material>();
    private float secondsLeft;

    private void Awake()
    {
        enabled = false;
    }

    // 몸이 바뀔 때마다 부른다.
    public void SetBody(Transform body, SpriteRenderer shadow)
    {
        Stop();
        body.GetComponentsInChildren(true, renderers);
        renderers.Remove(shadow);
        originalMaterials.Clear();
        for (int i = 0; i < renderers.Count; i++)
        {
            originalMaterials.Add(renderers[i].sharedMaterial);
        }
    }

    public void Play(Material material, float seconds)
    {
        secondsLeft = seconds;
        enabled = true;
        for (int i = 0; i < renderers.Count; i++)
        {
            renderers[i].sharedMaterial = material;
        }
    }

    private void Update()
    {
        secondsLeft -= Time.deltaTime;
        if (secondsLeft <= 0f)
        {
            Stop();
        }
    }

    // 하얀 채로 꺼졌다 켜지지 않게 되돌린다.
    private void OnDisable()
    {
        Stop();
    }

    private void Stop()
    {
        if (secondsLeft <= 0f && !enabled)
        {
            return;
        }

        secondsLeft = 0f;
        enabled = false;
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].sharedMaterial = originalMaterials[i];
            }
        }
    }
}
