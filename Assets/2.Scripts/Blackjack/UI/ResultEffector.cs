using UnityEngine;



public class ResultEffector : MonoBehaviour
{
    [Header("파티클 원본")]
    [SerializeField] private ParticleSystem blackjackWinParticle;
    [SerializeField] private ParticleSystem blackjackLoseParticle;
    
    public static ResultEffector Instance { get; private set; }


    private void Awake()
    {
        Instance = this;
    }

    public void PlayBlackjackWinParticle(Vector3 position)
    {
        SpawnAndPlay(blackjackWinParticle, position);
    }

    public void PlayBlackjackLoseParticle(Vector3 position)
    {
        SpawnAndPlay(blackjackLoseParticle, position);
    }

    private void SpawnAndPlay(ParticleSystem targetParticle, Vector3 position)
    {
        if(targetParticle == null)
        {
            return;
        }
      
        ParticleSystem effect = Instantiate(targetParticle, position, Quaternion.identity, this.gameObject.transform);
        effect.Play();

        Destroy(effect.gameObject, effect.main.duration + effect.main.startLifetime.constantMax);


    }
}
