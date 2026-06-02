using UnityEngine;

public class Character : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject character;
    [SerializeField] private ParticleSystem deathParticle;

    private void OnCollisionEnter(Collision collision)
    {
        // Only collide with vehicles if we're not already done so.
        if (collision.gameObject.CompareTag("Vehicle") && character.activeSelf)
        {
            Kill(collision.GetContact(0).point);
        }
    }

    public void Kill(Vector3 collisionPoint)
    {
        character.SetActive(false);
        deathParticle.transform.position = collisionPoint;
        deathParticle.transform.LookAt(transform.position + Vector3.up);

        deathParticle.Play();

        gameManager.PlayerCollision();
    }

    public void Reset()
    {
        character.SetActive(true);
        deathParticle.Clear();
    }

}
