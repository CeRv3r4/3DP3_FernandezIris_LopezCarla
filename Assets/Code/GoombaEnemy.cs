using UnityEngine;

public class GoombaEnemy : MonoBehaviour
{
    public void Kill()
    {
        gameObject.SetActive(false);
    }
}
